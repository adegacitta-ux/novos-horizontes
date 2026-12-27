shader_type canvas_item;
// A parte da ilha que ninguém viu: neblina baixa e parada, que recua por onde alguém passa.

// Verde: quanto cada célula já aparece, suavizado com as vizinhas.
uniform sampler2D seen : filter_linear, repeat_disable, hint_default_white;
uniform sampler2D noise : filter_linear, repeat_enable;
uniform vec2 map_size = vec2(40.0);
uniform vec2 origin;
// O mar além do mapa: 0 coberto, 1 aberto.
uniform float beyond = 1.0;
// Na chegada, a neblina se abre em volta do barco. xy: lugar em células; z: raio, 0 desliga.
uniform vec3 opening = vec3(0.0);

varying vec2 pos;

void vertex() {
	pos = VERTEX;
}

void fragment() {
	vec2 d = pos - origin;
	vec2 cell = vec2(d.x / 64.0 + d.y / 32.0, d.y / 32.0 - d.x / 64.0);
	float known = texture(seen, (cell + 0.5) / map_size).g;
	vec2 out_by = max(max(-cell, cell - map_size + 1.0), 0.0);
	known = mix(known, beyond, smoothstep(3.0, 15.0, length(out_by)));
	if (opening.z > 0.0) {
		known = max(known, smoothstep(opening.z, opening.z * 0.35, distance(cell, opening.xy)));
	}

	float slow = TIME * 0.006;
	float wide = texture(noise, cell * 0.031 + vec2(slow, slow * 0.4)).r;
	float fine = texture(noise, cell * 0.11 + vec2(-slow * 1.7, slow)).r;
	float cloud = wide * 0.65 + fine * 0.35;
	float cover = 1.0 - smoothstep(0.24, 0.9, known + (cloud - 0.5) * 0.55 * step(0.001, known));
	vec3 color = mix(vec3(0.245, 0.285, 0.30), vec3(0.42, 0.465, 0.475), smoothstep(0.2, 0.82, cloud));
	COLOR = vec4(color, cover);
}
