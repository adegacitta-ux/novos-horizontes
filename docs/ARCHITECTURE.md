# Arquitetura técnica — NOVOS HORIZONTES

## Stack
- Godot 4.8 .NET com `Godot.NET.Sdk` 4.8.0 e SDK do .NET 10, fixados no Marco 0.
- C# para domínio, simulação, economia, população e serviços.
- GDScript quando simplificar cenas, protótipos ou integração.
- Git/GitHub para versionamento.
- Testes automatizados para regras de domínio.
- Salvamentos locais versionados; avaliar SQLite apenas quando a escala justificar.

Antes de mudar versões, confirmar compatibilidade da engine .NET, SDK, export templates e plugins.

## Princípios
- Separar simulação, apresentação e persistência.
- Estado do jogo em modelos de domínio, não dependente da árvore de Nodes.
- Regras testáveis sem abrir cenas.
- IDs estáveis para entidades.
- Evitar singletons globais excessivos e referências circulares.
- Não criar um Node por cidadão/recurso/veículo em grande escala.
- Medir antes de otimizar prematuramente.

## Camadas
1. **Presentation:** cenas Godot, câmera, mapa visual, UI, animações e feedback.
2. **Application:** comandos/casos de uso como construir, demolir, atribuir trabalho, aprovar política, iniciar pesquisa e negociar.
3. **Domain/Simulation:** entidades, regras, sistemas e eventos; C# puro sempre que possível.
4. **Infrastructure:** salvar/carregar, serialização, relógio, geração de mundo e adaptadores da engine.

### Projetos C#
- `src/Domain/NovosHorizontes.Domain.csproj`: C# puro, sem referência ao Godot. O compilador garante a separação.
- `NovosHorizontes.csproj`: projeto do Godot, com a apresentação em `src/Presentation`.
- `tests/Domain.Tests`: testes de domínio com xUnit, executados sem abrir a engine.

- `tests/Scenes`: testes que abrem a cena principal e simulam mouse e teclado.

A simulação fica dentro de `Domain`, sem projeto próprio. Os comandos do jogador também ficam no domínio por enquanto; `Application` só será criada se eles crescerem. `Infrastructure` lê os dados e salva a partida, em outro projeto C# puro.

`Colony` reúne o estado da partida e os comandos do jogador. A simulação avança em `Colony.Tick()`, um minuto de jogo por vez e sem sorteios: o mesmo estado com os mesmos comandos dá o mesmo resultado. A apresentação só lê o estado e chama comandos; `Main` converte tempo real em minutos conforme a velocidade escolhida.

`Guide.Next` escolhe, a partir do estado da partida, o único passo que o jogo ensina no momento; a apresentação cuida do texto, da seta e do destaque dos botões.

As ferramentas são do grupo. Quem começa um trabalho reserva a melhor livre daquele tipo (`Tool.HolderId`), vai buscá-la em `ToolPlace` (`IsOnRack` vale até ela chegar lá) e a devolve ao passar por ali depois de mudar de trabalho. O conserto é uma ordem `Craft` cujo alvo é a ferramenta, com o andamento em `Tool.MendWork`. Tudo isso está em `Colony.ToolRack.cs`; o suporte e os troncos em volta do fogo são só desenho, em `ColonyView.Rack.cs`, que os dois modos usam. `ToolRule` define a fonte ou a obra a que ela serve, o rendimento, o esforço, os usos e o custo. `CraftJob` é a fabricação em andamento, feita no acampamento ou na bancada.

Animais são dados em `Colony.Animals`, sem Node próprio. Coelhos e javalis passeiam em volta de casa, e os lobos só existem durante a noite em que aparecem. A toca, o caminho e as pegadas deles não são guardados: saem do mapa, do acampamento, das construções e do sorteio do dia (`Colony.Wolves.cs`), e `ColonyView.PawMarks` entrega as mesmas marcas ao 2D e ao 3D. Passos, fugas, nascimentos e o resultado da caça usam o mesmo sorteio estável do clima, a partir da semente e do minuto. A roupa de pele é uma ferramenta que fica com a pessoa.

Um dilema fica em `Colony.PendingDilemma` até o jogador responder com `Decide`. As respostas são guardadas em `Colony.Decisions`, para as pessoas se lembrarem delas quando houver humor e relações. A interface para o tempo enquanto pergunta.

`Soundscape` cuida do som: compara o estado da partida com o do quadro anterior e lê os acontecimentos novos, sem que o domínio saiba dele. Os golpes de trabalho vêm de `ColonyView.Sounded`, no quadro em que o desenho acerta. São dois canais, música e efeitos, com volumes em `AudioSettings`.

`Notices.Of` diz a família de cada acontecimento (novidade, conquista, problema ou perigo), e dela saem o som, o sinal escrito e a cor do aviso. Um `EventKind` novo que mereça aviso entra ali, ou aparece escrito sem som. `Soundscape.Hear` troca um lugar do mapa pelo lugar de quem ouve, com a câmera do 3D girada, e `SoundCues` escreve na tela, com uma seta, o que os sons de perigo dizem. `ColonyView.Sounds.cs` dá voz aos bichos de criação e aos passos na neve, e o tom de cada fala (`Line.Tone`) escolhe entre murmúrio, riso e discussão. `tests/Scenes/sound_test.gd` confere tudo isso.

Balanceamento em `data/rules/survival.json`, incluindo o dia em que cada desafio começa. Situação inicial em `data/scenarios/*.json`.

### Regras do domínio
- Entidades têm identificadores permanentes.
- O relógio avança em passos fixos, independentes dos quadros por segundo.
- Sorteios usam uma semente guardada no salvamento.
- A apresentação muda o estado do jogo apenas por comandos.

## Módulos
World; Survival; Construction; Population; Society; Economy; Businesses; Technology; Infrastructure; Government; Diplomacy; Environment; Simulation.

Os módulos são fronteiras de responsabilidade de um só mundo, conforme `docs/ECOSYSTEM_PRINCIPLES.md`. Um módulo não escreve no estado de outro: a mudança passa por comandos, eventos e operações do domínio. Só se cria uma dependência quando há relação de causa no mundo.

## Simulação
Adotar eventos e ticks de frequências diferentes. Renderização pode rodar a 60 FPS, mas sistemas não precisam atualizar no mesmo ritmo. Frequências finais devem ser definidas por testes. Exemplos: visual por frame; movimento próximo várias vezes por segundo; necessidades em intervalos curtos; produção/consumo por período; economia agregada por hora/dia; envelhecimento por evento.

## Governo e territórios (futuro)
Government e Diplomacy ficam no domínio em C# puro. O regime é o conjunto de leis, cargos e instituições, não um único valor. Quem governa é um personagem da simulação: a troca dele não apaga empresas, contas, famílias, territórios nem acordos. Territórios, rotas e tratados têm identificador estável, e lugares distantes podem ter cálculo agregado que preserve os totais. Especificação em `docs/POLITICAL_SYSTEM.md`, `docs/SUCCESSION_AND_LEGACY.md` e `docs/TERRITORIAL_GOVERNANCE.md`.

## Decisões dos moradores
A escolha de trabalho fica no domínio (`Colony.Settlement.cs`), é determinística e testada sem a interface. Cada morador reavalia a cada hora de jogo, em minutos diferentes, para não recalcular todos no mesmo tick. A nota de cada meta soma a falta no estoque, o peso da meta, a prioridade do jogador, a aptidão, quem já está nela e a distância. O motivo principal vai junto com a escolha (`WorkChoice`), entra no save e aparece no painel do grupo.

O humor e as relações ficam em `Colony.Mood.cs`. `MoodFactorsOf` devolve as causas com o peso de cada uma, e tanto a simulação quanto o painel da pessoa usam essa mesma lista; o estresse caminha até a soma delas. As relações são um `Bond` por dupla, com a afinidade, calculado a cada dez minutos de jogo. O gênio de cada dupla sai da semente da partida. Os números estão em `mood`, em `data/rules/survival.json`.

**Clima das casas e mágoas (0.41).** `Colony.Climates.cs` guarda em cada pessoa, de hora em hora, a causa que mais pesa e desde quando (`Feeling`); a causa só troca quando outra pesa bem mais. `HouseClimates` é derivado disso e não é salvo. Um fato entre duas pessoas (`Grievance`) fica no `Bond`; sem ele, a afinidade baixa não vira rivalidade.

**Mata que cresce (0.42).** `Colony.Growth.cs` leva cada árvore por `TreeStage` (toco, muda, jovem, adulta), minuto a minuto. O nó nunca some nem nasce: a muda é o mesmo `ResourceNode` em outra `Position`, e por isso o `Id` continua valendo para ordens e avisos. Quem faz parte de cada mata também não muda, e o salvamento guarda a lista (`ForestSnapshot.Trees`); sem ela, em partida antiga, as matas saem das posições. A capacidade de uma árvore é `CapacityOf(node)`, e não a da regra, porque a mata antiga rende mais.

**Lugares conhecidos (0.43).** `Colony.Places.cs` guarda em cada `Person` o trabalho feito por lugar (`Lore`, em centésimos de minuto), com a posição como chave: a âncora da mata ou o ponto de pesca. O grau, quem conhece e o nome do ponto de pesca são calculados disso e da Crônica (`PlaceKnown`, `PlaceForgotten`), sem outra cópia. O bônus entra em `MinutesPerUnitAt`, e por isso também na escolha de onde trabalhar. A lição no lugar é o mesmo passatempo de ensinar, com `Order.Place`.

**Ilha coberta (0.50).** `Colony.Exploration.cs` guarda o que já foi visto, um valor por célula (`IsRevealed`), e `RevealVersion` muda a cada pedaço aberto: use-a para saber quando refazer algo guardado. Toda escolha dos moradores e todo texto passa por `IsRevealed`; algo novo no mapa precisa disso também. No desenho, `Veil` transforma isso em uma textura de um ponto por célula, com a passagem suave, e os dois mundos leem a mesma: `mist.gdshader` no 2D, e `Mist3D` com o uniforme `seen` dos materiais no 3D. O que está coberto não é desenhado (`ColonyView.Veil.cs`). Sem `Revealed` no salvamento, tudo está à vista.

**Qual ilha (0.50).** `GameData` carrega os cenários por nome, e a partida diz o seu em `ScenarioId`: `wide_island` nas novas (`Main.NewGameScenario`), `first_landing` nas antigas. Mapa, morros, chegada e elenco saem de `MapOf(colony)` e das funções vizinhas; não suponha 40 por 40. Trocar de ilha desmonta o 3D e o monta de novo. O vau (`TerrainType.Ford`, `=` no mapa) é água rasa: passa-se a pé, mas não se constrói. Os morros (`Scenario.Overlooks`) só mudam o alcance da vista e o desenho.

**Herança entre gerações (0.49).** `Colony.Heritage.cs` calcula valores e opiniões dos fatos já guardados, sem pontos salvos: não crie uma segunda contagem. `Vow.Turns` guarda cada resposta de quem herdou, e `Colony.Tale.cs`, o que foi contado e a descoberta. As decisões chegam ao jogador por `Main.AskVowTurn` e `Main.AskTale`, só em hora calma.

**Andar sem atravessar (0.48.2).** `Colony.Walking.cs` cuida do que é regra: `PathTo` põe a porta (`DoorstepOf`) no caminho de quem entra em casa ou sai dela, `IsBlocked` para o fundador levado pelo teclado, e `StepAt` diz em que ponto do passo cada pessoa está, sem a parada que havia nas trilhas. O resto é desenho, igual no 2D e no 3D, em `ColonyView.Walls.cs`: `SolidOf` tem o chão que cada modelo tampa, medido nos modelos em 3D; `FollowWay` contorna árvores, quinas e estoque a cada passo; `WayAround` acha a volta de quem se ajeita no lugar; e `StayOutside` corrige o que sobrar. Construção nova precisa de uma linha em `SolidOf`. A `walls_test.gd` conta quem aparece dentro de uma parede ou em cima do estoque.

**Movimento de gente (0.48.3).** Tudo aqui é desenho: a simulação não sabe do compasso nem do humor no corpo. `ColonyView.Swings.cs` dá a cada pessoa um compasso próprio (`BeatOf`), com golpes desiguais e pausas, e diz quem faz a ação do outro jeito; os sons saem do mesmo relógio. `ColonyView.Bearing.cs` lê da partida o que o corpo mostra (`BearingOf`): exausto pelo fôlego, e contente, tenso, irritado ou triste pelo humor e pela pior causa dele. Visitantes e crianças de colo não têm humor à vista, e por isso só aparecem calmos ou cansados. `BodyTone.cs` traduz isso em tronco, cabeça, braços e passo no 3D; no 2D, as folhas são fixas, e só mudam o compasso, as pausas e o caminho. `LaneOf` faz cada um andar um pouco para um lado em chão aberto. Ação nova usa `BeatOf`, nunca um relógio igual para todos. A `manners_test.gd` confere que os golpes não são iguais nem saem juntos.

**Humor à vista (0.52.3).** São duas perguntas. `HasMood` é de regra: quem escolhe o próprio trabalho, e por isso tira folga, rende mais ou menos, confia e pode ir embora. `ShowsMood` é de tela: inclui também quem lidera e as crianças a partir de `mood.showsFromAge`. Os dois usam `Stress` e `Feeling`, sem campo novo no salvamento, e `UpdateMood` só mexe no lazer de quem tem `HasMood`. Causa nova entra em `MoodFactorsOf` como sempre e, se não valer para crianças ou para quem lidera, em `WeighsOn`. Regra que leia `Stress` ou `MoodOf` precisa passar por `HasMood`; a `ShownMoodTests` confere que o humor dos outros não muda a vila.

**Consumo da vila grande (0.51).** `Colony.Consumption.cs` guarda dois dias, o do fogo das casas e o da roupa, e calcula o resto: `WoodForTonight` é a soma da fogueira e das casas, e quem decide se falta madeira usa esse número, não o da fogueira. `IsDark` diz se uma casa ficou sem fogo. O custo de um conserto vem de `RepairOf(building)`, nunca direto das regras. A roupa usa o mesmo caminho das ferramentas gastas (`Colony.ToolRack.cs`), mas fica com o dono enquanto é remendada. A praga é um número em cada `Crop`. A lenha na porta e a pessoa que a carrega são só desenho (`HasFirewoodPile`, `IsTakingFirewoodHome`). Números em `consumption`, em `survival.json`.

**Disposição de cada dia (0.55).** `Colony.Disposition.cs` calcula, às 6 h, uma `Disposition` por pessoa, com dois números e as causas: `WorkPercent` entra em `WorkIn`, e `BreathPercent`, no esforço e no ponto de parar (`TryWork`). Causa que já muda o rendimento em outro lugar, como idade e humor, entra só no fôlego (`IsAlreadyInWork`). O sono se conta minuto a minuto (`SleptHundredths`) e o esforço do dia, em `Strain`; os dois são salvos e zeram a cada noite e manhã. Causa nova: um valor em `DispositionCause`, um peso em `disposition.weights`, o texto em `Texts.Disposition.cs` e uma fala em `SpeechLines.Morning`. A tela pergunta `DispositionLevelOf`, e não os números.

**Praça e lavoura (0.58).** `Colony.IsOnPlaza` diz se uma célula é da praça. Só as escolhas do grupo a respeitam (`ChooseHomeCell`, `ChooseSite`, `ChooseFieldSite`); `CanPlace` não a consulta, porque quem joga pode construir ali. `ChooseFieldSite` prefere o fim de uma fileira, depois uma fileira nova a um carreiro de distância. Nada disso é salvo na partida.

**Aprender (0.57).** `Colony.Learning.cs` guarda em cada pessoa, por `Goal`, o que ela já aprendeu (`Crafts`, em centésimos de minuto; nulo para crianças e antes do dia 30). `LearnByWork`, chamado em `WorkIn`, dá o rendimento do minuto e soma o aprendizado; `WearOf` gasta a ferramenta, e `SpoilWood` tira madeira do estoque, nunca a da noite. `TeacherOf` procura quem sabe, faz o mesmo serviço e está perto; `CanApprentice`, usado em `BestWork`, leva quem não sabe ao serviço em que há quem ensine. É diferente de `Practice`, que soma até 25% à aptidão, e de `Trade`, o ofício da casa. Serviço novo entra em `CraftNowOf` e, se for para aprender, em `LearnableGoals`.

**Risco no trabalho (0.59).** `Colony.Risk.cs`: `RiskCausesOf` lista as causas do momento (`RiskCause`), e `IsDangerous` diz se a soma dos pesos passa de `dangerFrom`; `RiskRule.IsValid` garante que nenhuma causa sozinha chega lá. `FaceDanger`, chamado em `WorkIn` uma vez por hora de serviço em madeira, pedra ou obras, sorteia; o que acontece só se resolve no fim do minuto, em `ResolveAccidents`, para o serviço não ficar pela metade. A ordem é sempre susto (`ScaredAt`), ferimento (`Wound`) e, só para quem trabalha com um ferimento grave ou com a saúde abaixo do dano, morte, que fica em `FatalWork` com `DeathCause` nulo: quem lê a morte por velhice precisa olhar os dois. `AvoidsDanger` é a prudência de quem decide por si, em `BestWork`, nos negócios e na ajuda às obras; `ShouldStayHome` junta o frio e a cama. Serviço perigoso novo entra em `HeavyGoals`.

**Trabalho ruim (0.62).** `Colony.Chores.cs`: cada minuto de serviço ruim soma em `Person.Chores`, por `ChoreKind`, e de manhã `ReviewChores` compara a pessoa com a média dos outros, define `Resents` e deixa o peso diminuir (`keptPercent`). `HasDoneTurn` tira do serviço quem já fez a sua parte no rodízio; `RewardChores` dá a porção a mais. A sujeira (`Litter`) é uma lista de células, não um nó por monte, cai em partes ao longo do dia (`DropLitter`) e só onde dá para ver e chegar. `Goal.Cleaning` é uma meta como as outras, sem estoque. O vigia é escolhido no começo da noite (`ChooseWatcher`) e só vale enquanto o fogo está aceso. Serviço ruim novo entra em `ChoreKind` e em `ChoreOf`. Na tela, `LitterOnGround` serve os dois mundos.

**Vila grande (0.48).** `Colony.Village.cs` reúne o que depende do tamanho: se cabe mais gente (`HasRoomFor`), quantos canteiros a vila pede, a abertura deles, a ferramenta que falta e quem fica na porta de casa. As relações ficam em `BondBook`, com índice por par e os casais à parte: não volte a percorrer a lista para achar um par. `Pathfinder` reaproveita as mesmas listas de uma busca para outra, uma por thread, e mantém a ordem de desempate; mudar essa ordem muda as partidas. `HoardingHouse` é calculada uma vez por minuto para a vila toda. A lista por casas está em `HouseRow.cs` e `GameHud.Columns.cs`.

**Chegadas (0.47).** `Colony.Greetings.cs` escolhe quem recebe o barco no minuto em que ele aparece e guarda em `Greeting` o motivo e quem falta cumprimentar; o cumprimento é um `Gesture` dos dois, e quem desceu espera a vez em `ActAsVisitor`. Quem espera fica na mesma linha da tela que o visitante, para um não tapar o outro (`ColonyView.Greetings.cs`). `Colony.Streets.cs` guarda só um ponto da rua (`Street.Place`): os quadrados dela são os calçados que se ligam a ele, refeitos quando as trilhas mudam.

**Família (0.46).** `Colony.Weddings.cs` guarda uma fila de `Wedding`, e a etapa sai dos minutos gravados; `WeddingPlaces` escolhe as duas células junto do fogo na hora, sem salvar. `Colony.Births.cs` cuida da `Pregnancy`, que fica na mãe, e do nome; `Colony.Adoptions.cs`, de quem acolhe. `ParentIds` são os pais de nascimento, e `AdopterIds`, quem adotou: use `GuardiansOf` para saber quem cria e `ChildrenOf` para os filhos dos dois jeitos. A barriga é a forma `expecting` dos modelos de mulher, acrescentada por `tools/art3d/belly.py`; o 3D a faz crescer aos poucos, e o 2D tem a folha `expecting_N`, de um tamanho só.

**Caça e trilha dos lobos (0.45).** A etapa da caça (`HuntStageOf`) sai de `GatherProgress` e do alvo da ordem, sem outro campo salvo: antes do golpe o alvo é um `Animal`, depois é um `Carcass`, com o mesmo `Id`. O erro devolve o tempo da faca como progresso negativo, e por isso a caça dura o mesmo que antes. `SpearOdds` responde à luta e ao painel. A trilha é um lugar como os outros (`PlaceKind.WolfTrail`), e a ordem `Track` guarda no alvo o trecho em que a pessoa está. `DoWolvesComeTomorrow` usa o mesmo sorteio do dia, e por isso o aviso da véspera nunca erra. O desenho das duas coisas está em `ColonyView.Hunting.cs`, para o 2D e o 3D.

**Lavoura (0.44).** O canteiro é um `Building` do tipo `Field`, com um `Crop` dentro: etapa, minutos já feitos, dia da semente, vigor e as notas do que o mudou. O trabalho feito fica na terra, e não em quem trabalha, para outra pessoa continuar. `Colony.Fields.cs` responde o que a lavoura pede (`FarmTaskOf`) e por que não pede nada (`WhyNoFarming`); a escolha de trabalho, os avisos, o painel e o desenho usam as mesmas respostas. O vigor muda uma vez por dia, ao amanhecer. `ColonyView.CellsOf` diz o que se vê em cada quadrado, para o 2D e o 3D.

Visitas e partidas ficam em `Colony.Visits.cs`. Os visitantes são `Person` em uma lista própria, `Visitors`, fora de `People`: comem do estoque, mas não trabalham nem contam nas metas de estoque. O calendário, o grupo de visitantes e o tempo de volta saem da semente e de `visits`, em `data/rules/survival.json`; quem pode vir, com a sua história, está no cenário. `VisitFactorsOf` devolve o que pesa na decisão de cada um, e a simulação e o painel usam a mesma lista. O pedido para ficar usa o mecanismo dos dilemas, mas a resposta não entra em `Decisions`. Quem parte fica em `Departed`, para o jogo ainda saber o nome.

As trilhas ficam em `Colony.Trails.cs`: cada passo gasta a célula, e o mato volta a cada dia. O `Pathfinder` prefere as trilhas, com pesos inteiros, e o tempo do passo é contado em centésimos de minuto. A apresentação só redesenha a textura das trilhas quando `TrailVersion` ou `TrafficVersion` muda.

**Ruas pelo uso (0.63).** `TrailCell.Steps` conta os passos do dia, e `Traffic` guarda a média dos últimos dias, em décimos; os dois são salvos e opcionais. `RankOf` traduz a média em trilha de terra, viela, rua ou rua principal, com `streetSteps` e `mainSteps`. A textura das trilhas leva o movimento no azul, e dela saem a largura e o tipo de pedra nos dois mundos. `TrafficVersion` fica à parte de `TrailVersion` porque esta refaz também as plantas.

A criação fica em `Colony.Livestock.cs`. Galinhas e porcos são `Animal`, como os do mato, com o cercado (`PenId`), quem os leva (`LeaderId`) e o dia em que nasceram; o javali pego vivo muda de espécie. `LivestockTasks` lista o que há para fazer, do mais urgente ao que pode esperar, e a meta Animais recebe uma pessoa por tarefa. Ovos, crias e fugas são resolvidos ao amanhecer. Os números estão em `livestock` e `husbandry`, em `data/rules/survival.json`.

O desgaste das construções e a variedade da comida ficam em `Colony.Upkeep.cs`, com os números em `upkeep`. A carga lembra de onde veio a comida (`FoodSource`). Uma construção pode ocupar mais de uma célula (`Size`, a partir do canto de menor x e y): `BuildingAt` responde por todas, `GateOf` dá a porteira, e o `Pathfinder` faz as pessoas darem a volta. A apresentação desenha o cercado em duas partes, para os bichos ficarem entre elas.

`HasEnoughHands` e `HasRoomFor` limitam quantos vão atrás da mesma meta e da mesma fonte, para o grupo maior não correr todo para o mesmo arbusto.

### Acontecimentos, memória e jornal
Direção para os próximos marcos. Hoje `GameEvent` já registra tipo, minuto e envolvidos, mas `Colony.Events` guarda só os cem últimos: memória e história não podem depender dessa lista.

- Um acontecimento relevante tem identificador permanente, tipo, data, participantes e, quando houver, lugar. Crônica, memória, jornal e histórico das empresas leem o mesmo fato, cada um à sua maneira, sem conhecer uns aos outros.
- O fato existe mesmo que nenhuma notícia fale dele. Textos são montados a partir dos fatos, com modelos escritos e sem IA generativa.
- Memórias pessoais são salvas à parte do registro geral.
- Não registrar cada ação de cada pessoa: filtrar, agrupar repetições e usar totais. O estado atual continua sendo o que se salva; a partida não é reconstruída a partir dos acontecimentos.
- Proposta para o dinheiro, no Marco 3: todo valor sai de uma conta e entra em outra (partidas dobradas), e a interface nunca altera um saldo diretamente.

Os próximos sistemas autônomos seguem o mesmo desenho: poucos fatores que importam no contexto, frequência limitada e motivo registrado. O jogador muda as condições por comandos, sem ordens contínuas da interface.

Crises precisam de causa reproduzível. Cada marco testa um cenário de pressão e também a recuperação.

**O que existe (0.15).** `Chronicle.cs` define `ChronicleEntry` (id, tipo, minuto, pessoas, lugar e detalhes) e `Memory`. `Colony.Chronicle.cs` registra os fatos e calcula na hora as memórias de cada um (`MemoriesOf`), sem guardar cópias; o peso depende de quem participou e do tempo. `Colony.Promises.cs` cuida de confiança, pedidos, promessas e festas, e `Colony.Community.cs`, do roubo, da mata, do ritmo de trabalho e das tochas. Os textos nascem em `Texts.Describe(ChronicleEntry)`, na apresentação. Partidas da 0.14 abrem com uma crônica refeita a partir do que estava salvo. O jornal ainda não existe.

**Jornal (0.25).** `Colony.Newspaper.cs` decide quando a folha sai, quem a escreve, quem a lê e o que acontece com a notícia ruim. Uma `Edition` guarda só identificadores de fatos da crônica e os números do dia; as frases nascem em `Texts.Newspaper.cs`. Um fato novo da crônica entra no jornal quando ganha um peso em `ImportanceOf`. As edições são gravadas na partida, com valores padrão para as antigas, sem mudar a versão do salvamento.

**Cardumes (0.28).** `Colony.Shoals.cs` calcula, por ponto, a volta dos peixes (`ShoalGrowthPercent`), o rendimento (`CatchPercentOf`) e a tendência (`TrendOf`, comparada com a véspera). `WouldGather` diz se o grupo pesca ali por conta própria; a ordem do jogador ao fundador passa por cima. `NodeSnapshot` ganhou campos com valores padrão, e partidas antigas abrem com o que tinham.

**Fundador sem ordem (0.27).** `Colony.Helping.cs` conta a espera e escolhe o trabalho com `BestWork`, o mesmo cálculo dos moradores. `Order.IsOwnIdea` diz que a atividade veio dele, e não do jogador; toda ordem do jogador passa por `TakeOrders`. A espera e o "Ficar aqui" são gravados na pessoa, com valores padrão para partidas antigas.

**Banco (0.26).** `Bank.cs` define o cofre, as contas, os empréstimos e as respostas; `Colony.Bank.cs` decide quem abre, quem vai ao balcão e o que o banco responde (`Consider`), cobra às 18h e cuida de juros, herança e fechamento. O cofre é dinheiro de verdade e entra na conferência das moedas ao abrir uma partida. A tela lê a resposta e o motivo (`LoanAnswer`), e as frases nascem em `Texts.Bank.cs`. O banco é gravado com valores padrão para partidas antigas, sem mudar a versão do salvamento.

**Temperatura e neve (0.24).** `Colony.Climate.cs` calcula `Temperature` (décimos de °C), `TemperatureTrend` e `SnowCover` (0 a 1000) a partir da semente, da estação, da hora e da chuva, com os números de `climate`. Nada disso é gravado. `Foliage` diz a folhagem de cada planta e `Weather` a neve no chão, para o 2D e o 3D; a tela só lê os valores.

**Rumo e história (0.30).** `Story.cs` só lê: dos fatos da crônica e dos registros tira os capítulos (`Chapters`), as linhas de cada um (`Lines`), a página de um ano (`Year`) e a meta atual (`AimOf`). Nada disso é gravado, e por isso partidas antigas também ganham capítulos. `Colony.Remembrance.cs` guarda o que se perdia: `Beginnings` (onde e quando o grupo acampou e quem acendeu o fogo), um `BuildingRecord` por construção (quem ergueu, quem morou, quando saiu; tochas ficam de fora) e um `YearMark` por virada de ano. São campos novos e opcionais: a versão do salvamento não muda. As frases ficam em `Texts.Story.cs`, com ligações `p:<id>` e `l:<x>:<y>` que a tela resolve. `Main.Announce` manda uma novidade para a fila de avisos de `GameHud.Story.cs`, que não para o tempo; `IsBlocking` fica para decisões, casamento, sucessão e despedida.

**Fim da partida (0.36).** Quando `IsOver` vale, `Colony.Ending.cs` fecha a história (`CloseStory`): as crianças que restaram e os visitantes partem de barco, com o fato `Left` que já existia. `Ending.Of` só lê a crônica e os registros e devolve o que a última página conta; as frases estão em `Texts.Ending.cs`. `SaveStore.KeepFamily` guarda a partida encerrada em `familia-<semente>-<n>`, fora da lista de salvamentos, e `Families` esconde a que voltou a viver em um salvamento mais novo. Na tela, `Main.StartEnding` conduz a despedida por segundos reais, com o relógio da simulação parado: `PullBack` nas duas câmeras, `LetFireDie`, `ColonyView.SailedMinutes` para o barco e, por fim, `EndingPage`. Rever uma família abre a mesma partida já no fim da despedida.

**Moradia que cresce (0.38).** A cabana e a casa não são construções novas: são a mesma `Building` do tipo `Tent`, com `Stage` (`HomeStage`) e, na obra, `Rebuild` com a próxima etapa. Assim continuam valendo dono, conforto, conserto e registro. `IsComplete` segue verdadeiro durante a obra, porque se dorme ali; quem pergunta se há trabalho usa `IsUnderWork`, e o custo e o tempo vêm de `WorkRuleOf`, nunca direto de `Rules.Buildings`. `PartnerId` é o segundo dono, e `Shelters` diz se a moradia é de uma pessoa. `Colony.Homes.cs` decide às 8h quem começa uma obra. No desenho, a obra tem uma parte de trás e uma da frente, com a barraca no meio (`ColonyView.Homes.cs`); no 3D, um modelo só.

**Cara de cada casa e proporção (0.54).** `ColonyView.DwellingOf` decide a forma, o telhado, a cor e o remendo de uma casa pronta, só com o que a partida já guarda, e confere isso uma vez por hora do jogo. No 2D a casa é um desenho com duas camadas por cima (pintura e remendo); no 3D, paredes, telhado, pintura e remendo são modelos separados. Assim a cor não multiplica os arquivos. `ShapeOf` dá, em células, os pontos da placa, da chaminé e da janela, para os dois mundos. O tamanho do adulto é `Stature`, o dos bichos `SizeOf` e o das árvores `TreeSize`; as construções crescem pela lista `GROWN` das ferramentas de arte. Quem criar um desenho novo compara com um adulto de 0,9 célula de altura.

**Naufrágio e promessa (0.33).** O casco é uma fonte (`NodeKind.Wreck`) na célula de atracação, criada só em partida nova quando o cenário traz `arrival.isWreck`; `Colony.Wreck` nulo quer dizer partida antiga, com o barco inteiro. Ninguém o toca sem `BreakWreck`; `WreckToBreak` limita as mãos, e `WreckRecord` guarda quem trabalhou e quando acabou. `Colony.Vow.cs` decide às `vow.hour` se é noite de falar da promessa (`IsVowDue`), tira as opções de fatos da partida (`VowOptions`) e escolhe o lugar da tábua, que bloqueia obra. A palavra quebra onde a escolha acontece: `BreakWreck`, a política de cortar a mata, mandar alguém embora ou uma morte por fome. `ColonyView.BoatModel` escolhe o desenho do barco para os dois modos, e as frases ficam em `Texts.Vow.cs`. O formato do save sobe para 5.

**A noite mais fria (0.35).** `Colony.ColdNight.cs` cuida da segunda noite de cada inverno: aviso na véspera, frio maior na barraca (`TentColdPercent`) e, só no primeiro ano, o encontro. Às `coldNight.hour` ele grava um `ColdNight` com o que havia e liga `IsColdNightDue`; `ColdNightOptions` lista só as saídas para o que falta, e `FaceColdNight` recebe a resposta. Sem resposta, vale "cada um com o que tem" ao amanhecer. O registro guarda quem gelou, quem passou fome e quando o fogo apagou, e dele saem a linha da crônica (`StoryNote.ColdNight`) e o aviso da manhã: nada é escrito à mão na crônica. `ColdSnap`, em `Colony.Climate.cs`, faz dessa a noite de menor temperatura em qualquer partida. Na tela, `Main.AskColdNight` aproxima a câmera e `ColdNightPanel` mostra as pessoas com a roupa que têm.

**Obras propostas (0.31).** `Colony.Proposals.cs` olha, uma vez por dia, o que falta à vila (`WantedWorks`, do mais urgente ao que pode esperar), escolhe quem mais sente a falta e um lugar livre, e guarda uma `Proposal`. `Answer` recebe a resposta de quem lidera. Aceita, ela usa a mesma guarda de material (`SavingFor`) e a mesma obra que o botão da barra; não há segundo caminho de construção. `Proposal`, `PostponedWorks`, `ProposedBy`, `Look` e `Address` são campos opcionais do save, e por isso o formato continua 4. `Guide` só mostra o estado da proposta. Na tela, `Main.AskProposal` abre a conversa, `Texts.Proposals.cs` tem as falas, e `FounderPicker` a escolha do fundador; a figura sai de `ColonyView.LookOf`, igual nos dois modos.

**Fim do dia (0.29).** `Colony.Evening.cs` decide às `evening.startHour` se o grupo para (`EveningShortage` diz o que falta) e guarda só o dia, em `EveningDay`. `IsEvening` vale até escurecer; depois, `IsUpLate` diz quem continua acordado, pelo fôlego, pelos amigos presentes e por um sorteio da noite. Ninguém fica sozinho, porque a pergunta depende dos outros. Sem roda pronta, o lugar é colado ao fogo; com ela, os bancos. `Colony.Gestures.cs` cuida das paradas de cada um: o hábito vem do cenário (`gesture`), fica na pessoa e no salvamento, e `Person.Gesture` conta os minutos sem apagar a ordem. São campos novos e opcionais: a versão do salvamento não muda. Os números estão em `evening`, em `data/rules/survival.json`; em tempo normal, 2 minutos passam em 1 segundo (eram 6 até a 0.48.2).

**Primeira semana (0.23).** `Colony.FirstWeek.cs` cuida da escolha dos mantimentos, da hora das histórias, dos desejos e do fim da semana. Nada disso tem registro próprio no salvamento: o que já foi contado ou cumprido sai da crônica, e a escolha, das decisões. As histórias e os desejos estão no cenário (`first_landing.json`), e os números, em `firstWeek`, em `survival.json`. `Guide.WeekTasks` dá a lista de objetivos. `IsFounderAsleep` diz quando o sono começou de fato; a velocidade em si é da apresentação (`Main.FollowSleep`).

**Quem está parado (0.23).** `Colony.WhyIdle` devolve a causa (`IdleCause`) pelas mesmas contas de `ChooseWork`; a tela só a escreve (`Texts.Idle.cs`). `IdleKind.Unknown` é falha a corrigir, e um teste percorre uma partida para garantir que não apareça.

**Primeira missão (0.22).** `Colony.Mission` diz a etapa: na praia, montando o acampamento ou encerrada; partidas antigas abrem sem missão e com a fogueira pronta. `Colony.FirstMission.cs` cuida da escolha do lugar (`SurveyFrom`, `CanCamp`, `ChooseCamp`), da fogueira e do relato da primeira noite (`FirstNight`); `Guide.MissionGoals` dá a lista de objetivos que a tela mostra. `Colony.Hauling.cs` faz o material de uma obra sair do estoque nas mãos (`CargoUse.ForSite`): a obra só avança até onde o material entregue permite, e uma carga interrompida volta ao estoque. Os números estão em `firstMission` e `hauling`, em `survival.json`. Todo desenho novo do 2D precisa do ponto de apoio em `Sprites.Anchors`; sem ele, aparece fora do lugar.

**Negócios (0.21).** `Business` é uma entidade própria, com id, dono, oficina, caixa, quem trabalha nela e as contas dos últimos dias; fechado, continua salvo, porque a crônica e as memórias o citam. `Colony.Business.cs` cuida da abertura, da contratação, do preparo, do acerto das 18h e da herança. `Order.BusinessId`, `Cargo.BusinessId` e `MarketLot.BusinessId` ligam o trabalho, a carga e a mercadoria ao negócio. O caixa entra na soma conferida de `CoinsIssued`. `StateOf` diz por que um negócio está parado, para a tela não adivinhar.

**Moedas e banca (0.20).** `Colony.Market.cs` guarda as mercadorias à venda (`MarketLot`, com o dono), os preços e o movimento por dia. A casa (`House`) não é salva: sai das relações, com o par e os filhos menores, e soma as moedas de cada um (`Person.Coins`). A madeira da casa fica na barraca (`Building.Wood`). `Cargo.Use` diz de quem é a carga: do grupo, para vender, para casa ou comprada pela caixa comum; só a do grupo e a da caixa entram no estoque. `CoinsIssued` é a soma de todas as moedas que existem, conferida pelos testes a cada minuto e ao abrir uma partida. O que aparece no balcão sai de `ColonyView.GoodsOnSale`, que os dois mundos usam.

**Contas do estoque (0.19).** Nada mexe em `_stock` diretamente: `AddToStock` e `TakeFromStock`, em `Colony.Ledger.cs`, pedem o motivo (`StockFlow`) e anotam por dia, recurso e motivo. Um teste confere a cada hora que as anotações explicam toda mudança no estoque. Só os últimos `keepDays` dias ficam guardados. O save guarda o nome do motivo, e não o número; um motivo novo entra no grupo dele, das entradas ou das saídas. O material guardado para uma obra (`SavingFor`) soma na meta de madeira e pedra e trava só os gastos por gosto.

**Ofícios (0.18).** `Colony.Trades.cs` soma a falta de cada meta por hora e, uma vez por dia, deixa uma casa se dedicar a ela. O ofício é um dado da pessoa (`Trade`) e só pesa na escolha de trabalho, no humor e no rendimento.

**Tempo livre (0.16).** `Colony.Pastimes.cs` escolhe um passatempo só depois que não há trabalho, nunca com gente dormindo, em festa ou de folga, e a pessoa o larga quando uma meta precisa dela. Uma lição ou um passeio em dupla são duas ordens que apontam uma para a outra (`Order.TargetId`), e `CompanionOf` devolve o par. O conforto fica em `Building.Comfort`, o calçamento em `TrailCell.IsPaved` e a muda em `ResourceNode.IsPlanted`; partidas antigas abrem sem nenhum deles. Os números estão em `pastimes`, em `data/rules/survival.json`. Na apresentação, `ColonyView.Pastimes.cs` escolhe lugar, gesto e objeto, e o calçamento é pintado pelo shader do chão.

## População em escala
- Agentes detalhados para habitantes próximos ou envolvidos em eventos.
- Simulação simplificada para habitantes ativos distantes.
- Agregação estatística para grupos pouco relevantes no momento.
Preservar resultados importantes ao alternar níveis de detalhe.

O plano de medição, agenda e níveis de detalhe está em [PERFORMANCE](PERFORMANCE.md).

## Mapa
Grid/chunks configuráveis; dados de terreno separados da representação; construções e redes por coordenadas/IDs; carregamento seletivo. Avaliar TileMapLayer, desenho em lote e instancing conforme benchmark.

O protótipo lê o terreno de `data/maps/*.txt`, um caractere por célula. Um `TileMapLayer` invisível, com células de 64x32, só converte coordenadas; quem pinta terra e água é `assets/shaders/ground.gdshader`, em um único polígono, a partir de uma textura com um pixel por célula. Pessoas, construções e fontes são desenhadas por um só Node, `ColonyView`, que só desenha o que aparece na tela e ajusta o detalhe ao zoom. As sombras saem dos mesmos desenhos, deitados conforme o sol ou a fogueira, em um grupo à parte (`Shadows`). Mapas procedurais ou manuais continuam em aberto: o domínio recebe um `WorldMap` pronto, qualquer que seja a origem.

## Trânsito e logística
Ruas e rotas como grafos. Começar com caminhos simples e A*. Adicionar capacidade, congestionamento, interseções e transporte público gradualmente. Usar fluxo agregado quando veículos individuais forem desnecessários.

## Persistência
Salvar versão do formato, semente/configuração do mundo, tempo, IDs e entidades, estoques, edifícios, redes, políticas, pesquisas, relações e eventos pendentes necessários. Criar migrações e backups. O formato é JSON com número de versão, e cada migração tem um teste.

### Formato atual
Arquivos JSON em `user://saves`, com `version` e `game` (`ColonySnapshot`). O jogador tem cinco espaços; o primeiro é `partida.json`, o arquivo único das versões até a 0.10. O jogo também salva sozinho ao amanhecer e ao sair, trocar de partida ou voltar ao menu: cada partida, reconhecida pela semente, guarda os três automáticos mais novos, e só as cinco partidas mais recentes mantêm os seus (`SaveStore`). A gravação usa um arquivo temporário e guarda o save anterior como `.bak`, lido quando o principal falha. O mapa e as regras vêm dos dados do jogo, não do save. A versão 2 trocou os abrigos coletivos por barracas com dono; saves da versão 1 são convertidos ao abrir. A versão 3 acompanhou a mudança do ano de vida, de três para doze dias: a conversão mantém a idade de cada um (`docs/LIFE_CYCLE_AND_FAMILIES.md`, seção 6). O clima não é salvo: chuva e estação saem do dia e da semente da partida. A versão 4 marcou os fatos novos da 0.28.3, como as pegadas dos lobos, que as versões anteriores não leem; a 3 continua abrindo sem conversão. A versão 8 trouxe as etapas da moradia (0.38). Um campo novo com valor padrão seguro, como o fôlego e a semente, não muda a versão. Ao abrir um save antigo, o cenário completa as fontes, as ferramentas e os animais que ainda não existiam. Ao mudar o formato, aumente `SaveFile.CurrentVersion` e converta as versões antigas.

**Partidas de outra versão (0.30.1).** O envelope também anota `gameVersion`. `SaveFile.Open` separa dois casos: arquivo danificado, que abre a cópia `.bak` e avisa de que dia ela é; e arquivo inteiro que esta versão não entende, que lança `OtherVersionException`. Este nunca abre a cópia, e `SaveStore` não grava por cima dele, nem no automático. Ao abrir uma partida gravada por outra versão do jogo, `SaveStore.Open` guarda antes um arquivo `antes-…`, que nenhum salvamento toca; ficam os dez mais novos.

Regras para quem muda o save:
- Valor novo em um tipo que vai para o save, como um fato da crônica, pede aumento de `CurrentVersion`: versões anteriores não o leem.
- Versão de teste tem número próprio em `project.godot`, para a cópia e os avisos funcionarem.
- A cada versão entregue, acrescente uma partida dela em `tests/Domain.Tests/Infrastructure/OldSaves`, gravada pelo próprio código da versão. As que já estão lá não se refazem.

## Testes
Quando rodar cada um está em `docs/AI_CONTEXT.md`, "Como testar".

Unitários para economia, necessidades, produção, políticas e pesquisa; integração para cadeias e infraestrutura; testes de save/load; determinismo; desempenho com mapas e populações crescentes.

## Estrutura sugerida
```text
novos-horizontes/
  project.godot
  addons/
  assets/
  data/
  scenes/{main,world,buildings,characters,ui}/
  src/{Domain,Application,Infrastructure,Presentation}/
  tests/
  docs/{GDD,ARCHITECTURE,SOCIETY,ECONOMY,TECHNOLOGY,ROADMAP,AI_CONTEXT,DECISIONS}.md
  CLAUDE.md
  README.md
```

## Clique, seleção e painéis
- `WorldView.PickAtScreen` diz o que está em um ponto da tela, para o clique e para o cursor: um `Pick`, com a célula e a coisa (`Thing`: pessoa, bicho, construção, fonte, fogueira ou barco). No 2D quem responde é o desenho (`ColonyView.Picking.cs`, que anota de quem é cada figura desenhada); no 3D, o volume (`Colony3D.Hit`). Com uma ferramenta na mão, `IsPickable` deixa passar só o chão ou, para demolir, as construções.
- `Main.ClickThing` decide entre dar a ordem e abrir o painel. `GameHud.Selected` guarda a única coisa escolhida; o painel sai dela, e abrir um fecha o outro. A coluna da direita encolhe e rola para não ficar por baixo do painel.
- `Main.Obey` responde a toda ordem dada com um clique no mundo: `ColonyView.ShowOrder` guarda o anel (`OrderMark`), que os dois mundos desenham por cima do resto, no tempo de quem joga. Na regra, `Colony.GiveFounderOrder` mantém o progresso quando a ordem é a mesma e encerra o descanso quando é outra.
- `ColonyView.HasSlack` diz o que aceita um clique que passou perto, no 2D e no 3D; pessoas ficam de fora, e quem ocupa a célula apontada (`IsBare`) vem antes da folga do vizinho.
- `Texts.Describe(Thing, Colony)` monta a ficha (`Sheet`) só com o que a simulação sabe, e `ThingPanel` mostra a de qualquer construção ou objeto. Uma construção nova precisa só da sua ficha. Moradores e a roda têm painel próprio.
- `tests/Scenes/things_test.gd` clica em cada um deles, nos dois mundos, em cima da partida pronta `tests/Scenes/village.json`.
- `Main.Drag` separa o arraste do clique direito: abaixo de 6 pontos, é clique e larga a ferramenta. `CameraPan` lê as teclas e a borda da tela, e as duas câmeras só recebem quanto andar.
- `KeyBindings` troca as teclas do `InputMap` e guarda só as que o jogador mudou. Texto que cita tecla usa `KeyBindings.NameOf`, nunca a letra escrita.
- `Texts.Lessons` monta a página Caderno (o antigo Conhecimento) a partir do que a partida já mostrou. Um sistema novo com janela de apresentação põe o texto em uma constante `...Lesson` e a acrescenta ali.
- A câmera só sai de onde o jogador a deixou por um pedido dele: voltar ao fundador, ver o acampamento, "ver no mapa" ou achar alguém. `ShowPlace` desliza até o lugar, nos dois mundos. Nenhum acontecimento a move; `tests/Scenes/fireside_test.gd` confere com uma história junto do fogo.

## História de abertura
`OpeningStory` mostra, antes da chegada, os quatro quadros de `assets/opening/0*.png` com os textos de `Texts.OpeningFrames`: 22 segundos ao todo, com ambiente e sons próprios de cada quadro. Depois a partida começa com o grupo na praia. A cena do barco, `Arrival`, no 2D ou no 3D, fica guardada: volta com `ShowsBoatArrival` em `Main`. Com cinco ou mais textos ela ainda sabe contar as cinco cenas antigas da 0.39, que nenhuma partida usa hoje; o texto inteiro delas segue na Crônica. A partida já existe por trás, parada no minuto zero e sem ser desenhada. A cena só mostra: `Main` avança o tempo dela, passa os textos dela ao `NarrationPanel` e toca os sons que ela pede. Nas cenas antigas, o céu usa `sunset.gdshader`, o mesmo do menu, com outras cores; a água da frente é `swell.gdshader`, e a conta da onda se repete em `WaveAt`, para o barco subir com ela. Os lugares da porta, da lanterna, da linha d'água e do mastro foram medidos nos desenhos: `tools/art/render_opening.py` os escreve ao gerar cada um. Os desenhos saem da memória quando a história acaba.

## Paisagem viva
Plantas e bichos de enfeite, iguais no 2D e no 3D, sem nada no domínio além de `Lagoons`, que separa a lagoa do mar. `Landscape` os espalha a partir do mapa da partida, de qualquer tamanho, e só refaz a conta quando muda uma construção ou uma trilha. Ele não olha o que já foi descoberto: na parte coberta, quem esconde é o desenho (`SeenAt` no 2D, a textura `seen` no 3D), para abrir a neblina não custar uma conta nova. `Lagoons.StillPartsOf` separa a água parada do riacho: marrecas e peixes só vivem na parada. `Wildlife` move os bichos à vista; o passeio sai do relógio, e o susto é a única memória. As plantas rentes ao chão são desenhadas por `GroundDetails`; as altas e os bichos, por `ColonyView.Landscape.cs`. No 3D, `Plants3D` e `Colony3D`. Os modelos dos dois mundos nascem de `tools/art/landscape.py`.

**Bordas (0.66).** `WorldView.PaintEdges` faz uma vez, por mapa, a textura `edges`, com um ponto por célula: quanta mata (vermelho) e quanta areia (verde) há até duas células. Os dois shaders do chão a usam para o capim secar e rarear perto da praia e para as folhas da mata saírem dela. `Landscape` recebe de quem desenha a conta de terra (`LandAt`), porque a beira do mar é torta e não segue as células: com ela acha, uma vez por partida, a linha em que a maré deixa algas e galhos. No 2D, esses desenhos compridos são espelhados para acompanhar a praia.

## Mundo em 3D
Fica em `src/Presentation/World3D` e só é montado quando o jogador o liga.

Os mesmos modelos de pessoas são a fonte das folhas do 2D: `tools/art/render_sheets.py` os fotografa em cada postura (`Figure3D.Sheets.cs`) e monta as folhas `assets/sprites/{people,elder,kid,child}_N.webp`, todas com as mesmas posturas.

- `Stage3D` junta as partes e é o que `Main` conhece; `OrbitCamera` gira em volta de quem se acompanha.
- `Ground3D` cria o relevo a partir do mapa e converte entre o plano do 2D, em pixels, e o espaço, em metros (célula de 1,75 m).
- Em `worn.gdshader`, a aspereza abaixo de 0,06 marca a peça que fica debaixo de um telhado e não recebe neve; `things.py` a grava em peças com `sheltered`.
- `Island3D` desenha chão, mar e capim; `Sky3D`, sol, lua e névoa; `Rain3D`, chuva e neve em volta do que a câmera olha; `Gulls3D`, as gaivotas.
- `Plants3D` desenha as plantas de enfeite, em pedaços que somem com a distância.
- `Colony3D` escolhe a forma de cada coisa da partida; `Figure3D` e `PoseBook` movem as pessoas; `Signs3D` desenha barras e avisos.
- `ColonyView.Figures.cs` entrega lugar, direção, postura e objeto de cada pessoa aos dois mundos. Um gesto novo entra em `tools/art/render_people.py` e passa por `tools/art3d/people.py` e `tools/art/render_sheets.py`.
- Modelos e texturas: `python3 tools/art3d/{textures,plants,things,people}.py`; os dois últimos pedem `bpy` e `imagequant`. `people.py` pede também a pasta do pacote `anny` 0.6.2 do PyPI, extraída, na variável `HUMAN_BASE`; dela `human_base.py` lê só a malha humana do MakeHuman, de licença CC0.
- Corpos: cada `person_N.glb` tem uma malha para o rosto (formas de idoso e de criança) e outra para a roupa (forma recolhida, para caber sob o casaco). O casaco de pele é um modelo à parte, com uma forma para quem se senta.
- No 3D leve, os modelos trocam mais cedo pela versão com menos triângulos e cai menos chuva (`Stage3D.SetQuality`).


## Evolução das decisões dos moradores
Especificada em `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md` e ainda não implementada. Parte do que existe em `Colony.Settlement.cs` (`WorkChoice`, `HasEnoughHands`, `HasRoomFor`) e em `LivestockTasks`, sem um segundo planejador nem estoque paralelo.

## Decisões pendentes
Desempenho no PC de referência; formato dos dados de recursos e construções.
