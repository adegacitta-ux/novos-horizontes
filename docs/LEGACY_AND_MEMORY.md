# Legado e memória: inverno, nomes e lenda

Direção aprovada pelo Ronan em 2026-12-26. **Nada deste documento está implementado,** a não ser a promessa para quem vem depois e o casco na praia, da 0.33, e o primeiro inverno (seção 2), da 0.35. Cada versão de código espera a aprovação dele. Proposta original: https://claude.ai/artifact/VRwCwpmn3xfJj2bpFB4SQx

## 1. O critério

> O que a sua família fez com o mundo que herdou?

Como aplicar está em `docs/ECOSYSTEM_PRINCIPLES.md`, seção 7.

## 2. O primeiro inverno como encontro (versão 2c)

O inverno cobra o que foi feito no verão, sem barra de vida.

- Na noite mais fria, a câmera chega perto, a música baixa e a vila mostra quem tem roupa, quanta lenha há e quem está fraco.
- O que acontece sai do estoque, das roupas e das barracas de verdade.
- Quem se preparou vê todos abrigados e o fogo alto, sem mensagem de parabéns.
- Quem não se preparou decide quem come ou quem fica com a roupa que falta. A escolha só surge se faltar mesmo.
- Doenças chegam no Marco 4. Até lá, se faltar roupa, Bento dá a dele e enfraquece de frio.
- De manhã, a Crônica liga a causa ao efeito.

**Medida de partida,** em 2026-12-26, sobre a `main` da época, em 16 partidas simuladas até o dia 13:

| Preparo até o dia 10 | Escolha no inverno | Partidas | Resultado |
| --- | --- | --- | --- |
| Seguiu o guia, com armazém e roupas | Comer bem ou repartir | 4 | Nenhuma morte, com sobra |
| Sem armazém nem roupas | Repartir | 6 | Nenhuma morte |
| Sem armazém nem roupas | Comer bem | 6 | Comida zerada em todas, mortes em 3 |

A fogueira não apagou em nenhuma. A meta é que um preparo mediano passe aperto, com aviso antes e saída.

**Com a 0.35,** em 64 partidas simuladas de 14 dias (4 sementes, 4 preparos, comer bem ou repartir, agir ou não na noite mais fria):

| Preparo até o dia 10 | Na noite mais fria | Resultado |
| --- | --- | --- |
| Seguiu o guia: 4 roupas para 4 pessoas | Nada a escolher | Ninguém gelou, nenhuma morte |
| Com armazém, sem roupa | Cada um com o que tem | Os 4 gelaram, nenhuma morte |
| Com armazém, sem roupa | Fogo alto | Gelaram de 0 a 2; a lenha caiu a cerca de 10 |
| Sem armazém nem roupa, repartindo desde o dia 10 | Cada um com o que tem ou fogo alto | De 0 a 4 gelaram, nenhuma morte |
| Sem armazém nem roupa, comendo bem | Falta comida: escolher quem come primeiro | 1 ou 2 mortes entre o dia 12 e o 14 |

## 3. Nomes que carregam história

- **Mata** (feita na 0.42, `Colony.Forest.cs`): ganha nome quando a comunidade a poupa e ela se recupera, ou quando a perde.
- **Rua principal** (feita na 0.47, `Colony.Streets.cs`): a trilha calçada mais usada recebe o nome de quem fundou a vila, logo depois da morte, com uma placa na beira. Se ainda não há seis quadrados calçados juntos, o nome espera por eles.
- **Criança do inverno duro** (feita na 0.46, `Colony.Births.cs`): a gravidez passou por um inverno que levou alguém de quem os pais gostavam, e a criança recebe esse nome. Se ninguém morreu e ela nasceu no inverno, o nome lembra a neve. Filhos só nascem depois do dia 24, então começa no terceiro inverno.
- **Primeira criança** (feita na 0.46): chama-se Ronan em toda partida e prevalece sobre a regra anterior.

## 4. A Crônica como lenda (depois das sete entregas)

1. Entre partidas do mesmo computador: um visitante conta algo que aconteceu de verdade em outra.
2. Depois, de pessoa para pessoa, com um arquivo pequeno, sem servidor.

A lenda pode ser vaga, mas nunca inventa. É copiada para a partida nova no começo, e apagar a antiga não a muda.

## 5. Ainda sem proposta

O herdeiro que discorda do fundador já tem proposta, na entrega 7 (`docs/NARRATIVE_DIRECTION.md`). A lembrança que muda o que a pessoa decide e a memória da natureza com efeito visível para quem herda, além da mata, pedem proposta própria, depois das sete entregas.
