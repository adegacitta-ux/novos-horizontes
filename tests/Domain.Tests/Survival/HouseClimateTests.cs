using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O clima de cada casa e a rivalidade que só nasce de um fato.</summary>
public class HouseClimateTests
{
    [Fact]
    public void Who_does_not_get_along_only_avoids_each_other_until_something_happens()
    {
        var colony = With(new Bond(2, 3, -GameRules.Full));

        // Passa do meio-dia, quando as relações mudam.
        colony.RunMinutes(4 * 60);

        Assert.Null(BondOf(colony, 2, 3).Grievance);
        Assert.Equal(BondKind.None, BondOf(colony, 2, 3).Kind);
    }

    [Fact]
    public void A_rivalry_carries_its_fact_to_the_notice_the_chronicle_and_the_save()
    {
        var fact = new Grievance(GrievanceKind.KeptTool, 19 * GameTime.MinutesPerDay, 3, ToolKind.Axe);
        var colony = With(new Bond(2, 3, -GameRules.Full, BondKind.None, fact));
        Assert.Single(colony.GrudgesOf(colony.FindPerson(2)!));
        colony.RunUntil(() => BondOf(colony, 2, 3).Kind == BondKind.Rivals, GameTime.MinutesPerDay);

        Assert.Equal(fact, BondOf(colony, 2, 3).Grievance);
        Assert.Empty(colony.GrudgesOf(colony.FindPerson(2)!));
        Assert.Equal(fact, Assert.Single(colony.Events, e => e.Kind == EventKind.BondFormed && e.Bond == BondKind.Rivals).Grievance);
        var loaded = Reload(colony);
        Assert.Equal(fact, BondOf(loaded, 2, 3).Grievance);
        Assert.Equal(fact, Assert.Single(loaded.Chronicle, e => e.Kind == ChronicleKind.Rivals).Grievance);
    }

    [Fact]
    public void A_rivalry_from_an_older_game_goes_on_without_a_fact()
    {
        var colony = With(new Bond(2, 3, -GameRules.Full, BondKind.Rivals));
        colony.RunMinutes(10);

        Assert.Equal(BondKind.Rivals, BondOf(colony, 2, 3).Kind);
    }

    [Fact]
    public void A_theft_is_resented_by_one_person_who_does_not_get_along_with_the_thief()
    {
        var isSeen = false;
        for (var seed = 0; seed < 12; seed++)
        {
            var colony = WithTheft(seed, BondKind.None);
            var grudges = colony.Bonds.Where(b => b.Grievance?.Kind == GrievanceKind.Theft).ToList();
            Assert.True(grudges.Count <= 1);
            if (grudges is not [var grudge])
            {
                continue;
            }

            isSeen = true;
            Assert.Equal(colony.Thief!.Id, grudge.Grievance!.ById);
            Assert.True(grudge.Has(colony.Thief.Id));
            Assert.Equal(colony.Time.Day, new GameTime(grudge.Grievance.Minute).Day);

            // Amigos deixam passar o mesmo fato, na mesma partida.
            Assert.DoesNotContain(WithTheft(seed, BondKind.Friends).Bonds, b => b.Grievance?.Kind == GrievanceKind.Theft);
        }

        Assert.True(isSeen);
    }

    [Theory]
    [InlineData(GrievanceKind.BrokenTool)]
    [InlineData(GrievanceKind.KeptTool)]
    [InlineData(GrievanceKind.RestedInNeed)]
    [InlineData(GrievanceKind.AteWhileHungry)]
    public void What_happens_at_work_and_at_the_table_can_be_resented(GrievanceKind kind)
    {
        for (var seed = 0; seed < 12; seed++)
        {
            var colony = CommunityTests.Start(day: 20, change: s => Around(kind, s) with { Seed = seed });
            for (var minute = 0; minute < 8 * 60; minute++)
            {
                colony.Tick();
                if (colony.Bonds.FirstOrDefault(b => b.Grievance?.Kind == kind) is { } bond)
                {
                    Assert.True(bond.Has(bond.Grievance!.ById));
                    Assert.Equal(colony.Time.TotalMinutes, bond.Grievance.Minute, 1.0);
                    return;
                }
            }
        }

        Assert.Fail("Em doze partidas, ninguém guardou essa mágoa.");
    }

    [Fact]
    public void The_same_kind_of_fact_does_not_repeat_every_week()
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var colony = CommunityTests.Start(day: 20, change: s => s with { Seed = seed });
            var seen = new HashSet<Grievance>();
            for (var hour = 0; hour < 12 * 24; hour++)
            {
                colony.RunMinutes(60);
                seen.UnionWith(colony.Bonds.Where(b => b.Grievance is not null).Select(b => b.Grievance!));
            }

            foreach (var kind in seen.GroupBy(f => f.Kind))
            {
                var days = kind.Select(f => new GameTime(f.Minute).Day).Order().ToList();
                Assert.All(days.Zip(days.Skip(1)), pair => Assert.True(pair.Second - pair.First >= colony.Rules.Mood.GrievanceRepeatDays));
            }
        }
    }

    [Fact]
    public void A_house_shows_its_worst_member_the_cause_and_since_when()
    {
        var punishedAt = (18 * GameTime.MinutesPerDay) + 600L;
        var colony = CommunityTests.Start(day: 20, change: s => s with
        {
            People = [.. s.People.Select(p => p with { Stress = p.Id == 3 ? 7000 : 500, PunishedAt = p.Id == 3 ? punishedAt : null })],
        });
        colony.RunMinutes(61);

        var first = colony.HouseClimates[0];
        Assert.Equal(3, first.Person.Id);
        Assert.True(first.Level is MoodLevel.Tense or MoodLevel.Stressed);
        Assert.Equal(MoodCause.Punished, first.Feeling!.Cause);
        Assert.Equal(punishedAt, first.Feeling.Since);
        Assert.Equal(colony.People.Count(p => p.IsAlive), colony.HouseClimates.Sum(c => c.House.Members.Count(m => m.IsAlive)));
        Assert.Equal(first.Feeling, Reload(colony).HouseClimates[0].Feeling);
    }

    [Fact]
    public void Hunger_comes_before_any_mood()
    {
        var colony = CommunityTests.Start(day: 20, change: s => s with
        {
            People = [.. s.People.Select(p => p.Id switch
            {
                2 => p with { Stress = 100, Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Food] = new Need(0, 0) } },
                3 => p with { Stress = 9500 },
                _ => p,
            })],
        });

        Assert.Equal((2, HouseTrouble.Hunger), (colony.HouseClimates[0].Person.Id, colony.HouseClimates[0].Trouble));
        Assert.Equal(3, colony.HouseClimates[1].Person.Id);
    }

    [Fact]
    public void Who_leads_alone_has_a_house_with_a_mood()
    {
        var colony = CommunityTests.Start(day: 20);

        Assert.Equal(colony.MoodOf(colony.Founder), colony.ClimateOf(colony.HouseOf(colony.Founder)).Level);
    }

    [Fact]
    public void The_cause_does_not_swing_back_and_forth()
    {
        var colony = CommunityTests.Start(day: 20);
        var ana = colony.People[1];
        var changes = 0;
        Feeling? last = null;
        for (var hour = 0; hour < 5 * 24; hour++)
        {
            colony.RunMinutes(60);
            changes += last is not null && (last.Cause, last.PersonId) != (ana.Feeling!.Cause, ana.Feeling.PersonId) ? 1 : 0;
            last = ana.Feeling;
        }

        Assert.True(changes <= 10, $"A causa mudou {changes} vezes em cinco dias.");
    }

    /// <summary>Uma manhã em que o fato pedido tem tudo para acontecer.</summary>
    private static ColonySnapshot Around(GrievanceKind kind, ColonySnapshot s)
    {
        var stock = s.Stock.ToDictionary(r => r.Key, r => r.Value);
        switch (kind)
        {
            case GrievanceKind.BrokenTool or GrievanceKind.KeptTool:
                stock[ResourceKind.Wood] = 0;
                return s with { Stock = stock, Tools = [new ToolSnapshot(900, ToolKind.Axe, kind == GrievanceKind.BrokenTool ? 1 : 50)] };
            case GrievanceKind.RestedInNeed:
                stock[ResourceKind.Water] = 0;
                return s with { Stock = stock, People = [.. s.People.Select(p => p.Id == 2 ? p with { Stress = GameRules.Full, Leisure = 0 } : p)] };
            default:
                stock[ResourceKind.Food] = 0;
                return s with
                {
                    Stock = stock,
                    Minute = s.Minute + 55,
                    People = [.. s.People.Select(p => p with { Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Food] = new Need(p.Id == 2 ? 0 : GameRules.Full, 0) } })],
                };
        }
    }

    private static Bond BondOf(Colony colony, int one, int other) => colony.Bonds.Single(b => b.Has(one) && b.Has(other));

    private static Colony With(Bond bond) => CommunityTests.Start(day: 20, change: s => s with { Bonds = [bond] });

    private static Colony WithTheft(int seed, BondKind kind)
    {
        var colony = CommunityTests.Start(day: 28, change: s => s with
        {
            Seed = seed,
            People = [.. s.People.Select(p => p with { Stress = p.Id == 3 ? 9000 : 2000, Trust = p.Id == 3 ? 20 : 50 })],
            Bonds = [.. s.People.Where(p => p.Id != 3).Select(p => new Bond(p.Id, 3, kind == BondKind.Friends ? GameRules.Full : 0, kind))],
        });
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.Theft, 300);
        return colony;
    }

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
