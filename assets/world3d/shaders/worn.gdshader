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
// Pessoas: 1 é criança, sem barba, e 2 é idoso, de cabelo branco. A aspereza diz o que é cabelo e o que é barba.
uniform int stage = 0;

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
	float tone = mix(1.0 - vary * 1.35, 1.0 + vary * 1.05, smoothstep(0.18, 0.82, mark.r)) * mix(1.0 - vary * 0.3, 1.0 + vary * 0.3, mark.g);
	vec3 color = COLOR.rgb * COLOR.rgb * tone * lift;
	if (stage > 0 && abs(UV2.y - 0.7) < 0.004) {
		bool is_beard = abs(UV2.x - 0.60) < 0.004;
		if (stage == 1 && is_beard) {
			discard;
		}
		if (stage == 2 && (is_beard || abs(UV2.x - 0.55) < 0.004)) {
			color = mix(vec3(0.50, 0.48, 0.45), color, 0.18) * mix(0.8, 1.15, mark.g);
		}
	}
	color *= mix(1.0, 0.72, wet);
	float cover = snow * smoothstep(0.55, 0.8, up + (mark.r - 0.5) * 0.35);
	ALBEDO = mix(color, vec3(0.55, 0.59, 0.66), cover);
	NORMAL_MAP = texture(grain_n, UV).rgb;
	NORMAL_MAP_DEPTH = UV2.y * 1.3 * (1.0 - cover);
	ROUGHNESS = mix(UV2.x, UV2.x * 0.6, wet);
	SPECULAR = 0.25;
	EMISSION = color * glow;
}
