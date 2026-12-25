shader_type spatial;
// Labaredas: um cartão que gira só em torno da vertical, com línguas de fogo que sobem. O tom de COLOR.r separa um fogo do outro.
render_mode unshaded, depth_draw_never, shadows_disabled, blend_add;

uniform sampler2D noise : repeat_enable, filter_linear_mipmap;

void vertex() {
	vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), 1.0);
	vec3 right = normalize(vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z));
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(right * size.x, 0.0), vec4(0.0, size.y, 0.0, 0.0), vec4(cross(right, vec3(0.0, 1.0, 0.0)), 0.0), MODEL_MATRIX[3]);
}

void fragment() {
	float up = 1.0 - UV.y;
	float shift = COLOR.r * 7.0;
	float sway = (texture(noise, vec2(shift, up * 0.18 - TIME * 0.32)).r - 0.5) * up * 0.9;
	float across = (UV.x - 0.5) * 2.0 + sway;
	float tongue = texture(noise, vec2(across * 0.16 + shift, up * 0.22 - TIME * 0.55)).r * 0.6 + texture(noise, vec2(across * 0.42 + shift, up * 0.5 - TIME * 0.95)).g * 0.4;
	float heat = 1.12 - abs(across) * (1.05 + up * 1.3) - up * 1.0 + (tongue - 0.5) * 1.7 * (0.3 + up);
	heat *= smoothstep(0.0, 0.1, up);
	float body = smoothstep(0.02, 0.4, heat);
	ALBEDO = mix(vec3(0.85, 0.13, 0.01), vec3(1.0, 0.50, 0.10), smoothstep(0.1, 0.55, heat)) + vec3(0.35, 0.42, 0.30) * smoothstep(0.55, 1.0, heat);
	ALPHA = body * COLOR.a;
}
