# Inventário de funcionalidades — existente, parcial e planejado

**SHA auditado:** `090b5c4d4a066e2eb467c61dffb9727a25e29647` (`main`, 26 dez 2026)
**Origem:** Issue #145 — auditoria interna executada somente leitura sobre o código nesse SHA.
**Regra de manutenção:** quem atualizar este inventário declara o novo SHA auditado no topo; inventário sem SHA envelhece em silêncio, porque outras frentes mexem no repositório em paralelo. Onde este documento divergir do código no SHA declarado, vale o código e o documento deve ser corrigido.

## Como ler

- **Existe:** implementado no SHA auditado, com evidência locável (arquivo/símbolo). Não significa validado em playtest humano, salvo quando dito.
- **Parcial:** implementado com escopo ou limite relevante, declarado na linha.
- **Planejado:** só documento de direção, issue ou PR fora da `main`.
- **Não definido:** sem código nem decisão localizada nos caminhos auditados.

Achado de pesquisa comparativa não é funcionalidade existente. A consolidação da rodada 1 de pesquisa (Frostpunk, Against the Storm, RimWorld, Banished) vive em comentário na Issue #145; o relatório completo fica fora do repositório, por decisão de Ronan em 26 dez 2026. Xbox é referência de interface/controle, não decisão de plataforma.

**Declaração central:** o pousio / “A mata que lembra” do PR #105 **não está na `main`** auditada — nenhuma ocorrência em `src/` ou `tests/`; só registro documental como PR em rascunho. Idem domicílio compartilhado (#104). `docs/DEVELOPMENT_STATUS.md` é foto de `b915227`/0.27 e está defasado em relação a este SHA.

## Mudou depois deste SHA

A versão 0.30 (`8e6bae3`, PR #146) entrou na `main` depois da auditoria. As tabelas abaixo continuam descrevendo `090b5c4`; nestes pontos, vale o que está aqui:

- **Crônica (seção 4):** capítulos que viram por fato, página do ano, filtro por pessoa, nomes e lugares clicáveis. Alerta clicável continua planejado.
- **Avisos (seções 3 e 4):** quase todas as novidades chegam em um aviso discreto com "Ler". Só decisão, casamento, sucessão, despedida, último animal da espécie e o começo da partida param o tempo.
- **Objetivos (seção 3):** há sempre uma meta à vista, com o motivo.
- **Construções (seção 5):** a partida guarda quem ergueu cada uma e quem morou nela, mesmo depois de demolida.

A versão 0.32 muda as seções 1 e 2: WASD e setas movem a câmera, e o fundador anda só por clique; o botão direito arrasta e o do meio gira no 3D; as teclas se trocam (`src/Presentation/KeyBindings.cs`); há pausa ao trocar de janela, texto a 150%, sinais além da cor (`Signals.cs`) e a página Conhecimento (`KnowledgePanel.cs`).

Evidência da 0.30: `src/Domain/Survival/Story.cs`, `src/Domain/Survival/Remembrance.cs`, `src/Presentation/Hud/ChroniclePanel.cs`, `src/Presentation/Hud/GameHud.Story.cs` e `tests/Domain.Tests/Survival/StoryTests.cs`.

## 1. Controles, câmera e interação

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| WASD/setas movem o fundador (não a câmera) | Existe | `project.godot:23-38`; `src/Presentation/Main.cs:959-966` (`SteerFounder`) |
| Câmera segue o fundador; arrastar solta, WASD recentraliza | Existe | `Main.cs:193,961-964`; `CameraController`/`OrbitCamera` (`Follow/Pan/Recenter`) |
| Pan por botão do meio e por borda da tela (desligável) | Existe | `project.godot:41`; `src/Presentation/World/EdgePan.cs` |
| Zoom por roda e `+`/`-` ancorado no cursor | Existe | `CameraController:ZoomBy` (0,4–4×); `OrbitCamera:ZoomBy` |
| Girar/inclinar câmera (Q/E, botão direito) | Parcial | Só no 3D; no 2D Q/E são teclas mortas |
| Clique esquerdo contextual; clique direito cancela ferramenta | Existe | `Main.cs:272-281` |
| Esc em camadas; Tab recolhe colunas | Existe | `Main.cs:284-298`; Tab colapsa estados mistos das colunas |
| Espaço pausa; 1/2/3 velocidades (pausa/1×/3×/10×) | Existe | `project.godot:63-78`; `Main.cs:82` |
| F5/F9 salvar/carregar, F11 tela cheia, M silenciar | Existe | `project.godot:83-98` |
| Troca 2D ↔ 3D na mesma partida/save/HUD | Existe | `DisplaySettings.cs:36-42`; padrão 2D, 3D “em teste” |
| Remapear teclas | Planejado | Aprovado na #142; sem código no SHA |
| Gamepad, toque | Não definido | Sem código nem doc no SHA |
| Navegação por teclado nos painéis da partida | Parcial | Menu navegável; botões do HUD sem foco de propósito (Espaço pausa) |

Conflitos: WASD nunca move a câmera diretamente e recentraliza no fundador; botão direito tem dois donos no 3D (cancela ferramenta e gira câmera); paridade 2D/3D não declarada. Direção de controles unificados: Issue #142.

## 2. Interface e informações

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| Barra superior (data, temperatura, velocidades, estoque, menu, som) | Existe | `src/Presentation/Hud/GameHud.cs:428-449,804-858` |
| Coluna de moradores e coluna “Andamento” recolhíveis | Existe | `PersonRow.cs:91-124`; `GameHud.cs:873-922` |
| Barra de ações com revelação progressiva | Existe | `GameHud.cs:71-108,580-622` |
| Um painel principal por vez, sem pausar a simulação | Existe | `GameHud.cs:359-367`; regra em `docs/UI_UX.md` |
| Painéis contextuais (pessoa, coisa, estoque, ferramentas, prioridades, banco, negócios, moedas, roda) | Existe | `src/Presentation/Hud/*Panel.cs` |
| Hover com informação e ajuda de teclas | Existe | `Main.cs:1262`; `Texts.cs:31` |
| Cinco grupos embaixo: Construir, Moradores, Trabalho, Armazém e História | Existe (0.52) | `GameHud.Dock.cs` |
| Moradores: retratos, filtros, busca pelo nome, casas com rostos e ficha em duas páginas | Existe (0.53) | `GameHud.People.cs`, `PersonRow.cs`, `HouseRow.cs`, `PersonPanel.cs`, `Portrait.cs` |
| Construir e Trabalho: cartões com desenho, custo e o que falta; prioridades com rostos; ferramentas com o desgaste | Existe (0.56) | `PictureCard.cs`, `Drawer.cs`, `LevelPicker.cs`, `PriorityPanel.cs`, `ToolPanel.cs` |
| História: livro da Crônica com capítulos, anos e pessoas, folha do jornal e Caderno (o antigo Conhecimento) | Existe (0.61) | `ChroniclePanel.cs`, `NewspaperPanel.cs`, `KnowledgePanel.cs`, `BookPages.cs`, `BookParts.cs`, `GameHud.Books.cs` |
| Armazém: prateleiras com pilhas, contas de cada recurso, moedas, negócios e banco com rostos | Existe (0.60) | `StockPanel.cs`, `StockShelf.cs`, `CoinsPanel.cs`, `BusinessPanel.cs`, `BankPanel.cs`, `StorageParts.cs` |
| Faixa do alto com estoque e velocidades em desenho; cartão do objetivo que recolhe | Existe (0.52) | `GameHud.TopBar.cs`, `GameHud.Story.cs`, `GameHud.Columns.cs` |
| Painéis só com o teclado, "Reduzir movimento" e janelas de decisão com título e rosto | Existe (0.64) | `GameHud.Keyboard.cs`, `Motion.cs`, `GameHud.Dialog.cs`; ordens no mapa ainda pedem o mouse |
| Categorias Governo, Ciência e Mundo | Planejado | `docs/UI_UX.md`, seção 3.3, sem implementação |
| Alerta clicável até o problema | Planejado | `docs/UI_UX.md:240-249`; hoje alerta é só texto |
| Busca e seleção de várias construções, minimapa | Planejado | `docs/ROADMAP.md:85`; `docs/OPENING_EXPERIENCE.md:427`; sem código |
| Acessibilidade além de escala de texto | Não definido | Daltonismo, reduzir movimento e foco no HUD sem implementação |

## 3. Tutorial e conhecimento

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| História do Constância, em seis cenas, pulável e guardada na Crônica | Existe (0.39) | `OpeningStory.cs`; `Texts.Opening.cs`; `NarrationPanel.cs`; sem voz gravada |
| Descobertas do primeiro ano, cada uma nascida de um fato | Existe (0.40) | `Colony.Discoveries.cs`; `Texts.Discoveries.cs`; os sinais em outra ilha ficam para a primeira viagem |
| Chegada em naufrágio, narrada, pulável | Existe (0.33) | `Arrival.cs`; o casco pode ser desmontado (`Colony.Vow.cs`) |
| Promessa para quem vem depois | Existe (0.33) | `Colony.Vow.cs`; na 0.49, quem herda mantém, adapta ou deixa de lado |
| Valores da família e herdeiro com opinião | Existe (0.49) | `Colony.Heritage.cs`; faltam ofício das crianças e lugares abandonados |
| O que contar às crianças sobre o Constância | Existe (0.49) | `Colony.Tale.cs`; o nome do barco que parte espera a travessia |
| A noite mais fria do primeiro inverno, com escolha só se faltar algo | Existe (0.35) | `Colony.ColdNight.cs`; `ColdNightPanel.cs`; doenças ficam para o Marco 4 |
| Quadro “Próximo passo” derivado do estado, com seta e botão pulsante | Existe | `src/Domain/Survival/Guide.cs:86-90`; `GameHud.cs:685-727` |
| Dicas dos controles e de onde fica cada informação, uma por vez | Existe (0.49.3) | `Hints.cs`, `Texts.Hints.cs`, `GameHud.Hints.cs` |
| Objetivos da primeira missão e da primeira semana | Existe | `GameHud.cs:729-770` |
| Apresentações contextuais ao desbloquear sistema | Existe | `Main.cs:612-720` |
| Área “Conhecimento” e registro do apresentado/praticado | Planejado | Declarado inexistente em `docs/TUTORIAL_AND_KNOWLEDGE.md:11,65-76` |
| Dispensar/reensinar orientação | Planejado | `docs/TUTORIAL_AND_KNOWLEDGE.md:13-22` |

## 4. Notificações e histórico

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| Toast de evento/erro, alertas de situação com críticos destacados | Existe | `GameHud.cs:481-500,772-780`; `Reports.cs:285,357-372` |
| Acontecimentos recentes; Crônica por dia com filtro | Existe | `GameHud.cs:781-792`; `ChroniclePanel.cs:47-100` |
| Jornal com edições e notícia clicável até o lugar | Existe | `NewspaperPanel.cs`; `GameHud.cs:1087` |
| Fim da partida com a última página da Crônica e famílias guardadas | Existe (0.36) | `Colony.Ending.cs`; `Ending.cs`; `EndingPage.cs`; `SaveStore.KeepFamily` |
| Balões de fala e sons de aviso | Existe | `Speech.cs`; `Soundscape.cs`. Desde a 0.34, com direção, quatro famílias de aviso (`Notices.cs`) e placas na tela (`SoundCues.cs`) |
| Central de notificações / histórico de toasts | Não definido | Toast único e sobrescrito (`GameHud.cs:794-801`) |
| Clicar em alerta/crônica para ir ao fato | Planejado | `docs/UI_UX.md:332-341`; Issue #125 |

Conflitos: a 10×, o laço do tempo não para quando nasce um dilema (`Main.cs:591`); a janela abre no mesmo quadro, então em jogo fluido passa cerca de um minuto simulado, e em quadro lento podem passar até 20; pausa manual pode ser desfeita ao responder dilema/apresentação; alertas críticos nunca pausam. Direções: #143 (menu de pausa), #144 (pausa automática/notificações).

## 5. Construção e administração territorial

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| Catálogo de 11 construções | Existe | `src/Domain/Survival/Kinds.cs:57-91`; custos em `data/rules/survival.json:250-261` |
| Colocação com fantasma verde/vermelho e validação de terreno | Existe | `ColonyView.cs:88,460-473`; `Colony.cs:456-515` |
| Custo, transporte de material e obra por ordem | Existe | `Colony.cs:522-544`; `Colony.Simulation.cs:894,934` |
| Limites por tipo (1 por tipo; armazém escala; tocha máx. 4) | Parcial | `Colony.cs:170-173,517-520`; banco nunca colocável pelo jogador |
| Demolição com devolução parcial | Existe | `Colony.cs:546-598` |
| Suporte com as ferramentas livres, pegar e devolver, conserto na bancada | Existe (0.37) | `Colony.ToolRack.cs`; `ColonyView.Rack.cs`; ferramenta quebrada não tem conserto |
| Troncos para sentar em volta da fogueira | Existe (0.37) | `ColonyView.Rack.cs`; oito lugares; só desenho, sem custo |
| Desgaste e conserto autônomo | Parcial | Só barraca, armazém, galinheiro e chiqueiro desgastam (`Colony.Upkeep.cs:28-29`); condição 0 não vira ruína; desde a 0.51, o custo depende da moradia |
| Melhoria de moradia | Existe (0.38) | Conforto em 3 níveis, por passatempo; barraca, cabana e casa no mesmo lugar (`Colony.Homes.cs`, `HomeRule.cs`); sem ampliar nem voltar atrás |
| Casa do casal | Existe (0.38) | `Colony.Homes.cs`; no lugar de uma das duas barracas, com a obra visível |
| Estoque único com capacidade por recurso | Parcial | Base 40 + 80/armazém; sem estoque por prédio (`Colony.cs:63-64`) |
| Trilhas pelo uso e calçamento autônomo | Parcial | `Colony.Trails.cs`; calçamento do dia 26, só onde há movimento, e largura pelo uso (0.63); não desenhado pelo jogador |
| Rotação, fila de obras, zoneamento, lotes, distritos | Não definido | Orientação fixa; reserva de material para uma obra |
| Reforma, ampliação, mudança de uso, histórico do prédio | Planejado | `docs/BUILDING_LIFECYCLE_AND_REUSE.md` |
| Expansão, colônias, diplomacia, guerra | Planejado | `docs/TERRITORIAL_GOVERNANCE.md`, não implementado |

## 6. Economia e gestão

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| Estoque comum, metas por pessoa, prioridades do jogador | Existe | `Colony.Settlement.cs:31-86`; prioridades só após o dia 13 |
| Ledger do estoque (fluxos, dias até acabar) | Existe | `Colony.Ledger.cs:17-57`; visível do dia 17 |
| Guardar material para obra | Existe | `Colony.Ledger.cs:59-87` |
| Ofícios por falta repetida, com prática e níveis | Parcial | Do dia 28; escopo comida/madeira (`Colony.Trades.cs`) |
| Moedas, casas, banca com preço por falta/sobra | Parcial | Só comida e madeira têm preço; jogador não fixa preço |
| Negócios com contratação e salário | Existe | Até 3 empregados; gate dia 36 + banca + moedas (`Colony.Business.cs`) |
| Banco com depósito, empréstimo, juros e calote | Parcial | Um só, aberto por morador, nunca pelo jogador (`Colony.Bank.cs`) |
| Impostos, orçamento público, serviços | Planejado | `docs/ECONOMY.md`; nenhum imposto no código |
| Comércio externo e rotas | Planejado | Sem rota/contrato externo no código |
| Cadeias produtivas amplas | Parcial | Coleta → venda; indústria é direção futura; a primeira lavoura (0.44) dá só comida |

**Surplus sem conversão:** o excedente que não cabe no estoque é descartado (`Colony.Ledger.cs:117-124`); a banca não vende o excedente do estoque comum; água, pedra e pele não têm mercado; moeda é oferta fixa do barco, sem emissão pela produção.

## 7. Salvamento e qualidade de vida

| Funcionalidade | Estado | Evidência / limite |
|---|---|---|
| Versão de save e compatibilidade | Existe | `SaveFile.CurrentVersion = 3` (`src/Infrastructure/SaveFile.cs:13`); lê v1/v2 com conversão; outra versão é recusada |
| Slots manuais (5) e autosaves (3 por partida) | Existe | `SaveStore.cs:15-69`; autosave ao amanhecer e ao sair |
| Integridade com `.tmp`/`.bak` | Parcial | Sem checksum/fsync; save danificado aparece desabilitado |
| Velocidade e pausa | Existe | 0/2/6/60 min de jogo por segundo real (`Main.Speeds`) |
| Áudio (volumes, silenciar) | Existe | `AudioSettings.cs`; persistido fora do save |
| Vídeo (tela cheia, edge-pan, 2D/3D) | Parcial | Sem seletor de resolução/vsync; viewport 1280×720 com stretch |
| Tamanho de texto (3 escalas) | Existe | `DisplaySettings.cs:31-46` |
| Acessibilidade (remapear, daltonismo, reduzir movimento, idioma) | Parcial | Só texto, foco em menus, lista de controles e edge-pan desligável |
| Apagar/renomear slot | Não definido | Sem UI nem API localizada |

## 8. Simulação e progressão

| Sistema | Estado | Evidência / limite |
|---|---|---|
| Necessidades vitais | Existe | Só água, comida e abrigo/calor (`Kinds.cs:21`); sem higiene, doença ou necessidade social |
| Coleta, caça, pesca, ferramentas, fogueira, lobos | Existe | 5 recursos; sem conservação de comida |
| Primeira lavoura: canteiros de milho, uma colheita por ano | Existe (0.44; vários canteiros na 0.48) | `Colony.Fields.cs`; `Texts.Fields.cs`; falta pousio, solo que cansa, pomar e feno |
| Criação de animais | Existe | Só galinha e porco; sem pasto/feno |
| Autonomia de trabalho | Parcial | Pós-dia 13 por urgência/aptidão/confiança; antes é atribuição do jogador; informação perfeita, memória não retroalimenta escolha |
| Humor, estresse, lazer, confiança, promessas | Existe | `Colony.Mood.cs`; `Colony.Promises.cs`; fundador sem humor simulado |
| Clima de cada casa, com causa e desde quando | Existe (0.41) | `Colony.Climates.cs`; `HouseRow.cs`; `Texts.Houses.cs` |
| Rivalidade que nasce de um fato guardado | Existe (0.41) | `Grievance.cs`; não passa ainda para os filhos |
| Moradores que conhecem as matas e os pontos de pesca, ensinam e esquecem | Existe (0.43) | `Colony.Places.cs`; `Texts.Places.cs` |
| Caça em etapas, lança sem garantia e trilha dos lobos a conhecer | Existe (0.45) | `Colony.Animals.cs`; `Colony.Wolves.cs`; `ColonyView.Hunting.cs`; os lobos ainda não caçam |
| Relações (amigos, rivais, casal) | Parcial | Só 3 vínculos; sem grupos/facções; casal do líder exige comando → #115 |
| Famílias, nascimento, envelhecimento, morte natural | Existe | 1 ano de idade = 3 dias, uma estação (0.65); gravidez visível e adoção na 0.46 (`Colony.Births.cs`, `Colony.Adoptions.cs`; `docs/LIFE_CYCLE_AND_FAMILIES.md`, seção 4) |
| Morador que recebe quem chega de barco | Existe (0.47) | `Colony.Greetings.cs`; `ColonyView.Greetings.cs`; só com motivo tirado da simulação |
| Pais que levam os filhos aos lugares | Existe (0.47) | `PlanFamilyOuting`, em `Colony.Places.cs` |
| Rua com o nome de quem fundou a vila | Existe (0.47) | `Colony.Streets.cs`; uma só rua |
| Vila de até 40 moradores, com vários canteiros | Existe (0.48) | `Colony.Village.cs`; cresce conforme a comida do ano; acima de 40, não |
| Ilha coberta que se revela explorando | Existe (0.50) | `Colony.Exploration.cs`; `Veil.cs`; partidas antigas continuam com tudo à vista |
| Ilha de 80 por 80, com nascente, riacho, vaus e morro | Existe (0.50) | `data/maps/wide_island.txt`; só em partidas novas; o morro não muda o andar |
| Consumo da vila grande: fogo em cada casa, roupa que se gasta, praga na lavoura | Existe (0.51) | `Colony.Consumption.cs`, `Colony.Fields.cs`; só com mais de 16 pessoas ou três canteiros |
| Aprender um serviço, com quem ensina ao lado | Existe (0.57) | `Colony.Learning.cs`, `Texts.Learning.cs`; madeira, comida, pedra, obras, bichos e lavoura, a partir do dia 30 |
| Risco no trabalho: susto, ferimento, recuperação com quem cuida | Existe (0.59) | `Colony.Risk.cs`, `Texts.Risk.cs`; madeira, pedra e obras, a partir do dia 33. A caça tem o seu próprio risco |
| Trabalho ruim: limpeza, pedra e vigia à noite, com rodízio ou recompensa | Existe (0.62) | `Colony.Chores.cs`, `Texts.Chores.cs`; a partir do dia 36, com 8 moradores. Sujeira ainda não causa doença |
| Disposição de cada dia, com as causas na ficha | Existe (0.55) | `Colony.Disposition.cs`, `Texts.Disposition.cs`; quem trabalha e quem lidera, depois que o humor entra; o corpo e o passo ainda não a mostram |
| Lista por casas que se abrem | Existe (0.48) | `HouseRow.cs`, `GameHud.Columns.cs` |
| Casamento junto da fogueira | Existe (0.46) | `Colony.Weddings.cs`; `ColonyView.Family.cs`; sem separação nem nova união → #115 |
| Sucessão da liderança com aceitação | Existe | `Colony.Succession.cs`; sem dinastia, disputa ou lei de herança → #115 |
| Crônica, memória pessoal, jornal | Existe | Memória não muda decisões; Crônica é registro → #125, #132 |
| Clima e estações | Existe | 4 estações de 3 dias; temperatura exibida não é a que o corpo sente |
| Ecossistema/mata | Parcial | Pousio e memória da mata (0.37.1); toco, muda, jovem e adulta, mata antiga e nomes (0.42, `Colony.Growth.cs`); cardume por densidade. Faltam clima, solo e espécies |
| Ofícios, empresas, banco, banca | Existe | Escala de aldeia; sem sócios, indústria ou falência formal |
| Comércio externo, diplomacia, expansão | Planejado | Barcos trazem só pessoas; mapa único 40×40 |
| Ciência, tecnologia, educação | Parcial | Saber prático e ensino entre moradores; sem escola, biblioteca ou pesquisa |
| Governo e serviços públicos | Parcial | Liderança informal, dilemas e políticas temporárias; sem leis, impostos ou eleições |
| Fundador escolhível | Implementado na 0.31 | Nome, aparência e tratamento na tela Nova Partida (`FounderPicker.cs`), sem diferença de regra → #113 |
| Escala real | Existe (teto mole) | Chegadas param perto de 12; nascimentos teto 16 (19 com filhos do líder); sem bairros ou simulação agregada |
| Progressão | Parcial | Predominantemente por calendário (ver conflitos); orgânico só em ofício por falta, negócio/banco por iniciativa, casal/nascimento, visitante, cardume e preço |
| Virada para city-builder | Planejado | Teto atual é aldeia; critérios da virada são direção → #132 |

## Conflitos declarados

1. **Calendário × “nenhuma instituição antes da dor”.** A regra aprovada ainda não está no jogo (`docs/ORGANIC_PROGRESSION.md`). No código, disponibilidade é primariamente `Time.Day >= AvailableDay` (`Colony.cs:187-191`), dias reais: barraca 2, armazém 2, bancada 3, roda de conversa 14, galinheiro 18, tocha 18, chiqueiro 21, banca 31, oficina 36, mural/jornal 39, banco 45; assentamento 13, humor 14, ledger 17, ofícios 28, negócios 36. Dor antes do dia não antecipa; dia alcançado libera sem dor.
2. **WASD fundador × câmera** e botão direito com dois donos no 3D (seção 1; Issue #142).
3. **Acelerar × decisões:** em quadro lento a 10×, até 20 minutos simulados podem passar entre o dilema e a pausa; pausa manual pode ser desfeita pela resposta (seção 4).
4. **Escala:** aldeia de ~12–19 pessoas em mapa 40×40; cidade, bairros e simulação agregada não provados.
5. **Save:** `CurrentVersion = 3` lê 1 e 2 com conversão pontual; sem migração genérica nem leitura de versão futura.
6. **Documento × código:** `docs/DEVELOPMENT_STATUS.md` defasado (foto de `b915227`); desgaste e preço de negócio têm divergências menores entre docs e código, registradas na auditoria da Issue #145.

## Limitações desta auditoria

- Somente leitura de código no SHA declarado; nenhum teste, build ou playtest foi executado para este inventário. Prova existente na árvore é de domínio (xUnit), cena (Godot headless) e CI; resultado de CI neste SHA não foi verificado aqui.
- “Existe” é presença no código, não qualidade, diversão nem validação com jogador de fora.
- Issues citadas (#110, #113–#115, #125, #127, #132, #142–#145) são direção/registro; citação não autoriza implementação.

## Relações

- #145 — origem e consolidação da pesquisa comparativa.
- #132 — Estrela do Norte e seis atos; #127 — auditoria da era da sobrevivência.
- #142/#143/#144 — controles, pausa e notificações; #125 — Crônica.
- PR #105 — mata/pousio e seus quatro gates, fora da `main` auditada.

---
Agent: Muse
Agent-Role: documentation
Validation: not run
Validation-Reason: documentation/audit only; code read read-only at main 090b5c4d4a066e2eb467c61dffb9727a25e29647 on 2026-12-26, no build or tests executed
