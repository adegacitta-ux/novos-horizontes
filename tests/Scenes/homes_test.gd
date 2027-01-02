extends "things_test.gd"
## Confere a barraca que vira cabana e casa: a obra do casal, a casa pronta, o botão de erguer e a Crônica, no 2D e no 3D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/homes_test.gd

const HOMES_SAVE := "teste-moradias"
const COUPLE := Vector2i(20, 19)
const BENTO := Vector2i(19, 23)
const CLARA := Vector2i(18, 21)
const ELISA := Vector2i(20, 25)


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/homes.json"), folder.path_join(HOMES_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		_main.call("LoadFromMenu", HOMES_SAVE)
		await _frames(3)
		await _tap(KEY_ESCAPE)
		await _press_button(_main, "Opções")
		await _press_button(_main, mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		_main.call("SetSpeed", 0)
		print("--- ", mode)
		await _check_couple()
		await _check_raising()
		await _tap(KEY_ESCAPE)

	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "2D")
	DirAccess.remove_absolute(folder.path_join(HOMES_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Durante a obra, a barraca continua lá; pronta, a casa é dos dois, e a outra barraca some.
func _check_couple() -> void:
	await _click_at(COUPLE, 18)
	var sheet := _hud.find_child("Thing", true, false)
	_check(_title() == "Barraca de Ana", "a barraca em obra ainda é barraca (abriu: %s)" % _title())
	_check(_shows(sheet, "Virando casa"), "o painel diz que ela vai virar casa")
	await _press_button(_main, "Ajudar na obra")
	_check(await _founder_does("Construindo"), "o botão manda o fundador ajudar na obra")
	_main.call("SetSpeed", 1)
	for i in 3000:
		await _frames(1)
		if _title() == "Sua casa, com Ana":
			break
	_main.call("SetSpeed", 0)
	_check(_title() == "Sua casa, com Ana", "a casa pronta é dos dois (abriu: %s)" % _title())
	_check(_shows(sheet, "Ana") and _shows(sheet, "(você)"), "os dois moram nela")
	_check(not _button_with("Erguer"), "a casa é a última etapa")
	await _press_button(_main, "Fechar")
	await _press_button(_main, "História")
	_check(_tells("Ficou pronta a casa de"), "a Crônica guarda a casa do casal")
	_check(_tells("Ergueram:"), "e quem a ergueu")
	await _tap(KEY_ESCAPE)


func _check_raising() -> void:
	await _click_at(CLARA, 18)
	var sheet := _hud.find_child("Thing", true, false)
	_check(_title() == "Barraca de Clara", "o clique abre a barraca de Clara (abriu: %s)" % _title())
	_check(_button_with("falta ajeitar"), "sem cuidado, o painel diz o que falta")
	await _click_at(BENTO, 18)
	_check(_shows(sheet, "Para virar cabana"), "o painel diz o custo da cabana")
	await _press_button(_main, "Erguer a cabana")
	_check(_shows(sheet, "Virando cabana"), "o botão começa a obra")
	await _click_at(ELISA, 18)
	_check(_title() == "Cabana de Elisa", "a cabana tem nome de cabana (abriu: %s)" % _title())
	await _press_button(_main, "Fechar")


func _shows(panel: Node, text: String) -> bool:
	return _words(panel).any(func(word: String) -> bool: return word.contains(text))


## A Crônica escreve com ligações: vale o texto que se lê na página.
func _tells(text: String) -> bool:
	return _hud.find_child("Chronicle", true, false).find_children("*", "RichTextLabel", true, false).any(
			func(line: RichTextLabel) -> bool: return line.is_visible_in_tree() and line.get_parsed_text().contains(text))


func _button_with(text: String) -> bool:
	return _main.find_children("*", "Button", true, false).any(func(button: Button) -> bool: return button.is_visible_in_tree() and button.text.contains(text))
