extends SceneTree
## Abre a cena principal e confere mapa, cursor e câmera com entrada simulada.
## Precisa de janela: com --headless, as coordenadas do mouse são inválidas.
## Uso: godot --path . -s tests/Scenes/map_and_camera_test.gd

var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	var main: Node = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(main)
	await _frames(2)

	var terrain: TileMapLayer = main.get_node("World/Terrain")
	var world: Node2D = main.get_node("World")
	var camera: Camera2D = main.get_node("Camera")
	var cell_info: Label = main.get_node("%CellInfo")
	var bounds: Rect2 = world.Bounds

	_check(terrain.get_used_cells().size() == 40 * 40, "todas as células são desenhadas")
	_check(camera.position.is_equal_approx(bounds.get_center()), "a câmera começa no centro")

	await _move_mouse(Vector2(900, 250))
	var cell := terrain.local_to_map(terrain.get_local_mouse_position())
	_check(cell_info.text.contains("(%d, %d)" % [cell.x, cell.y]), "a célula sob o cursor é informada")
	_check(world.get_node("Cursor").visible, "a célula sob o cursor fica em destaque")

	var under_cursor := world.get_global_mouse_position()
	await _press(_wheel(MOUSE_BUTTON_WHEEL_UP))
	_check(camera.zoom.x > 1.0, "a roda do mouse aproxima")
	_check(world.get_global_mouse_position().distance_to(under_cursor) < 0.1,
			"o zoom mantém o ponto sob o cursor")

	for i in 40:
		await _press(_wheel(MOUSE_BUTTON_WHEEL_DOWN))
	_check(is_equal_approx(camera.zoom.x, camera.MinZoom), "o zoom respeita o mínimo")

	for step: Array in [[KEY_D, Vector2.RIGHT], [KEY_A, Vector2.LEFT], [KEY_W, Vector2.UP], [KEY_S, Vector2.DOWN]]:
		var before := camera.position
		await _hold(step[0], 5)
		_check((camera.position - before).normalized().is_equal_approx(step[1]),
				"a tecla %s move a câmera" % OS.get_keycode_string(step[0]))

	camera.PanSpeed = 1000000.0
	await _hold(KEY_D, 5)
	_check(is_equal_approx(camera.position.x, bounds.end.x), "a câmera para na borda do mapa")

	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check(condition: bool, description: String) -> void:
	print("%s: %s" % ["ok" if condition else "FALHOU", description])
	if not condition:
		_failures += 1


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _move_mouse(position: Vector2) -> void:
	var event := InputEventMouseMotion.new()
	event.position = position
	event.global_position = position
	Input.parse_input_event(event)
	await _frames(3)


func _wheel(button: MouseButton) -> InputEventMouseButton:
	var event := InputEventMouseButton.new()
	event.button_index = button
	event.position = root.get_mouse_position()
	event.global_position = event.position
	return event


func _press(event: InputEventMouseButton) -> void:
	event.pressed = true
	Input.parse_input_event(event)
	await _frames(2)


func _hold(keycode: Key, frames: int) -> void:
	var event := InputEventKey.new()
	event.physical_keycode = keycode
	event.pressed = true
	Input.parse_input_event(event)
	await _frames(frames)
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	await _frames(2)
