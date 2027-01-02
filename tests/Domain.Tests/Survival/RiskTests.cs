using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using static NovosHorizontes.Domain.Tests.Survival.VillageTests;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Acidentes no serviço pesado: nunca de uma causa só, nunca sem aviso, e sempre com volta para quem escuta.</summary>
public class RiskTests
{
    private const int People = 10;
    private const int Tired = 4500;
    private const int WorkDay = 31;

    private static readonly RiskRule Rule = TestGame.Rules.Risk;
    private static readonly int Day = Rule.StartDay;

    /// <summary>Toda hora em perigo termina em acidente: o que se testa é a regra, e não a sorte.</summary>
    private static readonly GameRules Certain = TestGame.Rules with { Risk = Rule with { PercentPerPoint = 100, InsistPercentPerPoint = 100 } };

    private static readonly EventKind[] Accidents = [EventKind.WorkScare, EventKind.WorkerHurt];

    [Fact]
    public void Before_its_day_nobody_is_hurt()
    {
        var colony = Cutting(p => p with { Energy = Tired }, riskDay: null);
        colony.RunMinutes(120);
        Assert.False(colony.IsRiskKnown);
        Assert.Empty(colony.RiskCausesOf(colony.Founder, Goal.Wood));
        Assert.DoesNotContain(colony.Events, e => Accidents.Contains(e.Kind));
    }

    [Fact]
    public void It_begins_once_after_learning()
    {
        var colony = Village(People, Day);
        colony.RunUntilTime(Day + 1, 12);
        Assert.True(colony.IsRiskKnown);
        Assert.Single(colony.Events, e => e.Kind == EventKind.RiskLearned);
    }

    [Theory]
    [InlineData(Tired, 100)]
    [InlineData(GameRules.Full, 0)]
    public void One_problem_alone_is_never_dangerous(int energy, int knowledge)
    {
        var colony = Cutting(p => p with { Energy = energy, Crafts = Knowing(knowledge) });
        Assert.Single(colony.RiskCausesOf(colony.Founder, Goal.Wood));
        Assert.False(colony.IsDangerous(colony.Founder, Goal.Wood));
        colony.RunMinutes(60);
        Assert.DoesNotContain(colony.Events, e => Accidents.Contains(e.Kind));
    }

    [Fact]
    public void Every_cause_alone_stays_below_the_limit()
    {
        Assert.All(Enum.GetValues<RiskCause>().Where(c => c != RiskCause.Hurt), c => Assert.True(Rule.Weights[c] < Rule.DangerFrom));
    }

    [Fact]
    public void The_first_time_is_only_a_scare_and_says_why()
    {
        var colony = Cutting(Careless);
        Assert.True(colony.IsDangerous(colony.Founder, Goal.Wood));
        colony.RunUntil(() => colony.Events.Any(e => Accidents.Contains(e.Kind)), 61);
        var told = colony.Events.Last(e => Accidents.Contains(e.Kind));
        Assert.Equal(EventKind.WorkScare, told.Kind);
        Assert.Equal(Goal.Wood, told.Goal);
        Assert.Contains(RiskCause.Tired, told.Risks!);
        Assert.Contains(RiskCause.Novice, told.Risks!);
        Assert.Null(colony.Founder.Wound);
        Assert.Equal(GameRules.Full, colony.Founder.Health);
        Assert.True(colony.IsWary(colony.Founder));

        // A ordem do jogador continua valendo.
        Assert.Equal(OrderKind.Gather, colony.Founder.Order?.Kind);
    }

    [Fact]
    public void Who_insists_is_hurt_then_badly_hurt_and_only_then_dies()
    {
        var colony = Cutting(Careless);
        var seen = new List<string>();
        for (var hour = 0; hour < 5 && colony.Founder.IsAlive; hour++)
        {
            colony = With(colony, s => s with { People = [.. s.People.Select(p => p.IsFounder ? Careless(p) with { Gesture = null, Health = GameRules.Full, IsTakingBreak = false } : p)] });
            var known = colony.Events.Count;
            colony.RunMinutes(60);
            seen.AddRange(colony.Events.Skip(known).Where(e => Accidents.Contains(e.Kind) || e.Kind == EventKind.PersonDied).Select(e => $"{e.Kind}{e.Amount}"));
        }

        Assert.Equal(["WorkScare0", "WorkerHurt0", "WorkerHurt1", "PersonDied0"], seen);
        var lost = colony.People.Single(p => p.FatalWork is not null);
        Assert.Equal(Goal.Wood, lost.FatalWork);
        Assert.Null(lost.DeathCause);
        Assert.Equal(Goal.Wood, colony.Chronicle.Last(e => e.Kind == ChronicleKind.Died).Goal);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.WorkerHurt);

        // O jogo continua com quem sucede.
        Assert.NotNull(colony.PendingSuccession);
    }

    [Fact]
    public void After_the_warning_wears_off_a_new_scare_comes_first()
    {
        var colony = Cutting(p => Careless(p) with { ScaredAt = (WorkDay - Rule.WaryDays - 1) * (long)GameTime.MinutesPerDay });
        colony.RunMinutes(60);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.WorkerHurt);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.WorkScare);
    }

    [Fact]
    public void Residents_leave_heavy_work_when_hurt_but_the_player_may_insist()
    {
        var colony = Cutting(p => p);
        var one = colony.People.First(p => !p.IsFounder).Id;
        colony = Hurt(colony, one, isGrave: false);
        var person = colony.FindPerson(one)!;
        Assert.All(Colony.HeavyGoals, g => Assert.True(colony.AvoidsDanger(person, g)));
        Assert.False(colony.AvoidsDanger(person, Goal.Food));
        colony.SetPriority(Goal.Wood, PriorityLevel.High);
        Assert.False(colony.AvoidsDanger(person, Goal.Wood));
        colony = Hurt(colony, one, isGrave: true);
        Assert.True(colony.AvoidsDanger(colony.FindPerson(one)!, Goal.Wood));
    }

    [Fact]
    public void Only_the_stubborn_ignore_a_scare()
    {
        var colony = Cutting(p => p);
        colony = With(colony, s => s with { People = [.. s.People.Select(p => Careless(p) with { ScaredAt = s.Minute })] });
        var residents = colony.People.Where(p => !p.IsFounder).ToList();
        Assert.Contains(residents, colony.IsStubborn);
        Assert.Contains(residents, p => !colony.IsStubborn(p));
        Assert.All(residents, p => Assert.Equal(!colony.IsStubborn(p), colony.AvoidsDanger(p, Goal.Works)));
    }

    [Fact]
    public void Badly_hurt_people_stay_home_and_heal_sooner_with_company()
    {
        var alone = Healed(company: false);
        var cared = Healed(company: true);
        Assert.True(cared > alone, $"{cared} contra {alone}");

        int Healed(bool company)
        {
            var colony = Cutting(p => p);
            var (one, friend) = (colony.People[1].Id, colony.People[2].Id);
            var home = colony.TentOf(colony.People[1])!;
            colony = Hurt(colony, one, isGrave: true);
            colony = With(colony, s => s with
            {
                Bonds = [new Bond(one, friend, company ? 8000 : 0, company ? BondKind.Friends : BondKind.None)],
                People = [.. s.People.Select(p => p.Id == one ? p with { Position = home.Position, Order = null, StepTarget = null, Cargo = null }
                    : p.Id == friend && company ? p with { Position = home.Position, StepTarget = null, Cargo = null, Order = null } : p)],
            });
            colony.RunMinutes(5);
            var person = colony.FindPerson(one)!;
            Assert.Equal(OrderKind.Rest, person.Order?.Kind);
            Assert.Equal(company, colony.CarerOf(person)?.Id == friend);
            return person.Wound!.Healed;
        }
    }

    [Fact]
    public void A_wound_heals_in_a_few_days_and_is_told()
    {
        var colony = Cutting(p => p);
        var one = colony.People[1].Id;
        colony = Hurt(colony, one, isGrave: false);
        colony.StayWithFounder();
        colony.RunUntil(() => colony.FindPerson(one)!.Wound is null, 4 * GameTime.MinutesPerDay);
        Assert.Null(colony.FindPerson(one)!.Wound);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.WorkerHealed && e.PersonId == one);
        Assert.Equal(100, colony.RecoveryOf(colony.FindPerson(one)!));
    }

    [Fact]
    public void It_survives_saving()
    {
        var colony = Cutting(Careless);
        colony.RunMinutes(61);
        colony = Hurt(colony, colony.People[1].Id, isGrave: true);
        var copy = Reload(colony);
        foreach (var game in new[] { colony, copy })
        {
            game.RunMinutes(GameTime.MinutesPerDay);
        }

        Assert.True(copy.IsRiskKnown);
        Assert.Equal(colony.ToSnapshot().People.Select(Text), copy.ToSnapshot().People.Select(Text));

        static string Text(PersonSnapshot p) => $"{p.ScaredAt} {p.Wound} {p.FatalWork} {p.Position} {p.Health}";
    }

    private static Dictionary<Goal, int> Knowing(int percent) => Colony.LearnableGoals.ToDictionary(g => g, _ => percent * TestGame.Rules.Learning.NoviceMinutes);

    /// <summary>Sem fôlego e sem saber o serviço.</summary>
    private static PersonSnapshot Careless(PersonSnapshot person) => person with { Energy = Tired, Crafts = Knowing(0) };

    private static Colony Hurt(Colony colony, int id, bool isGrave) => With(colony, s => s with
    {
        People = [.. s.People.Select(p => p.Id == id ? p with { Wound = new Wound(isGrave, Goal.Wood, s.Minute) } : p)],
    });

    /// <summary>Quem lidera em uma árvore, de manhã, sozinho no serviço e sem ninguém que ensine.</summary>
    private static Colony Cutting(Func<PersonSnapshot, PersonSnapshot> founder, int? riskDay = 1)
    {
        var colony = Village(People, WorkDay, null, r => r with { Risk = Certain.Risk });
        colony.RunUntilTime(WorkDay, 9);
        var tree = colony.Nodes.Where(n => n is { Kind: NodeKind.Tree, Amount: > 4 }).OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        colony.GatherWithFounder(tree.Id);
        colony.RunUntil(() => colony.Founder is { StepTarget: null, Order.Kind: OrderKind.Gather } f && f.Position.DistanceTo(tree.Position) <= 1, 600);
        return With(colony, s => s with
        {
            RiskDay = riskDay,
            LearningDay = 30,
            Tools = [],
            People =
            [
                .. s.People.Select(p => p.IsFounder
                    ? founder(p with { Energy = GameRules.Full, GatherProgress = -2000, Cargo = null, Disposition = null, Crafts = Knowing(100) })
                    : p with { GoalMinutes = new Dictionary<Goal, int>(), Crafts = Knowing(100) }),
            ],
        });
    }

    private static Colony With(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);
}
