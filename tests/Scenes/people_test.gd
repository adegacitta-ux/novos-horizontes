extends "map_and_camera_test.gd"
## Confere Moradores: a galeria de retratos, os filtros, a busca, as casas e a ficha de cada um, sem esconder o mundo.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/people_test.gd [-- --mundo=1]

const SAVE := "teste-moradores"
const ANA := 2

## Quanto da tela a interface pode cobrir com a galeria ou a ficha aberta, a mesma regra dos outros grupos. A ficha cobria 84%.
const MOST_OPEN := 0.5

var _main: Node
var _hud: Control


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/heritage.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	await _check_first_day()
	_main.call("LoadFromMenu", SAVE)
	_hud.SetColumns(true, false)
	await _frames(60)
	await _press_button(_main, "Escolher Pedro")
	_main.call("SetSpeed", 0)
	await _press_button(_main, "Pessoas")
	await _frames(60)
	await _check_filters()
	await _check_search()
	await _check_houses()
	await _check_sheet()
	await _check_room()
	_hud.SetColumns(false, false)
	await _frames(3)
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## No começo são poucos: linhas largas, com as necessidades e a tarefa de cada um, sem filtros.
func _check_first_day() -> void:
	await _press_button(_main, "Nova Partida")
	_main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(_main, "Feminino")
	await _press_button(_main, "Embarcar")
	await _tap(KEY_ESCAPE)
	await _frames(60)
	await _press_button(_main, "Começar")
	_hud.SetColumns(true, false)
	await _frames(30)
	_check(_cards().size() == 4 and _shown("PeopleTools") == null, "no primeiro dia são quatro linhas, sem filtros")
	_check(_words(_cards()[1]).has("Sede") and _cards()[1].find_children("*", "OptionButton", true, false).any(func(b: Control) -> bool: return b.is_visible_in_tree()),
		"cada linha mostra as necessidades e a tarefa")


## Cada filtro mostra tantos cartões quantos o botão diz.
func _check_filters() -> void:
	_check(_people().columns == 3 and _shown("PeopleTools") != null, "com a vila crescida, a galeria tem três colunas e filtros")
	var everyone := _cards().size()
	for filter: String in ["NeedsYou", "AtWork", "Free", "Young"]:
		var button: Button = _shown("Filter_" + filter)
		await _click(_center(button))
		await _frames(20)
		_check(button.button_pressed and _cards().size() == int(button.text.get_slice(" ", button.text.get_slice_count(" ") - 1)),
			"o filtro %s mostra %d" % [button.text, _cards().size()])
		_check(_cards().size() < everyone, "e esconde os outros")
		if filter == "NeedsYou":
			_check(_cards().all(func(card: Node) -> bool: return _words(card).any(func(text: String) -> bool: return text.begins_with("! "))), "e cada cartão diz por quê")
	await _click(_center(_shown("Filter_All")))
	await _frames(20)
	_check(_cards().size() == everyone, "Todos traz a vila inteira de volta")


## Quem escreve um nome não mexe na câmera nem na velocidade, e Esc limpa a busca antes de fechar qualquer coisa.
func _check_search() -> void:
	var everyone := _cards().size()
	var search: LineEdit = _shown("PeopleSearch")
	await _click(_center(search))
	await _frames(2)
	_check(search.has_focus(), "um clique abre a busca")
	var before := _look()
	for letter: String in "gloria":
		await _type(letter)
	Input.action_press("camera_left")
	await _frames(20)
	Input.action_release("camera_left")
	_check(search.text == "gloria" and _look().is_equal_approx(before), "escrever não anda com a câmera")
	_check(_cards().size() == 1 and _words(_cards()[0]).any(func(text: String) -> bool: return text.begins_with("Glória")), "a busca acha Glória mesmo sem acento")
	await _tap(KEY_ESCAPE)
	await _frames(20)
	_check(search.text == "" and not search.has_focus() and _cards().size() == everyone and not _hud.Menu.visible, "Esc limpa a busca e a lista volta")
	Input.action_press("camera_left")
	await _frames(20)
	Input.action_release("camera_left")
	_check(not _look().is_equal_approx(before), "e a câmera volta a responder")


## Cada casa mostra os rostos de quem mora nela, e um rosto abre a ficha.
func _check_houses() -> void:
	await _press_button(_main, "Casas")
	await _frames(20)
	_check(_shown("PeopleTools") == null, "por casas, os filtros saem")
	var face: Button = _shown("Face%d" % ANA)
	_check(face != null and face.tooltip_text.contains("Ana"), "a casa mostra o rosto de Ana")
	await _press_node(face)
	_check(_shown("Person") != null and _words(_shown("Person")).any(func(text: String) -> bool: return text.begins_with("Ana, ")), "o rosto abre a ficha dela")
	await _press_node(_shown("BackToPeople"))
	_check(_shown("Person") == null and _shown("Houses") != null, "Todos volta para onde estava")
	await _press_button(_main, "Pessoas")
	await _frames(6)


## A ficha toma o lugar da galeria, tem duas páginas, leva de uma pessoa a outra e deixa o cartão do objetivo à vista.
func _check_sheet() -> void:
	await _press_node(_shown("Mood%d" % ANA))
	_check(_shown("Person") != null and _people().is_visible_in_tree() == false, "a ficha toma o lugar da galeria")
	_check(_shown("Aim") != null, "e o cartão do objetivo continua à vista")
	_check(_words(_shown("Person")).has("O que pesa no humor") and not _words(_shown("Person")).has("Aptidões"), "a ficha abre em Agora")
	await _press_node(_shown("PersonLifeTab"))
	for title: String in ["De onde veio", "O que não esquece", "Aptidões", "Lugares que conhece"]:
		_check(_words(_shown("Person")).has(title), "a página Vida tem %s" % title)
	await _press_node(_shown("PersonNowTab"))
	var friend: Button = _hud.find_children("Bond*", "Button", true, false).filter(func(b: Button) -> bool: return b.is_visible_in_tree() and not b.disabled)[0]
	var name := friend.tooltip_text.trim_prefix("Ver ")
	await _press_node(friend)
	_check(_words(_shown("Person")).any(func(text: String) -> bool: return text.begins_with(name + ", ")), "o rosto de %s nas relações abre a ficha dessa pessoa" % name)
	await _press_button(_main, "Fechar")
	await _frames(4)
	_check(_shown("Person") == null and _people().is_visible_in_tree(), "Fechar volta à galeria")
	await _press_node(_shown("Mood%d" % ANA))
	await _click(_center(_button(_main, "Moradores")))
	await _frames(4)
	_check(_shown("Person") == null and not _people().is_visible_in_tree(), "o botão Moradores fecha a gaveta inteira")
	await _click(_center(_button(_main, "Moradores")))
	await _frames(6)
	_check(_people().is_visible_in_tree(), "e outro clique abre a galeria")


## O mundo continua à vista, e nada sai da tela nem encosta na barra de baixo, mesmo com a letra maior.
func _check_room() -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		await _check_drawer("a galeria", _people(), scale)
		for page: String in ["PersonNowTab", "PersonLifeTab"]:
			_hud.OpenPerson(ANA)
			await _frames(4)
			await _press_node(_shown(page))
			await _check_drawer("a ficha", _shown("Person"), scale)
			await _press_button(_main, "Fechar")
			await _frames(6)


func _check_drawer(what: String, inside: Node, scale: float) -> void:
	while inside.get_parent() != _hud:
		inside = inside.get_parent()
	var frame: Rect2 = inside.get_global_rect()
	_check(root.get_visible_rect().grow(1).encloses(frame), "com o texto %.1f, %s cabe na tela" % [scale, what])
	_check(not frame.intersects(_shown("Dock").get_global_rect()), "e não cobre os grupos")
	if scale == 1.0:
		_check(_covered() <= MOST_OPEN, "com %s aberta, a interface cobre %d%%" % [what, roundi(_covered() * 100)])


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


func _people() -> GridContainer:
	return _hud.find_child("PeopleGrid", true, false)


func _cards() -> Array:
	return _people().get_children().filter(func(card: Control) -> bool: return card.visible)


func _press_node(button: Button) -> void:
	button.pressed.emit()
	await _frames(6)


func _type(letter: String) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = OS.find_keycode_from_string(letter.to_upper())
		event.physical_keycode = event.keycode
		event.unicode = letter.unicode_at(0) if pressed else 0
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)


## Para onde a câmera do modo atual olha.
func _look() -> Vector3:
	var in_3d := root.get_camera_3d()
	if in_3d != null and in_3d.current:
		return in_3d.global_position
	var flat := root.get_camera_2d()
	return Vector3(flat.global_position.x, flat.global_position.y, 0)


func _shown(node: String) -> Control:
	for control: Control in _hud.find_children(node, "Control", true, false):
		if control.is_visible_in_tree():
			return control
	return null


func _words(node: Node) -> Array:
	return node.find_children("*", "Label", true, false).filter(func(label: Label) -> bool: return label.is_visible_in_tree()).map(func(label: Label) -> String: return label.text)
