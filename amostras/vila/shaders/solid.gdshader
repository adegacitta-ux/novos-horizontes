shader_type spatial;
// Paredes, telhados, madeira, pedra e pano: textura vezes o tom de cada peça.
render_mode cull_disabled;

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 tint = vec3(1.0);
uniform float depth = 1.0;
uniform float rough = 0.95;
uniform vec3 light : source_color = vec3(0.0);
uniform float sway = 0.0;

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.xz += sway * UV.y * vec2(sin(TIME * 1.7 + world.x * 1.3), cos(TIME * 1.3 + world.z)) * 0.06;
}

void fragment() {
	ALBEDO = texture(albedo, UV).rgb * COLOR.rgb * 1.6 * tint;
	NORMAL_MAP = texture(relief, UV).rgb;
	NORMAL_MAP_DEPTH = depth;
	ROUGHNESS = rough;
	SPECULAR = 0.25;
	EMISSION = light;
}
