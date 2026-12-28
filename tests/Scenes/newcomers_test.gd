extends SceneTree
## Quem recebe o barco na praia, o filho levado para conhecer a ilha e a placa da rua, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/newcomers_test.gd

const SAVE := "teste-chegadas"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.47-dia-69.json"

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
		await _check_greeting()
		await _check_outing()
		await _check_street()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O aviso do barco diz quem vai receber e só leva a câmera quando se pede; na praia, os dois se cumprimentam.
func _check_greeting() -> void:
	await _open()
	_main.call("SetSpeed", 2)
	_check(await _until(func() -> bool: return _sees("Um barco vem para cá, e Bento vai receber"), 300), "o aviso do barco diz quem vai receber")
	_check(_button("Ir ver") != null and not _hud.IsBlocking, "dá para ir ver, e o jogo não para")
	_hud.OpenPerson(3)
	await _frames(6)
	_check(await _until(func() -> bool: return _sees("Esperando o barco na praia"), 2400), "ele espera na praia")
	_check(_sees("Motivo: já conhece quem vem"), "e o jogo diz por que é ele")
	_press("Fechar")
	await _frames(10)
	_press("Ir ver")
	var seen := {}
	for i in 2400:
		await _frames(1)
		for pose: String in _main.get_node("Colony").call("ShownPoses"):
			seen[pose] = true
		_answer()
		if _sees("Dia 69: Bento foi à praia rever quem já conhecia"):
			break
	_check(seen.has("hug") and seen.has("vow") and (seen.has("talk_0") or seen.has("talk_1")), "abraça quem já conhecia, dá a mão aos outros e conversa")
	_check(_sees("Dia 69: Bento foi à praia rever quem já conhecia"), "o aviso conta como foi")
	_main.call("SetSpeed", 0)


## No mesmo dia, Ana leva Ronan a um lugar que ele não conhecia.
func _check_outing() -> void:
	await _open()
	_main.call("SetSpeed", 2)
	_check(await _until(func() -> bool: return _sees("Levando Ronan para conhecer") or _sees("Mostrando Ronan"), 2400), "a lista diz que Ana leva o filho e aonde")
	_check(await _until(func() -> bool: return _sees("Dia 69: Ana levou Ronan para ver"), 900), "e o aviso conta a primeira vez dele")
	_main.call("SetSpeed", 0)


## A placa diz de quem é o nome da rua, e o guia explica as duas novidades.
func _check_street() -> void:
	await _open()
	await _click_at(Vector2(26.6, 20.6), 22, 0.75)
	_check(_sees("Rua Fundador") and _sees("Nome dado"), "a placa conta de quem é o nome da rua")
	await _tap(KEY_ESCAPE)
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	_press("A rua da vila")
	await _frames(4)
	_check(_sees("é a trilha calçada mais pisada da vila"), "o guia explica a rua")
	await _tap(KEY_ESCAPE)


func _until(condition: Callable, limit: int) -> bool:
	for i in limit:
		if condition.call():
			return true
		_answer()
		await _frames(1)
	return condition.call()


## As perguntas do dia param o tempo: responde e segue.
func _answer() -> void:
	for text: String in ["Manter as folgas", "Agora não"]:
		if _button(text) != null:
			_button(text).pressed.emit()
			_main.call("SetSpeed", 2)


func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	_hud.SetColumns(true, true)
	await _frames(5)


## Clica em um ponto acima do chão de uma célula: pixels no 2D, metros no 3D.
func _click_at(cell: Vector2, height: float, meters: float) -> void:
	_main.call("SetSpeed", 0)
	var at: Vector2
	if root.get_camera_3d() == null:
		var terrain: TileMapLayer = _main.get_node("World/Terrain")
		_main.get_node("Camera").call("ShowPlace", _flat(terrain, cell))
		await _frames(60)
		at = terrain.get_global_transform_with_canvas() * _flat(terrain, cell) - Vector2(0, height)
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


## O centro de uma posição entre células, no desenho em 2D.
func _flat(terrain: TileMapLayer, cell: Vector2) -> Vector2:
	var start := terrain.map_to_local(Vector2i.ZERO)
	return start + (terrain.map_to_local(Vector2i(1, 0)) - start) * cell.x + (terrain.map_to_local(Vector2i(0, 1)) - start) * cell.y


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
