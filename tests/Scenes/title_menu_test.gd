extends SceneTree
## Abre o menu principal e confere itens, teclado, mouse, dados da partida salva e tamanhos de tela.
## Precisa de janela. Uso: godot --path . -s tests/Scenes/title_menu_test.gd

const SIZES: Array[Vector2i] = [
	Vector2i(1280, 720), Vector2i(1366, 768), Vector2i(1920, 1080), Vector2i(2560, 1440),
	Vector2i(1024, 768), Vector2i(2560, 1080), Vector2i(960, 540), Vector2i(1000, 1000),
]

var _failures := 0
var _main: Node


func _initialize() -> void:
	_run()


func _run() -> void:
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(20)
	_check(root.gui_get_focus_owner() is Button, "o menu abre com um item já escolhido")
	for text: String in ["Nova Partida", "Carregar Partida", "Opções", "Controles", "Sair"]:
		_check(_button(text) != null, "o menu tem %s" % text)
	_check(_button("Continuar") == null, "uma instalação nova não oferece Continuar sem salvamento")
	_check(_button("Carregar Partida") == null, "uma instalação nova não mostra Carregar Partida sem salvamentos")
	await _check_sizes("menu inicial sem salvamento")

	await _choose("Nova Partida")
	_check(_main.find_child("FounderName", true, false).has_focus(), "a nova partida já espera o nome")
	await _check_sizes("nova partida")
	_main.find_child("Look_9", true, false).pressed.emit()
	_check(_main.find_child("Look_9", true, false).button_pressed and not _main.find_child("Look_0", true, false).button_pressed, "uma só aparência escolhida")
	_check(_button("A fundadora").button_pressed, "o tratamento acompanha a aparência até a pessoa escolher outro")
	_main.find_child("FounderName", true, false).text = "Teresa"
	await _tap(KEY_ENTER)
	_check(not _main.get_node("UI/Title").visible, "Enter no nome começa a partida")
	await _tap(KEY_ESCAPE)
	await _frames(5)
	await _tap(KEY_ENTER)
	await _tap(KEY_ESCAPE)
	await _frames(20)
	await _choose("Menu inicial")

	_check(root.gui_get_focus_owner() == _button("Continuar"), "com partida salva, Continuar é o primeiro item")
	_check_summary()
	await _check_sizes("menu")

	await _choose("Opções")
	await _check_sizes("opções")
	var button: Button = _main.find_child("EdgePan", true, false)
	var before := button.text
	button.grab_focus()
	await _tap(KEY_ENTER)
	await _frames(5)
	button = _main.find_child("EdgePan", true, false)
	_check(button.text != before, "Enter muda uma opção")
	_check(button.has_focus(), "o foco continua na opção mudada")
	await _tap(KEY_ENTER)
	await _tap(KEY_ESCAPE)
	await _frames(20)
	_check(root.gui_get_focus_owner() == _button("Opções"), "Esc volta ao item de onde se saiu")

	await _choose("Controles")
	await _check_sizes("controles")
	await _check_keys()
	await _choose("Voltar")

	var target := _button("Controles")
	await _move_mouse(target.get_global_rect().get_center())
	_check(target.has_focus(), "passar o mouse escolhe o item")
	await _tap(KEY_DOWN)
	_check(_button("Sair").has_focus(), "a seta para baixo passa ao item seguinte")

	await _tap(KEY_F11)
	await _frames(10)
	_check(root.mode == Window.MODE_FULLSCREEN, "F11 abre em tela cheia")
	_check_inside("menu em tela cheia")
	await _tap(KEY_F11)
	await _frames(10)
	_check(root.mode == Window.MODE_WINDOWED, "F11 volta à janela")

	await _choose("Carregar Partida")
	await _check_sizes("carregar")
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(_is_playing(), "a partida escolhida na lista abre")
	await _tap(KEY_ESCAPE)
	await _frames(20)
	await _choose("Menu inicial")
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(_is_playing(), "Continuar abre a partida")

	print("Falhas: %d" % _failures)
	quit(mini(_failures, 1))


## Troca uma tecla, recusa uma que já tem uso e volta às do jogo.
func _check_keys() -> void:
	await _change_key("time_pause", KEY_P)
	_check(_key("time_pause").text == "P", "a página mostra a tecla nova")
	_check(_key("time_pause").has_focus(), "o foco continua na tecla trocada")
	_check(InputMap.action_get_events("time_pause").size() == 1, "a tecla antiga deixa de valer")
	await _check_sizes("controles com uma tecla trocada")
	await _change_key("time_pause", KEY_M)
	_check(_key("time_pause").text == "P", "uma tecla já usada é recusada")
	_check(_button("Voltar às teclas do jogo") != null, "a recusa não fecha a página")
	await _change_key("time_pause", KEY_ESCAPE)
	_check(_key("time_pause").text == "P" and _key("time_pause").is_visible_in_tree(), "Esc desiste da troca sem sair da página")
	_button("Voltar às teclas do jogo").grab_focus()
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(_key("time_pause").text == "Espaço", "as teclas do jogo voltam")
	_check(_button("Voltar às teclas do jogo") == null, "sem troca, não há o que desfazer")


func _change_key(action: String, key: Key) -> void:
	_key(action).grab_focus()
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(_key(action).text == "...", "a ação espera a tecla nova")
	await _tap(key)
	await _frames(5)


func _key(action: String) -> Button:
	return _main.find_child("Key_" + action, true, false)


## Compara o que o menu mostra com o arquivo salvo mais novo.
func _check_summary() -> void:
	var newest := ""
	for file in DirAccess.get_files_at("user://saves"):
		var path := "user://saves/" + file
		if file.ends_with(".json") and (newest == "" or FileAccess.get_modified_time(path) >= FileAccess.get_modified_time(newest)):
			newest = path
	var game: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(newest)).game
	var texts := _button("Continuar").find_children("*", "Label", true, false).map(func(label: Label) -> String: return label.text)
	var shown := " ".join(texts)
	_check(shown.contains("Dia %d " % (int(game.minute) / 1440 + 1)), "Continuar mostra o dia da partida salva")
	_check(shown.contains("%d habitantes" % game.people.size()), "Continuar mostra a população da partida salva")
	_check(shown.contains("Ano 1 ") and shown.contains("Salvamento automático"), "Continuar mostra o ano e qual é o salvamento")


func _check_sizes(page: String) -> void:
	var hud: Control = _main.get_node("UI/Hud")
	for scale: float in [1.0, 1.3, 1.5]:
		hud.SetScale(scale)
		for size in SIZES:
			root.size = size
			await _frames(4)
			_check_inside("%s em %dx%d, texto %.1f" % [page, size.x, size.y, scale])
	hud.SetScale(1.0)
	root.size = SIZES[0]
	await _frames(4)


## Todos os botões dentro da tela, sem um sobre o outro e altos o bastante para clicar, em pontos da janela de verdade.
func _check_inside(what: String) -> void:
	var screen := root.get_visible_rect()
	var pixels := root.size.y / screen.size.y
	var rects: Array[Rect2] = []
	var problem := ""
	for button: Button in _main.get_node("UI/Hud").find_child("Menu", true, false).find_children("*", "Button", true, false):
		if not button.is_visible_in_tree():
			continue
		var rect := button.get_global_rect()
		var is_listed := button.name.begins_with("Load_")
		if not is_listed and not screen.encloses(rect):
			problem = "%s sai da tela" % button.text
		if rect.size.y * pixels < 20.0:
			problem = "%s fica baixo demais: %.0f" % [button.text, rect.size.y * pixels]
		for other in rects:
			if not is_listed and other.grow(-0.5).intersects(rect):
				problem = "%s fica sobre outro botão" % button.text
		if not is_listed:
			rects.append(rect)
	_check(problem == "" and not rects.is_empty(), what + ("" if problem == "" else " (%s)" % problem))


func _is_playing() -> bool:
	return not _main.get_node("UI/Title").visible and _main.find_child("Clock", true, false).is_visible_in_tree()


## Vai até o botão com as setas, como quem só tem o teclado, e aperta Enter.
func _choose(text: String) -> void:
	await _frames(15)
	for i in 14:
		if root.gui_get_focus_owner() == _button(text):
			break
		await _tap(KEY_DOWN)
	_check(_button(text) != null and root.gui_get_focus_owner() == _button(text), "as setas chegam a %s" % text)
	await _tap(KEY_ENTER)
	await _frames(15)


func _button(text: String) -> Button:
	for button: Button in _main.find_children("*", "Button", true, false):
		if button.text == text and button.is_visible_in_tree():
			return button
	return null


func _check(condition: bool, description: String) -> void:
	print("%s: %s" % ["ok" if condition else "FALHOU", description])
	if not condition:
		_failures += 1


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _move_mouse(position: Vector2) -> void:
	var event := InputEventMouseMotion.new()
	event.position = root.get_final_transform() * position
	event.global_position = event.position
	Input.parse_input_event(event)
	await _frames(3)


func _tap(keycode: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)
