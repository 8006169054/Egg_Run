extends Control

const GardenMap := preload("res://garden_map.gd")
const CELL := 7.0
const ORIGIN := Vector2(12, 32)

var runner := Vector2.ZERO
var guardian := Vector2.ZERO
var tracking := false
var carried := -1


func update_positions(player: Vector3, guard: Vector3, egg: int) -> void:
	tracking = egg >= 0
	runner = mark_at(player)
	guardian = mark_at(guard)
	carried = egg
	queue_redraw()


func mark_at(at: Vector3) -> Vector2:
	return ORIGIN + orient(Vector2(at.x, at.z) / GardenMap.CELL_SIZE + Vector2(GardenMap.CENTER) + Vector2.ONE * 0.5) * CELL


func orient(point: Vector2) -> Vector2:
	return Vector2(GardenMap.SIZE) - point if tracking else point


func _draw() -> void:
	for y in range(GardenMap.SIZE.y):
		for x in range(GardenMap.SIZE.x):
			var tile := GardenMap.tile(Vector2i(x, y))
			var color := Color("#355350") if tile == "#" else Color("#658176")
			if tile == "+":
				color = Color("#dca973")
			var center := orient(Vector2(x, y) + Vector2.ONE * 0.5)
			draw_rect(Rect2(ORIGIN + (center - Vector2.ONE * 0.5) * CELL, Vector2.ONE * (CELL - 1)), color)
	for index in range(GardenMap.EGGS.size()):
		if index != carried:
			draw_circle(mark_at(GardenMap.EGGS[index]), 2.4, Color("#fbd489"))
	draw_circle(mark_at(GardenMap.HOME), 3.0, Color("#8ae0ba"))
	if tracking:
		draw_circle(guardian, 3.25, Color("#f68a70"))
	draw_circle(runner, 4.0, Color("#152729"))
	draw_circle(runner, 2.7, Color("#fff4d2"))
