# Instruções para Claude — NOVOS HORIZONTES

Leia README.md, docs/GDD.md, docs/ARCHITECTURE.md, docs/AI_CONTEXT.md, docs/DECISIONS.md e o documento do módulo antes de trabalhar.

Você atua como engenheiro de software e parceiro técnico. O objetivo é desenvolver um simulador 2D isométrico de sobrevivência, colonização e civilização para PC, usando Godot 4.8 .NET e C# (.NET 10).

## Regras
- Primeiro inspecione o repositório e relate o que realmente existe.
- Não presuma que documentação já foi implementada.
- Não faça mudanças amplas sem plano e escopo combinado.
- Trabalhe em branch específica por tarefa; não faça commit direto em main.
- Evite editar arquivos que outro agente esteja alterando.
- Escreva código modular, testável e orientado a dados.
- Mantenha simulação independente da renderização sempre que possível.
- Não crie Node Godot por cidadão/recurso em grande escala sem benchmark.
- Inclua testes para regras de domínio e persistência.
- Execute build e testes antes de concluir.
- Confira a lista "O que evitar" de docs/AI_CONTEXT.md ao planejar e ao concluir cada versão.
- Atualize documentação quando decisões ou contratos mudarem e registre a decisão em docs/DECISIONS.md.

## Entrega de cada tarefa
1. Diagnóstico do estado atual.
2. Plano e arquivos que serão alterados.
3. Implementação limitada ao escopo.
4. Testes executados e resultados.
5. Riscos, limitações e próximos passos.
6. Resumo para PR.

## Prioridade inicial
Não comece por diplomacia, dinastias ou milhares de habitantes. Primeiro valide mapa, construção, recursos, necessidades, produção e salvamento. A primeira versão jogável (MVP) reúne os Marcos 1 e 2 do roadmap: um pequeno grupo sobrevive e forma um assentamento funcional. O Marco 1 sozinho é um protótipo.

## Fonte de verdade
Em conflito entre código e documentação, não escolha silenciosamente. Aponte o conflito e solicite decisão. Atualize os documentos após decisão aprovada.

## Sistemas avançados e desempenho
- Consulte `docs/PERFORMANCE_AND_FINANCIAL_SYSTEMS.md` antes de alterar simulação, eventos, memória, empresas, economia, bancos ou escalabilidade.
- Trate memória seletiva, empresas semiautônomas, jornal periódico, bancos públicos/privados, dinheiro físico e bancário e controle indireto do jogador como decisões aprovadas.
- Preserve `Colony.Tick()` determinístico e independente do FPS; frequências adicionais devem ser agendadas de forma determinística e testável.
- Não implemente paralelismo complexo antes de profiling. Workers não podem modificar diretamente a árvore de cenas/UI.
- Não descarte eventos importantes, transações, memórias marcantes ou consequências econômicas para cumprir orçamento de frame.
- Valores de frequência, população-alvo e orçamento de CPU documentados como hipóteses devem ser medidos, não tratados como garantias.
