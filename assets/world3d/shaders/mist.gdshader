shader_type spatial;
// A parte da ilha que ninguém viu: um manto de neblina deitado sobre o chão e o mar, que baixa e se desfaz na beira do que já se conhece.
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;

// Verde: quanto cada célula já aparece, suavizado com as vizinhas.
uniform sampler2D seen : repeat_disable, filter_linear, hint_default_white;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec2 map_size = vec2(40.0);
uniform float cell_size = 1.75;
uniform float beyond = 1.0;
// Na chegada, a neblina se abre em volta do barco. xy: lugar em células; z: raio, 0 desliga.
uniform vec3 opening = vec3(0.0);
uniform float thickness = 1.7;

varying vec2 cell;

float known_at(vec2 at) {
	float known = textureLod(seen, (at + 0.5) / map_size, 0.0).g;
	vec2 out_by = max(max(-at, at - map_size + 1.0), 0.0);
	known = mix(known, beyond, smoothstep(3.0, 15.0, length(out_by)));
	if (opening.z > 0.0) {
		known = max(known, smoothstep(opening.z, opening.z * 0.35, distance(at, opening.xy)));
	}
	return known;
}

float cloud_at(vec2 at) {
	float slow = TIME * 0.006;
	return textureLod(noise, at * 0.031 + vec2(slow, slow * 0.4), 1.0).r * 0.65 + textureLod(noise, at * 0.11 + vec2(-slow * 1.7, slow), 1.0).r * 0.35;
}

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cell = world.xz / cell_size;
	VERTEX.y += (1.0 - known_at(cell)) * thickness * (0.6 + 0.8 * cloud_at(cell)) + 0.04;
}

void fragment() {
	float known = known_at(cell);
	float cloud = cloud_at(cell);
	ALPHA = 1.0 - smoothstep(0.24, 0.9, known + (cloud - 0.5) * 0.55 * step(0.001, known));
	ALBEDO = mix(vec3(0.16, 0.20, 0.215), vec3(0.36, 0.41, 0.42), smoothstep(0.28, 0.72, cloud));
	ROUGHNESS = 1.0;
	NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
}
