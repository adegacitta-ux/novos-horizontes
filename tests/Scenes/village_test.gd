extends SceneTree
## A vila grande: a lista que se abre por casas, a proposta de mais canteiros e a barra de cima, em 2D e em 3D.
## Uso: godot --path . -s tests/Scenes/village_test.gd

const SAVE := "teste-vila"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.48-dia-86.json"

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
		await _check_houses()
		await _check_bar()
		await _check_fields()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _open()
	await _tap(KEY_ESCAPE)
	_press("Opções")
	await _frames(3)
	_press("2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_houses() -> void:
	await _open()
	if _shown("PeopleHeader").is_empty():
		_press("Moradores")
		await _frames(4)
	var toggles := _shown("Members*")
	_check(toggles.size() > 3, "com muita gente, a lista já se abre por casas: %d famílias" % toggles.size())
	if toggles.is_empty():
		return
	var people: int = toggles[0].text.get_slice(" ", 1).to_int()
	_check(_shown("Member[0-9]*").is_empty(), "as casas começam fechadas")
	toggles[0].pressed.emit()
	await _frames(4)
	var members := _shown("Member*").filter(func(row: Button) -> bool: return not row.name.begins_with("Members"))
	_check(members.size() == people and members.all(func(row: Button) -> bool: return row.text.contains(": ")), "aberta, a casa mostra as %d pessoas e o que cada uma faz" % people)
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		var frame: Control = _hud.find_child("PeopleTabs", true, false).get_parent().get_parent()
		_check(_is_inside(frame), "com o texto %.1f, a lista com a casa aberta cabe na tela" % scale)
	members[0].pressed.emit()
	await _frames(4)
	_check(_button("Fechar") != null, "o clique em quem mora na casa abre o painel da pessoa")
	_press("Fechar")
	await _frames(3)
	_shown("Members*")[0].pressed.emit()
	await _frames(3)
	_check(_shown("Members*").size() == _shown("Member*").size(), "a seta fecha a casa de novo")


func _check_bar() -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		_check(_is_inside(_hud.find_child("Sound", true, false)), "com o texto %.1f, a barra de cima cabe na tela" % scale)


func _check_fields() -> void:
	_main.call("SetSpeed", 1)
	await _frames(30)
	_check(_sees("tem uma ideia: mais "), "alguém propõe os canteiros que faltam")
	_press("Ouvir ")
	await _frames(6)
	_check(_hud.IsDialogOpen and _sees("Já somos "), "a conversa diz quantas pessoas há e quantos canteiros faltam")
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		_check(_is_inside(_button("Concordar")), "com o texto %.1f, a conversa cabe na tela" % scale)
	_press("Concordar")
	await _frames(10)
	_check(not _hud.IsDialogOpen, "com um sim, a conversa fecha e o grupo começa")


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
