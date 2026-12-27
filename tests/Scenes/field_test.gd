extends SceneTree
## A primeira lavoura: o painel do canteiro, o trabalho do fundador nela, a linha em Prioridades e o guia, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/field_test.gd

const SAVE := "teste-lavoura"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.44-dia-37.json"

const CELL := 1.75
const FIELD := Vector2i(22, 26)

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
		await _check_field()
		await _check_priorities()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O canteiro abre o próprio painel, que diz o que a terra pede; com o fundador junto, a semente entra e o painel conta o resto do ano.
func _check_field() -> void:
	await _open()

	# Deixa cada um ir para o seu quadrado; antes disso há gente na frente do lugar do clique.
	_main.call("SetSpeed", 1)
	await _frames(25)
	await _click_at(FIELD, 0, 0.1)
	_check(_sees("Lavoura") and _sees("É tempo de revirar a terra para semear."), "o clique no canteiro abre o painel, com o que fazer agora")
	_check(_sees("Terra revirada") and _sees("Trabalhando") and _sees("Clara, Fábio e Glória"), "ele mostra o quanto já foi feito e quem trabalha")
	_check(_sees("Última colheita") and _sees("45 de comida"), "e o que a última colheita deu")
	await _fits("Revirar a terra", "o painel da lavoura")
	_press("Revirar a terra")
	await _frames(3)
	var button := _button("Revirar a terra")
	_check(button != null and button.disabled and button.text.contains("Você já está nisso."), "o fundador entra no trabalho pelo painel")
	_main.call("SetSpeed", 3)
	for i in 60:
		await _frames(10)

		# Às 10h Fábio faz um pedido, e o jogo para até a resposta.
		if _button("Prometer") != null:
			_press("Prometer")
			_main.call("SetSpeed", 3)
		if _sees("Deve render"):
			break
	_main.call("SetSpeed", 0)
	await _frames(3)
	_check(_sees("O milho cresce e fica maduro em 6 dias, no dia 43."), "semeada a terra, o painel diz quando o milho amadurece")
	_check(_sees("76%, bom") and _sees("34 de comida"), "e o vigor vira a colheita que se espera")
	await _fits("Regar", "o painel do milho")


## A linha da lavoura entra nas prioridades, e o guia explica o ano dela.
func _check_priorities() -> void:
	_press("Trabalho")
	await _frames(6)
	_check(_sees("vigor de 76%"), "as prioridades têm a linha da lavoura, com o vigor")
	await _fits("Alta", "o quadro das prioridades")
	_press("Trabalho")
	await _frames(3)
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	_press("A lavoura")
	await _frames(4)
	_check(_sees("Um canteiro dá uma colheita por ano."), "o guia explica o ano da lavoura")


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
