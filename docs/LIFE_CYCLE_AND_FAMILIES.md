# Ciclo de vida, envelhecimento e famílias

Direção de design para idade, fases da vida, relações e gerações. O que o jogo faz hoje, com regras e números, está em [SUCCESSION](SUCCESSION.md). Aqui fica o que muda.

## 1. Um ano de idade por ano do calendário

**Decisão do Ronan (2026-12-25).** Cada pessoa envelhece um ano por ano completo do calendário, que tem quatro estações de três dias, 12 dias ao todo. A estação muda clima, comida e trabalho, mas não soma idade. Substitui a regra de 2026-12-24, de um ano por estação.

**No jogo.** A regra vale desde a versão 0.23.1, pelo valor `daysPerYearOfLife` de `data/rules/survival.json`. Até a 0.23, cada pessoa somava um ano a cada três dias.

**O que mudou no ritmo.** Sem mexer em mais nada, cada fase da vida passou a durar quatro vezes mais:

| | Até a 0.23 | Desde a 0.23.1 |
| --- | --- | --- |
| Um ano de idade | 3 dias | 12 dias |
| De recém-nascido a 12 anos, quando começa a trabalhar | 36 dias | 144 dias |
| De recém-nascido a adulto, 18 anos | 54 dias, cerca de 3,5 horas | 216 dias, cerca de 14 horas |
| Vida do fundador, na partida | até os dias 94 a 121, perto de 7 horas | até os dias 373 a 481, de 25 a 32 horas |

As horas são na velocidade normal. A vida do fundador foi medida em quatro partidas simuladas de 520 dias; veja `docs/SUCCESSION.md`, "Medido".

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

### 3.1 Domicílio compartilhado e coabitação

**Decisão de design aprovada (2026-12-25).** Moradores podem passar a viver no mesmo domicílio quando houver uma decisão recíproca entre eles ou uma necessidade concreta de compartilhar abrigo. A coabitação não deve ser consequência automática de namoro, casamento, afinidade ou crescimento da população.

Separar quatro conceitos:
- **Relacionamento:** vínculo entre pessoas. Não determina, por si só, onde elas moram.
- **Domicílio:** grupo de moradores que decidiu ou precisou organizar a vida doméstica em conjunto.
- **Abrigo:** estrutura física usada para dormir e se proteger. Deve comportar as pessoas que o compartilham.
- **Construção:** estrutura material disponível, que pode ser ampliada ou substituída por uma moradia maior mediante uma decisão de construção.

Regras de direção:
- Casais podem escolher viver juntos, mas também podem continuar em abrigos separados.
- Pessoas sem relacionamento amoroso podem compartilhar um abrigo por amizade, parentesco ou necessidade.
- Compartilhar abrigo não prova romance, casamento ou parentesco.
- A união do domicílio deve refletir uma escolha recíproca ou uma circunstância concreta; não deve ser imposta apenas por um limiar de afinidade ou por um número fixo de dias.
- A capacidade física do abrigo limita quantas pessoas podem ocupá-lo. Não criar coabitação que exceda essa capacidade.
- Duas barracas não se fundem fisicamente nem viram automaticamente uma construção maior. Se a comunidade precisar de uma moradia maior, isso é uma obra separada, com custo e capacidade próprios.

**Princípio central:** primeiro as pessoas passam a formar um domicílio compartilhado; depois a ocupação dos abrigos e as construções refletem essa organização. As barracas não se unem por conta própria.

Esta é uma diretriz de design futuro, não uma afirmação de que a coabitação ou a fusão de abrigos já esteja implementada. Condições detalhadas, prioridades de escolha, regras de saída do domicílio e efeitos sobre patrimônio permanecem em aberto para uma especificação posterior.

## 4. Gerações

Nascer, crescer, envelhecer e morrer mudam população, trabalho, relações e sucessão por causas reais da simulação. A morte não apaga a história: o parentesco e a Crônica já a guardam. Ter filhos não garante um herdeiro adulto nem adequado. A troca de líder segue [SUCCESSION](SUCCESSION.md) hoje e [SUCCESSION_AND_LEGACY](SUCCESSION_AND_LEGACY.md) no futuro.

## 5. Na tela

- Mostrar a idade e, quando ajudar, a fase da vida.
- Explicar que o aniversário vem uma vez por ano, sem confundir estação com ano.
- Mostrar só parentesco, sentimentos e acontecimentos que existem na simulação, e separar o que é fato do que é possibilidade.

## 6. Partidas salvas antes da mudança

Trocar só o número faria todos rejuvenescerem: quem tem 40 anos apareceria com perto de 10. Por isso o formato do salvamento passou da versão 2 para a 3, e `SaveFile` converte as partidas antigas ao abrir:

- A idade não muda, nem a parte do ano já vivida: quem estava a um terço do aniversário continua a um terço dele.
- `BirthDay`, a data em que a pessoa nasceu, fica como estava, porque a Crônica e o intervalo entre filhos dependem dela. A conversão grava outro número, `AgeFromDay`, o dia de onde a idade é contada. Quem nasce depois da mudança não precisa dele.
- Quem morreu fica com a idade em que morreu, e quem partiu ou está de visita segue a mesma regra.
- A idade da morte por velhice não muda. Quem estava nos últimos dias ganha alguns, porque o que resta do ano agora dura mais, e é avisado de novo três dias antes.

Se a proporção mudar outra vez, o formato precisa de outra versão e de outra conversão.

Testes, em `AgingTests`:
- Um ano completo do calendário soma exatamente um ano de idade, e quatro estações não somam quatro.
- Pessoas nascidas em dias diferentes fazem aniversário em dias diferentes.
- Pausar, acelerar, salvar e abrir não mudam a idade.
- Uma partida antiga abre com a mesma idade para todos, sem mortes nem saltos de fase.
- A tela mostra a mesma idade que a simulação, e os textos que falam em um ano por estação foram trocados.
- Partidas longas simuladas de novo: população, filhos, trabalho das crianças e troca de líder.
