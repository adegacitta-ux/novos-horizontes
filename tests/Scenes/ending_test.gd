extends "map_and_camera_test.gd"
## Confere o fim de uma partida: a câmera se afasta, o fogo se apaga, um barco leva as crianças, a última página conta só o
## que aconteceu, e a família fica guardada no menu para ser revista.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/ending_test.gd

const SAVE := "partida-2"
const LOAD := "Voltar a um salvamento"
const FAMILIES := "Famílias que passaram por aqui"

var _main: Node
var _hud: Control
var _page: Control
var _folder: String


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	_folder = ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(_folder)
	_forget_families()
	_write_last_day()
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(3)
	_hud = _main.get_node("UI/Hud")
	_page = _main.find_child("EndingPage", true, false)
	_check(_button(_main, FAMILIES) == null, "sem história encerrada, o menu não fala dela")

	await _check_farewell()
	await _check_page()
	await _check_book()
	await _check_choices()
	await _check_families()
	_forget_families()
	DirAccess.remove_absolute(_folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A vila de teste no último minuto dos adultos: só Davi e Elisa, pequenos, têm saúde.
func _write_last_day() -> void:
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://tests/Scenes/village.json"))
	for person: Dictionary in data.game.people:
		if person.name != "Davi" and person.name != "Elisa":
			person.health = 1
			for need: String in person.needs:
				person.needs[need] = {"value": 0, "minutesEmpty": 5000}
	data.game.stock.Water = 0
	data.game.stock.Food = 0
	var file := FileAccess.open(_folder.path_join(SAVE + ".json"), FileAccess.WRITE)
	file.store_string(RegEx.create_from_string("(\\d)\\.0\\b").sub(JSON.stringify(data), "$1", true))
	file.close()


func _forget_families() -> void:
	for name: String in DirAccess.get_files_at(_folder):
		if name.begins_with("familia-"):
			DirAccess.remove_absolute(_folder.path_join(name))


func _check_farewell() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(3)
	var camera: Camera2D = _main.get_node("Camera")
	var zoom := camera.zoom.x
	_main.call("SetSpeed", 1)
	for i in 60:
		await _frames(1)
		if not _main.find_child("Clock", true, false).is_visible_in_tree():
			break
	_check(not _main.find_child("Clock", true, false).is_visible_in_tree(), "no fim, os painéis de jogo somem")
	_check(not _page.visible, "a página não abre em cima da perda")
	_check(_families().size() == 1, "a história já está guardada")
	var clock: String = _main.find_child("Clock", true, false).text
	await _frames(240)
	_check(_main.find_child("Clock", true, false).text == clock, "o tempo não anda mais")
	_check(camera.zoom.x < zoom * 0.8, "a câmera se afasta")
	_check(_page.visible, "a última página abre")


func _check_page() -> void:
	var text := _text()
	print(text)
	_check(text.contains("Davi e Elisa") and text.contains("Um barco as levou"), "as crianças não são esquecidas")
	_check(text.contains("Ergueram") and text.contains("foi quem ficou por último"), "a página conta as obras e o último")
	_check(not text.contains("Fim da partida"), "e não fala como um jogo")
	_check(root.get_visible_rect().encloses(_page.get_global_rect()), "a página cabe na tela")
	for size: float in [1.5, 1.0]:
		_hud.call("SetScale", size)
		await _frames(3)
		_check(root.get_visible_rect().grow(1).encloses(_page.get_global_rect()), "a página cabe com texto a %d%%" % roundi(size * 100))
	var buttons := _page.find_children("*", "Button", true, false).filter(func(b: Button) -> bool: return b.is_visible_in_tree())
	_check(buttons[0].text == "Começar com outra família", "outra família vem primeiro")


func _check_book() -> void:
	await _press_button(_page, "Ler a crônica inteira")
	await _frames(3)
	var book: Control = _page.find_child("EndingChronicle", true, false)
	_check(book.is_visible_in_tree(), "o livro inteiro abre")
	_check(root.get_visible_rect().encloses(_page.get_global_rect()), "o livro cabe na tela")
	await _press_button(_page, "Voltar à última página")
	await _frames(3)
	_check(not book.is_visible_in_tree(), "e volta à última página")


func _check_choices() -> void:
	await _press_button(_page, "Começar com outra família")
	await _frames(3)
	_check(_button(_main, "Embarcar") != null, "outra família começa pela escolha de quem funda")
	await _tap(KEY_ESCAPE)
	await _press_button(_page, LOAD)
	await _frames(3)
	_check(_main.find_child("Load_" + SAVE, true, false) != null, "os salvamentos continuam lá")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)
	_check(_button(_main, "Salvar partida") == null, "o menu não oferece salvar o que já terminou")
	await _tap(KEY_ESCAPE)


func _check_families() -> void:
	await _press_button(_page, "Menu inicial")
	await _frames(3)
	_check(not _page.is_visible_in_tree(), "a página sai com o menu inicial")
	await _press_button(_main, FAMILIES)
	await _frames(3)
	var row: Button = _main.find_child("Family_*", true, false)
	_check(row != null, "a família está na lista")
	print(row.text)
	row.pressed.emit()
	await _frames(5)
	_check(_page.visible and _text().contains("Um barco as levou"), "rever a família abre a mesma página")
	_main.call("LoadFromMenu", SAVE)
	await _frames(3)
	_check(not _page.visible and _main.find_child("Clock", true, false).is_visible_in_tree(), "voltar a um salvamento traz a vila de volta")


func _families() -> Array:
	return Array(DirAccess.get_files_at(_folder)).filter(func(n: String) -> bool: return n.begins_with("familia-") and n.ends_with(".json"))


func _text() -> String:
	return "\n".join(_page.find_child("EndingLines", true, false).get_children().map(func(l: Label) -> String: return l.text))
