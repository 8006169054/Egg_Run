extends RefCounted

const SLOT_PATH := "user://egg_run_%d.json"
const SCHEMA := 1

var best_times: Dictionary = {}
var generation := 0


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
		if typeof(sequence) != TYPE_FLOAT or sequence < generation or not times is Dictionary:
			continue
		var valid_times := {}
		for key in times:
			var time: Variant = times[key]
			if typeof(time) == TYPE_FLOAT and is_finite(time) and time > 0:
				valid_times[key] = time
		generation = int(sequence)
		best_times = valid_times


func record_clear(level: int, seconds: float) -> Error:
	var key := str(level)
	if best_times.has(key) and best_times[key] <= seconds:
		return OK
	var updated := best_times.duplicate()
	updated[key] = seconds
	var next := generation + 1
	var path := SLOT_PATH % (next % 2)
	var temporary := path + ".tmp"
	var file := FileAccess.open(temporary, FileAccess.WRITE)
	if file == null:
		return FileAccess.get_open_error()
	file.store_string(JSON.stringify({
		"schema": SCHEMA,
		"generation": next,
		"best_times": updated,
	}))
	file.flush()
	var result := file.get_error()
	file.close()
	if result != OK:
		return result
	result = DirAccess.rename_absolute(temporary, path)
	if result == OK:
		generation = next
		best_times = updated
	return result
