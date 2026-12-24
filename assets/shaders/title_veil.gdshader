shader_type canvas_item;
// Escurece o lado do menu e as bordas da abertura, para o texto ficar legível e o olhar ir ao barco.

uniform float fade : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	float side = 0.66 * smoothstep(0.62, 0.0, UV.x);
	vec2 d = UV - vec2(0.56, 0.52);
	float edge = 0.55 * smoothstep(0.35, 0.95, length(d * vec2(1.05, 1.2)));
	COLOR = vec4(0.012, 0.017, 0.024, max(1.0 - (1.0 - side) * (1.0 - edge), fade));
}
