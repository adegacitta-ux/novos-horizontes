shader_type spatial;
// Mechas de cabelo, barba e pele de bicho: fitas recortadas pelos fios da textura.
render_mode cull_disabled, depth_prepass_alpha, diffuse_lambert_wrap;

uniform sampler2D strands : repeat_disable, filter_linear_mipmap_anisotropic;
uniform float lift = 1.6;
// 1 é criança, sem barba, e 2 é idoso, de cabelo branco. A segunda posição diz o que é barba.
uniform int stage = 0;

void vertex() {
	if (stage == 1 && abs(UV2.x - 0.60) < 0.004) {
		VERTEX = vec3(0.0, 1.5, 0.0);
	}
}

void fragment() {
	vec4 c = texture(strands, UV);
	vec3 color = COLOR.rgb * COLOR.rgb;
	if (stage == 2) {
		color = mix(vec3(0.40, 0.385, 0.36), color, 0.15);
	}
	ALBEDO = color * mix(0.45, 1.5, c.r) * lift;
	ALPHA = clamp((c.a - 0.4) / max(fwidth(c.a), 0.0001) + 0.5, 0.0, 1.0);
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	ROUGHNESS = 0.5;
	SPECULAR = 0.3;
}
