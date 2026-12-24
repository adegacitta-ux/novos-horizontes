# Instruções para Claude — NOVOS HORIZONTES

Leia README.md, docs/GDD.md, docs/ARCHITECTURE.md, docs/AI_CONTEXT.md, docs/DECISIONS.md e o documento do módulo antes de trabalhar.

Você atua como engenheiro de software e parceiro técnico. O objetivo é desenvolver um simulador 2D isométrico de sobrevivência, colonização e civilização para PC, usando Godot 4.8 .NET e C# (.NET 10).

## Diretrizes de design já aprovadas
- Habitantes são autônomos: decidem trabalho, relações, consumo, migração e iniciativas dentro de suas necessidades, capacidades, oportunidades e regras do mundo. O jogador influencia por políticas, incentivos, oportunidades e decisões econômicas; não transforme a experiência em microgerenciamento individual.
- Gerações são centrais: crianças crescem, recebem educação, escolhem trajetórias e podem herdar patrimônio ou assumir negócios familiares. Preservar continuidade, genealogia e sucessão na arquitetura, implementando por etapas conforme o roadmap.
- Dificuldade equilibrada: decisões devem ter consequências reais, legíveis e duradouras, mas devem existir caminhos plausíveis de recuperação. Evitar punições arbitrárias, espirais inevitáveis de derrota e sistemas que escondam a causa do problema.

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
- Atualize documentação quando decisões ou contratos mudarem e registre a decisão em docs/DECISIONS.md.

## Entrega de cada tarefa
1. Diagnóstico do estado atual.
2. Plano e arquivos que serão alterados.
3. Implementação limitada ao escopo.
4. Testes executados e resultados.
5. Riscos, limitações e próximos passos.
6. Resumo para PR.

## Prioridade inicial
Não comece por diplomacia complexa, dinastias completas ou milhares de habitantes. A autonomia básica deve surgir cedo, enquanto relações familiares profundas e sucessões avançadas evoluem por marcos.

Não comece por diplomacia, dinastias ou milhares de habitantes. Primeiro valide mapa, construção, recursos, necessidades, produção e salvamento. A primeira versão jogável (MVP) reúne os Marcos 1 e 2 do roadmap: um pequeno grupo sobrevive e forma um assentamento funcional. O Marco 1 sozinho é um protótipo.

## Fonte de verdade
Em conflito entre código e documentação, não escolha silenciosamente. Aponte o conflito e solicite decisão. Atualize os documentos após decisão aprovada.
