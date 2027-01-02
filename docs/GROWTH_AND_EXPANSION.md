# Da vila à cidade e às outras ilhas

Plano aprovado pelo Ronan em 2026-12-26. As etapas 1 a 3 estão no jogo; o resto é direção futura. Cada versão de código espera a aprovação dele. Versão completa, com desenhos e tabelas: https://claude.ai/artifact/Ntwz9AJXzRVhzik423miPA

## 1. Princípios

- A informação não some, ela amadurece: a pessoa tem humor, a casa tem clima, o bairro tem caráter e a cidade tem espírito.
- A causa sobe junto com o tom. Toda camada diz o que pesa e desde quando, e permite descer até a pessoa e o fato de origem.
- O tom geral não esconde quem sofre: fome, frio, luto e risco de partir aparecem pelo nome da casa.
- Uma rivalidade herdada aponta para o fato na Crônica, mesmo quando ninguém vivo lembra. Desde a 0.41, toda rivalidade nova guarda o fato e o dia (`Grievance.cs`); a herança dela ainda não existe.
- Ao crescer, ninguém perde nome, idade, família, laços com nome, aptidões nem lembranças marcantes. Mover a câmera não muda o resultado da partida.
- Expandir o mapa é uma conquista: nasce de uma falta, custa gente e material e pode dar errado com aviso antes. Não há botão de comprar terreno.

## 2. O que foi medido na 0.28

Partidas simuladas de dois anos, sem ajuda de fora, três para cada tamanho, com vilas que começam bem equipadas:

| Pessoas | Resultado |
| --- | --- |
| 16 | Todos vivos nas três |
| 24 | Todos vivos nas três, uma com a comida zerada no fim |
| 32 | A vila acabou nas três, de fome e de partidas |
| 40 | A vila acabou nas três, de fome e de partidas |

- Cabem perto de 120 barracas na ilha, e hoje cada adulto precisa da sua.
- Simular um minuto de jogo custa 1,2 ms com 16 pessoas, 6,2 ms com 50, de 157 a 208 ms com 150 e de 9 a 16 s com 500. O que pesa é o humor, que procura cada relação em uma lista. Com uma tabela por par, 50 pessoas caem para 3,4 ms, 150 para 14 a 23 ms e 500 para 352 ms. A partida salva saiu idêntica no único teste feito, com 50 pessoas e 0,6 dia. Depois disso, pesam os caminhos.
- Os quadros por segundo não foram provados: o ambiente da medição não tem placa de vídeo.

A ferramenta está no PR 140, que não é para mesclar.

## 3. Etapas

| Etapa | Menor versão | Encaixe | Precisa antes |
| --- | --- | --- | --- |
| 1. O clima de cada casa (feito na 0.41) | Uma linha por casa, com clima, causa e desde quando; um clique leva à pessoa | Com a entrega 3 | Rivalidade que nasce de um fato gravado |
| 2. A primeira lavoura | Uma cultura, um canteiro, uma colheita por ano | Feita na 0.44 | Terreno com cultivo, guardado na partida |
| 3. A vila de 40 a 80 (feita na 0.48, até 40) | Até 40 pessoas, casas de família e coluna por casas; saiu o limite fixo de 16 | Depois da entrega 6 | Feitos: relações por par (`BondBook.cs`) e caminhos mais leves |
| 4. Abrir lugar na ilha | Limpar um trecho de mata, com o nome guardado; aterro e sobrado depois | Depois da etapa 3 | Terreno que muda e fica salvo |
| 5. A primeira travessia | Uma família parte em um barco construído pela vila; as notícias voltam pela Crônica, sem segundo mapa | Depois da etapa 4 | Viagem simulada, sem sorteio sem causa |
| 6. A segunda vila | Ilha pequena, até 15 pessoas, uma balsa e troca de comida por madeira | Depois da etapa 5 | Duas vilas na mesma partida; a distante, simulada por casa |
| 7. A cidade de 200 a 500 | 200 pessoas em duas ilhas, dois bairros e uma lei | Marcos 4 e 5 | Simulação por casa e desenho leve de multidão |
| 8. O continente | Uma cidade estrangeira, um porto e um acordo | Marco 7 | Cidades com interesses próprios |

A correção das relações não deve mudar nada na partida e pode entrar em qualquer versão, com a comparação das partidas salvas como teste.

### O que muda depois de 16 pessoas (0.51)

A vila que não cabe em volta de uma fogueira só passa a gastar mais, com um aviso dois dias antes: cada casa acende o próprio fogo à noite, a roupa de pele se gasta e a lagarta pode chegar à lavoura. Abaixo desse tamanho, só muda o conserto de cabanas e casas, que pede mais material.

### Praça e lavoura (0.58)

A vila cresce em volta de um lugar aberto: o grupo deixa livre o chão junto da fogueira e abre os canteiros encostados uns nos outros, em fileiras. O terreno manda: onde não há vaga ao lado, o canteiro vai para outro lugar.

### A disposição de cada dia (0.55)

Com muita gente, a vila rendia sempre igual. Agora cada um acorda de um jeito, e o rendimento de uma manhã varia com o sono, a comida, o frio, a saúde e o trabalho da véspera. Em três partidas simuladas, do dia 150 ao 186, de 8% a 17% das pessoas acordaram sem ânimo em cada dia, e de 13% a 27%, com disposição de sobra; a média do rendimento ficou perto de 100%. Do dia 1 ao 100, o ritmo ficou igual ao da 0.51.

### Aprender um serviço (0.57)

Gente nova, na vila ou na vida adulta, chega sem saber. Quem começa um serviço rende 60% do comum, gasta o dobro da ferramenta e às vezes estraga madeira nas obras; ao lado de quem tem prática, aprende três vezes mais depressa e não estraga nada. Vale a partir do dia 30, e cada um entra sabendo o que já praticou. Em três partidas simuladas, de um quinto a dois quintos do serviço eram de quem ainda aprendia logo depois do dia 30; perto do dia 100, até 11%; do dia 150 ao 186, de 2% a 11%. Quem não sabe prefere o serviço em que há quem ensine, e quem ensina não conta como gente demais nele. Quase todos aprendem madeira, comida e obras, e poucos aprendem pedra e bichos: a vila passa a depender de quem sabe.

### Risco no trabalho (0.59)

Cortar árvore, quebrar pedra e levantar obra ficam perigosos quando dois ou mais problemas se juntam: não saber o serviço sem ninguém que ensine, cansaço, dia sem ânimo, chuva ou neve, ferramenta no fim, saúde fraca. Um ferimento já basta. Primeiro vem um susto, e o aviso diz a causa; quem insiste se machuca. O ferimento leve tira a pessoa do serviço pesado por um ou dois dias; o grave a deixa em casa por cerca de três, e alguém da casa ou de confiança por perto encurta isso. Vale a partir do dia 33. Em três partidas do dia 33 ao 100, de 10 a 18 sustos e de nenhum a três ferimentos; do dia 150 ao 186, com perto de 40 pessoas, de 11 a 13 sustos e de nenhum a dois ferimentos. Ninguém morreu, e comida, madeira e crescimento ficaram perto do que eram.

### Trabalho ruim (0.62)

Ninguém gosta de varrer, de carregar pedra nem de passar a noite de vigia. A vila suja o chão um pouco por dia, conforme a gente que tem; sujeira acumulada incomoda todo mundo. Quem faz muito mais do que os outros se queixa, e o histórico diz quem e por quê. Em Trabalho, na página Prioridades, dá para deixar com quem quiser, fazer rodízio ou recompensar com comida, e dispensar o vigia. Vale a partir do dia 36, com 8 moradores. Em duas partidas do dia 150 ao 164, com perto de 40 pessoas: sem divisão, o mesmo vigia se queixou em 11 de 14 dias; com rodízio ou recompensa, ninguém se queixou. Do dia 36 ao 55, com perto de 16 pessoas e sem divisão, a queixa do vigia dura quase todos os dias, com dois avisos no histórico. A vila não chegou a ficar suja, e ninguém morreu por causa disso. A sujeira que causa doença fica para a parte de água e sujeira.

### O que a 0.48 mediu

Quatro partidas simuladas desde o primeiro dia, com todos os pedidos aceitos. Ninguém morreu de fome nem de frio, e as mortes foram de velhice:

| Dia | Pessoas | Canteiros |
| --- | --- | --- |
| 60 | 13 a 19 | 5 ou 6 |
| 100 | 22 a 30 | 7 a 10 |
| 150 | 32 a 40 | 11 a 19 |
| 240 | 38 a 42 | 18 a 21 |
| 360 | 40 | 20 ou 21 |

- O limite de 40 vale para quem chega e para gravidez nova; quem já estava a caminho nasce, e por isso a vila chega a 42.

- Quem limita a vila é a comida: frutas, peixes e caça têm teto, e gente a mais fica sem serviço. Só a terra plantada acompanha as pessoas.
- O pior momento do ano não é o inverno, e sim a primavera e o verão, antes da colheita.
- Simular um minuto de jogo caiu de cerca de 2 ms para 0,5 ms com 30 pessoas, e fica perto de 1 ms com 40.
- De 40 a 80, faltam lugar e outra fonte de comida: é o que as etapas 4 e 5 trazem. Metade dos adultos passa boa parte do dia sem serviço em uma vila de 40.

## 4. Escolhas do Ronan

1. A lavoura vem logo depois da mata que cresce.
2. Cada ilha é um mapa próprio, com viagem entre elas.
3. A segunda vila é governada por alguém da vila, com vontade própria. O jogador fica com quem lidera, visita e orienta, e não controla as duas ao mesmo tempo.
4. A primeira versão pública termina com a travessia. É o fim da versão, e não do arco das gerações: a cena final do descendente que encontra a Crônica continua valendo.

Os números de cada etapa saem de simulações, e não estão decididos.

## 5. Direção visual do arquipélago

A composição geográfica aprovada em 2026-12-27 é uma ilha principal dominante, cercada por ilhas menores, ilhotas, rochedos e canais. A ilha principal continua sendo o território da abertura; as outras terras aparecem primeiro como silhuetas no horizonte e só se tornam destinos quando houver uma mecânica de viagem válida.

Cada ilha será um mapa próprio, com identidade costeira, relevo, ecossistema, recursos, capacidade e limitações próprios. Não se deve adicionar ilhas desconectadas como células caminháveis ao mapa atual: a simulação atual pressupõe conectividade a pé dentro de cada mapa. O arquipélago exige uma camada territorial que relacione mapas por rotas e viagens determinísticas.

A implementação será faseada: (A) silhueta e leitura visual nos dois modos; (B) costa, água, neblina e limites de câmera; (C) viagem; (D) segunda ilha e segunda vila; (E) rede de rotas. A primeira travessia permanece no marco previsto e no encerramento da primeira versão pública. Os detalhes e critérios de aceite estão em `docs/ARCHIPELAGO_WORLD_DESIGN.md`.


## 5. Da sobrevivência à civilização

Direção aprovada pelo Ronan em 2026-12-27. A passagem da sobrevivência para a construção e gestão da comunidade terá uma cena cinematográfica dentro da mesma partida, sem uma segunda abertura, reinício ou troca para uma campanha separada. A especificação completa está em `docs/SURVIVAL_TO_BUILDER_TRANSITION.md`.

- A abertura do Constância permanece a única abertura principal.
- A transição celebra a comunidade que o jogador construiu e comunica a mudança de escala: de resolver necessidades imediatas para planejar o futuro coletivo.
- O gatilho não depende apenas de dia ou quantidade de moradores. Deve considerar estabilidade real de necessidades, produção sustentável, moradias permanentes, organização do trabalho, vida comunitária e uma necessidade ou oportunidade de planejamento.
- Os sinais são intenção de design; limiares e duração ainda precisam ser definidos com dados da simulação e partidas de teste. Não fixar números arbitrários.
- Crise grave adia a apresentação. O jogador pode adiar, pular ou acelerar a cena sem perder conteúdo.
- A cena usa apenas pessoas, construções, recursos e acontecimentos reais da partida e não altera a simulação.
- A sobrevivência continua existindo depois da transição; muda o foco da experiência, não as regras fundamentais.
- A primeira travessia continua sendo um momento posterior e distinto, conforme as etapas territoriais deste documento.

A decisão registra a direção narrativa e de UX; não declara que gatilhos ou cena já estejam implementados.
