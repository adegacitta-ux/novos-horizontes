shader_type canvas_item;
// Silhueta branca de um desenho. A cor guarda o quanto a sombra cobre, porque no modo de compatibilidade a
// transparência do grupo só tem quatro níveis e as bordas suaves sairiam em degraus.
render_mode unshaded;

void fragment() {
	COLOR = vec4(1.0, 1.0, 1.0, COLOR.a);
}
