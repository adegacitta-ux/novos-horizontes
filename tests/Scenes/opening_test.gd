extends "map_and_camera_test.gd"
## Abre uma partida nova e confere a história do Constância: as seis cenas, o clique que passa, o Esc que pula e a página na Crônica.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/opening_test.gd

const PIECES: Array[String] = ["onde a voz de cada um falhava", "queimava as portas", "apareceu um papel", "Levava doze pessoas"]
const FOUNDER_LINE := "Foi Teresa quem cortou"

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
	await _start()
	await _check_scenes()
	await _check_landing()
	await _check_first_page()
	await _check_skip()
	DirAccess.remove_absolute(ProjectSettings.globalize_path("user://saves").path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(_failures)


func _start() -> void:
	await _press_button(_main, "Nova Partida")
	_main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(_main, "Embarcar")
	await _frames(3)


func _check_scenes() -> void:
	var clock: Label = _main.find_child("Clock", true, false)
	_check(_narration.is_visible_in_tree() and not clock.is_visible_in_tree(), "a voz conta a história sem os painéis da partida")
	_check(_told().contains(PIECES[0]), "a primeira cena é a da voz")
	_check(not _main.get_node("World").visible, "a ilha ainda não aparece")

	# A cena espera o tempo da leitura e segue sozinha.
	await _frames(150)
	_check(_told().contains(PIECES[0]), "dá tempo de ler a primeira cena")
	await _frames(120)
	_check(_told().contains(PIECES[1]), "sem clicar, a cena seguinte vem sozinha")
	for scale: float in [1.5, 1.0]:
		_main.get_node("UI/Hud").SetScale(scale)
		await _frames(2)
		var text: Control = _narration.get_node("Story")
		_check(root.get_visible_rect().encloses(text.get_global_rect()), "a narração cabe com texto a %d%%" % roundi(scale * 100))
	await _click(Vector2(640, 300))
	await _click(Vector2(640, 300))
	await _frames(32)
	_check(_told().contains(PIECES[2]), "dois cliques seguidos passam uma cena só")
	await _tap(KEY_W)
	await _frames(32)
	_check(_told().contains(PIECES[2]), "uma tecla qualquer não passa a cena")
	await _tap(KEY_SPACE)
	await _frames(32)
	_check(_told().contains(PIECES[3]), "Espaço passa a cena")
	await _tap(KEY_ENTER)
	await _frames(32)
	_check(_told().contains(FOUNDER_LINE), "Enter passa a cena e a história usa o nome escolhido")
	await _frames(300)
	var story: Node = _main.get_node("UI/Story")
	_check(story.get_node("Storm/StormFour").visible and not story.get_node("Storm/StormTwelve").visible, "depois do raio ficam quatro a bordo")


func _check_landing() -> void:
	await _click(Vector2(640, 300))
	await _frames(32)
	_check(_main.get_node_or_null("UI/Story") == null, "os desenhos da história saem da memória")
	_check(_told().contains("Faltava passar a noite"), "a última cena é a do barco que bate nas pedras")
	_check(_main.get_node("World").visible, "a ilha aparece")
	await _frames(26 * 30)
	_check(_button(_main, "Começar") != null, "depois da chegada, o jogo explica o primeiro objetivo")
	_check(_main.find_child("Clock", true, false).text.contains("08:00"), "nenhum minuto passou durante a história")
	await _press_button(_main, "Começar")
	var aim = _main.find_child("Aim", true, false)
	_check(aim != null and not aim.is_visible_in_tree(), "a meta não vira checklist enquanto o grupo ainda está na praia")


## Uma partida de antes da história também tem a primeira página, com quem fundou o lugar.
func _check_first_page() -> void:
	_main.call("LoadFromMenu", SAVE)
	await _frames(3)
	_main.get_node("UI/Hud").OpenChronicle()
	await _frames(5)
	await _press_button(_main, "Antes da ilha")
	await _frames(5)
	var text := ""
	for line: RichTextLabel in _main.find_child("Chronicle", true, false).find_children("*", "RichTextLabel", true, false):
		text += line.get_parsed_text() + "\n"
	# A partida antiga foi fundada por "Fundador": a Crônica guarda quem de fato fundou, sem inventar o nome da partida nova.
	for piece in PIECES + ["Foi o fundador quem cortou", "Faltava passar a noite"]:
		_check(text.contains(piece), "a primeira página da Crônica guarda: %s" % piece)


func _check_skip() -> void:
	await _tap(KEY_ESCAPE)
	if _button(_main, "Menu inicial") == null:
		await _tap(KEY_ESCAPE)
	await _press_button(_main, "Menu inicial")
	await _frames(10)
	await _start()
	for scene in 4:
		await _click(Vector2(640, 300))
		await _frames(32)
	_check(_told().contains(FOUNDER_LINE), "a frase continua certa com o nome escolhido")
	await _tap(KEY_ESCAPE)
	await _frames(3)
	_check(_main.get_node_or_null("UI/Story") == null and _button(_main, "Começar") != null, "Esc pula a história e a chegada")
	_check(not _narration.is_visible_in_tree(), "e a narração some")
 

func _told() -> String:
	return _narration.Told
