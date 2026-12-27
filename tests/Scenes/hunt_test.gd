extends SceneTree
## A caça em etapas e a trilha dos lobos: o painel, as pegadas, o trabalho do fundador e o guia, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/hunt_test.gd

const SAVE := "teste-caca"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.45-dia-13.json"

const CELL := 1.75
const DEN := Vector2i(13, 10)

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
		await _check_trail()
		await _check_hunt()
		await _check_knowledge()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A toca abre o painel da trilha, que diz quem a conhece e o que isso adianta, e manda o fundador ler as pegadas.
func _check_trail() -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(25)
	await _click_at(DEN, 14, 0.9)
	_check(_sees("Trilha dos lobos") and _sees("Pegadas frescas: os lobos vêm nesta noite."), "o clique na toca abre o painel da trilha, com o que as pegadas dizem")
	_check(_sees("Conhece bem") and _sees("Amanhã à noite") and _sees("Toca"), "ele mostra quem a conhece, a véspera e onde fica a toca")
	_check(_sees("de cada 10 agora") and not _sees("10 de cada 10"), "a lança tem uma chance, e nunca certeza")
	var button := _button("Seguir as pegadas")
	_check(button != null and button.disabled and button.text.contains("Você já está seguindo."), "o mesmo clique põe o fundador na trilha")
	await _fits("Seguir as pegadas", "o painel da trilha")
	_check(await _see_all(["Seguindo a trilha dos lobos", "Lendo as pegadas dos lobos"], 400, 3), "ele anda pela trilha e para, lendo o chão")


## A caça passa por todas as etapas, e o bicho abatido fica no chão até a faca terminar.
func _check_hunt() -> void:
	await _open()
	var prey := {}
	for animal: Dictionary in _animals():
		if animal["kind"] == "Rabbit" and prey.is_empty():
			prey = animal
	await _click_at(Vector2i(prey["position"]["x"], prey["position"]["y"]), 4, 0.15)
	_check(_button("Caçar mesmo assim") != null, "com dois coelhos na ilha, o jogo pergunta antes")
	_press("Caçar mesmo assim")
	await _frames(3)
	var steps := ["Chegando perto do coelho, sem barulho", "Esperando a hora de acertar o coelho", "Atacando o coelho", "Separando a carne e a pele do coelho"]
	_check(await _see_all(steps, 3000, 1), "a caça passa pela aproximação, pela espera, pelo golpe e pela faca")
	_check(await _see_all(["Trazendo a caça"], 300, 1), "só depois da faca a carne vai para o estoque")
	_main.call("SetSpeed", 0)


## O guia explica a caça e os lobos com as regras novas.
func _check_knowledge() -> void:
	_press("História")
	await _frames(4)
	_press("Conhecimento")
	await _frames(6)
	_press("Lobos")
	await _frames(4)
	_check(_sees("Uma lança ajuda, mas não é garantia"), "o guia diz que a lança não é garantia")
	_press("Caça")
	await _frames(4)
	_check(_sees("Quem caça chega abaixado"), "e explica as etapas da caça")


func _animals() -> Array:
	return JSON.parse_string(FileAccess.get_file_as_string(SAMPLE))["game"]["animals"]


## Deixa o jogo correr até ter visto cada um dos textos ao menos uma vez.
func _see_all(texts: Array, limit: int, speed: int) -> bool:
	var missing := texts.duplicate()
	_main.call("SetSpeed", speed)
	for i in limit:
		await _frames(1)
		for text: String in missing.duplicate():
			if _sees(text):
				missing.erase(text)
		if missing.is_empty():
			break
	if not missing.is_empty():
		print("       faltou ver: ", missing)
	return missing.is_empty()


## Com o texto no maior tamanho e no normal, o botão e o quadro dele cabem na tela.
func _fits(text: String, what: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var button := _button(text)
		_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, what])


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
