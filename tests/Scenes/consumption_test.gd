extends SceneTree
## A vila que gasta mais: o fogo de cada casa, a roupa, a praga na lavoura e o que o guia explica, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/consumption_test.gd

const SAVE := "teste-consumo"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.51-dia-302.json"

const CELL := 1.75

var _main: Node
var _hud: Node
var _saved: Dictionary
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	_saved = JSON.parse_string(FileAccess.get_file_as_string(SAMPLE))["game"]
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		await _set_mode(mode)
		print("--- ", mode)
		await _check_field()
		await _check_guide()
		await _check_night()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _set_mode("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_field() -> void:
	await _open()
	var sick: Dictionary = _saved["buildings"].filter(func(b: Dictionary) -> bool: return b.get("crop") != null and b["crop"].get("pest", 0) > 0)[0]
	await _click_at(Vector2i(sick["position"]["x"], sick["position"]["y"]), 0, 0.1)
	_check(_sees("Lagartas") and _sees("Há lagartas nas folhas"), "o canteiro com praga diz o que está acontecendo")
	await _fits("Catar as lagartas", "o painel do canteiro")
	_press("Catar as lagartas")
	await _frames(3)
	var button := _button("Catar as lagartas")
	_check(button != null and button.disabled and button.text.contains("Você já está nisso."), "o fundador cata as lagartas pelo painel")
	_hud.SetColumns(false, true)
	_press("Fechar")
	await _frames(6)
	_check(_sees("Há lagartas no milho, e elas passam de um canteiro para outro."), "e o aviso fica à vista enquanto elas estão lá")


func _check_guide() -> void:
	await _open()
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	for lesson: Array in [["O fogo de cada casa", "uma barraca gasta 8 por noite, e uma casa de madeira e pedra, 5"], ["Roupa que se gasta", "O remendo é feito na bancada, com 1 pele"]]:
		_press(lesson[0])
		await _frames(4)
		_check(_sees(lesson[1]), "o guia explica: %s" % lesson[0])


## O dia acaba, as casas tiram a lenha do estoque, e a fogueira mostra a conta.
func _check_night() -> void:
	await _open()
	var camp := Vector2i(_saved["camp"]["x"], _saved["camp"]["y"])
	await _click_at(camp, 4, 0.2)
	_check(_sees("O fogo das casas gasta") and _sees(" por noite"), "a fogueira diz quanto as casas gastam por noite")
	_press("Fechar")
	_main.call("SetSpeed", 2)
	for i in 400:
		await _frames(5)
		if _button("Prometer") != null:
			_press("Prometer")
			_main.call("SetSpeed", 2)
		if _clock().contains("21:"):
			break
	_main.call("SetSpeed", 0)
	await _frames(3)
	_check(_clock().contains("21:"), "a noite chega")
	_hud.OpenStock(2)
	await _frames(6)
	_check(_sees("Fogo nas casas"), "as contas do estoque mostram a madeira que as casas queimaram")


func _clock() -> String:
	return _hud.find_child("Clock", true, false).text


func _set_mode(mode: String) -> void:
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press(mode)
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


## Com o texto no maior tamanho e no normal, o botão e o quadro dele cabem na tela.
func _fits(text: String, what: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var button := _button(text)
		_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, what])


func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(5)


## Clica em um ponto acima do chão de uma célula: pixels no 2D, metros no 3D.
func _click_at(cell: Vector2i, height: float, meters: float) -> void:
	_main.call("SetSpeed", 0)
	var at: Vector2
	if root.get_camera_3d() == null:
		var terrain: TileMapLayer = _main.get_node("World/Terrain")
		_main.get_node("Camera").call("ShowPlace", terrain.map_to_local(cell))
		await _frames(60)
		at = terrain.get_global_transform_with_canvas() * terrain.map_to_local(cell) - Vector2(0, height)
	else:
		var camera := root.get_camera_3d()
		camera.FollowSpeed = 1000.0
		camera.call("Look", 45.0, 38.0, 18.0)
		camera.call("ShowPlace", Vector3(cell.x * CELL, 1.0, cell.y * CELL))
		await _frames(20)
		at = camera.unproject_position(Vector3(cell.x * CELL, meters, cell.y * CELL))
	RenderingServer.render_loop_enabled = true
	var motion := InputEventMouseMotion.new()
	motion.position = at
	motion.global_position = at
	Input.parse_input_event(motion)
	await _frames(3)
	for pressed: bool in [true, false]:
		var click := InputEventMouseButton.new()
		click.button_index = MOUSE_BUTTON_LEFT
		click.pressed = pressed
		click.position = at
		click.global_position = at
		Input.parse_input_event(click)
		await _frames(2)
	RenderingServer.render_loop_enabled = false
	await _frames(3)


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
