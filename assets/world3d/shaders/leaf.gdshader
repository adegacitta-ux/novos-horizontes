shader_type spatial;
// Folhagem recortada, que balança com o vento e deixa passar um pouco de luz.
render_mode cull_disabled, depth_prepass_alpha, diffuse_lambert_wrap;

uniform sampler2D albedo : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec3 tint = vec3(1.0);
uniform float cut = 0.42;
uniform float wind = 0.05;
// Capim: some aos poucos até esta distância; 0 desliga.
uniform float fade = 0.0;
// Capim: 1 usa a altura da textura para firmar o pé no chão.
uniform float rooted = 0.0;
// Só o capim amarela com a estação; as árvores trocam de modelo.
uniform float autumn = 0.0;
uniform float snow = 0.0;
uniform float wet = 0.0;
// Quem o jogador acompanha: as copas entre a câmera e essa pessoa ficam vazadas. w é o raio da abertura, 0 desliga.
uniform vec4 focus = vec4(0.0);

// O que está em uma célula que ninguém viu não aparece, e surge pontilhado quando a neblina recua. Vermelho: quanto ela aparece.
uniform sampler2D seen : filter_nearest, repeat_disable, hint_default_white;
uniform float cell_size = 1.75;

varying flat float known;
varying vec3 place;
varying float up;

void vertex() {
	ivec2 last = textureSize(seen, 0) - 1;
	known = texelFetch(seen, clamp(ivec2(round(MODEL_MATRIX[3].xz / cell_size)), ivec2(0), last), 0).r;
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float gust = sin(TIME * 1.3 + world.x * 0.35 + world.z * 0.22) + 0.5 * sin(TIME * 3.1 + world.x * 1.9 + world.y);
	float free = mix(clamp(VERTEX.y * 0.12, 0.0, 1.0), 1.0 - UV.y, rooted);
	VERTEX.x += gust * wind * free;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	up = NORMAL.y;
	if (fade > 0.0) {
		float away = distance(CAMERA_POSITION_WORLD, (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz);
		VERTEX *= 1.0 - smoothstep(fade * 0.7, fade, away);
	}
}

void fragment() {
	if (known < 0.99 && known <= fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
		discard;
	}
	vec4 c = texture(albedo, UV);
	vec3 color = c.rgb * COLOR.rgb * 1.6 * tint * mix(vec3(1.0), vec3(1.15, 0.93, 0.68), autumn * rooted) * mix(1.0, 0.72, wet * rooted);
	ALBEDO = mix(color, vec3(0.52, 0.56, 0.62), snow * 0.85 * smoothstep(0.4, 0.85, up + (c.g - 0.3) * 1.6));
	float near = distance(place, CAMERA_POSITION_WORLD);
	if (fade == 0.0 && near < 1.6 + 2.2 * fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
		discard;
	}
	if (focus.w > 0.0) {
		vec3 sight = focus.xyz - CAMERA_POSITION_WORLD;
		float far = length(sight);
		sight /= far;
		float along = dot(place - CAMERA_POSITION_WORLD, sight);
		float aside = length(place - CAMERA_POSITION_WORLD - sight * along);
		float open = smoothstep(focus.w, focus.w * 0.55, aside) * smoothstep(far - 0.6, far - 1.4, along);
		// Pontilhado fixo na tela, sem transparência de verdade.
		float dot_screen = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
		if (open * 0.86 > dot_screen) {
			discard;
		}
	}
	// De longe a textura afina; o corte acompanha para a copa não sumir.
	ALPHA = clamp((c.a - cut) / max(fwidth(c.a), 0.0001) + 0.5, 0.0, 1.0);
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	ROUGHNESS = 0.85;
	SPECULAR = 0.15;
	BACKLIGHT = ALBEDO * vec3(0.75, 0.75, 0.3) * (1.0 - snow);
}
