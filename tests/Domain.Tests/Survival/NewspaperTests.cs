using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O jornal: quem escreve, o que entra, quem lê e o que acontece com a notícia que quem lidera não quer ver.</summary>
public class NewspaperTests
{
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Clara = 4;

    /// <summary>O primeiro dia de uma estação.</summary>
    private const int Day = 40;
    private const int BoardId = 97;

    private static NewspaperRule Rule => TestGame.Rules.Newspaper;

    [Fact]
    public void The_best_known_neighbor_writes_the_first_sheet_at_the_board()
    {
        var colony = Start(s => s with
        {
            Bonds = [new Bond(Bento, Ana, 5000, BondKind.Friends), new Bond(Bento, Clara, 5000, BondKind.Friends)],
        });
        colony.RunUntil(() => colony.People.Any(colony.IsWriting), GameTime.MinutesPerDay);
        var writer = colony.People.First(colony.IsWriting);
        Assert.Equal((Bento, Colony.FrontOf(BoardCell)[0]), (writer.Id, writer.Position));
        Assert.Empty(colony.Editions);

        colony.RunUntil(() => colony.Editions.Count == 1, 3 * Rule.WriteMinutes);
        Assert.Equal((1, Day, Bento), (colony.Editions[0].Number, colony.Editions[0].Day, colony.Editions[0].EditorId));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.EditionPublished, PersonId: Bento, Amount: 1 });
    }

    [Fact]
    public void Only_facts_of_the_period_enter_with_the_weightiest_first()
    {
        var colony = Start(s => WithFacts(
            s,
            (ChronicleKind.Died, Day - 30, Bento), (ChronicleKind.Friends, Day - 2, Ana), (ChronicleKind.Feast, Day - 2, null),
            (ChronicleKind.Theft, Day - 1, Clara), (ChronicleKind.PromiseMade, Day - 1, Ana)));
        var edition = Publish(colony);

        Assert.Equal(
            [ChronicleKind.Theft, ChronicleKind.Feast, ChronicleKind.Friends],
            edition.News.Select(id => colony.FindFact(id)!.Kind).Take(3));
        Assert.All(edition.News, id => Assert.True(new GameTime(colony.FindFact(id)!.Minute).Day >= edition.FromDay));
        Assert.True(edition.News.Count <= Rule.MaxNews);
        Assert.Equal(colony.People.Count(p => p.IsAlive), edition.People);
    }

    [Fact]
    public void The_next_sheet_waits_for_the_season_and_repeats_nothing()
    {
        var colony = Start(s => WithFacts(s, (ChronicleKind.Feast, Day - 1, null)));
        var first = Publish(colony);
        colony.RunUntil(() => (Answer(colony) && colony.Editions.Count == 2) || colony.Time.Day > Day + (3 * TestGame.Rules.DaysPerSeason), 12 * GameTime.MinutesPerDay);

        var second = colony.Editions[1];
        Assert.True(second.Day >= Day + TestGame.Rules.DaysPerSeason);
        Assert.Empty(first.News.Intersect(second.News));
        Assert.All(second.News, id => Assert.True(id > first.LastFact));
        Assert.Equal(first.Day, second.FromDay);
    }

    [Fact]
    public void Nothing_to_tell_means_no_sheet()
    {
        var colony = Start(s => s with { Chronicle = [new ChronicleEntry(1, ChronicleKind.Arrival, 0)], Bonds = [] });
        colony.RunMinutes(3 * 60);
        Assert.True(colony.Editions.Count == 0 || colony.Editions[0].News.Count > 0);
        Assert.DoesNotContain(colony.People, colony.IsWriting);
    }

    [Fact]
    public void Neighbors_read_it_in_front_of_the_board_one_per_place()
    {
        var colony = Start(s => WithFacts(s, (ChronicleKind.Feast, Day - 1, null)));
        var edition = Publish(colony);
        var readers = new HashSet<int>();
        for (var minute = 0; minute < 2 * GameTime.MinutesPerDay && colony.ReadersOf(edition).Read < 2; minute++)
        {
            colony.Tick();
            var reading = colony.People.Where(p => p.Order?.Pastime == PastimeKind.Read && colony.IsEnjoyingPastime(p)).ToList();
            Assert.All(reading, p => Assert.Contains(p.Position, Colony.FrontOf(BoardCell)));
            Assert.Equal(reading.Count, reading.Select(p => p.Position).Distinct().Count());
            readers.UnionWith(reading.Select(p => p.Id));
        }

        Assert.Equal((2, 2), colony.ReadersOf(edition));
        Assert.DoesNotContain(edition.EditorId, readers);
    }

    [Fact]
    public void A_broken_word_in_print_costs_the_trust_of_whoever_reads_it()
    {
        var colony = StartWithBadNews();
        RunUntilBadNews(colony);
        Assert.Empty(colony.Editions);
        var writer = colony.People.First(p => p.Order?.Kind == OrderKind.Write);
        var trust = writer.Trust;
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.LetItOut));

        var edition = colony.Editions.Single();
        Assert.False(edition.IsCensored);
        Assert.Equal(ChronicleKind.PromiseBroken, colony.FindFact(edition.News[0])!.Kind);
        Assert.Equal((trust + Rule.EditorTrust, null), (writer.Trust, writer.Order));

        var before = colony.People.ToDictionary(p => p.Id, p => p.Trust);
        colony.RunUntil(() => colony.ReadersOf(edition).Read > 0, 12 * 60);
        var reader = colony.People.First(p => !p.IsFounder && p.Id != edition.EditorId && p.ReadEdition == 1);
        Assert.Equal(before[reader.Id] - Rule.BadNewsTrust, reader.Trust);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(0)]
    public void Held_news_leaves_a_gap_and_may_spread(int leakPercent)
    {
        var colony = StartWithBadNews(leakPercent);
        RunUntilBadNews(colony);
        var writer = colony.People.First(p => p.Order?.Kind == OrderKind.Write);
        var trust = writer.Trust;
        colony.Decide(DilemmaChoice.HoldItBack);

        var edition = colony.Editions.Single();
        Assert.True(edition.IsCensored);
        Assert.Equal(ChronicleKind.PromiseBroken, colony.FindFact(edition.Held.Single())!.Kind);
        Assert.DoesNotContain(edition.Held[0], edition.News);
        Assert.Equal(trust - Rule.HeldEditorTrust, writer.Trust);

        colony.RunUntil(() => colony.Time.Day == Day + Rule.LeakDays && colony.Time.Hour == 11, 4 * GameTime.MinutesPerDay);
        Assert.Equal(leakPercent == 100, colony.Editions[0].IsLeaked);
        Assert.Equal(leakPercent == 100, colony.Events.Any(e => e.Kind == EventKind.NewsLeaked));

        // O que vazou sai na folha seguinte; o que ficou escondido, não.
        colony.RunUntil(() => Answer(colony) && colony.Editions.Count == 2, 12 * GameTime.MinutesPerDay);
        Assert.Equal(leakPercent == 100, colony.Editions[1].News.Contains(edition.Held[0]));
    }

    [Fact]
    public void The_ground_before_the_board_stays_free()
    {
        var colony = Start(s => s);
        foreach (var cell in Colony.FrontOf(BoardCell))
        {
            Assert.Equal(CommandResult.InvalidPlace, colony.CanPlace(BuildingKind.Torch, cell));
        }

        var bare = Start(s => s with { Buildings = [.. s.Buildings.Where(b => b.Id != BoardId)] });
        Assert.Equal(CommandResult.Ok, bare.CanPlace(BuildingKind.Board, BoardCell));
        Assert.Equal(CommandResult.NeedsFront, bare.CanPlace(BuildingKind.Board, new GridPosition(TestGame.Scenario.Camp.X - 1, TestGame.Scenario.Camp.Y - 1)));
    }

    [Fact]
    public void The_leader_can_read_it_too()
    {
        var colony = Start(s => WithFacts(s, (ChronicleKind.Feast, Day - 1, null)));
        Assert.Equal(CommandResult.NothingToRead, colony.UseBuildingWithFounder(BoardId));
        Publish(colony);
        colony.RunMinutes(5);
        Assert.Equal(CommandResult.Ok, colony.UseBuildingWithFounder(BoardId));
        colony.RunUntil(() => colony.Founder.ReadEdition == 1, 10 * 60);
        Assert.Contains(colony.Founder.Position, Colony.FrontOf(BoardCell));
    }

    [Fact]
    public void A_save_keeps_every_sheet_and_goes_on_the_same_way()
    {
        var colony = StartWithBadNews();
        RunUntilBadNews(colony);
        var copy = colony.Reload();
        foreach (var game in new[] { colony, copy })
        {
            game.Decide(DilemmaChoice.HoldItBack);
            game.RunUntil(() => Answer(game) && game.Time.Day == Day + 7, 10 * GameTime.MinutesPerDay);
        }

        Assert.True(colony.Editions.Count >= 2);
        Assert.Equal(Told(colony), Told(copy));
        Assert.Equal(Told(colony), Told(colony.Reload()));
        Assert.Equal(colony.People.Select(p => (p.Trust, p.Position)), copy.People.Select(p => (p.Trust, p.Position)));

        var snapshot = colony.ToSnapshot();
        Assert.Throws<FormatException>(() => Colony.FromSnapshot(
            colony.Rules, colony.Map, snapshot with { Editions = [snapshot.Editions[0] with { News = [9999] }] }, TestGame.Scenario));

        static List<string> Told(Colony game) =>
            [.. game.Editions.Select(e => $"{e.Number} {e.Day} {e.EditorId} {e.IsCensored} {e.IsLeaked} {string.Join(",", e.News)} {string.Join(",", e.Held)}")];
    }

    private static GridPosition BoardCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 1);

    /// <summary>Responde o que aparecer, para a partida seguir.</summary>
    private static bool Answer(Colony colony)
    {
        if (colony.PendingDilemma is { } dilemma)
        {
            colony.Decide(Colony.ChoicesOf(dilemma)[^1]);
        }

        return true;
    }

    private static void RunUntilBadNews(Colony colony) => colony.RunUntil(
        () => colony.PendingDilemma == DilemmaKind.BadNews || (Answer(colony) && false), GameTime.MinutesPerDay);

    private static Edition Publish(Colony colony)
    {
        colony.RunUntil(() => Answer(colony) && colony.Editions.Count == 1, GameTime.MinutesPerDay);
        return colony.Editions[0];
    }

    private static Colony StartWithBadNews(int leakPercent = 50)
    {
        var colony = Start(s => WithFacts(s, (ChronicleKind.PromiseBroken, Day - 1, Clara), (ChronicleKind.Feast, Day - 1, null)));
        return Colony.FromSnapshot(
            colony.Rules with { Newspaper = Rule with { LeakPercent = leakPercent } }, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }

    private static ColonySnapshot WithFacts(ColonySnapshot s, params (ChronicleKind Kind, int Day, int? PersonId)[] facts) => s with
    {
        Chronicle =
        [
            .. facts.Select((f, i) => new ChronicleEntry(
                i + 1, f.Kind, ((f.Day - 1L) * GameTime.MinutesPerDay) + 600, f.PersonId, f.Kind == ChronicleKind.Friends ? Bento : null,
                Promise: f.Kind is ChronicleKind.PromiseBroken or ChronicleKind.PromiseMade ? PromiseKind.Feast : null)),
        ],
    };

    /// <summary>Uma partida com o mural pronto e o estoque cheio, de manhã.</summary>
    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change) => CommunityTests.Start(Day, s => change(s with
    {
        Stock = new Dictionary<ResourceKind, int>
        {
            [ResourceKind.Water] = 100,
            [ResourceKind.Food] = 100,
            [ResourceKind.Wood] = 100,
            [ResourceKind.Stone] = 20,
            [ResourceKind.Hide] = 0,
        },
        Buildings = [.. s.Buildings, new BuildingSnapshot(BoardId, BuildingKind.Board, BoardCell, 100, true)],
        NextBuildingId = BoardId + 1,
        Chronicle = [new ChronicleEntry(1, ChronicleKind.Feast, ((Day - 2L) * GameTime.MinutesPerDay) + 600)],
    }));
}
