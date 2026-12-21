extends Node3D

const GardenMap := preload("res://garden_map.gd")
const HOME := GardenMap.HOME
const GUARD_POST := GardenMap.GUARD
const EGG_COLORS := [Color("#92d88b"), Color("#48e6db"), Color("#f7a84d")]
const EGG_POSITIONS := GardenMap.EGGS
const TERRACOTTA := Color("#a65f47")
const IVORY := Color("#ffe3b4")
const BRASS := Color("#e5a556")
const TEAL := Color("#246059")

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
var map := GardenMap.new()
var wall_layer := Node3D.new()


func build() -> void:
	var environment := Environment.new()
	var backdrop := Sky.new()
	sky = ProceduralSkyMaterial.new()
	backdrop.sky_material = sky
	environment.background_mode = Environment.BG_SKY
	environment.sky = backdrop
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color("#dfd6df")
	environment.ambient_light_energy = 0.56
	var world := WorldEnvironment.new()
	world.environment = environment
	add_child(world)
	sun = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-34, -43, 0)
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
	sky.sky_top_color = Color("#252857") if night else Color("#7cadd3")
	sky.sky_horizon_color = Color("#cf80a3") if night else Color("#edaa88")
	sky.ground_bottom_color = Color("#234647")
	sky.ground_horizon_color = sky.sky_horizon_color
	sun.light_color = Color("#a6b9ff") if night else Color("#ffcbac")
	sun.light_energy = 0.50 if night else 0.79


func build_garden() -> void:
	var floor_mesh := block(self, Vector3(0, -0.30, 0), Vector3(48, 0.60, 57), Color("#875a43"), true)
	var pavement := ShaderMaterial.new()
	pavement.shader = preload("res://art/courtyard_stone.gdshader")
	floor_mesh.material_override = pavement
	block(self, Vector3(0, -1.01, 0), Vector3(138, 1.0, 144), Color("#6e8566"))
	add_child(wall_layer)
	for y in range(GardenMap.SIZE.y):
		var x := 0
		while x < GardenMap.SIZE.x:
			var cell := Vector2i(x, y)
			var tile := GardenMap.tile(cell)
			if tile == "#":
				var stop := x + 1
				while stop < GardenMap.SIZE.x and GardenMap.tile(Vector2i(stop, y)) == "#":
					stop += 1
				build_planter(cell, stop - x)
				x = stop
			else:
				if tile == "+":
					build_hurdle(cell)
				x += 1

	for back in [-1.0, 1.0]:
		for i in range(7):
			var x := float(i - 3) * 9.0
			var z := float(back) * (33.0 + i % 3 * 3.8)
			var shade := Color("#537c71").lightened((i % 3) * 0.075)
			ball(self, Vector3(x, -1.0, z), Vector3(8.5, 5.6 + i % 4, 5.7), shade)

	for side in [-1.0, 1.0]:
		for i in range(10):
			var z := -27.0 + float(i) * 6.0
			add_tree(Vector3(side * (23.9 + i % 3 * 2.0), -0.30, z), 1.2 + i % 4 * 0.15)
		for i in range(5):
			var z := -21.5 + float(i) * 5.3
			var x := float(side) * 17.9
			block(self, Vector3(x, 2.1, z), Vector3(0.42, 4.2, 0.42), TERRACOTTA)
			block(self, Vector3(x, 3.91, z), Vector3(0.60, 0.23, 0.60), BRASS)
			add_lamp(Vector3(x - side * 0.60, 0, z))
	for z in [-24.0, -20.0, -16.0, -12.0]:
		build_arch(0.0, z, 17.9, 3.9, 4.8, TEAL)
	for x in [-17.9, -14.0, -9.7, -5.4, 0.0, 5.4, 9.7, 14.0, 17.9]:
		var y := 3.9 + 4.8 * sqrt(1.0 - pow(float(x) / 17.9, 2.0))
		beam(Vector3(x, y, -24.0), Vector3(x, y, -12.0), 0.14, BRASS)
	for x in [-10.8, -5.1, 5.1, 10.8]:
		var tree := Vector3(x, 0, -25.6)
		add_tree(tree, 1.75)
		add_tree(tree + Vector3(2.45, 0.1, -1.45), 1.30)
	build_arch(0.0, -23.1, 4.1, 3.80, 2.36, TERRACOTTA)
	build_arch(0.0, -23.04, 3.72, 3.80, 2.12, BRASS)
	for side in [-1.0, 1.0]:
		block(self, Vector3(side * 4.0, 1.96, -23.1), Vector3(0.61, 3.9, 0.74), TERRACOTTA)
		block(self, Vector3(side * 4.0, 1.96, -22.71), Vector3(0.09, 3.60, 0.07), BRASS)

	for index in range(EGG_POSITIONS.size()):
		var here: Vector3 = EGG_POSITIONS[index]
		cylinder(self, here + Vector3(0, 0.18, 0), 1.22, 0.36, Color("#683d33"))
		cylinder(self, here + Vector3(0, 0.46, 0), 0.94, 0.58, TERRACOTTA)
		cylinder(self, here + Vector3(0, 0.78, 0), 1.08, 0.15, BRASS)
		var glow := ball(self, here + Vector3(0, 0.86, 0), Vector3(0.83, 0.048, 0.83), EGG_COLORS[index])
		glow.material_override = glowing_material(EGG_COLORS[index], 0.32)
		var egg := make_egg(EGG_COLORS[index])
		add_child(egg)
		egg.position = here + Vector3(0, 1.57, 0)
		eggs.append(egg)
		add_lamp(here + Vector3(-1.74, 0, -0.65))
		add_lamp(here + Vector3(1.74, 0, -0.65))
	build_home()


func build_planter(cell: Vector2i, length: int) -> void:
	var center := GardenMap.world_at(cell) + Vector3(float(length - 1) * GardenMap.CELL_SIZE / 2.0, 0, 0)
	var width := float(length) * GardenMap.CELL_SIZE
	var height := 1.98 if cell.y > 0 and cell.y < GardenMap.SIZE.y - 1 else 2.44
	block(wall_layer, center + Vector3(0, (height - 0.98) / 2.0, 0),
		Vector3(width - 0.025, height - 0.12, GardenMap.CELL_SIZE - 0.025), TERRACOTTA, true)
	block(self, center + Vector3(0, 0.20, 0), Vector3(width, 0.38, GardenMap.CELL_SIZE), Color("#734939"))
	block(self, center + Vector3(0, height - 0.52, 0), Vector3(width, 0.26, GardenMap.CELL_SIZE), Color("#bd805e"))
	block(self, center + Vector3(0, height - 0.64, 0), Vector3(width + 0.065, 0.08, GardenMap.CELL_SIZE + 0.06), Color("#8d5b45"))
	for i in range(length):
		var spot := GardenMap.world_at(cell + Vector2i(i, 0))
		var tint := Color("#315f45").lightened((cell.y + i) % 3 * 0.08)
		ball(self, spot + Vector3(-0.9, height - 0.18, -0.46), Vector3(1.16, 0.53, 0.82), tint)
		ball(self, spot + Vector3(0.83, height - 0.12, 0.53), Vector3(1.22, 0.49, 0.84), tint.lightened(0.07))
		if (cell.x + cell.y + i) % 3 == 0:
			ball(self, spot + Vector3(0.2, height + 0.08, 0.2), Vector3(0.73, 0.38, 0.54), tint.lightened(0.22))
			for petal in range(3):
				ball(self, spot + Vector3(petal * 0.34 - 0.34, height + 0.28, 0.65),
					Vector3(0.15, 0.11, 0.15), Color("#eeb16d"))


func build_hurdle(cell: Vector2i) -> void:
	var at := GardenMap.world_at(cell)
	block(self, at + Vector3(0, 0.28, 0), Vector3(0.61, 0.56, GardenMap.CELL_SIZE), TEAL, true)
	block(self, at + Vector3(0, 0.60, 0), Vector3(0.71, 0.14, GardenMap.CELL_SIZE), BRASS)
	for i in range(4):
		ball(self, at + Vector3(0, 0.70, (float(i) - 1.5) * 0.9),
			Vector3(0.16, 0.07, 0.16), IVORY)


func build_home() -> void:
	block(self, HOME + Vector3(0, 0.028, 0), Vector3(8.0, 0.051, 3.8), Color("#548b70"))
	block(self, HOME + Vector3(0, 0.061, -1.78), Vector3(8.0, 0.04, 0.14), BRASS)
	for side in [-1.0, 1.0]:
		var p := HOME + Vector3(side * 3.8, 0, 0.9)
		block(self, p + Vector3(0, 1.45, 0), Vector3(0.53, 2.9, 0.59), TERRACOTTA)
		add_lamp(p + Vector3(-side * 0.65, 0.0, -0.22))
	build_arch(HOME.x, HOME.z + 0.9, 3.8, 2.9, 1.75, BRASS)
	var sign := Label3D.new()
	sign.text = "기지"
	sign.font = preload("res://art/korean.otf")
	sign.font_size = 96
	sign.pixel_size = 0.011
	sign.outline_size = 10
	sign.position = HOME + Vector3(0, 3.8, 0.86)
	sign.rotation.y = PI
	add_child(sign)


func build_arch(x: float, z: float, span: float, spring: float, rise: float, color: Color) -> void:
	for segment in range(18):
		var a := float(segment) * PI / 18.0
		var b := a + PI / 18.0
		beam(Vector3(x + span * cos(a), spring + rise * sin(a), z),
			Vector3(x + span * cos(b), spring + rise * sin(b), z), 0.24, color)


func glowing_material(color: Color, energy: float) -> StandardMaterial3D:
	var lit := material(color).duplicate() as StandardMaterial3D
	lit.emission_enabled = true
	lit.emission = color
	lit.emission_energy_multiplier = energy
	return lit


func add_tree(at: Vector3, scale_factor: float) -> void:
	cylinder(self, at + Vector3(0, 0.8, 0), 0.23, 1.6, TERRACOTTA)
	for i in range(3):
		var angle := i * TAU / 3.0
		var center := at + Vector3(cos(angle) * 0.65, 2.0 + (i % 2) * 0.5, sin(angle) * 0.65)
		ball(self, center, Vector3(1.08, 1.22, 1.05) * scale_factor, Color("#5f9871").lightened(i * 0.10))


func add_lamp(at: Vector3) -> void:
	cylinder(self, at + Vector3(0, 0.36, 0), 0.27, 0.72, TERRACOTTA)
	var flame := ball(self, at + Vector3(0, 0.80, 0), Vector3(0.24, 0.28, 0.24), Color("#ffd588"))
	flame.material_override = glowing_material(Color("#ffbc64"), 0.48)
	cylinder(self, at + Vector3(0, 1.06, 0), 0.25, 0.09, BRASS)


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
	ball(costume, Vector3(0, 0.89, 0.27), Vector3(0.30, 0.34, 0.15), Color("#9b6845"))
	block(costume, Vector3(0, 0.96, 0.412), Vector3(0.34, 0.17, 0.065), BRASS)
	for side in [-1.0, 1.0]:
		block(costume, Vector3(side * 0.24, 1.06, 0.21), Vector3(0.065, 0.26, 0.10), IVORY)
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
	var target := courier.position + Vector3(0, 5.05, 6.85)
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
		if parent == wall_layer:
			body.collision_layer = 3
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
