extends SceneTree
## As descobertas do primeiro ano: o papel, o nome no casco e a tábua antiga, que alguém vai ver de perto, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/discoveries_test.gd

const SAVE := "teste-descobertas"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.40-dia-14.json"

const CELL := 1.75
const WRECK := Vector2i(17, 35)
const PAPER := Vector2i(22, 19)
const BOARD := Vector2i(19, 15)

## Na partida gravada, a tábua já foi achada; sem isto, ela espera alguém chegar.
const FOUND := "\"foundAt\":19542,\"personId\":5,"

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	var sample := FileAccess.get_file_as_string(SAMPLE)
	_check(sample.contains(FOUND), "a partida gravada tem a tábua antiga")
	var file := FileAccess.open(folder.path_join(SAVE + ".json"), FileAccess.WRITE)
	file.store_string(sample.replace(FOUND, ""))
	file.close()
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
		await _check_paper()
		await _check_hull()
		await _check_board()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_paper() -> void:
	await _open()
	await _click_at(PAPER, 10, 0.4)
	_check(_sees("O papel dos náufragos") and _sees("Aqui desde o dia 12"), "o papel, junto do fogo, abre o painel dele")
	_press("Ler tudo de novo")
	await _frames(5)
	_check(_hud.IsDialogOpen and _sees("Continuam mandando gente"), "e pode ser lido de novo")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_check(_fits("Continuar"), "com o texto %.1f, a leitura cabe na tela" % scale)
	_press("Continuar")
	await _frames(5)


func _check_hull() -> void:
	await _click_at(WRECK, 12, 0.5)
	_check(_sees("O casco do Constância"), "o casco abre o painel")
	_press("Ler o nome antigo")
	await _frames(5)
	_check(_hud.IsDialogOpen and _sees("Regresso"), "e mostra o nome que havia por baixo da tinta")
	_press("Continuar")
	await _frames(5)


func _check_board() -> void:
	await _click_at(BOARD, 20, 0.6)
	_check(_sees("Uma tábua fincada no chão") and _sees("Ninguém chegou perto ainda"), "de longe, a tábua antiga ainda não conta nada")
	_press("Ir ver")
	_main.call("SetSpeed", 1)
	for i in 80:
		await _frames(15)
		if _sees("achou uma tábua antiga na mata"):
			break
	_check(_sees("achou uma tábua antiga na mata"), "quem chega perto avisa a vila")
	await _click_at(BOARD, 20, 0.6)
	_check(_sees("Seis nomes") and _sees("Dois riscos"), "achada, a tábua mostra os nomes e os invernos")


func _fits(text: String) -> bool:
	var button := _button(text)
	return button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect())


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
