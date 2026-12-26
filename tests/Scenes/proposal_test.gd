extends SceneTree
## Obras propostas pelos moradores: o aviso, a conversa e as três respostas, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/proposal_test.gd

const SAVE := "teste-proposta"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.31-dia-14.json"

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
		await _check_yes()
		await _check_place()
		await _check_not_now()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_yes() -> void:
	await _open()
	_main.call("SetSpeed", 1)
	await _frames(10)
	_check(not _hud.IsDialogOpen, "a proposta chega sem parar o tempo")
	_check(_sees("tem uma ideia: roda de conversa"), "o aviso diz quem quer falar e de quê")
	_check(_button("Ouvir ") != null, "o próximo passo também leva à conversa")
	await _hear()
	_check(_hud.IsDialogOpen and _sees("Roda de conversa: 12 madeira"), "a conversa mostra o motivo e o custo")
	_press("Concordar")
	await _frames(20)
	_check(not _hud.IsDialogOpen and not _sees("tem uma ideia"), "respondida, a conversa e o aviso somem")
	_check(_sees("O grupo ergue a obra"), "com um sim, o grupo começa sem mais ordens")


func _check_place() -> void:
	await _open()
	await _hear()
	_press("Quero escolher o lugar")
	await _frames(20)
	_check(_sees("Escolha o lugar: roda de conversa"), "quem lidera pode escolher o lugar")
	var button := _button("Roda de conversa")
	_check(button != null and button.button_pressed, "a obra já vem escolhida na barra")
	await _tap(KEY_ESCAPE)


func _check_not_now() -> void:
	await _open()
	await _hear()
	_press("Agora não")
	await _frames(20)
	_check(not _hud.IsDialogOpen and _button("Ouvir ") == null, "depois de um não, ninguém insiste")


func _open() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(5)


func _hear() -> void:
	_main.call("SetSpeed", 1)
	await _frames(10)
	_press("Ouvir ")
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
