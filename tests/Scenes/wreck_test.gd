extends SceneTree
## A promessa para quem vem depois e o casco na praia: a conversa, a tábua, o painel e a palavra quebrada, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/wreck_test.gd

const SAVE := "teste-casco"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.33-dia-18.json"

const CELL := 1.75
const WRECK := Vector2i(17, 35)
const BOARD := Vector2i(16, 34)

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
		await _check_vow()
		await _check_wreck()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_vow() -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(5)
	_check(_hud.IsDialogOpen and _sees("O que esta vila promete?"), "na noite calma, a vila pergunta o que promete")
	for option: String in ["Deixar mata de pé", "Guardar o casco", "Receber quem chega", "Ninguém com fome", "Ainda não"]:
		_check(_button(option) != null, "a escolha %s está à vista" % option)
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		var screen := root.get_visible_rect().grow(1)
		var outside: Array = []
		for button: Button in _hud.find_children("*", "Button", true, false):
			if button.is_visible_in_tree() and button.text in ["Deixar mata de pé", "Ainda não"] and not screen.encloses(button.get_global_rect()):
				outside.append(button.text)
		_check(outside.is_empty(), "com o texto %.1f, as respostas cabem na tela %s" % [scale, outside])
	_press("Guardar o casco")
	await _frames(5)
	_check(not _hud.IsDialogOpen, "respondida, a conversa fecha")
	await _click_at(BOARD, 18, 0.9)
	_check(_sees("A promessa da vila") and _sees("fica onde parou"), "a tábua, junto do casco, mostra as palavras gravadas")


func _check_wreck() -> void:
	await _click_at(WRECK, 12, 0.5)
	_check(_sees("O casco do Constância") and _sees("16 de 16"), "o casco abre um painel com a madeira das tábuas")
	_press("Desmontar o casco")
	await _frames(5)
	_check(_hud.IsDialogOpen and _sees("quebra essa palavra"), "quebrar a promessa pede confirmação")
	_press("Deixar o casco")
	await _frames(5)
	_check(_button("Desmontar o casco") != null, "sem confirmar, o casco fica")
	_press("Desmontar o casco")
	await _frames(5)
	for button: Button in _main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and button.text == "Desmontar":
			button.pressed.emit()
			break
	await _frames(5)
	_check(_sees("O grupo está tirando as tábuas"), "confirmado, o grupo começa a desmontar")
	await _click_at(BOARD, 18, 0.9)
	_check(_sees("A palavra não valeu mais"), "a tábua conta que a promessa foi quebrada")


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
