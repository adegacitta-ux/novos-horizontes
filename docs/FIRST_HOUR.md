# A primeira hora, em cinco capítulos

Roteiro aprovado pelo Ronan em 2026-12-26. Só entra no jogo o que as entregas de `docs/ROADMAP.md` trouxerem; onde diz "já existe", foi conferido no código da 0.27. Completa `docs/OPENING_EXPERIENCE.md` e vale mais que ele onde os dois divergirem.

## 1. Princípio

O jogador não sente que faz um tutorial: aprende porque precisa resolver o que as pessoas vivem. O tema é a ligação entre quem fundou e quem ainda vai nascer, e o adversário é o esquecimento. O tom é cinematográfico, com história e personagens originais.

1. Nenhum acontecimento sem causa no mundo.
2. Nada é ensinado antes de poder ser observado.
3. O cotidiano não vira notificação, e conversa não é tarefa.
4. Nenhuma sequência rígida de decisões.
5. A história não para a simulação. Só decisões e o fechamento da hora param o tempo.

## 2. Os capítulos

O capítulo vira quando algo acontece na vila. Os dias são só referência de ritmo.

| Capítulo | Dias | Aprende | Decide | Consequência visível |
| --- | --- | --- | --- | --- |
| 1. Chegada | 1 | Andar, observar, construir | Onde acampar (já existe); desmontar ou não o casco | Quem dormiu sob um teto; o casco some ou fica |
| 2. Sobrevivência | 2 a 5 | Água, comida, tarefas | Comer bem ou poupar (já existe) | Cansaço e pausas dos três dias seguintes |
| 3. Permanência | 6 a 11 | Mata, lenha, reserva para o inverno | Cortar perto ou deixar a mata descansar (depende do PR 105) | Caminho mais longo agora, mata que se recupera |
| 4. Comunidade | 12 a 17 | Prioridades, humor, amizades | Acolher ou não os náufragos (já existe) | O grupo muda, e todos lembram |
| 5. Legado | 18 a 20 | O que dura além de uma estação | Que promessa deixar para quem vem depois | A promessa fica gravada num lugar da vila, e as pessoas reagem |

- **Se o PR 105 não entrar,** o capítulo 3 decide entre gastar a madeira em obra ou guardá-la como lenha.
- **Sinal da mata:** o aviso do PR 105 só aparece com menos de 40% em pé, o que não acontece na primeira hora. O sinal cedo é Ana diante dos primeiros tocos.
- **A promessa** sai do que aconteceu: a mata que descansa, o casco que fica, a porta aberta a quem chega. Não tem prazo, e uma geração futura poderá mantê-la ou quebrá-la. É diferente das promessas a moradores, que começam no dia 23. Existe desde a 0.33, a partir do quarto dia de assentamento, em uma noite seca e sem falta de nada.
- **Casamentos e filhos** começam no dia 24 e ficam fora da primeira hora.

## 3. O barco

- A chegada é um naufrágio desde a 0.33: o barco vem à deriva e abre nas pedras da praia.
- Ele tem nome e motivo. Chama-se *Constância*. Levava gente a quem prometeram terra em troca de trabalho.
- O casco fica na praia até alguém o desmontar. Desmontar rende 16 de madeira, mais depressa que uma árvore, e só acontece por ordem de quem lidera (0.33).
- Sob a tinta da proa há um nome mais antigo, que ficou fora da 0.33. A resposta e o que se descobre depois estão em `docs/CONSTANCIA_STORY.md`. A abertura narrada antes do naufrágio está no jogo desde a 0.39, e o nome antigo e as outras descobertas do primeiro ano, desde a 0.40.

## 4. Feridas que explicam gestos

As histórias já existem em `data/scenarios/first_landing.json`. Os gestos entraram na 0.29 (`Colony.Gestures.cs`).

- **Ana,** cujo pai vendeu o pomar para lenha, para diante dos tocos.
- **Bento,** que perdeu o irmão para o frio, passa pelas barracas antes de dormir.
- **Clara,** que perdeu as ferramentas que fez, guarda as de todos no fim do dia.

Quem chega depois pode receber ferida e gesto de uma lista, ligados ao que viveu na partida. A primeira criança nascida se chama Ronan; os outros nomes seguem `docs/LEGACY_AND_MEMORY.md`, seção 3.

## 5. Ensino e Crônica

- **Descoberta:** o mundo mostra primeiro.
- **Orientação:** a dica curta vem depois que o problema aparece.
- **Consulta:** o guia Conhecimento, de `docs/TUTORIAL_AND_KNOWLEDGE.md`, cresce com o que já foi visto.

A Crônica guarda a história, a consequência de cada decisão e o que o grupo aprendeu, em capítulos. Existe desde a 0.30: o segundo começa na primeira manhã, o terceiro com o armazém ou o inverno, o quarto com o assentamento, e o quinto com a promessa ou o primeiro casal, filho, ofício ou herdeiro.

## 6. Da sobrevivência à cidade

O jogo tem duas fases, sobrevivência e depois construção de cidade, com passagem gradual na mesma vila e com as mesmas pessoas. Mudanças de etapa aparecem no próprio mundo e em uma página da Crônica, sem tela de passagem.

Para a cidade nascer sobre a primeira hora, a partida precisa passar a guardar o que hoje se perde: na Crônica, a escolha do lugar, a primeira barraca e a primeira fogueira; das construções, quem as ergueu e quem morou nelas, mesmo depois de demolidas. Desde a 0.30 isso fica gravado, com o retrato de cada virada de ano. Sobrenome de família ainda não existe. O lugar e o dono de cada construção de pé e as trilhas já ficam gravados; as trilhas não calçadas somem sem uso.

A disputa entre memória e eficiência fica para a segunda geração. O descendente que encontra e lê a Crônica é a cena final desse arco.

## 7. Medidas e validação

Em 12 partidas simuladas em 2026-12-26, sobre o código do PR 105, com um jogador automático atento e na velocidade normal da época (a rápida, desde a 0.48.3): uma hora sem pausas chega perto do dia 20; uma das quatro pessoas dorme sob um teto na primeira noite; o armazém enche de comida perto do dia 5 e de madeira perto do dia 6; nenhum acontecimento novo surge entre as manhãs dos dias 8 e 10; a mata nunca fica abaixo de 65%. São números de referência, não de jogadores.

Depois da entrega do barco e da promessa, observar duas ou três pessoas jogando uma hora sem ajuda. Elas devem saber dizer o que aconteceu com aquela gente, por que aconteceu e o que querem ver depois.
