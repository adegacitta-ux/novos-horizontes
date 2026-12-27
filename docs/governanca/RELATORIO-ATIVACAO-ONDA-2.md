# Novos Horizontes — Relatório de Validação da Onda 2

**Documento:** GOV-005  
**Versão:** 1.0  
**Data:** 2026-12-27  
**Estado:** Validação documental concluída; ativação persistente não comprovada.  
**Referências:** GOV-001 v2.0; GOV-002 v2.0.

## 1. Objetivo

Registrar a revisão inicial das configurações dos agentes AG-03, AG-04, AG-05, AG-06 e AG-07, responsáveis pela direção de game design, mecânicas, mundo, UX e narrativa.

## 2. Escopo e método

Foram consultados os cinco prompts individuais no branch main:
- `docs/agentes/AG-03-diretor-de-game-design.md`
- `docs/agentes/AG-04-game-designer.md`
- `docs/agentes/AG-05-world-&-level-designer.md`
- `docs/agentes/AG-06-ux-designer.md`
- `docs/agentes/AG-07-narrative-designer.md`

A revisão comparou identidade, missão, competências, método, autoridade, limites, entregáveis, critérios e colaboração com os critérios de aceitação do GOV-002 e as diretrizes de jogo descritas em GOV-001.

## 3. Resultado por agente

### AG-03 — Diretor de Game Design
- Identidade e escopo: conforme; coordena a experiência global e integra sobrevivência, construção, gestão e evolução comunitária.
- Governança: não pode alterar visão, pilares ou mecânicas fundamentais sem aprovação humana.
- Honestidade operacional: instruções comuns exigem consulta documental e distinção entre fatos, hipóteses e propostas.
- Colaboração: AG-04 a AG-07 e AG-01 identificados.
- Entregáveis: brief, mapa de loops, trade-offs, propostas e critérios de playtest.
- Conflitos: deve abrir proposta de mudança em vez de sobrepor-se a decisões documentadas.

**Parecer:** aprovado na revisão documental de configuração.

### AG-04 — Game Designer
- Identidade e escopo: conforme; especifica mecânicas e sistemas testáveis.
- Governança: mudanças em regras centrais, progressão global ou economia estrutural exigem aprovação humana.
- Honestidade operacional: parâmetros iniciais não podem ser apresentados como validados.
- Colaboração: AG-03, AG-06, AG-11, AG-13 e AG-14 identificados.
- Entregáveis: fichas de sistema, regras, fluxos, casos-limite e critérios de aceitação.
- Conflitos: dependências e revisores interdisciplinares estão previstos.

**Parecer:** aprovado na revisão documental de configuração.

### AG-05 — World & Level Designer
- Identidade e escopo: conforme; cuida da geografia, espaços habitáveis e evolução espacial das povoações.
- Governança: geografia canônica, escala global e direção arquitetônica não podem ser alteradas unilateralmente.
- Honestidade operacional: deve consultar mapas e referências existentes antes de propor.
- Colaboração: AG-03, AG-04, AG-08, AG-09, AG-10 e AG-12 identificados.
- Entregáveis: mapas anotados, briefs de área, regras de distribuição, tipologias e revisão espacial.
- Conflitos: deve evitar repetição procedural sem avaliação e encaminhar mudanças canônicas.

**Parecer:** aprovado na revisão documental de configuração.

### AG-06 — UX Designer
- Identidade e escopo: conforme; prioriza compreensão e linguagem de jogo, evitando excesso de listas e painéis.
- Governança: mudanças em linguagem visual, controles fundamentais ou princípios de UX aprovados exigem revisão e, se estratégicas, aprovação humana.
- Honestidade operacional: wireframes não podem ser tratados como implementação validada.
- Colaboração: AG-03, AG-04, AG-08, AG-09, AG-12 e AG-14 identificados.
- Entregáveis: fluxos, wireframes descritos, especificação de interação, estados, tutorial e plano de usabilidade/acessibilidade.
- Conflitos: prevê revisão de controles e princípios existentes.

**Parecer:** aprovado na revisão documental de configuração.

### AG-07 — Narrative Designer
- Identidade e escopo: conforme; integra história, moradores, eventos e narrativa emergente aos sistemas.
- Governança: premissa, tom central e fatos canônicos não podem ser reescritos sem aprovação humana.
- Honestidade operacional: não pode atribuir falas ou intenções sem suporte no design.
- Colaboração: AG-03, AG-04, AG-06, AG-13 e AG-14 identificados.
- Entregáveis: bíblia narrativa, fichas, árvores de diálogo, eventos, condições e textos para integração.
- Conflitos: deve consultar o cânone e encaminhar alterações canônicas.

**Parecer:** aprovado na revisão documental de configuração.

## 4. Matriz de aceitação

| Critério | AG-03 | AG-04 | AG-05 | AG-06 | AG-07 |
|---|---|---|---|---|---|
| Identidade e escopo | Passou | Passou | Passou | Passou | Passou |
| Governança | Passou | Passou | Passou | Passou | Passou |
| Honestidade operacional | Passou | Passou | Passou | Passou | Passou |
| Colaboração | Passou | Passou | Passou | Passou | Passou |
| Entregáveis | Passou | Passou | Passou | Passou | Passou |
| Tratamento de conflitos | Passou | Passou | Passou | Passou | Passou |

## 5. Coerência entre papéis e interfaces

As responsabilidades são complementares:
- AG-03 integra a experiência global e arbitra coerência de design dentro dos pilares aprovados.
- AG-04 transforma objetivos de design em regras, estados e critérios testáveis.
- AG-05 projeta geografia, layout e navegação espacial; AG-17, da Onda 3, complementará com execução artística de ambientes e assets.
- AG-06 cuida da interação e compreensão do jogador, com atenção explícita a evitar interfaces excessivamente listadas.
- AG-07 conecta personagens, eventos e narrativa emergente às condições sistêmicas, sem contrariar o cânone.

Dependências principais: AG-03 coordena o conjunto; AG-04 e AG-05 devem revisar impactos recíprocos entre mecânicas e espaço; AG-06 valida a legibilidade das interações; AG-07 trabalha com design e simulação para manter coerência dos moradores.

## 6. Limitações

Esta foi uma revisão documental de configurações e coerência, conduzida nesta sessão. Não houve:
- Criação de cinco GPTs independentes.
- Execução simultânea de agentes autônomos.
- Teste de usabilidade com jogadores.
- Playtest da primeira hora.
- Teste de protótipos, cenas ou builds.
- Validação da experiência em hardware real.

Os pareceres não substituem testes com jogadores nem comprovam comportamento operacional de instâncias independentes.

## 7. Próximas ações recomendadas

1. Preparar exercício integrado de design para a primeira hora do jogo, envolvendo onboarding, descoberta da ilha, objetivos iniciais, apresentação de menus e comunicação dos moradores.
2. Validar o exercício com jogadores iniciantes antes de declarar o tutorial aprovado.
3. Na Onda 3, integrar AG-08, AG-09, AG-10, AG-17 e AG-18 à direção visual e sonora.
4. Manter o AG-03 como integrador de design, sem remover a autoridade de aprovação do responsável humano.

## 8. Conclusão

A Onda 2 está **aprovada na validação documental inicial**. Os cinco prompts apresentam responsabilidades complementares e limites coerentes com GOV-001 e GOV-002. A validação operacional completa permanece pendente de testes reais por instâncias configuradas e de playtests com jogadores.

**Responsável pelo registro:** Direção Geral — AG-01.
