shader_type spatial;
// O chão da ilha: capim, terra, folhas, areia e rocha misturados pelo mapa, pelas trilhas e pela inclinação.
// cover e trails são os mesmos do mundo em 2D (assets/shaders/ground.gdshader).

uniform sampler2D cover : repeat_disable, filter_linear;
uniform sampler2D trails : repeat_disable, filter_linear, hint_default_black;
// Quanta mata (r) e quanta areia (g) há em volta de cada célula.
uniform sampler2D edges : repeat_disable, filter_linear, hint_default_black;
uniform sampler2D bend : repeat_enable, filter_linear;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D grass : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D dirt : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D litter : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D sand : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D rock : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D grass_n : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D sand_n : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D rock_n : hint_normal, repeat_enable, filter_linear_mipmap;
uniform vec2 map_size = vec2(40.0);
uniform float cell_size = 1.75;
uniform float autumn = 0.0;
uniform float snow = 0.0;
uniform float wet = 0.0;

varying vec3 place;
varying float up;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	up = NORMAL.y;
}

// Textura em duas escalas giradas, para a repetição não aparecer.
vec3 spread(sampler2D image, vec2 at, float scale) {
	vec2 turned = vec2(at.x * 0.8 - at.y * 0.6, at.x * 0.6 + at.y * 0.8);
	float pick = smoothstep(0.4, 0.6, texture(noise, at / 31.0).b);
	return mix(texture(image, at / scale).rgb, texture(image, turned / (scale * 1.37) + 0.3).rgb, pick);
}

void fragment() {
	vec2 at = place.xz;
	vec2 cell = at / cell_size;
	vec2 wave = vec2(texture(bend, cell * 0.045).r, texture(bend, cell * 0.045 + 0.37).r) - 0.5;
	vec2 ripple = vec2(texture(bend, cell * 0.16 + 0.11).r, texture(bend, cell * 0.16 + 0.63).r) - 0.5;
	vec4 land = texture(cover, (cell + wave * 0.9 + ripple * 0.35 + 0.5) / map_size);
	vec2 edge = texture(edges, (cell + wave * 0.9 + ripple * 0.35 + 0.5) / map_size).rg;
	// Manchas de um a dois passos, para uma borda entrar pela outra.
	float clump = texture(bend, cell * 0.27 + 0.71).r * 0.65 + texture(bend, cell * 0.55).r * 0.35;
	float fine = texture(noise, at / 4.0).r;
	float medium = texture(noise, at / 17.0).g;
	float broad = texture(noise, at / 90.0).r;

	vec3 bare = spread(sand, at, 3.6) * vec3(0.80, 0.75, 0.66) * mix(0.72, 0.92, medium);
	vec3 earth = spread(dirt, at, 2.8);
	vec3 green = spread(grass, at, 3.4) * mix(vec3(0.42, 0.51, 0.43), vec3(0.68, 0.72, 0.62), smoothstep(0.25, 0.75, broad * 0.5 + medium * 0.5));
	green = mix(green, green * vec3(1.12, 0.84, 0.64), autumn * 0.8);
	green = mix(green, earth * vec3(0.76, 0.66, 0.46), smoothstep(0.56, 0.78, medium * 0.65 + fine * 0.35) * 0.7);
	// Perto da praia o capim seca e rareia.
	green = mix(green, green * vec3(1.36, 1.2, 1.12), smoothstep(0.04, 0.34, edge.g + (clump - 0.5) * 0.3) * 0.75);
	float leafy = max(land.a, smoothstep(0.1, 0.5, edge.r + (clump - 0.5) * 0.55) * 0.55);
	green = mix(green, spread(litter, at, 2.6) * mix(vec3(0.95, 0.92, 0.75), vec3(1.1, 0.92, 0.7), autumn), smoothstep(0.2, 0.7, leafy + (fine - 0.5) * 0.5) * 0.75);

	float beach = smoothstep(0.03, 0.2, edge.g);
	float grassy = smoothstep(0.34, 0.62, land.g + (fine - 0.5) * 0.55 + (clump - 0.5) * beach * 1.5);
	vec3 color = mix(bare, green, grassy);
	vec3 n = mix(texture(sand_n, at / 3.6).rgb, texture(grass_n, at / 3.4).rgb, grassy);
	float rough = 0.98;

	// Pedra onde é íngreme e no alto das rochas.
	float stony = clamp(smoothstep(0.55, 0.95, land.b + (fine - 0.5) * 0.5) + smoothstep(0.86, 0.72, up + (medium - 0.5) * 0.1), 0.0, 1.0);
	vec2 wall = mix(at, vec2(at.x + at.y, place.y * 1.6), smoothstep(0.75, 0.5, up));
	vec3 stone = texture(rock, wall / 3.2).rgb * mix(0.50, 0.78, medium);
	stone = mix(stone, green * 0.8, smoothstep(0.86, 0.97, up) * smoothstep(0.45, 0.7, fine) * 0.7);
	color = mix(color, stone, stony);
	n = mix(n, texture(rock_n, wall / 3.2).rgb, stony);

	// Trilhas de terra batida; as calçadas ganham pedras.
	vec3 path = texture(trails, (cell + 0.5) / map_size + (vec2(fine, medium) - 0.5) * 0.012).rgb;
	vec3 wild = color;
	float walked = smoothstep(0.18, 0.62, path.r + (fine - 0.5) * 0.35);
	color = mix(color, earth * vec3(0.92, 0.88, 0.80) * mix(0.62, 0.86, smoothstep(0.4, 1.0, path.r)), walked * 0.92);
	float paved = smoothstep(0.35, 0.55, path.g + (fine - 0.5) * 0.2);
	// Com muita gente, lajes largas e claras de tão gastas; com pouca, pedra miúda e mato entre elas.
	float busy = step(0.5, path.b + (medium - 0.5) * 0.12);
	float quiet = 1.0 - smoothstep(0.14, 0.32, path.b + (medium - 0.5) * 0.12);
	float slab_size = busy > 0.5 ? 2.1 : 1.5;
	vec3 slab = texture(rock, at / slab_size).rgb * mix(vec3(0.66, 0.62, 0.56), vec3(0.76, 0.72, 0.65), busy) * mix(0.85, 1.1, fine);
	slab = mix(slab, wild * 0.9, quiet * smoothstep(0.38, 0.6, fine) * 0.85);
	color = mix(color, slab, paved);
	n = mix(n, texture(rock_n, at / slab_size).rgb, paved);

	// Areia molhada junto do mar.
	float damp = smoothstep(0.42, 0.05, place.y + (medium - 0.5) * 0.25);
	color *= mix(1.0, mix(0.52, 0.76, grassy), damp) * mix(1.0, 0.74, wet);
	rough = mix(rough, 0.42, damp);
	rough = mix(rough, 0.6, wet);
	color = mix(color, vec3(0.10, 0.17, 0.16), smoothstep(-0.05, -1.4, place.y));

	// Junta-se em manchas, que crescem até cobrir tudo, e derrete do mesmo jeito.
	float gathered = smoothstep(1.0 - snow, 1.35 - snow, medium * 0.6 + fine * 0.4 + 0.25) * min(snow * 8.0, 1.0);
	gathered = mix(gathered, 1.0, smoothstep(0.75, 1.0, snow));
	float cover_snow = gathered * smoothstep(0.62, 0.86, up + (medium - 0.5) * 0.3 - walked * 0.16) * smoothstep(0.02, 0.16, place.y);
	color = mix(color, vec3(0.55, 0.59, 0.66) * mix(0.9, 1.05, fine), cover_snow * 0.96);
	ALBEDO = color;
	NORMAL_MAP = n;
	NORMAL_MAP_DEPTH = mix(0.9, 0.25, cover_snow);
	ROUGHNESS = mix(rough, 0.9, cover_snow);
	SPECULAR = 0.2;
}
