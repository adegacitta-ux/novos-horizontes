extends SceneTree
## Ninguém trabalha no compasso de ninguém: os golpes de cada um têm durações diferentes, com pausas, e o corpo mostra o humor.
## Uso: godot --headless --fixed-fps 30 --path . -s tests/Scenes/manners_test.gd

const SAVE := "teste-jeitos"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.48-dia-86.json"

var _failures := 0


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(SAMPLE, folder.path_join(SAVE + ".json"))
	var main: Node = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(main)
	for i in 3:
		await process_frame
	main.call("LoadFromMenu", SAVE)
	for i in 700:
		if i % 60 == 6:
			main.call("SetSpeed", 3)
		await process_frame
	var view: Node = main.get_node("Colony")
	var turns := {}
	var lengths := {}
	var pauses := 0
	var together := 0
	var pairs := 0
	for i in 1500:
		if i % 300 == 0:
			main.call("SetSpeed", 1)
		await process_frame
		var strokes := []
		for beat: String in view.WorkBeats():
			var part := beat.split(";")
			var who := part[0]
			if part[2] == "1":
				pauses += 1
				turns.erase(who)
				continue
			strokes.append(int(part[3]))
			var turn: Array = turns.get(who, [part[1], i, false])
			if turn[0] != part[1]:
				# O primeiro golpe visto pode ter começado antes.
				if turn[2]:
					lengths[who] = lengths.get(who, []) + [i - int(turn[1])]
				turn = [part[1], i, true]
			turns[who] = turn
		for one in strokes.size():
			for other in one:
				pairs += 1
				together += 1 if absi(strokes[one] - strokes[other]) <= 2 else 0
	var uneven := 0
	var seen := 0
	for who: String in lengths:
		if lengths[who].size() >= 6:
			seen += 1
			uneven += 1 if lengths[who].max() - lengths[who].min() >= 3 else 0
	print("%d pessoas trabalhando, %d com golpes desiguais; juntas em %d de %d comparações" % [seen, uneven, together, pairs])
	_check(seen > 1 and uneven == seen, "os golpes de uma pessoa não duram todos o mesmo")
	_check(pauses > 0, "quem trabalha para um instante entre as séries")
	_check(together * 8 < pairs, "duas pessoas não trabalham no mesmo compasso")
	var kinds := {}
	for shown: String in view.Bearings():
		var bearing := shown.get_slice(";", 1)
		kinds[bearing] = kinds.get(bearing, 0) + 1
	print(kinds)
	_check(kinds.size() > 1, "o corpo mostra mais de um humor na vila")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check(ok: bool, what: String) -> void:
	print(("ok: " if ok else "FALHOU: ") + what)
	if not ok:
		_failures += 1
