# Matriz de validação integrada — fluxo da madeira

**ID:** ECO-VAL-001  
**Versão:** 1.0  
**Estado:** Preparada — aguardando execução  
**Responsável pela coordenação:** AG-01  
**Escopo:** validação integrada da madeira entre floresta, coleta, estoque comunitário, reserva de obra, moradia, mercado e negócio.  
**Base:** `docs/ECONOMIC-PILOT-DIAGNOSTIC-001.md`

## 1. Objetivo

Verificar se a madeira mantém quantidade, origem e destino coerentes ao atravessar os sistemas existentes, sem duplicação, desaparecimento, consumo indevido de reservas ou confusão entre estoques de naturezas diferentes.

Esta matriz é um plano de validação. Não altera código, regras, preços, salários ou saves. Nenhum caso abaixo é declarado aprovado antes de ser executado.

## 2. Sistemas e fontes de verdade

| Camada | Fonte de verdade | Observação |
|---|---|---|
| Madeira em pé | `ResourceNode.Amount` para árvores | A floresta é um diagnóstico derivado; não é um segundo estoque. |
| Madeira em trânsito | `Person.Cargo` | Carga ainda não depositada no destino. |
| Estoque comunitário | `Colony.Stock[Wood]` e livro-caixa | Apenas alterações do estoque comum entram em `StockFlow`. |
| Reserva de obra | `SavingFor` e `ReservedOf(Wood)` | É uma proteção lógica dentro do estoque comunitário, não um depósito adicional. |
| Madeira da moradia | `Building.Wood` | Saldo local, distinto do estoque comum. |
| Madeira na banca | `MarketLot` em `ForSale` | Mercadoria disponível para compra; não integra o estoque comunitário. |
| Madeira do negócio | Carga vinculada a `BusinessId`, lote, caixa e registros do negócio | O negócio processa e vende cargas; a matéria-prima continua vindo de uma fonte. |

**Regra contra dupla contagem:** uma unidade deve ser atribuída a uma única camada física por vez. Uma reserva não deve ser somada ao estoque como se fosse madeira adicional. A madeira em venda e a madeira local da casa não devem ser contabilizadas como estoque comunitário.

## 3. Invariantes obrigatórios

- **INV-01 — Conservação local do estoque:** para cada recurso e intervalo integral observado, estoque final menos estoque inicial deve ser igual às entradas registradas menos as saídas registradas no livro-caixa.
- **INV-02 — Limite de capacidade:** o estoque comunitário nunca ultrapassa `StorageCapacity`; cargas excedentes devem seguir o comportamento já definido, sem serem contabilizadas como depositadas.
- **INV-03 — Retirada da floresta:** cada unidade efetivamente coletada de uma árvore reduz o nó correspondente e incrementa a extração da mata correspondente.
- **INV-04 — Transferência para estoque:** uma carga só gera entrada no estoque quando efetivamente depositada; coleta em andamento ou carga em trânsito não é entrada.
- **INV-05 — Separação dos estoques:** compra de madeira para uma casa aumenta `Building.Wood`, não `Colony.Stock[Wood]`; venda na banca movimenta lotes e moedas, não o estoque comunitário.
- **INV-06 — Reserva respeitada:** a reserva de madeira de uma obra aumenta a meta de coleta e impede usos discricionários de consumir a parcela protegida; a reserva não cria material.
- **INV-07 — Consumo rastreável:** construção, reparo, fogueira e outros usos do estoque comunitário devem gerar o fluxo correspondente quando retiram madeira desse estoque.
- **INV-08 — Mercado sem criação de madeira:** a venda de um lote reduz a quantidade à venda e transfere moedas; não aumenta nem reduz diretamente o estoque comunitário.
- **INV-09 — Negócio sem criação de matéria-prima:** preparação pode alterar o rendimento conforme a regra, mas a carga de entrada deve ter origem rastreável; a venda credita o negócio.
- **INV-10 — Conservação monetária:** transações entre casas, banca e negócio não criam nem destroem moedas; total distribuído deve continuar compatível com `CoinsIssued`, considerando os recipientes contabilizados pelo domínio.
- **INV-11 — Persistência:** após salvar e recarregar, estoques, cargas, lotes, reservas, estados de negócio e registros necessários mantêm coerência.
- **INV-12 — Prioridade comunitária:** não deve ocorrer coleta para venda enquanto as metas essenciais de comida ou madeira estiverem em falta, conforme a regra vigente.
- **INV-13 — Pousio:** coleta automática não retira madeira de mata em pousio; a exceção de ordem direta do fundador deve continuar explícita e testada.
- **INV-14 — Sem inferência de perda:** diferenças entre camadas não devem ser chamadas de desaparecimento se a unidade estiver em trânsito, em lote, em moradia ou em outro destino legítimo.

## 4. Cenários de validação

| ID | Cenário | Preparação / ação | Resultado esperado | Invariantes |
|---|---|---|---|---|
| C01 | Coleta para estoque | Estoque abaixo da meta; morador coleta árvore e entrega no armazém. | Nó diminui na coleta; carga aparece em trânsito; após depósito, estoque aumenta e livro-caixa registra entrada. | INV-01, 03, 04 |
| C02 | Coleta com estoque cheio | Estoque próximo da capacidade; coleta excede o espaço disponível. | Apenas quantidade efetivamente aceita é registrada como entrada; sobra segue comportamento existente sem inflar saldo. | INV-01, 02, 04 |
| C03 | Madeira reservada para obra | Acionar `SaveFor` para obra que exige madeira; avançar simulação. | Meta de coleta considera reserva; reserva não é somada ao estoque; evento de prontidão ocorre quando os materiais necessários estão disponíveis. | INV-01, 06 |
| C04 | Reserva e consumo concorrente | Com reserva ativa, avançar consumo normal e tentar usos discricionários cobertos pela regra. | Usos protegidos não consomem a parcela reservada; consumos prioritários definidos pelo projeto continuam seguindo suas regras. | INV-06, 07 |
| C05 | Construção e demolição | Construir edifício com madeira do estoque e depois demolir. | Saída de construção e retorno por demolição aparecem nos fluxos correspondentes, conforme quantidade recuperável definida pelo domínio. | INV-01, 07 |
| C06 | Reparo com estoque comunitário | Construção danificada sem madeira local suficiente; disponibilizar madeira no estoque. | Madeira sai do estoque no fluxo de reparo e condição da construção melhora após o trabalho. | INV-01, 07 |
| C07 | Reparo com madeira local | Casa compra/recebe madeira local e executa reparo. | `Building.Wood` é consumido; não deve aparecer saída de reparo no livro-caixa comunitário para essa parcela. | INV-05, 07 |
| C08 | Venda direta de madeira | Grupo abastecido; morador coleta madeira para venda e entrega na banca. | Nó reduz; lote aparece na banca; estoque comunitário não recebe nem perde essa unidade; comprador paga vendedor/caixa aplicável. | INV-03, 05, 08 |
| C09 | Mercado sem prioridade essencial atendida | Reduzir comida ou madeira abaixo da meta e avançar simulação. | Coleta para venda não é planejada enquanto a condição de escassez essencial persistir. | INV-12 |
| C10 | Limite da banca | Preencher banca e tentar entregar carga adicional. | Capacidade não é ultrapassada; sobra segue o comportamento definido pelo código. | INV-08 |
| C11 | Madeira em negócio | Abrir negócio de madeira, coletar carga vinculada, preparar, vender e fechar o dia. | Origem da carga é identificável; preparação segue a regra; lote é creditado ao negócio; pagamentos e caixa fecham sem criação de moedas. | INV-03, 08, 09, 10 |
| C12 | Falta de vendas no negócio | Manter oficina sem venda/renda suficiente por dias relevantes. | Salários, atrasos, desligamentos e eventual fechamento seguem regras atuais; não há pagamento fictício nem saldo negativo indevido. | INV-09, 10 |
| C13 | Pousio e recuperação | Colocar mata em pousio e manter coleta automática ativa. | Coleta automática evita a mata em pousio e respeita alternativas disponíveis; extração direta do fundador é testada separadamente. | INV-03, 13 |
| C14 | Save/reload no meio do fluxo | Salvar com carga em trânsito, lote na banca e/ou madeira local; recarregar. | Cada unidade permanece no estado correto e a simulação continua sem duplicação ou perda. | INV-01, 04, 05, 08, 11 |
| C15 | Ciclo integrado completo | Combinar estoque inicial, obra reservada, reparo residencial, mercado ativo e negócio de madeira. Avançar vários dias. | Cada camada fecha seu saldo; os movimentos entre camadas são explicáveis; nenhum saldo é contado duas vezes. | INV-01 a 14 |
| C16 | Duas matas e extração desigual | Coletar em uma mata e deixar outra sem extração; fechar janela de diagnóstico. | Contadores e tendências pertencem à mata correta; diagnóstico não altera o estoque de madeira. | INV-03, 13, 14 |

## 5. Instrumentação e evidências a recolher

Para cada caso, registrar:
- commit e branch testados;
- versão do Godot/.NET e ambiente;
- snapshot inicial e final relevante;
- dia/minuto da simulação;
- quantidade de madeira em nós envolvidos;
- cargas em trânsito e respectivos usos/IDs;
- estoque comunitário inicial/final e `FlowsOf(Wood, n)`;
- reserva ativa e custo reservado;
- madeira local das moradias envolvidas;
- lotes da banca, quantidades trazidas/vendidas/restantes;
- negócio, cargas, receita, salários e caixa;
- moedas emitidas e soma dos saldos contabilizados;
- logs, asserções, resultado e passos para reproduzir falhas.

Não usar apenas a interface visual para provar conservação. Comparar estado do domínio e registros de fluxo. Capturas de tela podem complementar, mas não substituir os dados.

## 6. Critérios de aprovação

Um cenário só pode ser marcado **Aprovado** quando:
1. foi executado no commit identificado;
2. todas as asserções do cenário passaram;
3. os invariantes aplicáveis foram verificados com valores observáveis;
4. o resultado é repetível;
5. evidências foram anexadas ou referenciadas.

Estados permitidos:
- **Não executado**
- **Em execução**
- **Aprovado**
- **Reprovado**
- **Bloqueado**
- **Não aplicável** (com justificativa)

Falha em um cenário não deve ser corrigida silenciosamente durante a execução: registrar reprodução, estado observado, estado esperado e hipótese. Correções exigem fluxo próprio, revisão e regressão.

## 7. Sequência recomendada

1. Executar primeiro C01–C07 para validar coleta, estoque, reserva e usos.
2. Executar C08–C10 para validar mercado e prioridade comunitária.
3. Executar C11–C12 para validar negócio e dinheiro.
4. Executar C13–C14 para validar floresta e persistência.
5. Executar C15–C16 como integração e regressão.

C15 é o teste de integração principal. Não deve ser o primeiro, pois uma falha sem isolamento torna a causa difícil de localizar.

## 8. Responsabilidades por especialidade

- **AG-16 — Economia:** definir leitura econômica dos resultados e apontar efeitos sistêmicos; não altera parâmetros sem aprovação.
- **AG-04 — Game Design:** verificar se prioridades, custos e destinos refletem a experiência pretendida.
- **AG-13 — Simulação:** validar transições de estado, conservação e comportamento determinístico.
- **AG-11 — Arquitetura:** revisar fontes de verdade, dependências e riscos de persistência.
- **AG-14 — QA:** executar os casos, registrar evidências e reproduções.
- **AG-19 — Performance:** observar custo de execução, sobretudo no cenário de vários dias.
- **AG-15 — Auditoria:** revisar independência das evidências e critérios de aprovação.
- **AG-01 — Coordenação:** consolidar divergências e encaminhar decisões ao responsável humano.

A atribuição acima é a divisão de trabalho planejada; não significa que instâncias independentes desses agentes tenham executado ou aprovado os testes.

## 9. Limites e decisões pendentes

- A matriz não propõe criar um razão global novo.
- A matriz não autoriza alterações de código, regras, balanceamento ou formato de save.
- A matriz não define que toda madeira coletada deve passar pelo estoque comunitário: venda direta e estoque local são caminhos distintos já existentes.
- Se a execução revelar lacuna de observabilidade, primeiro avaliar instrumentação de teste e eventos derivados antes de propor estado persistido adicional.
- Qualquer mudança que altere a economia ou a experiência requer proposta e aprovação humana.

## 10. Estado inicial

| Item | Estado |
|---|---|
| Matriz e invariantes | Preparados |
| C01–C16 | Não executados |
| Build | Não executado nesta etapa |
| Testes automatizados | Não executados nesta etapa |
| Simulação integrada | Pendente |
| Alterações de código/balanceamento | Nenhuma |

**Conclusão:** ECO-VAL-001 está pronta para orientar a validação executável. Até que os casos sejam executados, não há aprovação técnica nova nem confirmação de bug.
