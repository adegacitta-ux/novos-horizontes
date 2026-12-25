shader_type spatial;
render_mode depth_draw_always;

uniform sampler2D waves : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D mask : repeat_disable, filter_linear;
uniform vec2 center = vec2(0.0, 60.0);
uniform float size = 400.0;

varying vec2 at;

void vertex() {
	at = vec2(VERTEX.x, -VERTEX.z);
}

void fragment() {
	float deep = clamp((0.5 - texture(mask, (at - center) / size + 0.5).a) * 32.0 / 9.0, 0.0, 1.0);
	vec3 a = texture(waves, at / 13.0 + vec2(TIME * 0.012, TIME * 0.006)).rgb;
	vec3 b = texture(waves, at.yx / 7.0 - vec2(TIME * 0.010, -TIME * 0.013)).rgb;
	NORMAL_MAP = (a + b) * 0.5;
	NORMAL_MAP_DEPTH = 0.32;
	ALBEDO = mix(vec3(0.13, 0.14, 0.085), vec3(0.028, 0.055, 0.052), deep);
	ROUGHNESS = 0.12;
	SPECULAR = 0.6;
	ALPHA = mix(0.35, 0.96, smoothstep(0.0, 0.35, deep));
}
