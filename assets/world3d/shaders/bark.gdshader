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
	ALBEDO = mix(texture(albedo, UV).rgb * COLOR.rgb * vec3(1.35, 1.16, 0.98) * mix(1.15, 0.75, wet), vec3(0.55, 0.59, 0.66), cover);
	NORMAL_MAP = texture(relief, UV).rgb;
	ROUGHNESS = mix(0.95, 0.6, wet);
	SPECULAR = 0.2;
}
