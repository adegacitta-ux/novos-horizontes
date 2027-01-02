extends "people_test.gd"
## Confere o grupo História: o livro da Crônica com capítulos, anos e pessoas, o jornal e o caderno, sem perder nenhuma função.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/story_test.gd [-- --mundo=1]

const STORY_SAVE := "teste-historia"
const PAGES := {"Crônica": "Chronicle", "Jornal": "Newspaper", "Caderno": "Knowledge"}


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/heritage.json"), folder.path_join(STORY_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", STORY_SAVE)
	_hud.SetColumns(false, false)
	await _frames(60)
	await _press_button(_main, "Escolher Pedro")
	_main.call("SetSpeed", 0)
	await _check_book()
	await _check_years()
	await _check_people()
	await _check_newspaper()
	await _check_notebook()
	await _check_space()
	DirAccess.remove_absolute(folder.path_join(STORY_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## O livro abre na página de agora; os marcadores levam aos capítulos, e virar a página passa por todas.
func _check_book() -> void:
	await _open("Crônica")
	var book := _shown("Chronicle")
	_check(book != null and _story(book).contains("Herança de Pedro"), "o livro abre no capítulo de agora")
	_check(_shown("NextPage") != null and not _shown("NextPage").disabled, "e ainda há uma página depois dela")
	await _click(_center(_shown("Prologue")))
	await _frames(5)
	_check(_story(book).contains("Antes da ilha") and _story(book).contains("O barco se chamava Constância"), "o primeiro marcador conta a história do barco")
	_check(_shown("PreviousPage").disabled, "e não há página antes dela")
	var titles := {}
	var turns := 0
	while not _shown("NextPage").disabled and turns < 60:
		await _click(_center(_shown("NextPage")))
		await _frames(3)
		turns += 1
		titles[_title(book)] = true
	_check(titles.size() == 7 and turns >= 25, "virando a página se lê o livro inteiro: %d capítulos em %d páginas" % [titles.size(), turns + 1])
	_check(_title(book) == "O que passa adiante" and _story(book).contains("Criar raízes: 7 de 7") and _story(book).contains("A promessa"),
			"a última página traz as metas longas, a promessa e o que a vila repete")
	for ribbon in book.find_children("Chapter*", "Button", true, false):
		_check(ribbon.tooltip_text.length() > 8, "o marcador %s diz o nome do capítulo ao passar o mouse" % ribbon.text)


## Um capítulo longo tem uma página por ano, com o resumo do ano e o dia a dia recolhido.
func _check_years() -> void:
	var book := _shown("Chronicle")
	await _click(_center(_shown("Chapter5")))
	await _frames(5)
	_check(_title(book) == "5. Legado" and _shown("Year2").button_pressed, "o capítulo longo começa no primeiro ano dele")
	await _click(_center(_shown("Year4")))
	await _frames(5)
	_check(_shown("Year4").button_pressed and _story(book).to_lower().contains("o ano 4, dias 37 a 48"), "um clique no número abre o ano, com o resumo dele")
	_check(_story(book).contains("Terminaram o ano aqui"), "o resumo diz quantas pessoas terminaram o ano")
	var days := _days(book)
	_check(days.size() > 0 and days.min() >= 37 and days.max() <= 48, "e só os dias daquele ano: %s" % [days])
	var daily: Button = _shown("Daily")
	var hidden := daily.text.to_int()
	await _click(_center(daily))
	await _frames(5)
	_check(hidden > 0 and _days(book).size() == days.size() + hidden, "o dia a dia aparece quando se pede")
	await _click(_center(_shown("Daily")))
	await _frames(5)
	_check(_days(book).size() == days.size(), "e volta a se recolher")
	_hud.ClosePanel()
	_hud.OpenYear(1)
	await _frames(6)
	_check(_story(book).to_lower().contains("o ano 1, dias 1 a 12"), "o aviso do ano abre a página com o resumo dele")
	_hud.OpenYear(21)
	await _frames(6)
	_check(_story(book).to_lower().contains("o ano 21, dias 241 a 252"), "também a do último ano inteiro")


## Um rosto ou um nome leva à pessoa; quem já morreu tem a própria história no livro.
func _check_people() -> void:
	var book := _shown("Chronicle")
	await _click(_center(_shown("Chapter6")))
	await _frames(5)
	var faces := book.find_children("*", "Control", true, false).filter(func(face: Control) -> bool: return face.tooltip_text == "Pedro")
	_check(faces.size() > 0, "os marcos mostram o rosto de quem estava neles")
	if faces.size() > 0:
		await _click(_center(faces[0]))
		await _frames(8)
		_check(_shown("Chronicle") == null and _shown("Person") != null, "um clique no rosto abre a ficha da pessoa")
	_hud.ClosePanel()
	await _open("Crônica")
	_link(book, "p:1")
	await _frames(6)
	_check(_shown("Chronicle") != null and _title(book) == "Fundador" and _story(book).contains("Em memória"), "quem morreu abre a própria história")
	_check(_shown("Daily") == null and _shown("NextPage") == null, "uma vida é uma página só")
	await _press_button(book, "‹ A história de todos")
	await _frames(5)
	_check(_shown("NextPage") != null, "e dá para voltar à história de todos")
	var who: OptionButton = _shown("Who")
	_check(who.item_count > 40 and who.get_item_text(1) == "De quem acompanho", "a lista escolhe a pessoa, viva ou em memória")
	who.select(1)
	who.item_selected.emit(1)
	await _frames(5)
	_check(_title(book) == "Quem você acompanha", "ou só quem o jogador acompanha")
	who.select(0)
	who.item_selected.emit(0)
	await _frames(5)


func _check_newspaper() -> void:
	await _open("Jornal")
	var paper := _shown("Newspaper")
	_check(paper != null and _story(paper).contains("Folha nº 74") and _story(paper).contains("Áurea decidiu viver das obras"), "o jornal abre na folha mais nova")
	_check(_shown("NewerEdition").disabled, "e não há outra depois dela")
	_check(_story(paper).to_lower().contains("na banca") and _story(paper).to_lower().contains("no estoque") and _story(paper).contains("Quitanda de Glória"), "com preços, estoque e negócios")
	_check(_story(paper).contains("Escrita por ") and _story(paper).contains("Já leram: "), "quem escreveu e quem leu")
	await _click(_center(_shown("OlderEdition")))
	await _frames(5)
	_check(_story(paper).contains("Folha nº 73") and not _shown("NewerEdition").disabled, "as folhas antigas ficam a um clique")
	await _click(_center(_shown("NewerEdition")))
	await _frames(5)
	await _click(_center(_shown("Headline")))
	await _frames(8)
	_check(_shown("Newspaper") == null and _shown("Person") != null, "a manchete leva a quem ela conta")
	_hud.ClosePanel()


func _check_notebook() -> void:
	await _open("Caderno")
	var notes := _shown("Knowledge")
	_check(notes != null and _story(notes).contains("O que a ilha já ensinou"), "o caderno abre no índice")
	await _press_button(notes, "A lavoura")
	await _frames(5)
	_check(notes.find_child("LessonTitle", true, false).text == "A lavoura" and notes.find_child("LessonText", true, false).text.contains("Um canteiro"), "um clique abre a explicação ao lado")
	_check(notes.find_child("LessonDrawings", true, false).get_child_count() == 2, "com os desenhos do assunto")
	await _click(_center(_shown("CloseStory")))
	await _frames(4)
	_check(_shown("Story") == null, "Fechar fecha o livro")


## Com qualquer tamanho de texto, as três páginas cabem na tela, e os botões delas não saem do lugar.
func _check_space() -> void:
	for scale: float in [1.0, 1.15, 1.3, 1.5]:
		_hud.SetScale(scale)
		await _frames(6)
		var places := {}
		for page: String in PAGES:
			await _open(page)
			await _frames(3)
			var frame := _shown("Story")
			var dock := _shown("Dock")
			var rect := frame.get_global_rect()
			_check(root.get_visible_rect().encloses(rect) and rect.end.y <= dock.get_global_rect().position.y + 1, "%s cabe na tela com texto a %d%%" % [page, roundi(scale * 100)])
			var texts := frame.find_children("*", "ScrollContainer", true, false).filter(func(s: Control) -> bool: return s.is_visible_in_tree())
			_check(texts.all(func(s: Control) -> bool: return s.size.y >= 60 and s.size.x >= 120), "e sobra espaço para ler")
			places[_button(_main, "Crônica").get_global_rect().position.round()] = true
			if scale == 1.0:
				_check(rect.get_area() < 1280 * 720 * 0.8, "%s deixa o mundo à vista em volta" % page)
		_check(places.size() == 1, "os botões das páginas ficam no lugar a %d%%" % roundi(scale * 100))
		_hud.ClosePanel()
		await _frames(3)
	_hud.SetScale(1.0)
	await _frames(4)


func _open(page: String) -> void:
	if _shown("Story") == null:
		await _click(_center(_main.find_child("Dock_História", true, false) if _main.find_child("Dock_História", true, false) else _button(_main, "História")))
		await _frames(5)
	if _shown(PAGES[page]) == null:
		await _press_button(_main, page)
		await _frames(5)


## O livro escreve uma ligação como texto; o jogo recebe o endereço dela.
func _link(book: Node, address: String) -> void:
	for text: RichTextLabel in book.find_children("*", "RichTextLabel", true, false):
		text.meta_clicked.emit(address)
		return


func _title(book: Node) -> String:
	return book.find_children("*", "Label", true, false).filter(func(l: Label) -> bool: return l.is_visible_in_tree())[0].text


func _days(book: Node) -> Array:
	return book.find_children("*", "Label", true, false).filter(func(l: Label) -> bool: return l.text.begins_with("Dia ") and l.text.substr(4).is_valid_int()) \
			.map(func(l: Label) -> int: return l.text.substr(4).to_int())


func _story(page: Node) -> String:
	var text := ""
	for label in page.find_children("*", "Label", true, false):
		if label.is_visible_in_tree():
			text += label.text + "\n"
	for label: RichTextLabel in page.find_children("*", "RichTextLabel", true, false):
		if label.is_visible_in_tree():
			text += label.get_parsed_text() + "\n"
	return text
