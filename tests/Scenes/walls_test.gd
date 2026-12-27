extends SceneTree
## Quem anda ou se ajeita na vila dá a volta pelas construções. O lugar de cada um é o mesmo no 2D e no 3D.
## Uso: godot --headless --fixed-fps 30 --path . -s tests/Scenes/walls_test.gd

const SAVE := "teste-paredes"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.41-dia-41.json"
const FRAMES := 2400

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
	for i in 6:
		await process_frame
	# A partida começa à noite, com todos em casa: passa depressa até a manhã.
	for i in 420:
		if i % 60 == 0:
			main.call("SetSpeed", 3)
		await process_frame
	var view: Node = main.get_node("Colony")
	var inside := 0
	var on_goods := 0
	var shown := 0
	for i in FRAMES:
		if i % 300 == 0:
			main.call("SetSpeed", 2)
		await process_frame
		inside += view.InsideWalls().size()
		on_goods += view.OnGoods().size()
		shown += view.ShownPoses().size()
	print("%d vezes dentro de uma parede e %d em cima do estoque ou dos troncos, em %d posições vistas" % [inside, on_goods, shown])
	_check(shown > FRAMES, "há gente andando pela vila")
	_check(inside * 1000 <= shown, "quase ninguém aparece dentro de uma parede")
	_check(on_goods * 400 <= shown, "quase ninguém anda em cima do estoque ou dos troncos")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check(ok: bool, what: String) -> void:
	print(("ok: " if ok else "FALHOU: ") + what)
	if not ok:
		_failures += 1
