using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A barraca que vira cabana e casa, e a casa de quem se casa.</summary>
public class HomeTests
{
    // Ano 4, começo da primavera: as obras não param pelo inverno.
    private const int Day = 38;
    private const int Founder = 1, Ana = 2, Bento = 3;

    [Fact]
    public void A_well_kept_tent_becomes_a_cabin_and_then_a_house_in_the_same_place()
    {
        var colony = Start(s => WithComfort(s, Bento, 3));
        var home = HomeOf(colony, Bento);
        var place = home.Position;
        Assert.Equal(CommandResult.Ok, colony.RaiseHome(home.Id));
        Assert.Equal((HomeStage.Tent, HomeStage.Cabin), (home.Stage, home.Rebuild!.Value));
        Assert.True(home.IsComplete);
        Assert.Same(home, colony.TentOf(colony.FindPerson(Bento)!));

        RunWithStock(colony, () => home.Rebuild is null);
        Assert.Equal(HomeStage.Cabin, home.Stage);
        Assert.Equal(CommandResult.Ok, colony.RaiseHome(home.Id));
        RunWithStock(colony, () => home.Rebuild is null);

        Assert.Equal((HomeStage.House, place), (home.Stage, home.Position));
        Assert.Equal(CommandResult.InvalidTarget, colony.CanRaiseHome(home.Id));
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.HomeRaised, Stage: HomeStage.Cabin });
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.HomeRaised, Stage: HomeStage.House });
        var steps = colony.RecordOf(home.Id)!.Steps!;
        Assert.Equal([HomeStage.Cabin, HomeStage.House], steps.Select(s => s.Stage));
        Assert.All(steps, s => Assert.NotEmpty(s.Builders));
    }

    [Fact]
    public void Raising_a_home_asks_for_care_and_material_not_for_a_date()
    {
        var bare = Start();
        Assert.Equal(CommandResult.NeedsCare, bare.CanRaiseHome(HomeOf(bare, Bento).Id));

        var worn = Start(s => WithHome(WithComfort(s, Bento, 3), Bento, h => h with { Condition = 20 }));
        Assert.Equal(CommandResult.NeedsCare, worn.CanRaiseHome(HomeOf(worn, Bento).Id));

        var poor = Start(s => WithComfort(s, Bento, 3) with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 3 : r.Value) });
        Assert.Equal(CommandResult.NotEnoughWood, poor.CanRaiseHome(HomeOf(poor, Bento).Id));
        Assert.Equal(CommandResult.InvalidTarget, poor.CanRaiseHome(999));
    }

    [Fact]
    public void Residents_raise_their_own_homes_but_the_founder_waits_for_the_player()
    {
        var colony = Start(s => WithComfort(WithComfort(s, Founder, 3), Bento, 3));
        RunWithStock(colony, () => HomeOf(colony, Bento).Stage == HomeStage.Cabin, 3);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.HomeStarted, Stage: HomeStage.Cabin });
        Assert.Equal(HomeStage.Tent, HomeOf(colony, Founder).Stage);
    }

    [Fact]
    public void No_home_is_started_when_works_are_stopped_or_wood_is_short()
    {
        var stopped = Start(s => WithComfort(s, Bento, 3));
        stopped.SetPriority(Goal.Works, PriorityLevel.Stopped);
        RunDays(stopped, 2);
        Assert.Equal((HomeStage.Tent, null), (HomeOf(stopped, Bento).Stage, HomeOf(stopped, Bento).Rebuild));

        var poor = Start(s => WithComfort(s, Bento, 3) with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 21 : r.Value) });
        poor.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        RunDays(poor, 1);
        Assert.DoesNotContain(poor.Events, e => e.Kind == EventKind.HomeStarted);
    }

    [Fact]
    public void Whoever_marries_keeps_the_tents_until_the_house_is_ready()
    {
        var colony = Start(WithBond(Ana, Bento));
        RunWithStock(colony, () => colony.Buildings.Any(b => b.Rebuild == HomeStage.House), 2);
        Assert.NotSame(HomeOf(colony, Ana), HomeOf(colony, Bento));

        // Na obra, um deles pode se machucar e atrasar a casa em um dia.
        RunWithStock(colony, () => colony.Buildings.Any(b => b.Stage == HomeStage.House), 5);
        var home = HomeOf(colony, Ana);
        Assert.Same(home, HomeOf(colony, Bento));
        Assert.True(home.Shelters(Ana) && home.Shelters(Bento));
        Assert.DoesNotContain(colony.Buildings, b => b != home && (b.OwnerId == Ana || b.OwnerId == Bento));
        var entry = Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.HomeRaised);
        Assert.True(entry.Involves(Ana) && entry.Involves(Bento));
    }

    [Fact]
    public void Whoever_marries_into_a_ready_house_moves_in_without_a_new_work()
    {
        var colony = Start(s => WithHome(WithBond(Ana, Bento)(s), Ana, h => h with { Stage = HomeStage.House }));
        RunDays(colony, 2);

        Assert.Same(HomeOf(colony, Ana), HomeOf(colony, Bento));
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.HomeStarted);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.HomeShared && e.Involves(Ana) && e.Involves(Bento));
    }

    [Theory]
    [InlineData(Ana, Bento)]
    [InlineData(Bento, Ana)]
    public void The_one_left_behind_keeps_the_house(int gone, int left)
    {
        var colony = Start(s => WithHome(WithBond(Ana, Bento)(s), Ana, h => h with { Stage = HomeStage.House, PartnerId = Bento }) with
        {
            People = [.. s.People.Where(p => p.Id != gone)],
            Buildings = [.. WithHome(s, Ana, h => h with { Stage = HomeStage.House, PartnerId = Bento }).Buildings.Where(b => b.OwnerId != Bento)],
            Bonds = [],
        });
        colony.RunMinutes(120);

        var home = HomeOf(colony, left);
        Assert.Equal((left, null, HomeStage.House), (home.OwnerId!.Value, home.PartnerId, home.Stage));
    }

    [Fact]
    public void Saving_in_the_middle_of_the_work_does_not_change_what_happens()
    {
        var colony = Start(WithBond(Ana, Bento));
        RunWithStock(colony, () => colony.Buildings.Any(b => b.Rebuild is not null && b.WorkDone > 0), 3);
        var copy = Reload(colony);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));

        colony.RunMinutes(GameTime.MinutesPerDay);
        copy.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));
    }

    [Fact]
    public void Each_stage_protects_more_from_cold_and_rain()
    {
        var homes = TestGame.Rules.Homes;
        Assert.True(homes.ColdPercent[HomeStage.Tent] > homes.ColdPercent[HomeStage.Cabin] && homes.ColdPercent[HomeStage.Cabin] > homes.ColdPercent[HomeStage.House]);
        Assert.True(homes.WearPercent[HomeStage.Tent] > homes.WearPercent[HomeStage.Cabin] && homes.WearPercent[HomeStage.Cabin] > homes.WearPercent[HomeStage.House]);

        // Mesma noite de inverno, mesma pessoa: só a moradia muda.
        int Warmth(HomeStage stage)
        {
            var colony = CommunityTests.Start(35, s => WithHome(s, Bento, h => h with { Stage = stage, Wood = 0 }) with
            {
                Minute = (34L * GameTime.MinutesPerDay) + (21 * 60),
                Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 0 : r.Value),
            });
            colony.RunMinutes(6 * 60);
            return colony.FindPerson(Bento)!.GetNeed(NeedKind.Shelter).Value;
        }

        Assert.True(Warmth(HomeStage.House) > Warmth(HomeStage.Tent));
    }

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot>? change = null) => CommunityTests.Start(Day, change);

    private static Building HomeOf(Colony colony, int personId) => colony.Buildings.Single(b => b.Kind == BuildingKind.Tent && b.Shelters(personId));

    /// <summary>Comida, água e material não faltam: o que se testa é a obra.</summary>
    private static void RunWithStock(Colony colony, Func<bool> until, int days = 6) => colony.RunUntil(until, days * GameTime.MinutesPerDay);

    private static void RunDays(Colony colony, int days) => colony.RunMinutes(days * GameTime.MinutesPerDay);

    private static ColonySnapshot WithComfort(ColonySnapshot s, int ownerId, int comfort) => WithHome(s, ownerId, h => h with { Comfort = comfort });

    private static ColonySnapshot WithHome(ColonySnapshot s, int ownerId, Func<BuildingSnapshot, BuildingSnapshot> change) => s with
    {
        Buildings = [.. s.Buildings.Select(b => b.OwnerId == ownerId && b.Kind == BuildingKind.Tent ? change(b) : b)],
    };

    private static Func<ColonySnapshot, ColonySnapshot> WithBond(int one, int other) =>
        s => s with { Bonds = [.. s.Bonds, new Bond(one, other, 9500, BondKind.Couple)] };

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
