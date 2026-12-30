extends SceneTree
## Abre a cena principal e confere mapa, tempo, fundador e câmera com entrada simulada.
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
	var cell_info: Label = main.find_child("CellInfo", true, false)
	var clock: Label = main.find_child("Clock", true, false)
	var bounds: Rect2 = world.Bounds

	_check(terrain.get_used_cells().size() == 80 * 80, "todas as células são desenhadas")
	var title: Control = main.get_node("UI/Title")
	_check(not clock.is_visible_in_tree(), "na tela de abertura os painéis da partida não aparecem")
	_check(title.visible and not world.visible, "a tela de abertura cobre a ilha, que não é desenhada")
	await _press_button(main, "Nova Partida")
	main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(main, "Feminino")
	await _press_button(main, "Embarcar")
	_check(_button(main, "Começar") == null, "a história e a chegada de barco vêm antes da apresentação")
	_check(not world.visible and not title.visible, "a história toma o lugar da tela de abertura, e a ilha espera sem ser desenhada")
	_check(not world.get_node("Cursor").visible, "o destaque da célula some durante a chegada")
	await _tap(KEY_ESCAPE)
	await _frames(2)
	_check(world.visible, "Esc pula a história e mostra a ilha")
	_check(clock.text.contains("08:00"), "a partida espera o jogador começar")
	await _click(_button(main, "Começar").get_global_rect().get_center())
	_check(_button(main, "Começar") == null, "o botão Começar fecha a apresentação")
	var names := main.find_children("*", "Label", true, false).map(func(label: Label) -> String: return label.text)
	_check(names.any(func(text: String) -> bool: return text.begins_with("Teresa (você)")), "o fundador tem o nome que o jogador escolheu")

	await _move_mouse(Vector2(800, 330))
	_check(cell_info.text != "", "a célula sob o cursor é informada")
	_check(world.get_node("Cursor").visible, "a célula sob o cursor fica em destaque")

	await _tap(KEY_SPACE)
	await _frames(90)
	var paused_at := clock.text
	var resting := camera.position
	await _frames(60)
	_check(clock.text == paused_at, "Espaço pausa o tempo")

	await _tap(KEY_1)
	for cell: Vector2i in [Vector2i(36, 67), Vector2i(37, 64), Vector2i(38, 62)]:
		await _click(terrain.get_global_transform_with_canvas() * terrain.map_to_local(cell))
		await _frames(150)
	await _press_button(main, "Escolher o lugar do acampamento")
	await _click(terrain.get_global_transform_with_canvas() * terrain.map_to_local(Vector2i(38, 59)))
	await _frames(5)
	_check(_button(main, "Escolher o lugar do acampamento") == null, "clicar no chão escolhe o lugar do acampamento")
	resting = camera.position
	await _tap(KEY_3)
	await _click(terrain.get_global_transform_with_canvas() * terrain.map_to_local(Vector2i(42, 59)))
	await _frames(90)
	_check(clock.text != paused_at, "a tecla 3 faz o tempo correr")
	_check(camera.position.x > resting.x + 50.0, "clicar leva o fundador até a célula, com a câmera")

	await _tap(KEY_SPACE)
	await _frames(60)
	var home := camera.position
	for step: Array in [[KEY_D, Vector2.RIGHT], [KEY_A, Vector2.LEFT], [KEY_W, Vector2.UP], [KEY_S, Vector2.DOWN]]:
		var before := camera.position
		await _hold(step[0], 20)
		_check((camera.position - before).normalized().dot(step[1]) > 0.9,
				"a tecla %s move a câmera" % OS.get_keycode_string(step[0]))

	await _hold(KEY_D, 30)
	var away := camera.position
	await _frames(30)
	_check(camera.position.is_equal_approx(away), "a câmera fica onde o jogador a deixou")
	await _tap(KEY_F)
	await _frames(90)
	_check(camera.position.distance_to(home) < away.distance_to(home) / 2.0, "a tecla F volta ao fundador")

	await _drag(Vector2(-100000, 0))
	_check(is_equal_approx(camera.position.x, bounds.end.x), "a câmera arrastada para na borda do mapa")

	await _drag(Vector2(300, 0))
	var under_cursor := world.get_global_mouse_position()
	var zoom_before := camera.zoom.x
	await _press(_wheel(MOUSE_BUTTON_WHEEL_UP))
	await _frames(60)
	_check(camera.zoom.x > zoom_before, "a roda do mouse aproxima")
	_check(world.get_global_mouse_position().distance_to(under_cursor) < 0.1,
			"o zoom mantém o ponto sob o cursor")
	for i in 40:
		await _press(_wheel(MOUSE_BUTTON_WHEEL_DOWN))
	await _frames(90)
	_check(is_equal_approx(camera.zoom.x, camera.MinZoom), "o zoom respeita o mínimo")

	await _check_edge(camera)
	await _check_menu(main, clock)
	await _check_sound(main)
	await _check_detail(main, camera)

	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O mouse na borda da tela leva a câmera para aquele lado, também em pausa; longe da borda, ela fica.
func _check_edge(camera: Camera2D) -> void:
	var size := root.get_visible_rect().size
	for side: Array in [[Vector2(1, size.y / 2), Vector2.LEFT], [Vector2(size.x - 1, size.y / 2), Vector2.RIGHT],
			[Vector2(size.x / 2, 1), Vector2.UP], [Vector2(size.x / 2, size.y - 1), Vector2.DOWN]]:
		await _move_mouse(size / 2)
		var before := camera.position
		await _frames(10)
		_check(camera.position.is_equal_approx(before), "longe da borda, a câmera fica parada")
		await _move_mouse(side[0])
		await _frames(20)
		_check((camera.position - before).normalized().dot(side[1]) > 0.9, "a borda da tela leva a câmera para %s" % side[1])
	await _move_mouse(size / 2)


func _check_menu(main: Node, clock: Label) -> void:
	await _tap(KEY_1)
	await _tap(KEY_ESCAPE)
	_check(_button(main, "Voltar ao jogo") != null, "Esc abre o menu")
	var stopped_at := clock.text
	await _frames(120)
	_check(clock.text == stopped_at, "o menu para o tempo")

	await _press_button(main, "Salvar partida")
	var first := _button_starting(main, "1. ")
	var was_used := not first.text.contains("Espaço vazio")
	await _click(_center(first))
	if was_used:
		_check(_button(main, "Gravar por cima") != null, "gravar por cima pede confirmação")
		await _press_button(main, "Gravar por cima")
	_check(_button(main, "Voltar ao jogo") == null, "salvar fecha o menu")

	await _tap(KEY_ESCAPE)
	await _press_button(main, "Salvar partida")
	await _click(_center(_button_starting(main, "1. Ano ")))
	_check(_button(main, "Gravar por cima") != null, "um espaço usado pede confirmação")
	await _press_button(main, "Cancelar")
	await _tap(KEY_ESCAPE)

	await _press_button(main, "Opções")
	var hud: Control = main.get_node("UI/Hud")
	await _press_button(main, "Muito grande")
	_check(hud.scale.x > 1.2, "o texto grande aumenta os painéis")
	_check(hud.get_global_rect().is_equal_approx(root.get_visible_rect()), "os painéis continuam ocupando a tela")
	await _click(_center(main.find_child("TextSize0", true, false)))
	_check(is_equal_approx(hud.scale.x, 1.0), "o tamanho normal volta")
	await _tap(KEY_ESCAPE)

	await _press_button(main, "Carregar partida")
	await _click(_center(main.find_child("Load_partida", true, false)))
	_check(_button(main, "Carregar") != null, "trocar de partida pede confirmação")
	await _press_button(main, "Carregar")
	_check(main.find_child("Clock", true, false).is_visible_in_tree(), "a partida carregada abre")

	await _tap(KEY_ESCAPE)
	await _press_button(main, "Menu inicial")
	_check(_button_starting(main, "Continuar") != null, "o menu inicial oferece continuar")
	await _click(_center(_button_starting(main, "Continuar")))
	_check(clock.is_visible_in_tree(), "Continuar abre a última partida")


func _check_detail(main: Node, camera: Camera2D) -> void:
	var details: Node2D = main.get_node("World/Details")
	var zoom := camera.zoom
	camera.zoom = Vector2.ONE * 0.4
	await _frames(3)
	_check(not details.visible, "de longe, o capim some")
	var far: float = Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME)
	camera.zoom = Vector2.ONE
	await _frames(3)
	_check(details.visible, "de perto, o capim volta")
	_check(far < Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME), "o mapa inteiro custa menos do que a vista de perto")
	camera.zoom = zoom
	await _frames(3)


func _check_sound(main: Node) -> void:
	_check(main.get_node("Sound/Music").playing, "a chegada começa com música")
	_check(main.get_node("Sound/sea").playing, "o mar se ouve na ilha")
	var was_muted := AudioServer.is_bus_mute(0)
	await _tap(KEY_M)
	_check(AudioServer.is_bus_mute(0) != was_muted, "a tecla M silencia tudo")
	await _tap(KEY_M)
	_check(AudioServer.is_bus_mute(0) == was_muted, "a tecla M devolve o som")

	var slider: HSlider = main.find_child("MusicVolume", true, false)
	var volume := slider.value
	var bus := AudioServer.get_bus_index("Musica")
	slider.value = 0.25
	_check(is_equal_approx(db_to_linear(AudioServer.get_bus_volume_db(bus)), 0.25), "o controle muda o volume da música")
	var saved := ConfigFile.new()
	saved.load("user://preferencias.cfg")
	_check(is_equal_approx(saved.get_value("som", "musica"), 0.25), "o volume fica guardado")
	slider.value = volume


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


func _tap(keycode: Key) -> void:
	await _hold(keycode, 1)


func _button(main: Node, text: String) -> Button:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.text == text and button.is_visible_in_tree():
			return button
	return null


func _button_starting(main: Node, text: String) -> Button:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.text.begins_with(text) and button.is_visible_in_tree():
			return button
	return null


func _center(control: Control) -> Vector2:
	return control.get_global_transform_with_canvas() * (control.size / 2.0)


func _press_button(main: Node, text: String) -> void:
	var button := _button(main, text)
	_check(button != null, "o botão %s aparece" % text)
	if button != null:
		await _click(_center(button))
		await _frames(2)


func _click(position: Vector2) -> void:
	await _move_mouse(position)
	for pressed: bool in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = pressed
		event.position = position
		event.global_position = position
		Input.parse_input_event(event)
		await _frames(2)


func _drag(relative: Vector2, with := MOUSE_BUTTON_RIGHT) -> void:
	await _move_mouse(Vector2(640, 330))
	var button := InputEventMouseButton.new()
	button.button_index = with
	button.pressed = true
	button.position = root.get_mouse_position()
	button.global_position = button.position
	Input.parse_input_event(button)
	await _frames(2)
	var motion := InputEventMouseMotion.new()
	motion.position = root.get_mouse_position()
	motion.global_position = motion.position
	motion.relative = relative
	Input.parse_input_event(motion)
	await _frames(2)
	button = button.duplicate()
	button.pressed = false
	Input.parse_input_event(button)
	await _frames(2)
