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
// Quanto a peça já sumiu, em pontos: 0 mostra tudo.
uniform float fade = 0.0;
// As cores vêm da arte em 2D, feita para uma luz mais forte que a do jogo.
uniform float lift = 1.75;
// Quem o jogador acompanha: o que fica entre a câmera e essa pessoa fica vazado. w é o raio da abertura, 0 desliga.
uniform vec4 focus = vec4(0.0);

// O que está em uma célula que ninguém viu não aparece, e surge pontilhado quando a neblina recua. Vermelho: quanto ela aparece.
uniform sampler2D seen : filter_nearest, repeat_disable, hint_default_white;
uniform float cell_size = 1.75;

varying flat float known;
varying float up;
varying vec3 place;

void vertex() {
	ivec2 last = textureSize(seen, 0) - 1;
	known = texelFetch(seen, clamp(ivec2(round(MODEL_MATRIX[3].xz / cell_size)), ivec2(0), last), 0).r;
	if (hip > 0.0 && VERTEX.y < hip) {
		// Patas em diagonal andam juntas.
		float side = sign(VERTEX.x) * sign(VERTEX.z);
		VERTEX.z += stride * side * (hip - VERTEX.y);
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	up = (MODEL_MATRIX * vec4(NORMAL, 0.0)).y / length(MODEL_MATRIX[1].xyz);
}

void fragment() {
	if (known < 0.99 && known <= fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
		discard;
	}
	if (fade > 0.0 && fade > fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
		discard;
	}
	if (focus.w > 0.0) {
		vec3 sight = focus.xyz - CAMERA_POSITION_WORLD;
		float far = length(sight);
		sight /= far;
		float along = dot(place - CAMERA_POSITION_WORLD, sight);
		float aside = length(place - CAMERA_POSITION_WORLD - sight * along);
		float open = smoothstep(focus.w, focus.w * 0.6, aside) * smoothstep(far - 0.5, far - 0.9, along);
		if (open * 0.8 > fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
			discard;
		}
	}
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
