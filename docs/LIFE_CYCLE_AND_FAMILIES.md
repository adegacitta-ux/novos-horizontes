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

As horas são na velocidade rápida, que era a normal até a 0.48.2; na normal de hoje, são o triplo. A vida do fundador foi medida em quatro partidas simuladas de 520 dias; veja `docs/SUCCESSION.md`, "Medido".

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

**A casa do casal (direção do Ronan, 2026-12-26; no jogo desde a 0.38).** Quando duas pessoas se casam, as duas barracas dão lugar a uma casa.

- O lugar é o de uma das duas barracas: a mais adiantada ou, empatadas, a mais cuidada. A casa é uma obra à parte, com madeira, trabalho e etapas visíveis; as barracas não se fundem.
- Enquanto a obra dura, o casal dorme nas barracas. Elas são desmontadas quando a casa fica pronta, e ninguém fica sem teto.
- A Crônica registra a casa e quem a ergueu. O tapete, o varal e o canteiro continuam, e parte do material da outra barraca volta ao estoque.
- A casa abriga o casal e os filhos, até eles chegarem à vida adulta. Quem fica viúvo continua nela.
- Se um dos dois já tem uma casa, o outro só se muda. Cabana ou casa que sobra fica vazia, à espera de quem precisar.
- Da barraca direto à casa: 30 de madeira e 14 de pedra, em uma obra só, com menos material e trabalho do que subir as duas etapas. Os números estão em `survival.json`, seção `homes`.
- Quem não se casou segue o outro caminho: a barraca bem cuidada vira cabana e, depois, casa.
- A leitura do lugar, da obra e do desmonte, e os números, são do Claude.

### 3.1 Morar junto

**Hoje.** A casa do casal está no jogo desde a 0.38: ao casar, as duas barracas dão lugar a uma casa, obra à parte, e os filhos ficam com os pais até a vida adulta. Nascimento e adoção estão no jogo desde a 0.46. Fora do casal, cada adulto tem ou constrói o próprio abrigo, e abrigo não tem limite de pessoas.

**Direção.** Quatro coisas separadas: a relação entre as pessoas, o grupo que decide viver junto, o abrigo em que dorme e a construção.
- Morar junto vem de uma escolha dos dois lados ou de uma necessidade, e não de um número de afinidade ou de dias.
- Casais podem morar separados. Amigos e parentes podem dividir um abrigo, e isso não quer dizer romance.
- O abrigo passa a ter lugar para um número certo de pessoas.
- Barracas não se juntam sozinhas. Uma casa maior é outra obra, com custo e espaço próprios.

Falta definir como alguém sai da casa, o que acontece com as moedas e como partidas salvas ganham o limite de lugares.

## 4. Gerações

**Como uma criança chega à família (feito na 0.46).** O aviso e a Crônica dizem de onde ela veio. As famílias das partidas salvas continuam como estão.
- **Nascimento:** de um homem e uma mulher que formam um casal, com abrigo e comida guardada, até os 45 anos. A gravidez dura nove dias, três estações, e aparece no corpo. Quem espera um filho não caça e, nos últimos três dias, deixa a madeira, a pedra, a obra e a lavoura para os outros e rende 75%. Se o pai morre antes, a criança nasce do mesmo jeito.
- **Adoção:** qualquer casal com casa e comida pode acolher uma criança da vila que perdeu os pais, depois de dois dias de luto, ou uma que chega de barco, sem família, a partir do dia 45. Parentes vêm primeiro, depois quem tem menos filhos e quem não pode gerar. A família de quem lidera é perguntada; os outros casais decidem sozinhos. Sem casal, a vila cuida da criança como antes, e a do barco segue viagem.
- Quem é adotado herda e sucede como qualquer filho, e a pessoa guarda também de quem nasceu. Cada casal cria até três filhos, somando os dois jeitos.
- Os números estão em `survival.json`, em `succession.births` e `adoptions`.

**O casamento (feito na 0.46).** Quando dois viram um casal, a cerimônia fica marcada para o fim da tarde, junto da fogueira. Os dois ficam de frente, dão as mãos e se abraçam; vai ver quem não tem rixa com nenhum deles, e a convivência aproxima. O tempo não para, e o aviso leva a câmera até lá se o jogador quiser. Chuva, fogo apagado ou uma ordem do jogador adiam; depois de três dias, eles se casam sem festa. A obra da casa só começa depois.

**Uniões (decidido em 2026-12-26).** Um par por vez, como hoje. Separação e nova união vêm mais adiante, e ainda não estão no jogo. Uniões múltiplas ficam para quando houver costumes e leis.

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
