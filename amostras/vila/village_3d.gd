extends Node3D
## Amostra B: a vila em 3D, com câmera livre e luz e sombra calculadas na hora.

const CHUNK := 50.0
const GRID := 512
const TREES := ["oak_a", "oak_b", "oak_c", "birch", "pine_a", "pine_b", "pine_c"]
const LEAF_TINT := {
	"leaves_a": Vector3(0.60, 0.56, 0.60), "leaves_b": Vector3(0.62, 0.56, 0.62), "leaves_bush": Vector3(0.66, 0.60, 0.62), "needles": Vector3(0.78, 0.74, 0.80),
	"grass_a": Vector3(0.52, 0.49, 0.50), "grass_b": Vector3(0.40, 0.39, 0.40), "flowers": Vector3(0.58, 0.54, 0.55), "crop": Vector3(0.62, 0.58, 0.6),
}
const SMOKE := {"house_large": Vector3(4.72, 7.3, -0.3), "house_medium": Vector3(1.9, 6.4, -1.5), "cabin": Vector3(3.25, 5.7, 0.0), "hall": Vector3(6.75, 10.6, -1.0)}

var village: Dictionary
var heights: PackedFloat32Array
var materials := {}
var meshes := {}
var walkers: Array[Dictionary] = []
var camera := Camera3D.new()
var sun := DirectionalLight3D.new()
var environment := Environment.new()
var focus := Vector3(0, 1, -4)
var turn := 0.0
var tilt := 31.0
var away := 86.0
var shadow_reach := 260.0


## copies acima de 1 repete a vila inteira lado a lado, para o teste de cidade grande.
func setup(data: Dictionary, copies := 1) -> void:
	village = data
	heights = FileAccess.get_file_as_bytes("res://data/height.bin").to_float32_array()
	_make_light()
	_make_ground()
	var groups := {}
	for item: Dictionary in village.items:
		for copy in copies:
			var shift := Vector2(copy % 5 - 2 if copies > 1 else 0, copy / 5) * Vector2(110, 90)
			_place(item, shift, groups)
	for key: Array in groups:
		_add_group(key[0], groups[key], 210.0 if key[0] == "fence" else 0.0)
	_make_grass()
	_make_walkers()
	add_child(camera)
	camera.fov = 38
	camera.near = 0.5
	camera.far = 900
	aim()


func height_at(u: float, v: float) -> float:
	var x := clampf((u - village.center[0]) / village.size + 0.5, 0.0, 0.998) * GRID - 0.5
	var y := clampf((v - village.center[1]) / village.size + 0.5, 0.0, 0.998) * GRID - 0.5
	var i := clampi(int(x), 0, GRID - 2)
	var j := clampi(int(y), 0, GRID - 2)
	var a := lerpf(heights[j * GRID + i], heights[j * GRID + i + 1], x - i)
	var b := lerpf(heights[(j + 1) * GRID + i], heights[(j + 1) * GRID + i + 1], x - i)
	return lerpf(a, b, y - j)


func _place(item: Dictionary, shift: Vector2, groups: Dictionary) -> void:
	var u: float = item.u + shift.x
	var v: float = item.v + shift.y
	var kind: String = item.m
	var ground := 0.0 if kind == "dock" else height_at(u, v)
	var place := Transform3D(Basis(Vector3.UP, item.yaw).scaled(Vector3.ONE * item.s), Vector3(u, ground, -v))
	var key := [kind, floori(u / CHUNK), floori(v / CHUNK)]
	if not groups.has(key):
		groups[key] = []
	groups[key].append([place, item.t])
	if SMOKE.has(kind) and shift == Vector2.ZERO and int(u * 7.0) % 3 != 0:
		_add_smoke(place * SMOKE[kind])


func _add_group(kind: String, places: Array, limit: float) -> void:
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.use_colors = true
	multi.mesh = mesh_of(kind)
	multi.instance_count = places.size()
	var middle := Vector3.ZERO
	for place: Array in places:
		middle += place[0].origin / places.size()
	for i in places.size():
		multi.set_instance_transform(i, places[i][0].translated(-middle))
		multi.set_instance_color(i, Color(places[i][1], places[i][1], places[i][1]))
	var node := MultiMeshInstance3D.new()
	node.multimesh = multi
	node.position = middle
	node.visibility_range_end = limit
	if kind.begins_with("bush"):
		node.visibility_range_end = 260
	add_child(node)


func mesh_of(kind: String) -> Mesh:
	if not meshes.has(kind):
		var scene: Node = load("res://models/%s.glb" % kind).instantiate()
		var mesh: ArrayMesh = scene.find_children("*", "MeshInstance3D", true, false)[0].mesh
		for i in mesh.get_surface_count():
			mesh.surface_set_material(i, material_of(mesh.surface_get_material(i).resource_name))
		meshes[kind] = mesh
		scene.free()
	return meshes[kind]


func texture(name: String) -> Texture2D:
	return load("res://textures/%s.png" % name)


func material_of(name: String) -> ShaderMaterial:
	if materials.has(name):
		return materials[name]
	var material := ShaderMaterial.new()
	var cutout := name.begins_with("leaves") or name in ["needles", "crop", "grass_a", "grass_b", "flowers"]
	material.shader = load("res://shaders/leaf.gdshader" if cutout else "res://shaders/solid.gdshader")
	if cutout:
		material.set_shader_parameter("albedo", texture(name))
		material.set_shader_parameter("wind", 0.12)
		material.set_shader_parameter("tint", LEAF_TINT[name])
		if name in ["grass_a", "grass_b", "flowers", "crop"]:
			material.set_shader_parameter("rooted", 1.0)
	else:
		var source: String = {"iron": "plain", "glass": "plain", "glass_lit": "plain", "pool": "plain", "cloth": "plain", "stone_raw": "bark"}.get(name, name)
		var tint: Vector3 = {"iron": Vector3(0.09, 0.09, 0.095), "glass": Vector3(0.05, 0.06, 0.07), "glass_lit": Vector3(0.10, 0.075, 0.05), "pool": Vector3(0.04, 0.06, 0.065), "wood": Vector3(1.35, 1.28, 1.2), "planks": Vector3(1.45, 1.36, 1.26), "thatch": Vector3(0.88, 0.86, 0.86), "bark": Vector3(1.15, 1.12, 1.08), "stone_raw": Vector3(2.1, 2.2, 2.3)}.get(name, Vector3.ONE)
		material.set_shader_parameter("albedo", texture(source))
		material.set_shader_parameter("relief", texture(source + "_n"))
		material.set_shader_parameter("tint", tint)
		material.set_shader_parameter("rough", {"iron": 0.5, "glass": 0.15, "glass_lit": 0.2, "pool": 0.06}.get(name, 0.95))
		material.set_shader_parameter("sway", 1.0 if name == "cloth" else 0.0)
		if name == "glass_lit":
			material.set_shader_parameter("light", Color(0.55, 0.28, 0.08))
	materials[name] = material
	return material


func _make_light() -> void:
	# Fim de tarde: sol baixo, vindo da direita e de trás da vila.
	sun.rotation_degrees = Vector3(-36, 118, 0)
	sun.light_color = Color(1.0, 0.86, 0.67)
	sun.light_energy = 2.8
	sun.light_angular_distance = 0.6
	sun.shadow_enabled = true
	sun.shadow_blur = 1.0
	sun.directional_shadow_split_1 = 0.22
	sun.directional_shadow_split_2 = 0.38
	sun.directional_shadow_split_3 = 0.6
	sun.directional_shadow_blend_splits = true
	add_child(sun)
	var paint := ProceduralSkyMaterial.new()
	paint.sky_top_color = Color(0.42, 0.55, 0.70)
	paint.sky_horizon_color = Color(0.86, 0.80, 0.68)
	paint.ground_horizon_color = Color(0.70, 0.64, 0.50)
	paint.ground_bottom_color = Color(0.30, 0.26, 0.17)
	var sky := Sky.new()
	sky.sky_material = paint
	environment.background_mode = Environment.BG_SKY
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	environment.ambient_light_energy = 1.05
	environment.tonemap_mode = Environment.TONE_MAPPER_ACES
	environment.tonemap_exposure = 0.93
	environment.fog_enabled = true
	environment.fog_mode = Environment.FOG_MODE_DEPTH
	environment.fog_depth_begin = 60
	environment.fog_depth_end = 460
	environment.fog_depth_curve = 0.8
	environment.fog_density = 0.86
	environment.fog_light_color = Color(0.80, 0.76, 0.64)
	environment.fog_light_energy = 0.85
	environment.fog_sun_scatter = 0.15
	environment.fog_sky_affect = 0.4
	environment.adjustment_enabled = true
	environment.adjustment_saturation = 0.93
	environment.adjustment_contrast = 1.0
	if RenderingServer.get_current_rendering_method() == "gl_compatibility":
		sun.light_energy = 2.0
		environment.tonemap_exposure = 0.72
		environment.adjustment_saturation = 0.85
	var world := WorldEnvironment.new()
	world.environment = environment
	add_child(world)
	set_quality(2)


## 0: computador simples; 1: médio; 2: tudo ligado.
func set_quality(level: int) -> void:
	environment.ssao_enabled = level > 0
	environment.ssao_radius = 1.6
	environment.ssao_intensity = 2.6
	environment.glow_enabled = level > 0
	environment.glow_intensity = 0.5
	environment.glow_bloom = 0.06
	environment.ssil_enabled = level > 1 and RenderingServer.get_current_rendering_method() == "forward_plus"
	environment.ssil_intensity = 0.8
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS if level > 0 else DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	# Folga pequena, para a sombra nascer junto do pé; o mapa menor precisa de mais, senão o chão fica listrado.
	sun.shadow_bias = 0.03 if level > 0 else 0.1
	sun.shadow_normal_bias = 0.5 if level > 0 else 2.0
	shadow_reach = 260.0 if level > 0 else 140.0
	RenderingServer.directional_shadow_atlas_set_size([1024, 2048, 4096][level], level == 0)
	RenderingServer.directional_soft_shadow_filter_set_quality([RenderingServer.SHADOW_QUALITY_HARD, RenderingServer.SHADOW_QUALITY_SOFT_LOW, RenderingServer.SHADOW_QUALITY_SOFT_HIGH][level])
	for name in ["grass_a", "grass_b", "flowers", "crop"]:
		if name != "crop":
			material_of(name).set_shader_parameter("fade", [45.0, 90.0, 150.0][level])
	for node in get_tree().get_nodes_in_group("grass") if is_inside_tree() else []:
		node.visibility_range_end = [70.0, 115.0, 175.0][level]
	if is_inside_tree():
		get_viewport().scaling_3d_scale = [0.75, 1.0, 1.0][level]
		get_viewport().msaa_3d = [Viewport.MSAA_DISABLED, Viewport.MSAA_2X, Viewport.MSAA_4X][level]


func _ground_parameters(material: ShaderMaterial) -> void:
	material.set_shader_parameter("mask", load("res://data/mask.png"))
	for name in ["noise", "grass", "dirt", "litter", "soil", "grass_n", "dirt_n", "soil_n"]:
		material.set_shader_parameter(name, texture(name))


func _make_ground() -> void:
	var material := ShaderMaterial.new()
	material.shader = load("res://shaders/ground.gdshader")
	_ground_parameters(material)
	var image := Image.create_from_data(GRID, GRID, false, Image.FORMAT_RF, heights.to_byte_array())
	material.set_shader_parameter("height", ImageTexture.create_from_image(image))
	# O relevo levanta a malha na placa de vídeo; perto da vila ela é mais fina.
	for cj in 8:
		for ci in 8:
			var patch := PlaneMesh.new()
			patch.size = Vector2.ONE * village.size / 8.0
			var inner := ci > 0 and ci < 7 and cj < 6
			patch.subdivide_width = 63 if inner else 31
			patch.subdivide_depth = patch.subdivide_width
			patch.material = material
			patch.custom_aabb = AABB(Vector3(-25, -5, -25), Vector3(50, 80, 50))
			var node := MeshInstance3D.new()
			node.mesh = patch
			node.position = Vector3((ci - 3.5) * 50.0 + village.center[0], 0, -((cj - 3.5) * 50.0 + village.center[1]))
			add_child(node)
	var plane := PlaneMesh.new()
	plane.size = Vector2(420, 420)
	plane.center_offset = Vector3(0, 0.02, -60)
	var water := ShaderMaterial.new()
	water.shader = load("res://shaders/water.gdshader")
	water.set_shader_parameter("waves", texture("water_n"))
	water.set_shader_parameter("mask", load("res://data/mask.png"))
	plane.material = water
	var lake := MeshInstance3D.new()
	lake.mesh = plane
	lake.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(lake)


func _make_grass() -> void:
	var rows := FileAccess.get_file_as_bytes("res://data/tufts_3d.bin").to_float32_array()
	var kinds := ["grass_a", "grass_b", "flowers", "crop"]
	var start := 0
	for block: Array in village.tufts:
		var kind := int(block[2])
		var count := int(block[3])
		var multi := MultiMesh.new()
		multi.transform_format = MultiMesh.TRANSFORM_3D
		multi.use_colors = true
		multi.mesh = mesh_of(kinds[kind])
		multi.instance_count = count
		multi.buffer = rows.slice(start, start + count * 16)
		start += count * 16
		var middle := Vector3((block[0] + 0.5) * 25.0, 0, -(block[1] + 0.5) * 25.0)
		var node := MultiMeshInstance3D.new()
		node.multimesh = multi
		node.position = middle
		node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		node.visibility_range_end = 175
		if kind < 3:
			node.add_to_group("grass")
		else:
			node.visibility_range_end = 300
		add_child(node)


func _add_smoke(place: Vector3) -> void:
	var smoke := CPUParticles3D.new()
	smoke.amount = 26
	smoke.lifetime = 7.0
	smoke.preprocess = 7.0
	smoke.direction = Vector3(0.35, 1, 0.1)
	smoke.spread = 7
	smoke.gravity = Vector3(0.12, 0.05, 0.03)
	smoke.initial_velocity_min = 0.8
	smoke.initial_velocity_max = 1.2
	var grow := Curve.new()
	grow.add_point(Vector2(0, 0.18))
	grow.add_point(Vector2(1, 1))
	smoke.scale_amount_curve = grow
	smoke.scale_amount_min = 2.2
	smoke.scale_amount_max = 3.4
	var fade := Gradient.new()
	fade.colors = [Color(0.8, 0.76, 0.7, 0.0), Color(0.8, 0.76, 0.7, 0.20), Color(0.85, 0.8, 0.72, 0.0)]
	fade.offsets = [0.0, 0.12, 1.0]
	smoke.color_ramp = fade
	var soft := GradientTexture2D.new()
	soft.fill = GradientTexture2D.FILL_RADIAL
	soft.fill_from = Vector2(0.5, 0.5)
	soft.fill_to = Vector2(0.5, 0.0)
	soft.gradient = Gradient.new()
	soft.gradient.colors = [Color.WHITE, Color(1, 1, 1, 0)]
	var material := StandardMaterial3D.new()
	material.albedo_texture = soft
	material.vertex_color_use_as_albedo = true
	material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	var quad := QuadMesh.new()
	quad.material = material
	smoke.mesh = quad
	smoke.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	smoke.position = place
	add_child(smoke)


func _make_walkers() -> void:
	for entry: Dictionary in village.walkers:
		var poses: Array[MeshInstance3D] = []
		var root := Node3D.new()
		for pose in 3:
			var node := MeshInstance3D.new()
			node.mesh = mesh_of("person_%d_%d" % [entry.look, pose])
			poses.append(node)
			root.add_child(node)
		add_child(root)
		walkers.append({"root": root, "poses": poses, "path": village.paths[entry.path], "at": entry.start * village.paths[entry.path].size(), "way": entry.way, "side": entry.side, "phase": entry.start * 9.0})
	_move_walkers(0.0)


func _move_walkers(delta: float) -> void:
	for walker in walkers:
		var path: Array = walker.path
		walker.at += delta * 0.75 * walker.way
		if walker.at < 1.0 or walker.at > path.size() - 2.0:
			walker.way = -walker.way
			walker.at = clampf(walker.at, 1.0, path.size() - 2.0)
		var i := int(walker.at)
		var a := Vector2(path[i][0], path[i][1])
		var b := Vector2(path[i + 1][0], path[i + 1][1])
		var ahead: Vector2 = (b - a).normalized() * walker.way
		var here: Vector2 = a.lerp(b, walker.at - i) + ahead.orthogonal() * walker.side
		walker.root.position = Vector3(here.x, height_at(here.x, here.y), -here.y)
		walker.root.rotation.y = lerp_angle(walker.root.rotation.y, atan2(ahead.y, ahead.x) + PI / 2, 1.0 if delta == 0.0 else minf(1.0, delta * 6.0))
		walker.phase += delta * 4.2
		for pose in 3:
			walker.poses[pose].visible = pose == [1, 0, 2, 0][int(walker.phase) % 4]


func aim() -> void:
	# De perto, a mesma sombra cobre menos chão e fica mais nítida.
	sun.directional_shadow_max_distance = clampf(away * 3.2, 50.0, shadow_reach)
	focus.y = maxf(height_at(focus.x, -focus.z), 0.0) + 1.0
	camera.rotation = Vector3(deg_to_rad(-tilt), deg_to_rad(turn), 0)
	camera.position = focus + camera.basis.z * away
	camera.position.y = maxf(camera.position.y, maxf(height_at(camera.position.x, -camera.position.z), 0.0) + 1.7)


func _process(delta: float) -> void:
	_move_walkers(delta)
	var move := Vector2(Input.get_axis("ui_left", "ui_right"), Input.get_axis("ui_down", "ui_up"))
	move.x += float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A))
	move.y += float(Input.is_physical_key_pressed(KEY_W)) - float(Input.is_physical_key_pressed(KEY_S))
	var spin := float(Input.is_physical_key_pressed(KEY_Q)) - float(Input.is_physical_key_pressed(KEY_E))
	if move != Vector2.ZERO or spin != 0.0:
		turn += spin * 60.0 * delta
		var step := move.limit_length() * delta * away * 0.7
		focus += Basis(Vector3.UP, deg_to_rad(turn)) * Vector3(step.x, 0, -step.y)
		_limit()
		aim()


func _limit() -> void:
	focus.x = clampf(focus.x, -85, 95)
	focus.z = clampf(focus.z, -95, 45)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and event.button_mask & MOUSE_BUTTON_MASK_RIGHT:
		turn -= event.relative.x * 0.25
		tilt = clampf(tilt + event.relative.y * 0.2, 4, 85)
	elif event is InputEventMouseMotion and event.button_mask & (MOUSE_BUTTON_MASK_LEFT | MOUSE_BUTTON_MASK_MIDDLE):
		focus += Basis(Vector3.UP, deg_to_rad(turn)) * Vector3(-event.relative.x, 0, -event.relative.y) * away * 0.0011
		_limit()
	elif event is InputEventMouseButton and event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP, MOUSE_BUTTON_WHEEL_DOWN]:
		away = clampf(away * (0.88 if event.button_index == MOUSE_BUTTON_WHEEL_UP else 1.14), 7, 190)
	else:
		return
	aim()
