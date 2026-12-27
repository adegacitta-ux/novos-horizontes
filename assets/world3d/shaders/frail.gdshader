shader_type spatial;
// Folha fina, asa e bicho pequeno: a cor vem nos vértices, como em worn.gdshader, e a peça se vê dos dois lados.
render_mode cull_disabled, diffuse_lambert_wrap;

uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
// Quanto o vento balança a planta, em metros por metro de altura; 0 nos bichos.
uniform float wind = 0.0;
uniform float autumn = 0.0;
uniform float snow = 0.0;
uniform float wet = 0.0;
uniform float lift = 1.75;

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float gust = sin(TIME * 1.3 + world.x * 0.35 + world.z * 0.22) + 0.5 * sin(TIME * 3.1 + world.x * 1.9);
	VERTEX.x += gust * wind * VERTEX.y * VERTEX.y;
	if (wind > 0.0) {
		// A luz da folha é a do chão em volta, como no capim.
		NORMAL = normalize(mix(NORMAL, vec3(0.0, 1.0, 0.0), 0.75));
	}
}

void fragment() {
	float mark = texture(grain, UV).r;
	vec3 color = COLOR.rgb * COLOR.rgb * mix(1.0 - COLOR.a * 0.6, 1.0 + COLOR.a * 0.6, mark) * lift;
	color *= mix(vec3(1.0), vec3(1.18, 0.94, 0.66), autumn) * mix(1.0, 0.78, wet);
	ALBEDO = mix(color, vec3(0.55, 0.59, 0.66), snow * 0.35);
	ROUGHNESS = 0.85;
	SPECULAR = 0.2;
	if (!FRONT_FACING && wind == 0.0) {
		NORMAL = -NORMAL;
	}
}
