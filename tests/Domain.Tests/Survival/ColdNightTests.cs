using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A noite mais fria do primeiro inverno cobra o que foi feito antes dela, e só pergunta se faltar algo.</summary>
public class ColdNightTests
{
    private const int Bento = 3;
    private static readonly ColdNightRule Rule = TestGame.Rules.ColdNight;
    private static readonly int Day = (TestGame.Rules.DaysPerSeason * 3) + Rule.DayOfWinter;

    [Fact]
    public void The_wind_warns_the_day_before()
    {
        var colony = WinterTests.PlayUntilWinter(1, hasFirewood: true, hasCoats: false);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ColdNightNear), 2 * GameTime.MinutesPerDay);
        Assert.Equal((Day - 1, Rule.WarningHour), (colony.Time.Day, colony.Time.Hour));
        Assert.Null(colony.ColdNight);
    }

    [Fact]
    public void It_is_the_coldest_night_of_the_winter_in_any_game()
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, seed);
            var winter = (TestGame.Rules.DaysPerSeason * 3) + 1;
            var nights = Enumerable.Range(winter, TestGame.Rules.DaysPerSeason)
                .ToDictionary(d => d, d => At(colony, d).LowestTemperatureAhead);
            Assert.Equal(Day, nights.MinBy(n => n.Value).Key);
        }
    }

    [Fact]
    public void A_prepared_village_sleeps_warm_and_is_asked_nothing()
    {
        var colony = Due(coats: [1, 2, 3, 4]);
        Assert.Empty(colony.ColdNight!.WithoutCoat);
        Assert.False(colony.ColdNight.IsWoodShort || colony.ColdNight.IsFoodShort);
        Assert.Empty(colony.ColdNightOptions);
        Assert.Equal(CommandResult.Ok, colony.FaceColdNight(ColdNightChoice.AsWeAre));
        Assert.Null(colony.ColdNight.Choice);

        var night = Dawn(colony);
        Assert.Empty(night.Chilled);
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.ColdNight);
    }

    [Fact]
    public void Whoever_has_no_coat_loses_all_warmth_and_wakes_up_weak()
    {
        var bare = Due(coats: []);
        var dressed = Due(coats: [1, 2, 3, 4]);
        bare.FaceColdNight(ColdNightChoice.AsWeAre);
        dressed.FaceColdNight(ColdNightChoice.AsWeAre);
        Assert.Equal(4, Dawn(bare).Chilled.Count);
        Dawn(dressed);
        Assert.All(bare.People, p =>
        {
            Assert.InRange(p.Health, GameRules.Full / 2, GameRules.Full - 200);
            Assert.True(p.Health < dressed.FindPerson(p.Id)!.Health && p.Energy < dressed.FindPerson(p.Id)!.Energy);
        });
    }

    [Fact]
    public void Bento_can_give_his_coat_and_takes_the_cold_in_their_place()
    {
        var colony = Due(coats: [1, 3, 4]);
        Assert.Equal(
            [ColdNightChoice.GiftedCoat, ColdNightChoice.LeaderCoat, ColdNightChoice.HighFire, ColdNightChoice.AsWeAre], colony.ColdNightOptions);
        Assert.Equal(Bento, colony.CoatGiver!.Id);
        var affinity = colony.BondBetween(colony.FindPerson(2)!, colony.FindPerson(Bento)!)?.Affinity ?? 0;
        Assert.Equal(CommandResult.Ok, colony.FaceColdNight(ColdNightChoice.GiftedCoat));
        Assert.True(colony.HasCoat(colony.FindPerson(2)!));
        Assert.False(colony.HasCoat(colony.FindPerson(Bento)!));
        Assert.Equal(affinity + Rule.Gratitude, colony.BondBetween(colony.FindPerson(2)!, colony.FindPerson(Bento)!)!.Affinity);

        Assert.Equal([Bento], Dawn(colony).Chilled);
        Assert.True(colony.HasCoat(colony.FindPerson(Bento)!), "De manhã a roupa volta para quem a cedeu.");
        Assert.False(colony.HasCoat(colony.FindPerson(2)!));
    }

    [Fact]
    public void The_leader_can_go_cold_instead()
    {
        var colony = Due(coats: [1, 3, 4]);
        colony.FaceColdNight(ColdNightChoice.LeaderCoat);
        Assert.Equal([colony.Founder.Id], Dawn(colony).Chilled);
    }

    [Fact]
    public void A_high_fire_costs_firewood_and_holds_back_the_cold()
    {
        var colony = Due(coats: []);
        var wood = colony.Stock[ResourceKind.Wood];
        colony.FaceColdNight(ColdNightChoice.HighFire);
        Assert.Equal(wood - Rule.HighFireWood, colony.Stock[ResourceKind.Wood]);
        Assert.True(Dawn(colony).Chilled.Count < 4);

        var poor = Due(coats: [], wood: Rule.HighFireWood - 1);
        Assert.Empty(poor.ColdNightOptions);
        Assert.Equal(CommandResult.InvalidTarget, poor.FaceColdNight(ColdNightChoice.HighFire));
    }

    [Theory]
    [InlineData(ColdNightChoice.FeedTheWeak)]
    [InlineData(ColdNightChoice.FeedTheAble)]
    public void With_too_little_food_half_the_group_eats_first(ColdNightChoice choice)
    {
        var colony = Due(coats: [1, 3, 4], food: 4);
        Assert.True(colony.ColdNight!.IsFoodShort);
        Assert.Equal([ColdNightChoice.FeedTheWeak, ColdNightChoice.FeedTheAble, ColdNightChoice.AsWeAre], colony.ColdNightOptions);
        colony.FaceColdNight(choice);
        var fed = colony.ColdNight.FedFirst;
        Assert.Equal(2, fed.Count);

        // Com a comida em jogo, Bento cede a roupa sem ninguém pedir.
        Assert.Equal(Bento, colony.ColdNight.GiverId);

        var before = colony.People.ToDictionary(p => p.Id, p => p.GetNeed(NeedKind.Food).Value);
        while (colony.IsNight)
        {
            colony.Tick();
            foreach (var person in colony.People.Where(p => !fed.Contains(p.Id)))
            {
                Assert.True(person.GetNeed(NeedKind.Food).Value <= before[person.Id], "Quem espera não come durante a noite.");
                before[person.Id] = person.GetNeed(NeedKind.Food).Value;
            }
        }
    }

    [Fact]
    public void Without_an_answer_each_one_keeps_what_they_have()
    {
        var colony = Due(coats: [1, 3, 4]);
        var night = Dawn(colony);
        Assert.False(colony.IsColdNightDue);
        Assert.Null(night.Choice);
        Assert.Equal([2], night.Chilled);
        Assert.Equal(CommandResult.InvalidTarget, colony.FaceColdNight(ColdNightChoice.AsWeAre));
    }

    [Fact]
    public void The_night_goes_on_the_same_after_a_save()
    {
        var colony = Due(coats: [1, 3, 4]);
        var asked = Reload(colony);
        Assert.True(asked.IsColdNightDue);
        colony.FaceColdNight(ColdNightChoice.GiftedCoat);
        var loaded = Reload(colony);
        Dawn(colony);
        Dawn(loaded);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void The_guide_speaks_of_coats_while_there_is_time_to_sew_them()
    {
        var colony = WinterTests.PlayUntilWinter(1, hasFirewood: true, hasCoats: false);
        var snapshot = colony.ToSnapshot();
        var autumn = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, snapshot with
        {
            Tools = [new ToolSnapshot(900, ToolKind.Axe, 50, null), new ToolSnapshot(901, ToolKind.Bucket, 50, null), new ToolSnapshot(902, ToolKind.FishingRod, TestGame.Rules.Tools[ToolKind.FishingRod].Uses, null)],
            Stock = new Dictionary<ResourceKind, int>(snapshot.Stock) { [ResourceKind.Hide] = 6 },
        });
        Assert.Equal(ObjectiveKind.CraftCoat, Guide.Next(autumn)?.Kind);
    }

    private static Colony At(Colony colony, int day) => Colony.FromSnapshot(
        TestGame.Rules, TestGame.Map, colony.ToSnapshot() with { Minute = ((day - 1L) * GameTime.MinutesPerDay) + (20 * 60) });

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);

    private static ColdNight Dawn(Colony colony)
    {
        colony.RunUntil(() => colony.ColdNight?.EndedAt is not null, GameTime.MinutesPerDay);
        Assert.NotNull(colony.ColdNight!.EndedAt);
        return colony.ColdNight;
    }

    /// <summary>A noite mais fria, com a vila recolhida e só as roupas pedidas.</summary>
    private static Colony Due(int[] coats, int wood = 60, int food = 100)
    {
        var colony = WinterTests.PlayUntilWinter(1, hasFirewood: true, hasCoats: false);
        while (colony.Time is not { Hour: 20, Minute: 30 } || colony.Time.Day != Day)
        {
            if (colony.PendingDilemma is not null)
            {
                colony.Decide(DilemmaChoice.EatWell);
            }

            colony.Tick();
        }

        var snapshot = colony.ToSnapshot();
        var people = snapshot.People.Select(p => p with
        {
            Health = GameRules.Full,
            Needs = p.Needs.ToDictionary(n => n.Key, n => new Need(GameRules.Full * 9 / 10, 0)),
        });
        var ready = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, snapshot with
        {
            People = [.. people],
            Stock = new Dictionary<ResourceKind, int>(snapshot.Stock) { [ResourceKind.Wood] = wood, [ResourceKind.Food] = food, [ResourceKind.Water] = 60 },
            Tools = [.. snapshot.Tools!.Where(t => t.Kind != ToolKind.Coat), .. coats.Select((id, i) => new ToolSnapshot(900 + i, ToolKind.Coat, 0, id))],
        }, TestGame.Scenario);
        ready.RunUntil(() => ready.IsColdNightDue, 60);
        Assert.True(ready.IsColdNightDue);
        return ready;
    }
}
