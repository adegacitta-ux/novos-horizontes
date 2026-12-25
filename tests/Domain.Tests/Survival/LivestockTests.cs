using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Galinhas, porcos e o cuidado diário com eles.</summary>
public class LivestockTests
{
    private static readonly GridPosition PenCell = new(23, 19);

    [Fact]
    public void Loose_hens_show_up_on_their_day_and_only_then_the_henhouse_can_be_built()
    {
        var colony = SettlementTests.StartSettlement(SettlementTests.Plenty);
        Assert.False(colony.IsAvailable(BuildingKind.HenHouse));
        Assert.Equal(0, colony.CountOf(AnimalKind.Hen));

        colony = Reload(colony, s => s with { Minute = (17 * GameTime.MinutesPerDay) + 300 });
        colony.RunUntil(() => colony.IsLivestockKnown);

        Assert.Equal(18, colony.Time.Day);
        Assert.Equal(TestGame.Scenario.LooseHens.Count, colony.CountOf(AnimalKind.Hen));
        Assert.Contains(colony.Events, e => e.Kind == EventKind.HensSighted);
        Assert.True(colony.IsAvailable(BuildingKind.HenHouse));
        Assert.True(colony.IsAvailable(BuildingKind.Torch));
        Assert.False(colony.IsAvailable(BuildingKind.PigPen));
    }

    [Fact]
    public void A_pen_takes_four_cells_and_needs_ground_in_front_of_the_gate()
    {
        var colony = StartWithPen(0, isBuilt: false);
        var corner = colony.Map.Positions().First(c => colony.CanPlace(BuildingKind.HenHouse, c) == CommandResult.Ok);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.HenHouse, corner));
        var pen = colony.Buildings.Single(b => b.Kind == BuildingKind.HenHouse);

        Assert.All(new[] { (0, 0), (1, 0), (0, 1), (1, 1) }, c =>
            Assert.Equal(pen, colony.BuildingAt(new(corner.X + c.Item1, corner.Y + c.Item2))));
        Assert.Null(colony.BuildingAt(colony.GateOf(pen)));
        Assert.Equal(CommandResult.InvalidPlace, colony.CanPlace(BuildingKind.Workbench, new(corner.X + 1, corner.Y + 1)));
        Assert.Equal(CommandResult.InvalidPlace, colony.CanPlace(BuildingKind.Workbench, colony.GateOf(pen)));
        Assert.Contains(colony.Map.Positions(), c => colony.CanPlace(BuildingKind.PigPen, c) == CommandResult.NeedsGate);
    }

    [Fact]
    public void People_catch_the_loose_hens_and_lead_them_to_the_pen()
    {
        var colony = StartWithPen(0, change: s => s with
        {
            Animals = [Hen(1, new(26, 27)), Hen(2, new(27, 26))],
        });
        var pen = Pen(colony);
        colony.RunUntil(() => colony.AnimalsIn(pen).Count() == 2, 2 * GameTime.MinutesPerDay);

        Assert.All(colony.AnimalsIn(pen), a => Assert.Null(a.LeaderId));
        colony.RunMinutes(600);
        Assert.All(colony.AnimalsIn(pen), a => Assert.Equal(pen, colony.BuildingAt(a.Position)));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.AnimalPenned, PersonId: not null });
    }

    [Fact]
    public void A_boar_caught_alive_becomes_a_pig()
    {
        var colony = StartWithPen(0, BuildingKind.PigPen, change: s => s with
        {
            Animals = [.. Enumerable.Range(1, 6).Select(i => new AnimalSnapshot(i, AnimalKind.Boar, new(24 + i, 26), new(24 + i, 26)))],
        });
        Assert.Equal(CommandResult.Ok, colony.CaptureWithFounder(1));
        colony.RunUntil(() => colony.AnimalsIn(Pen(colony)).Any(), GameTime.MinutesPerDay);

        Assert.All(colony.AnimalsIn(Pen(colony)), a => Assert.Equal(AnimalKind.Pig, a.Kind));
    }

    [Fact]
    public void Tended_hens_eat_from_the_stock_lay_eggs_and_have_chicks()
    {
        var colony = StartWithPen(4);
        var pen = Pen(colony);
        var feed = colony.FeedFor(pen);
        Assert.True(feed > 0);
        colony.RunUntil(() => colony.IsTended(pen), GameTime.MinutesPerDay);
        colony.RunUntil(() => colony.RecentFoods.Contains(FoodSource.Eggs), 3 * GameTime.MinutesPerDay);
        colony.RunUntil(() => colony.Animals.Any(colony.IsYoung), 8 * GameTime.MinutesPerDay);

        Assert.Contains(colony.Events, e => e.Kind == EventKind.AnimalBorn);
        Assert.True(colony.AnimalsIn(pen).Count() <= colony.Rules.Livestock[AnimalKind.Hen].Capacity);
    }

    [Fact]
    public void Animals_nobody_tends_warn_first_and_then_run_away()
    {
        var colony = StartWithPen(3);
        colony.SetPriority(Goal.Animals, PriorityLevel.Stopped);
        colony.RunUntil(() => colony.GetAlerts().Any(a => a.Kind == AlertKind.AnimalsUntended), 2 * GameTime.MinutesPerDay);
        Assert.Equal(
            ShortageCause.Stopped, colony.GetAlerts().First(a => a.Kind == AlertKind.AnimalsUntended).Cause);
        Assert.Equal(3, colony.AnimalsIn(Pen(colony)).Count());

        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.AnimalEscaped), 5 * GameTime.MinutesPerDay);
        Assert.Equal(2, colony.AnimalsIn(Pen(colony)).Count());
        Assert.Equal(3, colony.CountOf(AnimalKind.Hen));
    }

    [Fact]
    public void A_full_pen_gives_meat_but_always_keeps_a_pair()
    {
        var colony = StartWithPen(8, change: s => s with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Food] = 30 },
        });
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.AnimalSlaughtered), 3 * GameTime.MinutesPerDay);
        for (var i = 0; i < 6 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            Assert.True(colony.AnimalsIn(Pen(colony)).Count(a => !colony.IsYoung(a)) >= 2);
        }
    }

    [Fact]
    public void Wolves_reach_only_the_pen_outside_the_light_of_the_fire()
    {
        Assert.True(HensLost(new(22, 19), fencePercent: 0) == 0);
        Assert.True(HensLost(new(30, 21), fencePercent: 0) > 0);
        Assert.True(HensLost(new(30, 21), fencePercent: 100) == 0);

        static int HensLost(GridPosition cell, int fencePercent)
        {
            var colony = StartWithPen(
                4, cell: cell, rules: r => r with { Wolves = r.Wolves with { FirstDay = 1 }, Husbandry = r.Husbandry with { FenceHoldsPercent = fencePercent } });
            colony.RunMinutes(4 * GameTime.MinutesPerDay);
            return colony.Events.Count(e => e.Kind == EventKind.WolfTookAnimal);
        }
    }

    [Fact]
    public void Demolishing_the_pen_sets_the_animals_loose()
    {
        var colony = StartWithPen(3);
        colony.Demolish(Pen(colony).Id);
        Assert.All(colony.Animals.Where(a => a.Kind == AnimalKind.Hen), a => Assert.Null(a.PenId));
        Assert.Equal(3, colony.CountOf(AnimalKind.Hen));
    }

    [Fact]
    public void People_walk_around_the_pen()
    {
        var colony = StartWithPen(2);
        for (var i = 0; i < 3 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            Assert.All(colony.People, p => Assert.False(colony.BuildingAt(p.Position)?.Kind == BuildingKind.HenHouse));
        }
    }

    [Fact]
    public void The_pen_and_its_animals_survive_saving()
    {
        var colony = StartWithPen(4);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        loaded.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(colony.ToSnapshot().Animals, loaded.ToSnapshot().Animals);
        Assert.Equal(colony.ToSnapshot().Buildings, loaded.ToSnapshot().Buildings);
        Assert.Equal(colony.Stock, loaded.Stock);
    }

    private static Building Pen(Colony colony) => colony.Buildings.Single(b => colony.SpeciesOf(b.Kind) is not null);

    private static AnimalSnapshot Hen(int id, GridPosition cell, int? penId = null) =>
        new(id, AnimalKind.Hen, cell, cell, PenId: penId, BornDay: -10);

    private static Colony Reload(Colony colony, Func<ColonySnapshot, ColonySnapshot> change, GameRules? rules = null) =>
        Colony.FromSnapshot(rules ?? colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);

    /// <summary>Assentamento com a criação já conhecida e, se pedido, um cercado pronto com galinhas dentro.</summary>
    private static Colony StartWithPen(
        int hens, BuildingKind kind = BuildingKind.HenHouse, bool isBuilt = true, GridPosition? cell = null,
        Func<ColonySnapshot, ColonySnapshot>? change = null, Func<GameRules, GameRules>? rules = null)
    {
        var colony = SettlementTests.StartSettlement(SettlementTests.Plenty.ToDictionary(s => s.Key, _ => 100));
        var corner = cell ?? PenCell;
        var game = colony.Rules with
        {
            Buildings = colony.Rules.Buildings.ToDictionary(b => b.Key, b => b.Value with { AvailableDay = 1 }),
        };
        return Reload(
            colony,
            s =>
            {
                s = s with
                {
                    IsLivestockKnown = true,
                    NextAnimalId = 50,
                    Buildings = isBuilt ? [.. s.Buildings, new BuildingSnapshot(9, kind, corner, 9999, true, TendedDay: colony.Time.Day - 1)] : s.Buildings,
                    NextBuildingId = 10,
                    Animals = [.. Enumerable.Range(1, hens).Select(i => Hen(i, corner, 9))],
                };
                return change?.Invoke(s) ?? s;
            },
            rules?.Invoke(game) ?? game);
    }
}
