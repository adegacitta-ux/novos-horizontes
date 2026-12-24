# Contexto compartilhado para agentes de IA

## Projeto
NOVOS HORIZONTES é um simulador 2D isométrico para PC sobre sobrevivência, colonização, construção de cidades e civilização. O jogador começa em uma ilha/território desconhecido com poucos sobreviventes e desenvolve sociedade com população, famílias, empresas, ciência, governo, ambiente e diplomacia.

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

## Estado
Os Marcos 0, 1 e 1B estão implementados, e o Marco 2 está em andamento: projeto Godot, mapa isométrico, testes, CI e o protótipo de sobrevivência (fundador, tarefas, necessidades, construção, tempo e salvamento). Os demais sistemas existem apenas na documentação.

## O que evitar
Reclamações mais comuns de quem joga títulos parecidos. Conferir a cada versão se o trabalho feito cai em alguma delas e dizer no PR o que foi conferido.

1. **Perde a graça quando a cidade se estabiliza.** Famílias, negócios, política e dilemas precisam continuar criando histórias.
2. **O jogo não explica o que deu errado.** Avisar antes da crise, com a causa e o que fazer; ninguém para de trabalhar sem motivo visível.
3. **As pessoas parecem sem vida ou somem na multidão.** Moradores têm relações e memória, e o jogador pode acompanhar suas pessoas favoritas.
4. **O herdeiro só muda de nome.** Ele tem aptidões, amigos e rivais próprios, e os moradores reagem à troca.
5. **As escolhas têm pouco efeito.** As consequências são reais e voltam anos depois.
6. **O combate é raso.** Fica para mais tarde e só entra se ficar bom.
7. **Há esperas longas e lentidão com a cidade grande.** Manter o controle da velocidade do tempo, o detalhe conforme o zoom e medir o desempenho.
8. **Os moradores tomam decisões burras.** Ninguém atravessa o mapa ignorando o que está perto; a escolha de fonte, estoque e tarefa considera a distância.
9. **Há microgerenciamento demais.** O jogador orienta por prioridades e regras; corrigir pessoa por pessoa não pode ser necessário para a comunidade funcionar.
10. **A dificuldade parece injusta.** Toda crise vem de escolhas ou de algo avisado antes, e tem saída.

## Fluxo de trabalho
Antes: resumir objetivo, identificar módulos/arquivos, propor plano e critérios de aceite, inspecionar estado real do repositório.
Depois: implementar escopo combinado, executar testes/build, informar arquivos/decisões/testes/limitações, atualizar docs e abrir PR.

## Coordenação multi-IA
GitHub é fonte única da verdade. Cada agente trabalha em branch própria com tarefas e arquivos delimitados. Evitar editar o mesmo arquivo simultaneamente. Integrar por PR, revisão e testes. Um coordenador mantém o roadmap e as decisões, registradas em docs/DECISIONS.md.

## Pendências
Época inicial; geração de mapas; classificação etária; combate; campanha/sandbox.

## Decisões adicionais aprovadas em 2026-12-24
- Memória dos habitantes é seletiva: acontecimentos relevantes, com memórias marcantes preservadas e detalhes secundários resumíveis.
- Empresas são semiautônomas inicialmente, com decisões operacionais limitadas e explicáveis; autonomia cresce por fases.
- Jornal periódico baseado exclusivamente em eventos reais da simulação.
- Sistema bancário terá instituições públicas e privadas; dinheiro físico e bancário/digital coexistem; jogador influencia indiretamente por regulação e políticas.
- Sistema financeiro exige distinção entre dinheiro físico, depósitos, empréstimos, dívidas, reservas e capital, com partidas dobradas.
- Desempenho é transversal: scheduler determinístico, Simulation LOD, agregação, profiling e paralelismo somente quando medido e seguro.
- Frequências, orçamento de CPU e populações de teste são hipóteses, não garantias.

Consultar [docs/PERFORMANCE_AND_FINANCIAL_SYSTEMS.md](PERFORMANCE_AND_FINANCIAL_SYSTEMS.md) como especificação consolidada.
