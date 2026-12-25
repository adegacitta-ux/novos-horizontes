shader_type spatial;
// Gaivota: as asas batem em dois trechos, o de fora atrasado em relação ao de dentro.
render_mode cull_disabled, diffuse_lambert_wrap;

uniform float beat = 0.0;
// 0 plana; 1 bate as asas.
uniform float effort = 1.0;

void vertex() {
	float side = sign(VERTEX.x);
	float far = abs(VERTEX.x);
	float inner = max(min(far, 0.38) - 0.05, 0.0);
	float outer = max(far - 0.38, 0.0);
	float first = mix(0.18, sin(beat) * 0.62 + 0.12, effort);
	float second = mix(0.02, sin(beat - 0.9) * 0.85, effort);
	if (far > 0.05) {
		VERTEX.x = side * (0.05 + inner * cos(first) + outer * cos(first + second));
		VERTEX.y += inner * sin(first) + outer * sin(first + second);
		NORMAL = normalize(vec3(-side * sin(first), cos(first), 0.0));
	}
	VERTEX.y -= sin(beat) * 0.03 * effort;
}

void fragment() {
	ALBEDO = COLOR.rgb * 0.75;
	ROUGHNESS = 0.8;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
}
