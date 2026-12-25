shader_type spatial;
render_mode depth_draw_always, cull_disabled;

uniform sampler2D waves : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
// Altura do chão no mapa, de -4 a 0 metros; fora dele o mar é fundo.
uniform sampler2D depth : repeat_disable, filter_linear, hint_default_black;
uniform vec2 corner = vec2(0.0);
uniform vec2 extent = vec2(70.0);
uniform float storm = 0.0;
uniform vec3 sky : source_color = vec3(0.55, 0.65, 0.72);

varying vec3 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 at = place.xz;
	vec2 uv = (at - corner) / extent;
	float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
	float deep = mix(4.0, (1.0 - texture(depth, uv).r) * 4.0, inside);
	// A lagoa é mansa: sem espuma nem ondas largas.
	float calm = texture(depth, uv).g * inside;
	float speed = (1.0 + storm) * (1.0 - calm * 0.5);
	vec3 a = texture(waves, at / 11.0 + vec2(TIME * 0.014, TIME * 0.008) * speed).rgb;
	vec3 b = texture(waves, at.yx / 5.5 - vec2(TIME * 0.015, -TIME * 0.018) * speed).rgb;
	vec3 c = texture(waves, at / 47.0 + vec2(-TIME * 0.004, TIME * 0.006)).rgb;
	NORMAL_MAP = (a + b + c) / 3.0;
	float shallow = smoothstep(0.0, 0.5, deep);
	NORMAL_MAP_DEPTH = mix(0.25, 0.75 + storm * 0.5, shallow) * (1.0 - calm * 0.5);
	vec3 color = mix(vec3(0.20, 0.30, 0.25), vec3(0.075, 0.18, 0.185), smoothstep(0.1, 1.3, deep));
	color = mix(color, vec3(0.035, 0.11, 0.145), smoothstep(1.0, 3.6, deep));
	color = mix(color, vec3(dot(color, vec3(0.33))) * vec3(0.9, 1.0, 1.05), storm * 0.5);

	// Espuma que vai e vem na beira da praia.
	float ripple = texture(noise, at / 9.0 + TIME * 0.01).r;
	float surge = sin(TIME * 0.7 + texture(noise, at / 60.0).g * 9.0) * 0.5 + 0.5;
	float line = 0.05 + surge * 0.11;
	float foam = smoothstep(0.05, 0.0, abs(deep - line) - ripple * 0.035) * smoothstep(0.32, 0.6, ripple + 0.12);
	foam = max(foam, smoothstep(0.03, 0.0, deep) * 0.6);
	foam = max(foam, smoothstep(0.045, 0.0, abs(deep - 0.34 - surge * 0.16)) * smoothstep(0.52, 0.74, ripple) * 0.55);
	foam *= 1.0 - calm;
	color = mix(color, color * vec3(0.9, 0.92, 0.72), calm);
	color = mix(color, vec3(0.66, 0.70, 0.70), foam);
	// Reflexo simples do céu, mais forte rente à água.
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0);
	ALBEDO = mix(color, sky, rim * 0.45 * (1.0 - foam));
	ROUGHNESS = mix(0.14, 0.7, foam);
	SPECULAR = 0.55;
	ALPHA = max(mix(0.12, 0.97, smoothstep(0.0, 1.1, deep)), foam * 0.9);
}
