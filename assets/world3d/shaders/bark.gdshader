shader_type spatial;

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap;
uniform float snow = 0.0;
uniform float wet = 0.0;

varying float up;

varying vec3 place;

void vertex() {
	up = NORMAL.y;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// Um tronco colado na câmera não tapa a cena.
	float dot_screen = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	if (distance(place, CAMERA_POSITION_WORLD) < 1.6 + dot_screen * 2.2) {
		discard;
	}
	float cover = snow * smoothstep(0.35, 0.7, up);
	ALBEDO = mix(texture(albedo, UV).rgb * COLOR.rgb * vec3(1.35, 1.16, 0.98) * mix(1.15, 0.75, wet), vec3(0.55, 0.59, 0.66), cover);
	NORMAL_MAP = texture(relief, UV).rgb;
	ROUGHNESS = mix(0.95, 0.6, wet);
	SPECULAR = 0.2;
}
