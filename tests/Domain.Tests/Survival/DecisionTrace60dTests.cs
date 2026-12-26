using System.Security.Cryptography;
using System.Text;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;
using Xunit.Abstractions;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>
/// Harness da auditoria de progressão orgânica: corrida determinística de 60 dias com os coletores
/// passivos desligados e ligados. A paridade de estado final é o critério que valida os hooks;
/// os eventos só são lidos depois que ela passa.
/// </summary>
[CollectionDefinition("DecisionTrace", DisableParallelization = true)]
public sealed class DecisionTraceCollection;

[Collection("DecisionTrace")]
public class DecisionTrace60dTests(ITestOutputHelper output)
{
    private const int Seed = 1;
    private const int Days = 60;

    [Fact]
    public void Sixty_day_run_is_identical_with_sinks_off_and_on()
    {
        var off = Run60Days(sinksOn: false);
        var on = Run60Days(sinksOn: true);

        Assert.Equal(off.SnapshotJson, on.SnapshotJson);
        Assert.Equal(off.SnapshotHash, on.SnapshotHash);
        Assert.Equal(off.Stock, on.Stock);
        Assert.Equal(off.Flows, on.Flows);
        Assert.Equal(off.OrdersAndCargo, on.OrdersAndCargo);
        Assert.Equal(0, off.EventCount);
        Assert.True(on.EventCount > 0, "Sinks ligados não registraram evento nenhum em 60 dias.");
        Assert.Equal(0, DecisionTrace.CurrentCorrelationId);

        output.WriteLine($"snapshot sha256: {on.SnapshotHash}");
        output.WriteLine($"eventos: {on.EventCount} (elegibilidade {on.Eligibility}, consumo {on.Consumption}, overwrite {on.Overwrite})");
        output.WriteLine($"elegibilidade sem meta: {on.EligibilityWithoutGoal}");
        output.WriteLine($"overwrite com custo perdido: {on.OverwritesWithCost}, minutos de progresso zerados: {on.LostProgressMinutes}");
        output.WriteLine($"dias sem overwrite nem decisão nova de meta: {string.Join(",", on.QuietDays)}");
    }

    [Fact]
    public void Overwrite_and_consumption_share_correlation_without_double_counting()
    {
        var on = Run60Days(sinksOn: true);

        // Cada overwrite de ReconsiderWork e o consumo do SetOrder(null) da mesma cascata
        // dividem o CorrelationId: contar cascatas é contar correlações distintas, não eventos.
        Assert.True(on.Overwrite > 0, "Nenhum overwrite em 60 dias; cascata não exercitada.");
        Assert.True(on.CorrelatedCascades > 0, "Nenhuma cascata overwrite+consumo correlacionada.");
        Assert.True(on.CorrelatedCascades <= on.Overwrite);
        Assert.Equal(0, DecisionTrace.CurrentCorrelationId);
    }


    [Fact]
    public void Normalization_of_lost_progress_minutes()
    {
        DecisionTrace.Clear();
        DecisionTrace.Enabled = true;
        Colony colony;
        var residentDays = 0;
        var workerDays = 0;
        var dailyPopulation = new List<int>();
        try
        {
            colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, Seed);
            colony.Assign(2, Assignment.Water);
            while (colony.Time.Day < Days + 1 && !colony.IsOver)
            {
                if (colony.Time.Minute == 0 && colony.Time.Hour == 0)
                {
                    var residents = colony.People.Count(p => p.IsAlive && !p.IsVisitor);
                    residentDays += residents;
                    workerDays += colony.People.Count(p => p.IsAlive && !p.IsVisitor && colony.StageOf(p) != LifeStage.Child);
                    dailyPopulation.Add(residents);
                }
                colony.Tick();
                if (colony.Time is { Day: 1, Hour: 12, Minute: 0 }) colony.Assign(3, Assignment.Food);
                else if (colony.Time is { Day: 2, Hour: 6, Minute: 0 }) colony.Assign(4, Assignment.Wood);
                if (colony.Place(BuildingKind.Tent, new(18, 21)) == CommandResult.Ok
                    || colony.Place(BuildingKind.Storehouse, new(20, 18)) == CommandResult.Ok)
                {
                    colony.UseBuildingWithFounder(colony.Buildings[^1].Id);
                }
            }
        }
        finally { DecisionTrace.Enabled = false; }

        var events = DecisionTrace.Events.ToList();
        DecisionTrace.Clear();
        var consumption = events.Where(e => e.Kind == DecisionTraceKind.Consumption).ToList();
        var overwrites = events.Where(e => e.Kind == DecisionTraceKind.Overwrite).ToList();
        var lostGather = consumption.Sum(e => e.LostGatherProgress);
        var lostStoring = consumption.Sum(e => e.LostStoringMinutes);
        var lostUnique = lostGather + lostStoring;
        var lostOverwrite = overwrites.Sum(e => e.LostGatherProgress + e.LostStoringMinutes);
        var correlated = consumption.Where(e => e.CorrelationId != 0).ToList();
        var totalTicks = Days * GameTime.MinutesPerDay;
        var resetTicks = consumption.Select(e => e.Minute).Distinct().Count();
        var income = Enum.GetValues<ResourceKind>().SelectMany(r => colony.FlowsOf(r, Days))
            .Where(f => f.Flow is StockFlow.Gathered or StockFlow.Fished or StockFlow.Butchered or StockFlow.Eggs)
            .Sum(f => f.Amount);
        var gathered = Enum.GetValues<ResourceKind>().SelectMany(r => colony.FlowsOf(r, Days))
            .Where(f => f.Flow == StockFlow.Gathered).Sum(f => f.Amount);

        // Denominador: 4 moradores x 60 dias = 240, mas a amostra é às 00:00 e a corrida começa no
        // dia 1 às 08:00 (startHour do cenário) e termina ao cruzar a meia-noite do dia 61, sem amostrá-la.
        // São 59 meias-noites amostradas (dias 2..60) x 4 moradores = 236 morador-dias; os 4 que faltam são
        // exatamente o dia 1 parcial, que não tem 00:00 dentro da janela. Não é erro de conta.
        output.WriteLine($"populacao diaria min/max/final: {dailyPopulation.Min()}/{dailyPopulation.Max()}/{dailyPopulation[^1]} amostras {dailyPopulation.Count} (59 meias-noites x 4 = 236; dia 1 comeca 08:00 e a meia-noite do dia 61 fecha a corrida sem amostra)");
        output.WriteLine($"morador-dia (vivo nao visitante, amostra 00:00): {residentDays}; trabalhador-dia (nao crianca): {workerDays}");
        output.WriteLine($"ticks totais: {totalTicks}; ticks com reset: {resetTicks} ({100.0 * resetTicks / totalTicks:F2}%)");
        output.WriteLine($"eventos consumo: {consumption.Count}; overwrite: {overwrites.Count}; overwrite com custo: {overwrites.Count(e => e.LostGatherProgress + e.LostStoringMinutes > 0)}");
        output.WriteLine($"perda unica (consumo): gather {lostGather} + storing {lostStoring} = {lostUnique}");
        output.WriteLine($"perda atribuida (overwrite): {lostOverwrite}; soma bruta anterior: {lostUnique + lostOverwrite}");
        output.WriteLine($"correlacionado ReconsiderWork: eventos {correlated.Count}/{consumption.Count}, minutos {correlated.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)}/{lostUnique}");
        output.WriteLine($"por morador-dia: {1.0 * lostUnique / residentDays:F2} min; por trabalhador-dia: {1.0 * lostUnique / workerDays:F2} min");
        output.WriteLine($"resets por 100 unidades de entrada (gathered+fished+butchered+eggs={income}): {100.0 * consumption.Count / income:F2}; minutos perdidos por unidade: {1.0 * lostUnique / income:F2}; gathered so: {gathered}");
        foreach (var g in consumption.GroupBy(e => e.PersonId).OrderByDescending(g => g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)).Take(8))
            output.WriteLine($"top morador {g.Key}: {g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min em {g.Count()} resets (gather {g.Sum(e => e.LostGatherProgress)}, storing {g.Sum(e => e.LostStoringMinutes)})");
        foreach (var g in overwrites.GroupBy(e => ((Assignment)e.A, (Assignment)e.B)).OrderByDescending(g => g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)).Take(8))
            output.WriteLine($"transicao {g.Key.Item1}->{g.Key.Item2}: {g.Count()} overwrites, {g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min atribuidos");
        foreach (var g in consumption.GroupBy(e => e.A).OrderByDescending(g => g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)))
            output.WriteLine($"ordem anterior {g.Key}: {g.Count()} resets, {g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min");
        // Quebra dos resets de Pastime por emissor do SetOrder: separa interrupção legítima
        // (noite, aquecimento, hora da história) de troca sem motivo claro. Unknown = SetOrder fora
        // dos escopos instrumentados de Decide/ReconsiderWork, declarado em vez de adivinhado.
        // Limite: minutos de GatherProgress em Pastime não são convertidos em perda econômica —
        // a escala do progresso da atividade vs. tempo real não está provada.
        var pastime = consumption.Where(e => e.A == (int)OrderKind.Pastime).ToList();
        output.WriteLine($"pastime total: {pastime.Count} resets, {pastime.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min");
        foreach (var g in pastime.GroupBy(e => e.Origin).OrderByDescending(g => g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)))
            output.WriteLine($"pastime origem {g.Key}: {g.Count()} resets, {g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min (gather {g.Sum(e => e.LostGatherProgress)}, storing {g.Sum(e => e.LostStoringMinutes)})");
        foreach (var g in consumption.GroupBy(e => e.Origin).OrderByDescending(g => g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)))
            output.WriteLine($"consumo origem {g.Key}: {g.Count()} resets, {g.Sum(e => e.LostGatherProgress + e.LostStoringMinutes)} min");
        Assert.Equal(DecisionTraceOrigin.Unknown, DecisionTrace.CurrentOrigin);
        Assert.True(lostUnique > 0);
    }

    private sealed record RunResult(
        string SnapshotJson,
        string SnapshotHash,
        string Stock,
        string Flows,
        string OrdersAndCargo,
        int EventCount,
        int Eligibility,
        int Consumption,
        int Overwrite,
        int EligibilityWithoutGoal,
        int OverwritesWithCost,
        int LostProgressMinutes,
        int CorrelatedCascades,
        IReadOnlyList<int> QuietDays);

    private static RunResult Run60Days(bool sinksOn)
    {
        DecisionTrace.Clear();
        DecisionTrace.Enabled = sinksOn;
        try
        {
            var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, Seed);
            PlayUntilDay(colony, Days + 1);

            var json = SaveFile.Serialize(colony.ToSnapshot());
            var events = DecisionTrace.Events.ToList();
            var overwrites = events.Where(e => e.Kind == DecisionTraceKind.Overwrite).ToList();
            var consumptionCorrelations = events
                .Where(e => e.Kind == DecisionTraceKind.Consumption && e.CorrelationId != 0)
                .Select(e => e.CorrelationId)
                .ToHashSet();
            var decisionDays = events
                .Where(e => e.Kind == DecisionTraceKind.Overwrite
                    || (e.Kind == DecisionTraceKind.Eligibility && e.A >= 0))
                .Select(e => (int)(e.Minute / GameTime.MinutesPerDay) + 1)
                .ToHashSet();

            return new RunResult(
                json,
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))),
                string.Join(",", colony.Stock.OrderBy(s => s.Key).Select(s => $"{s.Key}={s.Value}")),
                string.Join(",", Enum.GetValues<ResourceKind>().SelectMany(r =>
                    colony.FlowsOf(r, Days).Select(f => $"{r}:{f.Flow}={f.Amount}"))),
                string.Join(",", colony.People.Select(p =>
                    $"{p.Id}:{p.Assignment}:{p.Order?.Kind.ToString() ?? "-"}:{p.Cargo?.Resource.ToString() ?? "-"}x{p.Cargo?.Amount ?? 0}")),
                events.Count,
                events.Count(e => e.Kind == DecisionTraceKind.Eligibility),
                events.Count(e => e.Kind == DecisionTraceKind.Consumption),
                overwrites.Count,
                events.Count(e => e.Kind == DecisionTraceKind.Eligibility && e.A < 0),
                overwrites.Count(e => e.LostGatherProgress + e.LostStoringMinutes > 0),
                events.Sum(e => e.LostGatherProgress + e.LostStoringMinutes),
                overwrites.Count(e => consumptionCorrelations.Contains(e.CorrelationId)),
                Enumerable.Range(1, Days).Where(d => !decisionDays.Contains(d)).ToList());
        }
        finally
        {
            DecisionTrace.Enabled = false;
            DecisionTrace.Clear();
        }
    }

    /// <summary>Mesmo roteiro de jogador razoável dos testes de partida inteira, estendido a 60 dias.</summary>
    private static void PlayUntilDay(Colony colony, int day)
    {
        colony.Assign(2, Assignment.Water);
        while (colony.Time.Day < day && !colony.IsOver)
        {
            colony.Tick();
            if (colony.Time is { Day: 1, Hour: 12, Minute: 0 })
            {
                colony.Assign(3, Assignment.Food);
            }
            else if (colony.Time is { Day: 2, Hour: 6, Minute: 0 })
            {
                colony.Assign(4, Assignment.Wood);
            }

            if (colony.Place(BuildingKind.Tent, new(18, 21)) == CommandResult.Ok
                || colony.Place(BuildingKind.Storehouse, new(20, 18)) == CommandResult.Ok)
            {
                colony.UseBuildingWithFounder(colony.Buildings[^1].Id);
            }
        }
    }
}
