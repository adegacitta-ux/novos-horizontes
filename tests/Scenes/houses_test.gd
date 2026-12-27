extends SceneTree
## O clima de cada casa na coluna dos moradores, a mágoa no painel da pessoa e o clima no painel da moradia, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/houses_test.gd

const SAVE := "teste-casas"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.41-dia-41.json"

const CELL := 1.75
const HOME := Vector2i(18, 21)

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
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
		await _check_list()
		await _check_grudge()
		await _check_home()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_list() -> void:
	await _open()
	_hud.SetColumns(false, false)
	await _frames(2)
	_press("Moradores")
	await _frames(4)
	_press("Casas")
	await _frames(4)
	var rows := _rows()
	_check(rows.size() == 5, "uma linha por casa: %d" % rows.size())
	_check(_sees("De bem com a vida: ") and _sees(", desde o dia "), "cada linha diz como a casa está, por quê e desde quando")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var frame: Control = _hud.find_child("PeopleTabs", true, false).get_parent().get_parent()
		_check(_is_inside(frame), "com o texto %.1f, a lista cabe na tela" % scale)


func _check_grudge() -> void:
	_press("Clara")
	await _frames(6)
	_check(_sees("Jorge guarda uma mágoa. No dia 40, Clara ficou com o único machado"), "a mágoa aparece antes da briga, com o fato e o dia")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		_check(_is_inside(_button("Fechar")) and _is_inside(_button("Fechar").get_parent().get_parent().get_parent()), "com o texto %.1f, o painel da pessoa cabe na tela" % scale)
	_press("Fechar")
	await _frames(4)
	_press("Pessoas")
	await _frames(4)
	_check(_rows().is_empty() and _sees("Ana, "), "a lista volta a ser por pessoa")


func _check_home() -> void:
	await _click_at(HOME, 20, 0.6)
	_check(_sees("Vazia agora. ") or _sees("Tem gente dentro agora. "), "o painel da moradia diz o clima da casa")
	_press("Fechar")
	await _frames(3)


func _rows() -> Array[Node]:
	return _main.find_children("House*", "Button", true, false).filter(func(row: Button) -> bool: return row.is_visible_in_tree() and row.name != "HousesTab")


func _is_inside(control: Control) -> bool:
	return control != null and root.get_visible_rect().grow(1).encloses(control.get_global_rect())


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
