extends Node
## Abre as duas amostras da mesma vila. Teclas: 1 mostra a A (2D isométrico), 2 mostra a B (3D).
##
## Argumentos depois de "--": view=2d|3d, quality=0..2, copies=N, shot=arquivo.png, cam=u,v,giro,inclinação,distância,
## zoom=N, bench=quadros.

var view: Node
var mode := "3d"
var quality := 1
var options := {}
var village: Dictionary
var panel := Label.new()
var frames := 0


func _ready() -> void:
	for argument in OS.get_cmdline_user_args():
		var pair := argument.split("=")
		options[pair[0]] = pair[1] if pair.size() > 1 else ""
	if options.has("res"):
		var size := options.res.split("x") as PackedStringArray
		get_window().mode = Window.MODE_WINDOWED
		get_window().size = Vector2i(int(size[0]), int(size[1]))
	mode = options.get("view", "3d")
	quality = int(options.get("quality", "1"))
	village = JSON.parse_string(FileAccess.get_file_as_string("res://data/village.json"))
	RenderingServer.viewport_set_measure_render_time(get_viewport().get_viewport_rid(), true)
	var layer := CanvasLayer.new()
	layer.layer = 50
	add_child(layer)
	panel.position = Vector2(16, 12)
	panel.add_theme_font_size_override("font_size", 18)
	panel.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.8))
	layer.add_child(panel)
	show_view(mode)
	if options.has("shot") or options.has("bench"):
		panel.hide()
		if options.has("shot"):
			_shoot()
		else:
			_measure()


func show_view(which: String) -> void:
	mode = which
	if view:
		view.free()
	view = load("res://village_%s.gd" % which).new()
	add_child(view)
	var started := Time.get_ticks_msec()
	view.setup(village, int(options.get("copies", "1")))
	view.set_quality(quality)
	print("montagem: %d ms" % (Time.get_ticks_msec() - started))
	if options.has("cam") and which == "3d":
		var c: PackedFloat64Array = options.cam.split_floats(",")
		view.focus = Vector3(c[0], 1, -c[1])
		view.turn = c[2]
		view.tilt = c[3]
		view.away = c[4]
		view.aim()
	elif options.has("cam"):
		var c: PackedFloat64Array = options.cam.split_floats(",")
		view.look_at_place(Vector2(c[0], c[1]), float(options.get("zoom", "1")))


func _shoot() -> void:
	for i in int(options.get("wait", "6")):
		await get_tree().process_frame
	await RenderingServer.frame_post_draw
	var image := get_viewport().get_texture().get_image()
	print("foto %s" % image.get_size())
	image.save_png(options.shot)
	get_tree().quit()


func _measure() -> void:
	for i in 3:
		await RenderingServer.frame_post_draw
	var count := int(options.bench)
	var started := Time.get_ticks_usec()
	var cpu := 0.0
	var gpu := 0.0
	var id := get_viewport().get_viewport_rid()
	for i in count:
		await RenderingServer.frame_post_draw
		cpu += RenderingServer.viewport_get_measured_render_time_cpu(id) + RenderingServer.get_frame_setup_time_cpu()
		gpu += RenderingServer.viewport_get_measured_render_time_gpu(id)
	var total := (Time.get_ticks_usec() - started) / 1000.0 / count
	print("MEDIDA %s q%d copias=%s quadro=%.1fms render_cpu=%.2fms render_gpu=%.1fms chamadas=%d triangulos=%d video=%.0fMB nos=%d" % [
		mode, quality, options.get("copies", "1"), total, cpu / count, gpu / count,
		Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME), Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
		Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1048576.0, get_tree().get_node_count()])
	get_tree().quit()


func _process(_delta: float) -> void:
	frames += 1
	if frames % 20 == 0 and panel.visible:
		var controls := "arraste com o botão direito para girar, com o esquerdo para andar" if mode == "3d" else "arraste com o botão esquerdo para andar (não gira)"
		panel.text = "%s   |   %d quadros por segundo   |   qualidade %s\n1: amostra A (2D)   2: amostra B (3D)   F1, F2, F3: qualidade simples, média, alta\nWASD ou setas andam, roda do mouse aproxima, %s\nH esconde este texto, Esc sai" % [
			"Amostra A, 2D isométrico" if mode == "2d" else "Amostra B, 3D", Engine.get_frames_per_second(), ["simples", "média", "alta"][quality], controls]


func _unhandled_key_input(event: InputEvent) -> void:
	if not event.pressed or event.echo:
		return
	match event.physical_keycode:
		KEY_1, KEY_KP_1:
			show_view("2d")
		KEY_2, KEY_KP_2:
			show_view("3d")
		KEY_F1, KEY_F2, KEY_F3:
			quality = event.physical_keycode - KEY_F1
			view.set_quality(quality)
		KEY_H:
			panel.visible = not panel.visible
		KEY_ESCAPE:
			get_tree().quit()
