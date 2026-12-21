extends Node3D

const HOME := Vector3(0, 0, 15)
const GUARD_POST := Vector3(0, 0, -22)
const EGG_COLORS := [Color("#92d88b"), Color("#48e6db"), Color("#f7a84d")]
const EGG_POSITIONS := [Vector3(-5, 0, -15), Vector3(0, 0, -17), Vector3(5, 0, -15)]
const BLOCKS := [Vector3(-3.7, 0, -4), Vector3(3.4, 0, 4)]
const TERRACOTTA := Color("#bf7553")
const IVORY := Color("#ffe3b4")
const BRASS := Color("#e5a556")
const TEAL := Color("#367d74")

var courier: CharacterBody3D
var costume: Node3D
var feet: Array[MeshInstance3D] = []
var guardian: Node3D
var eye: MeshInstance3D
var carried: MeshInstance3D
var eggs: Array[Node3D] = []
var camera: Camera3D
var sun: DirectionalLight3D
var sky: ProceduralSkyMaterial
var materials: Dictionary = {}
var era := -1


func build() -> void:
	var environment := Environment.new()
	var backdrop := Sky.new()
	sky = ProceduralSkyMaterial.new()
	backdrop.sky_material = sky
	environment.background_mode = Environment.BG_SKY
	environment.sky = backdrop
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color("#deebff")
	environment.ambient_light_energy = 0.52
	var world := WorldEnvironment.new()
	world.environment = environment
	add_child(world)
	sun = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-50, -27, 0)
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 50
	add_child(sun)
	set_night(false)
	build_garden()
	build_courier()
	build_guardian()
	camera = Camera3D.new()
	camera.fov = 63
	camera.current = true
	add_child(camera)
	follow_camera(1.0)


func set_night(night: bool) -> void:
	if era == int(night):
		return
	era = int(night)
	sky.sky_top_color = Color("#252857") if night else Color("#64a8ca")
	sky.sky_horizon_color = Color("#cf80a3") if night else Color("#ffca9f")
	sky.ground_bottom_color = Color("#234647")
	sky.ground_horizon_color = sky.sky_horizon_color
	sun.light_color = Color("#a6b9ff") if night else Color("#ffe1b3")
	sun.light_energy = 0.56 if night else 0.91


func build_garden() -> void:
	block(self, Vector3(0, -1.17, 0), Vector3(156, 1.0, 160), Color("#769e77"))
	for i in range(7):
		var backdrop_x := float(i - 3) * 9.5
		ball(self, Vector3(backdrop_x, -0.60, -33.0 - i % 2 * 4.0),
			Vector3(8.0, 4.0 + i % 3, 6.0), Color("#619a88").lightened((i % 3) * 0.09))
		ball(self, Vector3(backdrop_x, -0.70, 31.5 + i % 2 * 4.0),
			Vector3(7.0, 3.0 + i % 3, 4.8), Color("#6d9d7c").lightened((i % 3) * 0.08))
	block(self, Vector3(0, -0.36, -3), Vector3(46, 0.65, 57), Color("#93b678"), true)
	for row in range(26):
		for col in range(6):
			var x := (col - 2.5) * 2.05
			var z := 21.0 - row * 1.85
			block(self, Vector3(x, -0.016, z), Vector3(2.00, 0.06, 1.80),
				TERRACOTTA.lightened(0.13 + float((row * 3 + col * 5) % 7) * 0.024))
	for side in [-1, 1]:
		var x := float(side) * 11.7
		block(self, Vector3(x, 0.38, -1), Vector3(0.40, 0.78, 49), TEAL)
		for i in range(9):
			var z := -26.0 + i * 5.8
			block(self, Vector3(x, 0.55, z), Vector3(0.65, 1.15, 0.65), IVORY)
			var shrub_x := x + float(side) * (1.0 + float(i % 3) * 0.82)
			add_tree(Vector3(shrub_x, 0, z), 0.8 + (i % 4) * 0.13)
			if i % 2 == 0:
				add_lamp(Vector3(float(side) * 7.6, 0, z + 2))
		for i in range(4):
			var z := -24.0 + i * 4.4
			block(self, Vector3(float(side) * 7, 2.7, z), Vector3(0.20, 5.4, 0.23), TEAL)
			for segment in range(12):
				var a := float(segment + int(side == 1) * 12) * PI / 24.0
				var b := a + PI / 24.0
				beam(Vector3(7 * cos(a), 5.4 + 3.6 * sin(a), z),
					Vector3(7 * cos(b), 5.4 + 3.6 * sin(b), z), 0.14, TEAL)
	for x in [-7.0, 0.0, 7.0]:
		var y := 9.0 if x == 0.0 else 5.4
		beam(Vector3(x, y, -24), Vector3(x, y, -10.8), 0.18, TEAL)
	for position in BLOCKS:
		block(self, position + Vector3(0, 0.34, 0), Vector3(2.3, 0.68, 1.4), TERRACOTTA, true)
		block(self, position + Vector3(0, 0.70, 0), Vector3(2.43, 0.09, 1.49), IVORY)
	for index in range(EGG_POSITIONS.size()):
		var here: Vector3 = EGG_POSITIONS[index]
		cylinder(self, here + Vector3(0, 0.35, 0), 0.96, 0.70, TERRACOTTA)
		cylinder(self, here + Vector3(0, 0.71, 0), 1.08, 0.18, IVORY)
		var egg := make_egg(EGG_COLORS[index])
		add_child(egg)
		egg.position = here + Vector3(0, 1.38, 0)
		eggs.append(egg)
	var portal := Color("#75e9ba")
	block(self, Vector3(0, 0.06, 16.7), Vector3(9.5, 0.12, 6.4), Color("#5ea390"))
	for side in [-1, 1]:
		block(self, Vector3(float(side) * 4.5, 1.5, 18.0), Vector3(0.70, 3.0, 0.80), TEAL)
		block(self, Vector3(float(side) * 4.5, 1.8, 17.57), Vector3(0.27, 2.15, 0.05), portal)
	block(self, Vector3(0, 3.17, 18.0), Vector3(9.65, 0.48, 0.8), TEAL)
	block(self, Vector3(0, 3.17, 17.57), Vector3(7.9, 0.12, 0.05), portal)
	var sign := Label3D.new()
	sign.text = "기지"
	sign.font = preload("res://art/korean.otf")
	sign.font_size = 96
	sign.pixel_size = 0.011
	sign.outline_size = 10
	sign.position = Vector3(0, 3.91, 17.6)
	sign.rotation.y = PI
	add_child(sign)


func add_tree(at: Vector3, scale_factor: float) -> void:
	cylinder(self, at + Vector3(0, 0.8, 0), 0.23, 1.6, TERRACOTTA)
	for i in range(3):
		var angle := i * TAU / 3.0
		var center := at + Vector3(cos(angle) * 0.65, 2.0 + (i % 2) * 0.5, sin(angle) * 0.65)
		ball(self, center, Vector3(1.08, 1.22, 1.05) * scale_factor, Color("#5f9871").lightened(i * 0.10))


func add_lamp(at: Vector3) -> void:
	cylinder(self, at + Vector3(0, 0.36, 0), 0.27, 0.72, TERRACOTTA)
	ball(self, at + Vector3(0, 0.80, 0), Vector3(0.22, 0.29, 0.22), Color("#ffd588"))


func build_courier() -> void:
	courier = CharacterBody3D.new()
	add_child(courier)
	courier.position = HOME
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.36
	capsule.height = 1.65
	var collision := CollisionShape3D.new()
	collision.shape = capsule
	collision.position.y = 0.83
	courier.add_child(collision)
	costume = Node3D.new()
	courier.add_child(costume)
	ball(costume, Vector3(0, 0.86, 0), Vector3(0.39, 0.48, 0.29), TEAL)
	ball(costume, Vector3(0, 1.37, -0.03), Vector3(0.34, 0.35, 0.32), Color("#f6ba86"))
	ball(costume, Vector3(0, 1.57, 0), Vector3(0.39, 0.25, 0.36), IVORY)
	cylinder(costume, Vector3(0, 1.51, 0), 0.44, 0.07, IVORY)
	ball(costume, Vector3(0, 0.89, 0.27), Vector3(0.30, 0.34, 0.15), BRASS)
	for side in [-1, 1]:
		ball(costume, Vector3(0.38 * side, 0.85, -0.09), Vector3(0.15, 0.25, 0.15), TEAL)
		feet.append(ball(costume, Vector3(0.20 * side, 0.21, -0.08), Vector3(0.15, 0.21, 0.24), Color("#644832")))
	carried = ball(costume, Vector3(0.38, 1.05, -0.31), Vector3(0.26, 0.34, 0.26), EGG_COLORS[0])
	carried.hide()


func build_guardian() -> void:
	guardian = Node3D.new()
	guardian.position = GUARD_POST
	add_child(guardian)
	ball(guardian, Vector3(0, 1.24, 0), Vector3(1.12, 1.16, 0.86), Color("#8d8058"))
	ball(guardian, Vector3(0, 1.92, 0.1), Vector3(0.91, 0.45, 0.74), Color("#638a54"))
	ball(guardian, Vector3(0, 1.43, -0.73), Vector3(0.73, 0.35, 0.26), Color("#263245"))
	eye = ball(guardian, Vector3(0, 1.43, -0.96), Vector3(0.29, 0.07, 0.055), Color("#70edc7"))
	for side in [-1, 1]:
		ball(guardian, Vector3(1.04 * side, 1.16, 0.02), Vector3(0.46, 0.57, 0.47), BRASS)
		ball(guardian, Vector3(0.57 * side, 0.26, -0.15), Vector3(0.39, 0.29, 0.49), BRASS)
	guardian.rotation.y = PI


func make_egg(color: Color) -> Node3D:
	var model := Node3D.new()
	ball(model, Vector3.ZERO, Vector3(0.48, 0.63, 0.47), color)
	for i in range(5):
		var angle := i * TAU / 5.0
		ball(model, Vector3(cos(angle) * 0.41, 0.18 - (i % 2) * 0.40, sin(angle) * 0.41),
			Vector3(0.12, 0.15, 0.12), color.lightened(0.46))
	return model


func follow_camera(weight: float) -> void:
	var target := courier.position + Vector3(0, 4.35, 7.1)
	camera.position = camera.position.lerp(target, weight)
	camera.look_at(courier.position + Vector3(0, 1.13, -3.7))


func material(color: Color) -> StandardMaterial3D:
	if not materials.has(color):
		var mat := StandardMaterial3D.new()
		mat.albedo_color = color
		mat.roughness = 0.78
		materials[color] = mat
	return materials[color]


func mesh_at(parent: Node3D, shape: Mesh, at: Vector3, color: Color) -> MeshInstance3D:
	var model := MeshInstance3D.new()
	model.mesh = shape
	model.material_override = material(color)
	model.position = at
	parent.add_child(model)
	return model


func block(parent: Node3D, at: Vector3, size: Vector3, color: Color, solid: bool = false) -> MeshInstance3D:
	var shape := BoxMesh.new()
	shape.size = size
	var model := mesh_at(parent, shape, at, color)
	if solid:
		var body := StaticBody3D.new()
		var bounds := BoxShape3D.new()
		bounds.size = size
		var collision := CollisionShape3D.new()
		collision.shape = bounds
		body.add_child(collision)
		model.add_child(body)
	return model


func ball(parent: Node3D, at: Vector3, radius: Vector3, color: Color) -> MeshInstance3D:
	var shape := SphereMesh.new()
	shape.radial_segments = 16
	shape.rings = 8
	var model := mesh_at(parent, shape, at, color)
	model.scale = radius * 2.0
	return model


func cylinder(parent: Node3D, at: Vector3, radius: float, height: float, color: Color) -> void:
	var shape := CylinderMesh.new()
	shape.top_radius = radius
	shape.bottom_radius = radius
	shape.height = height
	shape.radial_segments = 16
	mesh_at(parent, shape, at, color)


func beam(a: Vector3, b: Vector3, width: float, color: Color) -> void:
	var model := block(self, (a + b) / 2.0, Vector3(width, width, a.distance_to(b)), color)
	model.look_at(b)
