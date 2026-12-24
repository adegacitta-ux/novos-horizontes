shader_type canvas_item;
// Balança o capim e as flores: a base fica presa e a ponta acompanha o vento. Azul zero na cor marca o que fica parado.

void vertex() {
	float breeze = sin(TIME * 1.5 + VERTEX.x * 0.021 + VERTEX.y * 0.013) * 0.8;
	float gust = max(0.0, sin(TIME * 0.55 - VERTEX.x * 0.0045 + VERTEX.y * 0.002));
	float shiver = 1.0 + 0.4 * sin(TIME * 6.1 + VERTEX.x * 0.13);
	VERTEX.x += (1.0 - UV.y) * COLOR.b * (breeze + gust * gust * gust * 2.6 * shiver);
	COLOR.b = 1.0;
}
