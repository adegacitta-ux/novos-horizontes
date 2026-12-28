extends SceneTree
## Fotografa ferramentas, construções e mantimentos do mundo em 3D e monta assets/sprites/pictures.webp, uma coluna por desenho, na
## ordem de Picture.cs.
## Uso, com o projeto compilado: godot --rendering-driver opengl3 --path . -s tools/art/render_pictures.gd

const SIDE := 192

## O que se empunha aparece deitado na diagonal; o resto, de cima, como no mundo.
const HELD := ["held_axe", "held_hammer", "held_rod", "held_knife", "held_spear"]

## Na ordem de ToolKind, na de BuildingKind e, depois, na de ResourceKind, com o que chega ao estoque de outro jeito no fim.
const PICTURES := [
	["held_axe"], ["held_hammer"], ["held_bucket_empty"], ["held_basket_empty"], ["held_rod"], ["rack_net"], ["held_knife"], ["held_spear"], ["coat_man"],
	["tent_0"], ["storehouse"], ["workbench"], ["benches"], ["hen_house_back", "hen_house_front"], ["pig_pen_back", "pig_pen_front"],
	["torch"], ["market"], ["workshop"], ["board"], ["bank"], ["field_back", "field_soil_2", "corn_2", "field_front"],
	["barrel"], ["basket"], ["logs"], ["stones"], ["hides"], ["fish_basket"], ["meat"], ["eggs"], ["corn"],
]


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
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	_light(view)
	var script: Script = load("res://src/Presentation/World3D/Figure3D.cs")
	var sheet := Image.create_empty(SIDE * PICTURES.size(), SIDE, false, Image.FORMAT_RGBA8)
	for column in PICTURES.size():
		var parts: Array = PICTURES[column].map(func(name: String) -> MeshInstance3D: return script.call("PropForSheet", name))
		var is_held: bool = PICTURES[column][0] in HELD
		var turn := _lay(parts[0]) if is_held else Basis.IDENTITY
		for part: MeshInstance3D in parts:
			part.basis = turn
			view.add_child(part)
		var from := Vector3(0, 0.35, 1) if is_held else Vector3(1, 0.85, 1)
		_frame(camera, parts, from.normalized())
		await process_frame
		RenderingServer.force_draw()
		var photo := view.get_texture().get_image()
		photo.convert(Image.FORMAT_RGBA8)
		photo.resize(SIDE, SIDE, Image.INTERPOLATE_LANCZOS)
		sheet.blit_rect(photo, Rect2i(0, 0, SIDE, SIDE), Vector2i(column * SIDE, 0))
		for part: MeshInstance3D in parts:
			part.free()
	sheet.save_webp("res://assets/sprites/pictures.webp", true, 0.88)
	quit()


## Põe o lado mais comprido na diagonal da foto e o segundo de frente para a câmera.
func _lay(part: MeshInstance3D) -> Basis:
	var size := part.mesh.get_aabb().size
	var axes := [0, 1, 2]
	axes.sort_custom(func(a: int, b: int) -> bool: return size[a] > size[b])
	var long := Vector3.ZERO
	long[axes[0]] = 1
	var wide := Vector3.ZERO
	wide[axes[1]] = 1
	var stand := Basis(wide, long, wide.cross(long)).transposed()
	return Basis(Vector3.BACK, deg_to_rad(-48)) * stand


## Aproxima a câmera até os pontos do objeto encostarem na margem da foto.
func _frame(camera: Camera3D, parts: Array, from: Vector3) -> void:
	camera.look_at_from_position(from * 20, Vector3.ZERO)
	var low := Vector2.INF
	var high := -Vector2.INF
	for part: MeshInstance3D in parts:
		for point: Vector3 in part.mesh.get_faces():
			var seen := (part.basis * point) * camera.basis
			low = low.min(Vector2(seen.x, seen.y))
			high = high.max(Vector2(seen.x, seen.y))
	var middle := (low + high) / 2
	camera.position += camera.basis * Vector3(middle.x, middle.y, 0)
	camera.size = maxf(high.x - low.x, high.y - low.y) * 1.08


## Luz de fim de tarde, da esquerda, com um contorno frio do outro lado: a mesma dos retratos.
func _light(view: SubViewport) -> void:
	for lamp: Array in [[Vector3(1.0, -1.1, -0.9), Color(1, 0.90, 0.76), 1.9], [Vector3(-1.0, -0.5, 0.9), Color(0.72, 0.82, 1.0), 0.7]]:
		var sun := DirectionalLight3D.new()
		view.add_child(sun)
		sun.look_at_from_position(Vector3.ZERO, lamp[0])
		sun.light_color = lamp[1]
		sun.light_energy = lamp[2]
	var air := Environment.new()
	air.background_mode = Environment.BG_COLOR
	air.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	air.ambient_light_color = Color(0.80, 0.80, 0.86)
	air.ambient_light_energy = 1.4
	air.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	air.tonemap_white = 3.0
	var world := WorldEnvironment.new()
	world.environment = air
	view.add_child(world)
