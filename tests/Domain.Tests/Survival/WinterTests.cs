using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Dificuldade equilibrada: quem se prepara passa bem; quem não se prepara sente, mas se recupera.</summary>
public class WinterTests
{
    private const int WinterStart = 10;
    private const int SpringStart = 13;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void A_group_with_coats_and_firewood_is_never_in_danger(int seed)
    {
        var colony = PlayUntilWinter(seed, hasFirewood: true, hasCoats: true);

        Assert.All(colony.People, p => Assert.True(colony.HasCoat(p)));
        var coldest = LowestUntil(colony, SpringStart, p => p.GetNeed(NeedKind.Shelter).Value);
        // Quem trabalha na neve volta para se aquecer ao passar de WarmUpBelow, então pode ficar um pouco abaixo.
        Assert.True(coldest > TestGame.Rules.Rain.WarmUpBelow / 2, $"Alguém esfriou até {coldest}.");
        Assert.All(colony.People, p => Assert.Equal(GameRules.Full, p.Health));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void A_group_without_coats_or_firewood_is_hurt_but_recovers(int seed)
    {
        var colony = PlayUntilWinter(seed, hasFirewood: false, hasCoats: false);

        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.NotReadyForWinter && a.Resource == ResourceKind.Wood);
        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.NotReadyForWinter && a.Resource == ResourceKind.Hide);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.WinterNear);

        var health = LowestUntil(colony, SpringStart, p => p.Health);
        Assert.InRange(health, GameRules.Full / 3, GameRules.Full - 200);
        // As frutas voltam aos poucos em setembro: quem passou fome leva até cinco dias para se recuperar.
        colony.RunUntilTime(SpringStart + 5, 12);
        Assert.All(colony.People, p => Assert.True(p.IsAlive && p.Health == GameRules.Full));
    }

    [Fact]
    public void Embers_slow_the_cold_inside_the_tents()
    {
        // A mesma noite, com o grupo nas barracas: em uma das partidas a lenha some.
        var night = PlayUntilWinter(1, hasFirewood: true, hasCoats: false);
        night.RunUntilTime(WinterStart, 23);
        var snapshot = night.ToSnapshot();
        var dark = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, snapshot with
        {
            FireFuel = 0,
            Stock = new Dictionary<ResourceKind, int>(snapshot.Stock) { [ResourceKind.Wood] = 0 },
        });
        Assert.True(night.IsFireLit);
        Assert.False(dark.IsFireLit);

        var before = night.Founder.GetNeed(NeedKind.Shelter).Value;
        night.RunMinutes(60);
        dark.RunMinutes(60);
        var rule = TestGame.Rules.Seasons[Season.Winter];
        Assert.Equal(before - (60 * rule.TentColdWithFirePerMinute), night.Founder.GetNeed(NeedKind.Shelter).Value);
        Assert.Equal(before - (60 * rule.TentColdPerMinute), dark.Founder.GetNeed(NeedKind.Shelter).Value);
    }

    [Fact]
    public void Winter_nights_burn_twice_the_firewood()
    {
        var colony = PlayUntilWinter(1, hasFirewood: true, hasCoats: false);
        var autumn = colony.FirewoodPerNight;
        Assert.Equal(2 * autumn * colony.Rules.DaysPerSeason, colony.WinterWoodTarget);

        colony.RunUntilTime(WinterStart, 1);
        Assert.Equal(2 * autumn, colony.FirewoodPerNight);
    }

    private static int LowestUntil(Colony colony, int day, Func<Person, int> value)
    {
        var lowest = int.MaxValue;
        while (colony.Time.Day < day)
        {
            Decide(colony);
            colony.Tick();
            lowest = Math.Min(lowest, colony.People.Min(value));
        }

        return lowest;
    }

    private static void Decide(Colony colony)
    {
        if (colony.PendingDilemma is { } dilemma)
        {
            colony.Decide(dilemma == DilemmaKind.WinterFood ? DilemmaChoice.EatWell : DilemmaChoice.Refuse);
        }
    }

    /// <summary>Joga até a última hora do outono, com ou sem os preparativos.</summary>
    internal static Colony PlayUntilWinter(int seed, bool hasFirewood, bool hasCoats)
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, seed);
        colony.Assign(2, Assignment.Water);
        while (colony.Founder.IsAlive && colony.Time is not { Day: WinterStart - 1, Hour: 23, Minute: 0 })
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

            if (colony.Time.Minute != 0)
            {
                continue;
            }

            // Sem preparo, ninguém corta madeira para o grupo depois que o armazém fica pronto.
            if (!hasFirewood && colony.Buildings.Any(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }))
            {
                colony.Assign(4, Assignment.Food);

                // Nem quem lidera, que sem ordem buscaria a lenha que falta.
                if (colony.Founder is { Order: null, IsStaying: false })
                {
                    colony.StayWithFounder();
                }
            }

            if (hasCoats && colony.IsCraftingKnown && !colony.IsNight)
            {
                MakeCoats(colony);
            }
        }

        return colony;
    }

    /// <summary>O fundador junta pedra, faz a lança e costura; um morador caça.</summary>
    private static void MakeCoats(Colony colony)
    {
        if (colony.Stock[ResourceKind.Stone] < 8)
        {
            colony.GatherWithFounder(colony.Nodes.First(n => n.Kind == NodeKind.Boulder && n.Amount > 0).Id);
        }

        if (colony.CraftJobs.Count == 0 && (colony.Tools.Any(t => t.Kind == ToolKind.Spear) || colony.Craft(ToolKind.Spear) != CommandResult.Ok))
        {
            colony.Craft(ToolKind.Coat);
        }

        if (colony.CraftJobs.Count > 0)
        {
            colony.CraftWithFounder();
        }

        if (colony.Tools.Any(t => t.Kind == ToolKind.Spear))
        {
            colony.Assign(3, Assignment.Hunt);
        }
    }
}
