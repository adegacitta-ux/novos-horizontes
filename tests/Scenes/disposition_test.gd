extends "people_test.gd"
## Confere a disposição de cada dia: a ficha diz como a pessoa acordou e por quê, quem parou mais cedo diz o motivo, e o guia explica.
## Uso: godot --fixed-fps 30 --path . -s tests/Scenes/disposition_test.gd [-- --mundo=1]

const SAMPLE := "res://tests/Domain.Tests/Infrastructure/OldSaves/0.55-dia-309.json"
const LEVELS := ["Com disposição de sobra", "Sem ânimo", "Como em um dia comum"]


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(ProjectSettings.globalize_path(SAMPLE), folder.path_join(SAVE + ".json"))
	var people: Array = JSON.parse_string(FileAccess.get_file_as_string(SAMPLE))["game"]["people"]
	var woken := people.filter(func(p: Dictionary) -> bool: return p.get("disposition") != null)
	woken.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return a["disposition"]["breathPercent"] < b["disposition"]["breathPercent"])
	_main = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(_main)
	_hud = _main.get_node("UI/Hud")
	await _frames(3)
	_main.call("LoadFromMenu", SAVE)
	_main.call("SetSpeed", 0)
	_hud.SetColumns(true, false)

	# Os recados da abertura da partida somem antes de medir quanto do mundo fica à vista.
	await _frames(300)
	await _check_person(woken[0], "Sem ânimo", "a menos")
	await _check_person(woken[-1], "Com disposição de sobra", "a mais")
	var children := people.filter(func(p: Dictionary) -> bool: return p.get("disposition") == null and p.get("diedAt") == null and p.get("departedAt") == null)
	_hud.OpenPerson(int(children[0]["id"]))
	await _frames(6)
	_check(_shown("Person") != null and _shown("Waking") == null, "criança não tem o quadro")
	await _check_early()
	_hud.SetColumns(false, false)
	await _press_button(_main, "História")
	await _press_button(_main, "Conhecimento")
	await _frames(6)
	await _press_node(_button(_main, "A disposição de cada dia"))
	await _frames(4)
	_check(_words(_main).any(func(text: String) -> bool: return text.contains("Ninguém acorda igual todo dia")), "o guia explica")
	DirAccess.remove_absolute(folder.path_join(SAVE + ".json"))
	print("Falhas: %d" % _failures)
	quit(1 if _failures > 0 else 0)


## A ficha diz a disposição, o que ela muda e as causas, e tudo cabe na tela com a letra maior.
func _check_person(person: Dictionary, level: String, work: String) -> void:
	for scale: float in [1.5, 1.0]:
		_hud.SetScale(scale)
		await _frames(6)
		_hud.OpenPerson(int(person["id"]))
		await _frames(6)
		await _check_drawer("a ficha", _shown("Person"), scale)
	var waking := _shown("Waking")
	_check(waking != null and _words(waking)[0] == "Como acordou hoje", "%s: a ficha diz como acordou" % person["name"])
	var words := _words(waking)
	_check(words[1].begins_with(level) and words[1].contains(work), words[1])
	_check(words.size() == 2 + person["disposition"]["factors"].size(), "e mostra cada causa: %s" % ", ".join(words.slice(2)))
	await _press_button(_main, "Fechar")
	await _frames(4)


## Quem largou o serviço mais cedo diz por quê na galeria.
func _check_early() -> void:
	await _press_button(_main, "Fechar")
	await _frames(20)
	var early := _cards().filter(func(card: Control) -> bool: return card.tooltip_text.contains("Parou mais cedo") or card.tooltip_text.contains("acordou sem ânimo"))
	_check(early.size() > 0, "alguém parou mais cedo, e a galeria diz por quê")
	_check(_cards().any(func(card: Control) -> bool: return LEVELS.any(func(level: String) -> bool: return card.tooltip_text.contains(level))), "a dica de cada um diz como acordou")
