shader_type canvas_item;
// O chão inteiro da amostra A, com o rio, em um desenho só.
#include "res://shaders/ground_paint.gdshaderinc"

uniform sampler2D waves : repeat_enable, filter_linear_mipmap;
uniform float scale = 40.0;

varying vec2 at;

void vertex() {
	at = vec2(VERTEX.x, -VERTEX.y * 2.0) / scale;
}

void fragment() {
	vec4 w;
	vec3 land = paint(at, w) * vec3(1.02, 0.95, 0.82) * 0.98;
	float shore = (texture(mask, mask_place(at)).a - 0.5) * 32.0;
	float deep = clamp(-shore / 9.0, 0.0, 1.0);
	vec2 a = texture(waves, at / 13.0 + vec2(TIME * 0.012, TIME * 0.006)).rg;
	vec2 b = texture(waves, at.yx / 7.0 - vec2(TIME * 0.010, -TIME * 0.013)).rg;
	vec2 slope = a + b - 1.0;
	vec3 water = mix(vec3(0.36, 0.36, 0.26), vec3(0.22, 0.29, 0.28), deep);
	// Brilho do céu e do sol nas ondas.
	water += vec3(0.30, 0.31, 0.28) * clamp(0.35 + slope.y * 1.6 + slope.x * 0.8, 0.0, 1.0) * mix(0.4, 1.0, deep);
	water += vec3(1.0, 0.85, 0.6) * smoothstep(0.42, 0.62, slope.y + slope.x * 0.6) * 0.5;
	water = mix(water, vec3(0.72, 0.70, 0.6), smoothstep(0.5, 0.0, abs(shore + 0.35 + 0.25 * sin(TIME * 0.8 + at.x * 0.5))) * 0.35);
	COLOR = vec4(mix(water, land, smoothstep(-0.15, 0.25, shore)), 1.0);
}
