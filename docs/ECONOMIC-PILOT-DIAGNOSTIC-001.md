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


## 11. Rastreamento técnico da madeira — leitura do código

Arquivos centrais inspecionados:
- `src/Domain/Survival/Colony.Ledger.cs`
- `src/Domain/Survival/Colony.Market.cs`
- `src/Domain/Survival/Colony.Trades.cs`
- `src/Domain/Survival/Colony.Business.cs`
- `src/Domain/Survival/Colony.Forest.cs`
- `src/Domain/Survival/Colony.Cutting.cs`
- `src/Domain/Survival/Colony.Upkeep.cs`
- `src/Domain/Survival/Colony.Homes.cs`
- `src/Domain/Survival/Colony.Simulation.cs`
- regras em `src/Domain/Rules/MarketRule.cs`, `TradeRule.cs`, `BusinessRule.cs` e `BankRule.cs`.

### 11.1 Da árvore à carga

A madeira começa como quantidade em cada `ResourceNode` de árvore. A coleta retira uma unidade do nó quando o trabalho completa a unidade; a mata incrementa seu contador de extração. A pessoa carrega a madeira em `Cargo`.

Há caminhos diferentes:
- **Para o estoque comum:** a carga é levada ao armazém e adicionada por `AddToStock`, anotada como `StockFlow.Gathered`.
- **Para venda individual:** a carga é marcada `ForSale` e vai diretamente à banca; não passa pelo estoque comum.
- **Para negócio:** a carga recebe `BusinessId`, passa pela oficina, é preparada e ganha unidades adicionais antes de entrar na banca.
- **Para uma casa:** madeira comprada é levada até a moradia e adicionada ao campo `Building.Wood`; esse saldo não é o estoque comunitário.

### 11.2 Do estoque comunitário aos usos

O livro-caixa registra as operações que efetivamente alteram o estoque comum. Entre os usos encontrados:
- construção de edifícios e ampliação de casas;
- fogueira e consumo noturno;
- reparos de construções;
- ferramentas e fabricação/manutenção, conforme os caminhos de produção;
- alimentação do estoque por compra de mercadoria na banca;
- salvamento de mercadoria quando a banca é desmontada.

A reserva de obra é uma proteção lógica sobre o estoque, calculada por `ReservedOf`; não é um segundo depósito físico. Ela eleva a meta de madeira e impede que certos usos discricionários consumam a parte reservada. Necessidades urgentes continuam com precedência, conforme a regra documentada.

### 11.3 Da floresta à venda

A venda direta parte de uma fonte natural elegível. A seleção automática considera distância, capacidade restante da banca, quantidade disponível no nó, estado da mata e requisitos de ferramenta. O sistema só planeja coleta para venda quando as metas essenciais de comida e madeira estão atendidas.

Uma casa só mantém uma carga própria em trânsito ou na banca por vez. O sistema também desconta as cargas que já estão a caminho ao calcular espaço, para não exceder a capacidade da banca.

Ao chegar à banca, a carga vira um `MarketLot`. A venda não retira madeira do estoque comum: retira uma mercadoria da lista de lotes e transfere moedas entre comprador e vendedor/negócio. O preço muda no fechamento diário conforme procura não atendida e sobra.

### 11.4 Madeira de negócio

O negócio pode operar com madeira ou comida. A carga de madeira é coletada com o identificador do negócio, preparada na oficina e colocada à venda com o vínculo do negócio. A venda credita o caixa do negócio. No fechamento do dia, o negócio paga trabalhadores por carga entregue; se o caixa não basta, o proprietário cobre a diferença. O salário é revisto em intervalos, usando preço e volume da carga como referência. O caixa retém uma reserva para despesas e dívidas, e o excedente pode ir para a casa do proprietário.

A oficina aumenta o rendimento da carga, mas não cria madeira sem coleta: a matéria-prima continua vindo do nó natural. O negócio também cede prioridade ao abastecimento essencial do grupo e pode interromper a operação em condições de escassez.

### 11.5 Madeira comprada pela casa

A casa compra madeira para reparos e melhoria da moradia, respeitando a prioridade das refeições dos adultos e o saldo de moedas. A mercadoria vai para `Building.Wood`; o reparo consome primeiro a madeira local da casa e só recorre ao estoque comunitário quando a reserva local não cobre o custo.

Isso explica um comportamento que poderia parecer discrepância: uma reparação paga com madeira que a casa comprou não aparece como saída `StockFlow.Repairs` do estoque comum, porque o material não veio desse estoque.

## 12. Achado principal: rastreabilidade distribuída, não consolidada

A inspeção confirma que há rastreabilidade em várias partes do domínio, mas ela está distribuída entre estados e registros diferentes:

| Camada | Registro observado | O que responde |
|---|---|---|
| Floresta | Quantidade nos nós e extração/regeneração por mata | Quanto foi retirado e como a mata reage |
| Estoque comunitário | Livro-caixa por recurso, dia e motivo | O que entrou e saiu do armazém |
| Banca | Lotes à venda e movimento diário (trazido, vendido, sobra, procura perdida) | O que chegou ao mercado e o que foi comprado |
| Moradia | Madeira local em cada construção | Quanto a casa guarda para reparos/melhorias |
| Negócio | Cargas, caixa, renda e salários por dia | Quanto a oficina vendeu e como pagou |
| Dinheiro | Bolsos, caixa comum, caixa de negócios e cofre do banco | Onde as moedas estão |

**Conclusão técnica:** não encontrei evidência de um razão único que una a madeira ainda na floresta, em trânsito, no estoque comum, em lotes de mercado, em casas e em negócios. Isso não é necessariamente defeito: são estoques de naturezas distintas e o desenho atual é incremental. Mas significa que a pergunta “para onde foi toda a madeira da ilha?” ainda não é respondida por uma única consulta. O livro-caixa atual responde especificamente pelo estoque comunitário.

**ECO-R09 — Rastreabilidade transversal:** antes de ampliar cadeias produtivas, avaliar se o jogador consegue seguir a origem e o destino da madeira entre essas camadas sem duplicar contagens nem prometer uma precisão que o domínio não calcula.

## 13. Cobertura de testes encontrada — inspeção, não execução

Foram localizados testes direcionados relevantes:
- `LedgerTests.Every_change_in_the_stock_is_explained`: compara a variação do estoque com o saldo líquido das entradas e saídas registradas, por recurso, durante ticks.
- `LedgerTests.Building_and_demolishing_are_noted`: verifica saída por construção e retorno por demolição.
- `LedgerTests.Saving_for_a_work_makes_the_group_gather_more_and_tells_when_it_is_enough`: verifica aumento de meta, prontidão e evento de reserva concluída.
- `LedgerTests.What_is_saved_does_not_go_into_the_tents`: compara o efeito da reserva sobre a madeira destinada às casas.
- `MarketTests.Nobody_gathers_to_sell_while_the_group_lacks_something`: verifica que não há coleta para venda quando o grupo está em falta.
- `MarketTests.Houses_with_little_money_bring_goods_one_load_at_a_time`: verifica limite por casa e capacidade da banca.
- `MarketTests.Bought_wood_goes_home_and_pays_for_the_repair`: verifica a transferência de madeira comprada para a casa, persistência após reload e reparo.
- `MarketTests.The_common_chest_buys_when_the_stock_will_not_last_the_day`: verifica compra para o estoque comum e registro de `StockFlow.Bought`.
- `MarketTests.Goods_coins_and_orders_survive_a_save_and_false_coins_are_refused`: verifica continuidade após reload e rejeição de moedas inconsistentes.
- `ForestTests`: cobre extração por mata, pousio, redirecionamento automático, exceção de ordem direta do fundador, tendência e recuperação.
- `BusinessTests.The_same_load_yields_more_after_the_workshop`: verifica rendimento adicional após preparação na oficina.
- `BusinessTests.Sales_go_to_the_business_which_pays_for_each_load`: verifica vínculo entre carga, negócio e pagamento.
- `BusinessTests.Coins_never_appear_and_a_save_goes_on_the_same_way`: verifica conservação de moedas e continuidade após reload.
- `BankTests`: cobre depósitos, reserva de poupadores, empréstimo, pagamento, atraso, perda, sucessão e conservação monetária.

Esses nomes e asserções foram lidos no código-fonte dos testes. **Nenhum teste foi executado nesta sessão**, portanto não há resultado de aprovação/falha novo a reportar.

## 14. Parecer atualizado e recomendações

1. **Não criar um segundo inventário de madeira.** O projeto já distingue floresta, estoque comum, carga, banca e madeira local da casa. Qualquer melhoria de observabilidade deve refletir essas camadas, não duplicar estado.
2. **Manter separadas as duas perguntas:** “o que entrou/saiu do estoque comunitário?” e “qual o destino da madeira produzida na ilha?”. A primeira já tem livro-caixa e testes; a segunda exige correlação entre os registros existentes.
3. **Adicionar, se aprovado futuramente, uma visão explicativa transversal**, derivada de eventos/estados existentes: origem, destino, quantidade, agente e motivo. Avaliar custo de persistência e compatibilidade de saves antes de propor um histórico detalhado.
4. **Não mexer agora nos preços ou salários.** As regras são deliberadamente simples e já possuem testes focados. É necessário primeiro observar cenários reais de escassez e excedente.
5. **Preservar a prioridade comunitária.** A regra de não coletar para venda enquanto comida ou madeira essenciais estão abaixo das metas é uma proteção importante do estágio atual.
6. **Próximo teste de mesa/simulação:** acompanhar uma partida determinística por um ciclo com estoque inicial, uma obra reservada, uma casa precisando de reparo, banca ativa e negócio de madeira. Comparar os saldos de cada camada e confirmar que não há dupla contagem ou desaparecimento de material.

### Estado da atividade

- Leitura dos módulos de madeira/mercado/negócio/banco: **concluída documentalmente**.
- Localização e inspeção dos testes pertinentes: **concluída documentalmente**.
- Execução de testes/build: **não realizada**.
- Simulação controlada de cenário: **pendente**.
- Alterações de código ou balanceamento: **nenhuma**.

A próxima etapa deve ser uma validação executável do cenário integrado, quando houver ambiente de build/teste disponível. Até lá, o achado ECO-R09 permanece uma questão de observabilidade transversal, não um bug confirmado.
