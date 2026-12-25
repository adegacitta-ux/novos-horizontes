shader_type spatial;

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap;
uniform float snow = 0.0;
uniform float wet = 0.0;

varying float up;

void vertex() {
	up = NORMAL.y;
}

void fragment() {
	float cover = snow * smoothstep(0.35, 0.7, up);
	ALBEDO = mix(texture(albedo, UV).rgb * COLOR.rgb * 1.6 * mix(1.15, 0.75, wet), vec3(0.80, 0.84, 0.90), cover);
	NORMAL_MAP = texture(relief, UV).rgb;
	ROUGHNESS = mix(0.95, 0.6, wet);
	SPECULAR = 0.2;
}
