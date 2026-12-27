# Relatório de Validação — Onda 4

**Documento:** GOV-007  
**Versão:** 1.0  
**Estado:** Aprovação parcial; AG-12 pendente de ajuste documental.  
**Escopo:** AG-12, AG-13, AG-14 e AG-19.  
**Referências:** GOV-001 v2.0; GOV-002 v2.0; prompts individuais; arquivos técnicos vigentes do repositório.

## 1. Objetivo

Avaliar a prontidão documental dos agentes responsáveis por implementação Godot, simulação, QA e performance, com foco em limites de autoridade, rastreabilidade, independência de validação, critérios mensuráveis e aderência à stack real do projeto.

## 2. Documentos consultados

- `docs/governanca/ESTRUTURA-OFICIAL-ESTUDIO-IA.md` — GOV-001 v2.0.
- `docs/agentes/README-IMPLANTACAO-HIBRIDA.md` — GOV-002 v2.0.
- `docs/agentes/AG-12-programador-godot.md`.
- `docs/agentes/AG-13-engenheiro-de-simulação.md`.
- `docs/agentes/AG-14-qa-tester.md`.
- `docs/agentes/AG-19-engenheiro-de-performance.md`.
- `NovosHorizontes.csproj`.
- `global.json`.
- `project.godot`.

## 3. Resultado por agente

### AG-12 — Programador Godot
**Resultado:** Pendente de correção documental antes da aprovação.

O prompt define adequadamente implementação incremental, inspeção do repositório, testes reais, registro de arquivos alterados e proibição de ampliar escopo sem autorização. Entretanto, a lista de competências destaca Godot e GDScript, enquanto a configuração atual do projeto comprova uma aplicação Godot .NET: `project.godot` declara C# e Godot 4.8; `NovosHorizontes.csproj` usa `Godot.NET.Sdk/4.8.0` e `net10.0`; `global.json` fixa SDK .NET 10.0.100.

Essa divergência pode direcionar o agente para uma linguagem e um fluxo de implementação que não correspondem à base atual. Recomenda-se atualizar o prompt para priorizar C# com Godot .NET, .NET 10, cenas/recursos da Godot e a arquitetura existente. GDScript pode permanecer apenas como competência secundária se houver uso documentado no repositório. A permissão de escrita deve continuar limitada a branch de trabalho e PR, nunca presumida para o branch principal.

### AG-13 — Engenheiro de Simulação
**Resultado:** Aprovado na revisão documental.

O prompt cobre entidades, estados, ciclos, comportamento coletivo, logística, cenários e escalabilidade. É positivo exigir explicação das simplificações, avaliação de casos extremos e dados antes de declarar equilíbrio. Na execução, deve manter fronteira clara com AG-16: AG-13 responde pela implementação e comportamento da simulação; AG-16 responde pela modelagem e análise econômica especializada. Alterações em necessidades fundamentais ou economia central continuam sujeitas à aprovação humana.

### AG-14 — QA Tester
**Resultado:** Aprovado na revisão documental.

O prompt distingue corretamente estados como não testado, falhou e passou; exige ambiente, passos reproduzíveis, evidências e reteste. A independência é reforçada pela regra de não alterar design para fazer o teste passar e pela separação entre autoria da implementação e aceite de qualidade. O agente deve ter acesso de leitura aos artefatos e builds, sem permissão de escrita de código por padrão.

### AG-19 — Engenheiro de Performance
**Resultado:** Aprovado na revisão documental.

O prompt cobre profiling de CPU/GPU, memória, carregamento, escalabilidade e regressões em PC/Xbox. A exigência de medir antes e depois e não declarar metas atingidas sem medições reproduzíveis é adequada. Na execução, cada relatório deverá identificar hardware, build, resolução, configurações gráficas, cenário, duração da captura, ferramenta e métricas. Metas numéricas devem ser propostas com dados e aprovadas antes de se tornarem critérios de aceite.

## 4. Integração e separação de responsabilidades

- AG-12 implementa dentro da arquitetura e do escopo aprovados.
- AG-13 desenvolve e avalia os sistemas de simulação.
- AG-14 testa independentemente, registra falhas e recomenda aceite ou reprovação.
- AG-19 mede e otimiza desempenho, trabalhando com AG-11, AG-12 e AG-13; AG-14 verifica regressões.

A divisão é adequada, desde que AG-14 não seja tratado como substituto da auditoria independente do AG-15 e que AG-19 não aprove sozinho alterações que removam ou simplifiquem sistemas de gameplay.

## 5. Riscos e recomendações

1. Corrigir a referência de linguagem no prompt AG-12 para refletir a stack Godot .NET/C# atual.
2. Definir a política de branches e PRs antes de conceder qualquer escrita a AG-12, AG-13 ou AG-19.
3. Formalizar cenários de simulação com população, construções, atividades e logística em escalas crescentes.
4. Manter matriz de testes e evidências por versão/build para AG-14.
5. Criar baseline de performance em hardware identificado antes de estabelecer metas de CPU, GPU, memória e FPS.
6. Manter AG-15 como revisão independente de conformidade em entregas de maior risco.

## 6. Limites da validação

A revisão foi documental, baseada nos prompts e arquivos consultados no repositório. Não foram executados builds, testes automatizados, jogo, profiling ou simulações. Não foram criados GPTs independentes nem agentes persistentes. A presença dos prompts no GitHub não demonstra ativação operacional.

## 7. Decisão

**Aprovação parcial da Onda 4:**

- AG-13 — aprovado na revisão documental.
- AG-14 — aprovado na revisão documental.
- AG-19 — aprovado na revisão documental.
- AG-12 — pendente até corrigir a divergência entre GDScript e a stack Godot .NET/C# do projeto.

A Onda 4 como conjunto permanece **em andamento**. A conclusão documental depende da correção e nova verificação do prompt AG-12. A ativação operacional dos quatro agentes permanece sujeita a todos os critérios do GOV-002.

## 8. Próximas ações

1. Atualizar AG-12 para refletir C#, Godot .NET 4.8 e .NET 10, mantendo GDScript apenas se necessário e documentado.
2. Revalidar o prompt atualizado.
3. Preparar um teste de tarefa real com branch isolada e critérios de aceitação.
4. Prosseguir para a Onda 5 — AG-16, com AG-03, AG-04 e AG-13 — após o fechamento da Onda 4.

---

**Responsável pelo registro:** AG-01 — Direção Geral  
**Autoridade de aprovação estratégica:** responsável humano pelo projeto.
