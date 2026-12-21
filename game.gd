extends Node2D

const Progress := preload("res://progress.gd")
const FONT := preload("res://art/korean.otf")
const RELEASE_URL := "https://github.com/8006169054/Egg_Run/releases"
const TILE := 38.0
const BOARD := Vector2(31, 206)
const PAD := Vector2(240, 718)
const CORAL := Color("#ff916f")
const CREAM := Color("#fff1c6")
const MINT := Color("#a4d5a2")
const INK := Color("#15271f")

const LEVELS := [
	[
		"###########",
		"#..H......#",
		"#..##.###.#",
		"#.....#E..#",
		"#.##......#",
		"#....##...#",
		"###....##.#",
		"#...##....#",
		"#.#....##.#",
		"#X..P.....#",
		"###########",
	],
	[
		"###########",
		"#E..#....H#",
		"#.#.#.###.#",
		"#.#.......#",
		"#...##.##.#",
		"###....#..#",
		"#...##...##",
		"#.#....#..#",
		"#.###.#.#.#",
		"#P....#..X#",
		"###########",
	],
	[
		"###########",
		"#..H.#...X#",
		"#.#..#.#..#",
		"#.#....#..#",
		"#...##.##.#",
		"##..#.....#",
		"#...#.###.#",
		"#.#.......#",
		"#.###.##..#",
		"#P......E.#",
		"###########",
	],
]
const LEVEL_NAMES := ["달빛 정원", "옥수수 미로", "새벽 헛간"]

var progress := Progress.new()
var grid := AStarGrid2D.new()
var level := 0
var state := "menu"
var player := Vector2i.ZERO
var hen := Vector2i.ZERO
var egg := Vector2i.ZERO
var exit_cell := Vector2i.ZERO
var player_visual := Vector2.ZERO
var hen_visual := Vector2.ZERO
var carrying := false
var elapsed := 0.0
var player_delay := 0.0
var hen_delay := 0.0
var pointer := -2
var touch_axis := Vector2.ZERO
var status := ""
var action: Button
var secondary: Button


func _ready() -> void:
	progress.load_progress()
	action = make_button(Rect2(91, 487, 298, 52), CORAL)
	secondary = make_button(Rect2(91, 547, 298, 42), Color("#365549"))
	action.pressed.connect(primary_action)
	secondary.pressed.connect(secondary_action)
	return_to_menu()


func make_button(rect: Rect2, color: Color) -> Button:
	var button := Button.new()
	button.position = rect.position
	button.size = rect.size
	button.focus_mode = Control.FOCUS_NONE
	button.add_theme_font_override("font", FONT)
	button.add_theme_font_size_override("font_size", 19)
	for mode in ["normal", "hover", "pressed"]:
		var style := StyleBoxFlat.new()
		style.bg_color = color.lightened(0.1) if mode == "hover" else color
		style.set_corner_radius_all(13)
		button.add_theme_stylebox_override(mode, style)
	var text_color := INK if color == CORAL else CREAM
	button.add_theme_color_override("font_color", text_color)
	button.add_theme_color_override("font_hover_color", text_color)
	button.add_theme_color_override("font_pressed_color", text_color)
	add_child(button)
	return button


func show_panel(next_state: String) -> void:
	state = next_state
	pointer = -2
	touch_axis = Vector2.ZERO
	action.visible = state != "playing"
	secondary.visible = action.visible
	match state:
		"menu":
			action.text = "농장으로 가기"
			secondary.text = "업데이트 확인"
		"caught":
			action.text = "다시 도전"
			secondary.text = "처음 화면"
		"clear":
			action.text = "다음 농장" if level + 1 < LEVELS.size() else "다시 플레이"
			secondary.text = "처음 화면"
	queue_redraw()


func primary_action() -> void:
	var next := level
	if state == "clear":
		next = (level + 1) % LEVELS.size()
	load_level(next)
	show_panel("playing")


func secondary_action() -> void:
	if state == "menu":
		status = "브라우저에서 새 버전을 확인하세요."
		if OS.shell_open(RELEASE_URL) != OK:
			status = "브라우저를 열 수 없어요."
	else:
		return_to_menu()

func return_to_menu() -> void:
	var next := 0
	while next < LEVELS.size() and progress.best_times.has(str(next)):
		next += 1
	load_level(next % LEVELS.size())
	show_panel("menu")


func load_level(index: int) -> void:
	level = index
	carrying = false
	elapsed = 0.0
	player_delay = 0.0
	hen_delay = 0.0
	status = ""
	grid.region = Rect2i(0, 0, 11, 11)
	grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	grid.fill_solid_region(grid.region, false)
	var map: Array = LEVELS[level]
	for y in range(11):
		for x in range(11):
			var cell := Vector2i(x, y)
			match map[y][x]:
				"#": grid.set_point_solid(cell)
				"P": player = cell
				"H": hen = cell
				"E": egg = cell
				"X": exit_cell = cell
	player_visual = Vector2(player)
	hen_visual = Vector2(hen)


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		pointer = -2
		touch_axis = Vector2.ZERO
	elif what == NOTIFICATION_WM_GO_BACK_REQUEST and is_node_ready():
		return_to_menu()


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_ESCAPE and state != "menu":
			return_to_menu()
		elif event.keycode == KEY_ENTER and state != "playing":
			primary_action()
	if state != "playing":
		return
	if event is InputEventScreenTouch:
		handle_pointer(event.index, event.position, event.pressed)
	elif event is InputEventScreenDrag and pointer == event.index:
		touch_axis = event.position - PAD
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		handle_pointer(-1, event.position, event.pressed)
	elif event is InputEventMouseMotion and pointer == -1:
		touch_axis = event.position - PAD


func handle_pointer(index: int, position: Vector2, pressed: bool) -> void:
	if pressed and pointer == -2 and position.distance_to(PAD) < 100:
		pointer = index
		touch_axis = position - PAD
	elif not pressed and pointer == index:
		pointer = -2
		touch_axis = Vector2.ZERO


func direction() -> Vector2i:
	var axis := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
	if axis == Vector2.ZERO and touch_axis.length() > 12:
		axis = touch_axis
	if axis == Vector2.ZERO:
		return Vector2i.ZERO
	if absf(axis.x) > absf(axis.y):
		return Vector2i(int(signf(axis.x)), 0)
	return Vector2i(0, int(signf(axis.y)))


func _physics_process(delta: float) -> void:
	if state == "playing":
		elapsed += delta
		player_delay -= delta
		if player_delay <= 0.0:
			var move := direction()
			if move != Vector2i.ZERO:
				advance_player(move)
				player_delay = 0.115
		if state == "playing" and carrying:
			hen_delay -= delta
			if hen_delay <= 0.0:
				var route := grid.get_id_path(hen, player)
				if route.size() > 1:
					hen = route[1]
				hen_delay = [0.27, 0.23, 0.20][level]
				if hen == player:
					show_panel("caught")
	player_visual = player_visual.lerp(Vector2(player), minf(delta * 22.0, 1.0))
	hen_visual = hen_visual.lerp(Vector2(hen), minf(delta * 17.0, 1.0))
	queue_redraw()


func advance_player(move: Vector2i) -> void:
	var next := player + move
	if grid.is_point_solid(next):
		return
	player = next
	if player == hen:
		show_panel("caught")
	elif player == egg and not carrying:
		carrying = true
		hen_delay = 0.50
		Input.vibrate_handheld(55)
	elif player == exit_cell and carrying:
		if progress.record_clear(level, maxf(elapsed, 0.01)) != OK:
			status = "기록을 저장할 수 없어요."
		show_panel("clear")


func rounded(rect: Rect2, color: Color, radius: int = 12) -> void:
	var box := StyleBoxFlat.new()
	box.bg_color = color
	box.set_corner_radius_all(radius)
	draw_style_box(box, rect)


func text_at(value: String, y: float, size: int, color: Color = CREAM) -> void:
	var width := FONT.get_string_size(value, HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
	draw_string(FONT, Vector2((480.0 - width) / 2.0, y), value, HORIZONTAL_ALIGNMENT_LEFT, -1, size, color)


func _draw() -> void:
	draw_rect(Rect2(0, 0, 480, 850), INK)
	for index in range(18):
		draw_circle(Vector2(14 + (index * 103) % 450, 28 + (index * 37) % 136), 1.5, Color("#547761"))
	draw_circle(Vector2(415, 86), 37, Color("#314b3d"))
	draw_circle(Vector2(417, 83), 28, Color("#fad990"))
	draw_circle(Vector2(429, 73), 26, Color("#314b3d"))
	text_at("STEAL AN EGG", 72, 32)
	text_at("& RUN", 123, 49, CORAL)
	text_at("%d / %d   ·   %s" % [level + 1, LEVELS.size(), LEVEL_NAMES[level]], 174, 19, MINT)
	draw_farm()
	if state == "playing":
		draw_controls()
	else:
		draw_panel()


func draw_farm() -> void:
	rounded(Rect2(24, 198, 432, 434), Color("#3d6149"), 16)
	var map: Array = LEVELS[level]
	for y in range(11):
		for x in range(11):
			var corner := BOARD + Vector2(x, y) * TILE
			var middle := corner + Vector2.ONE * TILE / 2.0
			var shade := (x * 13 + y * 7) % 5
			var grass := Color("#88a66c").darkened(shade * 0.036)
			draw_rect(Rect2(corner, Vector2.ONE * TILE), grass)
			if map[y][x] == "#":
				rounded(Rect2(corner + Vector2(1, 5), Vector2(36, 32)), Color("#395b3d"), 8)
				rounded(Rect2(corner + Vector2(2, 1), Vector2(34, 28)), Color("#527947"), 8)
				draw_circle(corner + Vector2(13, 11), 5, Color("#6d9158"))
				draw_circle(corner + Vector2(24, 16), 3, Color("#71955d"))
			else:
				draw_circle(middle + Vector2(-11, 10), 1.6, grass.darkened(0.2))
	var gate := center_of(Vector2(exit_cell))
	rounded(Rect2(gate - Vector2(16, 16), Vector2(32, 32)), Color("#daf29a") if carrying else Color("#64845b"), 7)
	draw_line(gate + Vector2(-5, 8), gate + Vector2(-5, -8), INK, 2)
	draw_colored_polygon(PackedVector2Array([gate + Vector2(-4, -8), gate + Vector2(9, -4), gate + Vector2(-4, 0)]), INK)
	if not carrying:
		var nest := center_of(Vector2(egg))
		paint_ellipse(nest + Vector2(0, 6), Vector2(15, 9), Color("#aa7245"))
		draw_egg(nest)
	draw_hen(center_of(hen_visual))
	draw_runner(center_of(player_visual))


func center_of(cell: Vector2) -> Vector2:
	return BOARD + (cell + Vector2(0.5, 0.5)) * TILE


func paint_ellipse(center: Vector2, radii: Vector2, color: Color) -> void:
	var points := PackedVector2Array()
	for index in range(24):
		points.append(center + Vector2.from_angle(TAU * index / 24.0) * radii)
	draw_colored_polygon(points, color)


func draw_egg(at: Vector2) -> void:
	paint_ellipse(at + Vector2(0, 1), Vector2(8, 11), Color("#eab575"))
	paint_ellipse(at + Vector2(-1, -1), Vector2(7, 10), CREAM)
	draw_circle(at + Vector2(-3, -5), 2, Color("#fff9e6"))


func draw_runner(at: Vector2) -> void:
	paint_ellipse(at + Vector2(0, 11), Vector2(15, 6), Color("#4e7049"))
	draw_circle(at + Vector2(-8, -7), 6, Color("#a45037"))
	draw_circle(at + Vector2(8, -7), 6, Color("#a45037"))
	paint_ellipse(at, Vector2(12, 11), Color("#b95f3f"))
	paint_ellipse(at + Vector2(0, 4), Vector2(8, 5), CREAM)
	draw_circle(at + Vector2(-4, -1), 1.5, INK)
	draw_circle(at + Vector2(4, -1), 1.5, INK)
	draw_circle(at + Vector2(0, 2), 2, INK)
	draw_line(at + Vector2(-8, 7), at + Vector2(7, 7), Color("#f7c15d"), 3)
	if carrying:
		draw_egg(at + Vector2(9, 7))


func draw_hen(at: Vector2) -> void:
	paint_ellipse(at + Vector2(0, 12), Vector2(15, 6), Color("#4e7049"))
	paint_ellipse(at + Vector2(-2, 3), Vector2(13, 10), Color("#edc898"))
	draw_circle(at + Vector2(5, -6), 9, CREAM)
	for index in range(3):
		draw_circle(at + Vector2(2 + index * 4, -14), 3, Color("#d75747"))
	draw_circle(at + Vector2(8, -8), 1.7, INK)
	draw_colored_polygon(PackedVector2Array([at + Vector2(10, -5), at + Vector2(18, -2), at + Vector2(10, 1)]), Color("#f1a44a"))
	paint_ellipse(at + Vector2(-6, 4), Vector2(6, 5), Color("#d99c68"))


func draw_controls() -> void:
	text_at("출구로 달려요!" if carrying else "둥지에서 알을 가져오세요", 652, 19, CORAL if carrying else CREAM)
	draw_circle(PAD, 49, Color("#20392e"))
	draw_arc(PAD, 49, 0, TAU, 48, Color("#537561"), 2, true)
	for index in range(4):
		var unit := Vector2.from_angle(index * PI / 2.0)
		var side := unit.orthogonal() * 5
		draw_colored_polygon(PackedVector2Array([PAD + unit * 40, PAD + unit * 31 + side, PAD + unit * 31 - side]), MINT)
	draw_circle(PAD + touch_axis.limit_length(23), 18, CORAL)
	text_at("%.1f초   ·   방향키 또는 터치" % elapsed, 804, 17, MINT)


func draw_panel() -> void:
	draw_rect(Rect2(24, 198, 432, 434), Color(0.05, 0.10, 0.07, 0.53))
	rounded(Rect2(66, 267, 348, 338), Color("#0f2018"), 24)
	rounded(Rect2(66, 259, 348, 338), Color("#253e30"), 24)
	draw_egg(Vector2(240, 300))
	match state:
		"menu":
			text_at("달빛 농장", 355, 34)
			text_at("알을 집으면 닭이 쫓아와요.", 393, 17)
			text_at("알을 들고 초록 깃발까지 달려요!", 420, 17)
			text_at("완주한 농장  %d / %d" % [progress.best_times.size(), LEVELS.size()], 454, 18, MINT)
		"caught":
			text_at("닭에게 들켰어요!", 358, 30)
			text_at("이번에는 다른 길로 달려봐요.", 405, 17)
		"clear":
			text_at("농장 탈출 성공!", 355, 31)
			text_at("이번 기록  %.1f초" % elapsed, 396, 20)
			var best := float(progress.best_times.get(str(level), 0.0))
			if best > 0:
				text_at("최고 기록  %.1f초" % best, 437, 18, MINT)
	if not status.is_empty():
		text_at(status, 675, 17, MINT)
	elif state == "menu":
		text_at("인터넷 없이 플레이 · 기기에 기록 저장", 675, 17, MINT)
