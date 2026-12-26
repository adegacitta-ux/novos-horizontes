using System.Security.Cryptography;
using System.Text;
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
