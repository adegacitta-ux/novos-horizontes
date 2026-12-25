# Ciclo de vida, envelhecimento e famílias

Direção de design para idade, fases da vida, relações e gerações. O que o jogo faz hoje, com regras e números, está em [SUCCESSION](SUCCESSION.md). Aqui fica o que muda.

## 1. Um ano de idade por ano do calendário

**Decisão do Ronan (2026-12-25).** Cada pessoa envelhece um ano por ano completo do calendário, que tem quatro estações de três dias, 12 dias ao todo. A estação muda clima, comida e trabalho, mas não soma idade. Substitui a regra de 2026-12-24, de um ano por estação.

**Como é hoje.** A regra nova ainda não está no jogo. Até a versão 0.22, cada pessoa soma um ano a cada três dias, pelo valor `daysPerYearOfLife` de `data/rules/survival.json`, e a data na tela explica isso ao passar o mouse.

**O que muda no ritmo.** Sem mexer em mais nada, cada fase da vida passa a durar quatro vezes mais:

| | Hoje | Com a regra nova |
| --- | --- | --- |
| Um ano de idade | 3 dias | 12 dias |
| De recém-nascido a 12 anos, quando começa a trabalhar | 36 dias | 144 dias |
| De recém-nascido a adulto, 18 anos | 54 dias, cerca de 3,5 horas | 216 dias, cerca de 14 horas |
| Vida do fundador, na partida | até os dias 94 a 121, perto de 7 horas | até perto dos dias 375 a 485, perto de 28 horas |

As horas são na velocidade normal. Os números da regra nova são contas a partir das medidas de hoje, e não simulações.

**Ritmo é outra decisão.** Se a vida do fundador ou a troca de gerações ficar longa demais, o ajuste é de balanceamento, decidido à parte, por exemplo na idade com que o fundador chega ou na duração da vida. A proporção entre idade e calendário não muda para isso.

## 2. Fases da vida

As fases já existem: criança, jovem, adulto e idoso, com efeito no trabalho, na comida e na aparência. As idades-limite, a idade máxima para ter filhos e a duração da vida continuam as de hoje até haver decisão separada.

Direção futura: a fase também pesar em aprendizado, autonomia, saúde e necessidade de cuidado. Criança não é adulto em miniatura: o que ela faz na comunidade respeita idade e segurança.

## 3. Relações e famílias

Hoje os casais nascem da convivência, e o jogador escolhe com quem o fundador se casa, só entre as amizades dele. Isso continua.

Direção futura:
- Amizade não significa atração. Um relacionamento depende dos dois e do que viveram juntos, e não de um clique em um rosto.
- Personalidade, proximidade e história influenciam, sem determinar o resultado.
- Casais podem passar por conflito, afastamento e reconciliação.
- Casar é uma possibilidade, e não uma exigência para formar família.
- Ter filhos pede cuidado, tempo, abrigo e comida, com custo real para a família e a comunidade.
- Cada filho tem identidade própria. Hoje ele já nasce com a média das aptidões dos pais, um desvio e um talento só dele.

## 4. Gerações

Nascer, crescer, envelhecer e morrer mudam população, trabalho, relações e sucessão por causas reais da simulação. A morte não apaga a história: o parentesco e a Crônica já a guardam. Ter filhos não garante um herdeiro adulto nem adequado. A troca de líder segue [SUCCESSION](SUCCESSION.md) hoje e [SUCCESSION_AND_LEGACY](SUCCESSION_AND_LEGACY.md) no futuro.

## 5. Na tela

- Mostrar a idade e, quando ajudar, a fase da vida.
- Explicar que o aniversário vem uma vez por ano, sem confundir estação com ano.
- Mostrar só parentesco, sentimentos e acontecimentos que existem na simulação, e separar o que é fato do que é possibilidade.

## 6. O que conferir ao mudar o código

A idade é calculada pelo dia do nascimento, que fica salvo, e pelos dias de cada ano de vida. Trocar só o número faria todos rejuvenescerem nas partidas salvas: quem tem 40 anos apareceria com perto de 10. O dia do nascimento precisa ser refeito ao abrir uma partida antiga.

Testes mínimos:
- Um ano completo do calendário soma exatamente um ano de idade, e quatro estações não somam quatro.
- Pessoas nascidas em dias diferentes fazem aniversário em dias diferentes.
- Pausar, acelerar, salvar e abrir não mudam a idade.
- Uma partida antiga abre com a mesma idade para todos, sem mortes nem saltos de fase.
- A tela mostra a mesma idade que a simulação, e os textos que falam em um ano por estação foram trocados.
- Partidas longas simuladas de novo: população, filhos, trabalho das crianças e troca de líder.
