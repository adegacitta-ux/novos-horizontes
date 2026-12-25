# Pesca e vida aquática

> A seção 1 descreve o que o jogo faz hoje, na versão 0.22. A seção 2 é o próximo passo, aprovado pelo Ronan em 2026-12-25 e ainda não implementado. O resto é visão para etapas futuras, sem data.

Os peixes fazem parte do ecossistema da ilha, descrito em `docs/ISLAND_ECOSYSTEM.md`. Não são um depósito sem fim: a população responde à pesca, às estações e ao ambiente.

## 1. Como é hoje
- Há cinco pontos de pesca fixos no mapa. Cada um guarda até 12 peixes, e cada captura tira peixe dele.
- O ponto se recupera sempre no mesmo ritmo, mais devagar no outono e bem mais no inverno. Não importa se sobrou muito ou nada: esvaziar um ponto não deixa marca.
- Pescar exige vara ou rede, feitas na bancada. A rede rende mais.
- O peixe entra no estoque como comida e conta para a variedade da alimentação.
- Não há espécies, tamanhos, cardumes que se movem nem sobrepesca. Os números estão em `data/rules/survival.json`.

## 2. Próximo passo: cardumes que diminuem
Escopo imediato, e só ele:
- Cada ponto passa a ter um cardume. O peixe capturado sai dele de verdade.
- A recuperação depende de quantos peixes sobraram. Pesca moderada se mantém; pesca pesada faz o cardume cair e demorar a voltar.
- Com menos peixe, a pesca rende menos, e os moradores procuram outro ponto ou outra comida.
- O jogo avisa quando um cardume está caindo, com a causa e o que fazer: poupar o ponto, pescar em outro ou buscar outra comida.
- Um cardume muito reduzido volta aos poucos quando é deixado em paz. Acabar de vez com ele só entra depois de decidir a regra, coerente com a dos últimos animais.
- A reprodução é um cálculo simples por ponto, sem ovos, idades nem peixes individuais.

**Pronto quando:** uma partida simulada longa mostra um ponto explorado demais caindo e se recuperando; uma partida cuidada continua sem passar fome; todo peixe do estoque saiu de um cardume; e a mesma semente dá o mesmo resultado, também depois de salvar e carregar.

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
