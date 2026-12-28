extends "people_test.gd"
## Confere o Armazém: as prateleiras, as contas de cada recurso, moedas, negócios e banco, sem perder nenhuma função.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/storage_test.gd [-- --mundo=1]

const STORAGE_SAVE := "teste-armazem"
const PAGES := {"Estoque": "StockPanel", "Moedas": "CoinsPanel", "Negócios": "BusinessPanel", "Banco": "BankPanel"}


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/Scenes/heritage.json"), folder.path_join(STORAGE_SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", STORAGE_SAVE)
	_hud.SetColumns(false, false)
	await _frames(60)
	await _press_button(_main, "Escolher Pedro")
	_main.call("SetSpeed", 0)
	await _check_shelves()
	await _check_coins()
	await _check_businesses()
	await _check_bank()
	await _check_space()
	await _check_own_business(folder)
	await _frames(3)
	DirAccess.remove_absolute(folder.path_join(STORAGE_SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Cada recurso tem a sua prateleira; a escolhida mostra de onde veio, para onde foi e o ritmo.
func _check_shelves() -> void:
	await _click(_center(_shown("Stock_Wood")))
	await _frames(10)
	var panel := _shown("StockPanel")
	_check(panel != null and _shown("StockWood").button_pressed, "um clique na madeira da faixa do alto abre as contas dela")
	for resource: String in ["Water", "Food", "Wood", "Stone", "Hide"]:
		var shelf: Button = _shown("Stock" + resource)
		await _click(_center(shelf))
		await _frames(4)
		_check(shelf.button_pressed and _says(panel, shelf.text + ": "), "a prateleira de %s abre as contas dela" % shelf.text)
	await _click(_center(_shown("StockFood")))
	await _frames(4)
	_check(_says(panel, "Pesca") and _says(panel, "O grupo comeu") and _says(panel, "Nesse ritmo"), "a comida diz de onde veio, para onde foi e o ritmo")
	_check(_words(_shown("StockFood")).any(func(text: String) -> bool: return text.begins_with("! ")), "o que está acabando leva um sinal, além da cor")
	var before := _words(panel).filter(func(text: String) -> bool: return text.begins_with("Entrou"))
	await _press_button(panel, "12 dias")
	await _frames(4)
	_check(before != _words(panel).filter(func(text: String) -> bool: return text.begins_with("Entrou")), "outro período muda as contas")
	(panel.get_parent().get_parent() as ScrollContainer).ensure_control_visible(_button(panel, "Tocha"))
	await _frames(3)
	await _press_button(panel, "Tocha")
	await _frames(4)
	_check(_says(panel, "Tocha: "), "dá para guardar material para uma obra")
	await _press_button(panel, "Tocha")
	await _frames(4)
	_check(_says(panel, "Escolha uma obra"), "e deixar de guardar")


func _check_coins() -> void:
	await _open("Moedas")
	var panel := _shown("CoinsPanel")
	_check(_says(panel, "nas casas") and _says(panel, "na sua casa") and _says(panel, "na caixa comum"), "Moedas mostra as das casas, as suas e as da caixa")
	_check(_says(panel, "Comida: ") and _says(panel, "À venda: "), "o preço e o que há na banca")
	_check(panel.find_children("*", "Portrait", true, false).size() > 0 or _says(panel, "Glória"), "e quem tem moedas")
	var share: Button = _shown("ShareChest")
	_check(not share.disabled, "dá para dividir as da caixa")
	var chest := _figure(panel, "na caixa comum")
	await _click(_center(share))
	await _frames(6)
	_check(_figure(panel, "na caixa comum") < chest, "e elas saem da caixa")


func _check_businesses() -> void:
	await _open("Negócios")
	var panel := _shown("BusinessPanel")
	_check(_says(panel, "Quitanda de Glória") and _says(panel, "trabalham por carga"), "cada negócio diz de quem é e quem trabalha nele")
	_check(_says(panel, "em caixa") and _says(panel, "de vendas") and _says(panel, "cargas"), "com as contas")
	_check(_says(panel, "Já fecharam") and _says(panel, "Madeireira de Bento"), "e os que já fecharam")


## O negócio de quem lidera traz no cartão o pagamento e a mercadoria.
func _check_own_business(folder: String) -> void:
	var path := folder.path_join(STORAGE_SAVE + ".json")
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://tests/Domain.Tests/Infrastructure/OldSaves/0.57-dia-99.json"))
	data.game.businesses[0].ownerId = 1
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_string(RegEx.create_from_string("(\\d)\\.0\\b").sub(JSON.stringify(data), "$1", true))
	file.close()
	_main.call("LoadFromMenu", STORAGE_SAVE)
	_main.call("SetSpeed", 0)
	await _frames(20)
	await _open("Negócios")
	_check(_says(_shown("BusinessPanel"), "Sua madeireira") and _says(_shown("BusinessPanel"), "7 moedas por carga"), "o seu negócio mostra quanto paga")
	await _click(_center(_shown("WageUp")))
	await _frames(4)
	_check(_says(_shown("BusinessPanel"), "8 moedas por carga"), "o + aumenta o pagamento")
	_check(not _shown("MakeFood").button_pressed and _shown("MakeWood").button_pressed, "e a mercadoria de hoje está marcada")
	await _click(_center(_shown("MakeFood")))
	await _frames(4)
	_check(_says(_shown("BusinessPanel"), "Sua quitanda") and _shown("MakeFood").button_pressed, "dá para trocar a mercadoria")
	await _press_button(_main, "Fechar")
	await _frames(4)
	_check(_shown("PauseNote").size.y < 60, "e o aviso de pausa volta à altura de uma linha")


func _check_bank() -> void:
	await _open("Banco")
	var panel := _shown("BankPanel")
	for part: String in ["Banco de Ana", "no cofre", "emprestadas", "Pode emprestar", "pediu 15. Não", "Glória", "Empréstimos"]:
		_check(_says(panel, part), "o banco mostra: %s" % part)
	for button: String in ["BankDeposit", "BankWithdraw", "BankBorrow", "ChestIn", "ChestOut"]:
		_check(_shown(button) != null, "e o botão %s" % _shown(button).text)


## Nas quatro páginas, os botões ficam no lugar, nada passa da largura e o mundo continua à vista.
func _check_space() -> void:
	for scale: float in [1.0, 1.5]:
		_hud.SetScale(scale)
		await _frames(8)
		await _open("Estoque")
		var place := _button(_main, "Banco").get_global_rect().position
		for page: String in PAGES:
			await _open(page)
			var others := PAGES.keys().filter(func(other: String) -> bool: return other != page and _shown(PAGES[other]) != null)
			_check(others.is_empty(), "%s aparece sem as outras páginas" % page)
			var drawer: Control = _shown(PAGES[page]).get_parent().get_parent().get_parent().get_parent()
			_check(root.get_visible_rect().encloses(drawer.get_global_rect()), "com o texto %.1f, %s cabe na tela" % [scale, page])
			_check(_shown(PAGES[page]).size.x <= _shown(PAGES[page]).get_parent().get_parent().size.x, "sem cortar nada na largura")
			_check(_button(_main, "Banco").get_global_rect().position.is_equal_approx(place), "e os botões das páginas não saem do lugar: %s" % (_button(_main, "Banco").get_global_rect().position - place))
			_check(scale > 1 or _covered() <= MOST_OPEN, "com %s aberta, a interface cobre %d%%" % [page, roundi(_covered() * 100)])
	_hud.SetScale(1.0)
	await _frames(8)
	var ring := _shown("Aim")
	_check(ring != null and not ring.get_global_rect().intersects(_shown("BankPanel").get_global_rect()), "a meta continua à vista, ao lado da gaveta")
	await _press_button(_main, "Fechar")
	await _frames(4)
	_check(PAGES.values().all(func(panel: String) -> bool: return _shown(panel) == null), "Fechar fecha a gaveta")
	await _press_button(_main, "Armazém")
	await _frames(6)
	_check(_shown("BankPanel") != null, "e o Armazém reabre na última página")
	await _tap(KEY_ESCAPE)
	await _frames(4)
	_check(_shown("BankPanel") == null and not _hud.Menu.visible, "Esc também fecha")


func _open(page: String) -> void:
	if not PAGES.values().any(func(panel: String) -> bool: return _shown(panel) != null):
		await _press_button(_main, "Armazém")
		await _frames(4)
	var button := _button(_main, page)
	if not button.button_pressed:
		await _click(_center(button))
	await _frames(6)


func _says(node: Node, part: String) -> bool:
	return _words(node).any(func(text: String) -> bool: return text.contains(part))


## O número grande em cima de um nome.
func _figure(panel: Node, caption: String) -> int:
	var words := _words(panel)
	return int(words[words.find(caption) - 1])
