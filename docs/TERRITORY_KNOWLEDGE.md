# Conhecimento do território

Direção aprovada pelo Ronan em 2026-12-26. A menor versão (4b, seção 3) está na 0.43; o resto não está implementado. Cada versão de código espera a aprovação dele. Proposta original: https://claude.ai/artifact/RNAVUyWR1vVXg1MZLLBgyG

## 1. Princípio

O mapa existe, e o conhecimento é que se conquista. A ilha aparece inteira, como paisagem, sem névoa. O jogador não revela o mapa: ele aprende a morar nele.

## 2. O que existe hoje

Na primeira missão, o fundador reconhece água, árvores, frutas e bichos. A ilha tem duas matas e cinco pontos de pesca. Desde a 0.42, as árvores da mata maior, a antiga, rendem mais, e os lobos vêm sempre pelo mesmo caminho, de uma toca distante. As lições do tempo livre ensinam ofícios e, desde a 0.43, também lugares.

## 3. A menor versão (4b)

Feita na 0.43, e a trilha dos lobos na 0.45: aprende-se lendo as pegadas de dia, em 150 minutos somados, e quem a conhece bem avisa na véspera que eles vêm. Os números estão em `places`, em `data/rules/survival.json`: 15 horas de corte para conhecer uma mata, quase 5 de pesca para um ponto, e 10% a mais de rendimento. A primeira pessoa a conhecer um ponto de pesca dá nome a ele.

1. Lugares a conhecer: as duas matas e os cinco pontos de pesca; desde a 0.45, a trilha dos lobos.
2. Três graus por morador: nunca foi, já esteve, conhece bem. O grau sobe com o trabalho feito ali, nunca com um clique no mapa.
3. Quem conhece bem rende um pouco mais. Quem não conhece trabalha como hoje, sem castigo.
4. Quem conhece bem percebe antes a mata ficando rala e os sinais dos lobos.
5. Ensinar é ir junto: quem acompanha aprende mais depressa do que sozinho.
6. A Crônica guarda o que alguém conhecia bem, e quem lê aprende mais rápido. O escrito não substitui ter ido.
7. Quando morre a última pessoa que conhecia um lugar, a Crônica registra a perda.

O painel do morador diz o que ele conhece. O clique no lugar mostra quem o conhece.

## 4. Cuidados

- **O básico fica visível e utilizável desde o primeiro dia:** água, frutas, árvores e peixe.
- **O desconhecido avisa:** "Ninguém daqui conhece esta mata." Se só uma pessoa idosa conhece um lugar, o aviso chega a tempo de ela ensinar.
- **A ilha é pequena:** água boa e solo para plantio esperam a água segura e as lavouras.
- **Naufrágio:** o fundador viu a terra, mas não a escolheu. Escolhe só onde montar o acampamento.
- **Bento** é carregador de porto, com pouca aptidão para a natureza. Ele aprende a mata vivendo dela.

## 5. Lugar na fila

| Parte | Entrega |
| --- | --- |
| Matas de riqueza diferente | 4, feito na 0.42 |
| Conhecer matas e pontos de pesca, com aviso, ensino e Crônica | 4b, feito na 0.43 |
| Trilha dos lobos | 5, feita na 0.45 |
| Pais que levam os filhos aos lugares | 6, feito na 0.47 |

O outro lado da ilha, os vestígios antigos e outros grupos esperam o mapa crescer. A exploração de outras terras está em `docs/TERRITORIAL_GOVERNANCE.md`.

## 6. Validação

- O começo não fica mais lento, nas mesmas partidas simuladas, antes e depois.
- A morte de quem conhecia um lugar é sentida, mas não derruba a vila.
- Quem joga sabe dizer quem da vila conhece a mata.

Os números saem das simulações, antes de o Ronan jogar.
