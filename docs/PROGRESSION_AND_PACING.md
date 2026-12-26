# Progressão, ritmo e validação do assentamento

## Objetivo

Definir critérios observáveis para avaliar o ritmo da partida, a progressão das necessidades, a economia e a utilidade das construções. Esta documentação orienta experimentos e balanceamento; não altera, por si só, regras, números ou calendário do jogo.

Princípio de design:

> A comunidade não precisa estar sempre em perigo; precisa sempre ter algo significativo para desenvolver, proteger ou conquistar.

A estação deve mudar o contexto e as prioridades. O jogador precisa conseguir antecipar necessidades e perceber consequências, sem receber uma lista artificial de tarefas nem enfrentar escassez permanente.

## Escopo e estado das decisões

- O calendário atual documentado usa 12 dias por ano, com quatro estações de três dias.
- Modelos de 24 e 48 dias por ano são hipóteses de comparação, não decisões aprovadas para implementação.
- Nenhum valor de consumo, produção, capacidade ou duração deve ser alterado apenas com base nesta especificação.
- A avaliação deve considerar o jogo real, além de testes automatizados e simulações.
- Mudanças devem preservar determinismo, save/load e paridade funcional entre 2D e 3D.

## 1. Progressão durante as estações

Cada estação deve criar ou revelar oportunidades, necessidades e consequências de acordo com as condições reais da comunidade.

Observar, sem impor uma sequência rígida:

- **Início:** mudanças de contexto, oportunidades ou necessidades que influenciam prioridades.
- **Desenvolvimento:** decisões sobre trabalho, produção, consumo, relações e construções.
- **Preparação:** antecipação de condições futuras, inclusive da próxima estação.
- **Transição:** efeitos observáveis das decisões anteriores e mudança efetiva de contexto.

A fase não deve gerar tarefas só para ocupar tempo. Eventos e necessidades precisam ter causas identificáveis no estado do mundo, da população, do clima, dos recursos ou das atividades.

**Sinal de problema:** vários dias passam sem uma decisão relevante, sem objetivo útil e sem mudança significativa no estado da comunidade.

## 2. Economia e recursos

Acompanhar, por recurso e ao longo do tempo:

- estoque disponível, capacidade e ocupação;
- entradas, produção, consumo, perdas e saídas;
- ritmo recente de consumo e duração estimada das reservas;
- recursos reservados para obras e outras finalidades;
- moradores trabalhando, sem atividade útil ou impedidos de trabalhar;
- produção sem destino e demanda que não consegue ser atendida.

Estoques cheios não são automaticamente um problema: podem representar segurança ou preparação. Tornam-se sinal de desequilíbrio quando permanecem cheios sem uso, investimento, comércio, manutenção ou outra finalidade, enquanto há trabalho ocioso ou falta de objetivos.

Da mesma forma, escassez constante não é sinônimo de desafio. Se o jogador só repete coleta para impedir uma crise previsível, a economia não está oferecendo decisões suficientemente variadas.

**Sinais de problema:**

- excedentes persistentes sem destino e sem decisão interessante;
- moradores ociosos apesar de necessidades ou oportunidades plausíveis;
- faltas recorrentes causadas por produção, consumo ou armazenamento mal calibrados;
- reservas que não permitem ao jogador compreender o que está protegido e o que pode ser usado.

Não fixar limites numéricos nesta etapa. Os valores devem vir de medições e partidas comparáveis.

## 3. Construções

Para cada construção, registrar:

1. Qual necessidade, limitação ou oportunidade justifica a obra?
2. Quais recursos, trabalho e tempo ela exige?
3. O que muda quando fica pronta?
4. Que novas decisões ou cadeias de atividade ela permite?
5. Continua útil? Em quais condições?
6. O jogador consegue perceber a consequência?

Uma obra pode ter valor indireto, social ou preventivo; não precisa resolver uma emergência imediata. Porém, seu propósito e seus efeitos devem ser compreensíveis.

**Sinal de problema:** a construção altera apenas um número, sem mudar de forma perceptível as possibilidades, a segurança, a organização ou a história da comunidade.

## 4. Comparação de calendários

Comparar três cenários, mantendo as mesmas condições iniciais e regras sempre que possível:

| Cenário | Dias por ano | Dias por estação | Estado |
|---|---:|---:|---|
| Atual | 12 | 3 | Referência documentada |
| Alternativa A | 24 | 6 | Hipótese de teste |
| Alternativa B | 48 | 12 | Hipótese de teste |

A comparação deve observar:

- decisões relevantes por estação e por hora de jogo;
- tempo em que o jogador aguarda sem ter ação significativa;
- variação de estoques e duração das reservas;
- trabalho útil, ociosidade e gargalos;
- preparação e consequências do inverno;
- desenvolvimento de famílias, idades, ofícios e sucessão;
- frequência e sentido dos eventos;
- duração total da partida e vontade de continuar.

**Atenção às dependências temporais:** alterar o calendário pode mudar o significado de regras expressas em dias. Antes de qualquer implementação, auditar todos os gatilhos temporais e suas relações com estações, idade, ofícios, economia, eventos, cooldowns e progressão. A documentação econômica atual, por exemplo, contém marcos nos dias 17, 28, 31, 36 e 45. Eles não devem ser convertidos mecanicamente sem avaliar o ritmo e as dependências de cada sistema.

A alternativa mais longa não é melhor por oferecer mais tempo. Só é melhor se esse tempo produzir decisões, relações, histórias e desenvolvimento — não espera repetitiva.

## 5. Protocolo de testes

### 5.1 Condições controladas

Para comparar calendários:

- usar a mesma versão do jogo e o mesmo cenário inicial;
- manter população, mapa, recursos e regras iniciais equivalentes;
- repetir cada cenário mais de uma vez;
- registrar diferenças de execução e ocorrências aleatórias;
- separar resultados de simulação automática dos resultados de partidas conduzidas por jogadores.

Não comparar partidas com condições iniciais diferentes como se fossem equivalentes.

### 5.2 Momentos de observação

Avaliar pelo menos:

- **Abertura:** o jogador entende as necessidades, identifica prioridades e encontra decisões iniciais com consequências?
- **Assentamento em desenvolvimento:** surgem novas necessidades, oportunidades e razões para construir, produzir ou reorganizar o trabalho?
- **Ciclo sazonal completo:** o jogador antecipa mudanças, prepara a comunidade e percebe efeitos das decisões anteriores?
- **Continuidade:** depois de estabilizar a sobrevivência, há objetivos de desenvolvimento e proteção que não sejam apenas acumular recursos?

Não fixar dias universais para essas etapas: a duração delas é justamente uma das variáveis a testar.

### 5.3 Registro mínimo por período

Registrar, sempre que disponível:

- dia, estação, hora e velocidade do jogo;
- população e mudanças relevantes;
- estoque e capacidade por recurso;
- produção, consumo, perdas e reservas;
- distribuição do trabalho e tempo ocioso;
- construções iniciadas e concluídas;
- necessidades, objetivos, eventos e seus motivos;
- decisões do jogador e consequências observadas;
- períodos sem decisão significativa.

Além dos dados, anotar exemplos concretos de decisões: o que o jogador sabia, quais alternativas tinha, o que escolheu e o que mudou depois.

## 6. Perguntas de validação

- O jogador tem decisões relevantes durante toda a estação?
- Estoques cheios ainda permitem decisões interessantes?
- As construções resolvem problemas reais ou abrem possibilidades compreensíveis?
- O jogador consegue antecipar necessidades futuras?
- A mudança de estação altera efetivamente o contexto ou a estratégia?
- As prioridades mudam por causas observáveis?
- O tempo adicional gera desenvolvimento e histórias ou apenas espera?
- O jogador entende por que faltou ou sobrou um recurso?
- A comunidade continua interessante depois de superar a ameaça imediata?

## 7. Critérios de aprovação

Uma mudança de ritmo ou balanceamento só deve ser considerada bem-sucedida quando:

1. melhora a experiência observada em partidas reais;
2. apresenta resultados consistentes em mais de uma execução;
3. não cria desequilíbrios graves em outros recursos ou sistemas;
4. mantém explicáveis as causas das necessidades, faltas e excedentes;
5. preserva determinismo e compatibilidade de save/load;
6. passa nos testes automatizados e de apresentação afetados;
7. mantém paridade funcional entre 2D e 3D;
8. registra hipótese, alteração, condições de teste e resultados.

Um resultado numérico melhor não basta se a experiência jogável piorar.

## 8. Ordem de trabalho

1. Medir a progressão atual e identificar períodos sem decisões significativas.
2. Investigar produção, consumo, armazenamento, trabalho e reservas.
3. Identificar construções sem propósito ou consequência perceptível.
4. Formular hipóteses pequenas e testáveis para necessidades e oportunidades.
5. Corrigir desequilíbrios comprovados e repetir as medições.
6. Só então comparar os calendários de 12, 24 e 48 dias por ano.
7. Auditar todos os gatilhos temporais antes de implementar qualquer mudança de calendário.
8. Validar em partidas reais e registrar os resultados antes de aprovar a mudança.

## Relação com outras documentações

- `docs/ROADMAP.md`: marcos e progressão do desenvolvimento.
- `docs/ECONOMY.md`: produção, consumo, estoques, ofícios, comércio e marcos econômicos.
- `docs/DECISIONS.md`: histórico das decisões aprovadas.
- `docs/LIFE_CYCLE_AND_FAMILIES.md`: idade, famílias e ciclo de vida.

Esta especificação complementa esses documentos. Em caso de conflito com uma decisão já aprovada, não a substitui silenciosamente: registrar a divergência e submetê-la à avaliação antes de alterar regras existentes.
