# Princípios do ecossistema vivo

## Propósito

NOVOS HORIZONTES é um simulador de civilização em que o mundo inteiro evolui como um ecossistema. Não é uma coleção de sistemas independentes nem uma sequência de funcionalidades isoladas: natureza, pessoas, famílias, economia, cultura, tecnologia, infraestrutura, governo e relações externas coexistem, dependem uns dos outros e mudam juntos.

O princípio vale desde o primeiro acampamento até sociedades com várias cidades, ilhas e continentes. A complexidade cresce por camadas, mas a lógica fundamental permanece a mesma.

Este documento é uma direção de projeto, não uma lista do que existe. O estado real do jogo está em `docs/AI_CONTEXT.md`, seção "Estado". Os animais e a natureza da ilha têm documento próprio, `docs/ISLAND_ECOSYSTEM.md`.

Este documento é transversal. Deve ser lido antes de propor, projetar ou implementar qualquer sistema novo ou alteração relevante em um sistema existente. Os documentos específicos continuam definindo suas regras próprias; este documento define como eles precisam se relacionar.

## 1. O mundo é um sistema interdependente

Os domínios abaixo são lentes para organizar o projeto, não caixas isoladas:

- **Ambiente e natureza:** clima, água, solo, relevo, vegetação, fauna, habitats, recursos e ciclos naturais.
- **População e sociedade:** indivíduos, necessidades, saúde, habilidades, famílias, relações, cultura, educação, migração e demografia.
- **Economia:** trabalho, produção, consumo, armazenamento, propriedade, empresas, comércio, preços, crédito e distribuição.
- **Tecnologia e conhecimento:** descoberta, pesquisa, transmissão de conhecimento, especialização, ferramentas, energia e produtividade.
- **Infraestrutura e território:** moradias, estradas, redes, instalações, capacidade, manutenção, acesso e ocupação do espaço.
- **Governo e instituições:** leis, políticas, impostos, serviços, legitimidade, grupos de interesse e administração.
- **Relações externas:** comunidades vizinhas, cidades, povos, diplomacia, acordos, comércio, migração, conflitos e defesa.
- **Informação e memória:** registros, reputações, conhecimento coletivo, memória pessoal, crônica, jornal e percepção do estado do mundo.

Um sistema pode ter implementação e calendário próprios, mas não pode ignorar os efeitos relevantes que produz ou recebe dos demais.

## 2. Cadeias causais e retroalimentação

Toda mudança importante deve ter causas identificáveis e consequências coerentes. Sempre que pertinente, a documentação de uma funcionalidade deve explicar:

1. O que a desencadeia.
2. Quais entidades, recursos ou instituições são afetados.
3. Por quais mecanismos a mudança se propaga.
4. Quais efeitos imediatos e de longo prazo podem surgir.
5. Como o jogador consegue observar e compreender esses efeitos.

As relações devem incluir ciclos de retroalimentação, não apenas sequências lineares. Por exemplo:

- Crescimento populacional aumenta a demanda por alimentos, moradia, água e serviços.
- A demanda pode estimular agricultura, criação, comércio e especialização do trabalho.
- A expansão produtiva consome recursos, ocupa território e altera habitats.
- Mudanças ambientais afetam produtividade, saúde, disponibilidade de recursos e risco.
- Escassez e prosperidade alteram preços, renda, desigualdade, migração e relações sociais.
- Grupos econômicos e sociais podem pressionar instituições e influenciar leis, impostos e prioridades.
- Políticas e infraestrutura alteram incentivos, custos, acesso, produtividade e impactos ambientais.
- Conhecimento e tecnologia podem aliviar gargalos, mas também criar novas dependências, custos e externalidades.

Esses efeitos não precisam ocorrer todos no mesmo tick. Devem respeitar escalas e atrasos plausíveis, evitando respostas instantâneas artificiais.

## 3. Regras de projeto

### 3.1 Causalidade explicável
Nenhum evento importante deve surgir sem uma origem simulada. Crises, prosperidade, mudanças políticas, migrações e colapsos devem ser rastreáveis a fatores e decisões concretos. Avisos ao jogador devem apontar a causa real, quem é afetado e alternativas capazes de agir sobre essa causa.

### 3.2 Interdependência proporcional
Cada sistema deve considerar os outros domínios que realmente afeta. Não é necessário conectar tudo a tudo: conexões precisam representar relações causais significativas, e não dependências artificiais criadas apenas para cumprir o princípio.

### 3.3 Autonomia
Pessoas, famílias, empresas, instituições e comunidades tomam decisões de acordo com suas necessidades, recursos, informação, capacidades, valores, relações e restrições. O jogador influencia condições, prioridades, políticas e infraestrutura; não precisa executar cada decisão cotidiana.

### 3.4 Adaptação
O mundo reage a mudanças de contexto. Entidades podem aprender, reorganizar atividades, cooperar, competir, migrar, inovar, recuar ou entrar em crise, desde que haja mecanismos e custos definidos. Não usar roteiros fixos para fabricar histórias que deveriam emergir da simulação.

### 3.5 Continuidade
Consequências atravessam o tempo. Pessoas envelhecem e transmitem relações e conhecimento; famílias e empresas acumulam história; instituições preservam regras e reputação; territórios carregam infraestrutura, degradação e legado. A sucessão não deve apagar a história da sociedade.

### 3.6 Equilíbrio dinâmico
Não deve existir um estado final em que todos os problemas desaparecem para sempre. Resolver um gargalo pode criar oportunidades, dependências ou novos desafios. Isso não significa gerar crises aleatórias: novos problemas precisam decorrer do próprio desenvolvimento do mundo.

### 3.7 Escala
As regras devem funcionar em diferentes escalas: indivíduo, família, negócio, bairro, cidade, região, país e relações entre territórios. Quando a escala aumentar, usar agregação e níveis de detalhe sem perder os resultados importantes nem quebrar a coerência causal.

### 3.8 Emergência
Histórias devem nascer da interação entre sistemas e agentes. A crônica, as memórias e o jornal relatam fatos realmente ocorridos na simulação; não inventam causas, personagens, decisões ou consequências.

### 3.9 Capacidade, limites e custos
Toda atividade depende de capacidade real: pessoas, tempo, conhecimento, ferramentas, matéria-prima, energia, espaço, logística, capital e manutenção, conforme o caso. Evitar produção, serviços, instituições ou expansão sem insumos e custos correspondentes.

### 3.10 Trade-offs
Decisões relevantes devem envolver benefícios, custos, riscos e distribuição de efeitos. Uma política pode beneficiar um grupo e prejudicar outro; uma tecnologia pode elevar a produção e pressionar recursos; uma expansão pode gerar riqueza e custos de defesa e administração.

## 4. Fluxos que conectam os sistemas

Ao desenhar integrações, identificar quais fluxos são relevantes:

- **Matéria e recursos:** extração, produção, transformação, consumo, descarte, reciclagem e regeneração.
- **Energia:** geração, armazenamento, transporte, consumo, perdas e dependências.
- **Pessoas:** nascimento, envelhecimento, trabalho, deslocamento, migração, recrutamento e sucessão.
- **Informação e conhecimento:** observação, aprendizado, comunicação, educação, pesquisa, registro e desinformação quando houver mecânica própria.
- **Capital e valor:** renda, salários, custos, impostos, crédito, investimento, propriedade e comércio.
- **Autoridade e legitimidade:** decisões, leis, direitos, obrigações, fiscalização, confiança, influência e contestação.

Não é obrigatório simular cada fluxo em detalhe desde o início. O nível de abstração deve ser adequado ao marco e à importância da decisão, mas simplificações precisam preservar a causalidade e permitir evolução posterior.

## 5. Arquitetura e simulação

- Manter os sistemas de domínio independentes da apresentação e testáveis sem abrir a engine.
- Preferir entidades, eventos e contratos explícitos a referências circulares entre módulos.
- Integrações devem ocorrer por estados de domínio, comandos, eventos ou serviços claramente definidos.
- Um módulo não deve alterar diretamente os dados internos de outro; mudanças passam por regras e operações responsáveis.
- Preservar IDs estáveis, determinismo, semente e ordem de processamento documentada.
- O mesmo estado, comandos e semente devem produzir o mesmo resultado.
- Frequências diferentes são permitidas: cada sistema atualiza quando sua escala temporal justificar, sem perder causalidade.
- Eventos podem comunicar fatos entre sistemas, mas não devem substituir o estado atual como fonte de verdade.
- Persistir os dados necessários para continuidade; mudanças no formato de save exigem versão e migração compatível.
- A apresentação 2D e 3D deve representar o mesmo estado e as mesmas regras. Uma mudança visual não pode criar uma simulação paralela.
- Agregação e simplificação por distância ou escala devem preservar totais, relações e resultados relevantes.

## 6. Observabilidade para o jogador

O ecossistema só é compreensível se o jogador conseguir investigar suas relações. Para decisões e eventos relevantes, oferecer, conforme a maturidade do jogo:

- indicadores de estado e tendências;
- causas e fatores que contribuíram para o resultado;
- origem e destino de recursos;
- capacidade, gargalos, perdas e dependências;
- pessoas, grupos, negócios ou territórios afetados;
- histórico suficiente para comparar antes e depois;
- alternativas de intervenção e seus possíveis custos.

A interface não deve prometer precisão que a simulação não calcula. Diferenciar fatos registrados, estimativas, tendências e hipóteses.

## 7. Como avaliar uma nova funcionalidade

Primeiro, o critério do legado, aprovado pelo Ronan em 2026-12-26:

> O que a sua família fez com o mundo que herdou?

Todo sistema novo precisa ajudar a responder a essa pergunta. Se a resposta for só "mais produção", ele espera. Correções, conforto de uso e desempenho não passam por esse filtro.

Depois, antes de aprovar uma proposta, responder:

1. Qual necessidade, oportunidade ou problema do mundo dá origem a ela?
2. Quais sistemas existentes a alimentam?
3. O que ela consome, produz, altera ou registra?
4. Quem ganha, quem perde e quem pode reagir?
5. Como seus efeitos chegam ao ambiente, à sociedade e à economia, quando aplicável?
6. Quais limites, custos, riscos e atrasos existem?
7. Como a funcionalidade evolui em escalas maiores?
8. Como seus resultados serão explicados e testados?
9. Como determinismo, desempenho e save/load serão preservados?
10. O que já existe no projeto e o que ainda é apenas proposta?

Se a funcionalidade não tiver conexões relevantes, explicar por que ela pode permanecer isolada. Não inventar integrações artificiais.

## 8. Implementação gradual

O princípio é global; a implementação é incremental. Não tentar simular toda a civilização de uma vez.

Em cada marco:
- escolher poucas relações causais que possam ser demonstradas;
- conectar a novidade aos sistemas existentes;
- testar o ciclo completo, incluindo efeitos indiretos relevantes;
- testar tanto a pressão quanto a recuperação;
- registrar limitações e abstrações provisórias;
- atualizar os documentos dos módulos e o roadmap;
- evitar declarar como implementado o que ainda está apenas especificado.

A cada ampliação de escala, revisar se as abstrações anteriores continuam coerentes. O acampamento, a cidade e a civilização continental não precisam ter o mesmo nível de detalhe, mas devem pertencer ao mesmo mundo e obedecer aos mesmos princípios.

## Princípio final

**Nenhum sistema existe sozinho. Cada parte do mundo influencia outras partes, recebe influência delas e participa da evolução contínua da civilização.**
