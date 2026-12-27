extends "map_and_camera_test.gd"
## Joga um assentamento pronto como quem usa uma mão só, texto grande ou outra janela, e confere a página Conhecimento.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/comfort_test.gd

const SAVE := "teste-conforto"
## Cada página da barra de baixo, com o grupo em que ela mora.
const PANELS := {
	"Prioridades": "Trabalho", "Ferramentas": "Trabalho", "Entrou": "Armazém",
	"Crônica": "História", "Jornal": "História", "Conhecimento": "História",
}

var _main: Node
var _hud: Control
var _camera: Camera2D


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/village.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	_camera = _main.get_node("Camera")
	await _frames(3)
	_main.call("LoadFromMenu", SAVE)
	await _frames(10)
	await _check_tool_dropping()
	await _check_camera_buttons()
	await _check_focus()
	await _check_knowledge()
	await _check_large_text()
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O clique direito larga a ferramenta, mas arrastar a câmera com ele não; e há um botão para quem não usa o direito.
func _check_tool_dropping() -> void:
	var drop: Button = _main.find_child("Drop", true, false)
	_check(not drop.visible, "sem ferramenta, não há o que largar")
	await _press_button(_main, "Construir")
	await _press_button(_main, "Demolir")
	_check(drop.is_visible_in_tree(), "com a ferramenta na mão, aparece o botão Largar")
	var before := _camera.position
	await _drag(Vector2(120, 0))
	_check(_camera.position.x < before.x - 50.0, "o botão direito arrasta a câmera")
	_check(drop.visible, "arrastar a câmera não larga a ferramenta")
	await _drag(Vector2.ZERO)
	_check(not drop.visible, "o clique direito parado larga a ferramenta")
	await _press_button(_main, "Demolir")
	await _press_button(_main, "Largar")
	_check(not drop.visible, "o botão Largar larga a ferramenta")
	await _tap(KEY_ESCAPE)
	_check(not _button(_main, "Construir").button_pressed and not _hud.Menu.visible, "Esc fecha a bandeja de obras")


func _check_camera_buttons() -> void:
	var zoom := _camera.zoom.x
	await _click(_center(_main.find_child("Camera_zoom_in", true, false)))
	await _frames(30)
	_check(_camera.zoom.x > zoom, "o botão da tela aproxima")
	await _click(_center(_main.find_child("Camera_zoom_out", true, false)))
	await _frames(30)
	_check(is_equal_approx(_camera.zoom.x, zoom), "o botão da tela afasta")
	var away := _camera.position
	await _click(_center(_main.find_child("Camera_founder", true, false)))
	await _frames(60)
	_check(_camera.position.distance_to(away) > 50.0, "o botão da tela volta ao fundador")
	_check(not _main.find_child("Camera_turn_left", true, false).visible, "no 2D não há botão de girar")


func _check_focus() -> void:
	var clock: Label = _main.find_child("Clock", true, false)
	await _tap(KEY_1)
	_main.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	await _frames(3)
	var stopped := clock.text
	await _frames(270)
	_check(clock.text == stopped, "trocar de janela pausa a partida")
	_main.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "Pausar ao trocar de janela: sim")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)
	await _tap(KEY_1)
	stopped = clock.text
	_main.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	await _frames(270)
	_check(clock.text != stopped, "quem desliga a opção deixa a partida correr")
	await _tap(KEY_SPACE)
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "Pausar ao trocar de janela: não")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


func _check_knowledge() -> void:
	await _press_button(_main, "História")
	await _press_button(_main, "Conhecimento")
	var panel: Control = _main.find_child("Knowledge", true, false)
	_check(panel.is_visible_in_tree(), "a página Conhecimento abre")
	var title: Label = panel.find_child("LessonTitle", true, false)
	var text: Label = panel.find_child("LessonText", true, false)
	var names := panel.find_children("*", "Button", true, false).map(func(button: Button) -> String: return button.text)
	_check(names.size() > 12, "um assentamento já tem muitos assuntos: %d" % names.size())
	var problems: Array = []
	for lesson: String in names:
		_button(panel, lesson).pressed.emit()
		await _frames(2)
		if title.text != lesson or text.text.length() < 40 or text.text.contains("{"):
			problems.append(lesson)
	_check(problems.is_empty(), "cada assunto abre a sua explicação %s" % [problems])
	await _tap(KEY_ESCAPE)
	_check(not panel.is_visible_in_tree(), "Esc fecha a página")


## Com qualquer tamanho de texto, nada sai da tela, com cada grupo e cada página abertos.
func _check_large_text() -> void:
	for scale: float in [1.0, 1.15, 1.3, 1.5]:
		_hud.SetScale(scale)
		await _check_inside(scale, "sem painel")
		for group: String in ["Construir", "Moradores"]:
			_button(_main, group).pressed.emit()
			await _check_inside(scale, group)
			_button(_main, group).pressed.emit()
		for panel: String in PANELS:
			_button(_main, PANELS[panel]).pressed.emit()
			await _frames(2)
			var page := _button(_main, panel)
			if page != null:
				page.button_pressed = true
			await _check_inside(scale, panel)
			_button(_main, PANELS[panel]).pressed.emit()
			await _frames(2)
	_hud.SetScale(1.0)


func _check_inside(scale: float, what: String) -> void:
	await _frames(6)
	var problems := _outside()
	_check(problems.is_empty(), "texto %.2f, %s: tudo dentro da tela %s" % [scale, what, problems])


func _outside() -> Array:
	var screen := root.get_visible_rect().grow(1)
	var problems: Array = []
	for control: Control in _hud.find_children("*", "Button", true, false) + _hud.find_children("*", "PanelContainer", true, false):
		if not control.is_visible_in_tree() or control.size == Vector2.ZERO or _is_scrolled(control):
			continue
		if not screen.encloses(control.get_global_rect()):
			problems.append(control.text if control is Button else str(control.name))
	return problems


func _is_scrolled(control: Node) -> bool:
	while control != null:
		control = control.get_parent()
		if control is ScrollContainer:
			return true
	return false
