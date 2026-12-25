// Pintura do chão, igual nas duas amostras. at é (u, v) em metros.
uniform sampler2D mask : repeat_disable, filter_linear;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D grass : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D dirt : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D litter : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D soil : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec2 center = vec2(0.0, 60.0);
uniform float size = 400.0;

vec2 mask_place(vec2 at) {
	return (at - center) / size + 0.5;
}

// Textura em duas escalas giradas, para a repetição não aparecer.
vec3 spread(sampler2D image, vec2 at, float scale) {
	vec2 turned = vec2(at.x * 0.8 - at.y * 0.6, at.x * 0.6 + at.y * 0.8);
	float pick = smoothstep(0.4, 0.6, texture(noise, at / 37.0).b);
	return mix(texture(image, at / scale).rgb, texture(image, turned / (scale * 1.37) + 0.3).rgb, pick);
}

// weights: caminho, mata, lavoura, areia da margem.
vec3 paint(vec2 at, out vec4 weights) {
	float fine = texture(noise, at / 5.0).r;
	float medium = texture(noise, at / 23.0).g;
	float broad = texture(noise, at / 140.0).r;
	vec4 m = texture(mask, mask_place(at));
	float shore = (m.a - 0.5) * 32.0;

	vec3 color = spread(grass, at, 4.5) * mix(vec3(0.62, 0.68, 0.56), vec3(1.12, 1.0, 0.80), smoothstep(0.25, 0.75, broad * 0.5 + medium * 0.5));
	// Capim seco e falhas de terra no meio do verde.
	vec3 earth = spread(dirt, at, 3.4);
	color = mix(color, earth * vec3(0.78, 0.66, 0.46), smoothstep(0.56, 0.78, medium * 0.65 + fine * 0.35) * 0.75);
	weights.y = smoothstep(0.15, 0.6, m.g + (fine - 0.5) * 0.5);
	color = mix(color, spread(litter, at, 3.0) * vec3(0.95, 0.92, 0.75), weights.y * 0.75);
	weights.z = smoothstep(0.35, 0.6, m.b + (fine - 0.5) * 0.3);
	color = mix(color, texture(soil, at.yx / 3.1).rgb * 0.95, weights.z);
	weights.x = smoothstep(0.26, 0.56, m.r + (fine - 0.5) * 0.8 + (medium - 0.5) * 0.35);
	// O meio do caminho é mais claro e pisado.
	color = mix(color, earth * vec3(0.96, 0.93, 0.88) * mix(0.56, 0.88, smoothstep(0.5, 1.0, m.r)), weights.x);
	weights.w = 1.0 - smoothstep(0.3, 2.6, shore + (fine - 0.5) * 3.0);
	color = mix(color, earth * vec3(0.62, 0.56, 0.46), weights.w);
	return color;
}
