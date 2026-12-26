# Animais e ecossistema da ilha

> Documento único sobre os animais e o ambiente da ilha. A seção 1 descreve o que o jogo faz hoje. O resto é direção aprovada pelo Ronan em 2026-12-25 e ainda não está no jogo. Números, dias e chances valem os de `data/rules/survival.json`; os citados aqui são os da versão 0.21.1.

A ilha deve funcionar como um ecossistema, e não como um cenário com bichos soltos para caçar. Animais, mata, água, clima e pessoas afetam uns aos outros por causas simuladas, que o jogador consegue entender. Primeiro se aprofundam as espécies que já existem; nenhuma nova é obrigatória.

## 1. Como é hoje

### 1.1 Lobos
- Só existem nas noites em que aparecem. Chegam às 21h, sempre em dupla, saindo da mata, e voltam para ela ao amanhecer.
- A primeira visita é certa, na noite do dia 6, com aviso ao meio-dia. Depois, a chance depende da estação: maior no inverno, menor no verão.
- Procuram quem está fora da barraca e da luz. Se não há ninguém exposto, vão aos cercados fora da luz. Com a fogueira apagada, também levam comida do estoque.
- A fogueira acesa os mantém longe e, a partir desse aviso, gasta madeira à noite. Até quatro tochas protegem outros lugares, com uma madeira por noite cada; o dia em que são liberadas está em `survival.json`.
- Quem tem lança os espanta. Uma mordida fere, mas nunca mata sozinha.
- Uma cerca inteira segura seis em cada dez ataques. Cerca gasta não segura.

### 1.2 Coelhos e javalis
- Passeiam pela mata, cada um perto da sua toca, e correm para longe quando a caça falha. O javali que escapa fere o caçador.
- Enquanto houver ao menos dois da espécie, podem ter filhotes ao amanhecer, fora do inverno, até o limite de cada uma. O jogo não registra sexo nem idade dos bichos soltos, e a comida e o espaço ainda não contam.
- A caça é liberada no dia 4. O coelho pede faca ou lança; o javali, lança.
- Os moradores sozinhos poupam o último casal. Quando a espécie fica rara, o jogo avisa.
- Quando restam dois ou menos, o jogo pergunta antes de o fundador caçar ou pegar um deles e diz o que se perde. A escolha é do jogador: nada é proibido. Para os javalis, o aviso não fala em casal nem garante a recuperação (seção 3.5).

### 1.3 Galinhas e porcos
- As galinhas soltas aparecem no dia 18, e o chiqueiro é liberado no dia 21.
- Os bichos são pegos vivos. Um javali levado ao chiqueiro vira porco na hora. Os moradores só pegam javali quando a espécie está farta, e só até formar o casal.
- Os animais comem do estoque e precisam de trato todo dia. Depois de dois dias sem trato, foge um por dia, e ele pode ser pego de novo. Cerca gasta também deixa fugir.
- Com trato, as galinhas botam ovos, em menor número no inverno, e as duas espécies têm filhotes fora dele.
- O grupo só abate o que passa do casal: com o cercado cheio ou, passando da metade, quando falta comida ou pele.

### 1.4 O que ainda não existe
Lobo que caça coelho ou javali, matilhas de tamanho variado, território, rastros, animais que comem a vegetação, plantações, captura de coelhos, etapa de domesticação e população limitada pelo ambiente.

## 2. Princípios
1. **Bicho, não monstro.** O lobo age como animal selvagem. Prevenir com fogo, abrigo e cerca vale mais que lutar.
2. **Causa antes da consequência.** Nada aparece, morre ou some sem um motivo que a simulação conheça.
3. **Aviso antes da perda.** O jogador sabe o que está em risco, por que e o que pode fazer. Um incidente isolado não acaba com a partida.
4. **Preservar sem proibir.** Os moradores poupam os últimos de cada espécie. Ao jogador, o jogo pergunta antes de caçar ou capturar. Isso não torna a espécie imortal: riscos naturais continuam valendo.
5. **A comunidade cuida sozinha.** Trato, consertos e recaptura usam as tarefas que já existem, sem um segundo sistema de manejo.
6. **Poucas relações por vez.** Cada novidade entra com aviso, causa visível e saída.

## 3. Direção para o ecossistema

### 3.1 Alimento e população
- Coelhos comem vegetação baixa; javalis comem de quase tudo e remexem o solo; lobos são predadores.
- Um animal só come o que existe e está ao alcance, e o que ele come faz falta até crescer de novo.
- O alimento, o abrigo e o espaço passam a limitar cada população, no lugar do limite fixo de hoje.
- A fome enfraquece aos poucos e dá sinais; não mata de repente.
- Uma população não volta de um dia para o outro depois da caça.

### 3.2 Lobos sozinhos ou em matilha
Alguns lobos vivem sozinhos e outros em grupo, como escolheu o Ronan.
- Lobos passam a existir também fora das noites de visita, com lugar e caminho próprios.
- Matilhas se formam, mudam e se desfazem por nascimento, morte, encontro ou separação, quando isso for simulado.
- O lobo pode caçar coelhos e javalis. A caça pode falhar, e ele pode desistir.
- Encontrar uma matilha não significa ataque.
- Territórios, se vierem, são áreas aproximadas que mudam com o alimento e a presença humana, nunca barreiras.

### 3.3 Mata, água e estações
- Coleta e corte reduzem a cobertura, que volta com o tempo. Áreas degradadas sustentam menos bichos.
- A água influencia por onde os animais andam. As fontes e o uso pelas pessoas estão em `docs/FRESHWATER.md`, a praia, em `docs/SAND_AND_COASTAL_SEDIMENTS.md`, e o capim e as lavouras, em `docs/GRASSLAND_AND_AGRICULTURE.md`. Os peixes seguem `docs/FISHERIES_AND_AQUATIC_ECOSYSTEM.md`.
- Cada espécie sente as estações do seu jeito, dentro do clima descrito na seção 11.
- Começar por poucas medidas simples, sem um sistema complexo de solo ou de sementes.

### 3.4 Pessoas e animais
- Os bichos evitam lugares movimentados, e a caça demais em um lugar os afasta.
- Quando houver plantações, coelhos e javalis podem comer delas. O dano só acontece se o animal comer de fato, e cercas ou boa localização o evitam.
- Cães de guarda e moradores experientes em rastros são ideias para depois.

### 3.5 Javalis: importa quem resta
Javalis não formam casais fixos: um macho pode cruzar com mais de uma fêmea. O que decide o futuro do grupo é quem sobrou, e não só quantos.

**Primeiro passo, só no texto do aviso (feito na 0.24).** Com dois javalis, não dizer "sem um casal" nem prometer que eles voltam a se multiplicar. Dizer que restam dois, que tirar um acaba com a chance de filhotes na ilha e que deixá-los em paz permite a recuperação, sem garantia.

**Depois, com regra própria:**
- Cada javali tem sexo e fase da vida, ou a população guarda ao menos essas contagens.
- Ter filhotes pede macho e fêmea adultos e em boa condição, e mesmo assim não é certo. Alimento, espaço e estação pesam.
- Caçar tira um animal de verdade, e o efeito depende de qual foi.
- A pergunta antes da caça mostra o que se sabe: quantos restam, quais são e o que é incerto.
- Espécie que acaba não reaparece sozinha. Só volta se houver de onde vir.
- Idades, ninhadas e épocas só entram com fontes registradas, conforme a seção 10.

### 3.6 Mata que volta sozinha, mas não no mesmo lugar
**Hoje.** Cada árvore da ilha tem lugar fixo e até 8 de madeira. Ela recupera 1 a cada dois dias, no mesmo ponto, mesmo depois de cortada até o fim; com muda plantada, volta duas vezes mais rápido. A decisão de derrubar a mata aumenta a madeira por alguns dias e interrompe o crescimento nesse período; quando o acordo termina, o crescimento volta.

**A mata que lembra (v1).** As regiões são componentes conectados dos `ResourceNode` de árvore: dois nós pertencem à mesma região quando suas células são adjacentes, inclusive na diagonal (`GridPosition.DistanceTo == 1`). O agrupamento ignora a ordem de entrada e usa como ID a lista canônica de coordenadas, ordenada por linha e coluna. Não há zona no `ResourceNode`, objeto de região persistente ou estoque ecológico separado.

A cada meia-noite, a simulação registra a madeira disponível como proporção da capacidade dos nós da região, em milésimos (0 a 1000), e mantém as sete últimas amostras diárias. A tendência só é conhecida com sete amostras consecutivas: queda de pelo menos 100 milésimos indica declínio, alta de pelo menos 100 indica recuperação e variações menores são estáveis. Sem a janela completa ou com a última amostra há mais de um dia, a tendência é `UNKNOWN`.

Uma região em declínio com até 500 milésimos entra em pousio por três dias. Enquanto durar, moradores e outras rotinas não escolhem árvores dessa região para coleta automática; o fundador ainda pode cortar a árvore que recebeu como ordem direta. O pousio não altera `Amount` nem o progresso interno de regeneração. O save guarda apenas a janela, a tendência e o fim do pousio; madeira e regeneração continuam nos próprios nós. Saves antigos sem essa memória começam com tendência `UNKNOWN`, sem migração de versão.

**Direção.** Cortar uma árvore até o fim remove aquela árvore. Outra pode nascer, em outro ponto, se houver de onde vir e condição para crescer.
- A semente vem de árvores adultas por perto, do vento, da água ou de animais, conforme a espécie. Nem toda muda sobrevive: sombra, seca, pisoteio e bichos contam.
- Há muda, árvore jovem e adulta, com crescimento aos poucos. Muda não dá madeira de árvore adulta.
- Clareira enche primeiro de capim, ervas e arbustos. Pode voltar a ser mata, com outra mistura de plantas, ou não.
- Cada área guarda quanto foi cortada e como se recupera. Cortar sempre no mesmo lugar tira as árvores que dariam sementes e atrasa a volta. Não há prazo igual para toda a ilha.
- O jogador vê brotos, clareiras e árvores adultas. Previsão aparece como estimativa.

**Etapas:** (1) a árvore cortada até o fim deixa de voltar no mesmo ponto, e a mata nasce por área; (2) muda, jovem e adulta; (3) clima, solo e bichos; (4) taxas e alcances por espécie, só com fontes. As etapas 1 e 2 mudam quanta madeira a ilha dá, então pedem simulação de partidas longas, inclusive do inverno, antes de entrar. O plantio de mudas continua sendo a ajuda dos moradores.

## 4. Da mata à criação

### 4.1 Centro de Domesticação
Uma construção só, para javalis e coelhos, em uma versão mais adiante. O nome é provisório.
- Recebe o animal pego vivo e cuida dele até se acostumar com as pessoas.
- O animal passa por três estados: selvagem, em adaptação e domesticado. Só então vai para o cercado da criação.
- A adaptação do coelho é mais simples que a do javali, mas não é imediata.
- Quando entrar, substitui a passagem direta de javali a porco. Partidas salvas mantêm os porcos que já têm.
- Duração, custo e capacidade ficam para testes.

### 4.2 Criação de coelhos
Os coelhos ganham cercado e regras próprias, sem copiar as do chiqueiro. Captura viva é diferente de caça: um coelho caçado nunca vira criação.

### 4.3 Carne, pele e comércio
A criação pode abastecer uma cadeia de produção: abate do excedente, preparo, conservação e venda na banca ou em negócios, como um açougue ou um curtume. Entra aos poucos, com a economia de `docs/ECONOMY.md`. Todo produto tem origem e destino anotados, e o casal de criação é sempre preservado.

### 4.4 Diferenças entre as espécies

| | Coelho | Javali | Porco |
| --- | --- | --- | --- |
| Hoje | Selvagem, pequeno, foge | Selvagem, fere quem erra a caça | Criado no chiqueiro |
| Caça | Faca ou lança | Lança | Abate do excedente |
| Captura viva | Futura | Sim | Só dos que fugiram |
| Domesticação | Futura, no Centro | Hoje direta; futura, no Centro | Já é doméstico |
| Papel | Presa, come brotos | Come de tudo, remexe o solo | Carne e pele |

## 5. Avisos, sinais e crônica
- Avisos importantes seguem as cinco perguntas de `docs/AI_CONTEXT.md`: o que aconteceu, a causa, quem é afetado, o que deve acontecer e o que fazer.
- Sinais futuros, como pegadas, uivos e brotos comidos, são indícios. O jogo separa o que foi visto do que é suposição.
- A crônica só conta fatos da simulação. Se o jogo não sabe por que o lobo veio, não diz que ele estava com fome.
- Enquanto não houver medida confiável, mostrar tendências, como "há poucos coelhos", em vez de números.

Exemplos que só valem se cada fato tiver acontecido:
- "Clara espantou um lobo com a lança."
- "Um lobo alcançou o cercado longe da fogueira e levou uma galinha."
- "Um javali foi pego vivo e levado para o chiqueiro."

## 6. Regras técnicas
- Ampliar o que existe: `Colony.Animals.cs`, `Colony.Night.cs`, `Colony.Livestock.cs` e os números em `data/rules/survival.json`.
- Regras no domínio em C# puro, com o mesmo resultado para a mesma semente e os mesmos comandos, e iguais no 2D e no 3D.
- Todo animal entra e sai da simulação com motivo registrado.
- Partidas salvas continuam abrindo.
- Animais distantes podem ter cálculo mais simples, desde que o resultado não mude com a posição da câmera.
- Medir o desempenho com populações crescentes, sem um Node por animal em grande número.

## 7. Etapas sugeridas
Sem datas; cada uma precisa de escopo próprio.
1. **Alimento e população:** comida e espaço passam a limitar coelhos e javalis.
2. **Lobos no ecossistema:** lobos que caçam, sozinhos ou em matilha.
3. **Centro de Domesticação:** javalis e, depois, coelhos.
4. **Ambiente:** mata, água, plantações e sinais no mapa.
5. **Tendências:** estações por espécie, indicadores e partidas longas.

## 8. Pronto quando
- Nenhuma população cresce sem limite nem some sem causa conhecida.
- Os moradores nunca acabam com uma espécie por conta própria, e o jogador é sempre perguntado antes.
- A caça dos lobos exige oportunidade real e pode falhar.
- Uma população sob pressão pode se recuperar, e isso é testado em partidas longas.
- O jogador consegue dizer por que perdeu um animal e o que podia ter feito.

## 9. Fora deste documento
Genética e hierarquia de lobos, doenças de animais, migração, combate elaborado, zoológicos e veterinários. As vacas ficam para uma versão própria, com o comércio.

## 10. Realismo biológico
A ilha é inventada, mas os bichos e as plantas devem se comportar como os do mundo real.
- As espécies atuais ficam. Quando fizer falta, o jogo explica de onde vieram, como as galinhas que escaparam de um naufrágio.
- Antes de incluir uma espécie nova, registrar com fontes confiáveis: onde vive, o que come, como se reproduz, como sente as estações, quem a caça e quem ela caça. Isso evita uma "gaivota genérica".
- Não juntar espécies só pela variedade. O conjunto precisa poder viver no mesmo lugar.
- Animais e plantas trazidos por pessoas são tratados como introduzidos, com efeito sobre os nativos.
- Simplificar é permitido, desde que não contradiga o essencial da biologia. O texto diz o que é fato, o que é suposição e o que é simplificação.

## 11. Clima da ilha
**Subtropical com influência do mar e inverno frio.** É uma direção, não um lugar real; latitude, tamanho e lista de espécies ficam em aberto.
- As quatro estações são perceptíveis. O verão é quente e úmido, e o inverno traz frio, geada e noites perigosas.
- A neve cai só nos dias mais frios do inverno e derrete depois. É assim desde a versão 0.24, com os detalhes em `docs/GDD.md`, seção 10. Alguns invernos passam sem neve.
- O inverno continua um desafio: lenha, comida guardada e roupa de pele seguem importando mesmo em dias sem neve. Os valores do frio não mudam por causa deste documento.
- Litoral, praias, lagos, campos e matas têm vida própria, de acordo com o relevo e a água.

## 12. Aparência e vida própria dos bichos
Pedido do Ronan em 2026-12-25, ao ver javalis e coelhos na 0.23.

**Hoje.** Coelhos e javalis já andam, fogem e têm filhotes na simulação, mesmo fora da tela. Não comem, não bebem, não descansam nem procuram abrigo, e por isso nada disso deve aparecer como se acontecesse.

**Aparência**
- Corpo, proporção, postura, cor e tamanho de acordo com a espécie e a idade, e reconhecíveis de longe.
- Andar, correr, comer, descansar, ficar alerta e fugir são movimentos próprios. Cada um só aparece quando a simulação diz que está acontecendo.
- Diferenças entre indivíduos são bem-vindas, sem inventar espécies.

**Vida própria**
- O bicho vive igual quando ninguém olha. Longe da câmera, o cálculo pode ser mais simples, com o mesmo resultado.
- O lugar onde ele fica depende de alimento, água, abrigo, risco e gente por perto, conforme cada fator entrar na simulação.
- Pegadas, trilhas e vegetação comida só aparecem se algo as causou.

**Etapas:** (1) conferir os modelos e movimentos atuais de javalis e coelhos; (2) corrigir proporção, tamanho e movimentos essenciais; (3) comer, descansar e abrigo, com a etapa de alimento da seção 7; (4) as outras espécies.
