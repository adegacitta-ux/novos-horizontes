extends SceneTree
## Plantas e bichos de enfeite no 3D: nascem na zona certa, fora de construções e trilhas, e os bichos aparecem perto da câmera.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/landscape_test.gd -- --mundo=1

const SAVE := "teste-paisagem"
const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.48-dia-86.json"
const MAP := "res://data/maps/prototype_island.txt"
const CELL := 1.75

var _failures := 0
var _rows: PackedStringArray


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	_rows = FileAccess.get_file_as_string(MAP).strip_edges().split("\n")
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	var main: Node = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(main)
	await _frames(3)
	main.call("LoadFromMenu", SAVE)
	await _frames(5)

	var plants := _places(main.get_node("Stage/Plants"))
	var taken := {}
	var game: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(SAMPLE))["game"]
	for building: Dictionary in game["buildings"]:
		taken[Vector2i(building["position"]["x"], building["position"]["y"])] = true
	for name: String in ["dune_grass", "wind_tree", "fern", "mushrooms", "fallen_log", "reeds"]:
		var places: Array = []
		for model: String in plants:
			if model.begins_with(name):
				places.append_array(plants[model])
		_check(places.size() > 0, "%s: %d na ilha" % [name, places.size()])
		if name != "reeds":
			_check(places.all(func(p: Vector2) -> bool: return not taken.has(Vector2i(p.round()))), "%s: nenhum em cima de construção" % name)
		var ground: String = {"dune_grass": ":", "wind_tree": ":", "fallen_log": "T", "mushrooms": "T", "fern": "T.", "reeds": "~"}[name]
		_check(places.all(func(p: Vector2) -> bool: return _is_near(p, ground)), "%s: só na sua zona" % name)

	var camera: Camera3D = root.get_camera_3d()
	for stop: Array in [["duck", Vector2(23, 24)], ["fish", Vector2(23, 24)], ["crab", Vector2(9, 20)]]:
		var at := Vector3(stop[1].x, 0, stop[1].y) * CELL
		camera.JumpTo(at)
		camera.ShowPlace(at)
		camera.ZoomTo(14.0)
		await _frames(30)
		var shown := _places(main.get_node("Stage"))
		_check(shown.keys().any(func(model: String) -> bool: return model.begins_with(stop[0])), "%s: à vista" % stop[0])

	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("TUDO CERTO" if _failures == 0 else "%d FALHAS" % _failures)
	quit(_failures)


## Lugares, em células, de cada modelo desenhado em várias cópias.
func _places(parent: Node) -> Dictionary:
	var places := {}
	for node: MultiMeshInstance3D in parent.find_children("*", "MultiMeshInstance3D", true, false):
		if not node.visible:
			continue
		var model := node.multimesh.mesh.resource_path.get_file().get_slice(".", 0)
		for i in node.multimesh.instance_count:
			var at := node.global_transform * node.multimesh.get_instance_transform(i).origin
			places.get_or_add(model, []).append(Vector2(at.x, at.z) / CELL)
	return places


## As plantas podem passar um pouco da borda da célula delas.
func _is_near(place: Vector2, terrains: String) -> bool:
	for dx: float in [-0.1, 0.0, 0.1]:
		for dy: float in [-0.1, 0.0, 0.1]:
			var cell := Vector2i((place + Vector2(dx, dy)).round())
			if _rows[cell.y][cell.x] in terrains:
				return true
	return false


func _check(condition: bool, description: String) -> void:
	print("%s: %s" % ["ok" if condition else "FALHOU", description])
	if not condition:
		_failures += 1


func _frames(count: int) -> void:
	for i in count:
		await process_frame
