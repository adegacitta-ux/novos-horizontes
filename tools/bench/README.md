# Medição de escala

Ferramenta de diagnóstico, fora do jogo. Mede o tempo da simulação e da tela com vilas maiores do que as regras de hoje permitem.

```sh
dotnet build -c Release tools/bench
# pessoas, escala do mapa (1 = a ilha de hoje), dias, laços por pessoa, ajuda|sem, arquivo ou -, semente
tools/bench/bin/Release/net10.0/Bench 150 1 0.35 30
MEDIR_INDICE=1 tools/bench/bin/Release/net10.0/Bench 32 1 24 14 sem - 0
godot --rendering-driver opengl3 --path . -s tools/bench/screen.gd -- partida.json 2D imagem.png [--mundo=1]
```

- A vila parte de `tests/Scenes/village.json`, no dia 30. Dois terços são adultos, em casais; cada adulto tem barraca, e cada um tem roupa de pele. Há um jogo de ferramentas para cada sete pessoas.
- `ajuda` põe comida quando o estoque zera e conta quanto; `sem` deixa a falta acontecer.
- Nascimentos ficam quase parados (limite 2 nas regras) para a população não mudar durante a medida.
- `instrument.sh` cronometra cada parte do `Tick` em uma cópia. `variants.sh` testa correções na cópia. O código do jogo não muda.
- `MEDIR_INDICE=1` dá exatamente a mesma partida que o jogo de hoje: as partidas salvas ao fim de 0,6 dia com 50 pessoas são idênticas.
