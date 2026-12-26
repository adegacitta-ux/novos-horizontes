extends SceneTree
## Partidas de outra versão e danificadas, no menu: o jogo diz o que houve antes de abrir outra no lugar.
## Uso: godot --path . -s tests/Scenes/saves_menu_test.gd [-- --fotos=pasta]

const FOLDER := "user://saves/"
const SAMPLES := "res://tests/Domain.Tests/Infrastructure/OldSaves/"
const FILES: Array[String] = ["partida.json", "partida-2.json", "partida-2.json.bak"]

var _main: Node
var _failures := 0
var _photos := ""


func _initialize() -> void:
	for argument in OS.get_cmdline_user_args():
		if argument.begins_with("--fotos="):
			_photos = argument.trim_prefix("--fotos=")
	_run()


func _run() -> void:
	for file in FILES:
		if FileAccess.file_exists(FOLDER + file):
			print("Já há partidas em %s; o teste não mexe nelas." % FOLDER)
			quit(1)
			return

	DirAccess.make_dir_recursive_absolute(FOLDER)
	_write("partida-2.json.bak", FileAccess.get_file_as_string(SAMPLES + "0.26-dia-90.json"))
	_write("partida-2.json", "")
	await create_timer(1.1).timeout
	var newer := FileAccess.get_file_as_string(SAMPLES + "0.27-dia-90.json")
	newer = newer.replace('"kind":"Arrival"', '"kind":"FatoDoFuturo"').replace('{"version":3,', '{"version":3,"gameVersion":"0.99",')
	_write("partida.json", newer)

	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(20)
	await _choose("Continuar")
	_check(_has_text("outra versão do jogo"), "Continuar avisa que a partida mais nova é de outra versão")
	_check(not _main.get_node("UI/Title").visible or _button("Continuar mesmo assim") != null, "e espera a escolha")
	await _photo("continuar")
	await _choose("Cancelar")

	await _choose("Carregar Partida")
	var other: Button = _main.find_child("Load_partida", true, false)
	_check(other.disabled and other.text.contains("0.99"), "a lista diz a versão da partida que não abre aqui")
	var copy: Button = _main.find_child("Load_partida-2", true, false)
	_check(not copy.disabled and copy.text.contains("cópia anterior"), "a lista diz que a outra é uma cópia")
	await _photo("carregar")
	copy.grab_focus()
	copy.pressed.emit()
	await _frames(20)
	_check(_has_text("Esta é a cópia anterior, do dia 90"), "ao abrir a cópia, o jogo diz de que dia ela é")
	await _photo("copia")
	_check(FileAccess.get_file_as_string(FOLDER + "partida.json") == newer, "a partida de outra versão continua intacta")
	_check(Array(DirAccess.get_files_at(FOLDER)).any(func(f: String) -> bool: return f.begins_with("antes-")), "uma cópia de antes da atualização fica guardada")

	for file in FILES:
		DirAccess.remove_absolute(FOLDER + file)
	for file in DirAccess.get_files_at(FOLDER):
		if file.begins_with("antes-7-"):
			DirAccess.remove_absolute(FOLDER + file)
	print("Partidas no menu: %d falha(s)." % _failures)
	quit(1 if _failures > 0 else 0)


func _write(file: String, text: String) -> void:
	FileAccess.open(FOLDER + file, FileAccess.WRITE).store_string(text)


func _photo(name: String) -> void:
	await _frames(30)
	if _photos != "":
		root.get_texture().get_image().save_png(_photos.path_join(name + ".png"))


func _choose(text: String) -> void:
	var button := _button(text)
	_check(button != null, "há o botão %s" % text)
	if button != null:
		button.pressed.emit()
	await _frames(15)


func _button(text: String) -> Button:
	for button: Button in _main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and (button.text == text or button.find_children("*", "Label", true, false).any(func(l: Label) -> bool: return l.text == text)):
			return button
	return null


func _has_text(part: String) -> bool:
	return _main.find_children("*", "Label", true, false).any(
		func(label: Label) -> bool: return label.is_visible_in_tree() and label.text.contains(part))


func _check(condition: bool, description: String) -> void:
	print(("ok: " if condition else "FALHOU: ") + description)
	if not condition:
		_failures += 1


func _frames(count: int) -> void:
	for i in count:
		await process_frame
