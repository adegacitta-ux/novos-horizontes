extends "map_and_camera_test.gd"
## Abre uma partida nova e confere os quatro quadros, a chegada, o Esc e a página na Crônica.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/opening_test.gd

const CHRONICLE_PIECES: Array[String] = ["onde a voz de cada um falhava", "queimava as portas", "apareceu um papel", "Levava doze pessoas", "Foi Teresa quem cortou"]
const OPENING_PIECES: Array[String] = ["A tempestade não deixou escolha.", "O mar levou o navio. E devolveu só o suficiente para passar a noite.", "4 conseguiram chegar à praia.", "A água está fria. A noite vai ser pior."]

const SAVE := "teste-abertura"

var _main: Node
var _narration: Control


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/fireside.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(5)
	_narration = _main.find_child("Narration", true, false)
	await _start("Teresa")
	await _check_scenes()
	await _check_landing()
	await _check_first_page()
	await _check_skip()
	DirAccess.remove_absolute(ProjectSettings.globalize_path("user://saves").path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(_failures)


func _start(name: String) -> void:
	await _press_button(_main, "Nova Partida")
	_main.find_child("FounderName", true, false).text = name
	await _press_button(_main, "Embarcar")
	await _frames(3)


func _check_scenes() -> void:
	var clock: Label = _main.find_child("Clock", true, false)
	_check(_narration.is_visible_in_tree() and not clock.is_visible_in_tree(), "a voz conta a história sem os painéis da partida")
	_check(_told().contains(OPENING_PIECES[0]), "o primeiro quadro apresenta o naufrágio")
	_check(_button(_main, "Pular") != null, "Pular está visível desde o primeiro quadro")
	_check(not _main.get_node("World").visible, "a ilha ainda não aparece")

	# Os quadros têm duração própria; avançar manualmente não depende do texto antigo.
	await _frames(60)
	_check(_told().contains(OPENING_PIECES[0]), "o primeiro quadro permanece legível")
	var text: Control = _narration.get_node("Story")
	_check(text.get_global_rect().position.y > 360, "o texto fica embaixo e não cobre o desenho")
	for scale: float in [1.5, 1.0]:
		_main.get_node("UI/Hud").SetScale(scale)
		await _frames(2)
		_check(root.get_visible_rect().encloses(text.get_global_rect()), "a narração cabe com texto a %d%%" % roundi(scale * 100))
	await _click(Vector2(640, 300))
	await _click(Vector2(640, 300))
	await _frames(32)
	_check(_told().contains(OPENING_PIECES[1]), "dois cliques seguidos passam um quadro só")
	await _tap(KEY_W)
	await _frames(3)
	_check(_told().contains(OPENING_PIECES[1]), "uma tecla sem ação não avança o quadro")
	await _tap(KEY_SPACE)
	await _frames(32)
	_check(_told().contains(OPENING_PIECES[2]), "Espaço avança para a contagem dos sobreviventes")
	await _tap(KEY_ENTER)
	await _frames(32)
	_check(_told().contains(OPENING_PIECES[3]), "Enter avança para a urgência da primeira noite")
	await _wait_until(func(): return _main.get_node_or_null("UI/Story") == null, 240)
	_check(_main.get_node_or_null("UI/Story") == null, "o quarto quadro encerra a abertura automaticamente")


func _check_landing() -> void:
	_check(_main.get_node_or_null("UI/Story") == null, "os desenhos da história saem da memória")
	_check(_main.get_node("World").visible, "a ilha aparece após a abertura")
	await _frames(3)
	_check(_told().contains("Faltava passar a noite") and _button(_main, "Começar") == null, "a chegada do barco vem antes do primeiro objetivo")
	await _frames(26 * 30)
	_check(_button(_main, "Começar") != null, "depois da chegada, o jogo explica o primeiro objetivo")
	_check(_main.find_child("Clock", true, false).text.contains("08:00"), "nenhum minuto passou durante a história")
	await _press_button(_main, "Começar")


## Uma partida de antes da história também tem a primeira página, com quem fundou o lugar.
func _check_first_page() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(3)
	_main.get_node("UI/Hud").OpenChronicle()
	await _frames(5)
	await _click(_main.find_child("Chronicle", true, false).find_child("Prologue", true, false).get_global_rect().get_center())
	await _frames(5)
	var text := ""
	for line: RichTextLabel in _main.find_child("Chronicle", true, false).find_children("*", "RichTextLabel", true, false):
		text += line.get_parsed_text() + "\n"
	for piece in CHRONICLE_PIECES.slice(0, 4) + ["Foi o fundador quem cortou", "Faltava passar a noite"]:
		_check(text.contains(piece), "a primeira página da Crônica guarda: %s" % piece)


func _check_skip() -> void:
	await _tap(KEY_ESCAPE)
	if _button(_main, "Menu inicial") == null:
		await _tap(KEY_ESCAPE)
	await _press_button(_main, "Menu inicial")
	await _frames(10)
	await _start("")
	for scene in 3:
		await _click(Vector2(640, 300))
		await _frames(32)
	await _wait_until(func(): return _told().contains(OPENING_PIECES[3]), 120)
	_check(_told().contains(OPENING_PIECES[3]), "sem nome escolhido, a abertura chega ao último quadro")
	await _tap(KEY_ESCAPE)
	await _frames(3)
	_check(_main.get_node_or_null("UI/Story") == null and _button(_main, "Começar") != null, "Esc pula a história e a chegada")
	_check(not _narration.is_visible_in_tree(), "e a narração some")


func _told() -> String:
	return _narration.Told


func _wait_until(condition: Callable, max_frames: int) -> void:
	for frame in max_frames:
		if condition.call():
			return
		await process_frame
