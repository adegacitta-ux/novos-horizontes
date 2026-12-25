# Amostra visual: 2D isométrico e 3D

A mesma vila desenhada de duas formas, para o Ronan escolher o caminho dos gráficos. É só amostra: não faz parte do jogo, que ignora esta pasta. Toda a arte é calculada pelos programas de `tools/`, sem imagens nem modelos de terceiros.

- **A**, `village_2d.gd`: desenhos prontos na grade isométrica, com sombra à parte, névoa e luz quente.
- **B**, `village_3d.gd`: modelos 3D, câmera livre, luz e sombra na hora.

## Como abrir

Precisa do Godot 4.8 (sem .NET) e de `pip install bpy numpy pillow`.

```
python3 tools/textures.py
python3 tools/models.py
python3 tools/layout.py
python3 tools/render_2d.py    # cerca de 15 minutos em 4 núcleos
godot --headless --import
godot
```

Teclas 1 e 2 trocam de amostra; F1, F2 e F3 mudam a qualidade. Para fotos e medidas, veja os argumentos no início de `main.gd`.

## Medidas

1280x720, em uma máquina **sem placa de vídeo**: o processador desenha tudo. Os tempos só servem para comparar uma linha com a outra; não dizem quantos quadros por segundo um computador comum faz.

| Amostra | Desenhista do Godot | Qualidade | Vilas | Tempo por quadro | Chamadas | Triângulos | Memória de vídeo |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A | Forward+ | alta | 1 | 333 ms | 70 | 82 mil | 123 MB |
| A | Forward+ | simples | 1 | 229 ms | 10 | 2 mil | 123 MB |
| A | Forward+ | alta | 10 | 382 ms | 65 | 83 mil | 123 MB |
| A | Compatibilidade | alta | 1 | 383 ms | 431 | 82 mil | 57 MB |
| B | Compatibilidade | simples | 1 | 855 ms | 1.252 | 1,3 milhão | 67 MB |
| B | Forward+ | simples | 1 | 2.920 ms | 1.251 | 1,3 milhão | 149 MB |
| B | Forward+ | média | 1 | 5.800 ms | 2.536 | 2,6 milhões | 193 MB |
| B | Forward+ | alta | 1 | 13.044 ms | 2.592 | 2,7 milhões | 328 MB |
| B | Forward+ | simples | 10 | 10.740 ms | 2.219 | 2,3 milhões | 160 MB |

O teste de 10 vilas repete construções e plantas, mas não acrescenta moradores andando. Foram poucos quadros por linha (2 a 4 no 3D, 10 a 20 no 2D), e a folga e o alcance das sombras do 3D mudaram um pouco depois da medição.

## Limitações

- As pessoas do 3D trocam entre poses prontas. No jogo, elas precisariam de esqueleto e animações.
- Na A, as sombras caem só no chão, não sobre casas e pessoas.
- Nada foi aberto em um Windows de verdade.
