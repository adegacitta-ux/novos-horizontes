shader_type spatial;
// Pontos macios virados para a câmera: fumaça, fagulhas, lascas, vapor e vaga-lumes.
render_mode unshaded, depth_draw_never, shadows_disabled;

void vertex() {
	vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), 1.0);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size.x, INV_VIEW_MATRIX[1] * size.y, INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}

void fragment() {
	float away = length(UV - 0.5) * 2.0;
	ALBEDO = COLOR.rgb;
	ALPHA = COLOR.a * smoothstep(1.0, 0.25, away);
}
