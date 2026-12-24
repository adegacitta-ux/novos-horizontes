# Contexto compartilhado para agentes de IA

## Projeto
NOVOS HORIZONTES é um simulador 2D isométrico para PC sobre sobrevivência, colonização, construção de cidades e civilização. O jogador começa em uma ilha/território desconhecido com poucos sobreviventes e desenvolve sociedade com população, famílias, empresas, ciência, governo, ambiente e diplomacia.

## Decisões de design aprovadas
- **Autonomia dos habitantes:** habitantes agem por conta própria; o jogador influencia por políticas, incentivos, oportunidades, infraestrutura e decisões econômicas. Evitar microgerenciamento como requisito de funcionamento.
- **Gerações:** crianças crescem, recebem educação, escolhem trajetórias e podem assumir negócios e patrimônio familiar. Famílias e legado são centrais para a progressão de longo prazo.
- **Dificuldade:** equilibrada. Decisões têm consequências reais, mas o jogo deve explicar causas e oferecer caminhos plausíveis de recuperação.

## Pilares
Sociedade; Economia; Civilização; Ciência e Tecnologia; Diplomacia; Ambiente.

## Stack
Godot 4.8 .NET e C# (.NET 10) para domínio/simulação. GDScript pode ser usado para cenas/integração quando fizer sentido.

## Regras obrigatórias
1. Ler README.md, docs/GDD.md, docs/ARCHITECTURE.md e documentos do módulo antes de alterar arquitetura.
2. Não apresentar hipóteses como requisitos aprovados.
3. Não implementar tudo de uma vez; seguir roadmap e manter MVP pequeno.
4. Separar domínio/simulação da apresentação.
5. Não usar Nodes individuais para milhares de entidades sem benchmark.
6. Criar testes para regras econômicas e de simulação.
7. Preservar compatibilidade de saves ou documentar migrações.
8. Não alterar arquivos de outro agente sem coordenar.
9. Não fazer commit direto em main; trabalhar em branch e abrir PR.
10. Atualizar documentação após decisões aprovadas.
11. Projetar autonomia como decisões de domínio explicáveis, não como ordens individuais constantes.
12. Preservar identidade e continuidade de pessoas, famílias, patrimônio e empresas entre gerações e saves.
13. Balancear crises com consequências reais e rotas de recuperação; não usar punição arbitrária ou opaca.

## Estado
Os Marcos 0 e 1 estão implementados: projeto Godot, mapa isométrico, testes, CI e o protótipo de sobrevivência (fundador, tarefas, necessidades, construção, tempo e salvamento). Os demais sistemas existem apenas na documentação.

## Fluxo de trabalho
Antes: resumir objetivo, identificar módulos/arquivos, propor plano e critérios de aceite, inspecionar estado real do repositório.
Depois: implementar escopo combinado, executar testes/build, informar arquivos/decisões/testes/limitações, atualizar docs e abrir PR.

## Coordenação multi-IA
GitHub é fonte única da verdade. Cada agente trabalha em branch própria com tarefas e arquivos delimitados. Evitar editar o mesmo arquivo simultaneamente. Integrar por PR, revisão e testes. Um coordenador mantém o roadmap e as decisões, registradas em docs/DECISIONS.md.

## Pendências
Época inicial; estilo artístico; geração de mapas; tom/classificação; combate; campanha/sandbox.
