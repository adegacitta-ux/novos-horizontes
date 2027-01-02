extends "people_test.gd"
## Confere o acabamento: as perguntas com rosto e título, os painéis só com o teclado e a opção de reduzir movimento.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/access_test.gd [-- --mundo=1]

const ACCESS_SAVE := "teste-acesso"
const DOCK := ["Construir", "Moradores", "Trabalho", "Armazém", "História"]


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/heritage.json"), folder.path_join(ACCESS_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", ACCESS_SAVE)
	_hud.SetColumns(false, false)
	await _frames(60)
	await _check_question()
	_main.call("SetSpeed", 0)
	await _check_dock()
	await _check_reach()
	await _check_use()
	await _check_leaving()
	await _check_ring_fits()
	await _check_motion()
	await _check_tasks()
	DirAccess.remove_absolute(folder.path_join(ACCESS_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Uma pergunta se responde sem mouse, e a tecla que já vinha apertada não responde sozinha.
func _check_question() -> void:
	var answers := _hud.find_child("Answers", true, false)
	_check(_hud.IsDialogOpen and answers.get_children().all(func(b: Button) -> bool: return b.find_child("Face*", true, false) != null),
			"quem herda aparece com o rosto em cada resposta")
	_check(not _ring().visible, "sem tecla nenhuma, nada fica contornado")
	await _wait(0.8)
	await _tap(KEY_RIGHT)
	_check(_on() == answers.get_child(0), "a primeira tecla só acende a primeira resposta")
	await _tap(KEY_RIGHT)
	_check(_on() == answers.get_child(1), "a seta passa para a outra")
	await _tap(KEY_TAB)
	_check(_on() == answers.get_child(0), "Tab dá a volta")
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(not _hud.IsDialogOpen and not _ring().visible, "Enter responde, e as setas voltam a ser da câmera")


## Enter acende os grupos de baixo; cada um abre com Enter, e o contorno entra no painel.
func _check_dock() -> void:
	# A câmera ainda desliza até quem acabou de assumir.
	await _frames(120)
	var view := _view()
	await _tap(KEY_ENTER)
	_check(_on() is Button and _on().text == DOCK[0], "Enter acende o primeiro grupo de baixo")
	for group: String in DOCK:
		await _go_to(group)
		_check(_on().text == group, "as setas chegam a %s" % group)
		await _tap(KEY_ENTER)
		await _frames(8)
		var inside: Control = _hud.find_child("Tray", true, false) if group == "Construir" else _panel()
		_check(inside != null and inside.is_visible_in_tree() and inside.is_ancestor_of(_on()), "Enter abre %s, e o contorno entra nele" % group)
		if group == "Moradores":
			_hud.SetColumns(false, false)
		else:
			await _tap(KEY_ESCAPE)
		await _frames(4)
		_check(_ring().visible and _panel() == null, "%s se fecha, e o contorno fica" % group)
	_check(_view().distance_to(view) < 1.0, "e, com o mouse parado, a câmera não sai do lugar")


## Tudo o que o mouse alcança em cada página, Tab alcança, e volta ao começo.
func _check_reach() -> void:
	for page: String in ["Prioridades", "Ferramentas", "Estoque", "Moedas", "Crônica", "Jornal", "Caderno"]:
		if not await _open_page(page):
			continue
		var wanted := _panel().find_children("*", "BaseButton", true, false).filter(
				func(b: BaseButton) -> bool: return b.is_visible_in_tree() and not b.disabled and b.mouse_filter != Control.MOUSE_FILTER_IGNORE)
		var seen := {}
		for i in 400:
			await _tap(KEY_TAB, 1)
			if seen.has(_on()):
				break
			seen[_on()] = true
		var missed := wanted.filter(func(b: BaseButton) -> bool: return not seen.has(b))
		_check(wanted.size() > 1 and missed.is_empty(), "em %s, o teclado alcança os %d botões %s" % [page, wanted.size(), missed.map(func(b: BaseButton) -> String: return "%s" % b.get_path())])
		await _tap(KEY_ESCAPE)


## O que o contorno usa faz o mesmo que o clique.
func _check_use() -> void:
	await _open_page("Prioridades")
	var levels := _panel().find_children("Food*", "Button", true, false)
	var other: Button = levels.filter(func(b: Button) -> bool: return not b.button_pressed)[0]
	await _tab_to(other)
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(other.button_pressed, "Enter muda a prioridade")
	var was: bool = _main.find_child("Speed_0", true, false).button_pressed
	await _tap(KEY_SPACE)
	_check(was != _main.find_child("Speed_0", true, false).button_pressed, "o Espaço continua sendo a pausa")
	_main.call("SetSpeed", 0)
	await _tap(KEY_ESCAPE)
	_hud.SetColumns(true, false)
	await _frames(8)
	var card: Control = _cards()[3]
	await _tab_to(card)
	await _tap(KEY_ENTER)
	await _frames(8)
	_check(_hud.get("_personFrame").visible, "Enter em um retrato abre a ficha da pessoa")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)
	_check(_ring().visible and not _hud.Menu.visible, "Esc fecha a ficha e tira o destaque, um por vez")
	_hud.SetColumns(false, false)
	await _frames(4)
	await _tab_to(_hud.find_child("Sound", true, false))
	await _tap(KEY_ENTER)
	await _frames(8)
	var slider: Slider = _shown("MusicVolume")
	await _tab_to(slider)
	var volume := slider.value
	await _tap(KEY_LEFT)
	_check(slider.value < volume, "a seta muda o volume")
	await _tap(KEY_RIGHT)
	await _tab_to(_hud.find_child("Sound", true, false))
	await _tap(KEY_ENTER)
	await _frames(3)
	_check(_shown("MusicVolume") == null and _ring().visible, "e Enter de novo fecha o som")


## As setas não levam a câmera enquanto o contorno está aceso; Esc apaga antes de abrir o menu, e o mouse também apaga.
func _check_leaving() -> void:
	var before := _view()
	await _hold(KEY_LEFT, 20)
	_check(_ring().visible and _view().distance_to(before) < 1.0, "com o contorno aceso, a seta não leva a câmera")
	await _tap(KEY_ESCAPE)
	_check(not _ring().visible and not _hud.Menu.visible, "Esc apaga o contorno antes de abrir o menu")
	await _hold(KEY_RIGHT, 20)
	_check(_view().distance_to(before) > 5.0, "apagado, a seta leva a câmera")
	await _tap(KEY_ENTER)
	_check(_ring().visible, "Enter acende de novo")
	await _click(Vector2(640, 300))
	_check(not _ring().visible, "um clique do mouse apaga")


## O contorno e a explicação cabem na tela com qualquer tamanho de texto.
func _check_ring_fits() -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(5)
		for page: String in ["Prioridades", "Crônica"]:
			if not _ring().visible:
				await _tap(KEY_ENTER)
			await _open_page(page)
			var bad := []
			for i in 12:
				await _tap(KEY_TAB, 3)
				var caption: Control = _hud.find_child("KeyboardCaption", true, false)
				for part: Control in [_ring(), caption]:
					if part.visible and not root.get_visible_rect().grow(6).encloses(part.get_global_rect()):
						bad.append("%s %s" % [_on().name, part.get_global_rect()])
			_check(bad.is_empty(), "com o texto %.1f, o contorno anda dentro da tela em %s %s" % [scale, page, bad])
			await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


## As gavetas deslizam até o lugar; com a opção ligada, aparecem nele, e a câmera vai direto.
func _check_motion() -> void:
	for is_reduced: bool in [false, true]:
		if is_reduced:
			await _tap(KEY_ESCAPE)
			await _press_button(_hud.Menu, "Opções")
			await _press_button(_hud.Menu, "Reduzir movimento: não")
			_check(_button(_hud.Menu, "Reduzir movimento: sim") != null, "Opções liga e mostra a escolha")
			await _tap(KEY_ESCAPE)
			await _tap(KEY_ESCAPE)
			_check(not _hud.Menu.visible, "e o jogo volta")
		for page: String in ["Prioridades", "Estoque", "Crônica"]:
			_button(_hud, page, true).button_pressed = true
			await _frames(2)
			var moving: bool = _panel().offset_transform_enabled
			_check(moving != is_reduced, "%s %s" % [page, "aparece já no lugar" if is_reduced else "desliza ao abrir"])
			await _frames(14)
			_check(not _panel().offset_transform_enabled and _panel().modulate.a > 0.99, "e termina inteira no lugar")
			_hud.ClosePanel()
			await _frames(3)
	await _tap(KEY_F)
	await _frames(3)
	var near := _view()
	await _frames(20)
	_check(near.distance_to(_view()) < 1.0, "com menos movimento, a câmera vai direto ao acampamento")
	await _tap(KEY_ESCAPE)
	await _press_button(_hud.Menu, "Opções")
	await _press_button(_hud.Menu, "Reduzir movimento: sim")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


## No começo cada pessoa tem uma lista de tarefas, que também se abre, se percorre e se escolhe pelas teclas.
func _check_tasks() -> void:
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Domain.Tests/Infrastructure/OldSaves/0.39-dia-10.json"), folder.path_join(ACCESS_SAVE + ".json"))
	_main.call("LoadFromMenu", ACCESS_SAVE)
	_main.call("SetSpeed", 0)
	_hud.SetColumns(true, false)
	await _frames(20)
	var list: OptionButton = _hud.find_children("*", "OptionButton", true, false).filter(func(b: Control) -> bool: return b.is_visible_in_tree())[0]
	await _tap(KEY_ENTER)
	await _tab_to(list)
	var was := list.selected
	await _tap(KEY_ENTER)
	await _frames(5)
	_check(list.get_popup().visible, "Enter abre a lista de tarefas")
	await _tap(KEY_DOWN)
	await _tap(KEY_DOWN)
	await _tap(KEY_ENTER)
	await _frames(10)
	_check(not list.get_popup().visible and list.selected != was, "e as setas com Enter escolhem outra tarefa")


func _ring() -> Control:
	return _hud.find_child("KeyboardRing", true, false)


## O que está contornado: o controle que fica exatamente dentro do contorno.
func _on() -> Control:
	return _hud.get("_current")


func _panel() -> Control:
	for name: String in ["_storyFrame", "_stockFrame", "_priorityFrame", "_toolFrame", "_personFrame", "_peopleFrame"]:
		var panel: Control = _hud.get(name)
		if panel.is_visible_in_tree():
			return panel
	return null


func _go_to(group: String) -> void:
	for i in 300:
		if _on() is Button and _on().text == group:
			return
		await _tap(KEY_TAB, 1)


func _tab_to(target: Control) -> void:
	for i in 300:
		if _on() == target:
			return
		await _tap(KEY_TAB, 1)


func _open_page(page: String) -> bool:
	var button := _button(_hud, page, true)
	if button == null:
		return false
	if not _ring().visible:
		await _tap(KEY_ENTER)
	button.button_pressed = true
	await _frames(8)
	return _panel() != null


func _button(within: Node, text: String, is_hidden := false) -> Button:
	for button: Button in within.find_children("*", "Button", true, false):
		if button.text == text and (is_hidden or button.is_visible_in_tree()):
			return button
	return null


func _view() -> Vector2:
	if _main.get("_stage") != null:
		var focus: Vector3 = _main.get("_stage").get("Camera").get("Focus")
		return Vector2(focus.x, focus.z) * 60.0
	return _main.get("_camera").position


func _wait(seconds: float) -> void:
	var until := Time.get_ticks_msec() + int(seconds * 1000)
	while Time.get_ticks_msec() < until:
		await process_frame


func _key(key: Key, is_down: bool) -> void:
	var event := InputEventKey.new()
	event.keycode = key
	event.physical_keycode = key
	event.pressed = is_down
	Input.parse_input_event(event)
	await _frames(1)


func _tap(key: Key, frames := 2) -> void:
	await _key(key, true)
	await _key(key, false)
	await _frames(frames)
