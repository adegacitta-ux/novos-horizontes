shader_type canvas_item;
// Chuva ou neve sobre a tela, em três camadas de profundidade.

uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform bool is_snow = false;
uniform vec2 screen = vec2(1280.0, 720.0);

float random(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float rain(vec2 p, float size, float speed) {
	p.x += p.y * 0.18;
	vec2 cell_size = vec2(26.0, 150.0) * size;
	float column = floor(p.x / cell_size.x);
	p.y -= TIME * speed * (0.85 + 0.3 * random(vec2(column, 3.0))) + random(vec2(column, 9.0)) * 900.0;
	vec2 cell = vec2(column, floor(p.y / cell_size.y));
	vec2 local = vec2(fract(p.x / cell_size.x), fract(p.y / cell_size.y));
	float x = 0.15 + 0.7 * random(cell);
	float streak = smoothstep(0.055, 0.0, abs(local.x - x));
	return streak * smoothstep(0.45, 0.62, local.y) * smoothstep(0.8, 0.76, local.y) * step(0.35, random(cell + 4.0));
}

float snowfall(vec2 p, float size, float speed) {
	p.x += sin(TIME * 0.7 + p.y * 0.012) * 16.0;
	p.y -= TIME * speed;
	vec2 cell = floor(p / (54.0 * size));
	vec2 local = fract(p / (54.0 * size)) - 0.5;
	vec2 at = (vec2(random(cell), random(cell + 7.0)) - 0.5) * 0.7;
	return smoothstep(0.075, 0.03, length(local - at)) * step(0.3, random(cell + 2.0));
}

void fragment() {
	vec2 p = UV * screen;
	float amount = is_snow
			? snowfall(p, 1.3, 85.0) + 0.75 * snowfall(p + 31.0, 0.85, 60.0) + 0.5 * snowfall(p + 77.0, 0.55, 42.0)
			: 0.55 * rain(p, 1.2, 1150.0) + 0.4 * rain(p + 37.0, 0.8, 950.0) + 0.28 * rain(p + 91.0, 0.55, 780.0);
	vec3 tint = is_snow ? vec3(1.0) : vec3(0.78, 0.88, 0.97);
	COLOR = vec4(tint, min(amount, 1.0) * strength);
}
