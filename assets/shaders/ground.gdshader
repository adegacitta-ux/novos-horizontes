shader_type canvas_item;
// Pinta o terreno inteiro a partir de uma textura com um pixel por célula, com bordas naturais e água animada.

// r: terra firme; g: vegetação; b: rocha; a: floresta.
uniform sampler2D cover : filter_linear, repeat_disable;
uniform sampler2D noise : filter_linear, repeat_enable;
// Vermelho: chão batido pelos passos, 1 no meio da trilha e 0 na beira. Verde: a parte dela calçada com pedras.
uniform sampler2D trails : filter_linear, repeat_disable, hint_default_black;
// Quanta terra há em volta de cada ponto, de 0 a 1.
uniform sampler2D shore : filter_linear, repeat_disable;
// Quanta mata (r) e quanta areia (g) há em volta de cada célula.
uniform sampler2D edges : filter_linear, repeat_disable, hint_default_black;
uniform vec2 map_size = vec2(40.0);
// Centro da célula (0, 0).
uniform vec2 origin;
// De 0 a 1: folhas secas do outono e neve do inverno.
uniform float autumn = 0.0;
uniform float snow = 0.0;
// Um lugar alto. xy: célula do alto; z: raio da encosta em células, 0 sem ele.
uniform vec3 hill = vec3(0.0);

const vec3 DEEP = vec3(0.045, 0.135, 0.18);
const vec3 MIDDLE = vec3(0.075, 0.215, 0.26);
const vec3 SHALLOW = vec3(0.19, 0.36, 0.36);
const vec3 SAND = vec3(0.60, 0.53, 0.41);
const vec3 GRASS_DARK = vec3(0.25, 0.295, 0.15);
const vec3 GRASS_LIGHT = vec3(0.41, 0.425, 0.225);
const vec3 FOREST = vec3(0.155, 0.17, 0.095);
const vec3 STRAW = vec3(0.52, 0.475, 0.30);
const vec3 ROCK = vec3(0.37, 0.355, 0.33);
const vec3 DIRT = vec3(0.31, 0.25, 0.17);
const vec3 PATH = vec3(0.55, 0.455, 0.32);

varying vec2 pos;

void vertex() {
	pos = VERTEX;
}

float n(vec2 p) {
	return texture(noise, p).r;
}

vec2 scatter(vec2 p) {
	return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453);
}

// Pedras irregulares encaixadas. x: distância até a junta; y: tom da pedra.
vec2 cobbles(vec2 p) {
	vec2 base = floor(p);
	float first = 8.0;
	float second = 8.0;
	float tone = 0.0;
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 id = base + vec2(float(x), float(y));
			float gap = length(id + 0.5 + (scatter(id) - 0.5) * 0.7 - p);
			if (gap < first) {
				second = first;
				first = gap;
				tone = scatter(id + 17.0).x;
			} else if (gap < second) {
				second = gap;
			}
		}
	}
	return vec2(second - first, tone);
}

vec4 cover_at(vec2 cell) {
	return texture(cover, (cell + 0.5) / map_size);
}

void fragment() {
	vec2 d = pos - origin;
	vec2 cell = vec2(d.x / 64.0 + d.y / 32.0, d.y / 32.0 - d.x / 64.0);

	vec2 bend = (vec2(n(cell * 0.045), n(cell * 0.045 + 0.37)) - 0.5) * 0.9;
	bend += (vec2(n(cell * 0.16 + 0.11), n(cell * 0.16 + 0.63)) - 0.5) * 0.35;
	vec4 c = cover_at(cell + bend);

	float broad = n(cell * 0.021);
	float medium = n(cell * 0.09 + 0.2);
	float fine = n(cell * 0.55);
	// Grão miúdo: folhas, terra e cascalho, visível só de perto.
	float grain = n(cell * 2.7 + 0.4) * 0.6 + n(cell.yx * 6.1) * 0.4;

	// Água: mais clara perto da terra, com reflexos lentos.
	float near = texture(shore, (cell + bend + 0.5) / map_size).r;
	vec3 water = mix(DEEP, MIDDLE, smoothstep(0.0, 0.25, near + (broad - 0.5) * 0.25));
	water = mix(water, SHALLOW, smoothstep(0.18, 0.6, near));
	float swell = n(cell * 0.11 + vec2(TIME * 0.012, 0.0)) + n(cell * 0.16 - vec2(0.0, TIME * 0.015));
	water += (swell - 1.0) * 0.10;
	water += smoothstep(0.022, 0.0, abs(swell - 1.06)) * 0.05;
	float tide = 0.30 + 0.07 * sin(TIME * 0.9 + medium * 9.0);
	float foam = smoothstep(0.05, 0.0, abs(c.r - tide)) * 0.5 + smoothstep(0.045, 0.0, abs(c.r - 0.44)) * 0.75;
	water = mix(water, vec3(0.66, 0.72, 0.70), foam * 0.8 * smoothstep(0.32, 0.55, fine + 0.12));

	// Terra: areia, molhada junto à água, e por cima grama, mata e rocha.
	vec3 land = SAND * (0.90 + 0.13 * medium + 0.12 * (fine - 0.5)) * (0.8 + 0.4 * grain);
	land *= mix(0.76, 1.0, smoothstep(0.5, 0.74, c.r));
	vec2 edge = texture(edges, (cell + bend + 0.5) / map_size).rg;
	// Manchas de um a dois passos, para uma borda entrar pela outra.
	float clump = n(cell * 0.27 + 0.71) * 0.65 + fine * 0.35;
	vec3 grass = mix(GRASS_DARK, GRASS_LIGHT, smoothstep(0.3, 0.7, broad * 0.6 + medium * 0.4));
	grass = mix(grass, vec3(0.42, 0.33, 0.17), autumn * (0.35 + 0.45 * medium));
	grass = mix(grass, DIRT, smoothstep(0.56, 0.72, n(cell * 0.13 + 0.55) + (grain - 0.5) * 0.35) * 0.5);
	// Perto da praia o capim seca e rareia.
	grass = mix(grass, STRAW, smoothstep(0.04, 0.34, edge.g + (clump - 0.5) * 0.3) * 0.6);
	grass *= 0.88 + 0.4 * (fine - 0.3);
	grass *= 0.62 + 0.78 * grain;
	grass = mix(grass, FOREST * (0.85 + 0.35 * fine), max(smoothstep(0.25, 0.8, c.a), smoothstep(0.1, 0.5, edge.r + (clump - 0.5) * 0.55) * 0.8) * 0.8);
	float beach = smoothstep(0.03, 0.2, edge.g);
	float green = smoothstep(0.44, mix(0.56, 0.66, beach), c.g + (fine - 0.5) * 0.35 + (clump - 0.5) * beach * 1.5);
	land = mix(land * mix(1.0, 0.86, smoothstep(0.25, 0.45, c.g)), grass, green);
	vec3 rock = ROCK * (0.55 + 0.45 * fine + 0.45 * grain) * (0.9 + 0.2 * medium);
	land = mix(land, rock, smoothstep(0.4, 0.62, c.b + (fine - 0.5) * 0.5));

	// Morro: a pedra aflora no alto, e a encosta clareia do lado do sol e escurece do outro.
	if (hill.z > 0.0) {
		vec2 away = cell - hill.xy;
		float r = length(away) / hill.z + (medium - 0.5) * 0.12;
		if (r < 1.0) {
			land = mix(land, rock * 1.12, smoothstep(0.62, 0.2, r + (fine - 0.5) * 0.5) * 0.75);
			float slope = 2.6 * r * (1.0 - r * r);
			land *= 1.0 + slope * dot(normalize(away + vec2(0.0001)), vec2(-0.97, -0.24)) * 0.5 + (1.0 - r) * 0.1;
		}
	}

	// Trilha: terra batida, com a beira irregular do mato pisado.
	vec3 trail = texture(trails, (cell + bend * 0.25 + 0.5) / map_size).rgb;
	float worn = trail.r;
	float path = smoothstep(0.12, 0.5, worn + (fine - 0.5) * 0.35 + (grain - 0.5) * 0.15);
	land = mix(land, PATH * (0.72 + 0.3 * fine + 0.32 * grain), path * 0.92);

	// Calçamento: pedras de vários tons, com terra nas juntas. Com muita gente, lajes largas e gastas; com pouca, pedra miúda e mato entre elas.
	float busy = smoothstep(0.44, 0.56, trail.b + (medium - 0.5) * 0.12);
	float quiet = 1.0 - smoothstep(0.14, 0.32, trail.b + (medium - 0.5) * 0.12);
	float paved = smoothstep(0.2, 0.42, trail.g + (fine - 0.5) * 0.25);
	vec2 stone = busy > 0.5 ? cobbles(cell * 3.1) : cobbles(cell * 4.6);
	vec3 slab = mix(vec3(0.36, 0.345, 0.32), vec3(0.56, 0.54, 0.5), stone.y) * (0.72 + 0.3 * grain + 0.2 * fine);
	slab *= 0.8 + 0.25 * smoothstep(0.08, 0.4, stone.x);
	slab = mix(slab, slab * vec3(1.16, 1.13, 1.07), busy);
	vec3 joint = mix(land * 0.62, grass * 0.85, quiet);
	land = mix(land, mix(joint, slab, smoothstep(0.05, mix(0.16, 0.34, quiet), stone.x)), paved);

	// A neve cobre primeiro as manchas altas do ruído e poupa a beira da água.
	float cover_snow = smoothstep(1.0 - snow, 1.25 - snow, medium * 0.6 + fine * 0.4 + 0.2) * smoothstep(0.55, 0.85, c.r);
	// Na trilha ela fica pisada, e a terra aparece.
	cover_snow *= 1.0 - path * 0.6;
	land = mix(land, vec3(0.74, 0.78, 0.82) * (0.84 + 0.2 * fine + 0.12 * grain), min(cover_snow, 0.93) * step(0.001, snow));

	// Sombra das nuvens, que atravessa a ilha devagar.
	float cloud = n(cell * 0.014 + vec2(TIME * 0.0035, TIME * -0.0012)) * 0.7 + n(cell * 0.037 + vec2(TIME * 0.0052, 0.3)) * 0.3;
	float shade = 1.0 - 0.2 * smoothstep(0.5, 0.66, cloud);
	land *= shade;
	water *= shade;

	COLOR = vec4(mix(water, land, smoothstep(0.47, 0.52, c.r)), 1.0);
}
