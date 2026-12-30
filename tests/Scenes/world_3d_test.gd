extends "map_and_camera_test.gd"
## Abre a cena principal com o mundo em 3D e confere que ele mostra e obedece à mesma partida que o 2D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/world_3d_test.gd -- --mundo=1

const CELL := 1.75


func _run() -> void:
	# Sem placa de vídeo o 3D é lento; só interessa desenhar no fim.
	RenderingServer.render_loop_enabled = false
	var main: Node = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(main)
	await _frames(2)
	_check(root.disable_3d, "a tela de abertura não gasta com o 3D")
	await _press_button(main, "Nova Partida")
	main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(main, "Feminino")
	await _press_button(main, "Embarcar")
	_check(root.disable_3d, "a história também não gasta com o 3D")
	for scene in 5:
		main.get_node("UI/Story").Next()
		await _frames(32)
	var stage: Node3D = main.get_node("Stage")
	var camera: Camera3D = root.get_camera_3d()
	_check(stage.visible and not root.disable_3d and camera != null, "o mundo em 3D aparece")
	_check(not main.get_node("World").visible and not main.get_node("Colony").visible, "o 2D sai de cena")
	_check(not main.get_node("Sky/Weather").IsFlat, "a chuva cai no espaço, e não sobre a tela")
	await _frames(10)
	var people := _people(stage)
	_check(people.size() == 4, "as quatro pessoas estão a bordo")
	_check(people.all(func(p: Node3D) -> bool: return p.position.y < 0.6 and p.position.y > -0.2), "todos pisam no convés")
	await _tap(KEY_SPACE)
	await _click(_center(_button(main, "Começar")))

	await _frames(60)
	var founder: Node3D = _people(stage)[0]
	for cell: Vector2 in [Vector2(35, 67), Vector2(37, 64), Vector2(38, 62)]:
		await _walk_to(camera, founder, cell, 100)
	await _press_button(main, "Escolher o lugar do acampamento")
	await _click(camera.unproject_position(Vector3(38 * CELL, founder.position.y, 59 * CELL)))
	await _frames(5)
	_check(_button(main, "Escolher o lugar do acampamento") == null, "clicar no chão escolhe o lugar do acampamento")
	_check(await _walk_to(camera, founder, Vector2(36, 65), 150), "clicar no chão leva o fundador até a célula")

	await _tap(KEY_SPACE)
	for turn: int in [0, 1]:
		if turn == 1:
			await _hold(KEY_Q, 40)
		for step: Array in [[KEY_D, Vector2.RIGHT], [KEY_A, Vector2.LEFT], [KEY_W, Vector2.UP], [KEY_S, Vector2.DOWN]]:
			var before: Vector3 = camera.Focus
			await _hold(step[0], 12)
			var moved := camera.unproject_position(camera.Focus) - camera.unproject_position(before)
			_check(moved.normalized().dot(step[1]) > 0.7,
					"com a câmera %s, a tecla %s move a câmera" % ["girada" if turn else "no lugar", OS.get_keycode_string(step[0])])

	await _tap(KEY_F)
	await _frames(60)
	_check(camera.Focus.distance_to(founder.position) < 3.0, "a tecla F volta ao fundador")

	var angle: float = camera.Turn
	await _drag(Vector2(120, 0), MOUSE_BUTTON_MIDDLE)
	_check(not is_equal_approx(camera.Turn, angle), "o botão do meio gira")
	angle = camera.Turn
	var focus: Vector3 = camera.Focus
	await _drag(Vector2(240, 0))
	_check(is_equal_approx(camera.Turn, angle) and camera.Focus.distance_to(focus) > 3.0, "o botão direito arrasta, sem girar")
	var turn_button := _center(main.find_child("Camera_turn_left", true, false))
	await _move_mouse(turn_button)
	var hold := _wheel(MOUSE_BUTTON_LEFT)
	hold.position = turn_button
	hold.global_position = turn_button
	await _press(hold)
	await _frames(15)
	_check(absf(camera.Turn - angle) > 5.0, "o botão da tela gira enquanto está apertado")
	await _click(turn_button)
	angle = camera.Turn
	await _frames(15)
	_check(is_equal_approx(camera.Turn, angle), "e para quando o jogador solta")
	await _tap(KEY_F)
	await _frames(60)

	var near := camera.position.distance_to(founder.position)
	for i in 30:
		await _press(_wheel(MOUSE_BUTTON_WHEEL_DOWN))
	await _frames(30)
	var far := camera.position.distance_to(founder.position)
	_check(far > near and far < 90.0, "a roda do mouse afasta até o limite")
	for i in 60:
		await _press(_wheel(MOUSE_BUTTON_WHEEL_UP))
	await _frames(40)
	_check(camera.position.distance_to(founder.position) < 7.0, "a roda do mouse aproxima até ver a pessoa")
	RenderingServer.force_draw()
	_check(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME) > 10000, "a cena é desenhada")

	var size := root.get_visible_rect().size
	var resting := camera.position
	await _move_mouse(Vector2(size.x - 1, size.y / 2))
	await _frames(12)
	_check(camera.unproject_position(resting - camera.basis.z * 6.0).x < size.x / 2 - 20, "a borda da tela leva a câmera para a direita")

	# Longe do meio da tela, o lugar sob o cursor não sai dele enquanto a câmera se afasta.
	var cursor := size * Vector2(0.7, 0.65)
	await _move_mouse(cursor)
	await _frames(3)
	var wheel := _wheel(MOUSE_BUTTON_WHEEL_DOWN)
	wheel.position = cursor
	var way := camera.project_ray_normal(cursor)
	var under := camera.position + way * ((founder.position.y + 1.0 - camera.position.y) / way.y)
	for i in 5:
		await _press(wheel.duplicate())
	await _frames(40)
	_check(camera.unproject_position(under).distance_to(cursor) < 25.0, "o zoom do 3D mantém o ponto sob o cursor")

	var place := founder.position
	await _tap(KEY_ESCAPE)
	await _press_button(main, "Opções")
	await _press_button(main, "2D")
	_check(main.get_node("World").visible and not stage.visible and root.disable_3d, "o jogador volta ao 2D no meio da partida")
	_check(main.get_node("Sky/Weather").IsFlat, "e a chuva volta para a tela")
	await _press_button(main, "3D leve")
	_check(stage.visible and not main.get_node("World").visible, "e troca de novo para o 3D")
	_check(founder.position.is_equal_approx(place), "a partida é a mesma dos dois jeitos")
	await _press_button(main, "2D")

	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _people(stage: Node) -> Array:
	return stage.find_children("*", "Skeleton3D", true, false).map(_body)


func _body(node: Node) -> Node3D:
	while node.get_script() == null:
		node = node.get_parent()
	return node


## Clica no chão até o fundador chegar. Um coelho que passe bem ali recebe o clique, e então é preciso clicar de novo.
func _walk_to(camera: Camera3D, founder: Node3D, cell: Vector2, frames: int) -> bool:
	for attempt in 4:
		await _click(camera.unproject_position(Vector3(cell.x * CELL, founder.position.y, cell.y * CELL)))
		await _frames(frames)
		if Vector2(founder.position.x, founder.position.z).distance_to(cell * CELL) < 1.0:
			return true
	return false
