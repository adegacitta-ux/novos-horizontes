shader_type canvas_item;
// Céu e mar vistos da água. Sem mais nada, é o pôr do sol da tela de abertura; as cenas da história trocam as cores.
// As distâncias são medidas em alturas da tela.

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec2 size = vec2(1280.0, 720.0);
uniform float horizon = 0.6;
// Lugar do sol, em alturas da tela a partir do canto de cima.
uniform vec2 sun = vec2(0.9, 0.56);

uniform vec3 zenith = vec3(0.085, 0.095, 0.165);
uniform vec3 upper = vec3(0.36, 0.25, 0.29);
uniform vec3 lower = vec3(0.80, 0.42, 0.24);
uniform vec3 glow = vec3(1.0, 0.60, 0.26);
uniform vec3 sea = vec3(0.04, 0.06, 0.08);

uniform vec3 cloud_dark = vec3(0.21, 0.155, 0.205);
uniform vec3 cloud_lit = vec3(0.74, 0.40, 0.30);
uniform vec3 haze = vec3(0.70, 0.43, 0.30);
// Se o disco do sol aparece, quanto o céu está coberto e quanto as nuvens e a água andam.
uniform float disk = 1.0;
uniform float cover = 0.0;
uniform float haste = 1.0;

float n(vec2 p) {
	return texture(noise, p).r;
}

// Cor do céu a uma altura (0 no horizonte, 1 no alto) e a uma distância lateral do sol.
vec3 sky(float up, float aside) {
	vec3 color = mix(lower, upper, smoothstep(0.0, 0.42, up));
	color = mix(color, zenith, smoothstep(0.3, 1.0, up));
	float near = exp(-aside * aside * 2.2);
	color = mix(color * 0.82, color, near);
	return color + glow * 0.5 * near * exp(-up * 6.5);
}

void fragment() {
	float time = TIME * haste;
	vec2 p = UV * vec2(size.x / size.y, 1.0);
	float aside = p.x - sun.x;
	vec3 color;
	if (p.y < horizon) {
		float up = (horizon - p.y) / horizon;
		color = sky(up, aside);
		float distance_to_sun = length(p - sun);
		color += glow * (0.55 * exp(-distance_to_sun * 7.0) + 0.9 * exp(-distance_to_sun * 30.0));

		// Nuvens compridas, acesas por baixo perto do sol.
		vec2 q = vec2(p.x * 0.22 + time * 0.0012, up * up * 0.55 + up * 0.35);
		float body = n(q) * 0.6 + n(q * vec2(2.3, 2.7) + vec2(time * 0.0016, 0.4)) * 0.28 + n(q * 6.1) * 0.12;
		float cloud = smoothstep(0.48 - cover, 0.70 - cover, body) * smoothstep(0.02, 0.16, up) * smoothstep(1.15, 0.5, up);
		float below = n(q + vec2(0.0, -0.035)) * 0.6 + n((q + vec2(0.0, -0.035)) * vec2(2.3, 2.7) + vec2(time * 0.0016, 0.4)) * 0.28 + 0.06;
		float edge = clamp((body - below) * 5.0 + 0.45, 0.0, 1.0);
		vec3 dark = mix(cloud_dark, color * 0.72, 0.4);
		vec3 lit = mix(cloud_lit, glow * 1.05, exp(-distance_to_sun * 1.6));
		color = mix(color, mix(dark, lit, edge * mix(exp(-distance_to_sun * 0.9), 0.5, clamp(cover * 4.0, 0.0, 1.0))), cloud * 0.8);
		color += vec3(1.0, 0.86, 0.62) * smoothstep(0.034, 0.028, distance_to_sun) * (1.0 - cloud * 0.5) * disk;
	} else {
		float down = (p.y - horizon) / (1.0 - horizon);
		float depth = 1.0 / (down * 1.6 + 0.018);
		vec2 q = vec2((p.x - 0.9) * depth * 0.16, depth * 0.30);
		float wave = n(q * 0.55 + vec2(time * 0.006, time * 0.020)) + n(q * vec2(1.3, 1.7) - vec2(time * 0.011, time * -0.016));
		float ripple = n(q * vec2(3.1, 5.0) + vec2(time * 0.022, time * 0.05));
		float slope = (wave - 1.0) * 1.7 + (ripple - 0.5) * 0.9;
		// De longe a água espelha o céu baixo; de perto deixa ver o fundo escuro.
		float mirror = mix(0.85, 0.24, smoothstep(0.0, 0.75, down));
		vec3 reflected = sky(clamp(0.05 + down * 0.65 + slope * 0.35, 0.0, 1.0), aside * 0.9);
		color = mix(sea, reflected * 0.86, clamp(mirror + slope * 0.34, 0.05, 0.95));
		// Esteira de luz sob o sol, quebrada pelas ondas.
		float width = 0.035 + down * 0.22;
		float path = exp(-(aside * aside) / (width * width));
		float sparkle = smoothstep(0.02, 0.42, slope + 0.18 * (1.0 - down));
		color += glow * path * (0.10 + 1.0 * sparkle) * mix(1.0, 0.5, down);
		color += glow * 0.10 * sparkle * exp(-aside * aside * 3.0) * (1.0 - down);
	}

	// Névoa fina no horizonte.
	float mist = exp(-abs(p.y - horizon) * 42.0) * (0.45 + 0.5 * n(vec2(p.x * 0.3 - time * 0.004, 0.7)));
	color = mix(color, mix(haze, glow, exp(-aside * aside * 5.0) * 0.6), mist * 0.6);
	COLOR = vec4(color, 1.0);
}
