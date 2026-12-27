extends SceneTree
## Os lugares que os moradores conhecem: quem conhece a mata e o ponto de pesca, o painel da pessoa e o guia, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/places_test.gd

const SAVE := "teste-lugares"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.43-dia-24.json"

const CELL := 1.75

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(SAMPLE, folder.path_join(SAVE + ".json"))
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
		await _check_places()
		await _check_person()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O painel do lugar diz quem o conhece, e o que ninguém conhece também se diz.
func _check_places() -> void:
	await _open()
	await _click_at(Vector2i(29, 29), 0, 0.1)
	_check(_sees("Pesqueiro de Fábio"), "o ponto de pesca tem o nome de quem o conheceu primeiro")
	_check(_sees("Conhece bem") and _sees("Elisa e Fábio"), "e o painel diz quem o conhece")
	_check(_sees("Aprendendo com Fábio: o Pesqueiro de Fábio"), "Clara está lá, aprendendo com Fábio")
	await _click_at(Vector2i(20, 34), 0, 0.1)
	_check(_sees("ninguém daqui ainda"), "o ponto que ninguém conhece também avisa")
	await _click_at(Vector2i(22, 18), 14, 0.8)
	_check(_sees("Mata antiga") and _sees("Fundador, Ana, Bento e mais 2"), "a mata diz quem a conhece, sem virar uma lista comprida")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		var button := _button("Deixar esta mata em pousio")
		_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, o painel da mata cabe na tela" % scale)


## O painel da pessoa diz o que ela conhece, e o guia explica como se aprende.
func _check_person() -> void:
	_hud.OpenPerson(4)
	await _frames(6)
	_press("Vida")
	await _frames(4)
	_check(_sees("Lugares que conhece") and _sees("Mata menor: conhece bem") and _sees("Pesqueiro de Fábio: já esteve, "), "o painel de Clara diz o que ela conhece")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var frame: Control = _button("Fechar").get_parent().get_parent().get_parent()
		_check(root.get_visible_rect().grow(1).encloses(frame.get_global_rect()), "com o texto %.1f, o painel da pessoa cabe na tela" % scale)
	_press("Fechar")
	await _frames(3)
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	_press("Lugares da ilha")
	await _frames(4)
	_check(_sees("A ilha está toda à vista, mas conhecer um lugar é outra coisa."), "o guia explica como se conhece um lugar")



func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	_hud.SetColumns(true, true)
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
