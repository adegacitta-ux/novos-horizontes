shader_type spatial;
#include "res://shaders/ground_paint.gdshaderinc"

uniform sampler2D height : repeat_disable, filter_linear;
uniform sampler2D grass_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D dirt_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D soil_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;

varying vec2 at;

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	at = vec2(world.x, -world.z);
	vec2 place = mask_place(at);
	float cell = 1.0 / float(textureSize(height, 0).x);
	VERTEX.y = texture(height, place).r;
	NORMAL = normalize(vec3(texture(height, place - vec2(cell, 0.0)).r - texture(height, place + vec2(cell, 0.0)).r, 2.0 * cell * size,
			texture(height, place + vec2(0.0, cell)).r - texture(height, place - vec2(0.0, cell)).r));
	TANGENT = vec3(1.0, 0.0, 0.0);
	BINORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	vec4 w;
	ALBEDO = paint(at, w);
	float bare = max(w.x, w.w);
	vec3 n = mix(texture(grass_n, at / 4.5).rgb, texture(dirt_n, at / 3.4).rgb, bare);
	NORMAL_MAP = mix(n, texture(soil_n, at.yx / 3.1).rgb, w.z * (1.0 - bare));
	NORMAL_MAP_DEPTH = 0.9;
	ROUGHNESS = mix(1.0, 0.6, w.w);
	SPECULAR = 0.2;
}
