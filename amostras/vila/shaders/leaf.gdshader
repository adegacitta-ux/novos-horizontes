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

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float gust = sin(TIME * 1.3 + world.x * 0.35 + world.z * 0.22) + 0.5 * sin(TIME * 3.1 + world.x * 1.9 + world.y);
	float free = mix(clamp(VERTEX.y * 0.12, 0.0, 1.0), 1.0 - UV.y, rooted);
	VERTEX.x += gust * wind * free;
	if (fade > 0.0) {
		float away = distance(CAMERA_POSITION_WORLD, (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz);
		VERTEX *= 1.0 - smoothstep(fade * 0.7, fade, away);
	}
}

void fragment() {
	vec4 c = texture(albedo, UV);
	ALBEDO = c.rgb * COLOR.rgb * 1.6 * tint;
	// De longe a textura afina; o corte acompanha para a copa não sumir.
	ALPHA = clamp((c.a - cut) / max(fwidth(c.a), 0.0001) + 0.5, 0.0, 1.0);
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	ROUGHNESS = 0.85;
	SPECULAR = 0.15;
	BACKLIGHT = ALBEDO * vec3(0.75, 0.75, 0.3);
}
