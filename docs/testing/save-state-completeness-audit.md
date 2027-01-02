# Auditoria de completude do estado persistido de Colony

## Escopo e baseline

- Baseline: 2a269de240673001648d74f17ccc958e9cd4fa78 (merge do inventário permanente #271).
- Inventário reflection: 124 campos de instância de Colony; seis estáticos avaliados separadamente.
- Inspeção estática identifica caminhos de captura/restauração; não substitui teste empírico de equivalência entre simulação contínua e save/load.
- Campos de instância examinados: 10/124 (clima/inverno 4; estoque/consumo 6).

## Critérios

- **Garantia de tipo**: o tipo concreto observado impede a mutação examinada; afirmação limitada à versão/runtime testados, não contrato público mais forte.
- **Convenção**: a implementação permite mutação, mas não foi encontrada escrita no código inspecionado.
- **Estado reatribuível**: campo/propriedade pode receber outro valor durante a execução.
- **Risco de perda**: risco de estado divergente ou perdido no save/load do baseline.
- **Risco de regressão**: alto quando estruturas mutáveis permitem alteração silenciosa; médio quando a mutação é encapsulada por setter privado/código interno.

## Seis campos estáticos

| Campo | Declaração | Classificação | Evidência/limite temporal | Risco de regressão |
|---|---|---|---|---|
| BenchSides | Colony.Circle.cs:12; API IReadOnlyList<GridPosition> | Garantia de tipo observada | Probe runtime no commit c1fe7abe10014ea881a352ab7bbef27973d4fd5d: is IList<GridPosition> verdadeiro; setter lançou NotSupportedException; cast para GridPosition[] falhou. global.json fixa SDK .NET 10.0.100. O wrapper <>z__ReadOnlyArray<T> é detalhe de implementação do compilador/Roslyn, não contrato público; revalidar após upgrade de SDK/compilador. | Baixo no uso atual; revalidar após upgrade |
| Seats | Colony.Settlement.cs:21 | Convenção | private static readonly GridPosition[]: referência readonly, elementos mutáveis; scan não encontrou escrita. | Alto |
| BenchSeats | Colony.Settlement.cs:25 | Convenção | private static readonly GridPosition[]: referência readonly, elementos mutáveis; scan não encontrou escrita. | Alto |
| Bearings | Colony.Wolves.cs:30 | Convenção | private static readonly GridPosition[]: referência readonly, elementos mutáveis; scan não encontrou escrita. | Alto |
| Pastimes | Colony.Pastimes.cs:16 | Convenção | private static readonly PastimeKind[]: referência readonly, elementos mutáveis; scan não encontrou escrita. | Alto |
| Crafts | Colony.Learning.cs:16; exposto em :21 | Convenção com risco de exposição | private static readonly Goal[], mas LearnableGoals => Crafts devolve a mesma instância como IReadOnlyList<Goal>; cast para Goal[] permite alterar elemento. Não foi encontrado consumidor atual que faça essa mutação. | Alto |

Os cinco arrays classificados como convenção são dívida de proteção, não bugs confirmados. Uma alteração futura pode escrever em seus elementos sem erro de compilação. Considerar wrapper realmente read-only ou ImmutableArray<T> em PR separado; não faz parte desta auditoria.

## Grupo clima e inverno — 4/4 campos

| Campo | Tipo | Declaração/acessibilidade e mutabilidade | ToSnapshot | FromSnapshot | Classificação / risco de perda | Risco de regressão |
|---|---|---|---|---|---|---|
| Seed | int | Propriedade get-only; backing field gerado. Colony.Weather.cs:12. | Snapshot.cs:12 | Snapshot.cs:133, argumento do construtor | Persistido; sem risco identificado | Baixo |
| _snowAtHour | (long Hour, int Cover) | privado, mutável; cache. Colony.Climate.cs:22. | Não capturado | Reinicializado pelo field initializer do novo objeto | Derivado no baseline: cache refeito por seed/calendário/regras; SnowAtHour recalcula quando a hora não coincide. Premissa: continua sendo cache descartável reinicializado no construtor. Não é prova empírica de equivalência. | Médio: se passar a carregar histórico/captura própria, reclassificar |
| ColdNight backing field | ColdNight? | Propriedade com private set. Colony.ColdNight.cs:13. | Snapshot.cs:103 | Snapshot.cs:251 | Persistido; sem risco identificado | Médio |
| IsColdNightDue backing field | bool | Propriedade com private set. Colony.ColdNight.cs:16. | Snapshot.cs:104 | Snapshot.cs:252 | Persistido; sem risco identificado | Médio |

Evidências de _snowAtHour: Colony.Climate.cs:18,22,44,126,129-155; precipitação determinística em Colony.Weather.cs:75-87; seed salva em Snapshot.cs:12 e fornecida ao construtor em :133. Classificação válida no baseline acima, sob a premissa de reinicialização do cache.

## Grupo estoque e consumo — 6/6 campos

Delimitação: estado do estoque compartilhado, memória de variedade alimentar, livro-caixa dos fluxos de entrada/saída e reserva de material para obra. Não inclui mercado (_forSale, _prices, _marketDays) nem demanda de ofícios (_tradeNeed), que são subdomínios separados.

| Campo | Tipo | Declaração/acessibilidade e mutabilidade | ToSnapshot | FromSnapshot | Classificação / risco de perda | Risco de regressão |
|---|---|---|---|---|---|---|
| _stock | Dictionary<ResourceKind,int> | privado readonly; conteúdo mutável. Colony.cs:21; exposto como IReadOnlyDictionary em :54. | Cópia em Snapshot.cs:16 | Populado de snapshot.Stock em Snapshot.cs:145-148 | Persistido por cópia; sem omissão identificada | Alto: readonly não impede mutação do conteúdo |
| _foodDays | Dictionary<FoodSource,int> | privado readonly; conteúdo mutável. Colony.Upkeep.cs:10. | Cópia em Snapshot.cs:32 | Iteração/restauração em Snapshot.cs:140-143 | Persistido por cópia; sem omissão identificada | Alto |
| _ledger | Dictionary<(int Day, ResourceKind Resource, StockFlow Flow),int> | privado readonly; conteúdo mutável. Colony.Ledger.cs:11. | Projeção para LedgerEntry em Snapshot.cs:83 | Recriado por chave/valor em Snapshot.cs:260-263 | Persistido; sem omissão identificada | Alto |
| _ledgerSince | int | privado mutável. Colony.Ledger.cs:14. | Snapshot.cs:84 | Snapshot.cs:232; valor antigo zero usa colony.Time.Day | Persistido com fallback explícito de compatibilidade; sem perda identificada no caminho atual | Médio |
| _areSavingsReported | bool | privado mutável. Colony.Ledger.cs:15. | Snapshot.cs:86 | Snapshot.cs:234 | Persistido; sem omissão identificada | Médio |
| <SavingFor>k__BackingField | BuildingKind? | backing field de propriedade pública com private set. Colony.Ledger.cs:22; alterado por SaveFor em :78-84. | Snapshot.cs:85 | Snapshot.cs:233 | Persistido; sem omissão identificada | Médio |

### Comportamento observado

- AddToStock e TakeFromStock atualizam o estoque e registram o fluxo via Note: Colony.Ledger.cs:117-139.
- Perda por goteira e custo de reparos usam TakeFromStock: Colony.Upkeep.cs:61-64,142-145.
- Memória de variedade é atualizada por RememberFood: Colony.Upkeep.cs:167-172.
- _ledgerSince possui fallback de save legado para o dia atual em Snapshot.cs:232; compatibilidade intencional, não restauração literal de zero.

**Resultado:** 6/6 campos inspecionados; os seis têm caminho de captura/restauração identificável. Nenhum defeito de persistência foi confirmado nesta inspeção estática. O teste empírico original versus restaurado continua pendente.

## Progresso global

| Grupo | Campos examinados | Total conhecido |
|---|---:|---:|
| Clima/inverno | 4 | 4 |
| Estoque/consumo | 6 | 6 |
| **Total** | **10** | **124** |

Os outros 114 campos de instância permanecem pendentes. Não foram iniciadas auditorias de Person, WorldMap ou apresentação.
