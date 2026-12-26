extends "map_and_camera_test.gd"
## Confere que uma história junto do fogo não tira a câmera do lugar, no 2D e no 3D (issue 116).
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/fireside_test.gd

const CELL := 1.75
const SAVE := "teste-fogueira"

var _main: Node


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/fireside.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		_main.call("LoadFromMenu", SAVE)
		await _frames(3)
		_main.call("SetSpeed", 0)
		await _tap(KEY_ESCAPE)
		await _press_button(_main, "Opções")
		await _press_button(_main, mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		print("--- ", mode)
		await _check_story()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_story() -> void:
	# Longe da fogueira, como quem observa outro canto da ilha.
	var before := _place()
	_show(Vector2(8, 27))
	await _frames(1)
	_check(_place().distance_to(before) < _place().distance_to(_target(Vector2(8, 27))), "mostrar um lugar desliza, sem salto")
	await _frames(90)
	var resting := _place()
	_check(resting.distance_to(_target(Vector2(8, 27))) < _step(), "e chega até ele")

	_main.call("SetSpeed", 1)
	for i in 900:
		await _frames(1)
		if _story_is_open():
			break
	_check(_story_is_open(), "a história de Clara abre")
	_check(_place().distance_to(resting) < _step() * 0.1, "a história não move a câmera")
	await _frames(30)
	await _press_button(_main, "Continuar")
	await _frames(30)
	_check(not _story_is_open(), "a história fecha")
	_check(_place().distance_to(resting) < _step() * 0.1, "e a câmera segue onde estava")


func _is_flat() -> bool:
	return _main.get_node("World").visible


func _show(cell: Vector2) -> void:
	if _is_flat():
		_main.get_node("Camera").call("ShowPlace", _main.get_node("World/Terrain").map_to_local(Vector2i(cell)))
	else:
		root.get_camera_3d().call("ShowPlace", Vector3(cell.x * CELL, 1.0, cell.y * CELL))


## Para onde a câmera olha, no plano do modo atual.
func _place() -> Vector2:
	if _is_flat():
		return _main.get_node("Camera").position
	var focus: Vector3 = root.get_camera_3d().Focus
	return Vector2(focus.x, focus.z)


func _target(cell: Vector2) -> Vector2:
	return _main.get_node("World/Terrain").map_to_local(Vector2i(cell)) if _is_flat() else cell * CELL


## O tamanho de uma célula, na medida do modo atual.
func _step() -> float:
	return 32.0 if _is_flat() else CELL


func _story_is_open() -> bool:
	return _main.find_children("*", "Label", true, false).any(func(label: Label) -> bool:
		return label.is_visible_in_tree() and label.text.contains("Clara") and label.text.length() > 120)
