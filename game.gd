extends Node3D

const World := preload("res://world.gd")
const GardenMap := preload("res://garden_map.gd")
const RouteMap := preload("res://route_map.gd")
const Progress := preload("res://progress.gd")
const FONT := preload("res://art/korean.otf")
const Updater := preload("res://updater.gd")
const EGG_NAMES := ["새싹 알", "물빛 알", "햇살 알"]
const PET_NAMES := ["새싹콩", "물방울", "해송이"]
const EGG_REWARDS := [35, 45, 55]
const INK := Color("#17343d")
const PAPER := Color("#fff5dd")
const GOLD := Color("#ffca70")
const GREEN := Color("#a3dfc0")
const STICK := Vector2(114, 531)

enum State { EXPLORE, CHASE }
var state := State.EXPLORE
var world := World.new()
var progress := Progress.new()
var updater := Updater.new()
var near_egg := -1
var held_egg := -1
var ghost_time := 0.0
var guard_target := Vector3.ZERO
var rear_frame_delay := 0.0
var escape_time := 0.0
var day_time := 0.0
var dash_time := 0.0
var dash_wait := 0.0
var step_time := 0.0
var message_time := 0.0
var camera_angle := 0.0
var camera_on_return := false
var stick_id := -2
var stick_axis := Vector2.ZERO
var overlay := ""
var jump_requested := false

var hud: Control
var clock_label: Label
var wallet_label: Label
var task_label: Label
var notice_label: Label
var take_button: Button
var dash_button: Button
var jump_button: Button
var panel: Panel
var panel_title: Label
var panel_body: Label
var panel_action: Button
var stick_knob: Panel
var touch_buttons: Array[Button] = []
var rear_panel: Panel
var rear_view: SubViewport
var rear_camera: Camera3D
var route_map: Control
var threat_track: Panel
var threat_fill: Panel


func _ready() -> void:
	progress.load_progress()
	add_child(world)
	world.build()
	build_hud()
	add_child(updater)
	updater.status_changed.connect(refresh_update_panel)
	update_hud()


func _physics_process(delta: float) -> void:
	if not is_node_ready() or not overlay.is_empty():
		return
	day_time = fmod(day_time + delta, 150.0)
	message_time = maxf(0, message_time - delta)
	dash_time = maxf(0, dash_time - delta)
	dash_wait = maxf(0, dash_wait - delta)
	var night := day_time >= 105.0
	world.set_night(night)
	apply_motion(delta)
	near_egg = closest_egg()
	if state == State.CHASE:
		advance_chase(delta, night)
	update_hud()
	refresh_rear_camera(delta)


func apply_motion(delta: float) -> void:
	var axis := moving_axis()
	var move := Vector3(axis.x, 0, axis.y).rotated(Vector3.UP, PI if camera_on_return else 0.0)
	var courier := world.courier
	var speed := 6.4 + progress.speed_level * 0.52
	if dash_time > 0.0:
		speed += 4.7
	var velocity: Vector3 = courier.velocity
	velocity.x = move.x * speed
	velocity.z = move.z * speed
	if not courier.is_on_floor():
		velocity.y -= 17.0 * delta
	elif jump_requested:
		velocity.y = 5.9
	jump_requested = false
	courier.velocity = velocity
	courier.move_and_slide()
	var at: Vector3 = courier.position
	at.x = clampf(at.x, -19.0, 19.0)
	at.z = clampf(at.z, -23.0, 23.0)
	courier.position = at
	if move.length_squared() > 0.02:
		var facing := atan2(-move.x, -move.z)
		world.costume.rotation.y = lerp_angle(world.costume.rotation.y, facing, minf(delta * 13.0, 1.0))
		step_time += delta * (19.0 if dash_time > 0.0 else 13.0)
		for i in range(world.feet.size()):
			world.feet[i].position.z = sin(step_time + PI * i) * 0.16
	else:
		for foot in world.feet:
			foot.position.z = move_toward(foot.position.z, -0.08, delta * 1.3)
	camera_angle = lerpf(camera_angle, PI if camera_on_return else 0.0, minf(delta * 4.9, 1.0))
	var behind := Vector3(0, 5.05, 6.85).rotated(Vector3.UP, camera_angle)
	var ahead := Vector3(0, 1.30, -3.1).rotated(Vector3.UP, camera_angle)
	var query := PhysicsRayQueryParameters3D.create(at + Vector3.UP * 1.6, at + behind, 2)
	var hit := world.courier.get_world_3d().direct_space_state.intersect_ray(query)
	var camera_target := at + behind
	if not hit.is_empty():
		camera_target = hit.position + Vector3.UP * 1.1 - behind.normalized() * 0.25
	world.camera.position = world.camera.position.lerp(camera_target, minf(delta * 12.0, 1.0))
	world.camera.look_at(at + ahead)


func closest_egg() -> int:
	if state != State.EXPLORE:
		return -1
	var best := 2.55
	var result := -1
	for i in range(World.EGG_POSITIONS.size()):
		var distance: float = world.courier.position.distance_to(World.EGG_POSITIONS[i])
		if distance < best:
			result = i
			best = distance
	return result


func take_egg() -> void:
	if near_egg < 0 or state != State.EXPLORE or not overlay.is_empty():
		return
	held_egg = near_egg
	near_egg = -1
	world.eggs[held_egg].hide()
	world.carried.material_override = world.material(World.EGG_COLORS[held_egg])
	world.carried.show()
	world.eye.scale.y = 0.37
	state = State.CHASE
	ghost_time = 0.65
	escape_time = [34.0, 29.0, 24.0][held_egg]
	guard_target = world.guardian.position
	rear_frame_delay = 0.0
	camera_on_return = true
	clear_stick()
	show_message("수호자가 깨어났어요! 기지로 달려요!", 3.0)
	Input.vibrate_handheld(65)
	update_hud()


func advance_chase(delta: float, night: bool) -> void:
	var player_position: Vector3 = world.courier.position
	if player_position.z >= 19.3 and absf(player_position.x) < 3.6:
		deposit_egg()
		return
	escape_time -= delta
	if escape_time <= 0.0:
		reset_run(true)
		show_message("시간이 끝났어요! 더 짧은 길을 찾아보세요.", 4.0)
		return
	ghost_time -= delta
	if ghost_time > 0.0:
		return
	var guard := world.guardian
	var ground := Vector3(guard.position.x, 0, guard.position.z)
	var target := Vector3(player_position.x, 0, player_position.z)
	if ground.distance_to(target) < 1.16 and player_position.y < 0.90:
		reset_run(true)
		show_message("잡혔어요! 갈림길에서 질주를 써 보세요.", 4.0)
		return
	if ground.distance_to(guard_target) <= 0.10:
		var route: Array[Vector2i] = world.map.chase_route(ground, target)
		if route.size() > 1:
			guard_target = GardenMap.world_at(route[1])
		elif route.size() == 1 and GardenMap.cell_at(ground) == GardenMap.cell_at(target):
			guard_target = target
		else:
			guard_target = ground
	var difference := guard_target - ground
	var heading := difference.normalized()
	var pace := (6.95 if night else 6.3) + held_egg * 0.47
	guard.position = ground.move_toward(guard_target, pace * delta)
	guard.position.y = 0.16 + sin(day_time * 18.0) * 0.13
	if heading.length_squared() > 0.01:
		guard.rotation.y = lerp_angle(guard.rotation.y, atan2(-heading.x, -heading.z), minf(delta * 12, 1))


func deposit_egg() -> void:
	var index := held_egg
	var result := progress.deposit(index, EGG_REWARDS[index])
	if result != OK:
		show_message("저장하지 못했어요. 잠시 뒤 다시 시도해 주세요.", 3.0)
		world.courier.position.z = 19.15
		return
	reset_run(false)
	show_message("%s 보관 완료! 동전 %d개를 얻었어요." % [EGG_NAMES[index], EGG_REWARDS[index]], 4.0)


func reset_run(respawn: bool) -> void:
	world.eggs[held_egg].show()
	world.carried.hide()
	world.guardian.position = World.GUARD_POST
	world.guardian.rotation.y = PI
	world.eye.scale.y = 0.14
	state = State.EXPLORE
	held_egg = -1
	near_egg = -1
	camera_on_return = false
	clear_stick()
	if respawn:
		world.courier.position = World.HOME
		world.courier.velocity = Vector3.ZERO
		dash_wait = 0.0
		dash_time = 0.0


func request_dash() -> void:
	if dash_wait <= 0.0 and overlay.is_empty():
		dash_time = 0.72
		dash_wait = 2.3


func request_jump() -> void:
	jump_requested = overlay.is_empty()


func clear_stick() -> void:
	stick_axis = Vector2.ZERO
	stick_id = -2


func moving_axis() -> Vector2:
	var keys := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
	return keys if keys != Vector2.ZERO else stick_axis


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_PAUSED or what == NOTIFICATION_APPLICATION_FOCUS_OUT:
		clear_stick()
	elif what == NOTIFICATION_APPLICATION_RESUMED and is_node_ready():
		updater.retry_after_permission.call_deferred()
	elif what == NOTIFICATION_WM_GO_BACK_REQUEST and is_node_ready():
		toggle_panel("설정")


func _input(event: InputEvent) -> void:
	if not is_node_ready():
		return
	if event is InputEventScreenTouch:
		if event.pressed and handle_touch_button(event.position):
			get_viewport().set_input_as_handled()
			return
		update_pointer(event.index, event.position, event.pressed)
	elif event is InputEventScreenDrag and event.index == stick_id:
		stick_axis = ((event.position - STICK) / 60.0).limit_length()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		update_pointer(-1, event.position, event.pressed)
	elif event is InputEventMouseMotion and stick_id == -1:
		stick_axis = ((event.position - STICK) / 60.0).limit_length()
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.keycode:
			KEY_E: take_egg()
			KEY_SPACE: request_jump()
			KEY_SHIFT: request_dash()
			KEY_ESCAPE: toggle_panel("설정")


func update_pointer(id: int, position: Vector2, pressed: bool) -> void:
	if not overlay.is_empty():
		return
	if pressed and stick_id == -2 and position.distance_to(STICK) <= 103.0:
		stick_id = id
		stick_axis = ((position - STICK) / 60.0).limit_length()
	elif not pressed and id == stick_id:
		clear_stick()


func handle_touch_button(position: Vector2) -> bool:
	for button in touch_buttons:
		if button.is_visible_in_tree() and not button.disabled and button.get_global_rect().has_point(position):
			button.pressed.emit()
			return true
	return false


func build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hud = Control.new()
	hud.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(hud)
	var header := make_panel(hud, Rect2(22, 18, 204, 109), Color("#152b2a"), 20)
	make_panel(header, Rect2(13, 18, 4, 23), GOLD, 3)
	make_label(header, "알 들고 튀어!", Rect2(26, 7, 173, 43), 25, PAPER)
	clock_label = make_label(header, "", Rect2(15, 50, 172, 24), 16, GOLD)
	wallet_label = make_label(header, "", Rect2(15, 77, 172, 22), 17, GREEN)
	var map_frame := make_panel(hud, Rect2(22, 138, 101, 131), Color(0.08, 0.16, 0.16, 0.92), 13)
	route_map = RouteMap.new()
	route_map.mouse_filter = Control.MOUSE_FILTER_IGNORE
	map_frame.add_child(route_map)
	make_label(map_frame, "온실 지도", Rect2(12, 3, 82, 25), 14, PAPER)

	var task := make_panel(hud, Rect2(364, 20, 424, 60), Color(0.07, 0.15, 0.15, 0.93), 20)
	task_label = make_label(task, "", Rect2(11, 4, 402, 41), 22, PAPER)
	task_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	threat_track = make_panel(task, Rect2(66, 48, 292, 4), Color("#4b6662"), 2)
	threat_fill = make_panel(threat_track, Rect2(0, 0, 1, 4), Color("#f29569"), 2)
	make_button(hud, "도감", Rect2(847, 20, 84, 49), func(): toggle_panel("도감"))
	make_button(hud, "성장", Rect2(940, 20, 84, 49), func(): toggle_panel("성장"))
	make_button(hud, "설정", Rect2(1033, 20, 97, 49), func(): toggle_panel("설정"))
	build_rear_camera()

	notice_label = make_label(hud, "", Rect2(322, 87, 508, 47), 22, PAPER)
	notice_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	notice_label.add_theme_color_override("font_outline_color", INK)
	notice_label.add_theme_constant_override("outline_size", 7)
	make_panel(hud, Rect2(STICK - Vector2(70, 70), Vector2(140, 140)), Color(0.07, 0.16, 0.15, 0.62), 70)
	make_panel(hud, Rect2(STICK - Vector2(53, 53), Vector2(106, 106)), Color(0.10, 0.19, 0.16, 0.35), 53)
	for direction in [Vector2.UP, Vector2.RIGHT, Vector2.DOWN, Vector2.LEFT]:
		make_panel(hud, Rect2(STICK + direction * 61.0 - Vector2(3, 3), Vector2(6, 6)), PAPER, 3)
	stick_knob = make_panel(hud, Rect2(STICK - Vector2(28, 28), Vector2(56, 56)), Color("#b5d4b7"), 28)
	take_button = make_button(hud, "알 집기", Rect2(900, 425, 227, 60), take_egg, GOLD)
	dash_button = make_button(hud, "질주", Rect2(875, 516, 115, 65), request_dash)
	jump_button = make_button(hud, "점프", Rect2(1001, 510, 126, 77), request_jump, Color("#496b59"))
	panel = make_panel(hud, Rect2(313, 151, 526, 354), Color("#183841"), 23)
	panel_title = make_label(panel, "", Rect2(25, 14, 365, 53), 32, GOLD)
	panel_body = make_label(panel, "", Rect2(27, 86, 475, 185), 24, PAPER)
	panel_body.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	panel_body.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	panel_action = make_button(panel, "", Rect2(27, 277, 472, 54), panel_primary, GOLD)
	make_button(panel, "닫기", Rect2(413, 20, 86, 45), close_panel)
	panel.hide()


func build_rear_camera() -> void:
	rear_panel = make_panel(hud, Rect2(882, 82, 248, 158), Color("#1a2d29"), 13)
	make_label(rear_panel, "후방 · 수호자", Rect2(12, 4, 220, 24), 15, GOLD)
	var preview := TextureRect.new()
	preview.position = Vector2(7, 32)
	preview.size = Vector2(234, 118)
	preview.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	preview.mouse_filter = Control.MOUSE_FILTER_IGNORE
	rear_panel.add_child(preview)
	rear_view = SubViewport.new()
	rear_view.size = Vector2i(234, 118)
	rear_view.world_3d = world.get_world_3d()
	rear_view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	rear_view.audio_listener_enable_3d = false
	rear_panel.add_child(rear_view)
	rear_camera = Camera3D.new()
	rear_camera.fov = 71
	rear_camera.near = 0.16
	rear_view.add_child(rear_camera)
	rear_camera.current = true
	preview.texture = rear_view.get_texture()
	rear_panel.hide()


func refresh_rear_camera(delta: float) -> void:
	rear_panel.visible = held_egg >= 0 and overlay.is_empty()
	if not rear_panel.visible:
		return
	rear_frame_delay -= delta
	if rear_frame_delay > 0.0:
		return
	rear_frame_delay = 0.12
	var runner: Vector3 = world.courier.position
	var guard: Vector3 = world.guardian.position
	var toward := (Vector3(guard.x, runner.y, guard.z) - runner).normalized()
	var offset := minf(1.12, runner.distance_to(guard) * 0.35)
	rear_camera.global_position = runner + toward * offset + Vector3.UP * 2.60
	var gaze := guard + Vector3.UP * 1.55
	if rear_camera.global_position.distance_squared_to(gaze) > 0.01:
		rear_camera.look_at(gaze)
	rear_view.render_target_update_mode = SubViewport.UPDATE_ONCE


func make_panel(parent: Control, rect: Rect2, color: Color, radius: int) -> Panel:
	var item := Panel.new()
	item.position = rect.position
	item.size = rect.size
	item.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var style := StyleBoxFlat.new()
	style.bg_color = color
	style.set_corner_radius_all(radius)
	style.border_color = Color(0.83, 0.9, 0.81, 0.28)
	style.set_border_width_all(1)
	item.add_theme_stylebox_override("panel", style)
	parent.add_child(item)
	return item


func make_label(parent: Control, text: String, rect: Rect2, font_size: int, color: Color) -> Label:
	var label := Label.new()
	label.text = text
	label.position = rect.position
	label.size = rect.size
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.add_theme_font_override("font", FONT)
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	parent.add_child(label)
	return label


func make_button(parent: Control, text: String, rect: Rect2, callback: Callable, color: Color = INK) -> Button:
	var button := Button.new()
	button.text = text
	button.position = rect.position
	button.size = rect.size
	button.focus_mode = Control.FOCUS_NONE
	button.add_theme_font_override("font", FONT)
	button.add_theme_font_size_override("font_size", 23)
	for variant in ["normal", "hover", "pressed", "disabled"]:
		var style := StyleBoxFlat.new()
		style.bg_color = color.lightened(0.13) if variant == "hover" else color
		style.set_corner_radius_all(17)
		style.border_color = Color(0.85, 0.94, 0.85, 0.32)
		style.set_border_width_all(1)
		button.add_theme_stylebox_override(variant, style)
	for tone in ["font", "font_hover", "font_pressed", "font_disabled"]:
		button.add_theme_color_override(tone + "_color", INK if color == GOLD else PAPER)
	button.pressed.connect(callback)
	parent.add_child(button)
	touch_buttons.append(button)
	return button


func update_hud() -> void:
	var remaining := ceili(105.0 - day_time) if day_time < 105.0 else ceili(150.0 - day_time)
	clock_label.text = "%s  %d초" % ["밤까지" if day_time < 105.0 else "아침까지", remaining]
	wallet_label.text = "동전 %d개" % progress.coins
	if held_egg >= 0:
		task_label.text = "기지로 달려요  ·  남은 %d초" % ceili(escape_time)
	elif near_egg >= 0:
		task_label.text = "%s을 찾았어요" % EGG_NAMES[near_egg]
	else:
		task_label.text = "온실에서 알을 찾아요"
	take_button.visible = near_egg >= 0 and overlay.is_empty()
	dash_button.disabled = dash_wait > 0.0
	dash_button.text = "질주 %.1f" % dash_wait if dash_wait > 0.0 else "질주"
	stick_knob.position = STICK - Vector2(28, 28) + stick_axis * 36.0
	route_map.update_positions(world.courier.position, world.guardian.position, held_egg)
	threat_track.visible = held_egg >= 0
	var gap := world.courier.position.distance_to(world.guardian.position)
	threat_fill.size.x = maxf(1.0, lerpf(292.0, 0.0, clampf((gap - 1.0) / 17.0, 0.0, 1.0)))
	notice_label.visible = message_time > 0.0


func show_message(value: String, seconds: float) -> void:
	notice_label.text = value
	notice_label.show()
	message_time = seconds


func toggle_panel(kind: String) -> void:
	if overlay == kind:
		close_panel()
		return
	clear_stick()
	jump_requested = false
	overlay = kind
	panel.show()
	rear_panel.hide()
	refresh_panel()


func close_panel() -> void:
	overlay = ""
	panel.hide()
	update_hud()


func refresh_panel() -> void:
	panel_title.text = overlay
	panel_action.show()
	panel_action.disabled = false
	match overlay:
		"도감":
			panel_body.text = "%s  %d개\n%s  %d개\n%s  %d개\n부화한 친구  %d마리" % [
				EGG_NAMES[0], progress.eggs[0], EGG_NAMES[1], progress.eggs[1],
				EGG_NAMES[2], progress.eggs[2], progress.total_pets()]
			var available := progress.first_hatchable()
			panel_action.disabled = available < 0
			panel_action.text = "%s 부화하기" % EGG_NAMES[available] if available >= 0 else "부화할 알이 없어요"
		"성장":
			panel_body.text = "달리기 %d단계 / %d단계\n동전 %d개\n단계를 높이면 더 빨리 달려요." % [
				progress.speed_level, Progress.MAX_SPEED_LEVEL, progress.coins]
			var cost := progress.upgrade_cost()
			panel_action.disabled = progress.speed_level >= Progress.MAX_SPEED_LEVEL or progress.coins < cost
			panel_action.text = "동전 %d개로 달리기 강화" % cost if progress.speed_level < Progress.MAX_SPEED_LEVEL else "최고 단계"
		"설정":
			var prompt := "인터넷에 연결한 상태에서\n새 버전을 확인할 수 있어요."
			panel_body.text = "진행 상황은 기기에 자동으로 저장돼요.\n\n" + (prompt if updater.status.is_empty() else updater.status)
			panel_action.text = "진행 중…" if updater.busy else "업데이트 확인"
			panel_action.disabled = updater.busy


func refresh_update_panel() -> void:
	if overlay == "설정":
		refresh_panel()


func panel_primary() -> void:
	var result := OK
	match overlay:
		"도감":
			var index := progress.first_hatchable()
			if index < 0:
				return
			result = progress.hatch(index)
			if result == OK:
				show_message("%s 친구가 태어났어요!" % PET_NAMES[index], 3.5)
		"성장":
			result = progress.upgrade_speed()
			if result == OK:
				show_message("달리기 속도가 빨라졌어요!", 3.5)
		"설정":
			updater.check_for_update()
	if result != OK:
		show_message("변경을 저장하지 못했어요.", 3.0)
	update_hud()
	refresh_panel()
