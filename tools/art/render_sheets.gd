extends SceneTree
## Fotografa as pessoas do mundo em 3D, na vista do 2D, para tools/art/render_sheets.py montar as folhas.
## Uso: ver render_sheets.py, que passa o pedido em um arquivo JSON.

const CELL := 1.0 / 25.8579  # metros em cada pixel do jogo: 64 / raiz de 2 pixels em 1,75 m


func _initialize() -> void:
	_run()


func _run() -> void:
	var order: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(OS.get_cmdline_user_args()[0]))
	RenderingServer.render_loop_enabled = false
	var side: int = order.side  # pixels do jogo em cada quadro
	var grid: int = order.grid  # quadros por linha da foto
	var scale: int = order.scale
	var anchor := Vector2(order.anchor[0], order.anchor[1])
	var view := SubViewport.new()
	view.size = Vector2i.ONE * side * grid * scale
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.mesh_lod_threshold = 0.0
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(view)
	await process_frame
	var camera := Camera3D.new()
	view.add_child(camera)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = side * grid * CELL
	camera.rotation_degrees = Vector3(-30, 0, 0)
	camera.position = camera.basis.z * 60.0
	camera.far = 120.0
	_light(view)

	var script: Script = load("res://src/Presentation/World3D/Figure3D.cs")
	var grips := {}
	for sheet: Dictionary in order.sheets:
		var figures: Array[Node3D] = []
		for i in grid * grid:
			var figure: Node3D = script.call("ForSheet", int(sheet.look), sheet.group)
			figures.append(figure)
			view.add_child(figure)
		var name := "%s_%d" % [sheet.group, int(sheet.look)]
		var frames: Array = order.frames[sheet.group]
		var holds := []
		for page in ceili(frames.size() / float(grid * grid)):
			for i in grid * grid:
				var index := page * grid * grid + i
				figures[i].visible = index < frames.size()
				if index >= frames.size():
					continue
				var frame: Dictionary = frames[index]
				var foot := Vector2(i % grid, i / grid) * side + anchor
				var place := _place(foot - Vector2.ONE * side * grid / 2.0, camera)
				figures[i].call("SetCoat", frame.coat)
				# De frente, olha para a direita e para baixo da tela; de costas, para a direita e para cima.
				var facing := Vector3(0.6, 0, -0.8 if frame.back else 0.8)
				var points: Array = figures[i].call("Freeze", place, facing, frame.pose, int(order.steps), frame.load)
				holds.append(points.map(func(p: Vector3) -> Array:
					var q := camera.basis.inverse() * (p - place) / CELL
					return [q.x, -q.y]))
			# Com a pasta das fotos guardada, só refaz as que faltam.
			var photo := "%s/%s_%d.png" % [order.folder, name, page]
			if FileAccess.file_exists(photo):
				continue
			await process_frame
			RenderingServer.force_draw()
			view.get_texture().get_image().save_png(photo)
		grips[name] = holds
		for figure in figures:
			figure.free()
	var file := FileAccess.open("%s/grips_%s.json" % [order.folder, order.name], FileAccess.WRITE)
	file.store_string(JSON.stringify(grips))
	file.close()
	quit()


## Do ponto na foto, em pixels do jogo a partir do centro, ao plano que passa pela origem e encara a câmera.
func _place(point: Vector2, camera: Camera3D) -> Vector3:
	return (camera.basis.x * point.x - camera.basis.y * point.y) * CELL


func _light(view: SubViewport) -> void:
	# A mesma luz dos outros desenhos: sol quente à esquerda, sombra azulada.
	var sun := DirectionalLight3D.new()
	view.add_child(sun)
	sun.look_at_from_position(Vector3.ZERO, Vector3(1.0, -0.95, -0.35))
	sun.light_color = Color(1, 0.92, 0.80)
	sun.light_energy = 2.1
	sun.shadow_enabled = true
	sun.shadow_bias = 0.02
	sun.shadow_normal_bias = 0.5
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL
	sun.directional_shadow_max_distance = 80.0
	RenderingServer.directional_shadow_atlas_set_size(8192, false)
	var air := Environment.new()
	air.background_mode = Environment.BG_COLOR
	air.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	air.ambient_light_color = Color(0.74, 0.80, 0.92)
	air.ambient_light_energy = 2.3
	air.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	air.tonemap_white = 3.0
	air.adjustment_enabled = true
	air.adjustment_saturation = 0.82
	var world := WorldEnvironment.new()
	world.environment = air
	view.add_child(world)
