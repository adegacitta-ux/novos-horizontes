shader_type canvas_item;
// Reflexo de um desenho na água: de cabeça para baixo, tremido e mais fraco longe da linha d'água.

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float strength = 0.5;

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	float wave = texture(noise, vec2(UV.x * 0.25 + TIME * 0.012, UV.y * 1.5 - TIME * 0.055)).r - 0.5;
	uv.x += wave * (0.02 + 0.13 * UV.y);
	uv.y += wave * 0.05 * UV.y;
	vec4 mirrored = texture(TEXTURE, clamp(uv, vec2(0.0), vec2(1.0)));
	COLOR = vec4(mirrored.rgb * vec3(0.55, 0.62, 0.72), mirrored.a * strength * (1.0 - smoothstep(0.1, 0.95, UV.y)) * (0.75 + wave));
}
