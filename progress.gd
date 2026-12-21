extends RefCounted

const SLOT_PATH := "user://egg_run_%d.json"
const SCHEMA := 1
const MAX_SPEED_LEVEL := 5

var best_times: Dictionary = {}
var generation := 0
var coins := 0
var eggs: Array[int] = [0, 0, 0]
var pets: Array[int] = [0, 0, 0]
var speed_level := 0


func load_progress() -> void:
	for slot in range(2):
		var path := SLOT_PATH % slot
		if not FileAccess.file_exists(path):
			continue
		var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
		if not parsed is Dictionary or parsed.get("schema") != SCHEMA:
			continue
		var sequence: Variant = parsed.get("generation")
		var times: Variant = parsed.get("best_times")
		if typeof(sequence) != TYPE_FLOAT or not is_finite(sequence) or sequence < generation or not times is Dictionary:
			continue
		generation = int(sequence)
		best_times = times
		coins = nonnegative_int(parsed.get("coins"))
		eggs = counts(parsed.get("eggs"))
		pets = counts(parsed.get("pets"))
		speed_level = mini(MAX_SPEED_LEVEL, nonnegative_int(parsed.get("speed_level")))


func nonnegative_int(value: Variant) -> int:
	if (typeof(value) == TYPE_FLOAT or typeof(value) == TYPE_INT) and is_finite(float(value)):
		return int(clampf(float(value), 0, 100000000))
	return 0


func counts(value: Variant) -> Array[int]:
	var result: Array[int] = [0, 0, 0]
	if value is Array and value.size() == result.size():
		for index in range(result.size()):
			result[index] = nonnegative_int(value[index])
	return result


func deposit(index: int, reward: int) -> Error:
	if index < 0 or index >= eggs.size() or reward < 0:
		return ERR_INVALID_PARAMETER
	var updated := eggs.duplicate()
	updated[index] += 1
	return write_progress(coins + reward, updated, pets, speed_level)


func hatch(index: int) -> Error:
	if index < 0 or index >= eggs.size() or eggs[index] < 1:
		return ERR_INVALID_PARAMETER
	var updated_eggs := eggs.duplicate()
	var updated_pets := pets.duplicate()
	updated_eggs[index] -= 1
	updated_pets[index] += 1
	return write_progress(coins, updated_eggs, updated_pets, speed_level)


func first_hatchable() -> int:
	for index in range(eggs.size()):
		if eggs[index] > 0:
			return index
	return -1


func total_pets() -> int:
	return pets[0] + pets[1] + pets[2]


func upgrade_cost() -> int:
	return 35 + speed_level * 30


func upgrade_speed() -> Error:
	if speed_level >= MAX_SPEED_LEVEL or coins < upgrade_cost():
		return ERR_INVALID_PARAMETER
	return write_progress(coins - upgrade_cost(), eggs, pets, speed_level + 1)


func write_progress(new_coins: int, new_eggs: Array[int], new_pets: Array[int], new_speed: int) -> Error:
	var next := generation + 1
	var path := SLOT_PATH % (next % 2)
	var temporary := path + ".tmp"
	var file := FileAccess.open(temporary, FileAccess.WRITE)
	if file == null:
		return FileAccess.get_open_error()
	file.store_string(JSON.stringify({
		"schema": SCHEMA, "generation": next, "best_times": best_times,
		"coins": new_coins, "eggs": new_eggs, "pets": new_pets, "speed_level": new_speed,
	}))
	file.flush()
	var result := file.get_error()
	file.close()
	if result != OK:
		return result
	result = DirAccess.rename_absolute(temporary, path)
	if result == OK:
		generation = next
		coins = new_coins
		eggs = new_eggs
		pets = new_pets
		speed_level = new_speed
	return result
