shader_type canvas_item;
// Uma onda comprida que atravessa a tela, na frente ou atrás do barco. As distâncias são medidas em alturas da tela.

uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float aspect = 1.7778;
uniform float time = 0.0;
uniform float base = 0.7;
uniform float amplitude = 0.02;
uniform float pace = 1.0;
uniform vec3 deep = vec3(0.04, 0.07, 0.1);
uniform vec3 crest = vec3(0.2, 0.3, 0.38);
uniform vec3 foam = vec3(0.7, 0.78, 0.82);
uniform float froth = 0.3;
uniform float phase = 0.0;

// A mesma conta de OpeningStory.WaveAt, para o barco subir e descer com a água.
float wave(float x) {
	float t = time * pace + phase;
	return sin(x * 2.9 - t) * 0.6 + sin(x * 5.3 - t * 1.7 + 1.3) * 0.28 + sin(x * 9.7 - t * 2.3 + 0.4) * 0.12;
}

void fragment() {
	vec2 p = UV * vec2(aspect, 1.0);
	float t = time * pace;
	float chop = texture(noise, vec2(p.x * 0.55 - t * 0.05, 0.31 + phase)).r - 0.5;
	float top = base - amplitude * (wave(p.x) + chop * 1.1);
	float down = p.y - top;
	// Os riscos da água se deitam ao longo da onda e crescem para perto de quem olha.
	float depth = 1.0 / (down * 2.6 + 0.16);
	float side = p.x * (0.35 + 0.1 * depth);
	float ripple = texture(noise, vec2(side * 0.7 - t * 0.03, depth * 0.55 + t * 0.02 + phase)).r;
	float fine = texture(noise, vec2(side * 1.6 + t * 0.03, depth * 1.7 + t * 0.045)).r;
	float light = exp(-down * 11.0) * 0.55 + (ripple - 0.45) * 1.3 + (fine - 0.5) * 0.9;
	vec3 color = mix(deep, crest, clamp(light, 0.0, 1.0));
	// Espuma: um fio rasgado na crista e poucos riscos que ficam para trás.
	float torn = texture(noise, vec2(p.x * 1.7 - t * 0.09, down * 7.0 + phase)).r * 0.6 + texture(noise, vec2(p.x * 5.1 - t * 0.16, down * 21.0)).r * 0.4;
	float white = smoothstep(0.60, 0.80, torn + 0.30 * exp(-down * 55.0) + 0.05 * exp(-down * 9.0)) * (0.25 + 0.75 * exp(-down * 14.0));
	color = mix(color, foam, clamp(white * froth, 0.0, 1.0));
	COLOR = vec4(color, smoothstep(0.0, 0.005, down));
}
