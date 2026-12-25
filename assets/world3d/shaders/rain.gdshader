shader_type spatial;
// Chuva e neve no espaço: cada gota cai sem parar dentro de uma caixa que acompanha a câmera, e reaparece em cima.
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;

uniform vec3 center;
uniform vec3 box = vec3(30.0, 14.0, 30.0);
uniform float clock = 0.0;
uniform float strength = 0.0;
uniform bool is_snow = false;
uniform vec3 color = vec3(0.7, 0.76, 0.82);

varying float seen;

void vertex() {
	// O lugar de cada gota na caixa vem na posição da cópia; o sorteio dela, na cor.
	vec3 seed = MODEL_MATRIX[3].xyz;
	float luck = COLOR.r;
	vec3 fall = is_snow ? vec3(0.7, -1.5 - luck * 0.8, 0.3) : vec3(2.2, -15.0 - luck * 4.0, 1.0);
	vec3 at = seed * box + fall * clock;
	if (is_snow) {
		at += vec3(sin(clock * 1.3 + luck * 40.0), 0.0, cos(clock * 1.1 + luck * 60.0)) * 0.35;
	}
	vec3 low = center - box * vec3(0.5, 0.15, 0.5);
	at = low + mod(at - low, box);
	vec3 sight = CAMERA_POSITION_WORLD - at;
	float far = length(sight);
	// De longe a gota não fica mais fina que um ponto da tela.
	float wide = is_snow ? max(0.022 + luck * 0.02, far * 0.0014) : max(0.006, far * 0.0007);
	vec3 along = is_snow ? INV_VIEW_MATRIX[1].xyz * wide : normalize(fall) * (0.30 + luck * 0.25);
	vec3 across = is_snow ? INV_VIEW_MATRIX[0].xyz * wide : normalize(cross(fall, sight)) * wide;
	at += across * VERTEX.x * 2.0 + along * VERTEX.y * 2.0;
	vec3 edge = abs(at - center) / (box * 0.5);
	seen = step(luck, strength) * (1.0 - smoothstep(0.7, 1.0, max(edge.x, edge.z))) * smoothstep(1.5, 4.0, far);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at, 1.0);
}

void fragment() {
	float away = is_snow ? length(UV - 0.5) * 2.0 : abs(UV.x - 0.5) * 2.0;
	ALBEDO = color;
	ALPHA = seen * (is_snow ? 0.9 * smoothstep(1.0, 0.4, away) : 0.34 * (1.0 - away) * smoothstep(0.0, 0.4, UV.y) * smoothstep(1.0, 0.7, UV.y));
}
