using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

public class NeedsTests
{
    [Fact]
    public void Challenges_start_one_at_a_time_after_a_warning()
    {
        var colony = TestGame.Start();
        Assert.True(colony.IsNeedActive(NeedKind.Water));
        Assert.False(colony.IsNeedKnown(NeedKind.Food));
        Assert.Equal(CommandResult.NotAvailableYet, colony.Assign(2, Assignment.Food));

        colony.RunUntilTime(1, 12);
        Assert.True(colony.IsNeedKnown(NeedKind.Food));
        Assert.False(colony.IsNeedActive(NeedKind.Food));
        Assert.Equal(GameRules.Full, colony.Founder.GetNeed(NeedKind.Food).Value);
        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Food));

        colony.RunUntilTime(2, 6);
        Assert.True(colony.IsNeedActive(NeedKind.Food));
        Assert.False(colony.IsNeedKnown(NeedKind.Shelter));
    }

    [Fact]
    public void Everyone_consumes_from_the_shared_stock()
    {
        var colony = TestGame.Start();
        colony.StayWithFounder();
        colony.RunMinutes(700);

        Assert.True(colony.Stock[ResourceKind.Water] < TestGame.Scenario.Stock[ResourceKind.Water]);
        Assert.All(colony.People, p => Assert.True(p.GetNeed(NeedKind.Water).Value > 5000));
    }

    [Fact]
    public void Ignored_thirst_kills_and_the_report_says_why()
    {
        var colony = TestGame.Start();
        colony.StayWithFounder();
        colony.RunUntil(() => colony.GetAlerts().Any(a => a.Kind == AlertKind.PersonInDanger), 20_000);
        Assert.Contains(
            colony.GetAlerts(), a => a.Kind == AlertKind.OutOfStock && a.Resource == ResourceKind.Water);

        colony.RunUntil(() => !colony.Founder.IsAlive, 20_000);

        Assert.Equal(NeedKind.Water, colony.Founder.DeathCause);
        Assert.Contains(
            colony.Events,
            e => e is { Kind: EventKind.PersonDied, PersonId: 1, Need: NeedKind.Water });
        var time = colony.Time;
        colony.Tick();
        Assert.Equal(time, colony.Time);
        Assert.Equal(CommandResult.GameOver, colony.MoveFounder(colony.Camp));
    }

    [Fact]
    public void A_person_counts_as_inside_only_in_the_finished_tent_they_live_in()
    {
        var colony = TestGame.StartWithWood();
        colony.Place(BuildingKind.Tent, new(19, 21));
        var tent = colony.Buildings[0];
        colony.UseBuildingWithFounder(tent.Id);
        Assert.False(colony.IsInTent(colony.Founder));
        while (!tent.IsComplete)
        {
            colony.Tick();
        }

        colony.UseBuildingWithFounder(tent.Id);
        colony.RunMinutes(60);
        Assert.True(colony.IsInTent(colony.Founder));
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(18, 23)));
        colony.RunMinutes(60);
        Assert.False(colony.IsInTent(colony.Founder));
    }

    [Fact]
    public void Nights_only_hurt_people_without_shelter()
    {
        var colony = TestGame.StartWithWood();
        colony.Place(BuildingKind.Tent, new(19, 21));
        colony.UseBuildingWithFounder(colony.Buildings[0].Id);
        colony.Assign(2, Assignment.Water);
        colony.Assign(3, Assignment.Water);
        colony.Assign(4, Assignment.Water);
        colony.RunUntilTime(2, 0);
        Assert.All(colony.People, p => Assert.Equal(GameRules.Full, p.GetNeed(NeedKind.Shelter).Value));
        colony.Assign(3, Assignment.Food);

        colony.RunUntilTime(4, 12);
        var bento = colony.People[2];
        colony.Demolish(colony.TentOf(bento)!.Id);
        colony.RunUntilTime(4, 23);
        colony.RunMinutes(59);

        // Quem perdeu a barraca monta outra na mesma tarde; ninguém passa a noite fora.
        Assert.All(colony.People, p => Assert.True(p.GetNeed(NeedKind.Shelter).Value > 9000, p.Name));

        colony.Demolish(colony.TentOf(bento)!.Id);
        colony.RunMinutes(4 * 60);
        Assert.True(bento.GetNeed(NeedKind.Shelter).Value < 9000);
        Assert.True(colony.Founder.GetNeed(NeedKind.Shelter).Value > 9000);
    }

    [Fact]
    public void Founder_ages_with_time()
    {
        // O fundador completa mais um ano no segundo dia.
        var start = TestGame.Start().ToSnapshot();
        var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, start with
        {
            People = [.. start.People.Select(p => p with { BirthDay = p.BirthDay + 1 - TestGame.Rules.Succession.DaysPerYearOfLife })],
        }, TestGame.Scenario);
        var age = colony.AgeOf(colony.Founder);

        colony.RunUntilTime(2, 0);

        Assert.Equal(age + 1, colony.AgeOf(colony.Founder));
    }
}
