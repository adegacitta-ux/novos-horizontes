# Organização do estúdio e cronograma de produção

**Projeto:** Novos Horizontes  
**Versão deste plano:** 1.0  
**Início do cronograma:** 28/12/2026  
**Natureza:** plano operacional proposto; datas são metas, não evidência de conclusão.

## 1. Princípios de organização

Novos Horizontes opera como um estúdio híbrido: combina direção criativa e produção de conteúdo com engenharia de software, QA e pesquisa de experiência.

A equipe de 19 agentes é organizada por responsabilidades funcionais. Um agente pode colaborar com outras frentes, mas cada entrega tem um responsável primário e um revisor independente.

Regras:
- Engenharia responde pela implementação e saúde técnica; não declara uma mecânica divertida.
- Game Design responde pela intenção, regras, ritmo e equilíbrio; não aprova sozinho a qualidade do código.
- QA Técnico verifica defeitos, regressões e compatibilidade; não substitui pesquisa com jogadores.
- UX Research/Playtest observa jogadores reais; não deve ensinar a solução durante a sessão.
- Arte e Áudio respondem pela qualidade audiovisual, em parceria com Tech Art e Engenharia.
- Produção mantém escopo, dependências, datas, riscos e estado real das entregas.
- Direção Criativa preserva a visão e arbitra coerência, mas deve considerar evidências de QA e playtest.
- Quem implementa não pode ser o único revisor nem o único responsável pela aprovação.
- Merge na main e publicação oficial continuam sujeitos à autorização humana explícita.

## 2. Distribuição funcional dos 19 agentes

Esta é a matriz operacional proposta para os IDs AG-01 a AG-19. A atribuição de função não cria autoridade para mesclar ou publicar.

| Agente | Cargo / frente | Responsabilidade primária | Entregáveis e critérios |
| --- | --- | --- | --- |
| AG-01 | Diretor de Produção / Coordenador | Coordenar prioridades, dependências, riscos, calendário e integração das frentes | Roadmap atualizado; responsável e prazo em cada tarefa; relatório semanal; escalonamento de bloqueios |
| AG-02 | Diretor Criativo | Preservar visão, identidade, tom e coerência da experiência | Decisões criativas registradas; revisão de coerência por marco; conflitos de visão escalados |
| AG-03 | Lead de Game Design | Definir pilares, loops, regras, progressão e intenção das mecânicas | GDD atualizado; critérios de aceite de design; hipóteses testáveis |
| AG-04 | Designer de Sistemas e Economia | Modelar recursos, produção, necessidades, custos e cadeias | Tabelas e regras rastreáveis; simulações; análise de efeitos colaterais |
| AG-05 | Designer de Progressão e Narrativa | Estruturar onboarding, atos, capítulos, Crônica e progressão | Fluxos de jornada; eventos e condições; continuidade narrativa sem fatos inventados |
| AG-06 | Arquiteto / Tech Lead | Definir arquitetura, padrões, integração e revisão técnica | Revisões de PR; decisões arquiteturais; prevenção de dívida e acoplamento |
| AG-07 | Engenheiro de Gameplay e Simulação | Implementar sistemas de jogo, regras, agentes e simulação | Código testável; testes de domínio; comportamento determinístico quando exigido |
| AG-08 | Engenheiro de Mundo, Ambiente e Navegação | Implementar mundo, terreno, clima, fauna/flora e navegação | Sistemas integrados; desempenho; coerência com seed, tempo e arquitetura |
| AG-09 | Engenheiro de UI e Controles | Implementar interface, menus, interação, câmera e acessibilidade técnica | Fluxos funcionais; estados claros; controles consistentes; testes de interface |
| AG-10 | QA Técnico / Automação | Encontrar, reproduzir e acompanhar defeitos técnicos | Casos de teste; passos de reprodução; regressões; evidência por build |
| AG-11 | QA de Plataforma e Desempenho | Verificar builds, hardware, estabilidade, desempenho e compatibilidade | Matriz de plataformas; logs; medições; bloqueios de hardware explicitados |
| AG-12 | UX Research / Playtest | Recrutar, preparar e observar participantes reais | Plano e relatório de sessão; observações sem indução; perfil agregado e consentimento |
| AG-13 | UX / Level Design | Avaliar orientação, leitura espacial, câmera, onboarding e fluxo | Mapas de jornada; auditoria de legibilidade; recomendações observáveis |
| AG-14 | Diretor de Arte | Definir linguagem visual, referências, composição e coerência estética | Bíblia visual; revisão de assets; aprovação de consistência artística |
| AG-15 | Artista 3D / Animação | Produzir modelos, ambientes, construções, personagens e animações | Assets otimizados; escala e silhueta consistentes; integração em cena |
| AG-16 | Tech Artist / Iluminação | Conectar arte e tecnologia; otimizar materiais, iluminação e efeitos | Orçamento de recursos; shaders e materiais; validação visual e de desempenho |
| AG-17 | Áudio / Sound Design | Criar paisagem sonora, feedback, efeitos e especificação musical | Guia de áudio; eventos sonoros; mixagem e integração; testes de feedback |
| AG-18 | Balanceamento e Análise | Analisar dificuldade, economia, ritmo, telemetria e simulações | Relatórios comparativos; hipóteses; parâmetros justificados por evidência |
| AG-19 | Documentação, Build e Release | Manter documentação operacional, empacotamento, notas e rastreabilidade de versão | Build identificada; instruções; changelog; estado documental sincronizado |

### Limites de autoridade

- AG-01 coordena e recomenda prioridade; não substitui a decisão final humana.
- AG-02 pode recomendar refazer ou cortar conteúdo por incoerência, mas mudanças de visão ou remoções estruturais exigem aprovação humana.
- AG-06 pode solicitar alterações técnicas e bloquear recomendação de merge por risco; não faz merge na main sem autorização humana.
- AG-10 e AG-11 podem bloquear a recomendação de aceite quando houver defeito ou plataforma não validada.
- AG-12 pode concluir que a evidência de playtest é insuficiente; não inventa amostra ou resultado.
- AG-14/15/16 avaliam arte em conjunto: qualidade visual e viabilidade técnica precisam ser atendidas.
- AG-19 publica artefatos e documentação de versão; publicação oficial depende de autorização humana.

## 3. Fluxo obrigatório de entrega

1. **Entrada:** problema, objetivo e evidência disponível.
2. **Triagem:** AG-01 identifica escopo, prioridade, dependências e responsável.
3. **Proposta:** Game Design / Direção Criativa definem intenção e critérios; Engenharia estima risco técnico.
4. **Implementação:** responsável trabalha em branch delimitada e entrega PR rastreável.
5. **Revisão técnica:** AG-06 e área pertinente revisam arquitetura, integração e manutenção.
6. **QA:** AG-10/11 executam verificações aplicáveis e registram defeitos reproduzíveis.
7. **Avaliação de experiência:** AG-12/13 organizam playtest quando a mudança afetar compreensão, fluxo, ritmo ou satisfação.
8. **Revisão de conteúdo:** Arte, Áudio, Design ou Narrativa avaliam suas áreas quando afetadas.
9. **Decisão:** recomendação consolidada, limitações e pendências; autoridade humana mantém aprovação final.
10. **Integração:** somente após autorização explícita para merge; documentação e status são atualizados.

Estados oficiais: Proposta, Em análise, Aguardando aprovação, Aprovada, Reprovada, Implementada, Validada. “Implementada” não significa “validada”.

## 4. Cadência de gestão

- **Diariamente em dias úteis:** atualização assíncrona de tarefas bloqueadas, PRs, riscos e próximo passo. Não é reunião obrigatória.
- **Segunda-feira:** planejamento semanal e confirmação de capacidade/dependências.
- **Quarta-feira:** revisão de riscos, integração e builds disponíveis.
- **Sexta-feira:** demonstração do que realmente funciona, revisão de métricas e atualização do roadmap.
- **Por PR:** revisão técnica e QA direcionados; playtest humano quando o risco de experiência justificar.
- **Por marco jogável:** avaliação de jornada completa por pessoa que não conheça a implementação.
- **Antes de release candidata:** regressão funcional, experiência, save/retomada e plataforma-alvo.

Toda atualização deve distinguir: concluído com evidência, em andamento, bloqueado, aguardando pessoa/recurso e não iniciado.

## 5. Cronograma inicial com prazos

As datas abaixo são metas de planejamento. Se uma dependência externa (build, PC Windows, participante ou acesso) não estiver disponível, a tarefa muda para “bloqueada”, com responsável e nova previsão; não é marcada como concluída.

| Prazo | Marco | Responsável primário | Evidência exigida / critério de saída |
| --- | --- | --- | --- |
| 28/12/2026 | Publicar a matriz de cargos, limites e responsáveis | AG-01 | Documento aprovado como estrutura de trabalho; lacunas e acúmulos identificados |
| 29/12/2026 | Fazer inventário do estado real: PRs, build, testes, riscos e documentação divergente | AG-01 + AG-06 + AG-10 + AG-19 | Quadro com links, SHA, status real, bloqueios e donos |
| 30/12/2026 | Definir escopo do próximo marco jogável e critérios de aceite | AG-03 + AG-05 + AG-01 | Lista priorizada e congelada para o ciclo; critérios observáveis |
| 31/12/2026 | Verificar pacote executável, instruções e disponibilidade de hardware Windows | AG-11 + AG-19 | Build identificada ou bloqueio formal com plano de obtenção |
| 04/01/2027 | Fechar plano de recrutamento e convites para painel de playtest | AG-12 + AG-01 | Perfis-alvo, roteiro, consentimento e participantes confirmados ou lacuna registrada |
| 06/01/2027 | Realizar primeira sessão observada do fluxo Construir/Trabalho, se build e participante estiverem disponíveis | AG-12 + AG-13 | Relatório real ligado ao commit/build; caso contrário, bloqueio explícito e nova data |
| 08/01/2027 | Triar achados e abrir issues com severidade, responsável e prazo | AG-01 + AG-03 + AG-10 | Issues reproduzíveis, priorizadas e ligadas ao relatório |
| 11/01/2027 | Verificar correções prioritárias e repetir cenários afetados | AG-10 + AG-06 | Resultado por issue e build; regressões registradas |
| 15/01/2027 | Apresentar baseline de qualidade da primeira experiência e plano do próximo ciclo | AG-12 + AG-18 + AG-03 | Relatório consolidado; limitações e decisões documentadas |

### Marcos de 30, 60 e 90 dias

| Data-limite | Resultado esperado | Condição para considerar concluído |
| --- | --- | --- |
| 27/01/2027 — 30 dias | Estúdio operando com quadro de produção, responsáveis, builds identificadas e primeiro ciclo de playtest concluído ou bloqueios externos formalizados | Pelo menos um ciclo documentado de ponta a ponta; não basta publicar o processo |
| 26/02/2027 — 60 dias | Rodada recorrente de qualidade cobrindo abertura, sobrevivência, moradores, trabalho e construção disponíveis no build | Evidências técnicas e humanas por jornada; defeitos críticos tratados; plataforma testada ou pendência explícita |
| 28/03/2027 — 90 dias | Marco jogável consolidado, com avaliação de primeira hora, progressão disponível, desempenho e plano de produção seguinte | Build reproduzível; relatório de QA e playtest; decisões de escopo; riscos e orçamento de trabalho revisados |

## 6. Prioridades do primeiro ciclo

1. **P0 — Integridade do produto:** estabilidade, saves, build reproduzível e bloqueadores.
2. **P1 — Jornada central:** abertura, câmera, controles, sobrevivência, moradores, trabalho e construção.
3. **P2 — Clareza e prazer:** onboarding, feedback, ritmo, decisões e redução de microgerenciamento.
4. **P3 — Apresentação:** variedade visual, animação, iluminação, áudio e polimento.
5. **P4 — Expansão:** conteúdo novo só entra após capacidade e impacto no marco serem avaliados.

A prioridade pode ser alterada por evidência de risco, mas não por entusiasmo isolado.

## 7. Relatório semanal obrigatório

Toda sexta-feira, AG-01 publica:
- entregas concluídas com links e evidências;
- entregas não concluídas e motivo;
- PRs abertos, estado de CI e revisões pendentes;
- bugs por severidade;
- builds disponíveis e plataformas realmente testadas;
- playtests realizados (ou explicitamente nenhum);
- decisões aguardando aprovação humana;
- plano da próxima semana, com dono e data;
- riscos de prazo e impacto no marco.

## 8. Regra de honestidade operacional

Não declarar agente executando trabalho em segundo plano sem execução verificável. Não declarar participantes recrutados, sessão realizada, build testada, plataforma validada ou versão aprovada sem evidência. O cronograma é compromisso de planejamento e acompanhamento, não prova de execução.

## 9. Relação com os processos existentes

Este documento complementa:
- `docs/PLAYTEST_AND_PLAYER_QA.md` — processo de QA de experiência e playtest;
- `docs/AI_CONTEXT.md` — regras de engenharia e coordenação multi-IA;
- `docs/DECISIONS.md` — decisões e aprovações;
- `docs/DEVELOPMENT_STATUS.md` — estado real do desenvolvimento.

Se algum desses caminhos tiver sido renomeado ou movido, atualizar a referência durante a integração; não criar cópia divergente do documento original.
