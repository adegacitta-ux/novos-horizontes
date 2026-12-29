extends "people_test.gd"
## Confere Construir e Trabalho: os cartões das obras, o custo e o que falta, as prioridades e as ferramentas, sem esconder o mundo.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/work_test.gd [-- --mundo=1]

const WORK_SAVE := "teste-trabalho"


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/heritage.json"), folder.path_join(WORK_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", WORK_SAVE)
	_hud.SetColumns(false, false)
	await _frames(60)
	await _press_button(_main, "Escolher Pedro")
	_main.call("SetSpeed", 0)
	await _check_works()
	await _check_priorities()
	await _check_tools()
	await _check_space()
	await _frames(3)
	DirAccess.remove_absolute(folder.path_join(WORK_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Cada obra mostra o desenho, o nome e o custo; o que falta leva um sinal, e a linha de cima diz por quê.
func _check_works() -> void:
	await _press_button(_main, "Construir")
	await _frames(20)
	var works := _hud.find_children("Build_*", "Button", true, false).filter(func(b: Button) -> bool: return b.is_visible_in_tree())
	_check(works.size() >= 2, "Construir mostra %d obras" % works.size())
	for work: Button in works:
		_check(work.text != "" and _drawing(work), "%s tem desenho e nome" % work.text)
		_check(work.get_theme_font("font").get_string_size(work.text, HORIZONTAL_ALIGNMENT_LEFT, -1, work.get_theme_font_size("font_size")).x <= work.size.x - 6, "e o nome cabe inteiro")
		_check(not _words(work).filter(func(text: String) -> bool: return text.trim_prefix("!").is_valid_int()).is_empty(), "e custo")
		_check(work.disabled == _words(work).any(func(text: String) -> bool: return text.begins_with("!")), "e só fica apagada quando falta algo, com o sinal no que falta")
	var note: Label = _shown("BuildNote")
	_check(note.text.contains("A vila já tem: barraca"), "a linha de cima diz o que a vila já tem")
	var shop: Button = _shown("Build_Workshop")
	await _move_mouse(_center(shop))
	await _frames(4)
	_check(note.text.contains("negócio") and note.text.contains("Faltam moedas"), "apontar a oficina diz para que serve e o que falta: %s" % note.text)
	var torch: Button = _shown("Build_Torch")
	await _click(_center(torch))
	await _frames(4)
	_check(torch.button_pressed, "o clique escolhe a tocha")
	await _tap(KEY_ESCAPE)
	await _frames(4)
	_check(not torch.button_pressed and not _hud.Menu.visible, "e Esc a larga")


## Cada meta tem estoque, rostos de quem está nela e quatro níveis; as páginas trocam sem sair da gaveta.
func _check_priorities() -> void:
	await _press_button(_main, "Trabalho")
	await _open_page("Prioridades")
	await _frames(20)
	_check(_shown("Tray") == null, "abrir Trabalho fecha a bandeja de obras")
	for goal: String in ["Água", "Comida", "Madeira", "Pedra", "Peles", "Obras", "Animais", "Lavoura"]:
		_check(_words(_hud).has(goal), "%s está no quadro" % goal)
	var high: Button = _shown("WoodHigh")
	var normal: Button = _shown("WoodNormal")
	_check(normal.button_pressed and not high.button_pressed, "Madeira começa em Normal")
	await _click(_center(high))
	await _frames(6)
	_check(high.button_pressed and not normal.button_pressed, "um clique passa Madeira para Alta")
	await _click(_center(normal))
	await _frames(6)
	_check(normal.button_pressed, "e outro volta para Normal")
	_check(_words(_hud).any(func(text: String) -> bool: return text.begins_with("Ofícios:")) and _words(_hud).any(func(text: String) -> bool: return text.begins_with("Confiança")),
		"os ofícios e a confiança continuam no quadro")
	_check(_shown("Feast") != null, "e a festa também")


## Cada ferramenta tem desenho, custo e quantas o grupo tem.
func _check_tools() -> void:
	await _open_page("Ferramentas")
	await _frames(20)
	_check(_shown("WoodHigh") == null, "as ferramentas tomam o lugar das prioridades")
	for tool: String in ["Machado", "Martelo", "Balde", "Cesto", "Vara de pesca", "Rede de pesca", "Faca", "Lança", "Roupa de pele"]:
		var card := _button(_main, tool)
		_check(card != null and _drawing(card) and card.tooltip_text.contains("\n"), "%s tem desenho e explicação" % tool)
	_check(_words(_button(_main, "Machado")).has("5"), "o cartão conta os machados")
	await _click(_center(_button(_main, "Martelo")))
	await _frames(6)
	_check(_words(_hud).any(func(text: String) -> bool: return text.begins_with("Fabricando: martelo")), "o clique põe o martelo para fazer")
	await _press_button(_main, "Fechar")
	await _frames(6)
	_check(_button(_main, "Martelo") == null, "Fechar fecha a gaveta")


func _check_space() -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(8)
		await _press_button(_main, "Construir")
		await _frames(8)
		_check(root.get_visible_rect().grow(1).encloses(_shown("Tray").get_global_rect()), "com o texto %.1f, a bandeja cabe na tela" % scale)
		_check(scale > 1 or _covered() <= MOST_OPEN, "com ela aberta, a interface cobre %d%%" % roundi(_covered() * 100))
		await _press_button(_main, "Trabalho")
		for page: String in ["Prioridades", "Ferramentas"]:
			await _open_page(page)
			await _frames(8)
			_check_page(page, scale)
		await _press_button(_main, "Fechar")
		await _frames(6)


## O grupo reabre na última página, e clicar na página aberta a fecha.
func _open_page(page: String) -> void:
	if not _button(_main, page).button_pressed:
		await _press_button(_main, page)


func _check_page(page: String, scale: float) -> void:
	var frame: Control = _button(_main, "Fechar")
	while not frame is PanelContainer:
		frame = frame.get_parent()
	_check(root.get_visible_rect().grow(1).encloses(frame.get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, page])
	_check(not frame.get_global_rect().intersects(_shown("Dock").get_global_rect()), "e não cobre os grupos")
	_check(scale > 1 or _covered() <= MOST_OPEN, "com %s aberta, a interface cobre %d%%" % [page, roundi(_covered() * 100)])


func _drawing(card: Control) -> bool:
	return card.find_children("*", "TextureRect", true, false).any(func(picture: TextureRect) -> bool: return picture.is_visible_in_tree() and picture.texture != null)
