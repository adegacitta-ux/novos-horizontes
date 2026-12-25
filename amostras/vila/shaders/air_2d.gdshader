shader_type canvas_item;
// Ar da amostra A: névoa que cresce para o fundo, sombras de nuvens, sol quente e acabamento de cor.
uniform sampler2D screen : hint_screen_texture, filter_linear;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
// Centro da tela em (u, v) e metros por pixel.
uniform vec2 middle;
uniform float metres = 0.03;
uniform float full = 1.0;

void fragment() {
	vec2 pixel = (SCREEN_UV - 0.5) / SCREEN_PIXEL_SIZE;
	vec2 at = middle + vec2(pixel.x, -pixel.y * 2.0) * metres;
	vec3 c = texture(screen, SCREEN_UV).rgb;
	if (full > 0.5) {
		float cloud = smoothstep(0.52, 0.70, texture(noise, at / 210.0 + vec2(TIME * 0.003, 0.0)).r);
		c *= 1.0 - 0.28 * cloud;
		// Um pouco do claro escorre em volta do que brilha.
		vec3 halo = textureLod(screen, SCREEN_UV, 0.0).rgb;
		for (int i = 0; i < 8; i++) {
			vec2 way = vec2(cos(float(i) * 0.785), sin(float(i) * 0.785)) * SCREEN_PIXEL_SIZE * 7.0;
			halo = max(halo, texture(screen, SCREEN_UV + way).rgb * 0.8);
		}
		c += max(halo - 0.62, 0.0) * 0.16;
	}
	float gray = dot(c, vec3(0.3, 0.59, 0.11));
	c = mix(vec3(gray), c, 0.96);
	c = pow(c * vec3(1.44, 1.38, 1.27), vec3(0.88));
	c = mix(c, c * c * (3.0 - 2.0 * c), 0.28);
	float drift = texture(noise, at / 90.0 + vec2(TIME * 0.006, 0.0)).g;
	float haze = smoothstep(18.0, 130.0, at.y + (drift - 0.5) * 22.0);
	c = mix(c, vec3(0.80, 0.755, 0.63), haze * 0.80);
	vec2 edge = SCREEN_UV - 0.5;
	COLOR = vec4(c * (1.0 - dot(edge, edge) * 0.35), 1.0);
}
