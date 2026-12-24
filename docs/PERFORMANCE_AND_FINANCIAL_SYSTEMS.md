# Sistemas de sociedade, finanças e escalabilidade — NOVOS HORIZONTES

> Especificação de design e arquitetura aprovada em 2026-12-24. Este documento registra diretrizes e propostas de implementação; não significa que os sistemas já estejam implementados.

## 1. Objetivo

Permitir que a simulação evolua de um pequeno assentamento para uma civilização complexa sem exigir que todos os agentes, empresas e instituições sejam recalculados com o mesmo detalhe e frequência. A sociedade deve produzir histórias emergentes, economia explicável e instituições financeiras coerentes, preservando determinismo, persistência e desempenho.

## 2. Decisões aprovadas

- **Memória dos habitantes:** seletiva. Pessoas registram acontecimentos relevantes, não cada ação cotidiana.
- **Empresas:** semiautônomas inicialmente. Administram operações e tomam decisões limitadas; a autonomia cresce com a maturidade econômica e institucional.
- **Jornal:** periódico. Edições semanais ou mensais baseadas exclusivamente em acontecimentos reais da simulação. A cadência exata será validada no jogo.
- **Sistema bancário — propriedade:** bancos públicos e privados.
- **Sistema monetário:** dinheiro físico e bancário/digital coexistem. O digital representa saldos e obrigações, não uma segunda moeda independente.
- **Papel do jogador no sistema financeiro:** indireto, por leis, regulação, impostos, infraestrutura e políticas; não administra cada empréstimo privado.
- **Desempenho:** simulação independente do FPS, atualizações em frequências diferentes, níveis de detalhe, agregação e otimização orientada por medições.

## 3. Eventos como integração entre sistemas

Eventos estruturados conectam simulação, memória, economia, empresas e jornal. Um evento deve conter, conforme aplicável:
- ID estável;
- tipo;
- instante/tick do jogo;
- entidade de origem e entidades envolvidas;
- localização;
- dados tipados necessários para interpretar o acontecimento;
- importância e categorias.

Eventos são fatos da simulação, não texto de interface. O jornal, as biografias e os relatórios consomem esses fatos; não criam nem alteram a verdade do mundo. Evitar event sourcing completo nesta fase: manter estado atual persistido e registrar eventos relevantes com retenção adequada.

## 4. Memória seletiva dos habitantes

### 4.1 Categorias
- **Pessoal/familiar:** nascimento, casamento, morte de pessoa próxima, mudança importante ou perda significativa.
- **Profissional/econômica:** contratação, promoção, demissão, conquista profissional, fundação ou perda de negócio.
- **Social/comunitária:** amizade marcante, rivalidade, ajuda recebida, conflito ou acontecimento coletivo que afetou a pessoa.

### 4.2 Regras
1. Nem toda ação gera memória.
2. A relevância é individual: pessoas envolvidas no mesmo evento podem guardar memórias e consequências diferentes.
3. Memórias marcantes permanecem; memórias secundárias podem ser resumidas ou consolidadas.
4. A memória seletiva não apaga marcos históricos importantes da biografia.
5. Memórias podem influenciar relações e decisões futuras, mas os efeitos devem ser graduais e explicáveis.
6. Identificadores, datas e vínculos precisam sobreviver a save/load.

### 4.3 MVP
Começar com poucos tipos de memória ligados a eventos já existentes. Armazenar ID da pessoa, evento de origem, categoria, data, participantes, importância e eventual efeito. Não implementar narrativa generativa como dependência da simulação.

## 5. Empresas semiautônomas

### 5.1 Responsabilidades
A empresa é uma entidade separada de seus proprietários e mantém identidade, instalações, estoque, capital, receitas, custos, dívidas, trabalhadores e histórico quando há mudança de controle.

### 5.2 Autonomia inicial
As empresas podem ajustar produção, administrar estoques, contratar dentro das regras, ajustar preços dentro de limites e tomar decisões operacionais. Expansão, abertura de filiais, grandes empréstimos, fusões e aquisições ficam condicionados à fase tecnológica/econômica e às regras institucionais.

### 5.3 Decisão explicável
Decisões consideram demanda, capital, liquidez, insumos, trabalhadores e qualificação, concorrência, distância/logística, dívidas e risco. Registrar os fatores principais e a justificativa da decisão. Evitar ciclos irracionais de expansão, endividamento e falência por meio de limites, avaliação de risco e testes prolongados.

### 5.4 MVP
No Marco 3: empresa básica com produção, estoque, venda, contratação, receitas, custos e decisões operacionais limitadas. Expansão autônoma complexa, grupos econômicos, fusões e sucessão aprofundada ficam para fases posteriores.

## 6. Economia rastreável e contabilidade

Distinguir claramente:
- produzido;
- armazenado;
- reservado;
- em transporte;
- entregue;
- consumido;
- perdido/deteriorado.

Começar com quantidades agregadas por recurso e local, registrando origem, destino e motivo das movimentações. Rastrear lotes individualmente apenas quando qualidade, validade ou propriedade específica justificarem.

Relatórios devem explicar gargalos e causas: falta de insumo, mão de obra, capacidade, acesso, transporte ou capital. Não mostrar apenas o sintoma.

## 7. Sistema bancário

### 7.1 Instituições
Introduzir gradualmente bancos comerciais privados e bancos públicos. Cooperativas de crédito e banco central são possibilidades de fases avançadas, não parte do primeiro MVP.

- **Privados:** buscam sustentabilidade e rentabilidade, respeitando capital, liquidez e regulação.
- **Públicos:** podem apoiar prioridades de desenvolvimento, mas também precisam de balanço e sustentabilidade.
- **Cooperativas:** futuras, pertencentes aos associados.
- **Banco central/autoridade monetária:** futuro, quando houver instituições e maturidade econômica para justificar política monetária e supervisão.

### 7.2 Dinheiro físico e bancário
Dinheiro físico circula em transações presenciais. Depósitos representam saldos bancários. Depositar dinheiro físico altera a composição dos meios de pagamento, não o patrimônio monetário total do depositante. Empréstimos criam um ativo (crédito a receber) para o banco e uma obrigação (dívida) para o tomador; o saldo disponibilizado deve ter contrapartida contábil.

### 7.3 Serviços
Depósitos, saques, transferências, crédito empresarial e, posteriormente, crédito pessoal, financiamento imobiliário, investimentos e serviços avançados. A disponibilidade depende de tecnologia, infraestrutura e instituições.

### 7.4 Crédito e risco
Cada empréstimo registra credor, tomador, principal, taxa, prazo, cronograma, garantias se houver, saldo devedor, pagamentos e estado. Avaliação considera capacidade de pagamento, renda/receita, dívidas, patrimônio, histórico, garantias e risco do negócio. Inadimplência deve ter causas e consequências legíveis.

### 7.5 Contabilidade
Adotar partidas dobradas para operações financeiras. Lançamentos devem ser consistentes, auditáveis e imutáveis; saldos são derivados dos lançamentos válidos, não alterados diretamente pela interface. Operações financeiras devem ser atômicas e testadas para evitar duplicação, criação indevida ou desaparecimento de dinheiro.

### 7.6 Controle indireto
O jogador influencia por licenciamento, requisitos de capital, reservas, proteção de depósitos, impostos, fiscalização, crédito público e, em fase avançada, taxa de referência. Não controla individualmente empréstimos de bancos privados. Separar juros de empréstimo, taxa de referência e inflação.

### 7.7 MVP bancário
No Marco 3, somente se a contabilidade e os agentes econômicos estiverem estáveis: uma instituição financeira, depósitos/saques, contas, transferências, crédito empresarial simples, juros, pagamentos e inadimplência básica. Bancos concorrentes, falências sistêmicas, mercado de capitais, câmbio e banco central ficam para depois.

## 8. Jornal periódico

O jornal publica edições periódicas, inicialmente com cadência semanal sugerida; mensal é alternativa a validar. Editorias iniciais:
- sociedade e famílias;
- economia e empresas;
- ciência e tecnologia;
- governo e diplomacia;
- ambiente e acontecimentos.

Selecionar eventos por relevância, impacto, novidade, proximidade com a comunidade e diversidade editorial. Agrupar eventos repetitivos, limitar notícias por edição e evitar duplicação. Cada notícia aponta para evento, pessoa, empresa ou local relacionado, quando aplicável. Notícias são exclusivamente baseadas em fatos existentes; previsões devem ser identificadas como previsões, nunca como acontecimentos consumados.

MVP: modelos de texto com variáveis, sem IA generativa obrigatória; edição periódica; arquivo de edições; abrir entidade/local relacionado.

## 9. Desempenho e escalabilidade

### 9.1 Tempo desacoplado do FPS
O relógio da simulação não depende dos frames. Preservar o contrato atual de `Colony.Tick()` (um minuto de jogo por tick), salvo decisão técnica futura documentada. Sistemas podem executar em frequências diferentes, com agenda determinística.

### 9.2 Scheduler
Criar um scheduler de simulação que:
- mantém agenda de atualizações por sistema/entidade;
- distribui reavaliações em ticks diferentes para evitar picos;
- usa prioridades e prazos máximos;
- registra atrasos e tamanho das filas;
- não descarta operações econômicas, sociais ou históricas importantes;
- preserva ordem determinística e reprodutível.

Frequências sugeridas são hipóteses para profiling, não requisitos rígidos: animação por frame; movimento próximo várias vezes por segundo; necessidades em intervalos curtos; produção em períodos; decisões empresariais em intervalos de jogo maiores; economia regional agregada por hora/dia; memórias disparadas por eventos; jornal em período semanal/mensal. Ajustar por medição e coerência do mundo.

### 9.3 Níveis de detalhe da simulação (Simulation LOD)
Usar pelo menos três níveis funcionais:
- **Detalhado:** pessoas/entidades próximas, selecionadas ou envolvidas em eventos importantes.
- **Simplificado:** agentes ativos distantes, mantendo necessidades, trabalho e resultados essenciais.
- **Agregado:** grupos e atividades repetitivas representados por estatísticas, sem apagar identidade, relações ou histórico individual.

A distância da câmera não é o único critério. Relevância, emergência, evento pendente, risco e impacto também determinam prioridade. Transições entre níveis devem preservar resultados e evitar saltos de estado.

### 9.4 Agregação
Agrupar cálculos operacionais homogêneos (por exemplo, produção de trabalhadores com mesma atividade/condições), mantendo indivíduos e IDs no domínio. Reexpandir para detalhe quando houver seleção, evento significativo ou necessidade de decisão individual. Não usar agregação que destrua causalidade, memória ou determinismo.

### 9.5 Paralelismo
Primeiro implementar e testar uma simulação correta e determinística em thread controlada. Paralelizar apenas cálculos independentes identificados por profiling. Workers não modificam diretamente a árvore de cenas nem a UI; recebem snapshots/dados consistentes e retornam resultados por filas. Aplicar resultados em pontos controlados. A ordem de conclusão das threads não pode alterar o resultado da simulação.

### 9.6 Renderização
O estado do mundo existe em dados de domínio, não como um Node por habitante, recurso ou transação. Nodes ficam para cenas e elementos que precisam de comportamento visual. Usar desenho em lote, instancing, culling e detalhe por zoom quando benchmarks justificarem. Não renderizar o que está fora da tela.

### 9.7 Orçamento de processamento
Medir o custo de cada sistema e definir orçamentos por frame/tick após profiling. O valor inicial de 4 ms para trabalho de simulação por frame é apenas hipótese experimental. Se o orçamento for excedido, adiar tarefas rotineiras com prazo e fairness; não descartar eventos nem transações importantes. Emergências têm prioridade, mas nenhuma tarefa pode permanecer indefinidamente na fila.

### 9.8 Medição e testes
Criar cenários determinísticos com 100, 500, 2.000, 5.000, 10.000 e, como stress test, 25.000/50.000 habitantes, além de empresas, edifícios, rotas, eventos e transações em volume crescente. Medir CPU, memória, alocações/GC, tamanho de filas, tempo por sistema, frame time, save/load e determinismo. Esses números são cenários de teste, não promessa de população suportada.

Metas provisórias: buscar 60 FPS no PC de referência, com frame budget de 16,67 ms; reservar inicialmente até 4 ms por frame para trabalho de simulação não visual como hipótese a validar. Perfilar C# com ferramentas adequadas ao runtime .NET; o profiler do Godot não substitui profiling específico de C#.

### 9.9 Salvamento
Salvar estado consistente em ponto controlado. Para gravação assíncrona, capturar snapshot imutável/coerente antes de escrever. Persistir seed, tick, IDs, entidades, contas, lançamentos, dívidas, memórias e eventos pendentes relevantes. Migrações de save devem ter testes. Nunca salvar um estado parcialmente aplicado por workers.

## 10. Roadmap

- **Marco 1:** preservar tick determinístico, IDs, estado separado da renderização e testes de desempenho básicos; sem banco formal.
- **Marco 2:** identidade individual, memórias essenciais disparadas por eventos, dados econômicos e patrimônio básico; perfis de população crescente.
- **Marco 3:** empresas semiautônomas, economia rastreável, contabilidade, primeiro banco/casa financeira, contas, depósitos, transferências e crédito empresarial simples; primeira edição do jornal periódico.
- **Marco 4:** educação/qualificação, mobilidade profissional, pagamentos digitais e financiamento de infraestrutura/pesquisa quando houver base financeira.
- **Marco 5:** bancos públicos e privados estruturados, regulação, orçamento/dívida pública e políticas de crédito.
- **Marco 6:** herança de patrimônio e dívidas, sucessão empresarial e memória/legado entre gerações.
- **Marco 7:** finanças entre cidades, comércio externo, câmbio e instituições avançadas.
- **Todos os marcos:** trabalho contínuo de performance, profiling, testes de carga, save/load e preservação de determinismo. Não esperar o Marco 8 para otimizar.

## 11. Critérios de aceitação

- Memórias relevantes permanecem após save/load e não crescem sem limite por ações triviais.
- Empresas executam decisões permitidas e explicam fatores principais.
- O jornal publica apenas fatos existentes, sem duplicação, e preserva edições.
- Recursos podem ser rastreados entre produção, estoque, reserva, transporte, entrega, consumo e perda.
- Operações bancárias mantêm partidas dobradas e saldos consistentes.
- Scheduler não depende de FPS, distribui tarefas e não perde eventos importantes.
- Mudança de Simulation LOD preserva resultados e identidade.
- Paralelismo não altera resultados determinísticos.
- Testes de carga medem crescimento de CPU/memória e não substituem evidência por metas declaradas.

## 12. Fora do escopo imediato

Não implementar agora: banco central completo, mercado de ações, câmbio internacional, seguros, mercado imobiliário avançado, imprensa com linha editorial política, memória autobiográfica completa, IA generativa obrigatória, milhares de agentes com Nodes próprios ou paralelismo complexo antes de profiling.
