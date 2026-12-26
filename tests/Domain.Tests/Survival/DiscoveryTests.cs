using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class DiscoveryTests
{
    private const int Day = GameTime.MinutesPerDay;

    [Fact]
    public void Welcomed_castaways_bring_the_paper_to_the_fire()
    {
        var colony = AtTheDoor();
        colony.Decide(DilemmaChoice.Welcome);
        Assert.Empty(colony.Discoveries);
        colony.RunUntil(() => colony.Known(DiscoveryKind.Paper) is not null, Day);
        var paper = colony.Known(DiscoveryKind.Paper)!;
        Assert.Contains(colony.FindPerson(paper.PersonId!.Value)!.Name, TestGame.Scenario.Castaways.Select(c => c.Name));
        Assert.InRange(paper.Place.DistanceTo(colony.Camp), 1, 4);
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.Discovery && l.Discovery == paper);
    }

    [Fact]
    public void What_is_kept_by_the_fire_makes_room_for_a_building()
    {
        var colony = AtTheDoor();
        colony.Decide(DilemmaChoice.GiveFood);
        var place = colony.Known(DiscoveryKind.Paper)!.Place;
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Torch, place));
        var moved = colony.Known(DiscoveryKind.Paper)!.Place;
        Assert.NotEqual(place, moved);
        Assert.InRange(moved.DistanceTo(place), 1, 3);
    }

    [Fact]
    public void Castaways_who_got_food_leave_the_paper_in_return()
    {
        var colony = AtTheDoor();
        colony.Decide(DilemmaChoice.GiveFood);
        Assert.NotNull(colony.Known(DiscoveryKind.Paper));
    }

    [Fact]
    public void Turned_away_they_leave_it_on_the_sand_until_someone_goes_there()
    {
        var colony = AtTheDoor();
        colony.Decide(DilemmaChoice.Refuse);
        var paper = Assert.Single(colony.Discoveries);
        Assert.Null(paper.FoundAt);
        Assert.InRange(paper.Place.DistanceTo(TestGame.Scenario.Arrival.VisitorShore), 0, 3);
        Assert.DoesNotContain(Story.Lines(colony), l => l.Note == StoryNote.Discovery);

        colony.RunUntil(() => colony.Known(DiscoveryKind.Paper) is not null, 4 * Day);
        paper = colony.Known(DiscoveryKind.Paper)!;
        Assert.InRange(colony.FindPerson(paper.PersonId!.Value)!.Position.DistanceTo(paper.Place), 0, 1);
    }

    [Fact]
    public void Breaking_the_wreck_frees_the_prow_and_keeps_the_old_name()
    {
        var colony = Settled(day: 14);
        colony.BreakWreck();
        colony.RunUntil(() => colony.Known(DiscoveryKind.OldName) is not null && colony.WreckRecord.GoneAt is not null, 8 * Day);
        colony.Tick();
        var name = colony.Known(DiscoveryKind.OldName)!;
        Assert.NotEqual(colony.Wreck!.Position, name.Place);
        Assert.InRange(name.Place.DistanceTo(colony.Camp), 1, 4);
    }

    [Fact]
    public void The_first_winter_wears_the_paint_of_a_wreck_left_alone()
    {
        var colony = Settled(day: 13);
        colony.RunUntil(() => colony.Known(DiscoveryKind.OldName) is not null, 5 * Day);
        Assert.Equal(colony.Wreck!.Position, colony.Known(DiscoveryKind.OldName)!.Place);

        // Desmontado depois, o casco some, mas o nome vai para junto do fogo.
        colony.BreakWreck();
        colony.RunUntil(() => colony.WreckRecord.GoneAt is not null, 8 * Day);
        colony.Tick();
        Assert.InRange(colony.Known(DiscoveryKind.OldName)!.Place.DistanceTo(colony.Camp), 1, 4);
    }

    [Fact]
    public void After_the_coldest_night_Bento_tells_what_he_kept_to_himself()
    {
        var colony = Settled(day: 14, change: s => s with { ColdNight = PastNight });
        colony.RunUntil(() => colony.Known(DiscoveryKind.Crates) is not null, 6 * Day);
        var told = colony.Known(DiscoveryKind.Crates)!;
        Assert.True(told.IsTold);
        Assert.False(told.HasObject);
        Assert.Equal("Bento", colony.FindPerson(told.PersonId!.Value)!.Name);
        Assert.NotEqual(told.PersonId, told.OtherId);
    }

    [Fact]
    public void Without_Bento_an_empty_crate_tells_his_part()
    {
        var colony = Settled(day: 14, change: s => s with
        {
            ColdNight = PastNight,
            People = [.. s.People.Select(p => p.Name == "Bento" ? p with { DeathCause = NeedKind.Shelter, DiedAt = 11 * Day, Health = 0 } : p)],
        });
        colony.RunUntil(() => colony.Known(DiscoveryKind.Crates) is not null, 6 * Day);
        var crate = colony.Known(DiscoveryKind.Crates)!;
        Assert.True(crate.HasObject);
        Assert.InRange(crate.Place.DistanceTo(colony.Wreck!.Position), 1, 4);
    }

    [Fact]
    public void Someone_working_far_from_camp_finds_the_old_board_and_the_vow_waits_for_it()
    {
        var colony = Settled(day: 14, change: s => s with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = 5 },
            Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(s.Camp) < 6 ? n with { Amount = 0 } : n)],
        });
        long? due = null;
        colony.RunUntil(() => (due ??= colony.IsVowDue ? colony.Time.TotalMinutes : null) is not null, 12 * Day);
        var board = colony.Known(DiscoveryKind.OldBoard)!;
        Assert.True(board.FoundAt < due);
        Assert.True(board.Place.DistanceTo(colony.Camp) >= TestGame.Rules.Discoveries.BoardFromCamp - 1);
    }

    [Fact]
    public void Without_the_board_the_vow_is_only_delayed()
    {
        var far = TestGame.Rules with { Discoveries = TestGame.Rules.Discoveries with { BoardFromCamp = 90 } };
        var colony = Settled(day: 14, rules: far);
        colony.RunUntil(() => colony.IsVowDue, 14 * Day);
        Assert.Null(colony.Known(DiscoveryKind.OldBoard));
    }

    [Fact]
    public void Miguel_reads_the_name_he_was_looking_for()
    {
        var colony = Settled(day: 20, change: s => s with
        {
            People = [.. s.People.Select(p => p.Name == "Clara" ? p with { Name = "Miguel" } : p)],
            Discoveries = [new Discovery(DiscoveryKind.OldBoard, 15 * Day, new GridPosition(s.Camp.X - 6, s.Camp.Y), 15 * Day, 2)],
        });
        colony.RunUntil(() => colony.Known(DiscoveryKind.Brother) is not null, 3 * Day);
        var read = colony.Known(DiscoveryKind.Brother)!;
        Assert.Equal("Miguel", colony.FindPerson(read.PersonId!.Value)!.Name);
        Assert.False(read.HasObject);
    }

    [Fact]
    public void A_day_never_brings_two_of_them_by_itself()
    {
        var colony = Settled(day: 13, change: s => s with { ColdNight = PastNight });
        colony.RunMinutes(8 * Day);
        var days = colony.Discoveries.Select(d => new GameTime(d.Minute).Day).ToList();
        Assert.True(days.Count >= 3);
        Assert.Equal(days.Count, days.Distinct().Count());
    }

    [Fact]
    public void Everything_goes_on_the_same_after_a_save()
    {
        var colony = Settled(day: 13, change: s => s with { ColdNight = PastNight });
        colony.RunMinutes(2 * Day);
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        Assert.Equal(colony.Discoveries, loaded.Discoveries);
        colony.RunMinutes(3 * Day);
        loaded.RunMinutes(3 * Day);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Theory]
    [InlineData("0.31-dia-14.json")]
    [InlineData("0.38-dia-32.json")]
    public void Old_saves_open_without_invented_discoveries(string name)
    {
        var save = new SaveFile(Path.Combine(AppContext.BaseDirectory, "OldSaves", name)).Open();
        var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, save.Game, TestGame.Scenario);
        Assert.Empty(colony.Discoveries);
        colony.RunMinutes(2 * Day);

        // Os náufragos já tinham chegado, e ninguém falou de papel nenhum.
        Assert.Null(colony.Known(DiscoveryKind.Paper));
        if (colony.Wreck is null)
        {
            Assert.Empty(colony.Discoveries);
        }
    }

    private static ColdNight PastNight => new((10 * Day) + (21 * 60), 20, 0, 20, 0) { EndedAt = (11 * Day) + (6 * 60) };

    private static Colony AtTheDoor() => CommunityTests.Start(day: 18, change: s => s with
    {
        PendingDilemma = DilemmaKind.Castaways,
        Decisions = [.. s.Decisions.Where(d => d.Dilemma != DilemmaKind.Castaways)],
    });

    /// <summary>Uma vila que acabou de virar assentamento, com estoque para parar no fim da tarde.</summary>
    private static Colony Settled(int day, Func<ColonySnapshot, ColonySnapshot>? change = null, GameRules? rules = null)
    {
        var colony = CommunityTests.Start(day, s =>
        {
            var changed = s with
            {
                Stock = Enum.GetValues<ResourceKind>().ToDictionary(k => k, _ => 60),
                Chronicle = [.. s.Chronicle!.Select(e => e.Kind == ChronicleKind.SettlementFounded ? e with { Minute = (12 * Day) + (6 * 60) } : e)],
            };
            return change?.Invoke(changed) ?? changed;
        });
        return rules is null ? colony : Colony.FromSnapshot(
            colony.Rules with { Discoveries = rules.Discoveries }, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }
}
