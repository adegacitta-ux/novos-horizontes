# Sucessão do fundador (Marco 2B)

Estado: regras puras em `src/Domain/Succession`, com testes e números em `data/rules/succession.json`. **Ainda não estão ligadas à partida**: isso acontece depois da versão 0.15.

## Já decidido pelo Ronan
- O jogador controla o fundador, que envelhece e morre; a família continua a gestão da cidade.
- O herdeiro tem aptidões e relações próprias, e os moradores reagem à troca.
- Do plano técnico, como ponto de partida: escolher entre os filhos adultos; sem herdeiro, um membro do grupo assume.

- Em 2026-12-24: as pessoas envelhecem um ano por estação (3 dias); o ano do calendário continua com 12 dias.
- Em 2026-12-24: se o fundador morrer sem filho adulto, alguém do grupo assume, com perda de confiança, e um filho menor pode assumir quando crescer. Quando a sucessão entrar no jogo, isto substitui a regra provisória do Marco 1, em que a partida termina.

Os números de idade, filhos e reação são escolhas do Claude, a conferir jogando.

## Regras
**Vida.** Criança até 11 anos, jovem de 12 a 17 (rende metade), adulto de 18 a 59 e idoso a partir de 60 (rende 75%). Cada pessoa morre de velhice entre 62 e 74 anos, em um dia sorteado pela semente da partida. O jogador é avisado três dias antes.

**Filhos.** Um casal adulto de até 45 anos, com casa e comida, pode ter até três filhos. O jogo sabe dizer o que impede cada casal. O filho nasce com a média das aptidões dos pais, um desvio e um talento próprio; a prática dos pais não passa adiante. As pessoas do jogo não têm sexo registrado, então qualquer casal pode ter filhos.

**Quem assume**, nesta ordem:
1. Um filho adulto, à escolha do jogador. O herdeiro anunciado em vida vem como sugestão.
2. Só há filhos menores: um regente cuida da cidade até um deles crescer (parente adulto primeiro, depois quem o grupo mais respeita).
3. Outro parente adulto, à escolha do jogador.
4. Quem o grupo mais respeita.
5. Só há menores: o jovem mais velho. Sem ninguém de 12 anos ou mais, a partida termina.

**Reação.** Cada morador apoia, aceita ou desconfia, com motivos que a interface pode mostrar: gosta ou não do herdeiro, gostava ou não de quem morreu, herdeiro capaz, inexperiente, anunciado antes, perda repentina, fora da família, irmão preterido. A reação mexe com o estresse e perde força com os dias.

**Confiança.** O novo líder começa em 50, mais 10 com quem apoia e menos 15 com quem desconfia. Alguém da família também leva metade da confiança ou da desconfiança que havia no líder anterior; quem é de fora, não. A promessa aberta passa a quem assume, com o mesmo prazo, e cumpri-la é a primeira chance de ganhar confiança.

**Memória da família.** `FamilyHistory` guarda para sempre nascimentos, pais, uniões, mortes e quem governou, em que período e como assumiu. São só fatos, sem frases prontas: a crônica do assentamento (0.15) escreve o texto. O que cada líder fez sai das decisões tomadas no período dele. Herança de bens fica fora deste marco.

## Medido
Cinco mil famílias simuladas só com estas regras, supondo casa e comida sempre e um par de 27 anos no desembarque. Falta medir na partida de verdade.

| Casamento | Deixa herdeiro adulto | Deixa dois ou mais | Sem filhos |
| --- | --- | --- | --- |
| Dia 18 | 99% | 86% | 1% |
| Dia 24 | 96% | 65% | 3% |
| Dia 30 | 87% | 24% | 11% |
| Dia 36 | 52% | 0% | 41% |

O fundador, com 32 anos no desembarque, morre de velhice entre os dias 91 e 127. A mediana é o dia 109, cerca de 7,3 horas na velocidade normal e 0,7 na mais rápida.

## Para ligar à partida
- `Colony.Founder` hoje é `_people[0]`: passa a ser quem lidera, por identificador salvo. `Person.IsFounder` separa "quem o jogador controla" de "quem fundou".
- `Colony.IsOver` só vale quando o plano é `Nobody`.
- `Colony.AgeOf` usa o dia de nascimento. Partidas antigas precisam manter a idade do dia em que forem abertas, sem saltos.
- `Person.DeathCause` é uma necessidade; falta a morte por velhice.
- Na troca, `Person.Trust` recebe `Acceptance.StartingTrust`. `OpenPromise` continua aberta.
- Nascimento, morte por velhice, união do fundador e troca de líder entram na crônica como valores novos no fim de `ChronicleKind`. As uniões e as mortes já estão nela: decidir se `FamilyHistory` guarda só o parentesco e os períodos de liderança.
- `CanPair` libera o fundador; falta o modo de o jogador escolher o par.
- `Colony.Events` guarda só cem fatos; a memória da família é salva à parte, inteira.
- Salvar: `FamilyHistory`, herdeiro anunciado, regência e reações.
- Crianças comem, mas não trabalham: conferir a comida e o limite de 12 moradores.
- `SeededRoll` repete a conta de `Colony.Roll`; unificar.
- Interface e arte: crianças, idosos, árvore da família, escolha do herdeiro e despedida.
