shader_type spatial;
// Pele: a textura traz o rosto; as mãos e o pescoço usam um ponto liso dela, com a sombra das dobras nos vértices.
render_mode cull_back, diffuse_lambert_wrap;

uniform sampler2D face : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform float lift = 0.64; // A luz do jogo é forte para tons claros.
// 1 é criança, sem barba por fazer, e 2 é idoso, com sobrancelhas e raízes brancas.
uniform int stage = 0;
uniform vec3 bare : source_color = vec3(0.6, 0.45, 0.35);

void fragment() {
	vec4 c = texture(face, UV);
	vec3 color = c.rgb;
	if (stage == 1) {
		color = mix(color, bare, smoothstep(0.98, 0.8, c.a) * smoothstep(0.42, 0.55, c.a) * 0.9);
	} else if (stage == 2) {
		float gray = dot(color, vec3(0.33));
		color = mix(color, vec3(0.36, 0.34, 0.32) + gray * 0.3, smoothstep(0.98, 0.5, c.a) * 0.75);
	}
	ALBEDO = color * COLOR.rgb * COLOR.rgb * lift;
	ROUGHNESS = 0.52;
	SPECULAR = 0.35;
}
