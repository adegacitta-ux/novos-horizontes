extends "people_test.gd"
## Confere o risco no trabalho: a ficha diz o perigo, a causa e o que fazer; o ferimento aparece no corpo e na ficha, com a recuperação; e o guia explica.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/risk_test.gd [-- --mundo=1]

const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.59-dia-99.json"

## Na partida de exemplo, uma quebra pedra em perigo, outra tem um ferimento grave e a terceira, um leve.
const IN_DANGER := 6
const BADLY_HURT := 18
const HURT := 22


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", SAVE)
	_main.call("SetSpeed", 0)
	_hud.SetColumns(true, false)

	# Os recados da abertura da partida somem antes de medir quanto do mundo fica à vista.
	await _frames(300)
	await _check_note(IN_DANGER, "Perigo agora: ", "Uma pausa já diminui o perigo")
	await _check_note(BADLY_HURT, "Ferimento grave no serviço de cortar madeira", "% de recuperação")
	await _check_note(HURT, "Ferimento leve no serviço de construir", "% de recuperação")
	if root.get_camera_3d() != null:
		var bandages := _main.find_children("Bandage", "MeshInstance3D", true, false).filter(func(b: Node3D) -> bool: return b.visible)
		_check(bandages.size() == 2, "o pano no braço aparece em quem se machucou, e só neles: %d" % bandages.size())

	_hud.SetColumns(false, false)
	await _press_button(_main, "História")
	await _press_button(_main, "Conhecimento")
	await _frames(6)
	await _press_node(_button(_main, "Risco no trabalho"))
	await _frames(4)
	_check(_words(_main).any(func(text: String) -> bool: return text.contains("Nenhum acidente vem de um problema só")), "o guia explica")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A linha do risco aparece na ficha, e tudo cabe na tela com a letra maior.
func _check_note(id: int, start: String, how: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_hud.OpenPerson(id)
		await _frames(6)
		await _check_drawer("a ficha", _shown("Person"), scale)
	_check(_note().begins_with(start) and _note().contains(how), _note())
	await _press_button(_main, "Fechar")
	await _frames(4)


func _note() -> String:
	var label := _shown("Person").find_child("Risk", true, false) as Label
	return label.text if label != null and label.is_visible_in_tree() else ""
