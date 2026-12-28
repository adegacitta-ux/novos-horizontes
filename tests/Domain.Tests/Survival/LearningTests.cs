using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using static NovosHorizontes.Domain.Tests.Survival.VillageTests;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Quem começa um serviço demora mais e estraga; a prática e quem ensina resolvem.</summary>
public class LearningTests
{
    private const int People = 10;
    private const int Day = 30;

    /// <summary>Começar tão longe do fim da unidade deixa medir o trabalho de vários minutos seguidos.</summary>
    private const int Far = 1000;

    private static readonly LearningRule Rule = TestGame.Rules.Learning;
    private static readonly int Whole = Rule.NoviceMinutes * 100;

    [Fact]
    public void Before_the_trades_everyone_works_as_before()
    {
        var colony = Village(People, 28);
        colony.RunUntilTime(29, 18);
        Assert.False(colony.IsLearningKnown);
        Assert.All(colony.ToSnapshot().People, p => Assert.Null(p.Crafts));
        Assert.All(colony.People, p => Assert.Equal(100, colony.KnowledgeOf(p, Goal.Wood)));
        Assert.DoesNotContain(colony.Events, e => e.Kind is EventKind.LearningStarted or EventKind.CraftLearned);
    }

    [Fact]
    public void It_begins_once_and_who_lives_here_keeps_what_was_practiced()
    {
        var practiced = Rule.NoviceMinutes / 2;
        var colony = Village(People, Day, s => s with
        {
            People = [.. s.People.Select((p, i) => i switch
            {
                2 => p with { GoalMinutes = new Dictionary<Goal, int> { [Goal.Wood] = practiced }, Practice = new Dictionary<SkillKind, int>(), ParentIds = [1] },
                3 => p with { Practice = new Dictionary<SkillKind, int> { [SkillKind.Strength] = Rule.NoviceMinutes }, ParentIds = [1] },
                _ => p,
            })],
        });
        colony.RunUntilTime(Day, 10);
        Assert.True(colony.IsLearningKnown);
        Assert.Single(colony.Events, e => e.Kind == EventKind.LearningStarted);
        Assert.InRange(colony.KnowledgeOf(colony.People[2], Goal.Wood), 50, 70);
        Assert.Contains(Goal.Wood, colony.LearningOf(colony.People[2]));
        Assert.Equal(100, colony.KnowledgeOf(colony.People[3], Goal.Wood));
        Assert.All(Colony.LearnableGoals, g => Assert.Equal(100, colony.KnowledgeOf(colony.Founder, g)));
        Assert.Equal(100, colony.KnowledgeOf(colony.People[2], Goal.Water));
    }

    [Fact]
    public void A_beginner_cuts_less_wood_and_a_teacher_beside_makes_it_quicker_to_learn()
    {
        var alone = Cut(novice: 0, teacher: null);
        var taught = Cut(novice: 0, teacher: Whole);
        var known = Cut(novice: Whole, teacher: null);
        Assert.True(alone.Progress < known.Progress, $"{alone.Progress} contra {known.Progress}");
        Assert.InRange(alone.Progress * 100 / known.Progress, Rule.NovicePercent - 5, Rule.NovicePercent + 10);
        Assert.True(taught.Learned > 2 * alone.Learned, $"{taught.Learned} contra {alone.Learned}");
        Assert.True(alone.Learned > 0);
    }

    [Fact]
    public void Who_finishes_learning_is_told_and_works_like_everyone()
    {
        var (_, _, colony) = Cut(novice: Whole - 1000, teacher: null);
        var told = Assert.Single(colony.Events, e => e.Kind == EventKind.CraftLearned && e.PersonId == colony.Founder.Id);
        Assert.Equal(Goal.Wood, told.Goal);
        Assert.Null(told.OtherId);
        Assert.Equal(100, colony.KnowledgeOf(colony.Founder, Goal.Wood));
        Assert.False(colony.IsNoviceNow(colony.Founder));
    }

    [Fact]
    public void Only_practice_makes_a_teacher_and_rivals_do_not_teach()
    {
        var (_, _, colony) = Cut(novice: 0, teacher: Whole);
        var teacher = colony.TeacherOf(colony.Founder);
        Assert.NotNull(teacher);
        Assert.True(colony.Teaches(teacher, Goal.Wood));
        var apart = With(colony, s => s with { Bonds = [new Bond(colony.Founder.Id, teacher.Id, -8000, BondKind.Rivals)] });
        Assert.Null(apart.TeacherOf(apart.Founder));
        var green = With(colony, s => s with { People = [.. s.People.Select(p => p.Id == teacher.Id ? p with { GoalMinutes = new Dictionary<Goal, int>() } : p)] });
        Assert.Null(green.TeacherOf(green.Founder));
    }

    [Fact]
    public void Who_does_not_know_chooses_the_work_where_someone_teaches()
    {
        // As duas vilas são iguais; só muda se quem corta madeira tem prática para ensinar.
        var (without, with) = (Beginners(minutes: 0), Beginners(minutes: Rule.TeachesFrom));
        Assert.True(with.Sum() > without.Sum(), $"{with.Sum()} com quem ensine, {without.Sum()} sem.");

        int[] Beginners(int minutes) => [.. Enumerable.Range(1, 12).Select(i => At(minutes, 2 * i))];

        int At(int minutes, int stock)
        {
            var colony = Village(People, Day);
            colony.RunUntilTime(Day, 9);
            var teacher = colony.People[2].Id;
            colony = With(colony, s => s with
            {
                LearningDay = Day,
                Bonds = [],
                Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Water ? 120 : stock),
                People = [.. s.People.Select(p => p.IsFounder ? p : p with
                {
                    Trade = null,
                    Order = null,
                    Cargo = null,
                    Choice = p.Id == teacher ? new WorkChoice(Goal.Wood, ChoiceReason.Shortage, false) : null,
                    Crafts = p.Id == teacher ? new Dictionary<Goal, int> { [Goal.Wood] = Whole } : new Dictionary<Goal, int>(),
                    GoalMinutes = p.Id == teacher ? new Dictionary<Goal, int> { [Goal.Wood] = minutes } : new Dictionary<Goal, int>(),
                })],
            });
            colony.RunMinutes(5);
            return colony.People.Count(p => p.Id != teacher && p.Choice?.Goal == Goal.Wood);
        }
    }

    [Fact]
    public void It_survives_saving()
    {
        var (_, _, colony) = Cut(novice: 3000, teacher: Whole);
        var copy = Reload(colony);
        foreach (var game in new[] { colony, copy })
        {
            game.RunMinutes(GameTime.MinutesPerDay);
        }

        Assert.Equal(colony.ToSnapshot().People.Select(Text), copy.ToSnapshot().People.Select(Text));

        static string Text(PersonSnapshot p) => $"{p.SpoiledAt} {string.Join(",", p.Crafts?.OrderBy(c => c.Key).Select(c => $"{c.Key}{c.Value}") ?? [])}";
    }

    [Fact]
    public void Works_done_without_knowing_spoil_wood_but_never_the_wood_of_the_night()
    {
        var always = TestGame.Rules with { Learning = Rule with { SpoilPercent = 100, NoviceMinutes = 100_000, TeachesFrom = 100_000 } };
        Assert.True(Spoiled(300) > 0);
        Assert.Equal(0, Spoiled(1));

        int Spoiled(int wood)
        {
            var colony = Village(People, Day, s => s with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? wood : 120) }, _ => always);
            colony = With(colony, s => s with { LearningDay = Day, People = [.. s.People.Select(p => p with { Crafts = new Dictionary<Goal, int>() })] });
            colony.SetPriority(Goal.Works, PriorityLevel.High);
            colony.SetPriority(Goal.Wood, PriorityLevel.Stopped);
            colony.RunMinutes(2 * GameTime.MinutesPerDay);
            return colony.ToSnapshot().Ledger.Where(l => l is { Flow: StockFlow.Spoiled, Resource: ResourceKind.Wood }).Sum(l => l.Amount);
        }
    }

    /// <summary>O fundador em uma árvore por meia hora, com o que ele sabe e com quem estiver ao lado.</summary>
    private static (int Progress, int Learned, Colony Colony) Cut(int novice, int? teacher)
    {
        var colony = Village(People, Day);
        colony.RunUntilTime(Day, 9);
        var tree = colony.Nodes.Where(n => n is { Kind: NodeKind.Tree, Amount: > 4 }).OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        colony.GatherWithFounder(tree.Id);
        colony.RunUntil(() => colony.Founder is { StepTarget: null, Order.Kind: OrderKind.Gather } f && f.Position.DistanceTo(tree.Position) <= 1, 600);
        var place = colony.Founder.Position;
        var order = colony.ToSnapshot().People.Single(p => p.IsFounder).Order;
        colony = With(colony, s => s with
        {
            LearningDay = Day,
            Bonds = [],
            People = [.. s.People.Select((p, i) => p.IsFounder
                ? p with { Energy = GameRules.Full, GatherProgress = -Far, Cargo = null, Disposition = null, Crafts = new Dictionary<Goal, int> { [Goal.Wood] = novice } }
                : i == 1 && teacher is { } known ? p with
                {
                    Position = place, Order = order, Cargo = null, StepTarget = null, Energy = GameRules.Full,
                    Crafts = new Dictionary<Goal, int> { [Goal.Wood] = known }, GoalMinutes = new Dictionary<Goal, int> { [Goal.Wood] = Rule.TeachesFrom },
                }
                : p with { GoalMinutes = new Dictionary<Goal, int>() })],
        });
        colony.RunMinutes(30);
        var founder = colony.ToSnapshot().People.Single(p => p.IsFounder);
        return (founder.GatherProgress + Far, founder.Crafts![Goal.Wood] - novice, colony);
    }

    private static Colony With(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);
}
