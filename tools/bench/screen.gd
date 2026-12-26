extends "res://tests/Scenes/map_and_camera_test.gd"
## Mede a tela com a partida parada. Uso: godot --path . -s tools/bench/screen.gd -- <save.json> <nome> [imagem.png] [--mundo=1 para o 3D leve]
## Com o desenho desligado, o tempo é só do processador e não depende de placa de vídeo.

func _run() -> void:
	var args := OS.get_cmdline_user_args()
	RenderingServer.render_loop_enabled = false
	var folder := ProjectSettings.globalize_path("user://saves")
	DirAccess.make_dir_recursive_absolute(folder)
	DirAccess.copy_absolute(args[0], folder.path_join("medir.json"))
	var main: Node = load("res://scenes/main/main.tscn").instantiate()
	root.add_child(main)
	await _frames(3)
	main.call("LoadFromMenu", "medir")
	await _frames(3)
	main.call("SetSpeed", 0)
	await _frames(20)
	var times: Array[float] = []
	for i in 40:
		var from := Time.get_ticks_usec()
		await process_frame
		times.append((Time.get_ticks_usec() - from) / 1000.0)
	times.sort()
	RenderingServer.force_draw()
	var from := Time.get_ticks_usec()
	for i in 3:
		RenderingServer.force_draw()
	print("TELA %s %s: processador %.1f ms por quadro (p90 %.1f); chamadas de desenho %d; triangulos %d; nos %d; desenho sem placa %.0f ms" % [args[0].get_file(), args[1],
		times[20], times[36], RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),
		RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME), Performance.get_monitor(Performance.OBJECT_NODE_COUNT), (Time.get_ticks_usec() - from) / 3000.0])
	if args.size() > 2:
		root.get_texture().get_image().save_png(args[2])
	DirAccess.remove_absolute(folder.path_join("medir.json"))
	quit(0)
