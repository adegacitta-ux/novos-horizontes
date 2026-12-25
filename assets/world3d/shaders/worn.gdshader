shader_type spatial;
// Madeira, pano, pedra, pele e pelo: a cor vem nos vértices (raiz da cor, com o quanto ela varia em a), e a mancha, da textura.
render_mode cull_back, diffuse_burley;

uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
uniform sampler2D grain_n : hint_normal, repeat_enable, filter_linear_mipmap;
// Neve sobre o que olha para cima, e chuva, que escurece e dá brilho.
uniform float snow = 0.0;
uniform float wet = 0.0;
// Balanço das pernas dos bichos: ângulo e altura do quadril; 0 desliga.
uniform float stride = 0.0;
uniform float hip = 0.0;
uniform float glow = 0.0;
// As cores vêm da arte em 2D, feita para uma luz mais forte que a do jogo.
uniform float lift = 1.75;

varying float up;

void vertex() {
	if (hip > 0.0 && VERTEX.y < hip) {
		// Patas em diagonal andam juntas.
		float side = sign(VERTEX.x) * sign(VERTEX.z);
		VERTEX.z += stride * side * (hip - VERTEX.y);
	}
	up = (MODEL_MATRIX * vec4(NORMAL, 0.0)).y / length(MODEL_MATRIX[1].xyz);
}

void fragment() {
	vec2 mark = texture(grain, UV).rg;
	float vary = COLOR.a;
	float tone = mix(1.0 - vary * 0.8, 1.0 + vary * 0.75, smoothstep(0.18, 0.82, mark.r)) * mix(1.0 - vary * 0.3, 1.0 + vary * 0.3, mark.g);
	vec3 color = COLOR.rgb * COLOR.rgb * tone * lift;
	color *= mix(1.0, 0.72, wet);
	// Aspereza abaixo de 0.06 marca o que fica debaixo de um telhado.
	float sheltered = step(UV2.x, 0.06);
	float rough = UV2.x * mix(1.0, 20.0, sheltered);
	float cover = snow * (1.0 - sheltered) * smoothstep(0.55, 0.8, up + (mark.r - 0.5) * 0.35);
	ALBEDO = mix(color, vec3(0.55, 0.59, 0.66), cover);
	NORMAL_MAP = texture(grain_n, UV).rgb;
	NORMAL_MAP_DEPTH = UV2.y * 1.3 * (1.0 - cover);
	ROUGHNESS = mix(rough, rough * 0.6, wet);
	SPECULAR = 0.25;
	EMISSION = color * glow;
}
