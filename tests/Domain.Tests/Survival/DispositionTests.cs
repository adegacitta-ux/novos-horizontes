using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using static NovosHorizontes.Domain.Tests.Survival.VillageTests;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Como cada um acorda, por quê e o que isso muda no dia.</summary>
public class DispositionTests
{
    private const int People = 10;
    private const int Spring = 25;
    private const int Winter = 34;

    private static readonly DispositionRule Rule = TestGame.Rules.Disposition;

    [Fact]
    public void Before_the_group_knows_each_other_every_day_is_the_same()
    {
        var colony = TestGame.Start();
        colony.RunUntilTime(4, 12);
        Assert.False(colony.IsMoodKnown);
        Assert.All(colony.People, p => Assert.Null(p.Disposition));
        Assert.All(colony.ToSnapshot().People, p => Assert.Equal(0, p.Strain));
    }

    [Fact]
    public void Everyone_wakes_in_their_own_way_and_it_changes_from_day_to_day()
    {
        var colony = Village(People);
        colony.RunUntilTime(Spring + 1, 7);
        var first = colony.People.ToDictionary(p => p.Id, p => p.Disposition!);
        Assert.True(first.Values.Select(d => d.BreathPercent).Distinct().Count() > 2, "O mesmo dia não é igual para todos.");
        Assert.All(first.Values, d => Assert.Equal(Spring + 1, d.Day));
        Assert.All(first.Values, d => Assert.InRange(d.BreathPercent, Rule.MinPercent, Rule.MaxPercent));
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Contains(colony.People, p => p.Disposition!.BreathPercent != first[p.Id].BreathPercent);
    }

    [Fact]
    public void What_the_game_already_measures_explains_a_bad_morning()
    {
        var colony = WakeAfter(s => s with
        {
            Health = Rule.UnwellBelow - 500,
            SleptHundredths = 300 * 100,
            Strain = Rule.VerySoreFrom,
            Needs = new Dictionary<NeedKind, Need>(s.Needs) { [NeedKind.Shelter] = new(Rule.ColdBelow - 2000, 0) },
        });
        var person = colony.People[2];
        var amounts = person.Disposition!.Factors.ToDictionary(f => f.Cause, f => f.Amount);
        Assert.Equal(Rule.Weights[DispositionCause.Unwell], amounts[DispositionCause.Unwell]);
        Assert.Equal(Rule.Weights[DispositionCause.WokeCold], amounts[DispositionCause.WokeCold]);
        Assert.Equal(2 * Rule.Weights[DispositionCause.Sore], amounts[DispositionCause.Sore]);
        Assert.True(amounts[DispositionCause.SleptLittle] < Rule.Weights[DispositionCause.SleptLittle], "Quanto menos sono, pior.");
        Assert.Equal(DispositionLevel.Low, colony.DispositionLevelOf(person));
        Assert.Equal(DispositionCause.SleptLittle, person.Disposition.Factors.Where(f => f.Cause is not (DispositionCause.GoodDay or DispositionCause.BadDay)).First().Cause);
    }

    [Fact]
    public void A_whole_night_of_sleep_counts_and_a_home_without_fire_spoils_it()
    {
        var slept = WakeAfter(s => s with { SleptHundredths = 520 * 100 }).People[2].Disposition!;
        Assert.Contains(slept.Factors, f => f.Cause == DispositionCause.SleptWell && f.Amount > 0);

        var colony = Village(17, Winter, s => s with { HearthsDay = Winter - 5, Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = 0 } });
        colony.RunUntilTime(Winter + 1, 7);
        var dark = colony.People.First(p => p.IsAlive && colony.IsHomeDark(p)).Disposition!;
        Assert.Contains(dark.Factors, f => f.Cause == DispositionCause.DarkHome && f.Amount < 0);
        Assert.DoesNotContain(dark.Factors, f => f.Cause is DispositionCause.SleptWell or DispositionCause.SleptLittle);
    }

    [Fact]
    public void Age_and_mood_change_the_breath_but_are_not_counted_twice_in_the_work()
    {
        var old = WakeAfter(s => s with { BirthDay = Spring - (61 * TestGame.Rules.Succession.DaysPerYearOfLife), Stress = 9000 });
        var person = old.People[2];
        Assert.Contains(person.Disposition!.Factors, f => f.Cause == DispositionCause.OldAge);
        Assert.Contains(person.Disposition.Factors, f => f.Cause == DispositionCause.BadMood);
        var extra = person.Disposition.Factors.Where(f => f.Cause is DispositionCause.OldAge or DispositionCause.BadMood).Sum(f => f.Amount);
        Assert.Equal(extra, person.Disposition.BreathPercent - person.Disposition.WorkPercent);
    }

    [Fact]
    public void Who_wakes_well_gets_more_done_and_tires_less()
    {
        var (goodWork, goodBreath) = WoodCutWith(112);
        var (badWork, badBreath) = WoodCutWith(80);
        Assert.True(goodWork > badWork, $"{goodWork} contra {badWork}");
        Assert.True(goodBreath > badBreath, $"{goodBreath} contra {badBreath}");
    }

    [Fact]
    public void Who_wakes_badly_stops_early_only_when_nothing_is_missing_for_the_night()
    {
        foreach (var isMissing in new[] { false, true })
        {
            var colony = Village(People);
            colony.RunUntilTime(Spring, 16);
            colony = With(colony, s => s with
            {
                Stock = isMissing ? new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Water] = 1 } : s.Stock,
                People = [.. s.People.Select(p => p with { Disposition = Of(p.Id == s.People[2].Id ? 75 : 100) })],
            });
            Assert.Equal(!isMissing, colony.HasStoppedEarly(colony.People[2]));
            Assert.False(colony.HasStoppedEarly(colony.People[3]));
            if (!isMissing)
            {
                colony.RunMinutes(65);
                Assert.Null(colony.People[2].Choice);
            }
        }
    }

    [Fact]
    public void The_founder_wakes_like_anyone_but_never_leaves_an_order_early()
    {
        var colony = Village(People);
        colony.RunUntilTime(Spring, 17);
        colony = With(colony, s => s with { People = [.. s.People.Select(p => p with { Disposition = Of(75) })] });
        Assert.True(colony.HasDisposition(colony.Founder));
        Assert.False(colony.HasStoppedEarly(colony.Founder));
    }

    [Fact]
    public void Children_and_saves_without_it_go_on_as_before()
    {
        var colony = Village(People, change: s => s with { People = [.. s.People.Select((p, i) => i == 3 ? p with { BirthDay = Spring - (6 * TestGame.Rules.Succession.DaysPerYearOfLife) } : p)] });
        Assert.All(colony.People, p => Assert.False(colony.HasDisposition(p)));
        Assert.All(colony.People, p => Assert.Equal(DispositionLevel.Common, colony.DispositionLevelOf(p)));
        colony.RunUntilTime(Spring + 1, 7);
        Assert.False(colony.HasDisposition(colony.People[3]));
        Assert.True(colony.HasDisposition(colony.People[2]));
    }

    [Fact]
    public void It_survives_saving_even_in_the_middle_of_the_night()
    {
        var colony = Village(People);
        colony.RunUntilTime(Spring + 1, 2);
        var copy = Reload(colony);
        foreach (var game in new[] { colony, copy })
        {
            game.RunUntilTime(Spring + 1, 9);
        }

        Assert.Equal(colony.People.Select(p => Text(p.Disposition!)), copy.People.Select(p => Text(p.Disposition!)));
        Assert.Equal(colony.People.Select(p => p.Energy), copy.People.Select(p => p.Energy));

        static string Text(Disposition d) => $"{d.Day} {d.WorkPercent} {d.BreathPercent} {string.Join(",", d.Factors.Select(f => $"{f.Cause}{f.Amount}"))}";
    }

    /// <summary>A manhã seguinte de um morador que, às cinco, estava no estado dado.</summary>
    private static Colony WakeAfter(Func<PersonSnapshot, PersonSnapshot> change)
    {
        var colony = Village(People);
        colony.RunUntilTime(Spring + 1, 5);
        colony = With(colony, s => s with { People = [.. s.People.Select((p, i) => i == 2 ? change(p) : p)] });
        colony.RunUntilTime(Spring + 1, 6);
        return colony;
    }

    /// <summary>Quanta madeira sai e quanto fôlego sobra ao fundador depois de uma hora na mesma árvore.</summary>
    private static (int Wood, int Energy) WoodCutWith(int percent)
    {
        var colony = Village(People);
        colony.RunUntilTime(Spring, 9);
        var tree = colony.Nodes.Where(n => n is { Kind: NodeKind.Tree, Amount: > 4 }).OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        colony.GatherWithFounder(tree.Id);
        colony.RunUntil(() => colony.Founder is { StepTarget: null, Order.Kind: OrderKind.Gather } f && f.Position.DistanceTo(tree.Position) <= 1, 600);
        colony = With(colony, s => s with { People = [.. s.People.Select(p => p.IsFounder ? p with { Energy = GameRules.Full, GatherProgress = 0, Cargo = null, Disposition = Of(percent) } : p)] });
        colony.RunMinutes(30);
        var founder = colony.ToSnapshot().People.Single(p => p.IsFounder);
        return (((founder.Cargo?.Amount ?? 0) * 1000) + founder.GatherProgress, founder.Energy);
    }

    private static Disposition Of(int percent) => new(Spring, percent, percent, [new DispositionFactor(percent < 100 ? DispositionCause.BadDay : DispositionCause.GoodDay, percent - 100)]);

    private static Colony With(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);
}
