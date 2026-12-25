# Sistema de autonomia inteligente dos habitantes

> Especificação de produto e direção técnica. Organiza a evolução da autonomia; não afirma que as capacidades propostas já estejam implementadas nem altera, por si só, o escopo de um marco.
>
> `docs/EMERGENT_BEHAVIOR.md` diz **quais** comportamentos os moradores devem ter, com exemplos de rotina, cooperação e convívio. Este documento diz **como** eles decidem e executam: escolha, dependências, reservas e falhas. Se os dois divergirem, vale o que estiver em `docs/DECISIONS.md`.

## 1. Objetivo

Fazer com que a comunidade consiga perceber necessidades, escolher objetivos, organizar tarefas, executar atividades, cooperar e rever decisões sem depender de ordens individuais do jogador.

A autonomia deve emergir dos sistemas reais da simulação: necessidades, estoques, prioridades, aptidões, relações, distância, ferramentas, instalações, clima e disponibilidade. Não deve ser uma camada de ações aleatórias ou animações sem consequência.

**Princípio central:** o jogador orienta a comunidade; os habitantes resolvem o trabalho cotidiano dentro das regras e dos recursos disponíveis.

## 2. Base existente: reaproveitar antes de criar

A implementação deve partir dos sistemas já descritos na arquitetura e nos módulos:

- escolha autônoma de trabalho em Colony.Settlement.cs, com WorkChoice e motivo principal;
- avaliação por falta no estoque, prioridade do jogador, aptidão, pessoas já na meta e distância;
- reavaliação escalonada por hora de jogo, em minutos diferentes;
- HasEnoughHands e HasRoomFor, para evitar excesso de pessoas na mesma meta ou fonte;
- tarefas de criação em Colony.Livestock.cs e LivestockTasks;
- necessidades, trabalho, cansaço, sono, alimentação, humor e relações;
- ofícios, contas de estoque, negócios e histórico de entradas e saídas;
- ferramentas comunitárias e reserva de uma unidade por trabalhador, conforme a arquitetura atual;
- ocupações de tempo livre e ensino entre habitantes.

Antes de implementar uma capacidade, identificar o sistema responsável, os dados existentes e os testes correspondentes. Não criar um segundo planejador ou inventário paralelo para resolver algo que o domínio já representa.

## 3. Modelo de decisão

A autonomia deve ser organizada em uma sequência conceitual, sem exigir que cada habitante execute todos os passos em todos os ticks:

1. **Perceber:** identificar necessidades, oportunidades e bloqueios a partir do estado real da simulação.
2. **Formar objetivos:** transformar necessidades relevantes em metas concretas, respeitando prioridades comunitárias e individuais já existentes.
3. **Avaliar:** comparar atividades viáveis considerando urgência, impacto, aptidão, distância, disponibilidade, relações pertinentes e custo de oportunidade.
4. **Verificar condições:** confirmar materiais, ferramentas, espaço, instalação, capacidade, segurança e pré-requisitos.
5. **Reservar:** reservar de forma atômica os recursos e equipamentos necessários, evitando dupla atribuição.
6. **Executar:** iniciar a atividade e produzir efeitos reais no domínio.
7. **Acompanhar:** verificar progresso e condições que possam invalidar o plano.
8. **Reavaliar:** concluir, continuar, suspender, cancelar ou escolher alternativa quando o contexto mudar.

A primeira implementação deve melhorar a escolha e a explicação das tarefas existentes. Não introduzir uma arquitetura genérica de agentes, árvore de comportamento ou sistema de planejamento complexo sem demonstrar necessidade por testes.

## 4. Prioridades e conflitos

A ordem de decisão deve respeitar as regras específicas de cada sistema. Como orientação geral:

1. risco imediato à vida e necessidades críticas;
2. proteção contra condições ambientais e ameaças;
3. manutenção de necessidades coletivas essenciais;
4. tarefas urgentes e compromissos já assumidos;
5. produção e reposição necessárias;
6. desenvolvimento, aprendizado e melhorias;
7. lazer e conveniência.

Esta lista é uma hierarquia conceitual, não uma nova fórmula numérica. Pesos, exceções e conflitos devem ser definidos por módulo e validados com cenários. Prioridades do jogador influenciam a escolha, mas não tornam possível uma tarefa sem recursos, capacidade ou condições.

Uma pessoa não deve abandonar repetidamente uma tarefa quase concluída por pequenas variações de pontuação. Prever estabilidade de escolha, custo de troca e regras claras de interrupção.

## 5. Planejamento e dependências

Uma atividade pode depender de outras. Exemplo: reparar uma construção exige madeira; se não houver madeira disponível, pode ser necessário coletar ou transportar o material antes do reparo.

Regras:
- representar dependências reais, não uma lista de passos inventada pela interface;
- distinguir tarefa bloqueada, aguardando recurso, em execução, concluída e cancelada;
- evitar ciclos de dependência sem saída;
- não reservar recursos indefinidamente para planos que perderam validade;
- liberar reservas quando uma tarefa for cancelada, substituída ou se tornar impossível;
- permitir alternativas quando o objetivo original não puder ser atendido;
- manter a simulação útil mesmo quando um plano falha.

O planejamento inicial deve ser curto e local. Cadeias complexas de produção podem evoluir com os marcos econômicos e tecnológicos.

## 6. Cooperação

A cooperação deve acontecer quando trouxer benefício mensurável e for compatível com a situação dos envolvidos.

Possibilidades de evolução:
- dividir uma obra em tarefas compatíveis;
- transportar materiais para reduzir um gargalo;
- ajudar uma atividade urgente quando houver capacidade e proximidade;
- substituir temporariamente alguém indisponível em uma função essencial;
- ensinar um habitante com menos experiência.

A cooperação deve respeitar aptidões, relações quando relevantes, distância, ferramentas, reservas, segurança, limites de trabalhadores e prioridades. Não deslocar pessoas apenas para criar uma cena visual. A ajuda precisa alterar o resultado da simulação.

## 7. Produção, ferramentas e estoque

A autonomia pode identificar necessidades de ferramentas, materiais e manutenção, mas deve obedecer aos sistemas econômicos e de equipamentos:

- ferramentas comunitárias são compartilhadas; cada unidade só pode ser usada por uma pessoa por vez;
- materiais reservados para uma tarefa não podem ser consumidos por outra;
- sem unidade livre, a pessoa trabalha à mão, mais devagar; só a pesca e a caça exigem a ferramenta, e nelas a pessoa procura outra atividade;
- fabricação exige receita, insumos, instalação e tempo, conforme o sistema aplicável;
- a reposição de ferramentas compete por recursos com outras necessidades;
- uma unidade em uso ou gasta não conta como disponível;
- o conserto de ferramentas fica para depois, junto da oficina de ferramentas, como decidido em `docs/DECISIONS.md`;
- toda entrada, saída, perda e reserva deve ter causa rastreável.

A falta de um item deve gerar explicação e alternativa viável, não criação automática de recursos.

## 8. Logística e transporte

A logística deve considerar origem, destino, quantidade, capacidade de transporte, distância, caminho, perigo e prioridade.

Evoluir gradualmente:
1. retirar recursos do ponto de coleta e entregá-los ao estoque correto;
2. transportar materiais para obras e oficinas;
3. aproximar estoques de áreas de consumo quando depósitos distribuídos existirem;
4. comparar custo de deslocamento com benefício de transportar;
5. evitar viagens vazias ou repetidas quando uma carga pode atender mais de uma necessidade compatível.

Não presumir que depósitos distribuídos ou sistemas avançados de transporte já existam. Essas capacidades dependem da progressão do jogo.

## 9. Aprendizado e aptidões

A prática e o ensino devem aproveitar o sistema de aptidões existente. Evoluções futuras podem considerar:
- experiência adquirida ao executar uma atividade real;
- qualidade e resultado do trabalho;
- ensino por alguém mais experiente e disponível;
- custo de tempo e oportunidade para aprender;
- limites de progresso e diferenças individuais;
- transmissão de conhecimentos entre gerações quando o sistema correspondente existir.

Observar uma animação não equivale a aprender. O conhecimento deve ser alterado no domínio e persistir no salvamento.

## 10. Falhas, interrupções e adaptação

Uma tarefa pode falhar ou deixar de ser adequada por falta de material, ferramenta, acesso, segurança, capacidade ou mudança de prioridade.

Toda interrupção deve:
- ter uma causa concreta;
- liberar recursos e equipamentos que não serão mais usados;
- preservar o progresso quando isso fizer sentido;
- escolher uma alternativa, aguardar uma condição ou explicar por que não há alternativa;
- evitar ciclos de iniciar e cancelar sem avanço;
- registrar eventos relevantes sem transformar cada microação em um evento histórico.

Não punir o jogador por uma falha invisível nem deixar habitantes presos em tarefas impossíveis.

## 11. Explicabilidade e interface

O jogador deve conseguir entender:
- o que o habitante está tentando fazer;
- por que escolheu essa atividade;
- qual necessidade ou prioridade está atendendo;
- quais recursos, ferramentas ou condições faltam;
- o que está bloqueando o progresso;
- qual alternativa foi escolhida, quando houver.

Reaproveitar WorkChoice e os painéis existentes. Mostrar primeiro o motivo principal e permitir consultar fatores adicionais quando útil. Não exibir uma pontuação técnica opaca como explicação. Mensagens devem refletir o estado real, não uma intenção que ainda não foi confirmada.

## 12. Arquitetura, determinismo e desempenho

- A decisão e seus efeitos pertencem ao domínio C# puro; a apresentação apenas representa o estado.
- Manter compatibilidade com Colony.Tick() e o relógio determinístico.
- Usar semente e ordenação estável quando houver escolhas equivalentes.
- Agendar reavaliações em frequências adequadas e escalonadas; não decidir tudo por quadro.
- Evitar loops globais repetidos e buscas completas desnecessárias.
- Medir custo com populações crescentes e registrar tempo de simulação.
- Manter o mesmo resultado de simulação nas apresentações 2D e 3D.
- Atualizar e testar salvamentos quando novos estados persistentes forem introduzidos.
- Não usar IA generativa, rede ou serviços externos para decisões de rotina.

## 13. Etapas propostas

### Etapa A — Qualidade da decisão
Revisar e testar o mecanismo de escolha existente: estabilidade, conflitos, condições de viabilidade, motivos e prevenção de tarefas redundantes.

### Etapa B — Dependências curtas
Permitir que tarefas reconheçam pré-requisitos simples e aguardem, obtenham ou substituam recursos sem ficar presas.

### Etapa C — Cooperação
Adicionar divisão de tarefas, ajuda e substituição em casos delimitados, com ganho mensurável.

### Etapa D — Logística e produção
Conectar coleta, transporte, fabricação e estoque, com o conserto de ferramentas quando houver a oficina delas, respeitando os marcos de economia e infraestrutura.

### Etapa E — Aprendizado e adaptação
Aprofundar ensino, experiência e reação a mudanças de contexto, aproveitando sociedade, relações e memória.

Estas etapas são uma proposta de evolução transversal. A ordem e o escopo de cada entrega devem ser aprovados no planejamento do marco correspondente.

## 14. Critérios de aceite

Uma etapa só é considerada pronta quando:
1. as decisões são reproduzíveis com o mesmo estado, comandos e semente;
2. não há dupla reserva de pessoa, ferramenta, instalação ou material;
3. tarefas bloqueadas liberam ou preservam reservas corretamente;
4. mudanças de contexto provocam reavaliação sem oscilação excessiva;
5. habitantes não ficam presos em tarefas impossíveis;
6. prioridades do jogador continuam influenciando as escolhas;
7. o motivo da escolha e dos bloqueios pode ser explicado;
8. os efeitos acontecem no domínio, não apenas na animação;
9. salvamento e carregamento preservam estados relevantes;
10. testes cobrem cenários normais, concorrência, falhas e recuperação;
11. desempenho é medido com população crescente;
12. 2D e 3D apresentam o mesmo estado da simulação.

## 15. Cenários mínimos de teste

- Falta de comida: a comunidade prioriza abastecimento de acordo com as regras de sobrevivência.
- Ferramenta indisponível: ninguém recebe a mesma unidade; a pessoa trabalha à mão, mais devagar, ou escolhe outra atividade quando a ferramenta é obrigatória, como na pesca e na caça.
- Material reservado: outra tarefa não consome o que está comprometido.
- Trabalhador indisponível: outra pessoa pode assumir se tiver capacidade e a regra permitir.
- Obra sem material: a tarefa informa o bloqueio e não permanece em execução sem progresso.
- Excesso de trabalhadores: limites de mãos e fontes evitam concentração improdutiva.
- Mudança de clima: atividades incompatíveis são reavaliadas conforme as regras ambientais.
- Aptidão diferente: capacidade influencia a escolha sem excluir injustamente quem está aprendendo.
- Falha de transporte: carga e reservas não desaparecem; o sistema registra o estado e procura alternativa.
- Save/load durante tarefa: a atividade retoma de forma consistente, sem duplicar reservas ou efeitos.

## 16. Fora do escopo inicial

Não implementar de uma vez:
- personalidade complexa com dezenas de variáveis;
- planejamento de longo prazo para cada cidadão;
- cadeia industrial completa antes do marco econômico correspondente;
- logística de grandes cidades antes de existir infraestrutura;
- simulação individual detalhada de cada ação distante;
- controle manual obrigatório de cada trabalhador;
- IA generativa para decidir comportamentos.

A prioridade é uma autonomia pequena, confiável, explicável e escalável, que evolua com a sociedade.

## 13. Formação autônoma de ofícios e transmissão de conhecimento

Os ofícios devem emergir da interação entre necessidades recorrentes, oportunidades reais e decisões dos moradores. O jogador não escolhe uma profissão para cada pessoa. Ele influencia prioridades, infraestrutura, políticas e condições gerais; os habitantes percebem demandas, avaliam sua aptidão e experiência e podem decidir especializar-se quando a atividade for viável.

A decisão deve usar sinais já existentes no domínio, como falta recorrente, metas em aberto, histórico de trabalho, aptidões, experiência, disponibilidade, ferramentas, materiais, instalações, acesso e condições ambientais. Uma necessidade pontual não basta para criar automaticamente uma profissão. Não inventar demanda, recursos, conhecimento ou motivação que a simulação não sustente.

Quando alguém assume um ofício:
- passa a priorizar a atividade profissional, respeitando necessidades críticas, urgências e exceções do próprio sistema;
- desenvolve capacidade por prática real e resultados, sem progresso por mera animação;
- pode dar identidade profissional à casa, exibida de forma consistente na interface e na crônica;
- pode ensinar e transmitir conhecimento a familiares ou outros moradores quando houver oportunidade real;
- pode reavaliar a especialização se a demanda, os insumos ou a viabilidade desaparecerem por tempo relevante.

A continuidade familiar é possível, não automática nem obrigatória. Filhos podem aprender com os pais, mas só seguem o ofício se tiverem aptidão, oportunidade, conhecimento e condições compatíveis. Também podem escolher outro caminho. A morte, partida ou ausência de um profissional não deve garantir sucessão artificial: a atividade pode continuar por outro trabalhador, mudar de mãos, reduzir-se ou desaparecer.

O mesmo princípio vale para agricultura, pastoreio, pesca, coleta, construção, artesanato, comércio e futuras atividades. A agricultura, por exemplo, depende de terreno apropriado, água, sementes, conhecimento, trabalho e demanda; não deve surgir apenas por converter visualmente uma área de grama.

A interface deve explicar as causas confirmadas: qual demanda foi percebida, por que a pessoa era apta, quais condições permitiram a especialização e por que o ofício mudou ou terminou. Se a causa não for conhecida, mostrar a incerteza em vez de inventar uma explicação.

A implementação deve reaproveitar o sistema de ofícios existente e evoluir em etapas pequenas. Não substituir as regras atuais nem criar um planejador paralelo sem necessidade demonstrada. Qualquer nova mecânica deve preservar determinismo, save/load, memória e Crônica, e ter testes para formação, especialização, exceções, transmissão, abandono e recuperação após mudanças de contexto.
