extends SceneTree
## A noite mais fria: a vila de perto, quem tem roupa, as escolhas e a manhã seguinte, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/cold_night_test.gd

const SAVE := "teste-frio"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.35-dia-11.json"

var _main: Node
var _hud: Node
var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		await _open()
		await _tap(KEY_ESCAPE)
		_press("Opções")
		await _frames(3)
		_press(mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		print("--- ", mode)
		await _check_coat()
		await _check_fire()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_coat() -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(60)
	_check(_hud.IsDialogOpen and _sees("A noite mais fria"), "às 21h a vila conta o que tem")
	var near := _closeness()
	_check(_sees("sem roupa de pele") and _sees("Falta roupa de pele para Clara"), "a tela diz quem está sem roupa")
	_check(_sees("Lenha: 37. O fogo pede 10") and _sees("Comida: "), "a lenha e a comida estão à vista")
	for option: String in ["Aceitar a roupa de Bento", "Dar a sua a Clara", "Fogo alto a noite toda", "Cada um com o que tem"]:
		_check(_button(option) != null, "a escolha %s está à vista" % option)
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(40)
		var panel: Control = _hud.find_child("ColdNight", true, false)
		_check(root.get_visible_rect().encloses(panel.get_global_rect()), "com o texto %.1f, o painel cabe na tela" % scale)
	await _tap(KEY_SPACE)
	await _frames(30)
	_check(_hud.IsDialogOpen, "a barra de espaço não responde uma pergunta de verdade")
	_press("Aceitar a roupa de Bento")
	await _frames(40)
	_check(not _hud.IsDialogOpen, "respondida, a noite segue")
	_check(near > _closeness() * 1.2, "a câmera, que tinha chegado perto do fogo, volta para onde estava")
	_main.call("SetSpeed", 3)
	for i in 1500:
		await process_frame
		if _button("Ler") != null and _sees("A noite mais fria passou"):
			break
	_press("Ler")
	await _frames(5)
	_check(_sees("Bento deu a sua a Clara") and _sees("Bento perdeu o calor do corpo"), "de manhã, a causa e o efeito aparecem juntos")
	_press("Ver a crônica")
	await _frames(10)
	_check(_sees("Na noite mais fria do primeiro inverno"), "a crônica guarda a noite")


func _check_fire() -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(60)
	_press("Fogo alto a noite toda")
	await _frames(20)
	var wood: String = _hud.find_child("Stock_Wood", true, false).find_children("*", "Label", true, false)[0].text
	_check(not _hud.IsDialogOpen and wood == "23", "o fogo alto gasta a lenha na hora")


## Quanto a câmera está perto: cresce ao se aproximar, no 2D e no 3D.
func _closeness() -> float:
	var camera := root.get_camera_3d()
	return _main.get_node("Camera").zoom.x if camera == null else 100.0 / camera.Distance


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
