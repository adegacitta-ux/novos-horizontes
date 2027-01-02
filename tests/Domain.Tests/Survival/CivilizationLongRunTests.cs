using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>
/// Uma comunidade preparada atravessa três anos de calendário, incluindo três invernos.
/// O save intermediário deve preservar exatamente o comportamento da simulação.
/// </summary>
public sealed class CivilizationLongRunTests
{
    private const int CheckpointDay = 27;
    private const int FinalDay = 45;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void A_settlement_survives_three_years_and_continues_deterministically_after_loading(int seed)
    {
        var colony = WinterTests.PlayUntilWinter(seed, hasFirewood: true, hasCoats: true);
        var winterYears = new HashSet<int>();

        AdvanceTo(colony, CheckpointDay, winterYears);
        AssertInvariants(colony);

        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(StateJson(colony), StateJson(loaded));

        while (colony.Time.Day < FinalDay)
        {
            AdvanceOne(colony, winterYears);
            AdvanceOne(loaded, null);

            if (colony.Time.Minute == 0)
            {
                AssertInvariants(colony);
                Assert.Equal(
                    StateJson(colony), StateJson(loaded));
            }
        }

        Assert.Equal(FinalDay, colony.Time.Day);
        Assert.Equal(3, winterYears.Count);
        Assert.All(colony.People, person =>
            Assert.True(person.IsAlive, $"{person.Name} morreu no dia {colony.Time.Day}: {person.DeathCause}."));
        Assert.Equal(
            StateJson(colony), StateJson(loaded));
    }

    // O livro-caixa tem janela de apresentação própria e pode ser reancorado ao carregar.
    // Ele não altera a simulação; a comparação abaixo cobre todo o restante do estado.
    private static string StateJson(Colony colony) =>
        SaveFile.Serialize(colony.ToSnapshot() with { Ledger = [] });

    private static void AdvanceTo(Colony colony, int day, HashSet<int> winterYears)
    {
        while (colony.Time.Day < day)
        {
            AdvanceOne(colony, winterYears);
        }
    }

    private static void AdvanceOne(Colony colony, HashSet<int>? winterYears)
    {
        if (colony.PendingDilemma is { } dilemma)
        {
            var choice = dilemma == DilemmaKind.WinterFood
                ? DilemmaChoice.EatWell
                : DilemmaChoice.Welcome;
            colony.Decide(choice);
        }

        colony.Tick();

        if (colony.IsSettlement && colony.Time is { Minute: 0, Day: < 20 })
        {
            Equip(colony);
        }

        if (winterYears is not null && colony.Season == Season.Winter)
        {
            winterYears.Add((colony.Time.Day - 1) / colony.Rules.DaysPerYear);
        }
    }

    private static void AssertInvariants(Colony colony)
    {
        Assert.All(colony.Stock, stock => Assert.True(stock.Value >= 0, $"{stock.Key}: {stock.Value}."));
        Assert.Equal(colony.People.Count, colony.People.Select(person => person.Id).Distinct().Count());
        Assert.Equal(colony.Buildings.Count, colony.Buildings.Select(building => building.Id).Distinct().Count());

        foreach (var person in colony.People)
        {
            Assert.InRange(person.Health, 0, GameRules.Full);
            foreach (var kind in Enum.GetValues<NeedKind>())
            {
                Assert.InRange(person.GetNeed(kind).Value, 0, GameRules.Full);
            }
        }
    }

    private static void Equip(Colony colony)
    {
        colony.Place(BuildingKind.Workbench, new(22, 19));
        foreach (var kind in new[]
        {
            ToolKind.Axe,
            ToolKind.FishingRod,
            ToolKind.Bucket,
            ToolKind.Basket,
            ToolKind.Spear,
            ToolKind.Hammer,
        })
        {
            if (colony.Tools.All(tool => tool.Kind != kind)
                && colony.CraftJobs.All(job => job.Kind != kind))
            {
                colony.Craft(kind);
            }
        }
    }
}
