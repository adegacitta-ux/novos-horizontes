extends SceneTree
## Confere a medida das coisas em relação a um adulto e se cada casa possível tem desenho e modelo, no 2D e no 3D.
## Uso: godot --headless --path . -s tests/Scenes/proportion_test.gd

## Altura do adulto: o modelo, de 1,75 m, vezes ColonyView.Stature.
const ADULT := 1.75 * 0.9
const FORMS: Array[String] = ["simple", "family", "craft"]
const ROOFS: Array[String] = ["thatch", "board", "shingle"]

var _failures := 0


func _initialize() -> void:
	_check_houses()
	_check_height("dw_family_shingle", 2.3, 2.9)
	_check_height("dw_simple_shingle", 1.8, 2.3)
	_check_height("storehouse", 2.2, 2.8)
	_check_height("cabin_0", 1.8, 2.3)
	_check_height("rabbit", 0.1, 0.45)
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


func _check_houses() -> void:
	for form in FORMS:
		for part: String in ["walls", "trim", "patch"] + ROOFS:
			_check(_has_model("dw_%s_%s" % [form, part]), "modelo %s da casa %s" % [part, form])
		for roof in ROOFS:
			var name := "dw_%s_%s" % [form, roof]
			for layer: String in ["", "_winter", "_trim"] + ([] if roof == "thatch" else ["_patch"]):
				_check(_has_sprite(name + layer), "desenho %s%s" % [name, layer])
	for form: String in ["dw_simple", "dw_family", "cabin"]:
		for stage in 3:
			_check(_has_model("%s_work_%d" % [form, stage]), "modelo da obra %s %d" % [form, stage])
			for part: String in ["back", "front", "back_winter", "front_winter"]:
				_check(_has_sprite("%s_work_%d_%s" % [form, stage, part]), "desenho da obra %s %d %s" % [form, stage, part])
	# Na casa simples, o que é pintado e fica mais alto é a porta.
	var door := _top("dw_simple_trim") / ADULT
	_check(door > 1.0 and door < 1.3, "um adulto passa pela porta sem se abaixar (%.2f)" % door)


## A altura do modelo, em adultos.
func _check_height(model: String, least: float, most: float) -> void:
	var height := _top(model) / ADULT
	_check(height >= least and height <= most, "%s tem %.2f vezes a altura de um adulto" % [model, height])


func _has_model(name: String) -> bool:
	return ResourceLoader.exists("res://assets/world3d/models/%s.glb" % name)


func _has_sprite(name: String) -> bool:
	return ResourceLoader.exists("res://assets/sprites/%s.png" % name)


func _top(model: String) -> float:
	var scene: Node = load("res://assets/world3d/models/%s.glb" % model).instantiate()
	var top := 0.0
	for mesh: MeshInstance3D in scene.find_children("*", "MeshInstance3D", true, false):
		top = maxf(top, mesh.get_aabb().end.y)
	scene.free()
	return top


func _check(condition: bool, what: String) -> void:
	if not condition:
		_failures += 1
	print("%s %s" % ["ok" if condition else "FALHOU", what])
