extends SceneTree
## O casamento junto da fogueira, a gravidez e a adoção: o aviso, as posturas, o painel e a escolha, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/family_test.gd

const SAVE := "teste-familia"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.46-dia-34.json"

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
	_write(func(_game: Dictionary) -> void: pass)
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
		await _check_wedding()
		await _check_pregnancy()
		await _check_adoption()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(_folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## No fim da tarde o aviso chama, sem parar o tempo; os dois dão as mãos, se abraçam, e quem foi bate palmas.
func _check_wedding() -> void:
	_write(func(_game: Dictionary) -> void: pass)
	await _open()
	_main.call("SetSpeed", 2)
	_check(await _until(func() -> bool: return _sees("Casamento de Bento e Clara"), 200), "o aviso conta do casamento na hora em que ele começa")
	_check(_button("Ir ver") != null and not _hud.IsBlocking, "dá para ir ver, e o jogo não para")
	_press("Ir ver")
	var seen := {}
	for i in 900:
		await _frames(1)
		for pose: String in _main.get_node("Colony").call("ShownPoses"):
			seen[pose] = true
		if seen.has("vow") and seen.has("hug") and (seen.has("clap_0") or seen.has("clap_1")):
			break
	_check(seen.has("vow") and seen.has("hug"), "os dois dão as mãos e se abraçam")
	_check(seen.has("clap_0") or seen.has("clap_1"), "quem foi ver bate palmas")
	_check(_sees("se casaram junto da fogueira"), "o aviso conta quantas pessoas foram")
	_main.call("SetSpeed", 0)


## O painel da pessoa diz que ela espera um filho e quanto falta.
func _check_pregnancy() -> void:
	_write(func(_game: Dictionary) -> void: pass)
	await _open()
	_main.call("SetSpeed", 0)
	_hud.OpenPerson(2)
	await _frames(6)
	_check(_sees("Espera um filho: faltam"), "o painel de Ana diz quanto falta para nascer")
	await _tap(KEY_ESCAPE)


## Uma criança sem família: a pergunta à família de quem lidera, com os botões dentro da tela no maior texto.
func _check_adoption() -> void:
	_write(func(game: Dictionary) -> void:
		var child: Dictionary = game["people"][1].duplicate(true)
		child.merge({"id": 90, "name": "Rosa", "birthDay": game["people"][1]["birthDay"] + 252, "isWoman": true, "parentIds": [], "isVisitor": true, "expecting": null, "order": null, "coins": 0}, true)
		child.erase("ageFromDay")
		game["visitors"].append(child)
		game["adoptionId"] = 90
		game["pendingDilemma"] = "Adoption")
	await _open()
	await _frames(10)
	_check(_sees("Rosa, ") and _sees("não tem para onde ir"), "a pergunta diz quem é a criança e de onde veio")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		for text: String in ["Adotar", "Agora não"]:
			var button := _button(text)
			_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, text])
	_press("Adotar")
	await _frames(6)
	_hud.OpenPerson(90)
	await _frames(6)
	_check(_sees("Adoção: "), "depois do sim, o painel dela diz quem a adotou")
	await _tap(KEY_ESCAPE)
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	_press("Filhos e adoção")
	await _frames(4)
	_check(_sees("Qualquer casal pode adotar"), "o guia explica a gravidez e a adoção")
	await _tap(KEY_ESCAPE)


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
