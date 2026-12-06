extends Control
## The Hearthwick launcher. It reads manifest.json of the latest release (published by .github/workflows/release.yml),
## downloads this platform's build when it is newer than the one installed, checks its sha256, unpacks it and starts
## the game. The game lives in the launcher's user folder (Linux ~/.local/share/Hearthwick Launcher, macOS
## ~/Library/Application Support/Hearthwick Launcher, Windows %APPDATA%\Hearthwick Launcher) under game/.
##
## macOS: the launcher downloads with its own HTTP client, so the build carries no quarantine flag and Gatekeeper
## never checks it; Godot ad-hoc signed it, which is all Apple Silicon needs. Only the launcher itself, when it came
## from a browser, needs "Open Anyway" once (or install it from Terminal: see the releases repository's README).

## where the builds are. Flags after `--`: --releases=<url> points the launcher elsewhere (a local test server),
## --play starts the game as soon as it is ready, --shot=<png> saves the window once (tests)
const RELEASES := "https://github.com/slimmii/hearthwick-releases/releases"
const PLATFORMS := {"Linux": "linux-x86_64", "Windows": "windows-x86_64", "macOS": "macos-universal"}

enum Step { CHECKING, DOWNLOADING, INSTALLING, READY, FAILED }

var _step := Step.CHECKING
var _releases := RELEASES
var _auto_play := false
var _shot := ""
var _platform := ""
var _base := ""          # the launcher's user folder
var _latest := {}        # manifest.json of the latest release
var _installed := {}     # manifest.json of the build on disk ({} when none)
var _entry := {}         # _latest.files[_platform]
var _progress := 0.0     # 0..1, written by the install thread too
var _thread: Thread
var _http: HTTPRequest

var _title: Label
var _status: Label
var _detail: Label
var _bar: ProgressBar
var _play: Button
var _retry: Button
var _t := 0.0


func _ready() -> void:
	_platform = PLATFORMS.get(OS.get_name(), "")
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--releases="):
			_releases = arg.trim_prefix("--releases=").trim_suffix("/")
		elif arg == "--play":
			_auto_play = true
		elif arg.begins_with("--shot="):
			_shot = arg.trim_prefix("--shot=")
	_base = OS.get_user_data_dir()
	_installed = _read_json(_base.path_join("installed.json"))
	_build_ui()
	_http = HTTPRequest.new()
	_http.use_threads = true
	_http.timeout = 20.0
	_http.download_chunk_size = 1 << 20
	_http.request_completed.connect(_on_request_completed)
	add_child(_http)
	_check()


func _exit_tree() -> void:
	if _thread and _thread.is_started():
		_thread.wait_to_finish()


func _process(delta: float) -> void:
	_t += delta
	match _step:
		Step.DOWNLOADING:
			var got := _http.get_downloaded_bytes()
			var size: int = _entry.get("size", 0)
			_progress = float(got) / size if size > 0 else 0.0
			_bar.value = _progress
			_detail.text = "%s of %s" % [_mb(got), _mb(size)]
		Step.INSTALLING:
			_bar.value = _progress
	queue_redraw()
	if _shot != "" and _t > 1.0 and (_step == Step.READY or _step == Step.FAILED or (_step == Step.DOWNLOADING and _progress > 0.4)):
		get_viewport().get_texture().get_image().save_png(_shot)
		print("[launcher] screenshot ", _shot)
		_shot = ""


# --- the steps -------------------------------------------------------------------------------------------------

func _check() -> void:
	_set_step(Step.CHECKING, "Looking for the latest version…", _installed_text())
	if _platform == "":
		_fail("Hearthwick has no build for %s." % OS.get_name(), false)
		return
	_http.download_file = ""
	var err := _http.request(_releases + "/latest/download/manifest.json", ["User-Agent: HearthwickLauncher", "Cache-Control: no-cache"])
	if err != OK:
		_offline("Could not start the request (%s)." % error_string(err))


func _on_request_completed(result: int, code: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
	if _step == Step.CHECKING:
		if result != HTTPRequest.RESULT_SUCCESS or code != 200:
			_offline("Could not reach GitHub (%s)." % (_result_text(result) if result != HTTPRequest.RESULT_SUCCESS else "HTTP %d" % code))
			return
		var parsed = JSON.parse_string(body.get_string_from_utf8())
		if typeof(parsed) != TYPE_DICTIONARY or not parsed.get("files", {}).has(_platform):
			_offline("The latest release has no build for this computer.")
			return
		_latest = parsed
		_entry = _latest.files[_platform]
		if _installed.get("version", "") == _latest.version and _game_exists():
			_ready_to_play("Up to date: %s" % _latest.version, _built_text(_latest))
		else:
			_download()
	elif _step == Step.DOWNLOADING:
		if result != HTTPRequest.RESULT_SUCCESS or code != 200:
			DirAccess.remove_absolute(_zip_path())
			_offline("The download failed (%s)." % (_result_text(result) if result != HTTPRequest.RESULT_SUCCESS else "HTTP %d" % code))
			return
		_set_step(Step.INSTALLING, "Installing %s…" % _latest.version, "Checking the download")
		_progress = 0.0
		_thread = Thread.new()
		_thread.start(_install.bind(_latest.duplicate(true)))


func _download() -> void:
	var what := "Updating to %s" % _latest.version if _game_exists() else "Downloading Hearthwick %s" % _latest.version
	_set_step(Step.DOWNLOADING, what + "…", "")
	DirAccess.make_dir_recursive_absolute(_base)
	_http.download_file = _zip_path()
	var url := "%s/download/%s/%s" % [_releases, _latest.version.uri_encode(), _entry.file.uri_encode()]
	var err := _http.request(url, ["User-Agent: HearthwickLauncher"])
	if err != OK:
		_offline("Could not start the download (%s)." % error_string(err))


## Runs on a thread: verify, unpack into staging/, swap it in for game/, remember what is installed.
func _install(manifest: Dictionary) -> void:
	var entry: Dictionary = manifest.files[_platform]
	var zip_path := _zip_path()
	var err := ""
	if _sha256(zip_path) != entry.sha256:
		err = "The download is damaged (checksum mismatch). Try again."
	else:
		var staging := _base.path_join("staging")
		_remove_tree(staging)
		err = _unzip(zip_path, staging, entry.run)
		if err == "":
			var game := _base.path_join("game")
			_remove_tree(game)
			if DirAccess.dir_exists_absolute(game):
				err = "Could not replace the old version. Is Hearthwick still running?"
			elif DirAccess.rename_absolute(staging, game) != OK:
				err = "Could not move the new version into place."
			else:
				if OS.get_name() == "macOS":  # belt and braces: nothing here should carry it
					OS.execute("xattr", ["-dr", "com.apple.quarantine", game])
				var f := FileAccess.open(_base.path_join("installed.json"), FileAccess.WRITE)
				f.store_string(JSON.stringify(manifest, "  "))
				f.close()
	DirAccess.remove_absolute(zip_path)
	_install_done.call_deferred(err, manifest)


func _install_done(err: String, manifest: Dictionary) -> void:
	_thread.wait_to_finish()
	_thread = null
	if err != "":
		_fail(err, true)
		return
	_installed = manifest
	_ready_to_play("Ready: %s" % manifest.version, _built_text(manifest))


func _offline(why: String) -> void:
	if _game_exists():
		_ready_to_play("Playing offline: %s" % _installed.get("version", "?"), why)
		_retry.visible = true
	else:
		_fail(why, true)


func _ready_to_play(status: String, detail: String) -> void:
	_set_step(Step.READY, status, detail)
	print("[launcher] ", status)
	_play.disabled = false
	_play.grab_focus()
	if _auto_play:
		_on_play.call_deferred()


func _fail(why: String, can_retry: bool) -> void:
	_set_step(Step.FAILED, "Something went wrong", why)
	printerr("[launcher] failed: ", why)
	_retry.visible = can_retry


func _on_play() -> void:
	var path := _game_executable()
	_gpu_workarounds()
	var pid := OS.create_process(path, [])
	if pid <= 0:
		_fail("Could not start %s." % path, true)
		return
	get_tree().quit()


## The game inherits the launcher's environment, so this is where a GPU that needs the renderer told something
## before it starts gets it (the game's own scripts run only after the renderer is up). On a Mac with Intel graphics
## the game renders through MoltenVK (Vulkan on Metal), which by default puts every allocation in a placement MTLHeap;
## the Intel drivers of older Macs (Haswell: HD 5000, Iris, Iris Pro) refuse such a heap and the game aborts at
## start. MoltenVK already leaves heaps alone on AMD for the same kind of reason, so do the same for Intel. Apple
## Silicon renders with Godot's Metal driver (no MoltenVK), and Windows and Linux never get here: nothing changes there.
## The Info.plist of the game says the same for a start from Finder (export_presets.cfg, additional_plist_content).
func _gpu_workarounds() -> void:
	if OS.get_name() != "macOS" or OS.has_environment("MVK_CONFIG_USE_MTLHEAP"):
		return
	var gpu := "%s %s" % [RenderingServer.get_video_adapter_vendor(), RenderingServer.get_video_adapter_name()]
	if "intel" in gpu.to_lower():
		OS.set_environment("MVK_CONFIG_USE_MTLHEAP", "0")
		print("[launcher] %s: MoltenVK without MTLHeap" % gpu.strip_edges())


# --- files -----------------------------------------------------------------------------------------------------

func _zip_path() -> String:
	return _base.path_join("download.zip")


func _game_executable() -> String:
	var run: String = _installed.get("files", {}).get(_platform, {}).get("run", "")
	var path := _base.path_join("game").path_join(run)
	if run.ends_with(".app"):
		path = path.path_join("Contents/MacOS").path_join(run.get_basename())
	return path


func _game_exists() -> bool:
	return not _installed.is_empty() and FileAccess.file_exists(_game_executable())


func _sha256(path: String) -> String:
	var f := FileAccess.open(path, FileAccess.READ)
	if f == null:
		return ""
	var ctx := HashingContext.new()
	ctx.start(HashingContext.HASH_SHA256)
	var length := f.get_length()
	while f.get_position() < length:
		ctx.update(f.get_buffer(4 << 20))
		_progress = 0.3 * f.get_position() / length
	return ctx.finish().hex_encode()


func _unzip(zip_path: String, dest: String, run: String) -> String:
	var zip := ZIPReader.new()
	if zip.open(zip_path) != OK:
		return "Could not open the download."
	var names := zip.get_files()
	for i in names.size():
		var item: String = names[i]
		_progress = 0.3 + 0.7 * (i + 1) / names.size()
		if item.begins_with("/") or ".." in item.split("/"):
			continue
		var out := dest.path_join(item)
		if item.ends_with("/"):
			DirAccess.make_dir_recursive_absolute(out)
			continue
		DirAccess.make_dir_recursive_absolute(out.get_base_dir())
		var f := FileAccess.open(out, FileAccess.WRITE)
		if f == null:
			zip.close()
			return "Could not write %s." % out
		f.store_buffer(zip.read_file(item))
		f.close()
		if _is_executable(item, run):
			FileAccess.set_unix_permissions(out, 493)  # 0755
	zip.close()
	return ""


## Godot's zip reader drops the unix modes, so give back the executable bit where it matters.
func _is_executable(item: String, run: String) -> bool:
	if OS.get_name() == "Windows":
		return false
	var file := item.get_file()
	return item == run or "/Contents/MacOS/" in item or file == "createdump" \
		or file.ends_with(".dylib") or file.ends_with(".so") or ".so." in file


func _remove_tree(path: String) -> void:
	var d := DirAccess.open(path)
	if d == null:
		return
	d.include_hidden = true
	for f in d.get_files():
		d.remove(f)
	for sub in d.get_directories():
		_remove_tree(path.path_join(sub))
	DirAccess.remove_absolute(path)


func _read_json(path: String) -> Dictionary:
	if not FileAccess.file_exists(path):
		return {}
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
	return parsed if typeof(parsed) == TYPE_DICTIONARY else {}


# --- text ------------------------------------------------------------------------------------------------------

func _installed_text() -> String:
	return "Installed: %s" % _installed.version if _installed.has("version") else "Not installed yet"


func _built_text(m: Dictionary) -> String:
	var built: String = m.get("built", "")
	return "Built %s" % built.replace("T", " ").trim_suffix("Z").left(16) + " UTC" if built != "" else ""


func _result_text(result: int) -> String:
	match result:
		HTTPRequest.RESULT_CANT_CONNECT, HTTPRequest.RESULT_CANT_RESOLVE, HTTPRequest.RESULT_CONNECTION_ERROR:
			return "no connection"
		HTTPRequest.RESULT_TIMEOUT:
			return "timed out"
		HTTPRequest.RESULT_TLS_HANDSHAKE_ERROR:
			return "secure connection failed"
		HTTPRequest.RESULT_DOWNLOAD_FILE_CANT_OPEN, HTTPRequest.RESULT_DOWNLOAD_FILE_WRITE_ERROR:
			return "could not write the file"
	return "error %d" % result


func _mb(bytes: int) -> String:
	return "%.0f MB" % (bytes / 1048576.0)


# --- the window ------------------------------------------------------------------------------------------------

const INK := Color("4a3426")
const PAPER := Color("fbf3e2")
const ACCENT := Color("d9553f")


func _set_step(step: Step, status: String, detail: String) -> void:
	_step = step
	_status.text = status
	_detail.text = detail
	_bar.visible = step == Step.DOWNLOADING or step == Step.INSTALLING
	_play.disabled = true
	_retry.visible = false


func _build_ui() -> void:
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _box(PAPER, 18, Color("8a5a3b"), 3))
	card.position = Vector2(110, 196)
	card.size = Vector2(500, 214)
	add_child(card)

	var col := VBoxContainer.new()
	col.add_theme_constant_override("separation", 8)
	card.add_child(col)

	_title = _label("Hearthwick", 40, INK)
	col.add_child(_title)
	_status = _label("", 18, INK)
	col.add_child(_status)
	_bar = ProgressBar.new()
	_bar.max_value = 1.0
	_bar.show_percentage = false
	_bar.custom_minimum_size = Vector2(0, 16)
	_bar.add_theme_stylebox_override("background", _box(Color("eadcc0"), 8))
	_bar.add_theme_stylebox_override("fill", _box(Color("7cc46a"), 8))
	col.add_child(_bar)
	_detail = _label("", 14, Color("7a6150"))
	col.add_child(_detail)

	var row := HBoxContainer.new()
	row.alignment = BoxContainer.ALIGNMENT_CENTER
	row.add_theme_constant_override("separation", 12)
	row.size_flags_vertical = Control.SIZE_EXPAND_FILL
	col.add_child(row)
	_retry = _button("Try again", Color("b9a184"))
	_retry.pressed.connect(_check)
	row.add_child(_retry)
	_play = _button("Play", ACCENT)
	_play.custom_minimum_size = Vector2(180, 48)
	_play.pressed.connect(_on_play)
	row.add_child(_play)


func _label(text: String, size: int, color: Color) -> Label:
	var l := Label.new()
	l.text = text
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", color)
	return l


func _button(text: String, color: Color) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(130, 48)
	b.add_theme_font_size_override("font_size", 20)
	for state in ["normal", "focus"]:
		b.add_theme_stylebox_override(state, _box(color, 14, color.darkened(0.3), 3))
	b.add_theme_stylebox_override("hover", _box(color.lightened(0.12), 14, color.darkened(0.3), 3))
	b.add_theme_stylebox_override("pressed", _box(color.darkened(0.12), 14, color.darkened(0.3), 3))
	b.add_theme_stylebox_override("disabled", _box(Color("d8cbb5"), 14, Color("b9a184"), 3))
	for c in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color"]:
		b.add_theme_color_override(c, Color.WHITE)
	b.add_theme_color_override("font_disabled_color", Color("f3ead9"))
	return b


func _box(color: Color, radius: int, border := Color.TRANSPARENT, width := 0) -> StyleBoxFlat:
	var s := StyleBoxFlat.new()
	s.bg_color = color
	s.set_corner_radius_all(radius)
	s.set_content_margin_all(12)
	if width > 0:
		s.border_color = border
		s.set_border_width_all(width)
	return s


## A little village: sky, two rows of hills, a house with a smoking chimney, a windmill turning.
func _draw() -> void:
	var w := size.x
	var h := size.y
	draw_rect(Rect2(0, 0, w, h), Color("9fd4f2"))
	draw_rect(Rect2(0, h * 0.45, w, h * 0.55), Color("b8e0f5"))
	draw_circle(Vector2(w * 0.86, 62), 30, Color("fff2b8"))
	for c in [Vector2(120, 60), Vector2(430, 90)]:
		var x := fmod(c.x + _t * 6.0, w + 160) - 80
		for o in [Vector2(0, 0), Vector2(26, -10), Vector2(52, 0)]:
			draw_circle(Vector2(x, c.y) + o, 22, Color(1, 1, 1, 0.9))
	_hills(h * 0.42, Color("94cf7f"), 0.011, 22)
	_hills(h * 0.52, Color("7cc46a"), 0.017, 16)
	# a house on the left
	var hx := 18.0
	var hy := h * 0.47
	draw_rect(Rect2(hx, hy, 76, 52), Color("f6e7c8"))
	draw_rect(Rect2(hx, hy, 76, 6), Color("8a5a3b"))
	draw_rect(Rect2(hx + 35, hy, 6, 52), Color("8a5a3b"))
	draw_colored_polygon(PackedVector2Array([Vector2(hx - 10, hy + 4), Vector2(hx + 38, hy - 38), Vector2(hx + 86, hy + 4)]), ACCENT)
	draw_rect(Rect2(hx + 12, hy + 22, 14, 30), Color("7a4a2b"))
	draw_rect(Rect2(hx + 52, hy + 18, 14, 14), Color("8fd0f0"))
	draw_rect(Rect2(hx + 58, hy - 30, 10, 22), Color("9b8b7a"))
	for i in 3:
		var k := fmod(_t * 0.4 + i / 3.0, 1.0)
		draw_circle(Vector2(hx + 63 + sin(k * 6.0) * 6, hy - 34 - k * 40), 4 + k * 6, Color(1, 1, 1, 0.7 * (1.0 - k)))
	# a windmill on the right
	var mx := w - 58.0
	var my := h * 0.42
	draw_colored_polygon(PackedVector2Array([Vector2(mx - 18, my + 70), Vector2(mx - 10, my), Vector2(mx + 10, my), Vector2(mx + 18, my + 70)]), Color("f6e7c8"))
	draw_colored_polygon(PackedVector2Array([Vector2(mx - 14, my + 2), Vector2(mx, my - 14), Vector2(mx + 14, my + 2)]), Color("8a5a3b"))
	var hub := Vector2(mx, my + 4)
	for i in 4:
		var a := _t * 0.8 + i * PI / 2
		var d := Vector2(cos(a), sin(a))
		var n := Vector2(-d.y, d.x)
		draw_line(hub, hub + d * 46, Color("8a5a3b"), 3)
		draw_colored_polygon(PackedVector2Array([hub + d * 12, hub + d * 46, hub + d * 46 + n * 12, hub + d * 12 + n * 12]), Color(1, 1, 1, 0.92))
	draw_circle(hub, 4, Color("5a3a26"))


func _hills(base_y: float, color: Color, freq: float, amp: float) -> void:
	var pts := PackedVector2Array()
	var w := size.x
	pts.append(Vector2(0, size.y))
	var x := 0.0
	while x <= w:
		pts.append(Vector2(x, base_y + sin(x * freq) * amp + sin(x * freq * 2.3 + 1.0) * amp * 0.4))
		x += 12.0
	pts.append(Vector2(w, size.y))
	draw_colored_polygon(pts, color)
