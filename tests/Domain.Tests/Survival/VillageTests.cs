using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A vila que passa dos primeiros moradores: gente conforme a comida, e canteiros conforme a gente.</summary>
public class VillageTests
{
    /// <summary>Acima do tamanho que as visitas e os nascimentos já aceitavam.</summary>
    private const int Many = 17;
    private const int Spring = 25;
    private const int Autumn = 31;

    [Theory]
    [InlineData(null, false)]
    [InlineData(6, false)]
    [InlineData(10, true)]
    public void Past_the_first_size_only_a_winter_with_food_to_spare_makes_room(int? low, bool hasRoom)
    {
        var colony = Village(people: Many, change: s => s with { WinterFoodLow = low });
        Assert.Equal(hasRoom, colony.HadFoodToSpare);

        // O casal dos moradores: quem lidera tem lugar para a família de qualquer jeito.
        var one = colony.People[1];
        Assert.Equal(hasRoom ? BirthObstacle.None : BirthObstacle.Crowded, colony.BirthObstacleOf(one));
        Assert.Equal(!hasRoom, colony.VisitFactorsOf(colony.People[3]).Any(f => f.Cause == VisitCause.LeanWinter));
    }

    [Fact]
    public void The_island_never_takes_more_than_its_limit()
    {
        var colony = Village(people: Many, rules: r => r with { Growth = r.Growth with { MaxPeople = Many } }, change: s => s with { WinterFoodLow = 90 });
        Assert.Contains(colony.VisitFactorsOf(colony.People[3]), f => f.Cause == VisitCause.Crowded);
        Assert.Equal(BirthObstacle.Crowded, colony.BirthObstacleOf(colony.People[1]));
    }

    [Fact]
    public void One_yes_opens_the_fields_the_village_lacks_side_by_side()
    {
        var colony = Village(people: Many, change: s => WithFields(s, 1) with { WinterFoodLow = 8 });
        Assert.Equal(9, colony.FieldsWanted);
        Assert.Equal(3, colony.FieldsInProposal);
        colony.RunUntil(() => colony.Proposal is not null, GameTime.MinutesPerDay);
        Assert.Equal((BuildingKind.Field, ProposalReason.MoreMouths), (colony.Proposal!.Building, colony.Proposal.Reason));

        var old = Assert.Single(colony.Buildings, b => b.Kind == BuildingKind.Field).Id;
        colony.Answer(ProposalAnswer.Accept);
        Assert.Equal(2, colony.FieldsToOpen);
        colony = Reload(colony);
        Assert.Equal(2, colony.FieldsToOpen);
        colony.RunUntil(() => colony.Buildings.Count(b => b is { Kind: BuildingKind.Field, IsComplete: true }) == 4, 3 * GameTime.MinutesPerDay);
        Assert.Equal(0, colony.FieldsToOpen);

        // Encostados na mesma fileira ou, em outra, com um carreiro no meio; e a porteira de cada um fica livre.
        // O canteiro que já existia pode estar em um canto sem vaga ao lado.
        var fields = colony.Buildings.Where(b => b.Kind == BuildingKind.Field).ToList();
        Assert.All(fields.Where(f => f.Id != old), f => Assert.Contains(fields, o => o != f && IsBeside(f.Position, o.Position)));
        Assert.All(fields, f => Assert.DoesNotContain(fields, o => Covers(o, colony.GateOf(f))));
        Assert.All(fields.GroupBy(f => f.Position.Y), row => Assert.InRange(row.Count(), 1, colony.Rules.Growth.FieldsPerRow));

        static bool IsBeside(GridPosition a, GridPosition b) =>
            (a.Y == b.Y && Math.Abs(a.X - b.X) == 2) || (a.X == b.X && Math.Abs(a.Y - b.Y) == 3);

        static bool Covers(Building field, GridPosition cell) =>
            cell.X - field.Position.X is 0 or 1 && cell.Y - field.Position.Y is 0 or 1;
    }

    [Fact]
    public void The_village_leaves_the_ground_around_the_fire_open()
    {
        var colony = TestGame.StartWithWood();
        var tents = colony.Buildings.Count;

        // Quem joga pode construir na praça: ela é um costume do grupo, não uma proibição.
        var beside = new GridPosition(colony.Camp.X - 1, colony.Camp.Y);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Tent, beside));
        colony.RunUntil(() => colony.Buildings.Count >= tents + 4, 12 * GameTime.MinutesPerDay);
        Assert.Equal(beside, Assert.Single(colony.Buildings, b => colony.IsOnPlaza(b.Position)).Position);
    }

    [Fact]
    public void A_good_winter_or_enough_fields_ask_for_nothing()
    {
        foreach (var colony in new[]
        {
            Village(people: Many, change: s => WithFields(s, 1) with { WinterFoodLow = 90 }),
            Village(people: Many, change: s => WithFields(s, 6) with { WinterFoodLow = 12 }),
        })
        {
            colony.RunMinutes(6 * 60);
            Assert.NotEqual(BuildingKind.Field, colony.Proposal?.Building);
        }
    }

    [Fact]
    public void Many_fields_are_one_piece_of_news()
    {
        var colony = Village(people: Many, change: s => WithFields(s, 4, CropStage.Growing));
        colony.RunUntilTime(Autumn, 7);
        var ripe = Assert.Single(colony.Events, e => e.Kind == EventKind.CropRipe);
        Assert.Equal(colony.Buildings.Where(b => b.Kind == BuildingKind.Field).Sum(b => b.Crop!.Yield), ripe.Amount);
        foreach (var hurt in colony.Events.Where(e => e.Kind == EventKind.CropHurt).GroupBy(e => e.Crop))
        {
            Assert.Single(hurt);
        }

        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.HarvestDone), 3 * GameTime.MinutesPerDay);
        Assert.All(colony.Buildings.Where(b => b.Kind == BuildingKind.Field), f => Assert.Equal(CropStage.Fallow, f.Crop!.Stage));
        Assert.Equal(ripe.Amount, colony.Events.Single(e => e.Kind == EventKind.HarvestDone).Amount);
    }

    [Fact]
    public void Fields_left_unsown_are_one_alert()
    {
        // O último dia de semear, com a lavoura em Parar.
        var colony = Village(people: Many, day: Spring + 3, change: s => WithFields(s, 3) with
        {
            Priorities = new Dictionary<Goal, PriorityLevel>(s.Priorities) { [Goal.Fields] = PriorityLevel.Stopped },
        });
        var alert = Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.FieldWaiting);
        Assert.Equal(ShortageCause.Stopped, alert.Cause);
    }

    [Fact]
    public void A_bigger_village_makes_another_tool_when_the_only_one_is_taken()
    {
        var colony = Village(people: Many);
        colony.RunUntil(() => colony.Tools.Count(t => t.Kind == ToolKind.Axe) + colony.CraftJobs.Count(j => j.Kind == ToolKind.Axe) > 1, 4 * GameTime.MinutesPerDay);
        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.Equal(2, colony.Tools.Count(t => t.Kind == ToolKind.Axe));
    }

    [Fact]
    public void Who_finds_no_seat_spends_the_free_time_at_their_own_door()
    {
        var colony = Village(people: 28);
        var seen = new HashSet<int>();
        colony.RunUntil(() =>
        {
            var atDoors = colony.People.Where(colony.IsAtOwnDoor).ToList();
            seen.UnionWith(atDoors.Select(p => p.Id));
            Assert.All(atDoors, p => Assert.True(colony.IsAtLeisure(p) && colony.BuildingAt(p.Position) is null));
            return seen.Count >= 4;
        }, 2 * GameTime.MinutesPerDay);
        Assert.InRange(seen.Count, 4, 28);
    }

    [Theory]
    [InlineData(30, 6)]
    [InlineData(9, 9)]
    public void A_village_that_saw_the_bottom_of_the_store_plants_more_and_stops_growing(int low, int fields)
    {
        // O inverno foi bom; a comida acabou depois, antes da colheita.
        var colony = Village(people: Many, change: s => WithFields(s, 1) with { WinterFoodLow = 30, YearFoodLow = low });
        Assert.Equal(fields, colony.FieldsWanted);
        Assert.Equal(low >= 10, colony.HadFoodToSpare);
        Assert.Equal(low, Reload(colony).YearFoodLow);

        // Partida de antes da 0.48: vale o que se sabe do inverno.
        var old = Village(people: Many, change: s => s with { WinterFoodLow = low });
        old.RunMinutes(120);
        Assert.Equal(low, old.YearFoodLow);
    }

    [Fact]
    public void The_same_pair_is_found_whatever_the_order_and_the_couple_first()
    {
        var bonds = new BondBook();
        bonds.Add(new Bond(1, 2, 100));
        bonds.Add(new Bond(3, 1, 200, BondKind.Friends));
        Assert.Equal(1, bonds.IndexOf(1, 3));
        Assert.Equal(200, bonds.Between(1, 3)!.Affinity);
        Assert.Null(bonds.Between(2, 3));
        Assert.Empty(bonds.Couples);

        bonds[0] = bonds[0] with { Kind = BondKind.Couple };
        Assert.Equal(bonds[0], Assert.Single(bonds.Couples));
        bonds[0] = bonds[0] with { Kind = BondKind.None };
        Assert.Empty(bonds.Couples);
    }

    /// <summary>Um assentamento com muita gente, um casal entre os moradores, uma casa para cada um e estoque farto.</summary>
    internal static Colony Village(int people, int day = Spring, Func<ColonySnapshot, ColonySnapshot>? change = null, Func<GameRules, GameRules>? rules = null)
    {
        var start = CommunityTests.Start(day, s => s with
        {
            People =
            [
                .. s.People.Select(p => p with { BirthDay = day - (30 * TestGame.Rules.Succession.DaysPerYearOfLife), AgeFromDay = null }),
                .. Enumerable.Range(0, people - s.People.Count).Select(i => s.People[1] with { Id = 100 + i, Name = $"Morador {i}", BirthDay = day - (30 * TestGame.Rules.Succession.DaysPerYearOfLife), AgeFromDay = null }),
            ],
            Bonds = [new Bond(s.People[1].Id, s.People[2].Id, 8000, BondKind.Couple)],
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 120),
            IsFieldKnown = true,
        });
        var s = start.ToSnapshot();
        var ground = start.Map.Positions().Where(c => start.Map.GetTerrain(c) == TerrainType.Grass && c.X % 2 == 0 && c.Y % 2 == 1 && start.BuildingAt(c) is null
            && start.NodeAt(c) is null && c.X < 22 && c.DistanceTo(start.Camp) > 3).OrderBy(c => c.DistanceTo(start.Camp)).ToList();
        s = s with
        {
            Buildings =
            [
                .. s.Buildings, .. Enumerable.Range(0, 4).Select(i => new BuildingSnapshot(280 + i, BuildingKind.Storehouse, ground[^(i + 1)], 9999, true, null)),
                .. s.People.Skip(4).Select((p, i) => new BuildingSnapshot(200 + i, BuildingKind.Tent, ground[i], 90, true, p.Id)),
            ],
            NextBuildingId = 300,
        };
        var quiet = start.Rules with { Visits = start.Rules.Visits with { FirstDay = 999 } };
        return Colony.FromSnapshot(rules?.Invoke(quiet) ?? quiet, start.Map, change?.Invoke(s) ?? s, TestGame.Scenario);
    }

    internal static Colony Reload(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);

    internal static ColonySnapshot WithFields(ColonySnapshot s, int count, CropStage stage = CropStage.Fallow)
    {
        var places = new List<GridPosition>();
        foreach (var c in TestGame.Map.Positions().Where(c => c.X > 22 && c.DistanceTo(s.Camp) > 3 && Footprint(c).All(IsOpen)).OrderBy(c => c.DistanceTo(s.Camp)))
        {
            if (places.TrueForAll(p => p.DistanceTo(c) >= 3))
            {
                places.Add(c);
            }
        }

        var crop = stage == CropStage.Growing ? new CropSnapshot(stage, SownDay: Spring, Vigor: 76) : new CropSnapshot(stage);
        return s with
        {
            Buildings = [.. s.Buildings, .. places.Take(count).Select((p, i) => new BuildingSnapshot(300 + i, BuildingKind.Field, p, 9999, true, TendedDay: crop.SownDay, Crop: crop))],
            NextBuildingId = 310,
            Chronicle = [.. s.Chronicle ?? [], new ChronicleEntry(900, ChronicleKind.FirstHarvest, 20 * GameTime.MinutesPerDay)],
        };

        static IEnumerable<GridPosition> Footprint(GridPosition c) => [c, new(c.X + 1, c.Y), new(c.X, c.Y + 1), new(c.X + 1, c.Y + 1)];
        bool IsOpen(GridPosition c) => TestGame.Map.Contains(c) && TestGame.Map.GetTerrain(c) == TerrainType.Grass
            && s.Nodes.All(n => n.Position != c) && s.Buildings.All(b => b.Position.DistanceTo(c) > 2);
    }
}
