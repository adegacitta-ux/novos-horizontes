# Instruções para Claude — NOVOS HORIZONTES

Leia README.md, docs/GDD.md, docs/ARCHITECTURE.md, docs/AI_CONTEXT.md, docs/DECISIONS.md e o documento do módulo antes de trabalhar. Leia também `docs/PROJECT_PLAN_2027.md` antes de propor ou iniciar qualquer tarefa; confira novamente no GitHub o estado atual das branches, PRs e checks. O plano orienta prioridades, mas não concede autorização automática para implementar frentes, alterar trabalho de outro agente ou fazer merge.

Você atua como engenheiro de software e parceiro técnico. O objetivo é desenvolver um simulador, em 2D isométrico e em passagem para 3D, de sobrevivência, colonização e civilização para PC, usando Godot 4.8 .NET e C# (.NET 10).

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
- Execute build e testes antes de concluir, só os que a mudança pode afetar: a regra completa está em docs/AI_CONTEXT.md, "Como testar".
- Confira a lista "O que evitar" de docs/AI_CONTEXT.md ao planejar e ao concluir cada versão.
- Atualize documentação quando decisões ou contratos mudarem e registre a decisão em docs/DECISIONS.md.

## Entrega de cada tarefa
1. Diagnóstico do estado atual.
2. Plano e arquivos que serão alterados.
3. Implementação limitada ao escopo.
4. Testes executados, testes reaproveitados de resultados anteriores, o que passou e falhou, e o que ainda falta testar.
5. Riscos, limitações e próximos passos.
6. Resumo para PR.

## Prioridade inicial
Não comece por diplomacia, dinastias ou milhares de habitantes. Primeiro valide mapa, construção, recursos, necessidades, produção e salvamento. A primeira versão jogável (MVP) reúne os Marcos 1 e 2 do roadmap: um pequeno grupo sobrevive e forma um assentamento funcional. O Marco 1 sozinho é um protótipo.

## Fonte de verdade
Em conflito entre código e documentação, não escolha silenciosamente. Aponte o conflito e solicite decisão. Atualize os documentos após decisão aprovada.
