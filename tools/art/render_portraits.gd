extends SceneTree
## Fotografa o rosto das pessoas do mundo em 3D e monta assets/sprites/portraits.webp: uma coluna por aparência e uma
## linha por idade, na ordem de Portraits.cs.
## Uso, com o projeto compilado: godot --rendering-driver opengl3 --path . -s tools/art/render_portraits.gd

const SIDE := 192
const LOOKS := 14

## De cada idade: a folha, a altura do rosto e o tamanho dele, em metros.
const AGES := [["people", 1.655, 0.49], ["elder", 1.57, 0.49], ["kid", 1.25, 0.45], ["child", 0.965, 0.41]]


func _initialize() -> void:
	_run()


func _run() -> void:
	RenderingServer.render_loop_enabled = false
	var view := SubViewport.new()
	view.size = Vector2i.ONE * SIDE * 2
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.mesh_lod_threshold = 0.0
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(view)
	await process_frame
	var camera := Camera3D.new()
	view.add_child(camera)
	camera.fov = 16
	_light(view)
	var script: Script = load("res://src/Presentation/World3D/Figure3D.cs")
	var sheet := Image.create_empty(SIDE * LOOKS, SIDE * AGES.size(), false, Image.FORMAT_RGBA8)
	for row in AGES.size():
		var age: Array = AGES[row]
		for look in LOOKS:
			# Duas aparências só existem em gente grande.
			if age[0] in ["kid", "child"] and look in [7, 10]:
				continue
			var figure: Node3D = script.call("ForSheet", look, age[0])
			view.add_child(figure)
			figure.call("SetCoat", false)
			figure.call("Freeze", Vector3.ZERO, Vector3(0.32, 0, 1), "stand", 8, "")
			var face := Vector3(0, age[1], 0.02)
			camera.look_at_from_position(face + Vector3(0, 0.04, age[2] / (2.0 * tan(deg_to_rad(8)))), face)
			await process_frame
			RenderingServer.force_draw()
			var photo := view.get_texture().get_image()
			photo.convert(Image.FORMAT_RGBA8)
			photo.resize(SIDE, SIDE, Image.INTERPOLATE_LANCZOS)
			sheet.blit_rect(photo, Rect2i(0, 0, SIDE, SIDE), Vector2i(look, row) * SIDE)
			figure.free()
	sheet.save_webp("res://assets/sprites/portraits.webp", true, 0.86)
	quit()


## Luz de fim de tarde, da esquerda, com um contorno frio do outro lado, para o cabelo escuro não sumir no fundo.
func _light(view: SubViewport) -> void:
	for lamp: Array in [[Vector3(1.0, -0.7, -1.1), Color(1, 0.90, 0.76), 1.9], [Vector3(-1.0, -0.5, 0.9), Color(0.72, 0.82, 1.0), 0.9]]:
		var sun := DirectionalLight3D.new()
		view.add_child(sun)
		sun.look_at_from_position(Vector3.ZERO, lamp[0])
		sun.light_color = lamp[1]
		sun.light_energy = lamp[2]
	var air := Environment.new()
	air.background_mode = Environment.BG_COLOR
	air.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	air.ambient_light_color = Color(0.80, 0.80, 0.86)
	air.ambient_light_energy = 1.5
	air.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	air.tonemap_white = 3.0
	air.adjustment_enabled = true
	air.adjustment_saturation = 0.88
	var world := WorldEnvironment.new()
	world.environment = air
	view.add_child(world)
