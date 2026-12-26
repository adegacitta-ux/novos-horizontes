# Pesca e vida aquática

> As seções 1 e 2 descrevem o que o jogo faz hoje, na versão 0.28. O resto é visão para etapas futuras, sem data.

Os peixes fazem parte do ecossistema da ilha, descrito em `docs/ISLAND_ECOSYSTEM.md`. Não são um depósito sem fim: a população responde à pesca, às estações e ao ambiente.

## 1. Como é hoje
- Há cinco pontos de pesca fixos no mapa, cada um com um cardume de até 20 peixes. Cada captura tira um peixe dele.
- Pescar exige vara ou rede, feitas na bancada. A rede rende mais.
- O peixe entra no estoque como comida e conta para a variedade da alimentação.
- Não há espécies, tamanhos nem cardumes que se movem. Os números estão em `data/rules/survival.json` (`nodes.FishSpot` e `shoals`), e as regras, em `Colony.Shoals.cs`, com testes em `ShoalTests`.

## 2. Cardumes que diminuem e voltam (0.28)
Escopo aprovado pelo Ronan em 2026-12-25:
- **A volta depende do que sobrou.** O ritmo é maior com metade do cardume, cai quando restam poucos ou quando o ponto está cheio, e segue a estação: no inverno, volta bem devagar. Pesca moderada se mantém.
- **Com menos da metade, a pesca rende menos,** até 35% do normal. Quem vai pescar compara o rendimento e a caminhada e escolhe outro ponto ou outra comida.
- **Cardume ralo fica em paz.** Com 30% ou menos, os moradores param de pescar nele até voltar à metade, como já fazem com os últimos casais de animais. A exceção é a comida acabando, com menos de um dia no estoque. O jogador ainda pode mandar o fundador.
- **O jogo conta o que acontece.** A primeira queda de cada estação vira notícia. Enquanto alguém pesca em um cardume ralo, a Situação diz qual é e o que fazer. O clique no cardume manda pescar e abre o painel, com a tendência antes dos números. Os peixes que se veem na água seguem o que resta.
- **Ele não acaba de vez.** Mesmo vazio, volta aos poucos. A extinção só entra depois de decidir a regra, coerente com a dos últimos animais.

**Medido:** em 4 partidas cuidadas de 90 dias, ninguém morreu nem partiu, com as regras novas e com as antigas. Os cardumes caem a cerca de um terço no inverno e se enchem de novo até o verão. Sem o cuidado do grupo com os cardumes ralos, 3 das 4 vilas esvaziavam os pontos e passavam fome.

## 3. Visão para depois
Cada item precisa de escopo e aprovação próprios.
- **Espécies e ambientes:** costa, rio, lago e mar aberto, só onde existirem no mapa. Espécies compatíveis com o clima da ilha e com ficha de fontes confiáveis, como pede `docs/ISLAND_ECOSYSTEM.md`, seção 10.
- **Ciclo de vida:** jovens e adultos, épocas de reprodução, migração, predadores e qualidade da água.
- **Descoberta:** os moradores aprendem lugares, épocas e técnicas observando e, mais tarde, estudando. Uma suposição não aparece como certeza.
- **Técnicas:** armadilhas, barcos e redes melhores, com custo, risco e impacto. Aumentam o alcance, mas não tornam o peixe infinito.
- **Economia:** pescadores, conservação, transporte e venda, conforme `docs/ECONOMY.md`. Escassez e procura mexem no preço.
- **Regras de pesca:** épocas proibidas, limites e áreas protegidas, quando houver governo.
- **Criação de peixes:** sistema separado da pesca, com água, alimento, manejo e riscos próprios. Vem por último.

## 4. Cuidados
- Ampliar os pontos de pesca que existem, sem uma simulação paralela.
- O painel mostra só o que a simulação sabe, com tendências antes de números.
- Calcular por cardume, para não pesar quando houver muitos pontos.
- Nenhuma taxa é definida sem teste em partidas simuladas.
