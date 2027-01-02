# Estado do desenvolvimento

Foto do presente: onde o projeto está, o que está travado e o que ainda não foi
validado. Este arquivo responde "o que já terminou, com qual prova?" — não
substitui o `CHANGELOG`, as decisões em [DECISIONS.md](DECISIONS.md) nem o
histórico de commits.

**Foto de 28 dez 2026.** A `main` está no commit `52ee06b` (PR #201 mesclado). O inventário abaixo separa integração, CI, build automatizado, teste físico e playtest humano.

## Regra de manutenção

- Atualizar este arquivo **no mesmo PR** que muda o estado de um marco.
- Um item só é **Concluído** com critério de aceite fechado e **prova nomeada**
  (teste, build, trace ou partida jogada). Código escrito, branch verde ou PR
  aberto não é conclusão.
- Ao fechar uma frente, registrar também o que ficou **fora do escopo**, para
  adiamento de propósito não parecer esquecimento.
- Se este arquivo divergir do estado real do repositório, o repositório vence —
  e a divergência deve ser corrigida no próximo PR que tocar o marco.

## Auditoria operacional — 28 dez 2026

**Main:** `52ee06b69f1c6d5f3c806e1dcab8b8c563ebf5e3` (organização do estúdio, PR #201). A CI e o Build Windows desse commit estavam em execução no momento do inventário; não registrar como verdes até conclusão.

| Frente | Estado real em 28/12 | Evidência / bloqueio | Próximo passo |
| --- | --- | --- | --- |
| 0.57.3 — Construir e Trabalho (PR #193) | Em revisão; não integrada | Head `1bb688a`: export verde; teste ainda em execução. Revisão funcional favorável com ressalvas. Build Windows automatizado não prova execução em hardware físico. | Aguardar CI no mesmo SHA; corrigir este registro no fluxo da entrega; teste Windows físico e playtest humano. |
| QA de experiência e playtest (PR #200) | Processo proposto; não integrado | PR em rascunho, CI em execução no head inventariado. Não há participantes nem sessões humanas comprovados. | Reconciliar branch com main, concluir CI, confirmar participantes e build antes da sessão. |
| Frio ligado à temperatura (PR #197) | Em rascunho; validação atual não comprovada | Branch desatualizada em relação à main; não há CI verde confirmada no head atual. | Reconciliar base, executar CI completa e validar cenários/saves antes de recomendar integração. |
| Praça e canteiros (PR #199) | Em revisão; não integrada | CI e Build Windows automatizados verdes no head registrado. Revisão automática falhou por limite de uso; Windows físico não comprovado. | Revisão técnica independente, resolver findings e verificar comportamento/saves. |
| Aprendizagem e força inicial (PR #198) | Mesclada | Merge confirmado na main; simulações e testes registrados no PR. Windows físico continua sem evidência nesta auditoria. | Manter limitação de plataforma explícita; acompanhar equilíbrio em amostra maior. |
| Organização do estúdio (PR #201) | Mesclada | Commit `52ee06b`; CI e Build Windows ainda em execução no momento do inventário. | Confirmar ambos no SHA da main. |

**Limite de evidência:** build automatizado não equivale a teste em PC Windows/GPU físico; simulação automatizada não equivale a playtest humano. Não há evidência nesta auditoria de participantes recrutados ou sessões observadas realizadas.

**Rastreabilidade:** issue de execução [#202](https://github.com/adegacitta-ux/novos-horizontes/issues/202). Comentários de auditoria foram registrados nos PRs #193, #197, #199 e #200.

## Frentes

| Frente | Estado | Prova existente | Próximo passo |
| --- | --- | --- | --- |
| Versão 0.64 — nova interface, etapa 6: janelas de decisão, painéis só com o teclado e "Reduzir movimento" (`claude/project-thread-89k363`) | Aprovada pelo Ronan em 2/1, PR 292 | Nova `access_test.gd` em 2D e 3D. Formato das partidas igual; domínio sem mudança. Não validada por playtest nem em Windows físico | Opinião de quem joga só com o teclado |
| Versão 0.62 — vila grande, quinta parte: trabalho ruim, com limpeza, pedra e vigia à noite (`claude/project-thread-kjjdpi`) | Aprovada pelo Ronan em 02/01, PR 293. Não validada por playtest | Novas `ChoresTests` e cena `chores_test.gd` em 2D e 3D; partidas simuladas do dia 30 ao 55 e do 150 ao 164; detalhes no corpo do PR | Calendário real e clima (proposta do PR 275), depois o desafio da ilha |
| Versão 0.61.4 (0.59 em cima da 0.61.3) — vila grande, quarta parte: risco no trabalho (`claude/project-thread-kjjdpi`) | Mesclada em 02/01, PR 285, com o sim do Ronan; substitui o PR 204, fechado sem mesclar | Novas `RiskTests` e cena `risk_test.gd` em 2D e 3D; partidas simuladas do dia 1 ao 100 e do 150 ao 186; detalhes no corpo do PR | Quinta parte: trabalho ruim |
| Abertura em quatro quadros (PR 267, sem número de versão próprio) | Escolhida pelo Ronan em 2/1 | `opening_test.gd` refeita e `world_3d_test.gd` ajustada; detalhes no corpo do PR. Sons só conferidos pelo código, não ouvidos. Não validada por playtest nem em Windows físico | Ronan jogar e dizer se a cena do barco faz falta (guardada, `ShowsBoatArrival`) |
| Versão 0.61.3 (0.58 em cima da 0.61) — praça livre em volta da fogueira e canteiros encostados (`claude/project-thread-gax3zs`) | Aprovada pelo Ronan em 28/12 e em 2/1, PR 199 | `VillageTests`, com a praça e as fileiras; partidas simuladas até o dia 90 e do 100 ao 160; detalhes no corpo do PR | Ruas com hierarquia pelo uso |
| Versão 0.61 — nova interface, etapa 5: História, com o livro da Crônica, o jornal e o Caderno (`claude/project-thread-89k363`) | Mesclada em 2/1, PR 276, com o sim do Ronan | Nova `story_test.gd` em 2D e 3D. Formato das partidas igual; domínio sem mudança. Não validada por playtest nem em Windows físico | Etapa 6, acabamento e acessibilidade |
| Versão 0.60 — nova interface, etapa 4: Armazém, com prateleiras, contas de cada recurso, moedas, negócios e banco com rostos (`claude/project-thread-89k363`) | Mesclada em 28/12, PR 205 | Nova `storage_test.gd` em 2D e 3D. Formato das partidas igual; domínio sem mudança | Etapa 5, História |
| Versão 0.63 — ruas com hierarquia pelo uso (`claude/project-thread-gax3zs`) | Aprovada pelo Ronan em 2/1, PR 286 | Novos casos em `TrailTests` e `PastimeTests`; partidas simuladas até o dia 90 e do 100 ao 160; detalhes no corpo do PR | Bordas da mata e da praia |
| Versão 0.57.3 (0.56 em cima da 0.57.2) — nova interface, etapa 3: Construir e Trabalho, com cartões de obras e ferramentas, custo e motivo, e o quadro de prioridades com rostos (`claude/project-thread-89k363`) | Mesclada em 28/12, PR 193 | Nova `work_test.gd` em 2D e 3D. Formato das partidas igual; domínio sem mudança | Etapa 4, Armazém |
| Versão 0.57.2 (0.57 em cima da 0.55.1) — vila grande, terceira parte: aprender um serviço, e força inicial (`claude/project-thread-kjjdpi`) | Mesclada em 28/12, PR 198 | Novas `LearningTests` e cena `learning_test.gd` em 2D e 3D; partidas simuladas do dia 1 ao 100 e do 150 ao 186; detalhes no corpo do PR | Quarta parte: risco no trabalho |
| Versão 0.55.1 (0.54 em cima da 0.55) — casas com cara própria e proporção entre pessoas, casas, árvores e bichos (`claude/project-thread-gax3zs`) | Mesclada em 28/12, PR 191 | `houses_test.gd` e `homes_test.gd` em 2D e 3D; domínio sem mudança; detalhes no corpo do PR | Praça livre e canteiros encostados |
| Versão 0.55 — vila grande, segunda parte: a disposição de cada dia (`claude/project-thread-kjjdpi`) | Mesclada em 28/12, PR 192 | Novas `DispositionTests` e cena `disposition_test.gd` em 2D e 3D; partidas simuladas do dia 1 ao 100 e do 150 ao 186; detalhes no corpo do PR | Terceira parte: aprender, com a força inicial de cada um |
| Versão 0.53 — nova interface, etapa 2: Moradores, com retratos, galeria com filtros e busca, casas e ficha em duas páginas (`claude/project-thread-89k363`) | Mesclada em 27/12, PR 186 | Nova `people_test.gd` em 2D e 3D. Formato das partidas igual | Etapa 3, Construir e Trabalho; ver em um PC com Windows |
| Versão 0.52.4 (0.51 em cima da 0.52.3) — vila grande, primeira parte: fogo em cada casa, roupa que se gasta, conserto conforme a moradia e praga na lavoura (`claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 182 | Novas `ConsumptionTests` e cena `consumption_test.gd` em 2D e 3D; partidas simuladas do dia 1 ao 100 e do 150 ao 240; detalhes no corpo do PR | Segunda parte (0.55) |
| Versão 0.52.3 — humor à vista do fundador e das crianças, sem efeito nas regras (`claude/project-thread-s81b73`) | Mesclada em 27/12, PR 179 | Nova `ShownMoodTests`; cenas em 2D e 3D com a nova `shown_mood_test.gd`; detalhes no corpo do PR | Nenhum |
| Versão 0.52 — nova interface, etapa 1: tela principal com faixa do alto, cinco grupos e cartão do objetivo (`claude/project-thread-89k363`) | Mesclada em 27/12, PR 181 | Nova `dock_test.gd` em 2D e 3D; as outras cenas adaptadas à navegação nova; domínio sem mudança; detalhes no corpo do PR | Etapa 2, Moradores (0.53) |
| Versão 0.50 — ilha coberta que se revela explorando e ilha maior, com nascente, riacho e morro (`claude/project-thread-4dc3en`) | Mesclada em 27/12, PR 177 | Suíte de domínio completa, com as novas `ExplorationTests` e `WideIslandTests`; cenas em 2D e 3D com a nova `veil_test.gd`; partidas simuladas de 24 e 90 dias; detalhes no corpo do PR | Nenhum |
| Versão 0.49.3 — dicas dos controles e de onde fica cada informação (0.48.1 em cima da 0.49.2, `claude/project-thread-grvfz7`) | Aprovada pelo Ronan em 27/12, PR 173 | Nova `hints_test.gd` em 2D e em 3D; cenas de câmera, menu, conforto e abertura; detalhes no corpo do PR | Ajustar o ritmo e as falas conforme quem nunca jogou |
| Versão 0.49.2 (0.48.3 em cima da 0.49) — dia de 12 minutos na velocidade normal, compasso de cada um e humor no corpo (`claude/project-thread-s81b73`) | Aprovada pelo Ronan em 27/12, PR 175 | Cenas em 2D e 3D com a nova `manners_test.gd`; domínio sem mudança; detalhes no corpo do PR | Nenhum |
| Versão 0.49 — herança entre gerações (entrega 7, primeira parte, issues 133 e 134), fundador que levanta sozinho e noite em 10x (`claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 174 | `HeritageTests`, `HelpingTests`; cena `heritage_test.gd` em 2D e 3D; partidas simuladas de duas gerações, até o dia 490; detalhes no corpo do PR | A 0.51, consumo e trabalho da vila grande |
| Versão 0.48.2 — pessoas que dão a volta em vez de atravessar construções, árvores e estoque (`claude/project-thread-s81b73`) | Mesclada em 27/12, PR 172 | Testes de domínio das partes afetadas, com a nova `WalkingTests`; cenas em 2D e 3D com a nova `walls_test.gd`; detalhes no corpo do PR | Nenhum |
| Versão 0.48 — a vila que passa de 16 e chega a 40 moradores (etapa 3 de `GROWTH_AND_EXPANSION.md`, `claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 171 | Suíte de domínio completa, com a nova `VillageTests`; cenas em 2D e 3D com a nova `village_test.gd`; partidas simuladas de até 365 dias; detalhes no corpo do PR | Aprovação do Ronan. Depois, a herança entre gerações |
| Versão 0.47 — quem recebe o barco, os pais que levam os filhos aos lugares e a rua com o nome de quem fundou a vila (entrega 6, segunda parte, issue 124, `claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 170 | Suíte de domínio completa, com a nova `NewcomersTests`; cenas em 2D e 3D com a nova `newcomers_test.gd`; 12 partidas simuladas de 100 dias, antes e depois; detalhes no corpo do PR | Nenhum. A vila maior vem na 0.48 |
| Versão 0.46 — casamento junto da fogueira, gravidez e adoção (entrega 6, primeira parte, issues 126 e 114, `claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 169 | Suíte de domínio completa, com as novas `WeddingTests` e `ArrivalOfChildrenTests`; cenas em 2D e 3D com a nova `family_test.gd`; 12 partidas simuladas de 100 dias, antes e depois; detalhes no corpo do PR | Nenhum. As chegadas vêm na 0.47 |
| Versão 0.45 — caça em etapas e trilha dos lobos (entrega 5, issues 119 e 109, `claude/project-thread-kjjdpi`) | Mesclada em 27/12, PR 168 | Suíte de domínio completa, com testes novos em `HuntingTests` e `WolfTests`; cenas em 2D e 3D com a nova `hunt_test.gd`; 12 partidas simuladas de 60 dias, antes e depois; detalhes no corpo do PR | Nenhum. Fora do escopo: lobos que caçam |
| Versão 0.44 — a primeira lavoura (`GRASSLAND_AND_AGRICULTURE.md`, seção 8, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 167 | Suíte de domínio completa, com a nova `FieldTests`; cenas em 2D e 3D com a nova `field_test.gd`; 12 partidas simuladas de 60 dias, antes e depois; detalhes no corpo do PR | Nenhum. Caça e lobos vêm na 0.45 |
| Versão 0.43 — moradores que conhecem lugares (entrega 4b, `TERRITORY_KNOWLEDGE.md`, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 166 | Suíte de domínio completa, com a nova `PlaceKnowledgeTests`; cenas em 2D e 3D com a nova `places_test.gd`; 12 partidas simuladas de 60 dias e 12 de 120; detalhes no corpo do PR | Nenhum. A primeira lavoura vem na 0.44 |
| Versão 0.42 — a mata que cresce, do toco à árvore adulta (issue 110, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 165 | Suíte de domínio completa, com a nova `TreeGrowthTests`; `forest_test.gd` ampliado, em 2D e 3D; 12 partidas simuladas de 60 dias e 12 de 120; detalhes no corpo do PR | Nenhum. Os moradores que conhecem lugares vêm na 0.43 |
| Versão 0.41 — o clima de cada casa e a rivalidade que nasce de um fato (`claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 164 | Suíte de domínio completa, com a nova `HouseClimateTests`; cenas em 2D e 3D com a nova `houses_test.gd`; 12 partidas simuladas de 60 dias; detalhes no corpo do PR | Nenhum. A mata que cresce vem na 0.42 |
| Versão 0.40 — as descobertas do primeiro ano (`CONSTANCIA_STORY.md`, entrega 2, PR 163) | Mesclada em 26/12, PR 163 | Suíte de domínio completa, com a nova `DiscoveryTests`; cenas em 2D e 3D com a nova `discoveries_test.gd`; partidas simuladas de 60 dias; detalhes no corpo do PR | Nenhum. O clima de cada casa vem na 0.41 |
| Versão 0.39.2 — o clique que responde na hora (PR 161) | Mesclada em 26/12, PR 161 | Testes de domínio dos módulos ligados às ordens do fundador; `things_test`, `map_and_camera_test` e `world_3d_test`; detalhes no corpo do PR | Nenhum |
| Versão 0.39 — a história do Constância que abre a partida (`CONSTANCIA_STORY.md`, entrega 1, PR 159) | Mesclada em 26/12, PR 159 | Suíte de domínio reaproveitada da 0.38 (nada mudou nela); cenas da abertura, do menu e da chegada em 2D e 3D, com a nova `opening_test.gd`; detalhes no corpo do PR | Nenhum. As descobertas do primeiro ano vêm na 0.40 |
| Versão 0.38 — a barraca que vira casa e a casa do casal (entrega 3, segunda parte, PR 158) | Mesclada em 26/12, PR 158 | Suíte de domínio completa, com a nova `HomeTests`; cenas em 2D e 3D com a nova `homes_test.gd`; 8 partidas simuladas de 60 dias; detalhes no corpo do PR | Nenhum. O clima de cada casa vem na 0.41 |
| Versão 0.37.1 — a mata que lembra (`feat/a-mata-que-lembra`, PR 105) | Mesclada em 26/12, PR 105 | `ForestTests`, cena `forest_test.gd` em 2D e 3D e os testes de domínio dos sistemas afetados; detalhes no corpo do PR | Opinião do Ronan jogando: se dá para perceber a mata mudando, e se 3 dias por leitura bastam. Fora do escopo: nome da mata, sementes e mata que cresce (issue 110) |
| Versão 0.37 — ferramentas à vista e lugares para sentar (entrega 3, primeira parte, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 156 | Suíte de domínio completa, com a nova `ToolRackTests`; cenas em 2D e 3D com a nova `tools_test.gd`; 8 partidas simuladas de 32 dias; detalhes no corpo do PR | Opinião do Ronan |
| Versão 0.36 — um fim com dignidade (`claude/project-thread-3qmpcc`) | Mesclada em 26/12, PR 155 | Testes novos de domínio e de arquivos; nova cena `ending_test.gd`, com a despedida, a página em 100% e 150% e a lista de famílias; telas vistas no 2D e no 3D | Opinião do Ronan sobre o ritmo da despedida e as frases |
| Versão 0.35 — o primeiro inverno como encontro (entrega 2c, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 154 (0.35.1) | Suíte de domínio completa, com a nova `ColdNightTests`; cenas em 2D e 3D com a nova `cold_night_test.gd`; 64 partidas simuladas de 14 dias e 8 de 32; detalhes no corpo do PR | Fora do escopo: doenças (Marco 4) |
| Versão 0.34 — som como informação (`claude/project-thread-3qmpcc`) | Mesclada em 26/12, PR 153 | Nova cena `sound_test.gd`: pássaros, bichos, neve e uivo no 2D e no 3D, com a câmera girada. Volumes conferidos por medida, não de ouvido | Opinião do Ronan sobre timbre e volume dos sons novos |
| Versão 0.33 — naufrágio, casco na praia e promessa (entrega 2b, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 152 | Suíte de domínio completa, cenas em 2D e 3D com a nova `wreck_test.gd`, oito partidas simuladas de 32 dias, com e sem desmontar o casco; detalhes no corpo do PR | Aprovação do Ronan. Fora do escopo: nome antigo sob a tinta da proa; primeiro inverno (2c); o herdeiro diante da promessa (entrega 7) |
| Versão 0.32 — ajustes para quem não é o autor (parte das issues 142, 143 e 144, `claude/project-thread-3qmpcc`) | Mesclada em 26/12, PR 151 | Oito cenas sem falhas, entre elas a nova `comfort_test.gd`, em quatro tamanhos de texto; o domínio não mudou | Fora do escopo: estatísticas (143), lista de pausas (144) e reduzir movimento |
| Versão 0.31 — obras propostas pelos moradores e aparência do fundador (issues 111 e 113, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 150 | Suíte de domínio completa, cenas em 2D e 3D com a nova `proposal_test.gd`, quatro partidas simuladas de 60 dias antes e depois; detalhes no corpo do PR | Fora do escopo: dias sem marco nos anos 4 e 5 não melhoraram; naufrágio e promessa (2b); primeiro inverno (2c) |
| Versão 0.30.1 — proteção das partidas de outra versão e danificadas (PR 138) | Mesclada em 26/12, PR 138 | Partidas gravadas por 19 versões, da 0.2 à 0.30, abrem no teste `OldSavesTests`; cena `saves_menu_test.gd`; bateria completa no CI do PR | Nenhum |
| Versão 0.30 — rumo e história, primeira parte (issues 112, 125, 132 e parte da 133, `claude/project-thread-kjjdpi`) | Mesclada em 26/12, PR 146 | Suíte completa 435/435, cenas em 2D e 3D, três partidas simuladas de 62 dias; detalhes no corpo do PR | Fora do escopo, para a 0.31: obras propostas pelos moradores (111) e aparência do fundador (113) |
| Versão 0.29 — vida fora do trabalho (issues 121 e 122) | Mesclada em 26/12, PR 141 | Suíte completa 426/426, cenas em 2D e 3D, seis partidas simuladas de 90 dias antes e depois; detalhes no corpo do PR | Fora do escopo: gestos de quem chega depois, expressão do rosto no corpo dos personagens, roda no dia 8 (entrega 3) |
| Versão 0.28.3 — lobos que chegam andando (issue 123) | Mesclada em 26/12, PR 139 | Suíte completa 415/415, cenas em 2D e 3D sem falhas, seis partidas simuladas de 90 dias antes e depois | Nenhum |
| Versão 0.28.1 — câmera parada durante as histórias (issue 116) | Mesclada em 26/12, PR 137 | Cena nova `fireside_test.gd` e as de mapa, 3D e cliques, sem falhas | Nenhum |
| Versão 0.28 — cardumes que se recuperam e racionamento em todo inverno apertado (`claude/project-thread-kjjdpi`) | Mesclada em 26/12 | Suíte completa 410/410, cenas em 2D e 3D sem falhas, partidas simuladas de 90 e 260 dias; detalhes no corpo do PR | PR 135. Fora do escopo: extinção, espécies e regras de pesca |
| A mata que lembra — PR #105 (`feat/a-mata-que-lembra`, `acb4921`) | Em andamento, PR em rascunho | CI verde no head, incluindo testes de cena; testes de domínio da fatia e matriz de regeneração normal/muda com e sem pousio | Conferência visual do painel da árvore e playtest dos primeiros 45 minutos (percepção, causa, mudar a trajetória pelo pousio). Merge só com autorização explícita |
| Forest Memory v1 — PR #106 (`feat/forest-memory-v1`, `de54f2e`) | Em andamento, PR em rascunho | Testes verdes na branch (suíte completa 421/421 na última rodada registrada) | Atualizar o corpo do PR, que cita commits e contagem anteriores ao head atual; revisão. É implementação paralela da mesma fatia do #105 — as duas não devem ser integradas juntas sem decisão |
| Domicílio compartilhado — PR #104 (`c522379`) | Aguardando autorização, PR em rascunho | Decisão documentada em `DECISIONS.md` e `LIFE_CYCLE_AND_FAMILIES.md` (§3.1), marcada como diretriz futura | Conferência final de diff/base e merge somente com autorização explícita. Nenhuma mecânica implementada: hoje não há entidade domicílio nem capacidade de abrigo |
| PRs de documentação #100–#103 | Abertos em rascunho, sem merge | Auditoria concluída: nenhum mesclável como está; núcleos aproveitáveis identificados por PR | Enxugar cada um antes de qualquer merge (#100 extrair núcleo; #101 percepção de injustiça; #102 contrato florestal derivado dos nós; #103 corrigir contradição com o portão do dia 14) |
| Gap analysis — delegação e autonomia | Concluído como diagnóstico | Matriz de rastreabilidade com evidência arquivo a arquivo sobre a `main` `b915227` | Nenhuma implementação autorizada. Lacunas registradas: motivo exibido ≠ motivo determinante; memória narrativa sem retroalimentação; sem conhecimento por região |
| Coletores passivos — `diagnostics/decision-trace-60d` (`40f1d0a`) | Concluído como diagnóstico | Paridade de 60 dias provada: snapshot idêntico com sinks ligados e desligados, mesma seed; suíte verde na branch | Normalização dos minutos zerados feita em análise; o commit local da normalização ainda não foi publicado na branch. Trace é prova descartável de auditoria, nunca entra em save nem em log normal |
| Auditoria de progressão orgânica | Registrada, sem implementação | Diagnóstico a partir de partida no Ano 5, dia 58: diagnóstico contraditório, excedente sem conversão, autonomia que elimina decisões, crônica sem consequência | Abrir a auditoria de partida de ~60 dias medindo decisões com custo, consequência e alternativas reais, confrontando [ORGANIC_PROGRESSION.md](ORGANIC_PROGRESSION.md) com o comportamento real |

## Fora de escopo / adiado de propósito

Estes itens foram decididos como adiamento, não esquecimento:

- **Fator de condição na regeneração florestal** — fora da v1 da mata; a
  regeneração atual permanece intacta até haver partidas de teste.
- **Nascimento de mata por área/sementes** — etapa futura do ecossistema, exige
  simulação de partidas longas, inclusive do inverno, antes de entrar.
- **Conhecimento por região dos moradores** — não implementar só para justificar
  desvios; hoje o morador decide com informação perfeita.
- **Memória comportamental retroalimentando decisões** — a Crônica e as
  lembranças existem, mas não mudam escolha nenhuma; transformar isso em
  aprendizagem é decisão de design futura.
- **Domicílio implementado** — condições detalhadas, saída do domicílio e
  patrimônio ficam para especificação posterior ao PR #104.
- **Oficinas, equipamentos e sistemas novos de progressão** — só depois da
  auditoria de progressão orgânica medir onde as decisões somem.
- **Log normal como telemetria** — log de jogador é recibo de sessão e
  integridade; trace detalhado vive só em branch de diagnóstico.
