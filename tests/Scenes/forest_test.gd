extends SceneTree
## A mata: o painel da árvore, o botão do pousio e as idades, do toco à árvore jovem, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/forest_test.gd

const SAVE := "teste-mata"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.31-dia-14.json"

const GROWING := "teste-mata-crescendo"
const GROWING_SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.42-dia-15.json"

const CELL := 1.75
const TREE := Vector2i(16, 27)

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	_write_worn_forest(folder.path_join(SAVE + ".json"))
	DirAccess.copy_absolute(GROWING_SAMPLE, folder.path_join(GROWING + ".json"))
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
		await _check_fallow()
		await _check_ages()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	DirAccess.remove_absolute(folder.path_join(GROWING + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A partida pronta, com metade da madeira de cada árvore já cortada.
func _write_worn_forest(path: String) -> void:
	# Pelo texto, e não pelo JSON do Godot, que troca os números inteiros por decimais.
	var trees := RegEx.create_from_string('("kind":"Tree","position":\\{[^}]*\\},"amount":)\\d+')
	FileAccess.open(path, FileAccess.WRITE).store_string(trees.sub(FileAccess.get_file_as_string(SAMPLE), "${1}4", true))


func _check_fallow() -> void:
	await _open()
	await _click_at(TREE, 14, 0.8)
	_check(_sees("em pé, "), "a árvore diz quanto da mata está em pé")
	_check(_sees("a coleta automática pode vir para cá"), "e que o grupo pode cortar ali")
	_press("Deixar esta mata em pousio")
	await _frames(5)
	_check(_sees("em descanso: a coleta automática vai para a outra mata"), "com um clique, a mata descansa")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		var button := _button("Voltar a coletar nesta mata")
		_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, o botão cabe na tela" % scale)
	_press("Voltar a coletar nesta mata")
	await _frames(5)
	_check(_button("Deixar esta mata em pousio") != null, "outro clique desfaz")


## O toco, a muda e a árvore jovem dizem o que são, quanto falta e o que esperar delas.
func _check_ages() -> void:
	await _open(GROWING)
	await _click_at(Vector2i(17, 25), 2, 0.1)
	_check(_sees("Toco de árvore") and _sees("Não rebrota aqui. "), "o toco diz que não volta no mesmo lugar")
	await _click_at(Vector2i(17, 24), 2, 0.1)
	_check(_sees("Muda plantada") and _sees("Alguém plantou e cuida dela. "), "a muda plantada diz quem cuida dela")
	_check(_sees("Mata menor") and _sees("Crescendo"), "o painel conta o que cresce naquela mata")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		var button := _button("Deixar esta mata em pousio")
		_check(button != null and root.get_visible_rect().grow(1).encloses(button.get_global_rect()), "com o texto %.1f, o painel da muda cabe na tela" % scale)
	await _click_at(Vector2i(16, 23), 10, 0.5)
	_check(_sees("Árvore jovem") and _sees("os moradores a poupam"), "a jovem dá pouca madeira e é poupada")


func _open(save := SAVE) -> void:
	_main.call("LoadFromMenu", save)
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
