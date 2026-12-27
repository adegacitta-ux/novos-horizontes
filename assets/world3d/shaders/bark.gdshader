shader_type spatial;

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap;
uniform float snow = 0.0;
uniform float wet = 0.0;

// O que está em uma célula que ninguém viu não aparece, e surge pontilhado quando a neblina recua. Vermelho: quanto ela aparece.
uniform sampler2D seen : filter_nearest, repeat_disable, hint_default_white;
uniform float cell_size = 1.75;

varying flat float known;
varying float up;

varying vec3 place;

void vertex() {
	ivec2 last = textureSize(seen, 0) - 1;
	known = texelFetch(seen, clamp(ivec2(round(MODEL_MATRIX[3].xz / cell_size)), ivec2(0), last), 0).r;
	up = NORMAL.y;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	if (known < 0.99 && known <= fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))))) {
		discard;
	}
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
