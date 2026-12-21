extends RefCounted

const GRID := [
	"###########",
	"#.........#",
	"#.##...##.#",
	"#....#....#",
	"#.##...##.#",
	"#....#....#",
	"###.###.###",
	"#...+.....#",
	"#.#.###.#.#",
	"#.#.....#.#",
	"#...#.#...#",
	"#.........#",
	"###########",
]
const SIZE := Vector2i(11, 13)
const CENTER := Vector2i(5, 6)
const CELL_SIZE := 4.2
const HOME := Vector3(0, 0, 21)
const GUARD := Vector3(0, 0, -21)
const EGGS := [Vector3(-12.6, 0, -12.6), Vector3(0, 0, -16.8), Vector3(12.6, 0, -21)]

var routes := AStarGrid2D.new()


func _init() -> void:
	routes.region = Rect2i(Vector2i.ZERO, SIZE)
	routes.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
	routes.update()
	for y in range(SIZE.y):
		for x in range(SIZE.x):
			var cell := Vector2i(x, y)
			if tile(cell) != ".":
				routes.set_point_solid(cell)


static func tile(cell: Vector2i) -> String:
	return GRID[cell.y][cell.x]


static func world_at(cell: Vector2i) -> Vector3:
	return Vector3(cell.x - CENTER.x, 0, cell.y - CENTER.y) * CELL_SIZE


static func cell_at(position: Vector3) -> Vector2i:
	var cell := Vector2i(roundi(position.x / CELL_SIZE), roundi(position.z / CELL_SIZE)) + CENTER
	return cell.clamp(Vector2i.ZERO, SIZE - Vector2i.ONE)


func chase_route(from: Vector3, to: Vector3) -> Array[Vector2i]:
	var start := cell_at(from)
	var goal := cell_at(to)
	if routes.is_point_solid(goal):
		return routes.get_id_path(start, goal, true)
	return routes.get_id_path(start, goal)
