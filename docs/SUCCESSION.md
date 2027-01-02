# Sucessão do fundador (Marco 2B)

Estado: ligada à partida na versão 0.17. As regras puras ficam em `src/Domain/Succession`, a ligação em `Colony.Family.cs` e `Colony.Succession.cs`, e os números no bloco `succession` de `data/rules/survival.json`.

## Já decidido pelo Ronan
- O jogador controla o fundador, que envelhece e morre; a família continua a gestão da cidade.
- O herdeiro tem aptidões e relações próprias, e os moradores reagem à troca.
- Do plano técnico, como ponto de partida: escolher entre os filhos adultos; sem herdeiro, um membro do grupo assume.

- Em 2027-01-02: as pessoas envelhecem um ano por estação (3 dias). Substitui a regra de 2026-12-25, de um ano por ano do calendário (12 dias). Detalhes em `docs/LIFE_CYCLE_AND_FAMILIES.md`.
- Em 2026-12-24: se o fundador morrer sem filho adulto, alguém do grupo assume, com perda de confiança, e um filho menor pode assumir quando crescer. Isto substitui a regra provisória do Marco 1, em que a partida terminava.

Os números de idade, filhos e reação são escolhas do Claude, a conferir jogando.

## Na partida
**Quando começa.** No dia 24, depois das primeiras amizades, o jogo avisa que já dá para formar família. O jogador escolhe com quem o fundador se casa, entre os adultos com quem ele fez amizade, até 15 anos mais velhos ou mais novos e sem parentesco. Os outros moradores formam casais sozinhos, pela convivência.

**Vida.** Criança até 11 anos, jovem de 12 a 17 (rende metade), adulto de 18 a 59 e idoso a partir de 60 (rende 75%). Cada pessoa morre de velhice entre 62 e 74 anos, em um dia sorteado pela semente da partida. O jogador é avisado três dias antes. O luto por velhice pesa menos que o de uma morte evitável.

**Crianças.** Até 2 anos ficam em casa. Depois brincam em volta da fogueira, sentam na roda e voltam para casa na chuva. Comem metade e não trabalham. Os filhos moram com os pais até terem barraca própria, e um menor sem pais fica com quem lidera.

**Filhos.** Um casal adulto, ela de até 45 anos e ele de até 60, com casa e comida, pode ter até três filhos, enquanto o assentamento tiver menos de 16 pessoas ou, desde a 0.48, até 40 se sobrou comida no ano; a família de quem lidera tem sempre lugar para mais três. O painel da pessoa diz o que impede o casal. O filho nasce com a média das aptidões dos pais, um desvio e um talento próprio; a prática dos pais não passa adiante. As pessoas do jogo não têm sexo registrado, então qualquer casal pode ter filhos.

**Quem assume**, nesta ordem:
1. Um filho adulto, à escolha do jogador. O herdeiro anunciado em vida vem como sugestão.
2. Só há filhos menores: um regente cuida da cidade até um deles crescer (parente adulto primeiro, depois quem o grupo mais respeita). Quando o filho faz 18 anos, o jogador decide entre ele e o regente.
3. Outro parente adulto, à escolha do jogador.
4. Quem o grupo mais respeita, de preferência alguém que ainda não seja idoso.
5. Só há menores: o jovem mais velho. Sem ninguém de 12 anos ou mais, a partida termina.

O tempo para até o jogador escolher. `Colony.Founder` é sempre quem ele controla; `Colony.Terms` guarda quem governou, quando e como assumiu.

**Reação.** Cada morador apoia, aceita ou desconfia, e o painel dele diz o motivo que mais pesou: gosta ou não do herdeiro, gostava ou não de quem morreu, herdeiro capaz, inexperiente, anunciado antes, perda repentina, fora da família, irmão preterido. Antes de escolher, o jogador vê como o grupo receberia cada candidato.

**Confiança.** O novo líder começa em 50, mais 10 com quem apoia e menos 15 com quem desconfia. Alguém da família também leva metade da confiança ou da desconfiança que havia no líder anterior; quem é de fora perde 15. O regente que continua mantém a que já tinha. A promessa aberta passa a quem assume, com o mesmo prazo.

**Memória.** Nascimentos, uniões, mortes, herdeiro anunciado e trocas de líder ficam na Crônica para sempre. O parentesco vem dos pais de cada pessoa, que continuam registrados depois da morte ou da partida. Herança de bens fica fora deste marco.

**Promessa e opinião (0.49).** No primeiro fim de dia calmo depois da troca, quem assumiu decide o que fazer com a promessa do fundador: manter, adaptar ou deixar de lado. A tela mostra a opinião dele e o fato que a explica. A página "O que passa adiante", na Crônica, reúne a promessa, os valores da família e o que foi contado às crianças. Ver `docs/NARRATIVE_DIRECTION.md`, seção 5.

**Gente nova.** Depois que todos os visitantes conhecidos passaram pela ilha, os barcos trazem viajantes de 18 a 32 anos, para as gerações seguintes terem com quem casar.

## Na tela
`tools/art/render_sheets.py` mostra as pessoas em três idades além da adulta: até 6 anos, de 7 a 11 e idosos, com cabelo branco, costas curvas e bengala. A criança cresce um pouco a cada ano de vida. Quem nasce na ilha recebe a aparência mais próxima da mistura dos pais, de preferência diferente da de quem já vive ali, e fica com ela por toda a vida.

## Medido
Com um ano de idade por estação (0.65), em partidas simuladas até os dias 76 a 146: o fundador morre de velhice nos dias 94 e 100, com 63 e 65 anos. Casado com a Ana perto do dia 24, tem de dois a três filhos, que já são adultos ou quase quando ele morre, e um neto apareceu no dia 121. Entre os dias 88 e 141 morre quase toda a geração que chegou no barco; a vila fica com 14 a 20 pessoas, com filhos, adotados e gente nova. Uma vila de 40 moradores, do dia 150 ao 210, continua com 39 e 40.

Com um ano de idade por ano do calendário (da 0.23.1 à 0.63.1). Quatro partidas simuladas de 520 dias, com um jogador automático que se casa e cuida do estoque:
- O fundador morre de velhice entre os dias 373 e 481, com 63 a 72 anos: de 25 a 32 horas na velocidade rápida, ou o triplo na normal, desde a 0.48.3. Em duas partidas deixa um filho de 30 a 35 anos; nas outras duas, sem filho vivo, assume alguém do grupo.
- Quem nasce no dia 31 começa a trabalhar, aos 12 anos, perto do dia 175. Até lá, o assentamento passa anos com crianças que comem e não produzem.
- **Fome:** nas quatro partidas morreram de fome 8 pessoas, duas em cada uma, entre os dias 134 e 289, quase sempre nos dois primeiros dias da primavera, e outras foram embora. O grupo terminou com 12 a 16 pessoas.
- Com a regra antiga, as mesmas partidas não tiveram fome até o dia 180, porque a velhice reduzia o grupo de 12 ou 13 pessoas para 5 a 12 perto do dia 150. Com a regra nova, a vila fica cheia, com 16 pessoas, e a comida guardada não atravessa todos os invernos. Nada foi ajustado: isso é uma decisão de balanceamento à parte.

Falta a opinião de quem joga sobre o ritmo e o peso da perda.
