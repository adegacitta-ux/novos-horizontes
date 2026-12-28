extends "things_test.gd"
## Confere o conserto na bancada, o suporte das ferramentas e quem se senta nos troncos, no 2D e no 3D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/tools_test.gd

const TOOLS_SAVE := "teste-ferramentas"
const BENCH := Vector2i(19, 18)


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/tools.json"), folder.path_join(TOOLS_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		_main.call("LoadFromMenu", TOOLS_SAVE)
		await _frames(3)
		await _tap(KEY_ESCAPE)
		await _press_button(_main, "Opções")
		await _press_button(_main, mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		_main.call("SetSpeed", 0)
		print("--- ", mode)
		await _check_mending()

	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "2D")
	DirAccess.remove_absolute(folder.path_join(TOOLS_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_mending() -> void:
	await _click_at(BENCH, 12)
	var sheet := _hud.find_child("Thing", true, false)
	_check(_title() == "Bancada", "o clique abre a bancada (abriu: %s)" % _title())
	_check(_has(sheet, "Gasto: machado") and _has(sheet, "conserto: 1 madeira, 1 pedra"), "o painel diz o que está gasto e quanto custa consertar")
	_check(_main.find_children("*", "Label", true, false).any(func(label: Label) -> bool: return label.is_visible_in_tree() and label.text.begins_with("com ") and label.text.contains("Ana")), "e com quem está cada ferramenta")
	await _press_button(_main, "Consertar: machado")
	_check(await _founder_does("Indo consertar: machado", "Consertando: machado"), "o botão manda o fundador consertar")
	_main.call("SetSpeed", 1)
	for i in 900:
		await _frames(1)
		if _has(sheet, "Conserto: machado"):
			break
	_check(_has(sheet, "Conserto: machado") and _has(sheet, "(você)"), "o painel mostra o conserto andando")
	for i in 3000:
		await _frames(1)
		if not _has(sheet, "Conserto: machado"):
			break
	_check(not _has(sheet, "Gasto: machado") and not _has(sheet, "Conserto: machado"), "o machado fica como novo")
	_main.call("SetSpeed", 0)
	await _press_button(_main, "Fechar")
	await _tap(KEY_ESCAPE)


func _has(panel: Node, text: String) -> bool:
	return _words(panel).any(func(word: String) -> bool: return word.contains(text))
