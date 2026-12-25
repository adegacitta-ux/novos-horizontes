# Da sobrevivência ao city-builder

> Diretriz de design proposta por Ronan em 2026-12-25. Define como a mudança de escala e de responsabilidade deve acontecer; não afirma que todos os sistemas descritos já existam no jogo.

## 1. Princípio central

A passagem da sobrevivência para o city-builder não pode ser apenas um aumento no número de moradores, construções ou recursos disponíveis. Ela precisa mudar o tipo de problema que o jogador resolve.

- **Sobrevivência — corpo e escassez:** proteger pessoas identificáveis e responder a necessidades imediatas.
- **Assentamento — automação e gargalos:** organizar infraestrutura, produção, armazenamento, manutenção e prioridades para que a comunidade funcione.
- **Cidade — logística, política e escala:** coordenar redes, serviços, bairros, instituições, comércio e interesses coletivos.

A mudança é gradual. As três camadas coexistem: uma cidade ainda precisa de água e comida, mas o jogador deixa de executar pessoalmente cada tarefa para governar os sistemas que as tornam disponíveis.

## 2. Três fases de responsabilidade

### Fase 1 — Sobrevivência

**Pergunta principal:** como atravessar a próxima noite e manter o grupo vivo?

O foco é a pessoa e o pequeno grupo:
- fome, sede, frio, calor, ferimentos, saúde e descanso;
- abrigo, fogo, coleta, pesca, caça e ferramentas;
- escassez imediata e escolhas difíceis;
- moradores identificáveis, suas histórias, relações e capacidades.

Ações diretas do fundador fazem sentido aqui. O mapa e o conjunto de tarefas são pequenos, e cada recurso pode ter importância imediata.

### Fase 2 — Assentamento

**Pergunta principal:** por que a comunidade não consegue atender às próprias necessidades, apesar de trabalhar?

O foco passa da tarefa isolada para gargalos e fluxos:
- fontes e armazenamento de água;
- produção e conservação de alimentos;
- oficinas, ferramentas, manutenção e capacidade de trabalho;
- transporte, distâncias, acessibilidade e armazenamento;
- prioridades comunitárias e divisão de trabalho;
- proteção contra clima, maré, erosão e outros riscos locais, quando sustentados pelo ambiente simulado.

O jogador começa a resolver causas estruturais. Em vez de mandar buscar cada balde, garante fonte, acesso, capacidade, transporte e armazenamento adequados. A automação deve surgir de conhecimento, infraestrutura, capacidade e regras reais, não de um botão mágico.

### Fase 3 — City-builder

**Pergunta principal:** como manter uma sociedade complexa, justa e resiliente ao longo do tempo?

O foco passa a redes e instituições:
- planejamento territorial e bairros;
- logística de rotas e cadeias de abastecimento;
- saneamento, saúde, educação, energia e serviços;
- políticas, leis, orçamento, impostos e prioridades;
- empresas, comércio, contratos e relações externas;
- interesses sociais, conflitos, legitimidade e continuidade entre gerações.

A escala não apaga as pessoas. O jogador continua podendo acompanhar indivíduos e famílias importantes, mas não deve precisar comandar rotinas triviais de cada morador.

## 3. O ponto de virada não é um número

Não usar um limite isolado de população, dia ou edifícios para declarar que o jogo virou city-builder.

A transição deve emergir quando várias capacidades já existem e se sustentam:
1. a comunidade consegue produzir e distribuir parte relevante do que consome;
2. tarefas rotineiras podem ser assumidas autonomamente por moradores e organizações;
3. infraestrutura cria capacidade coletiva e também custos de operação/manutenção;
4. gargalos passam a depender de cadeias e redes, não só de uma ordem individual;
5. o jogador dispõe de instrumentos de prioridade, planejamento e coordenação adequados à escala.

Esses critérios são uma direção de design; não são gates implementados nem condições numéricas já definidas. Os marcos do roadmap continuam sendo a estrutura de entrega, e cada marco deve introduzir capacidade de forma incremental.

## 4. A memória material da sobrevivência

As decisões iniciais devem deixar consequências no território e nas instituições. A comunidade não começa do zero quando o city-builder começa.

Exemplos de cadeias causais possíveis:
- Um assentamento costeiro escolhido por conveniência pode ficar exposto a ressacas, erosão ou inundação se a geografia e o clima simulados justificarem. A resposta pode exigir proteção, adaptação ou realocação, com custos materiais e sociais.
- Uma fonte de água próxima pode sofrer contaminação quando a densidade, o uso do solo e a falta de saneamento criarem essa condição. O risco deve ser demonstrável e evitável, não uma punição automática por ter escolhido um local.
- Construções improvisadas podem ter materiais, capacidade, durabilidade ou localização inadequados para uma comunidade maior. Reformar, reaproveitar ou substituir deve depender de avaliação e recursos reais.
- Acolher pessoas com origens, conhecimentos e interesses diferentes pode enriquecer a comunidade e também gerar divergências quando surgirem decisões distributivas. Não presumir facções ou conflitos apenas por diversidade.

### Regras para consequências de longo prazo

1. **Causalidade rastreável:** o jogo deve explicar qual decisão, condição ambiental ou mudança posterior produziu o problema.
2. **Sem armadilhas retroativas:** não penalizar o jogador por riscos que eram impossíveis de conhecer ou perceber, salvo quando a incerteza era parte explícita da decisão.
3. **Adaptação possível:** consequências podem ser mitigadas, corrigidas ou aceitas; nem toda escolha inicial deve ser irreversível.
4. **Custos proporcionais:** custos políticos, de confiança, moral, recursos ou tempo só aparecem se os sistemas correspondentes existirem e forem afetados.
5. **Memória do mundo:** o território e a crônica preservam acontecimentos relevantes; não reescrever a história para produzir uma narrativa conveniente.
6. **Não transformar precariedade em estigma:** assentamentos improvisados são respostas a restrições reais, não equivalentes automáticos a bairros degradados ou falhas morais.

## 5. Quatro fluxos que mudam de escala

Os mesmos domínios evoluem de forma conectada, sem virar quatro sistemas desconectados.

| Domínio | Sobrevivência | Assentamento | Cidade |
|---|---|---|---|
| Água | chuva, recipientes, coleta e transporte manual | fontes protegidas, cisternas, poços quando geológica e tecnologicamente adequados, armazenamento e distribuição local | redes, tratamento, saneamento e soluções avançadas conforme tecnologia e recursos |
| Energia e calor | fogueira, combustível e abrigo | produção e distribuição local de calor/energia, manutenção e disponibilidade de combustível | redes energéticas e fontes diversificadas, com operação, perdas e manutenção |
| Comida | coleta, caça, pesca e consumo imediato | cultivo, criação, conservação, estoques, oficinas e logística local | cadeias produtivas, mercados, armazenagem, comércio e importação/exportação quando houver rotas |
| Coesão | confiança, ajuda e relações pessoais | prioridades, rotinas, moradia, trabalho e instituições comunitárias iniciais | leis, serviços, representação, interesses, políticas e custo de vida |

As tecnologias citadas são possibilidades condicionais, não desbloqueios garantidos. Por exemplo, dessalinização, micro-redes solares/eólicas, cadeia fria e redes urbanas só entram quando conhecimento, materiais, energia, escala e capacidade de manutenção tornarem isso plausível. Não antecipar infraestrutura moderna na fase inicial.

## 6. A ferramenta de controle evolui com a escala

O jogador deve receber instrumentos de coordenação progressivamente mais poderosos, sem perder a possibilidade de observar a vida concreta.

- **Sobrevivência:** ordens diretas ao fundador, seleção de locais e ações próximas.
- **Assentamento:** prioridades, metas de estoque, atribuições gerais, capacidade de obras, rotas simples e gestão de gargalos.
- **Cidade:** zoneamento, políticas, orçamento, serviços, logística de redes e planejamento de longo prazo.

A interface acompanha a progressão: só mostra controles que tenham efeito real no estágio atual. Cada ferramenta deve explicar alcance, custo, limite e consequência. Não introduzir zoneamento ou decretos meramente decorativos.

## 7. Autonomia como condição para a escala

O microgerenciamento deve diminuir porque os habitantes, famílias, empresas e instituições ganham capacidade real de agir.

- Necessidades urgentes, segurança e tarefas críticas têm regras claras de prioridade.
- Moradores escolhem atividades compatíveis com aptidões, conhecimento, necessidades, relações, disponibilidade e contexto.
- O jogador define objetivos e restrições; agentes executam rotinas dentro desses limites.
- Empresas e serviços só se tornam autônomos quando possuem recursos, trabalhadores, informação e capacidade operacional.
- Falhas de autonomia devem ser explicáveis: falta de ferramenta, material, acesso, competência, informação, capacidade ou coordenação.
- Ordens manuais explícitas continuam respeitadas e distinguíveis de decisões autônomas.
- Não simular autonomia apenas com animações ou resultados instantâneos sem cadeia causal.

Com 80 moradores, por exemplo, o jogador não deve precisar clicar em cada corte, fogueira ou deslocamento rotineiro. Deve conseguir garantir serviços, suprimentos, prioridades e cobertura; situações excepcionais e pessoas relevantes continuam acessíveis em detalhe.

## 8. Falhas sistêmicas e crises

Na sobrevivência, uma falha pode afetar diretamente uma pessoa naquela noite. Na cidade, uma falha pode atravessar várias redes.

Exemplos condicionais:
- uma tempestade interrompe uma rota marítima existente e reduz abastecimento de materiais ou alimentos importados;
- falha de água ou saneamento aumenta risco sanitário se houver exposição e condições epidemiológicas plausíveis;
- interrupção de energia afeta serviços que realmente dependam dela;
- empresa sem caixa deixa de pagar, produzir ou comprar insumos e afeta fornecedores e trabalhadores;
- conflito trabalhista surge de condições, interesses e capacidade de organização efetivamente simulados.

Crises não devem ser eventos aleatórios desconectados. Devem ter causas, sinais prévios quando detectáveis, impactos proporcionais e respostas possíveis. A incerteza deve ser comunicada honestamente.

## 9. Integração com os marcos atuais

- **Marcos 1 e 1B:** estabelecer a camada de sobrevivência e a relação concreta com o ambiente.
- **Marcos 2 e 2B:** transformar o grupo em assentamento, com rotinas, relações, famílias, autonomia inicial e continuidade.
- **Marco 3:** ampliar produção, ofícios, empresas, dinheiro e comércio; a economia passa a criar dependências e gargalos próprios.
- **Marco 4:** adicionar infraestrutura, conhecimento, saúde e manutenção capazes de sustentar maior escala.
- **Marco 5:** introduzir governo, serviços, orçamento, políticas e conflitos públicos.
- **Marco 6:** aprofundar famílias, gerações e continuidade da sociedade.

Esta diretriz não altera a ordem nem os critérios atuais do roadmap. Ela explica como a experiência deve mudar ao atravessá-los. Novos marcos ou gates só devem ser criados por decisão explícita e com critérios verificáveis.

## 10. Critérios de aceite

1. O jogador percebe mudança no tipo de problema, não só aumento de números.
2. Decisões iniciais continuam produzindo consequências rastreáveis em fases posteriores.
3. Consequências têm base física, social ou econômica simulada e alternativas de resposta.
4. O controle direto diminui conforme autonomia real aumenta.
5. A interface apresenta ferramentas adequadas à escala, sem expor sistemas ainda inexistentes.
6. Água, energia/calor, comida e coesão atravessam as fases mantendo relações causais.
7. Sistemas avançados dependem de tecnologia, recursos, conhecimento e manutenção plausíveis.
8. Crises urbanas emergem de redes e dependências existentes, não de penalidades aleatórias.
9. Pessoas continuam tendo identidade e história mesmo quando a gestão opera em escala.
10. Determinismo, save/load, observabilidade e paridade 2D/3D são preservados.

## 11. Implementação incremental sugerida

1. Auditar os sistemas atuais e identificar o que já muda a escala de decisão.
2. Mapear uma cadeia completa de cada domínio (água, comida, energia/calor e coesão) do início à fase urbana, separando implementado, planejado e ausente.
3. Implementar uma consequência persistente inicial, com causa observável e solução possível, antes de criar várias penalidades.
4. Auditar tarefas manuais e autônomas; remover microgerenciamento somente quando a alternativa autônoma for confiável e testada.
5. Introduzir instrumentos de controle por capacidade real, um de cada vez.
6. Testar partidas longas e cenários de falha para verificar que a cidade não depende de intervenção individual constante.

Não implementar todos os exemplos de uma vez. Escolher fatias pequenas, integradas e verificáveis.

## 12. Fora do escopo

- Não impor números universais de população para a transição.
- Não introduzir automaticamente favelas, contaminação, facções, greves ou colapsos.
- Não assumir continente, importação ou rotas externas antes de existirem no mundo e no estágio correspondente.
- Não adicionar tecnologias modernas sem base material, científica e operacional.
- Não remover a identidade dos moradores nem transformar a cidade em uma planilha abstrata.
- Não declarar como implementados sistemas que ainda são propostas.
