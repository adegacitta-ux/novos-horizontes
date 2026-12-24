shader_type canvas_item;
// Pinta de preto o que as silhuetas do grupo cobriram, uma vez só, mesmo onde elas se cruzam.
render_mode unshaded;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;

void fragment() {
	COLOR = vec4(0.0, 0.0, 0.0, COLOR.a * textureLod(screen_texture, SCREEN_UV, 0.0).r);
}
