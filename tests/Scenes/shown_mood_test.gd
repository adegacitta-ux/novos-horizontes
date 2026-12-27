extends SceneTree
## O humor de quem lidera e o das crianças: o painel diz como estão e por quê, e o corpo mostra, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/shown_mood_test.gd [-- pasta para guardar imagens]

const SAVE := "teste-humor-a-vista"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.49-dia-100.json"
const FOUNDER := 1
const ELISA := 6
const SON := 15

var _main: Node
var _hud: Node
var _folder := ""
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	_folder = ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(_folder)
	_write(_mourn)
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		await _open()
		await _tap(KEY_ESCAPE)
		_press("Opções")
		await _frames(3)
		_press(mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		print("--- ", mode)
		await _check_panels(mode)

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(_folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Elisa, mulher de quem lidera e mãe de Ronan, morreu há uma hora.
func _mourn(game: Dictionary) -> void:
	for person: Dictionary in game["people"]:
		if int(person["id"]) == ELISA:
			person.merge({"health": 0, "diedAt": game["minute"] - 60, "deathCause": "Food"}, true)
		elif int(person["id"]) in [FOUNDER, SON]:
			person["stress"] = 6900


func _check_panels(mode: String) -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(20)
	if _button("Ainda não") != null:
		_press("Ainda não")
		await _frames(6)
	_main.call("SetSpeed", 0)
	_main.find_child("Camera_founder", true, false).pressed.emit()
	_hud.OpenPerson(FOUNDER)
	await _frames(6)
	_check(_sees("De luto. Quem dá as ordens é você") and _sees("Luto por Elisa"), "o painel de quem lidera diz como ele está e por quê")
	_check(not _sees("Muito trabalho, pouco lazer"), "quem lidera não reclama das ordens que o jogador dá")
	await _picture("fundador-" + mode)
	_hud.OpenPerson(SON)
	await _frames(6)
	_check(_sees("De luto. Criança sente a casa em que vive") and _sees("Luto por Elisa"), "o painel do filho também")
	await _picture("filho-" + mode)
	_press("Ver no mapa")
	await _tap(KEY_ESCAPE)
	for i in 8:
		_main.find_child("Camera_zoom_in", true, false).pressed.emit()
	await _picture("filho-corpo-" + mode)
	var shown: Array = Array(_main.get_node("Colony").Bearings())
	_check(shown.has("%d;Sad" % FOUNDER) and shown.has("%d;Sad" % SON), "o corpo dos dois mostra a tristeza")
	await _tap(KEY_ESCAPE)


func _picture(title: String) -> void:
	if OS.get_cmdline_user_args().is_empty():
		return
	RenderingServer.render_loop_enabled = true
	await _frames(40)
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(OS.get_cmdline_user_args()[0].path_join(title + ".png"))
	RenderingServer.render_loop_enabled = false


## Grava a partida de exemplo, com o que o teste mudar nela.
func _write(change: Callable) -> void:
	var saved: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(SAMPLE))
	change.call(saved["game"])
	var file := FileAccess.open(_folder.path_join(SAVE + ".json"), FileAccess.WRITE)
	file.store_string(RegEx.create_from_string("(\\d)\\.0\\b").sub(JSON.stringify(saved), "$1", true))
	file.close()


func _until(condition: Callable, limit: int) -> bool:
	for i in limit:
		if condition.call():
			return true
		await _frames(1)
	return condition.call()


func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(5)


func _press(text: String) -> void:
	var button := _button(text)
	_check(button != null, "há um botão %s" % text)
	if button != null:
		if button.toggle_mode:
			button.button_pressed = true
		button.pressed.emit()


## O primeiro botão à vista cujo texto começa assim.
func _button(text: String) -> Button:
	for button: Button in _main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and button.text.begins_with(text):
			return button
	return null


func _sees(text: String) -> bool:
	for kind: String in ["Label", "RichTextLabel"]:
		for label: Control in _main.find_children("*", kind, true, false):
			if label.is_visible_in_tree() and label.get("text").contains(text):
				return true
	return false


func _tap(key: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = key
		event.physical_keycode = key
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _check(condition: bool, what: String) -> void:
	print("%s %s" % ["ok    " if condition else "FALHOU", what])
	if not condition:
		_failures += 1
