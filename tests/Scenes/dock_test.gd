extends "map_and_camera_test.gd"
## Confere a tela principal: os cinco grupos de baixo, o cartão do objetivo e a faixa do alto, sem esconder o mundo.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/dock_test.gd [-- --mundo=1]

const SAVE := "teste-grupos"

## Cada grupo com página e o que abre nele.
const GROUPS := {
	"Trabalho": ["Prioridades", "Ferramentas"],
	"História": ["Crônica", "Jornal", "Caderno"],
}

## Quanto da tela a interface pode cobrir sem painel aberto e com qualquer grupo aberto. Antes desta tela eram 40% e 67%.
const MOST_CLOSED := 0.2
const MOST_OPEN := 0.5

## O livro da História é para ler: ocupa o meio da tela, como no protótipo aprovado (74%), e o mundo continua em volta.
const MOST_BOOK := 0.77

var _main: Node
var _hud: Control


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/village.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", SAVE)
	_hud.SetColumns(false, false)
	await _frames(6)
	_main.call("SetSpeed", 0)
	await _frames(6)
	await _check_top()
	await _check_groups()
	await _check_one_at_a_time()
	await _check_card()
	await _check_room()
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A faixa do alto diz dia, hora e estoque, e as velocidades respondem ao clique.
func _check_top() -> void:
	_check(_shown("Day").text.begins_with("Dia ") and _shown("Clock").text.contains(" · "), "a faixa diz o dia, a estação e a hora")
	for resource: String in ["Water", "Food", "Wood"]:
		var item := _shown("Stock_" + resource)
		_check(item != null and item.tooltip_text != "", "o estoque de %s aparece e se explica" % resource)
	for speed: int in [1, 2, 0]:
		await _click(_center(_shown("Speed_%d" % speed)))
		await _frames(3)
		_check(_shown("Speed_%d" % speed).button_pressed, "o botão de velocidade %d responde" % speed)
	for part: String in ["Speed_0", "Speed_1", "Speed_2", "Speed_3", "MenuButton"]:
		_check(_shown(part).tooltip_text != "", "o ícone %s diz para que serve" % part)


## Um clique abre o grupo e outro fecha; ele volta na última página usada.
func _check_groups() -> void:
	for group: String in GROUPS:
		await _press_button(_main, group)
		await _frames(3)
		_check(_button(_main, group).button_pressed, "%s fica marcado enquanto está aberto" % group)
		for page: String in GROUPS[group]:
			if _button(_main, page) == null:
				_check(page == "Jornal", "%s tem a página %s" % [group, page])
				continue
			if not _button(_main, page).button_pressed:
				await _press_button(_main, page)
				await _frames(3)
			_check(_open_pages(group) == [page], "em %s, a página %s abre sozinha" % [group, page])
		var last: Array = _open_pages(group)
		await _press_button(_main, group)
		await _frames(3)
		_check(not _button(_main, group).button_pressed and _button(_main, GROUPS[group][0]) == null, "outro clique fecha %s e guarda as páginas" % group)
		await _press_button(_main, group)
		await _frames(3)
		_check(_open_pages(group) == last, "%s volta na última página usada" % group)
		await _tap(KEY_ESCAPE)
		await _frames(3)
		_check(not _button(_main, group).button_pressed and not _hud.Menu.visible, "Esc fecha %s sem abrir o menu" % group)


## Abrir um grupo fecha o outro, e nenhum fica marcado por engano.
func _check_one_at_a_time() -> void:
	for group: String in ["Construir", "Trabalho", "Moradores", "Armazém", "História", "Moradores", "Construir"]:
		await _press_button(_main, group)
		await _frames(4)
		var pressed: Array = ["Construir", "Moradores", "Trabalho", "Armazém", "História"].filter(func(name: String) -> bool: return _button(_main, name).button_pressed)
		_check(pressed.has(group) and pressed.filter(func(name: String) -> bool: return name != "Moradores").size() <= 1, "ao abrir %s, os outros fecham: %s" % [group, pressed])
	_hud.SetColumns(false, false)
	await _tap(KEY_ESCAPE)
	await _frames(3)
	_check(_button(_main, "Demolir") == null and not _hud.Menu.visible, "Esc fecha também a bandeja de obras")


## Fechado, o cartão diz a meta e o próximo passo; aberto, o motivo e os acontecimentos.
func _check_card() -> void:
	var card: Control = _hud.find_child("Reports", true, false)
	var small := card.size.y
	_check(_shown("Aim") != null and _words(_shown("Aim")).size() > 1, "o cartão fechado diz a meta")
	await _click(_center(_shown("ReportsHeader")))
	await _frames(5)
	_check(_words(_hud).has("Acontecimentos") and card.get_parent().size.y >= small, "um clique abre o motivo e os acontecimentos")
	await _click(_center(_shown("ReportsHeader")))
	await _frames(5)
	_check(not _words(_hud).has("Acontecimentos"), "outro clique recolhe")


## O mundo continua à vista, e nada sai da tela nem com a letra maior.
func _check_room() -> void:
	var closed := _covered()
	_check(closed <= MOST_CLOSED, "sem painel aberto, a interface cobre %d%% da tela" % roundi(closed * 100))
	for group: String in ["Construir", "Moradores", "Trabalho", "Armazém", "História"]:
		_button(_main, group).pressed.emit()
		await _frames(5)
		var open := _covered()
		_check(open <= (MOST_BOOK if group == "História" else MOST_OPEN), "com %s aberto, a interface cobre %d%%" % [group, roundi(open * 100)])
		_button(_main, group).pressed.emit()
		await _frames(3)
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		for part: String in ["Day", "Clock", "Stock_Food", "Speed_3", "MenuButton", "ReportsHeader", "Dock", "CameraFrame"]:
			_check(root.get_visible_rect().grow(1).encloses(_shown(part).get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, part])
		_check(not _shown("Dock").get_global_rect().intersects(_shown("CameraFrame").get_global_rect()), "e a câmera não encosta nos grupos")


## A parte da tela debaixo de algum painel ou botão da interface.
func _covered() -> float:
	var rects: Array[Rect2] = []
	for control: Control in _hud.find_children("*", "PanelContainer", true, false) + _hud.find_children("Dock_*", "Button", true, false):
		if control.is_visible_in_tree() and control.modulate.a > 0 and not control.get_theme_stylebox("panel") is StyleBoxEmpty:
			rects.append(control.get_global_rect())
	var screen := root.get_visible_rect().size
	var hits := 0
	for y in 90:
		for x in 160:
			var at := Vector2((x + 0.5) * screen.x / 160, (y + 0.5) * screen.y / 90)
			hits += int(rects.any(func(rect: Rect2) -> bool: return rect.has_point(at)))
	return hits / 14400.0


func _open_pages(group: String) -> Array:
	return GROUPS[group].filter(func(page: String) -> bool:
		var button := _button(_main, page)
		return button != null and button.button_pressed)


func _shown(node: String) -> Control:
	for control: Control in _hud.find_children(node, "Control", true, false):
		if control.is_visible_in_tree():
			return control
	return null


func _words(node: Node) -> Array:
	return node.find_children("*", "Label", true, false).filter(func(label: Label) -> bool: return label.is_visible_in_tree()).map(func(label: Label) -> String: return label.text)
