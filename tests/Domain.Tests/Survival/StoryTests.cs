using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Capítulos, páginas do ano, a meta da etapa e o que a partida guarda do começo.</summary>
public class StoryTests
{
    private const long Day = GameTime.MinutesPerDay;

    [Fact]
    public void The_beginning_is_kept_the_place_the_first_tent_and_the_fire()
    {
        var colony = TestGame.Land();
        colony.RunUntilTime(1, 8);
        Assert.Equal(CommandResult.Ok, colony.WalkAndCamp(TestGame.Landing.Camp));
        var chosen = colony.Time.TotalMinutes;
        Assert.Equal((chosen, true), (colony.Beginnings.CampAt, colony.Beginnings.WasChosen));

        var tent = colony.Map.Positions().Where(p => colony.CanPlace(BuildingKind.Tent, p) != CommandResult.InvalidPlace)
            .OrderBy(p => p.DistanceTo(colony.Camp)).First(p => p.DistanceTo(colony.Camp) > 1);
        colony.RunUntil(() => colony.Place(BuildingKind.Tent, tent) == CommandResult.Ok, 1200);
        colony.RunUntil(() => colony.BuildingAt(tent) is { IsComplete: true }, 1200);
        colony.RunUntil(() => colony.LightFireWithFounder() == CommandResult.Ok, 1200);
        colony.RunUntil(() => colony.IsFireBuilt, 600);

        var record = Assert.Single(colony.BuildingRecords, r => r.Kind == BuildingKind.Tent && r.Place == tent);
        Assert.NotEmpty(record.Builders);
        Assert.Equal(colony.Founder.Id, colony.Beginnings.FireById);
        Assert.Equal(
            [StoryNote.Fact, StoryNote.CampChosen, StoryNote.FirstTent, StoryNote.FirstFire],
            Story.Lines(colony).Where(l => l.Note != StoryNote.Fact || l.Entry!.Kind == ChronicleKind.Arrival).Select(l => l.Note));
    }

    [Fact]
    public void An_afternoon_without_a_choice_is_told_as_it_was()
    {
        var colony = TestGame.Land();
        colony.RunUntil(() => colony.Mission == MissionStage.Camping, 2000);
        Assert.False(colony.Beginnings.WasChosen);
        Assert.Null(Story.Lines(colony).Single(l => l.Note == StoryNote.CampChosen).PersonId);
    }

    [Fact]
    public void A_dismantled_house_keeps_who_built_it_and_who_lived_there()
    {
        var colony = TestGame.StartWithWood();
        var place = Free(colony);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Tent, place));
        colony.UseBuildingWithFounder(colony.BuildingAt(place)!.Id);
        colony.RunUntil(() => colony.BuildingAt(place) is { IsComplete: true }, 2000);
        colony.RunUntilTime(colony.Time.Day, 23);
        colony.RunMinutes(1);
        var id = colony.BuildingAt(place)!.Id;
        Assert.Contains(colony.Founder.Id, colony.RecordOf(id)!.Builders);
        Assert.Contains(colony.Founder.Id, colony.RecordOf(id)!.Dwellers);
        Assert.DoesNotContain(Story.Lines(colony), l => l.Note == StoryNote.Dismantled);

        Assert.Equal(CommandResult.Ok, colony.Demolish(id));
        var loaded = Reload(colony);
        var line = Assert.Single(Story.Lines(loaded), l => l.Note == StoryNote.Dismantled);
        Assert.Equal((place, colony.Time.TotalMinutes), (line.Building!.Place, line.Minute));
        Assert.True(line.Involves(colony.Founder.Id));
        Assert.False(line.IsLandmark);
    }

    [Fact]
    public void Who_worked_on_an_unfinished_site_survives_a_save()
    {
        var colony = TestGame.StartWithWood();
        var place = Free(colony);
        colony.Place(BuildingKind.Tent, place);
        colony.UseBuildingWithFounder(colony.BuildingAt(place)!.Id);
        colony.RunUntil(() => colony.BuildingAt(place)!.WorkDone > 5, 2000);
        var loaded = Reload(colony);
        foreach (var other in loaded.People)
        {
            Assert.Equal(CommandResult.Ok, other.IsFounder ? loaded.StayWithFounder() : loaded.Assign(other.Id, Assignment.Build));
        }

        loaded.RunUntil(() => loaded.BuildingAt(place) is { IsComplete: true }, 4000);
        Assert.Equal(loaded.Founder.Id, loaded.RecordOf(loaded.BuildingAt(place)!.Id)!.Builders[0]);
    }

    [Fact]
    public void A_save_from_before_has_chapters_and_invents_nothing()
    {
        var colony = CommunityTests.Start(day: 30, change: s => s with
        {
            Beginnings = null,
            BuildingRecords = null,
            Buildings = [new BuildingSnapshot(90, BuildingKind.Storehouse, new GridPosition(10, 20), 999, true)],
            Chronicle =
            [
                new ChronicleEntry(1, ChronicleKind.Arrival, 0),
                new ChronicleEntry(2, ChronicleKind.FirstBuilding, 4 * Day, Building: BuildingKind.Storehouse),
                new ChronicleEntry(3, ChronicleKind.SettlementFounded, 12 * Day),
                new ChronicleEntry(4, ChronicleKind.Couple, 25 * Day, 2, 3),
            ],
        });

        Assert.Equal(
            [ChapterKind.Arrival, ChapterKind.Survival, ChapterKind.Permanence, ChapterKind.Community, ChapterKind.Legacy],
            Story.Chapters(colony).Select(c => c.Kind));
        Assert.Null(Assert.Single(colony.BuildingRecords).BuiltAt);
        Assert.DoesNotContain(Story.Lines(colony), l => l.Note != StoryNote.Fact || l.Building is not null);
        Assert.Empty(Story.Year(colony, 1).Built);
        Assert.Null(Story.Year(colony, 1).After);
    }

    [Fact]
    public void A_chapter_turns_when_something_happens_and_each_new_leader_opens_one()
    {
        var facts = new List<ChronicleEntry> { new(1, ChronicleKind.Arrival, 0), new(2, ChronicleKind.SettlementFounded, 12 * Day) };
        Assert.Equal(ChapterKind.Community, Story.Chapters(With(facts))[^1].Kind);

        facts.Add(new ChronicleEntry(3, ChronicleKind.LeaderChanged, 40 * Day, 2, 1));
        facts.Add(new ChronicleEntry(4, ChronicleKind.LeaderChanged, 50 * Day, 3, 2));
        var chapters = Story.Chapters(With(facts));
        Assert.Equal([2, 3], chapters.Where(c => c.Kind == ChapterKind.Inheritance).Select(c => c.LeaderId));
        Assert.Equal(Enumerable.Range(1, chapters.Count), chapters.Select(c => c.Number));

        // Todo momento está em um capítulo, e em um só.
        Assert.All(Enumerable.Range(0, 60), d => Assert.Single(chapters, c => c.Covers(d * Day)));

        static Colony With(IReadOnlyList<ChronicleEntry> facts) => CommunityTests.Start(day: 60, change: s => s with { Chronicle = [.. facts] });
    }

    [Fact]
    public void The_year_page_tells_only_that_year()
    {
        var colony = CommunityTests.Start(day: 30, change: s => s with
        {
            Chronicle =
            [
                new ChronicleEntry(1, ChronicleKind.Arrival, 0),
                new ChronicleEntry(2, ChronicleKind.Joined, 13 * Day, 4),
                new ChronicleEntry(3, ChronicleKind.Couple, 14 * Day, 2, 3),
                new ChronicleEntry(4, ChronicleKind.Joined, 25 * Day, 3),
            ],
            BuildingRecords = [new BuildingRecord(90, BuildingKind.Storehouse, new GridPosition(10, 20), 4 * Day, [2], [], 15 * Day)],
            YearMarks = [new YearMark(1, 4, 10), new YearMark(2, 5, 25)],
        });

        Assert.Equal(2, Story.WholeYears(colony));
        var (first, second) = (Story.Year(colony, 1), Story.Year(colony, 2));
        Assert.Equal([BuildingKind.Storehouse], first.Built);
        Assert.Empty(first.Joined);
        Assert.Equal([4], second.Joined);
        Assert.Equal([(2, 3)], second.Couples);
        Assert.Equal([BuildingKind.Storehouse], second.Gone);
        Assert.Equal((10, 25), (second.Before!.CutForestPercent, second.After!.CutForestPercent));
        Assert.False(first.IsQuiet || second.IsQuiet);
        Assert.True(Story.Year(colony, 9).IsQuiet);
    }

    [Fact]
    public void The_turn_of_the_year_is_recorded_once_and_survives_a_save()
    {
        var colony = CommunityTests.Start(day: 24);
        colony.RunUntilTime(25, 2);
        var mark = Assert.Single(colony.YearMarks);
        Assert.Equal((2, colony.People.Count(p => p.IsAlive), colony.CutForestPercent), (mark.Year, mark.People, mark.CutForestPercent));
        Assert.Equal(colony.YearMarks, Reload(colony).YearMarks);
    }

    [Fact]
    public void There_is_always_an_aim_and_it_follows_the_village()
    {
        var landing = TestGame.Land();
        Assert.Equal(AimKind.FirstNight, Story.AimOf(landing)!.Kind);

        var camp = TestGame.Start();
        camp.RunUntilTime(2, 8);
        Assert.Equal(AimKind.RoofAndStore, Story.AimOf(camp)!.Kind);

        // O armazém sozinho não basta: falta o teto de cada um.
        var stored = At(5, tents: 0);
        Assert.Equal((AimKind.RoofAndStore, 1), (Story.AimOf(stored)!.Kind, Story.AimOf(stored)!.Progress));
        Assert.Equal(AimKind.PrepareForWinter, Story.AimOf(At(5, tents: 4))!.Kind);
        Assert.Equal(AimKind.ReachSpring, Story.AimOf(At(10, tents: 0))!.Kind);

        // Na madrugada do dia 13 o inverno acabou, mas o assentamento só nasce de manhã.
        var lastNight = Story.AimOf(At(13, tents: 4))!;
        Assert.Equal((AimKind.ReachSpring, lastNight.Target), (lastNight.Kind, lastNight.Progress));

        var settled = CommunityTests.Start(day: 30);
        Assert.Equal((AimKind.PutDownRoots, Enum.GetValues<MilestoneKind>().Length), (Story.AimOf(settled)!.Kind, Story.AimOf(settled)!.Target));

        var rooted = CommunityTests.Start(day: 30, change: s => s with
        {
            Chronicle = [.. Enum.GetValues<MilestoneKind>().Select((m, i) => new ChronicleEntry(i + 1, ChronicleKind.Milestone, i, Milestone: m))],
        });
        Assert.Equal(AimKind.LastAnotherWinter, Story.AimOf(rooted)!.Kind);

        static Colony At(int day, int tents) => Colony.FromSnapshot(TestGame.Rules, TestGame.Map, TestGame.Start().ToSnapshot() with
        {
            Minute = ((day - 1) * Day) + 600,
            Buildings =
            [
                new BuildingSnapshot(90, BuildingKind.Storehouse, new GridPosition(10, 20), 999, true),
                .. Enumerable.Range(1, tents).Select(i => new BuildingSnapshot(i, BuildingKind.Tent, new GridPosition(12 + (2 * i), 24), 999, true, i)),
            ],
        }, TestGame.Scenario);
    }

    private static GridPosition Free(Colony colony) => colony.Map.Positions()
        .Where(p => colony.CanPlace(BuildingKind.Tent, p) == CommandResult.Ok).OrderBy(p => p.DistanceTo(colony.Camp)).First();

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
