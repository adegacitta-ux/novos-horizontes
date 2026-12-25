extends Node2D
## Amostra A: a mesma vila no 2D isométrico do jogo, com desenhos prontos, sombras à parte, névoa e luz quente.

const SMOKE := {"house_large": Vector3(4.72, 0.3, 7.3), "house_medium": Vector3(1.9, 1.5, 6.4), "cabin": Vector3(3.25, 0, 5.7), "hall": Vector3(6.75, 1.0, 10.6)}

var village: Dictionary
var frames: Dictionary
var scale_px: float
var people: float
var atlas: Texture2D
var things := Node2D.new()
var tufts := Node2D.new()
var camera := Camera2D.new()
var air := ShaderMaterial.new()
var walkers: Array[Dictionary] = []


func setup(data: Dictionary, copies := 1) -> void:
	village = data
	var flat: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://data/village_2d.json"))
	frames = flat.frames
	scale_px = flat.scale
	people = flat.people
	atlas = load("res://sprites/atlas.png")
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_make_ground()
	add_child(tufts)
	_make_tufts()
	var shadows := CanvasGroup.new()
	shadows.self_modulate = Color(1, 1, 1, 0.56)
	add_child(shadows)
	things.y_sort_enabled = true
	add_child(things)
	var shadow_sheet: Texture2D = load("res://sprites/shadows.png")
	for item: Array in flat.items:
		for copy in copies:
			var shift := Vector2(copy % 5 - 2 if copies > 1 else 0, copy / 5) * Vector2(110, 90)
			var place := Vector2(item[1] + shift.x, item[2] + shift.y)
			var frame: Dictionary = frames[item[0]]
			var size: float = item[3] / (people if item[0].begins_with("person") else 1.0)
			var body := _sprite(atlas, frame.body, place, size)
			body.modulate = Color(item[4], item[4], item[4])
			things.add_child(body)
			if frame.has("shadow"):
				shadows.add_child(_sprite(shadow_sheet, frame.shadow, place, size))
			var parts: PackedStringArray = item[0].split("@")
			if SMOKE.has(parts[0]) and copy == 0 and int(item[1] * 7.0) % 3 != 0:
				var top: Vector3 = SMOKE[parts[0]]
				var spot := Vector2(top.x, top.y).rotated(deg_to_rad(float(parts[1]))) + place
				_add_smoke(at(spot) - Vector2(0, top.z * scale_px * 0.866))
	_make_walkers()
	var layer := CanvasLayer.new()
	add_child(layer)
	var cover := ColorRect.new()
	cover.set_anchors_preset(Control.PRESET_FULL_RECT)
	cover.mouse_filter = Control.MOUSE_FILTER_IGNORE
	air.shader = load("res://shaders/air_2d.gdshader")
	air.set_shader_parameter("noise", load("res://textures/noise.png"))
	cover.material = air
	layer.add_child(cover)
	add_child(camera)
	camera.make_current()
	look_at_place(Vector2(0, 8), get_viewport().get_visible_rect().size.x / (76.0 * scale_px))


## Do mapa, em metros, para a tela isométrica.
func at(place: Vector2) -> Vector2:
	return Vector2(place.x, -place.y * 0.5) * scale_px


func look_at_place(place: Vector2, zoom: float) -> void:
	camera.position = at(place)
	camera.zoom = Vector2.ONE * zoom
	_air_follow()


func set_quality(level: int) -> void:
	air.set_shader_parameter("full", 1.0 if level > 0 else 0.0)
	tufts.visible = level > 0


func _sprite(sheet: Texture2D, frame: Array, place: Vector2, size: float) -> Sprite2D:
	var sprite := Sprite2D.new()
	sprite.texture = sheet
	sprite.centered = false
	sprite.region_enabled = true
	sprite.region_rect = Rect2(frame[0], frame[1], frame[2], frame[3])
	sprite.offset = Vector2(frame[4], frame[5])
	sprite.scale = Vector2.ONE * size
	sprite.position = at(place)
	return sprite


func _make_ground() -> void:
	var material := ShaderMaterial.new()
	material.shader = load("res://shaders/ground_2d.gdshader")
	material.set_shader_parameter("mask", load("res://data/mask.png"))
	for name in ["noise", "grass", "dirt", "litter", "soil"]:
		material.set_shader_parameter(name, load("res://textures/%s.png" % name))
	material.set_shader_parameter("waves", load("res://textures/water_n.png"))
	material.set_shader_parameter("scale", scale_px)
	var ground := Polygon2D.new()
	ground.polygon = PackedVector2Array([at(Vector2(-200, -140)), at(Vector2(200, -140)), at(Vector2(200, 260)), at(Vector2(-200, 260))])
	ground.material = material
	add_child(ground)


func _make_tufts() -> void:
	var rows := FileAccess.get_file_as_bytes("res://data/tufts.bin").to_float32_array()
	var names := ["grass_a@0", "grass_b@0", "flowers@0", "crop@0"]
	var quads: Array[ArrayMesh] = []
	for name: String in names:
		var f: Array = frames[name].body
		var sheet := atlas.get_size()
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = PackedVector2Array([Vector2(f[4], f[5]), Vector2(f[4] + f[2], f[5]), Vector2(f[4] + f[2], f[5] + f[3]), Vector2(f[4], f[5] + f[3])])
		arrays[Mesh.ARRAY_TEX_UV] = PackedVector2Array([Vector2(f[0], f[1]) / sheet, Vector2(f[0] + f[2], f[1]) / sheet, Vector2(f[0] + f[2], f[1] + f[3]) / sheet, Vector2(f[0], f[1] + f[3]) / sheet])
		arrays[Mesh.ARRAY_INDEX] = PackedInt32Array([0, 1, 2, 0, 2, 3])
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		quads.append(mesh)
	var start := 0
	for block: Array in village.tufts:
		var count := int(block[3])
		var multi := MultiMesh.new()
		multi.transform_format = MultiMesh.TRANSFORM_2D
		multi.use_colors = true
		multi.mesh = quads[int(block[2])]
		multi.instance_count = count
		var buffer := PackedFloat32Array()
		buffer.resize(count * 12)
		for n in count:
			var i := start + n * 5
			var place := at(Vector2(rows[i], rows[i + 1]))
			var size := rows[i + 3]
			var tone := 0.8 + 0.4 * fposmod(rows[i + 2] * 7.31, 1.0)
			var o := n * 12
			buffer[o] = size if rows[i + 2] > PI else -size
			buffer[o + 3] = place.x
			buffer[o + 5] = size
			buffer[o + 7] = place.y
			buffer[o + 8] = tone
			buffer[o + 9] = tone
			buffer[o + 10] = tone
			buffer[o + 11] = 1.0
		multi.buffer = buffer
		start += count * 5
		var node := MultiMeshInstance2D.new()
		node.multimesh = multi
		node.texture = atlas
		tufts.add_child(node)


func _add_smoke(place: Vector2) -> void:
	var smoke := CPUParticles2D.new()
	smoke.amount = 22
	smoke.lifetime = 7.0
	smoke.preprocess = 7.0
	smoke.direction = Vector2(0.4, -1)
	smoke.spread = 8
	smoke.gravity = Vector2(4, -1)
	smoke.initial_velocity_min = 24
	smoke.initial_velocity_max = 36
	var grow := Curve.new()
	grow.add_point(Vector2(0, 0.18))
	grow.add_point(Vector2(1, 1))
	smoke.scale_amount_curve = grow
	smoke.scale_amount_min = 1.1
	smoke.scale_amount_max = 1.7
	var fade := Gradient.new()
	fade.colors = [Color(0.8, 0.76, 0.7, 0.0), Color(0.8, 0.76, 0.7, 0.32), Color(0.85, 0.8, 0.72, 0.0)]
	fade.offsets = [0.0, 0.12, 1.0]
	smoke.color_ramp = fade
	var soft := GradientTexture2D.new()
	soft.fill = GradientTexture2D.FILL_RADIAL
	soft.fill_from = Vector2(0.5, 0.5)
	soft.fill_to = Vector2(0.5, 0.0)
	soft.gradient = Gradient.new()
	soft.gradient.colors = [Color.WHITE, Color(1, 1, 1, 0)]
	smoke.texture = soft
	smoke.position = place
	smoke.z_index = 1
	add_child(smoke)


func _make_walkers() -> void:
	for entry: Dictionary in village.walkers:
		var path: Array = village.paths[entry.path]
		var sprite := _sprite(atlas, frames["person_%d_0@0" % entry.look].body, Vector2.ZERO, 1.0 / people)
		things.add_child(sprite)
		walkers.append({"node": sprite, "look": entry.look, "path": path, "at": entry.start * path.size(), "way": entry.way, "side": entry.side, "phase": entry.start * 9.0})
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
		walker.phase += delta * 4.2
		var degrees := posmod(roundi((rad_to_deg(ahead.angle()) + 90.0) / 45.0), 8) * 45
		var f: Array = frames["person_%d_%d@%d" % [walker.look, [1, 0, 2, 0][int(walker.phase) % 4], degrees]].body
		walker.node.region_rect = Rect2(f[0], f[1], f[2], f[3])
		walker.node.offset = Vector2(f[4], f[5])
		walker.node.position = at(a.lerp(b, walker.at - i) + ahead.orthogonal() * walker.side)


func _air_follow() -> void:
	air.set_shader_parameter("middle", Vector2(camera.position.x, -camera.position.y * 2.0) / scale_px)
	air.set_shader_parameter("metres", 1.0 / (camera.zoom.x * scale_px))


func _process(delta: float) -> void:
	_move_walkers(delta)
	var move := Vector2(Input.get_axis("ui_left", "ui_right"), Input.get_axis("ui_up", "ui_down"))
	move.x += float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A))
	move.y += float(Input.is_physical_key_pressed(KEY_S)) - float(Input.is_physical_key_pressed(KEY_W))
	if move != Vector2.ZERO:
		_go(camera.position + move.limit_length() * delta * 900.0 / camera.zoom.x)


func _go(place: Vector2) -> void:
	camera.position = Vector2(clampf(place.x, -50 * scale_px, 55 * scale_px), clampf(place.y, -45 * scale_px, 18 * scale_px))
	_air_follow()


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and event.button_mask & (MOUSE_BUTTON_MASK_LEFT | MOUSE_BUTTON_MASK_MIDDLE | MOUSE_BUTTON_MASK_RIGHT):
		_go(camera.position - event.relative / camera.zoom.x)
	elif event is InputEventMouseButton and event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP, MOUSE_BUTTON_WHEEL_DOWN]:
		camera.zoom = Vector2.ONE * clampf(camera.zoom.x * (1.14 if event.button_index == MOUSE_BUTTON_WHEEL_UP else 0.88), 0.3, 2.5)
		_air_follow()
