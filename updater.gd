extends Node

signal status_changed

const CHANNEL := "https://raw.githubusercontent.com/8006169054/Egg_Run/android-downloads/update.json"
const APK_PREFIX := "https://raw.githubusercontent.com/8006169054/Egg_Run/"

var status := ""
var busy := false
var request: HTTPRequest


func _ready() -> void:
	request = HTTPRequest.new()
	request.use_threads = true
	request.max_redirects = 0
	add_child(request)


func check_for_update() -> void:
	if busy:
		return
	if not OS.has_feature("android"):
		set_status("업데이트 확인은 안드로이드에서 사용할 수 있어요.")
		return
	busy = true
	set_status("새 버전을 확인하고 있어요…")
	request.body_size_limit = 8192
	request.timeout = 20.0
	var url := CHANNEL + "?t=" + str(int(Time.get_unix_time_from_system()))
	if request.request(url) != OK:
		finish("인터넷 연결을 확인한 뒤 다시 눌러 주세요.")
		return
	var response: Array = await request.request_completed
	if response[0] != HTTPRequest.RESULT_SUCCESS or response[1] != 200:
		finish("버전을 확인할 수 없어요. 인터넷 연결을 확인해 주세요.")
		return
	var update := read_manifest(response[3].get_string_from_utf8())
	if update.is_empty():
		finish("업데이트 정보를 읽을 수 없어요. 잠시 뒤 다시 시도해 주세요.")
		return
	if int(update["version_code"]) <= int(ProjectSettings.get_setting("application/updates/version_code")):
		finish("이미 최신 버전이에요.")
		return
	if OS.shell_open(update["url"]) != OK:
		finish("브라우저를 열 수 없어요.")
		return
	finish("브라우저에서 새 버전을 내려받을 수 있어요.")


func read_manifest(payload: String) -> Dictionary:
	var parser := JSON.new()
	if parser.parse(payload) != OK:
		return {}
	var data: Variant = parser.data
	if not data is Dictionary:
		return {}
	var code: Variant = data.get("version_code")
	var url: Variant = data.get("url")
	var digest: Variant = data.get("sha256")
	if typeof(code) != TYPE_FLOAT or not is_finite(code) or code < 1 or code > 2100000000 or floorf(code) != code:
		return {}
	if not url is String or not digest is String:
		return {}
	var apk_pattern := RegEx.create_from_string("^" + APK_PREFIX.replace(".", "\\.") + "[0-9a-f]{40}/[A-Za-z0-9_-]+(?:\\.[A-Za-z0-9_-]+)*\\.apk$")
	var hex_pattern := RegEx.create_from_string("^[0-9a-f]{64}$")
	if apk_pattern.search(url) == null or hex_pattern.search(digest) == null:
		return {}
	return data


func set_status(text: String) -> void:
	status = text
	status_changed.emit()


func finish(text: String) -> void:
	busy = false
	set_status(text)
