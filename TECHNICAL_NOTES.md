# Notas técnicas — auditoria decision-trace-60d (evidência congelada)

Branch: `diagnostics/decision-trace-60d`. Frente congelada como evidência fechada em 26 dez 2026, por decisão de Ronan. Reabrir somente com incremento cirúrgico autorizado para auditar os `Unknown` ou o motivo do retorno falso de `ExecuteEnded`. Este trace é prova causal descartável: não entra em save, log normal nem PR de feature.

## O que foi construído

Três coletores passivos de eventos de decisão, sem alterar comportamento da simulação:

- **Elegibilidade** — registrado depois que `ChooseWork` já decidiu, sem recalcular nada.
- **Consumo** — em `Person.SetOrder`, o progresso que a troca de ordem zera.
- **Overwrite** — captura de `GatherProgress`/`StoringMinutes` antes do `SetOrder(null)`, correlacionado por `CorrelationId` de escopo, restaurado no `finally` sem vazamento entre iterações.

Sinks desligados por padrão (no-op). `PlanSupply` fora dos sinks, sem call site confirmado. Nenhum `if` novo em caminho de produção; diff em save/serialização vazio.

Validação: build limpo, suíte completa **401/401** verde com `DOTNET_SYSTEM_NET_DISABLEIPV6=1` (o testhost travava conectando no proxy IPv6 desta VM), e **paridade de 60 dias idêntica** com sinks desligados e ligados sobre a mesma seed — snapshot final byte a byte igual. O hook não muda a simulação; o log pode ser lido.

Commits: `40f1d0a` coletores e harness de paridade, `17d2e44` normalização, `2dd1e42` campo de origem/emissor no sink de `SetOrder`.

## Desmonte em camadas do número bruto

A corrida de 60 dias (seed 1, roteiro de jogador razoável) começou com um "escândalo" de **15.230 minutos** de progresso zerado. A normalização desmontou o número camada por camada:

1. **Dupla contagem na cascata de `ReconsiderWork`.** O hook de overwrite capturava o progresso antes do `SetOrder(null)` e o de consumo registrava o mesmo valor ao zerar. Perda única real: **13.569 minutos**; os 1.661 do overwrite são subconjunto, não parcela adicional.
2. **Concentração em `Pastime`.** 9.588 minutos (70,7% da perda única) acontecem ao sair de ordem de passatempo, que reaproveita `GatherProgress` como progresso da atividade. Os três moradores atribuídos pelo roteiro concentram 95% da perda; o fundador, 4,8%.
3. **Emissor revelou conclusão natural disfarçada de reset.** Quebra de Pastime por origem: `ExecuteEnded` **81,6%** (`Execute` retornando falso, o que em passatempo inclui conclusão natural — progresso atinge o limiar, atividade termina, contador limpa), `Night` 11,9% (interrupção legítima), `ReconsiderWork` 6,5%. A origem foi renomeada de `ExecuteFailure` para `ExecuteEnded` para não embutir viés de bug no rótulo do coletor.

Hipóteses derrubadas: **transporte descartado** — `StoringMinutes` é 0,3% da perda, sem gargalo de depósito/rota nesta janela. **Laço de reavaliação não é o vilão principal** — só 12,2% dos minutos estão correlacionados a `ReconsiderWork`.

Denominador: **236 morador-dias** = 59 meias-noites amostradas × 4 moradores. A corrida começa no dia 1 às 08:00 e termina ao cruzar a meia-noite do dia 61 sem amostrá-la; os 4 morador-dias faltantes contra 240 são o dia 1 parcial. Normalizado: 57,5 minutos zerados por morador-dia, 0,38% dos ticks com reset, 37,5 minutos perdidos por unidade que entrou no estoque (denominador do ledger; contagem de entregas não é derivável do trace).

## Ceticismo residual registrado

- `ExecuteEnded` não é 100% conclusão provada: o motivo do retorno falso não foi capturado. Pode esconder interrupção legítima, invalidação ou edge case raro dentro dos 81,6%.
- `Unknown` é **14,5%** do consumo total (78 resets, 1.972 minutos): dezenas de `SetOrder` fora de `Decide`/`ReconsiderWork` não foram instrumentados, declarado como ponto cego em vez de adivinhado. É o único resíduo que pode conter emissor com impacto real.
- Restam 29,3% da perda fora de Pastime, e a conversão de minutos de progresso em tempo econômico real segue aberta — em passatempo, o contador pode avançar em ritmo diferente do tempo real da atividade. Sem essa conversão, não há veredito de estagnação econômica a partir deste trace.

## Estado

Frente congelada como evidência. O trace cumpriu o papel: o número bruto não era churn econômico, era dupla contagem, concentração em passatempo e majoritariamente conclusão natural. Reabertura só com autorização explícita e incremento cirúrgico — auditar os `Unknown` de 14,5% ou capturar o motivo do retorno falso — sem inflar o harness nem tocar produção, save ou log normal.
