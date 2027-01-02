extends "people_test.gd"
## Confere o serviço ruim: o painel mostra a limpeza, a divisão e quem se queixa; a ficha explica; alguém varre de verdade e alguém passa a noite de vigia.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/chores_test.gd [-- --mundo=1]

const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.62-dia-157.json"

## Na partida de exemplo, às 9h, uma pessoa varre o único monte, e quem vigiou a noite toda dorme e se queixa.
const SWEEPER := 25
const WATCHER := 9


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

	# Os recados da abertura da partida somem antes de medir quanto do mundo fica à vista.
	await _frames(300)
	await _check_panel()
	_hud.SetColumns(true, false)
	await _check_sheet_of(WATCHER, "Cansou de vigiar à noite")
	await _check_sheet_of(SWEEPER, "")
	_check(_words(_shown("Person")).any(func(text: String) -> bool: return text.to_lower().contains("varre")), "a ficha diz que a pessoa varre")
	await _press_button(_main, "Fechar")
	await _check_night()

	_hud.SetColumns(false, false)
	await _press_button(_main, "História")
	await _press_button(_main, "Caderno")
	await _frames(6)
	await _press_node(_button(_main, "O serviço que ninguém quer"))
	await _frames(4)
	_check(_words(_main).any(func(text: String) -> bool: return text.contains("Quem faz muito mais do que os outros")), "o guia explica")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## As três formas de dividir, com o que cada uma custa, e a queixa com nome e motivo.
func _check_panel() -> void:
	await _press_button(_main, "Trabalho")
	await _frames(6)
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		var frame: Node = _shown("Chores")
		while not frame is PanelContainer:
			frame = frame.get_parent()
		_check(root.get_visible_rect().grow(1).encloses(frame.get_global_rect()) and not frame.get_global_rect().intersects(_shown("Dock").get_global_rect()),
			"com o texto %.1f, o painel cabe na tela e não cobre os grupos" % scale)
		_check(scale > 1 or _covered() <= MOST_OPEN, "com o painel aberto, a interface cobre %d%%" % roundi(_covered() * 100))
	_check(_said("1 monte"), "a linha da limpeza diz quantos montes há")
	_check(_said("Se queixa do serviço ruim: Heitor, de vigiar à noite."), "o painel diz quem se queixa, e de quê")
	_check(_shown("ShareVolunteers").button_pressed and _shown("Watch").button_pressed, "no começo faz quem quiser, e há vigia")
	await _press_node(_shown("ShareTurns"))
	await _frames(4)
	_check(_shown("ShareTurns").button_pressed and not _shown("ShareVolunteers").button_pressed and _said("Cada adulto na sua vez"), "o rodízio toma o lugar e diz o que custa")
	await _toggle_watch()
	await _frames(4)
	_check(_said("Ninguém vigia: todos dormem"), "sem vigia, o painel avisa o que pode acontecer")
	await _toggle_watch()
	await _press_node(_shown("ShareVolunteers"))
	await _frames(4)
	_check(_said("Faz quem tem mais jeito"), "e dá para voltar atrás")
	await _press_button(_main, "Fechar")


func _check_sheet_of(id: int, note: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_hud.OpenPerson(id)
		await _frames(6)
		await _check_drawer("a ficha", _shown("Person"), scale)
	if note != "":
		_check(_said(note), "a ficha diz: " + note)


## De noite, uma pessoa só fica junto do fogo com a tocha acesa, e o painel diz quem é.
func _check_night() -> void:
	_main.call("SetSpeed", 3)
	for i in 900:
		await _frames(1)
		if _clock().contains("22:"):
			break
	_main.call("SetSpeed", 0)
	_check(_clock().contains("22:"), "a noite chega")
	await _press_button(_main, "Trabalho")
	await _frames(20)
	_check(_said("está de vigia junto do fogo"), "o painel diz quem vigia")
	await _press_button(_main, "Fechar")


func _toggle_watch() -> void:
	_shown("Watch").button_pressed = not _shown("Watch").button_pressed
	await _press_node(_shown("Watch"))


func _said(part: String) -> bool:
	return _words(_main).any(func(text: String) -> bool: return text.contains(part))


func _clock() -> String:
	return _hud.find_child("Clock", true, false).text
