extends "map_and_camera_test.gd"
## Confere que o som diz a verdade: a mata gasta tem menos pássaros, o uivo vem do lado da toca, também com a câmera do 3D
## girada, os bichos se agitam com lobo por perto, e tudo o que é grave aparece escrito na tela.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/sound_test.gd

const SAVE := "teste-som"
const DEPART := 20 * 60

var _main: Node
var _sound: Node
var _cues: Control
var _folder: String

## Tudo o que soou nas vozes do mundo desde a última limpeza.
var _heard := {}


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	_folder = ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(_folder)
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	await _frames(3)
	_sound = _main.find_child("Notice", true, false).get_parent()
	_cues = _main.find_child("SoundCues", true, false)
	await _check_birds()
	await _check_hens()
	await _check_snow()
	var day := await _check_howl()
	await _check_howl_in_3d(day)
	DirAccess.remove_absolute(_folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## Abre a partida da vila com alguma coisa trocada nela.
func _load(change: Callable) -> void:
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://tests/Scenes/village.json"))
	change.call(data.game)
	var file := FileAccess.open(_folder.path_join(SAVE + ".json"), FileAccess.WRITE)
	# Os números voltam inteiros, como o jogo os grava.
	file.store_string(RegEx.create_from_string("(\\d)\\.0\\b").sub(JSON.stringify(data), "$1", true))
	file.close()
	_heard.clear()
	_main.call("LoadFromMenu", SAVE)
	await _frames(2)
	_main.call("SetSpeed", 1)


func _listen(frames: int) -> void:
	for i in frames:
		await _frames(1)
		for voice: Node in _sound.find_children("*", "AudioStreamPlayer2D", true, false):
			if voice.playing:
				_heard[voice.stream.resource_path.get_file().get_basename()] = true


func _has_heard(prefix: String) -> bool:
	return _heard.keys().any(func(name: String) -> bool: return name.begins_with(prefix))


func _check_birds() -> void:
	await _load(func(_game: Dictionary) -> void: pass)
	await _listen(40)
	var full: float = _sound.Birdsong
	await _load(func(game: Dictionary) -> void:
		for node: Dictionary in game.nodes:
			if node.kind == "Tree":
				node.amount = 0)
	await _listen(40)
	print("pássaros: ", full, " e, com a mata gasta, ", _sound.Birdsong)
	_check(_sound.Birdsong < full * 0.5, "mata gasta tem menos da metade dos pássaros")


func _check_hens() -> void:
	await _load(func(_game: Dictionary) -> void: pass)
	await _listen(400)
	print("de dia: ", _heard.keys())
	_check(_has_heard("cluck_") and not _has_heard("cluck_alarm"), "de dia as galinhas cacarejam, calmas")
	await _load(func(game: Dictionary) -> void:
		var wolf: Dictionary = game.animals[4].duplicate(true)
		wolf.erase("penId")
		wolf.merge({"id": 65, "kind": "Wolf", "home": {"x": 30, "y": 21}, "position": {"x": 30, "y": 23}}, true)
		game.nextAnimalId = 66
		game.animals.append(wolf))
	await _listen(20)
	_check(_has_heard("cluck_alarm"), "com um lobo por perto, elas se agitam")
	_check(_cues.ShownText == "Galinhas assustadas", "e a tela diz o mesmo")


## Procura uma manhã de inverno com neve no chão.
func _check_snow() -> void:
	_check(not _has_heard("snow_"), "sem neve, o passo não range")
	for year in 6:
		for day in range(10, 13):
			var at: int = year * 12 + day
			await _load(func(game: Dictionary) -> void: game.minute = (at - 1) * 1440 + 8 * 60)
			await _listen(150)
			if _has_heard("snow_"):
				print("neve no dia ", at)
				_check(true, "na neve, o passo range")
				return
	_check(false, "na neve, o passo range")


## Procura uma noite em que os lobos saem e confere o uivo. Devolve o dia.
func _check_howl() -> int:
	for day in range(31, 60):
		await _load_dusk(day)
		if _sound.LastNotice == "howl":
			print("lobos no dia ", day)
			_check(true, "os lobos uivam ao sair da toca")
			_check(_cues.ShownText.begins_with("Uivo"), "a placa do uivo aparece")
			_check_side()
			_check(_main.find_child("Toast", true, false).text.begins_with("!! "), "o aviso escrito leva o sinal de perigo")
			await _listen(210)
			_check(_cues.ShownText != "Uivo: os lobos vêm deste lado", "a placa some sozinha")
			return day
	_check(false, "alguma noite tem lobos")
	return 31


func _load_dusk(day: int) -> void:
	await _load(func(game: Dictionary) -> void: game.minute = (day - 1) * 1440 + DEPART - 1)
	for i in 60:
		await _frames(1)
		if _sound.LastNotice == "howl":
			break
	await _frames(3)


func _check_howl_in_3d(day: int) -> void:
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "3D leve")
	await _tap(KEY_ESCAPE)
	await _tap(KEY_ESCAPE)
	await _load_dusk(day)
	var before: float = _check_side()
	var before_turn: float = _turn()
	await _drag(Vector2(-643, 0), MOUSE_BUTTON_MIDDLE)
	_check(absf(angle_difference(deg_to_rad(_turn()), deg_to_rad(before_turn))) > 3.0, "a câmera dá meia-volta")
	await _load_dusk(day)
	var after: float = _check_side()
	_check(before * after < 0, "com a câmera do outro lado, o uivo troca de ouvido")
	await _tap(KEY_ESCAPE)
	await _press_button(_main, "Opções")
	await _press_button(_main, "2D")


func _turn() -> float:
	return root.get_camera_3d().Turn


## O som e a placa precisam apontar para o mesmo lado.
func _check_side() -> float:
	var center := root.get_visible_rect().get_center().x
	print("som ", _sound.CallSide, ", placa ", _cues.Shown)
	_check(signf(_sound.CallSide) == signf(_cues.Shown.x - center), "o som vem do lado em que a placa aparece")
	_check(root.get_visible_rect().grow(-20).has_point(_cues.Shown), "a placa cabe na tela")
	return _sound.CallSide
