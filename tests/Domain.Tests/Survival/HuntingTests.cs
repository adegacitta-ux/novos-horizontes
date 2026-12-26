using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class HuntingTests
{
    [Fact]
    public void Animals_roam_near_home_and_stay_on_land()
    {
        var colony = TestGame.Start();
        var before = colony.Animals.Select(a => a.Position).ToList();
        for (var i = 0; i < GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            Assert.All(colony.Animals, a =>
            {
                Assert.True(Pathfinder.IsWalkable(colony.Map, a.Position));
                Assert.True(a.Position.DistanceTo(a.Home) <= colony.Rules.Animals[a.Kind].Range);
                Assert.True(a.Position.DistanceTo(colony.Camp) > 1);
            });
        }

        Assert.NotEqual(before, colony.Animals.Take(before.Count).Select(a => a.Position));
    }

    [Fact]
    public void A_hunter_brings_meat_and_hides_and_spares_the_last_pair()
    {
        var colony = StartHunting();
        colony.Assign(2, Assignment.Hunt);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.AnimalCaught));
        colony.RunUntil(() => colony.Stock[ResourceKind.Hide] > 0);

        var noBirths = StartHunting(birthPercent: 0, spears: 5);
        noBirths.Assign(2, Assignment.Hunt);
        noBirths.Assign(3, Assignment.Hunt);
        for (var i = 0; i < 6 * GameTime.MinutesPerDay; i++)
        {
            noBirths.Tick();
            Assert.True(noBirths.CountOf(AnimalKind.Rabbit) >= 2 && noBirths.CountOf(AnimalKind.Boar) >= 2);
        }

        Assert.Contains(noBirths.Events, e => e.Kind == EventKind.SpeciesScarce);
    }

    [Fact]
    public void Hunting_needs_the_right_weapon_and_the_player_can_end_a_species()
    {
        var unarmed = StartHunting(spears: 0);
        Assert.Equal(CommandResult.NeedsWeapon, unarmed.HuntWithFounder(unarmed.Animals.First(a => a.Kind == AnimalKind.Boar).Id));
        Assert.Equal(CommandResult.NotAvailableYet, TestGame.Start().HuntWithFounder(1));

        var colony = StartHunting(birthPercent: 0, spears: 5, wolfDay: 30);
        var boars = colony.CountOf(AnimalKind.Boar);
        for (var i = 0; i < 12 * GameTime.MinutesPerDay && colony.CountOf(AnimalKind.Boar) > 0; i++)
        {
            if (colony.Founder.Order is null && colony.Animals.FirstOrDefault(a => a.Kind == AnimalKind.Boar) is { } boar)
            {
                // Com um casal só, o jogador precisa confirmar.
                var result = colony.HuntWithFounder(boar.Id);
                Assert.Equal(colony.CountOf(AnimalKind.Boar) <= 2, result == CommandResult.EndangersSpecies);
                if (result == CommandResult.EndangersSpecies)
                {
                    Assert.Null(colony.Founder.Order);
                    colony.HuntWithFounder(boar.Id, isSure: true);
                }
            }

            colony.Tick();
        }

        Assert.True(boars > 2);
        Assert.Equal(0, colony.CountOf(AnimalKind.Boar));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.SpeciesDoomed, Animal: AnimalKind.Boar });
    }

    [Fact]
    public void Animals_multiply_until_the_island_is_full()
    {
        var colony = StartHunting(birthPercent: 100);
        colony.StayWithFounder();
        colony.RunMinutes(8 * GameTime.MinutesPerDay);
        Assert.Equal(colony.Rules.Animals[AnimalKind.Rabbit].Capacity, colony.CountOf(AnimalKind.Rabbit));
        Assert.Equal(colony.Rules.Animals[AnimalKind.Boar].Capacity, colony.CountOf(AnimalKind.Boar));
    }

    [Fact]
    public void A_coat_goes_to_one_person_and_keeps_the_cold_away()
    {
        var colony = StartHunting(hides: 20, shelterDay: 1, wolfDay: 30, tentDay: 30);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.Coat));
        }

        colony.RunUntil(() => colony.CraftJobs.Count == 0);
        var bare = Assert.Single(colony.People, p => !colony.HasCoat(p));
        colony.RunUntilTime(1, 23);
        Assert.All(
            colony.People.Where(p => colony.HasCoat(p)),
            p => Assert.True(p.GetNeed(NeedKind.Shelter).Value > bare.GetNeed(NeedKind.Shelter).Value));
        Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.Coat));
        Assert.Equal(CommandResult.EnoughAlready, colony.Craft(ToolKind.Coat));
    }

    [Fact]
    public void The_fire_keeps_wolves_away_and_burns_wood()
    {
        var colony = StartHunting(wood: 20);
        colony.RunUntilTime(1, 20);
        colony.Tick();
        Assert.Equal(2, colony.CountOf(AnimalKind.Wolf));
        while (colony.IsNight)
        {
            Assert.True(colony.IsFireLit);
            Assert.All(
                colony.Animals.Where(a => a.Kind == AnimalKind.Wolf),
                a => Assert.True(a.Position.DistanceTo(colony.Camp) > colony.Rules.Wolves.FireRadius));
            colony.Tick();
        }

        Assert.Equal(20 - colony.FirewoodPerNight, colony.Stock[ResourceKind.Wood]);
        colony.RunMinutes(6 * 60);
        Assert.Equal(0, colony.CountOf(AnimalKind.Wolf));
    }

    [Fact]
    public void Without_fire_wolves_bite_or_are_scared_by_a_spear()
    {
        var unarmed = StartHunting(spears: 0);
        Assert.Contains(EventKind.WolvesAnnounced, KindsAfter(unarmed));
        Assert.Contains(EventKind.FireWentOut, KindsAfter(unarmed));
        Assert.Contains(EventKind.WolfBite, KindsAfter(unarmed));
        Assert.Contains(unarmed.People, p => p.Health < GameRules.Full);
        Assert.All(unarmed.People, p => Assert.True(p.IsAlive));

        Assert.Contains(EventKind.WolfScared, KindsAfter(StartHunting(spears: 1)));

        static IEnumerable<EventKind> KindsAfter(Colony colony)
        {
            if (colony.Time.Day == 1)
            {
                colony.StayWithFounder();
                colony.RunUntilTime(2, 6);
            }

            return colony.Events.Select(e => e.Kind);
        }
    }

    [Fact]
    public void Wolves_steal_food_when_everyone_is_in_a_tent()
    {
        var colony = StartHunting(wood: 20, spears: 0);
        colony.Place(BuildingKind.Tent, new(19, 20));
        colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id);
        colony.RunUntil(() => colony.People.All(p => colony.TentOf(p) is { IsComplete: true }));
        var json = colony.ToSnapshot();
        var noWood = Colony.FromSnapshot(colony.Rules, colony.Map, json with
        {
            Stock = new Dictionary<ResourceKind, int>(json.Stock) { [ResourceKind.Wood] = 0, [ResourceKind.Food] = 30 },
            People = [.. json.People.Select(p => p with { Cargo = null, Assignment = Assignment.None })],
        });
        noWood.UseBuildingWithFounder(noWood.TentOf(noWood.Founder)!.Id);
        noWood.RunUntil(() => noWood.Events.Any(e => e.Kind == EventKind.WolfStole), 2 * GameTime.MinutesPerDay);
        Assert.True(noWood.Stock[ResourceKind.Food] <= 20);
    }

    [Fact]
    public void A_hunt_with_wolves_around_survives_saving()
    {
        var colony = StartHunting(wood: 20);
        colony.Assign(2, Assignment.Hunt);
        colony.RunUntilTime(1, 22);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));

        var old = Colony.FromSnapshot(
            colony.Rules, colony.Map, colony.ToSnapshot() with { Animals = null }, TestGame.Scenario);
        Assert.Equal(TestGame.Scenario.Animals.Count, old.Animals.Count);
    }

    /// <summary>Partida em que a caça e os lobos começam no primeiro dia.</summary>
    private static Colony StartHunting(
        int wood = 0, int hides = 0, int spears = 2, int? birthPercent = null, int wolfDay = 1, int shelterDay = 4,
        int tentDay = 1)
    {
        var rules = TestGame.Rules with
        {
            CraftingDay = 1,
            CraftingHour = 6,
            HuntingDay = 1,
            Wolves = TestGame.Rules.Wolves with { FirstDay = wolfDay },
            Buildings = TestGame.Rules.Buildings.ToDictionary(
                b => b.Key, b => b.Value with { AvailableDay = b.Key == BuildingKind.Tent ? tentDay : 1 }),
            Needs = TestGame.Rules.Needs.ToDictionary(
                n => n.Key, n => n.Key == NeedKind.Shelter ? n.Value with { StartDay = shelterDay } : n.Value),
            Animals = TestGame.Rules.Animals.ToDictionary(
                a => a.Key, a => a.Value with { BirthPercent = birthPercent ?? a.Value.BirthPercent }),
        };
        return Colony.Start(rules, TestGame.Map, TestGame.Scenario with
        {
            Tools = [.. Enumerable.Repeat(new ScenarioTool(ToolKind.Spear, 30), spears)],
            Stock = new Dictionary<ResourceKind, int>
            {
                [ResourceKind.Water] = 40,
                [ResourceKind.Food] = 40,
                [ResourceKind.Wood] = wood,
                [ResourceKind.Hide] = hides,
            },
        });
    }
}
