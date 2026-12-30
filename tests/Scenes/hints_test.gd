extends "map_and_camera_test.gd"
## Começa uma partida como quem nunca jogou e confere as dicas dos controles: uma por vez, somem quando o jogador faz o
## que elas dizem, cabem na tela e podem ser desligadas e pedidas de novo. No 2D e, com --mundo=1, no 3D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/hints_test.gd [-- --mundo=1] [--fotos=pasta]

const CELL := 1.75
const PREFERENCES := "user://preferencias.cfg"

var _main: Node
var _hud: Control
var _is_3d := false
var _photos := ""


func _run() -> void:
	# Sem desenhar cada quadro, o teste anda bem mais rápido; só as fotos precisam do desenho. Exige --fixed-fps.
	RenderingServer.render_loop_enabled = false
	for argument in OS.get_cmdline_user_args():
		_is_3d = _is_3d or argument == "--mundo=1"
		if argument.begins_with("--fotos="):
			_photos = argument.substr(8)
	var kept := FileAccess.get_file_as_bytes(PREFERENCES) if FileAccess.file_exists(PREFERENCES) else PackedByteArray()
	_forget_hints()
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	# As preferências guardam a lista como outro teste a deixou.
	_hud.SetColumns(false, false)
	await _check_landing()
	await _check_camp()
	await _check_off_and_on()

	# As dicas aprendidas ficam nas preferências; quem rodou o teste recebe as suas de volta.
	var file := FileAccess.open(PREFERENCES, FileAccess.WRITE)
	file.store_buffer(kept)
	file.close()
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_landing() -> void:
	await _press_button(_main, "Nova Partida")
	_main.find_child("FounderName", true, false).text = "Teresa"
	await _press_button(_main, "Feminino")
	await _press_button(_main, "Embarcar")
	await _tap(KEY_ESCAPE)
	await _frames(60)
	_check(not _hint().visible, "com a apresentação aberta não há dica")
	await _press_button(_main, "Começar")
	await _expect("Andar", "a primeira dica ensina a andar")
	_check(_main.find_child("HintVoice", true, false).text.begins_with("Ana: "), "e quem dá o motivo é alguém do grupo")
	await _photo("1-andar")
	await _click_ground(Vector2i(36, 65))
	_check(_title() == "✓ Isso mesmo", "andar cumpre a dica")
	await _frames(45)
	_check(not _hint().visible, "e ela some, com um respiro antes da próxima")

	await _expect("O que fazer agora", "depois vem o próximo passo")
	_check(_frame_is_on(_main.find_child("ReportsHeader", true, false)), "com a moldura no cartão do objetivo")
	await _photo("2-o-que-fazer")
	await _press_button(_main, "Entendi")
	_check(not _hint().visible, "Entendi fecha a dica")

	await _expect("Aproximar e afastar", "a dica do zoom")
	_check(_frame_is_on(_main.find_child("Camera_zoom_in", true, false)), "com a moldura nos botões da câmera")
	for scale: float in [1.5, 1.3, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_check(root.get_visible_rect().encloses(_hint().get_global_rect()), "com o texto %.1f, a dica cabe na tela" % scale)
		for part: String in ["ReportsHeader", "Dock", "CameraFrame"]:
			var place: Control = _main.find_child(part, true, false)
			_check(root.get_visible_rect().encloses(place.get_global_rect()) and not _hint().get_global_rect().intersects(place.get_global_rect()), "e não cobre %s, que cabe também" % part)
		await _photo("3-zoom-texto-%d" % roundi(scale * 100))
	await _move_mouse(_center(_hint()))
	await _press(_wheel(MOUSE_BUTTON_WHEEL_UP))
	await _frames(2)
	_check(_title() == "✓ Isso mesmo", "a roda em cima da própria dica também aproxima")

	await _expect("Olhar em volta", "a dica de mover a câmera")
	await _photo("4-olhar")
	await _hold(KEY_D, 20)
	await _expect("Voltar ao fundador", "com a câmera longe, a de voltar")
	await _photo("5-voltar")
	await _tap(KEY_F)
	if _is_3d:
		await _expect("Girar a câmera", "no 3D, a de girar")
		await _photo("6-girar")
		await _hold(KEY_Q, 10)
	await _frames(150)
	_check(not _hint().visible, "antes do acampamento não há mais nada a ensinar")


func _check_camp() -> void:
	var colony_ready := false
	await _tap(KEY_SPACE)
	await _press_button(_main, "Escolher o lugar do acampamento")
	await _click_ground(Vector2i(37, 64))
	await _tap(KEY_1)
	await _expect("Trabalhar", "com o acampamento, a dica de trabalhar")
	await _photo("7-trabalhar")
	await _check_free_middle()
	await _tap(KEY_3)
	for i in 60:
		var tent := _button_starting(_main, "Sua barraca")
		if tent != null and not tent.disabled:
			colony_ready = true
			break
		await _frames(15)
	_check(colony_ready, "o grupo junta a madeira da barraca")
	await _tap(KEY_SPACE)
	await _press_button(_main, "Entendi")
	await _expect("Construir", "com a madeira pronta, a dica de construir passa na frente das outras")
	_check(_frame_is_on(_button_starting(_main, "Sua barraca")), "com a moldura no botão da barraca")
	await _photo("8-construir")
	await _press_button(_main, "Entendi")
	await _expect("O que o grupo tem", "a dica do estoque")
	await _photo("9-estoque")
	await _press_button(_main, "Entendi")
	await _expect("O dia e o clima", "a dica do dia e do clima; o tempo já foi aprendido com as teclas")
	await _photo("9b-dia")
	await _press_button(_main, "Entendi")
	await _expect("As pessoas", "a dica dos moradores")
	_check(_frame_is_on(_button(_main, "Moradores")), "com a moldura em Moradores")
	await _photo("10-pessoas")
	await _press_button(_main, "Moradores")
	_check(_main.find_child("PeopleHeader", true, false).is_visible_in_tree(), "Moradores abre a lista")
	await _press_button(_main, "Moradores")
	_check(not _main.find_child("PeopleHeader", true, false).is_visible_in_tree(), "e outro clique fecha")
	_hud.OpenPerson(2)
	await _frames(3)
	await _tap(KEY_ESCAPE)
	await _expect("Salvar e ajustar", "a dica do menu")
	await _photo("11-menu")


## Com a bandeja de obras aberta, a dica vai para o lado: o meio da tela fica livre para ver e arrastar a câmera.
func _check_free_middle() -> void:
	var tray: Control = _main.find_child("Tray", true, false)
	_check(_main.find_child("BuildHeader", true, false).is_visible_in_tree(), "a bandeja de obras está aberta")
	var hint := _hint().get_global_rect()
	_check(root.get_visible_rect().encloses(hint) and not hint.intersects(tray.get_global_rect()), "a dica cabe na tela e não cobre a bandeja")
	_check(not hint.has_point(Vector2(640, 330)), "nem o meio da tela")
	var before := _look()
	await _drag(Vector2(-200, 0))
	_check(_hint().visible and not _look().is_equal_approx(before), "e arrastar ali, com a dica à vista, move a câmera")
	await _drag(Vector2(200, 0))


## Para onde a câmera do modo atual olha.
func _look() -> Vector3:
	var in_3d := root.get_camera_3d()
	if in_3d != null and in_3d.current:
		return in_3d.global_position
	var flat := root.get_camera_2d()
	return Vector3(flat.global_position.x, flat.global_position.y, 0)


func _check_off_and_on() -> void:
	await _press_button(_main, "Desligar as dicas")
	await _frames(200)
	_check(not _hint().visible, "desligadas, as dicas não voltam")
	await _press_button(_main, "História")
	await _press_button(_main, "Onde fica cada informação")
	_check(_main.find_child("LessonText", true, false).text.contains("Moradores, as pessoas"), "Conhecimento guarda onde fica cada informação")
	await _photo("12-conhecimento")
	await _tap(KEY_ESCAPE)
	await _click(_center(_main.find_child("MenuButton", true, false)))
	await _press_button(_main, "Controles")
	await _press_button(_main, "Mostrar as dicas de novo")
	var back := _button(_main, "Voltar")
	_check(back != null and root.get_visible_rect().encloses(back.get_global_rect()), "a página Controles cabe na tela")
	await _photo("13-controles")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)
	await _expect("Andar", "pedidas de novo, as dicas recomeçam")


func _forget_hints() -> void:
	var file := ConfigFile.new()
	file.load(PREFERENCES)
	if file.has_section("dicas"):
		file.erase_section("dicas")
	file.save(PREFERENCES)


func _hint() -> Control:
	return _hud.get_node("Hint")


func _title() -> String:
	return _main.find_child("HintTitle", true, false).text


## Espera a dica chegar, porque há um respiro entre uma e outra.
func _expect(title: String, what: String) -> void:
	for i in 60:
		if _hint().visible and _title() == title:
			break
		await _frames(3)

	# Surge aos poucos; antes disso o cartão ainda se ajusta ao texto.
	await _frames(12)
	_check(_hint().visible and _title() == title, "%s (na tela: %s)" % [what, _title() if _hint().visible else "nada"])


func _frame_is_on(control: Control) -> bool:
	var frame: Control = _hud.get_node("HintFrame")
	return frame.is_visible_in_tree() and frame.get_global_rect().encloses(control.get_global_rect())


## Leva a câmera até a célula e clica no chão dela.
func _click_ground(cell: Vector2i) -> void:
	if _is_3d:
		var camera := root.get_camera_3d()
		var place := Vector3(cell.x * CELL, 1.0, cell.y * CELL)
		camera.call("ShowPlace", place)
		await _frames(40)
		await _click(camera.unproject_position(place + Vector3(0, -0.4, 0)))
	else:
		var terrain: TileMapLayer = _main.get_node("World/Terrain")
		_main.get_node("Camera").call("ShowPlace", terrain.map_to_local(cell))
		await _frames(40)
		await _click(terrain.get_global_transform_with_canvas() * terrain.map_to_local(cell))
	await _frames(3)


func _photo(name: String) -> void:
	if _photos == "":
		return
	RenderingServer.render_loop_enabled = true
	await _frames(5)
	RenderingServer.render_loop_enabled = false
	root.get_texture().get_image().save_png(_photos.path_join(("3d-" if _is_3d else "2d-") + name + ".png"))
