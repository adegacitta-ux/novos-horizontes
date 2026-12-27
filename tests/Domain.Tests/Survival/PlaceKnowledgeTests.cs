using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class PlaceKnowledgeTests
{
    private const int Day = 15;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Plenty = 1_000_000;

    private static readonly GridPosition Shoal = new(29, 29);

    [Fact]
    public void Everyone_starts_without_knowing_any_place()
    {
        var colony = TestGame.Start();
        Assert.Equal(7, colony.Places.Count);
        Assert.All(colony.Places, p => Assert.Equal(4, colony.PeopleWho(PlaceGrade.Never, p).Count));
    }

    [Fact]
    public void Only_work_done_there_teaches_a_place()
    {
        var colony = TestGame.StartWithWood(0);
        var tree = colony.Nodes.Where(n => n.Kind == NodeKind.Tree).MinBy(n => n.Position.DistanceTo(colony.Founder.Position))!;
        var place = colony.PlaceOf(tree)!;
        colony.GatherWithFounder(tree.Id);
        Assert.Equal(PlaceGrade.Never, colony.GradeOf(colony.Founder, place));
        colony.RunUntil(() => colony.GradeOf(colony.Founder, place) == PlaceGrade.Visited);

        Assert.InRange(colony.LorePercent(colony.Founder, place), 1, 10);
        Assert.All(colony.Places.Where(p => p != place), p => Assert.Equal(PlaceGrade.Never, colony.GradeOf(colony.Founder, p)));
    }

    [Fact]
    public void Common_sources_are_not_places_to_know()
    {
        var colony = TestGame.Land();
        Assert.All(colony.Nodes.Where(n => n.Kind is not (NodeKind.Tree or NodeKind.FishSpot)), n => Assert.Null(colony.PlaceOf(n)));
    }

    [Fact]
    public void Who_knows_the_forest_cuts_a_little_faster_and_who_does_not_is_not_punished()
    {
        var newcomer = MinutesToCut(lore: 0);
        Assert.InRange(MinutesToCut(lore: Plenty), newcomer * 0.85, newcomer - 1);

        // Sem a regra, quem não conhece levaria o mesmo tempo.
        Assert.Equal(newcomer, MinutesToCut(lore: 0, TestGame.Rules with { Places = TestGame.Rules.Places with { KnownWorkPercent = 100 } }));
    }

    [Fact]
    public void The_first_to_know_a_place_enters_the_chronicle_once()
    {
        var known = TestGame.Rules.Places.ForestMinutes * 100;
        var colony = Cutting(known - 500);
        colony.RunMinutes(60);
        var place = colony.Places.First(p => p.Kind == PlaceKind.Forest && colony.GradeOf(colony.Founder, p) == PlaceGrade.Known);

        var fact = Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.PlaceKnown);
        Assert.Equal(place.Position, fact.Place);
        Assert.Equal(colony.Founder.Id, colony.FirstToKnow(place));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.PlaceLearned, Amount: 1 } && e.Place == place.Position);
    }

    [Fact]
    public void A_place_dies_with_the_last_person_who_knew_it()
    {
        var colony = Village(s => s with
        {
            People = [.. s.People.Select(p => p.Id == Ana ? Dying(Knowing(p), days: 1) : p)],
            Chronicle = [.. s.Chronicle ?? [], new ChronicleEntry((s.Chronicle?.Count ?? 0) + 1, ChronicleKind.PlaceKnown, 0, Ana, Place: Shoal)],
        }, lessonPercent: 1);
        Assert.False(colony.IsForgotten(At(colony, Shoal)));
        Assert.Equal([Shoal], colony.OnlyKnownBy(colony.FindPerson(Ana)!).Select(p => p.Position));
        colony.RunUntil(() => !colony.FindPerson(Ana)!.IsAlive, 2 * GameTime.MinutesPerDay);

        Assert.True(colony.IsForgotten(At(colony, Shoal)));
        Assert.Equal(Shoal, Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.PlaceForgotten).Place);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.PlaceForgotten, PersonId: Ana });
    }

    [Fact]
    public void Nothing_is_lost_while_someone_else_knows_it()
    {
        var colony = Village(s => s with
        {
            People = [.. s.People.Select(p => p.Id == Ana ? Dying(Knowing(p), days: 1) : p.Id == Bento ? Knowing(p) : p)],
        });
        colony.RunUntil(() => !colony.FindPerson(Ana)!.IsAlive, 2 * GameTime.MinutesPerDay);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.PlaceForgotten);
    }

    [Fact]
    public void In_free_time_who_knows_takes_someone_there()
    {
        var colony = Village(s => s with
        {
            People = [.. s.People.Select(p => (p.Id == Ana ? Knowing(p) : p) with { StrolledDay = 999, Aptitudes = new Dictionary<SkillKind, int>() })],
            Buildings = [.. s.Buildings.Select(b => b with { Comfort = 3 })],
        });
        var place = At(colony, Shoal);
        Person? learner = null;
        colony.RunUntil(() => (learner = colony.People.FirstOrDefault(p => p.Order is { Pastime: PastimeKind.Learn, Place: not null } && colony.IsEnjoyingPastime(p))) is not null,
            4 * GameTime.MinutesPerDay);
        Assert.Equal(Ana, colony.CompanionOf(learner!)!.Id);
        Assert.Equal(Shoal, learner!.Order!.Place);

        // A saída sobrevive a salvar no meio dela.
        var loaded = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())));
        Assert.Equal(Shoal, loaded.FindPerson(learner.Id)!.Order!.Place);

        var before = colony.LorePercent(learner, place);
        colony.RunMinutes(30);
        Assert.True(colony.LorePercent(learner, place) > before);
        Assert.True(learner.Position.DistanceTo(Shoal) <= 1);
    }

    [Fact]
    public void The_farewell_leaves_time_to_teach()
    {
        var colony = Village(s => s with { People = [.. s.People.Select(p => p.Id == Ana ? Dying(Knowing(p), days: 4) : p)] });
        colony.RunUntil(() => !colony.FindPerson(Ana)!.IsAlive, 6 * GameTime.MinutesPerDay);

        Assert.Contains(colony.Events, e => e is { Kind: EventKind.FarewellNear, PersonId: Ana });
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.PlaceLearned, OtherId: Ana });
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.PlaceForgotten);
    }

    [Fact]
    public void Company_and_the_chronicle_speed_up_learning()
    {
        var alone = LoreAfter(guided: false, written: false);
        Assert.True(LoreAfter(guided: true, written: false) > alone);
        Assert.True(LoreAfter(guided: false, written: true) > alone);
    }

    [Fact]
    public void Who_knows_the_forest_notices_it_thinning_before_the_alert()
    {
        var colony = Thinning(knows: true);
        var notice = Assert.Single(colony.Events, e => e.Kind == EventKind.PlaceFading);
        Assert.Equal(Ana, notice.PersonId);
        Assert.InRange(notice.Amount, TestGame.Rules.Forest.AttentionBelowPercent, TestGame.Rules.Places.FadingBelowPercent - 1);
        Assert.DoesNotContain(Thinning(knows: false).Events, e => e.Kind == EventKind.PlaceFading);
    }

    [Fact]
    public void What_people_know_survives_saving()
    {
        var colony = Thinning(knows: true);
        var loaded = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())));
        foreach (var place in colony.Places)
        {
            Assert.Equal(colony.People.Select(p => colony.LorePercent(p, place)), loaded.People.Select(p => loaded.LorePercent(p, place)));
        }

        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    private static IslandPlace At(Colony colony, GridPosition position) => colony.Places.Single(p => p.Position == position);

    private static PersonSnapshot Knowing(PersonSnapshot person) => person with { Lore = [new PlaceLore(Shoal, Plenty)] };

    private static PersonSnapshot Dying(PersonSnapshot person, int days) =>
        person with { BirthDay = Day + days - new LifeCourse(TestGame.Rules.Succession, seed: 0).NaturalDeathDay(person.Id, 0) };

    private static Colony Village(Func<ColonySnapshot, ColonySnapshot> change, int? lessonPercent = null)
    {
        var colony = CommunityTests.Start(Day, change);
        var places = colony.Rules.Places;
        return lessonPercent is not { } percent ? colony
            : Colony.FromSnapshot(colony.Rules with { Places = places with { LessonPercent = percent } }, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }

    /// <summary>O fundador cortando a mata mais perto, com o que já sabe dela.</summary>
    private static Colony Cutting(int lore, Domain.Rules.GameRules? rules = null)
    {
        var start = TestGame.StartWithWood(0);
        var tree = start.Nodes.Where(n => n.Kind == NodeKind.Tree).MinBy(n => n.Position.DistanceTo(start.Founder.Position))!;
        var anchor = start.PlaceOf(tree)!.Position;
        var saved = start.ToSnapshot();
        var colony = Colony.FromSnapshot(rules ?? TestGame.Rules, TestGame.Map, saved with
        {
            People = [.. saved.People.Select(p => p.IsFounder ? p with { Lore = [new PlaceLore(anchor, lore)] } : p)],
        });
        colony.GatherWithFounder(tree.Id);
        return colony;
    }

    private static int MinutesToCut(int lore, Domain.Rules.GameRules? rules = null)
    {
        var colony = Cutting(lore, rules);
        var full = Standing();
        var from = colony.Time.TotalMinutes;
        colony.RunUntil(() => Standing() <= full - 6);
        return (int)(colony.Time.TotalMinutes - from);

        int Standing() => colony.Nodes.Where(n => n.Kind == NodeKind.Tree).Sum(n => n.Amount);
    }

    private static int LoreAfter(bool guided, bool written)
    {
        var start = TestGame.StartWithWood(0);
        var tree = start.Nodes.Where(n => n.Kind == NodeKind.Tree).MinBy(n => n.Position.DistanceTo(start.Founder.Position))!;
        var anchor = start.PlaceOf(tree)!.Position;
        var saved = start.ToSnapshot();
        var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, saved with
        {
            People = [.. saved.People.Select(p => p.Id == Ana && guided
                ? p with { Lore = [new PlaceLore(anchor, Plenty)], Position = saved.People.First(f => f.IsFounder).Position, Assignment = Assignment.Wood } : p)],
            Chronicle = written ? [new ChronicleEntry(1, ChronicleKind.PlaceKnown, 0, Bento, Place: anchor)] : saved.Chronicle,
        });
        colony.GatherWithFounder(tree.Id);
        colony.RunMinutes(300);
        return colony.LorePercent(colony.Founder, colony.PlaceOf(tree)!);
    }

    /// <summary>Uma mata que caiu a 62% na última estação, no começo da manhã.</summary>
    private static Colony Thinning(bool knows)
    {
        var colony = Village(s =>
        {
            var forest = s.Forests![0];
            var trees = forest.Trees!;
            var nodes = s.Nodes.Select(n => forest.Trees!.Contains(n.Id) ? n with { Amount = n.Amount * 63 / 100 } : n).ToList();
            return s with
            {
                Nodes = nodes,
                Forests = [.. s.Forests!.Select(f => f == forest ? f with { Trend = ForestTrend.Falling, WindowStartMinute = s.Minute } : f)],
                People = [.. s.People.Select(p => p.Id == Ana && knows ? p with { Lore = [new PlaceLore(forest.Anchor, Plenty)] } : p)],
            };
        });
        colony.RunMinutes(GameTime.MinutesPerDay);
        return colony;
    }
}
