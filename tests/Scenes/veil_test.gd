extends "map_and_camera_test.gd"
## A ilha coberta: o que ninguém viu não aparece nem se conta, abre-se por onde alguém passa, e as partidas de antes dela
## continuam na primeira ilha, toda à vista. Em 2D ou, com --mundo=1, em 3D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/veil_test.gd [-- --mundo=1]

const SAVE := "teste-ilha-antiga"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.48-dia-86.json"
const UNSEEN := "Ninguém daqui viu"

var _main: Node
var _terrain: TileMapLayer


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_terrain = _main.get_node("World/Terrain")
	await _frames(3)

	await _start()
	_check(_mist().visible, "a partida nova começa com a ilha coberta")
	_check(_terrain.get_used_cells().size() == 80 * 80, "e na ilha maior")
	var camp := Vector2i(37, 61)
	_check((await _read(camp)).begins_with(UNSEEN), "a parte coberta só diz que ninguém a viu")
	_check((await _read(Vector2i(38, 63))).begins_with(UNSEEN), "nem a pedra que há ali se conta antes da hora")
	_check(not (await _read(Vector2i(36, 69))).begins_with(UNSEEN), "a praia já está à vista")

	await _tap(KEY_2)
	for step: Vector2i in [Vector2i(35, 67), Vector2i(37, 64), camp, camp]:
		await _click(_place(step))
		await _frames(100)
	_check(not (await _read(camp)).begins_with(UNSEEN), "clicar na parte coberta leva o fundador até lá e abre o caminho")
	_check(_mist().visible, "o resto continua coberto")

	_main.call("LoadFromMenu", SAVE)
	await _frames(10)
	_check(_terrain.get_used_cells().size() == 40 * 40, "a partida antiga volta para a ilha dela")
	_check(not _mist().visible, "com tudo à vista, como sempre foi")
	_check(not (await _read(Vector2i(20, 12))).begins_with(UNSEEN), "e cada lugar diz o que é")

	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Menu inicial")
	await _start()
	_check(_terrain.get_used_cells().size() == 80 * 80 and _mist().visible, "depois dela, a partida nova é outra vez na ilha maior, coberta")

	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _start() -> void:
	await _press_button(_main, "Nova Partida")
	_main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(_main, "Feminino")
	await _press_button(_main, "Embarcar")
	await _tap(KEY_ESCAPE)
	await _frames(5)
	await _press_button(_main, "Começar")
	await _tap(KEY_SPACE)
	await _frames(20)


func _is_3d() -> bool:
	return root.get_camera_3d() != null and not root.disable_3d


func _mist() -> Node:
	return _main.get_node("Stage").find_child("Mist", true, false) if _is_3d() else _main.get_node("World/Mist")


## O ponto da tela em que fica uma célula.
func _place(cell: Vector2i) -> Vector2:
	if _is_3d():
		return root.get_camera_3d().unproject_position(Vector3(cell.x * 1.75, 0.6, cell.y * 1.75))
	return _terrain.get_global_transform_with_canvas() * _terrain.map_to_local(cell)


func _read(cell: Vector2i) -> String:
	# O texto acompanha o cursor de verdade, e não o evento.
	Input.warp_mouse(_place(cell))
	await _frames(5)
	return _main.find_child("CellInfo", true, false).text
