shader_type canvas_item;

// Uma gravura impressa no jornal: uma só tinta marrom, com mais contraste do que a aquarela do livro.
void fragment() {
	vec4 paint = texture(TEXTURE, UV);
	float light = smoothstep(0.12, 0.82, dot(paint.rgb, vec3(0.3, 0.59, 0.11)));
	COLOR = vec4(mix(vec3(0.17, 0.13, 0.09), vec3(0.89, 0.83, 0.68), light), paint.a * COLOR.a);
}
