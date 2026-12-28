extends "people_test.gd"
## Confere o aprender: a ficha diz o que a pessoa aprende, com quem e o que isso custa, quem pode ensinar, e o guia explica.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/learning_test.gd [-- --mundo=1]

const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.57-dia-99.json"

## Na partida de exemplo, uma aprende a construir ao lado do fundador, outra quebra pedra sem ninguém que ensine, e a terceira já ensina.
const TAUGHT := 24
const ALONE := 6
const TEACHER := 2


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", SAVE)
	_main.call("SetSpeed", 0)
	_hud.SetColumns(true, false)

	# Os recados da abertura da partida somem antes de medir quanto do mundo fica à vista.
	await _frames(300)
	await _check_note(TAUGHT, "Aprendendo a construir e consertar", "está ao lado e ensina")
	await _check_note(ALONE, "Aprendendo a quebrar pedra", "Sem ninguém que ensine por perto")
	_hud.OpenPerson(TEACHER)
	await _frames(6)
	_check(_note() == "", "quem já sabe não tem a linha de aprender")
	await _press_button(_shown("Person"), "Vida")
	await _frames(4)
	_check(_words(_shown("Person")).any(func(text: String) -> bool: return text.contains("Pode ensinar a ")), "Aptidões diz o que pode ensinar")
	_hud.OpenPerson(ALONE)
	await _frames(6)
	await _press_button(_shown("Person"), "Vida")
	await _frames(4)
	_check(_words(_shown("Person")).any(func(text: String) -> bool: return text.contains("Ainda aprende a ")), "e o que ainda aprende")
	await _press_button(_main, "Fechar")
	_hud.SetColumns(false, false)
	await _press_button(_main, "História")
	await _press_button(_main, "Conhecimento")
	await _frames(6)
	await _press_node(_button(_main, "Aprender um serviço"))
	await _frames(4)
	_check(_words(_main).any(func(text: String) -> bool: return text.contains("Ninguém nasce sabendo")), "o guia explica")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A linha do que a pessoa aprende aparece na ficha, e tudo cabe na tela com a letra maior.
func _check_note(id: int, start: String, how: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_hud.OpenPerson(id)
		await _frames(6)
		await _check_drawer("a ficha", _shown("Person"), scale)
	_check(_note().begins_with(start) and _note().contains(how), _note())
	await _press_button(_main, "Fechar")
	await _frames(4)


func _note() -> String:
	var label := _shown("Person").find_child("Learning", true, false) as Label
	return label.text if label != null and label.is_visible_in_tree() else ""
