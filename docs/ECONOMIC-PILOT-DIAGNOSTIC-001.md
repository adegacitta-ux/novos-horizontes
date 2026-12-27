# Diagnóstico do Piloto Econômico — Novos Horizontes

**Documento:** ECO-PILOT-001  
**Versão:** 1.0  
**Estado:** Diagnóstico documental preliminar concluído; rastreamento de fluxo em código e validação em execução pendentes.  
**Escopo:** Economia implementada até a linha 0.49, com foco em recursos, estoque comunitário, especialização, trocas, negócios e banco.  
**Responsável pela consolidação:** AG-01 — Direção Geral  
**Especialistas de referência:** AG-16, AG-03, AG-04 e AG-13.

## 1. Resumo executivo

A documentação indica que Novos Horizontes já possui uma economia inicial funcional em camadas, e não apenas coleta e sobrevivência. O Marco 3 está em andamento e há registro de implementação de ofícios, livro-caixa do estoque, moedas e banca de trocas, primeiros negócios, jornal e primeiro banco.

O núcleo econômico atual é deliberadamente comunitário: o estoque comum continua garantindo acesso aos recursos essenciais, enquanto as moedas permitem trocas e atividade privada sem tornar a sobrevivência básica dependente de poder de compra.

A economia, porém, ainda não corresponde à economia urbana completa descrita no GDD. Empresas, mercado e banco existem em versões simplificadas. Salários regulares, cadeias produtivas amplas, mercado com múltiplos bens e locais, impostos, orçamento público, comércio externo e indicadores macroeconômicos permanecem futuros ou parcialmente especificados.

**Conclusão preliminar:** há uma base econômica coerente para o estágio atual. A prioridade não deve ser acrescentar sistemas financeiros ou novas instituições, mas provar e tornar observável o ciclo já existente — recurso, trabalho, estoque, necessidade, troca, negócio, renda e consequência social.

## 2. Base documental e confiança

Foram consultados:
- `README.md` — visão, controles e resumo do estado jogável.
- `docs/GDD.md` — progressão macro, economia e empresas.
- `docs/ECONOMY.md` — regras econômicas, marcos implementados e medidas registradas.
- `docs/ROADMAP.md` — estado e critérios do Marco 3.
- `docs/AI_CONTEXT.md` — estado atual, distinção entre sistemas existentes e futuros, e protocolo de testes.
- `docs/ARCHITECTURE.md` — domínio, determinismo, módulos e testes.
- `docs/ECOSYSTEM_PRINCIPLES.md` — causalidade, interdependência, capacidade e observabilidade.
- `docs/SURVIVAL_TO_CITYBUILDER_TRANSITION.md` — mudança do tipo de problema econômico ao crescer.
- `docs/EQUIPMENT_AND_SHARED_INVENTORY.md` — propriedade e disponibilidade de equipamentos comunitários.
- `data/rules/survival.json` — parâmetros de sobrevivência e assentamento, incluindo recursos, metas, estações e necessidades.

**Limite da evidência:** esta etapa foi uma inspeção documental no GitHub. Os arquivos de implementação C# e os testes de domínio não foram inspecionados diretamente nesta rodada; tampouco foram executados build, testes, simulações ou jogo. Portanto, “implementado” abaixo significa que o estado é declarado como implementado na documentação oficial, não que tenha sido revalidado nesta sessão.

## 3. O que existe hoje, segundo a documentação

### 3.1 Recursos e sobrevivência
- Coleta de água, comida, madeira e pedra a partir de fontes do mapa.
- Fontes documentadas incluem água doce, arbustos de frutas, árvores, rochas, pontos de pesca e madeira do naufrágio.
- Pesca exige ferramenta; outras atividades podem ser realizadas à mão, com menor eficiência.
- Caça e criação de animais geram carne, peles e ovos, com dependências de manejo e riscos de esgotamento/fuga.
- O clima e as estações afetam oferta e necessidade: no inverno, frutas deixam de crescer, o crescimento de peixes diminui e a necessidade de lenha e proteção contra frio aumenta.
- Comida, água e abrigo têm necessidades e ciclos de consumo próprios.

### 3.2 Estoque e rastreabilidade
- O estoque comunitário registra entradas e saídas por recurso, dia e motivo.
- O painel mostra histórico em janelas de tempo e estima quando o recurso acaba com base nos dias completos recentes.
- Perdas documentadas incluem goteiras, lobos, furtos e comida sem armazenamento adequado.
- O jogador pode reservar material para uma obra; melhorias e calçamento respeitam essa reserva, enquanto necessidades urgentes continuam tendo precedência.
- Metas de estoque no assentamento são proporcionais à população e influenciam a escolha autônoma de trabalho.

### 3.3 Trabalho e especialização
- Ofícios surgem quando uma necessidade ou falta se repete; não dependem de uma escolha de profissão em menu.
- A decisão é dos moradores, influenciada por falta, experiência e condição da casa.
- A pessoa especializada prioriza o ofício, ganha prática e pode produzir melhor; o ofício pode ser transmitido a um filho conforme as regras atuais.
- Moradores continuam atendendo necessidades urgentes e podem voltar a fazer tarefas gerais quando o ofício deixa de ser necessário.
- O jogador influencia por prioridades, metas, obras e decisões, sem distribuir cada tarefa individualmente.

### 3.4 Trocas, moedas e casas
- A banca de trocas entra a partir do dia 31, após o primeiro ofício.
- As moedas iniciais são distribuídas uma vez entre moradores e caixa comum; depois, moedas mudam de mãos por operações e migração.
- Casas são unidades simplificadas de consumo e orçamento, compostas por pessoa ou casal e filhos menores.
- Adultos podem comprar uma refeição diária; casas podem comprar madeira para reparos e melhorias.
- Moradores ligados aos ofícios de comida ou madeira podem colocar cargas à venda quando as metas essenciais do grupo estão cumpridas.
- A caixa comum pode comprar recursos para o estoque quando necessário.
- O preço local reage diariamente à procura não atendida e ao excesso de oferta, limitado ao intervalo de 1 a 6 moedas.
- A documentação afirma que o estoque comum continua alimentando todos: dinheiro não é pré-requisito para acesso à sobrevivência básica.

### 3.5 Negócios
- Um morador com prática em ofício de comida ou madeira e capital suficiente pode abrir negócio.
- O negócio tem identidade, dono, oficina, caixa, trabalhadores e registros de atividade.
- A produção usa cargas de insumo e gera cargas de produto; a documentação descreve uma carga de 5 preparada no cepo rendendo 7.
- Negócios podem contratar até três pessoas, com limites de quantidade por população e intervalo mínimo entre aberturas.
- Pagamento ocorre por carga entregue, em acerto diário, relacionado ao preço; o caixa paga primeiro e o proprietário cobre eventual falta.
- Negócios reagem ao preço e podem reduzir pagamento, dispensar trabalhadores ou parar.
- Se faltam água, comida ou lenha para o grupo, o negócio interrompe a operação.
- Negócios podem fechar por falta de trabalho, saída/morte do proprietário sem sucessor ou desmontagem da oficina.

### 3.6 Banco
- O primeiro banco pode surgir a partir do dia 45, após existir pelo menos um negócio.
- A casa que abre o banco coloca capital no cofre; o banco recebe depósitos e concede empréstimos pequenos.
- Depósitos, limites de reserva, empréstimos, juros, prestações, inadimplência e encerramento estão definidos em regras documentadas.
- A documentação afirma que nenhuma operação cria ou destrói moedas: o total de moedas emitidas é conservado.
- Há uma medida registrada em simulações de 90 dias com vila de 16 pessoas: o banco abriu entre os dias 45 e 54; em quatro partidas comparadas, houve apenas um empréstimo pago e três recusas. Em outra partida, três moradores abriram negócios que antes não conseguiam.

## 4. Mapa do ciclo econômico atual

O ciclo que a documentação permite reconstruir é:

1. **Necessidade:** moradores consomem água, comida, abrigo e outros recursos; a estação altera disponibilidade e pressão.
2. **Sinal de falta:** metas de estoque e necessidades não atendidas aumentam a prioridade de determinadas atividades.
3. **Trabalho:** moradores escolhem tarefas considerando falta, prioridade, aptidão, distância e mãos disponíveis.
4. **Coleta/produção:** recursos entram no estoque comum; especialização pode elevar rendimento.
5. **Distribuição/consumo:** recursos são consumidos por moradores e usados em fogueira, manutenção, ferramentas e obras.
6. **Reserva:** parte do estoque pode ser protegida para uma obra, sem bloquear necessidades urgentes.
7. **Troca:** quando há excedente em relação às metas essenciais, cargas podem ser vendidas; casas compram bens e refeições.
8. **Preço:** procura não atendida e excesso de oferta alteram o preço local dentro de limites estreitos.
9. **Negócio:** uma casa pode investir, abrir oficina, contratar e vender; o negócio pode parar se o grupo entrar em escassez.
10. **Crédito:** o banco mobiliza parte do dinheiro guardado e empresta sob regras simples.
11. **Efeito social:** humor, confiança, especialização, desigualdade percebida, relações e decisões dos moradores são afetados.

O ciclo tem uma característica importante: **a economia privada ainda está subordinada à resiliência comunitária**. Isso é coerente com a etapa de assentamento e com a diretriz de que preço não deve retirar o acesso ao essencial.

## 5. Pontos fortes

1. **Progressão orgânica:** especialização e negócios nascem de faltas recorrentes e oportunidades, em vez de aparecerem como menus sem causa.
2. **Causalidade legível:** o estoque registra entradas e saídas por motivo; negócios mostram motivos de parada; o banco deve explicar aprovações e recusas.
3. **Proteção da sobrevivência:** a economia monetária não substitui o estoque comunitário para necessidades essenciais.
4. **Conservação monetária:** há regra explícita para impedir criação ou desaparecimento acidental de moedas.
5. **Autonomia gradual:** moradores, casas, negócios e banco começam a tomar decisões próprias, enquanto o jogador influencia prioridades e condições.
6. **Conexão com o ambiente:** sazonalidade, pesca, mata, caça e inverno afetam os recursos e as decisões econômicas.
7. **Continuidade social:** ofícios, negócios, propriedade e sucessão já têm alguma ligação com famílias, memória e legado.

## 6. Lacunas e riscos a investigar

Os pontos abaixo são hipóteses de auditoria e não bugs confirmados.

### ECO-R01 — Visão consolidada de fluxos
O livro-caixa documentado cobre o estoque comum por recurso, dia e motivo. A proposta de rastrear o que foi produzido, reservado, transportado, entregue e consumido por lugar e cadeia ainda aparece como evolução futura. Sem essa visão, pode ser difícil explicar gargalos que atravessam estoque, casa e negócio.

**Risco:** o jogador vê que um recurso diminuiu, mas não consegue identificar o encadeamento completo da causa.

### ECO-R02 — Formação de preços simplificada
A regra atual descrita usa um único preço local, ajustado em uma unidade por dia por procura não atendida ou excesso de oferta, com piso e teto.

**Risco:** a regra pode ser compreensível no começo, mas não representa ainda diferenças entre qualidade, localização, custos, concorrência, capacidade ou contratos. Não se deve ampliar a complexidade antes de testar se o modelo atual produz sinais claros e decisões interessantes.

### ECO-R03 — Trabalho e remuneração por carga
O pagamento documentado ocorre por carga entregue, não como salário periódico detalhado por contrato e jornada.

**Risco:** pode não representar adequadamente produtividade, tempo de trabalho, estabilidade de renda, negociação e diferenças de qualificação quando houver mais atividades e empresas.

### ECO-R04 — Cadeias produtivas ainda estreitas
A documentação atual concentra os primeiros negócios em comida e madeira. Agricultura e outros ramos entram gradualmente; cadeias complexas e comércio externo são futuros.

**Risco:** ampliar empresas antes de validar insumos, capacidade, logística, armazenamento e procura pode produzir uma economia de fachadas, sem dependências materiais suficientes.

### ECO-R05 — Banco com pouca atividade observada
A amostra documentada de 90 dias registra baixa quantidade de empréstimos e recusas. Isso não demonstra falha: pode ser comportamento correto para uma vila pequena e capital escasso.

**Risco:** não há evidência suficiente para concluir se o crédito está bem calibrado em escalas maiores ou se as regras geram investimento produtivo, concentração ou fragilidade.

### ECO-R06 — Crescimento populacional e capacidade
O crescimento da população aumenta necessidades, trabalho e demanda; a documentação registra limites e crescimento até 40 moradores na linha atual.

**Risco:** metas proporcionais, capacidade de coleta, capacidade de armazenamento e tempo de deslocamento podem deixar de acompanhar-se de modo equilibrado conforme a população cresce.

### ECO-R07 — Reserva e prioridades em conflito
Há reserva de materiais para obras e precedência para necessidades urgentes.

**Risco:** é necessário verificar casos em que reserva, reparo, ferramenta, construção e sobrevivência disputam o mesmo recurso, para garantir que a interface explique qual regra prevaleceu.

### ECO-R08 — Dependência de indivíduos-chave
A especialização aumenta produtividade, mas a própria direção do projeto reconhece o risco de uma atividade essencial depender de uma só pessoa.

**Risco:** doença, morte, saída ou mudança de ofício podem interromper uma cadeia sem substituto. Ensino e redundância de competências precisam ser avaliados antes de uma economia maior.

## 7. O que ainda é futuro

Não tratar como implementados, com base no estado documental consultado:
- agricultura e cadeias produtivas amplas, além do que já foi entregue na primeira lavoura;
- salários e contratos de trabalho completos;
- impostos, orçamento público e serviços financiados por tributos;
- bancos públicos e regulação financeira;
- pagamentos digitais;
- comércio externo, rotas, tarifas e contratos entre cidades;
- mercado financeiro, seguros, investimentos e crises bancárias complexas;
- indicadores macroeconômicos completos, como desemprego, balança comercial e concentração econômica em escala urbana.

O GDD descreve esses elementos como direção de evolução. O roadmap mantém a expansão por marcos e exige validar o ciclo atual antes de ampliar o sistema.

## 8. Próximo recorte recomendado: rastrear madeira

Recomenda-se usar **madeira** como primeiro recurso do rastreamento aprofundado, por atravessar vários sistemas já documentados:
- coleta em árvores e naufrágio;
- armazenamento e metas por pessoa;
- reserva para obras;
- fogueira e consumo noturno;
- reparos e melhorias de moradia;
- ferramentas e construções;
- venda por casas e operação de negócios;
- escassez sazonal indireta e preparação para o inverno.

O rastreamento deverá identificar, com base no código e nos testes:
1. cada ponto de entrada e saída de madeira;
2. quem pode consumir e em que prioridade;
3. como a reserva é contabilizada;
4. como o consumo da fogueira, obras, casas e negócios aparece no livro-caixa;
5. como o preço e a venda reagem a excedente e escassez;
6. que informações a interface apresenta ao jogador;
7. quais invariantes são cobertos por testes.

A escolha é diagnóstica, não uma decisão de mudar a importância da madeira nem de alterar regras.

## 9. Plano de validação técnica subsequente

Antes de propor qualquer implementação:
- localizar e inspecionar os arquivos C# responsáveis por coleta, estoque, mercado, negócios e banco;
- localizar testes correspondentes e mapear as invariantes já cobertas;
- executar apenas compilação e testes direcionados, conforme `docs/AI_CONTEXT.md`, quando o ambiente de execução estiver disponível;
- montar cenários determinísticos de escassez, excedente, reserva de obra, interrupção de negócio e crédito;
- conferir conservação de recursos e moedas, consistência de save/load e mensagens de causa;
- registrar limitações do ambiente e resultados efetivamente observados.

Não alterar código, parâmetros, saves ou regras econômicas sem uma proposta separada e aprovação humana.

## 10. Parecer consolidado

**AG-16 — Economia:** a base já contém mecanismos de escassez, especialização, troca, negócios e crédito; recomenda aprofundar rastreabilidade de fluxos antes de introduzir novos instrumentos financeiros.

**AG-04 — Regras de jogo:** a documentação descreve regras e parâmetros concretos, mas o rastreamento de madeira deve conferir prioridades, reservas e saídas concorrentes em código e testes.

**AG-13 — Simulação:** a arquitetura declara simulação determinística por ticks fixos e regras de domínio testáveis. A validação desta rodada não confirmou a implementação diretamente; a próxima etapa deve verificar invariantes, ordem de atualização e cenários de escala.

**AG-03 — Experiência:** a economia precisa continuar legível e mudar o problema do jogador gradualmente. O jogador deve passar de coletar e guardar para compreender gargalos e orientar prioridades, sem virar operador de planilhas ou gestor de cada transação.

**AG-01 — Direção Geral:** a base documental é promissora e suficientemente concreta para avançar a uma inspeção técnica focada. Não há fundamento nesta etapa para recomendar refatoração, novo mercado, novos recursos ou mudanças de balanceamento.

### Decisão de etapa

**Diagnóstico documental preliminar concluído.**  
**Próxima atividade:** rastreamento técnico de madeira em código e testes.  
**Alterações de código/regras:** nenhuma.  
**Validação operacional:** pendente.

---

**Fonte de verdade:** documentos oficiais do repositório Novos Horizontes.  
**Autoridade para mudanças estratégicas e econômicas estruturais:** responsável humano pelo projeto.
