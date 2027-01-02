extends "map_and_camera_test.gd"
## Confere que uma história junto do fogo não tira a câmera do lugar nem para o tempo, no 2D e no 3D (issue 116),
## e que a Crônica abre em capítulos e leva às pessoas.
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
		if _notice_is_shown():
			break
	_check(_notice_is_shown(), "um aviso diz que Clara contou de onde veio")
	_check(not _story_is_open(), "a história não abre sozinha")
	_check(_place().distance_to(resting) < _step() * 0.1, "o aviso não move a câmera")
	var clock: String = _main.find_child("Clock", true, false).text
	await _frames(120)
	_check(_main.find_child("Clock", true, false).text != clock, "o tempo segue com o aviso à vista")
	await _press_button(_main.find_child("NewsNotice", true, false), "Ler")
	_check(_story_is_open(), "a história abre quando o jogador pede")
	await _frames(30)
	await _press_button(_main, "Continuar")
	await _frames(30)
	_check(not _story_is_open(), "a história fecha")
	_check(not _notice_is_shown(), "o aviso lido some")
	_check(_place().distance_to(resting) < _step() * 0.1, "e a câmera segue onde estava")
	await _check_book()


## A Crônica abre em capítulos, e um nome leva à pessoa.
func _check_book() -> void:
	await _press_button(_main, "História")
	var book := _main.find_child("Chronicle", true, false)
	_check(book.is_visible_in_tree(), "a Crônica abre na primeira semana")
	await _click(_center(book.find_child("Chapter1", true, false)))
	await _frames(5)
	_check(_page_of(book).to_lower().contains("quatro sobreviventes"), "o primeiro capítulo conta a chegada")
	for line: RichTextLabel in book.find_children("*", "RichTextLabel", true, false):
		line.meta_clicked.emit("p:2")
		break
	await _frames(5)
	_check(not book.is_visible_in_tree(), "clicar em um nome troca a Crônica pelo painel da pessoa")
	# Um Esc fecha o painel e o outro tira o destaque.
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


func _page_of(book: Node) -> String:
	var text := ""
	for line: RichTextLabel in book.find_children("*", "RichTextLabel", true, false):
		text += line.get_parsed_text() + "\n"
	return text


func _notice_is_shown() -> bool:
	var notice := _main.find_child("NewsNotice", true, false)
	return notice != null and notice.is_visible_in_tree()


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
	# A janela escreve cada parágrafo em um texto.
	var window: Control = _main.find_child("DialogText", true, false)
	var text := " ".join(window.find_children("*", "Label", true, false).map(func(label: Label) -> String: return label.text))
	return window.is_visible_in_tree() and text.contains("Clara") and text.length() > 120
