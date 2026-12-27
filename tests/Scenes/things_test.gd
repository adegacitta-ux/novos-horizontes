extends "map_and_camera_test.gd"
## Clica em cada construção e objeto de um assentamento pronto e confere o painel, o Esc e as ordens, no 2D e no 3D.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/things_test.gd

const CELL := 1.75
const SAVE := "teste-objetos"

## O nome, a célula, a altura do clique em pixels do 2D e o que o painel tem de contar.
const BUILDINGS := [
	["Armazém", Vector2i(20, 18), 46, ["Comida", "47 de 120", "Conservação"]],
	["Armazém", Vector2i(20, 18), 12, ["Madeira"]],
	["Barraca de Davi", Vector2i(24, 21), 18, ["Moradores", "Davi", "Aquecido"]],
	["Fogueira", Vector2i(20, 21), 4, ["Madeira no estoque", "Uma noite inteira gasta"]],
	["Banca de trocas", Vector2i(23, 27), 26, ["Comida", "Preço parado."]],
	["Oficina", Vector2i(26, 20), 30, []],
	["Banco de Ana", Vector2i(19, 31), 26, ["Quem cuida", "No cofre", "Clara pediu 8. Sim"]],
	["Tocha", Vector2i(18, 20), 20, ["Ilumina em volta"]],
	["Galinheiro", Vector2i(26, 23), 12, ["Galinhas", "Comem por dia"]],
	["Mural", Vector2i(25, 28), 28, ["Folha no mural", "Ana", "Já leram"]],
	["Bancada", Vector2i(26, 26), 8, ["Rede de pesca"]],
]

var _main: Node
var _hud: Node


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/village.json"), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	for mode: String in ["2D", "3D leve"]:
		_main.call("LoadFromMenu", SAVE)
		await _frames(3)
		await _tap(KEY_ESCAPE)
		await _press_button(_main, "Opções")
		await _press_button(_main, mode)
		await _tap(KEY_ESCAPE)
		await _tap(KEY_ESCAPE)
		_main.call("SetSpeed", 0)
		print("--- ", mode)
		await _check_buildings()
		await _check_people_and_things()
		await _check_closing()
		await _check_orders()
		await _check_tools()
		await _check_columns()
		await _check_helping()

	# O modo escolhido fica gravado nas preferências; os outros testes esperam o 2D.
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "2D")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_buildings() -> void:
	for step: Array in BUILDINGS:
		await _click_at(step[1], step[2])
		_check(_title() == step[0], "clicar a %d pixels do chão abre: %s (abriu: %s; no cursor: %s)" % [step[2], step[0], _title(), _main.find_child("CellInfo", true, false).text])
		var words := _words(_hud.find_child("Thing", true, false))
		for word: String in step[3]:
			_check(words.any(func(text: String) -> bool: return text.contains(word)), "%s conta: %s" % [step[0], word])
		_check(_open_panels() == 1, "um só painel aberto")
		_check(not _covers_reports(), "o painel não cobre a coluna da direita")
		_check(await _founder_does("Aguardando você"), "construção pronta não dá ordem ao fundador")
	_check(_hud.find_child("Tools", true, false).is_visible_in_tree(), "a bancada mostra o que dá para fabricar")
	await _press_button(_main, "Fechar")


func _check_people_and_things() -> void:
	await _click_at(Vector2i(22, 29), 34)
	var person: Control = _hud.find_child("Person", true, false)
	_check(person.is_visible_in_tree() and _words(person).any(func(text: String) -> bool: return text.begins_with("Heitor")),
			"clicar em uma pessoa abre o painel dela")
	_check(_open_panels() == 1 and await _founder_does("Aguardando você"), "sem ordem e no lugar do painel anterior")
	await _click_at(Vector2i(22, 16), 2)
	_check(_title() == "Toco de árvore", "um toco, sem nada a colher, mostra o que é (abriu: %s)" % _title())


func _check_closing() -> void:
	var clock: Label = _main.find_child("Clock", true, false)
	_main.call("SetSpeed", 1)
	await _click_at(Vector2i(20, 18), 46)
	var before := clock.text
	await _frames(180)
	_check(clock.text != before and _title() == "Armazém", "o tempo corre com o painel aberto")
	_main.call("SetSpeed", 0)

	await _tap(KEY_ESCAPE)
	_check(_open_panels() == 0 and not _hud.Menu.visible, "Esc fecha o painel")
	await _tap(KEY_ESCAPE)
	_check(not _hud.Menu.visible, "Esc de novo tira o destaque")
	await _tap(KEY_ESCAPE)
	_check(_hud.Menu.visible, "sem painel nem destaque, Esc abre o menu")
	await _tap(KEY_ESCAPE)
	_main.call("SetSpeed", 0)

	await _click_at(Vector2i(20, 18), 46)
	await _press_button(_main, "Fechar")
	_check(_open_panels() == 0, "o botão Fechar fecha")
	await _click_at(Vector2i(20, 18), 46)
	await _press_button(_main, "Trabalho")
	_check(_open_panels() == 0, "abrir Prioridades troca o painel, sem empilhar")
	await _tap(KEY_ESCAPE)
	_check(_button(_main, "Trabalho").button_pressed == false and not _hud.Menu.visible, "Esc fecha também o painel da barra")

	await _click_at(Vector2i(20, 18), 46)
	await _click_at(Vector2i(20, 29), 0)
	_check(_open_panels() == 0 and await _founder_does("Andando"), "no chão livre, um clique basta para fechar o painel e mandar andar")
	await _check_slack()


## Um clique que erra a parede por pouco ainda é do armazém; mais longe, é do chão. O 3D tem a mesma folga, em metros.
func _check_slack() -> void:
	if not _main.get_node("World").visible:
		return
	await _click_at(Vector2i(20, 18), 46)
	var terrain: TileMapLayer = _main.get_node("World/Terrain")
	var wall := _left_edge("storehouse", Vector2(56, 80), 46)
	var at := terrain.map_to_local(Vector2i(20, 18)) + Vector2(wall, -46)
	for step: Array in [[3.0, true], [9.0, false]]:
		_hud.call("ClearSelection")
		await _click(terrain.get_global_transform_with_canvas() * (at - Vector2(step[0], 0)))
		await _frames(2)
		_check((_title() == "Armazém") == step[1], "a %d pixels da parede, o clique %s do armazém (abriu: %s)" % [step[0], "é" if step[1] else "não é", _title()])
	_hud.call("ClearSelection")


## Onde começa a tinta do desenho, à esquerda do ponto de apoio, a uma altura do chão. Em pixels do 2D.
func _left_edge(sprite: String, anchor: Vector2, height: float) -> float:
	var image: Image = load("res://assets/sprites/%s.png" % sprite).get_image()
	if image.is_compressed():
		image.decompress()
	var row := int((anchor.y - height) * 4.0)
	for x in image.get_width():
		if image.get_pixel(x, row).a > 0.2:
			return x / 4.0 - anchor.x
	return 0.0


func _check_orders() -> void:
	await _click_at(Vector2i(16, 20), 6)
	_check(_title() == "Armazém, em obra" and await _founder_does("Pegando material", "Construindo", "Levando material", "A obra espera"),
			"a obra abre o painel e recebe o fundador")
	_check(_words(_hud.find_child("Thing", true, false)).has("Trabalhadores"), "a obra conta quem trabalha nela")
	await _click_at(Vector2i(14, 25), 20)
	_check(_open_panels() == 0 and await _founder_does("Cortando", "Buscando madeira"), "clicar em uma árvore manda cortar, sem painel")
	await _click_at(Vector2i(25, 31), 0)
	var shoal := _words(_hud.find_child("Thing", true, false))
	_check(_title() == "Cardume" and shoal.has("Peixes") and shoal.has("Rendimento"), "o cardume mostra como está")
	await _click_at(Vector2i(18, 21), 16)
	_check(_title() == "Sua barraca" and await _founder_does("Indo para a barraca", "Se aquecendo", "Dormindo"), "a própria barraca abre o painel e recebe o fundador")
	await _click_at(Vector2i(20, 18), 46)
	await _press_button(_main, "Ir até aqui")
	_check(await _founder_does("Andando"), "o botão do painel dá a ordem")
	await _click_at(Vector2i(26, 26), 8)
	await _press_button(_main, "Trabalhar na peça")
	_check(await _founder_does("Fabricando"), "a bancada põe o fundador na peça")
	await _press_button(_main, "Fechar")
	await _click_at(Vector2i(25, 28), 28)
	await _press_button(_main, "Ler a folha")
	var paper: Control = _hud.find_child("Newspaper", true, false)
	_check(_open_panels() == 0 and paper.is_visible_in_tree() and _words(paper).any(func(text: String) -> bool: return text.contains("cumpriu o que prometeu a Clara")),
			"o mural abre a folha, com as notícias dela")
	_check(await _founder_does("Indo ler", "Lendo"), "e o fundador vai até ela")
	await _click(_center(paper.find_child("CloseNewspaper", true, false)))
	_check(not paper.is_visible_in_tree(), "a folha fecha")
	await _click_at(Vector2i(19, 31), 26)
	await _press_button(_main, "Guardar 5 moedas")
	_check(await _founder_does("Levando moedas para guardar no banco", "Guardando moedas"), "o banco recebe o fundador com as moedas")
	await _press_button(_main, "Ver as contas")
	var bank: Control = _hud.find_child("StockPanel", true, false)
	_check(_words(bank).any(func(text: String) -> bool: return text.contains("Clara: pediu 8 no dia 31. Faltam 10 de 10")), "as contas do banco mostram quem deve")
	await _press_button(_main, "Guardar 5 moedas da caixa comum")
	_check(_words(bank).any(func(text: String) -> bool: return text.contains("5 no banco")), "a caixa comum pode guardar moedas no banco")
	await _tap(KEY_ESCAPE)
	await _click_at(Vector2i(18, 24), 4)
	_check(_hud.find_child("Circle", true, false).is_visible_in_tree() and _open_panels() == 1, "a roda abre o painel dela")


func _check_tools() -> void:
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Construir")
	await _click(_center(_button_starting(_main, "Tocha (")))
	await _click_at(Vector2i(18, 20), 2)
	_check(_open_panels() == 0, "com uma construção na mão, o clique é dela")
	await _tap(KEY_ESCAPE)
	_check(not _hud.Menu.visible and not _button_starting(_main, "Tocha (").button_pressed, "Esc larga a ferramenta")
	await _press_button(_main, "Demolir")
	await _click_at(Vector2i(18, 20), 20)
	await _click_at(Vector2i(18, 20), 20)
	_check(_title() != "Tocha", "demolir continua demolindo o que se vê")


## As colunas dos lados recolhem com o botão e com a tecla, e somem atrás de uma decisão.
func _check_columns() -> void:
	_main.call("SetSpeed", 0)
	_hud.SetColumns(false, false)
	await _tap(KEY_ESCAPE)
	if _open_panels() > 0:
		await _tap(KEY_ESCAPE)
	await _frames(3)
	var clock: Label = _main.find_child("Clock", true, false)
	var before := clock.text
	var people: Control = _hud.find_child("Mood1", true, false)
	var reports: Control = _hud.find_child("Reports", true, false)
	_check(not people.is_visible_in_tree() and not _words(reports).has("Acontecimentos"), "a partida abre com o mundo livre, sem lista e com o cartão recolhido")
	_check(_words(_hud.find_child("Aim", true, false)).size() > 1, "recolhido, o cartão ainda diz a meta")
	await _tap(KEY_TAB)
	await _frames(3)
	_check(people.is_visible_in_tree() and _words(reports).has("Acontecimentos"), "Tab abre a lista e o cartão")
	await _tap(KEY_TAB)
	await _frames(3)
	_check(not people.is_visible_in_tree() and not _words(reports).has("Acontecimentos"), "e outro Tab fecha")
	await _press_button(_main, "Moradores")
	_check(people.is_visible_in_tree() and not _words(reports).has("Acontecimentos"), "o botão abre só a lista de moradores")
	await _click(_center(_hud.find_child("ReportsHeader", true, false)))
	await _frames(3)
	_check(_words(reports).has("Acontecimentos"), "e o outro abre o andamento")
	await _click(_center(_hud.find_child("ReportsHeader", true, false)))
	await _press_button(_main, "Armazém")
	_check(not people.is_visible_in_tree() and _hud.find_child("Aim", true, false).is_visible_in_tree() and _words(reports).is_empty(), "com um painel aberto, a lista espera e a meta fica só no anel")
	await _press_button(_main, "Armazém")
	_check(people.is_visible_in_tree(), "e a lista volta quando ele fecha")
	_check(clock.text == before, "mexer nas colunas não faz o tempo andar")


## Leva a câmera até a célula e clica nela, a uma altura do chão. A altura vem em pixels do 2D.
func _click_at(cell: Vector2i, height: float) -> void:
	var at: Vector2
	if _main.get_node("World").visible:
		var camera: Camera2D = _main.get_node("Camera")
		var terrain: TileMapLayer = _main.get_node("World/Terrain")
		camera.zoom = Vector2(1.6, 1.6)
		camera.call("ShowPlace", terrain.map_to_local(cell))
		await _frames(60)
		RenderingServer.force_draw()
		at = terrain.get_global_transform_with_canvas() * (terrain.map_to_local(cell) - Vector2(0, height))
	else:
		var camera := root.get_camera_3d()
		camera.FollowSpeed = 1000.0
		camera.call("Look", 45.0, 38.0, 18.0)
		camera.call("ShowPlace", Vector3(cell.x * CELL, 1.0, cell.y * CELL))
		await _frames(15)
		at = camera.unproject_position(Vector3(cell.x * CELL, height / 30.0, cell.y * CELL))
	await _click(at)
	await _frames(2)


## Sem ordem, quem lidera ajuda sozinho, e o painel dele diz de quem foi a ideia.
func _check_helping() -> void:
	await _click(_center(_hud.find_child("Mood1", true, false)))

	# O painel acerta a altura um quadro depois de abrir, e o botão sobe com ele.
	await _frames(3)
	await _press_button(_main, "Ajudar o grupo")
	_main.call("SetSpeed", 1)
	var helped := false
	for i in 40:
		await _frames(5)
		if await _founder_does_on_own():
			helped = true
			break
	_check(helped, "o botão põe quem lidera para ajudar, e a lista diz que foi por conta própria")
	await _press_button(_main, "Ficar aqui")
	await _frames(30)
	_check(await _founder_does("Ficando aqui"), "e o outro o deixa onde está, depois do passo que já dava")
	_main.call("SetSpeed", 0)
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)


func _founder_does_on_own() -> bool:
	await _frames(12)
	var row: Node = _hud.find_child("Mood1", true, false).get_parent().get_parent()
	return _row_words(row).any(func(text: String) -> bool: return text.contains("Por conta própria"))


func _title() -> String:
	var panel: Control = _hud.find_child("Thing", true, false)
	return panel.find_child("Title", true, false).text if panel.is_visible_in_tree() else ""


func _open_panels() -> int:
	return ["Thing", "Person", "Circle"].filter(func(panel: String) -> bool:
		return _hud.find_child(panel, true, false).is_visible_in_tree()).size()


func _covers_reports() -> bool:
	var reports: Control = _hud.find_child("Reports", true, false)
	var panel: Control = _hud.find_child("Thing", true, false).get_parent()
	return reports.is_visible_in_tree() and reports.get_global_rect().intersects(panel.get_global_rect())


func _words(node: Node) -> Array:
	return node.find_children("*", "Label", true, false).filter(func(label: Label) -> bool: return label.is_visible_in_tree()) \
			.map(func(label: Label) -> String: return label.text)


## A linha se atualiza mesmo com a lista fechada.
func _row_words(row: Node) -> Array:
	return row.find_children("*", "Label", true, false).map(func(label: Label) -> String: return label.text)


## O que a lista de moradores diz do fundador, que é o primeiro dela.
func _founder_does(first: String, second := "nada", third := "nada", fourth := "nada") -> bool:
	# A lista atualiza uma linha por quadro.
	await _frames(12)
	var row: Node = _hud.find_child("Mood1", true, false).get_parent().get_parent()
	return _row_words(row).any(func(text: String) -> bool:
		return [first, second, third, fourth].any(func(start: String) -> bool: return text.begins_with(start)))
