extends SceneTree
## A herança entre gerações e a noite que passa depressa: a pergunta da criança, a opinião de quem pode suceder, a
## resposta à promessa e a página do que passa adiante, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/heritage_test.gd

const SAVE := "teste-heranca"
const ASKING := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.49-dia-100.json"
const MOURNING := "res://tests/Scenes/heritage.json"

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path("user://saves"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		await _set_mode(mode)
		print("--- ", mode)
		await _check_tale()
		await _check_succession(mode == "2D")
	await _check_night()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _set_mode("2D")
	DirAccess.remove_absolute(_path())
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_tale() -> void:
	await _start(ASKING)
	_check(_hud.IsDialogOpen and _sees("De onde a gente veio?"), "a criança pergunta de onde a família veio")
	await _check_fits("Ainda não")
	_press("Uma versão bonita")
	await _frames(10)
	_check(not _hud.IsDialogOpen, "com a resposta, a conversa termina")
	_main.call("SetSpeed", 0)
	_hud.OpenChronicle()
	await _frames(6)
	_press("O que passa adiante")
	await _frames(6)
	_check(_sees("contou uma versão mais bonita"), "a página do que passa adiante guarda a versão contada")
	_check(_sees("A vila abriu a porta"), "a página conta os fatos pelos quais a vila é lembrada")


func _check_succession(waits_for_evening: bool) -> void:
	await _start(MOURNING)
	_check(_hud.IsDialogOpen and _sees("a promessa: "), "na sucessão, cada um diz o que faria com a promessa, e por quê")
	await _check_fits("Escolher Pedro")
	_press("Escolher Pedro")
	await _frames(4)
	_check(not _hud.IsDialogOpen, "com a escolha, a vila segue")
	if not waits_for_evening:
		return
	_main.call("SetSpeed", 3)
	var is_asked := false
	for i in range(3000):
		await process_frame
		if _hud.IsDialogOpen:
			if _sees("O que Pedro faz com a promessa?"):
				is_asked = true
				break
			# Outra conversa apareceu antes: a primeira resposta serve.
			_hud.find_child("Answers", true, false).get_child(0).pressed.emit()
	_check(is_asked, "na primeira noite calma, quem herdou responde à promessa")
	if not is_asked:
		return
	await _check_fits("Abandonar")
	_press("Adaptar")
	await _frames(6)
	_main.call("SetSpeed", 0)
	_hud.OpenChronicle()
	await _frames(6)
	_press("O que passa adiante")
	await _frames(6)
	_check(_sees("Pedro herdou a promessa"), "a página guarda o que cada herdeiro fez")


func _check_night() -> void:
	print("--- a noite")
	await _start(ASKING)
	_press("Ainda não")
	await _frames(3)
	_main.call("SetSpeed", 1)
	var has_run := false
	var has_woken := false
	for i in range(4000):
		await process_frame
		if _hud.IsDialogOpen:
			break
		has_run = has_run or _speed() == 3
		if has_run and _clock().contains("06:"):
			await _frames(10)
			has_woken = _speed() == 1
			break
	_check(has_run, "com o fundador dormindo, a noite passa a 10x")
	_check(has_woken, "ao levantar, o tempo volta ao normal")
	await _frames(300)
	_check(not _shown("*").any(func(b: Button) -> bool: return b.text.contains("Aguardando você")), "de manhã, o fundador começa o dia sem esperar um clique")


func _start(sample: String) -> void:
	DirAccess.copy_absolute(ProjectSettings.globalize_path(sample), _path())
	_main.call("LoadFromMenu", SAVE)
	await _frames(8)


func _path() -> String:
	return ProjectSettings.globalize_path("user://saves").path_join(SAVE + ".json")


func _set_mode(mode: String) -> void:
	await _start(ASKING)
	_press("Ainda não")
	await _frames(3)
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press(mode)
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


## Com o texto no maior tamanho, a conversa inteira cabe na tela.
func _check_fits(button: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var dialog: Control = _hud.find_child("Answers", true, false).get_parent()
		_check(_is_inside(_button(button)) and _is_inside(dialog), "com o texto %.1f, a conversa cabe na tela" % scale)


func _speed() -> int:
	for i in 4:
		for name: String in [["Pausa", "Normal", "Rápido", "Muito rápido"][i], ["Pausa", "1x", "3x", "10x"][i]]:
			if _shown("*").any(func(b: Button) -> bool: return b.text == name and b.button_pressed):
				return i
	return -1


func _clock() -> String:
	return _hud.find_child("Clock", true, false).text


## Os botões à vista com esse nome.
func _shown(pattern: String) -> Array[Node]:
	return _main.find_children(pattern, "Button", true, false).filter(func(row: Button) -> bool: return row.is_visible_in_tree())


func _is_inside(control: Control) -> bool:
	return control != null and root.get_visible_rect().grow(1).encloses(control.get_global_rect())


func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(5)


func _press(text: String) -> void:
	var button := _button(text)
	_check(button != null, "há um botão %s" % text)
	if button != null:
		if button.toggle_mode:
			button.button_pressed = true
		button.pressed.emit()


## O primeiro botão à vista cujo texto começa assim.
func _button(text: String) -> Button:
	for button: Button in _main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and button.text.begins_with(text):
			return button
	return null


func _sees(text: String) -> bool:
	for kind: String in ["Label", "RichTextLabel"]:
		for label: Control in _main.find_children("*", kind, true, false):
			if label.is_visible_in_tree() and label.get("text").contains(text):
				return true
	return false


func _tap(key: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = key
		event.physical_keycode = key
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _check(condition: bool, what: String) -> void:
	print("%s %s" % ["ok    " if condition else "FALHOU", what])
	if not condition:
		_failures += 1
