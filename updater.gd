extends Node

signal status_changed

const CHANNEL := "https://raw.githubusercontent.com/8006169054/Egg_Run/android-downloads/update.json"
const APK_PREFIX := "https://raw.githubusercontent.com/8006169054/Egg_Run/"
const MAX_APK_SIZE := 90 * 1024 * 1024
const APK_MIME := "application/vnd.android.package-archive"

var status := ""
var busy := false
var awaiting_permission := false
var apk_path := ""
var expected_hash := ""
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
		set_status("자동 업데이트는 안드로이드에서 사용할 수 있어요.")
		return
	busy = true
	set_status("새 버전을 확인하고 있어요…")
	request.download_file = ""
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
	await download_update(update)


func read_manifest(payload: String) -> Dictionary:
	var data: Variant = JSON.parse_string(payload)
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


func download_update(update: Dictionary) -> void:
	var activity: Variant = android_activity()
	if activity == null:
		finish("휴대폰의 설치 기능을 열 수 없어요.")
		return
	var files: Variant = activity.getFilesDir()
	if files == null:
		finish("업데이트를 저장할 위치를 열 수 없어요.")
		return
	var storage: String = files.getAbsolutePath()
	apk_path = storage.path_join("egg-run-update.apk")
	expected_hash = update["sha256"]
	if valid_apk():
		open_installer()
		return
	var partial := apk_path + ".part"
	request.download_file = partial
	request.body_size_limit = MAX_APK_SIZE
	request.timeout = 180.0
	set_status("새 버전을 내려받고 있어요…")
	if request.request(update["url"]) != OK:
		finish("다운로드를 시작하지 못했어요.")
		return
	var response: Array = await request.request_completed
	if response[0] != HTTPRequest.RESULT_SUCCESS or response[1] != 200:
		DirAccess.remove_absolute(partial)
		finish("다운로드가 중단됐어요. 인터넷 연결을 확인해 주세요.")
		return
	if FileAccess.get_sha256(partial) != expected_hash:
		DirAccess.remove_absolute(partial)
		finish("설치 파일을 확인하지 못했어요. 다시 내려받아 주세요.")
		return
	if DirAccess.rename_absolute(partial, apk_path) != OK:
		DirAccess.remove_absolute(partial)
		finish("설치 파일을 저장하지 못했어요.")
		return
	open_installer()


func valid_apk() -> bool:
	return not apk_path.is_empty() and not expected_hash.is_empty() and FileAccess.file_exists(apk_path) and FileAccess.get_sha256(apk_path) == expected_hash


func android_activity() -> Variant:
	var runtime := Engine.get_singleton("AndroidRuntime")
	return runtime.getActivity() if runtime != null else null


func can_request_install(activity: Variant) -> bool:
	var version := JavaClassWrapper.wrap("android.os.Build$VERSION")
	if version.SDK_INT < 26:
		return true
	return activity.getPackageManager().canRequestPackageInstalls() == true


func open_installer() -> void:
	var activity: Variant = android_activity()
	if activity == null:
		finish("휴대폰의 설치 기능을 열 수 없어요.")
		return
	var intent_class := JavaClassWrapper.wrap("android.content.Intent")
	var intent: Variant = intent_class.Intent()
	if not can_request_install(activity):
		var uri_class := JavaClassWrapper.wrap("android.net.Uri")
		intent.setAction("android.settings.MANAGE_UNKNOWN_APP_SOURCES")
		intent.setData(uri_class.parse("package:" + str(activity.getPackageName())))
		awaiting_permission = true
		finish("이 앱의 설치를 허용한 뒤 돌아와 주세요.")
		activity.startActivity(intent)
		if JavaClassWrapper.get_exception() != null:
			awaiting_permission = false
			finish("설정에서 이 앱의 설치를 허용한 뒤 다시 눌러 주세요.")
		return
	var provider := JavaClassWrapper.wrap("androidx.core.content.FileProvider")
	var file_class := JavaClassWrapper.wrap("java.io.File")
	var authority := str(activity.getPackageName()) + ".fileprovider"
	var uri: Variant = provider.getUriForFile(activity, authority, file_class.File(apk_path))
	if uri == null or JavaClassWrapper.get_exception() != null:
		finish("설치 파일을 안드로이드에 전달하지 못했어요.")
		return
	intent.setAction(intent_class.ACTION_VIEW)
	intent.setDataAndType(uri, APK_MIME)
	intent.addFlags(intent_class.FLAG_GRANT_READ_URI_PERMISSION)
	activity.startActivity(intent)
	if JavaClassWrapper.get_exception() != null:
		finish("안드로이드 설치 화면을 열 수 없어요.")
	else:
		finish("설치 화면에서 업데이트를 확인해 주세요.")


func retry_after_permission() -> void:
	if not awaiting_permission:
		return
	awaiting_permission = false
	var activity: Variant = android_activity()
	if activity != null and can_request_install(activity) and valid_apk():
		open_installer()
	else:
		finish("설치를 허용하면 업데이트를 계속할 수 있어요.")


func set_status(text: String) -> void:
	status = text
	status_changed.emit()


func finish(text: String) -> void:
	busy = false
	set_status(text)
