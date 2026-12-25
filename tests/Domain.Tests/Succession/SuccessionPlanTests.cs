using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

public class SuccessionPlanTests
{
    private static readonly Successor Partner = new(2, 50, Kinship.Unrelated, 9000);
    private static readonly Successor Friend = new(3, 40, Kinship.Unrelated, 12000);
    private static readonly Successor Eldest = new(4, 24, Kinship.Child, -2000);
    private static readonly Successor Younger = new(5, 19, Kinship.Child, 8000);
    private static readonly Successor Boy = new(6, 9, Kinship.Child, 0);
    private static readonly Successor Girl = new(7, 14, Kinship.Child, 0);
    private static readonly Successor Nephew = new(8, 30, Kinship.Relative, 100);

    [Fact]
    public void The_player_chooses_among_the_grown_children()
    {
        var plan = Plan([Partner, Friend, Eldest, Younger, Boy]);

        Assert.Equal(SuccessionKind.ChildSucceeds, plan.Kind);
        Assert.Equal([Younger, Eldest], plan.Candidates);
        Assert.True(plan.IsPlayersChoice);
        Assert.Null(plan.FutureHeirId);
    }

    [Fact]
    public void The_named_heir_comes_first_if_grown()
    {
        Assert.Equal(Eldest, Plan([Eldest, Younger], named: Eldest.PersonId).Candidates[0]);
        Assert.Equal([Eldest], Plan([Eldest, Girl], named: Girl.PersonId).Candidates);
    }

    [Fact]
    public void An_only_child_needs_no_choice() => Assert.False(Plan([Friend, Eldest]).IsPlayersChoice);

    [Fact]
    public void Someone_looks_after_the_town_until_the_child_grows()
    {
        var plan = Plan([Partner, Friend, Boy, Girl]);

        Assert.Equal(SuccessionKind.Regency, plan.Kind);
        Assert.Equal([Friend], plan.Candidates);
        Assert.Equal(Girl.PersonId, plan.FutureHeirId);
        Assert.False(plan.IsPlayersChoice);
        Assert.Equal(Boy.PersonId, Plan([Friend, Boy, Girl], named: Boy.PersonId).FutureHeirId);
        Assert.Equal([Nephew], Plan([Friend, Boy, Nephew]).Candidates);
    }

    [Fact]
    public void Without_children_the_family_comes_before_the_group()
    {
        Assert.Equal(SuccessionKind.RelativeSucceeds, Plan([Friend, Nephew]).Kind);

        var group = Plan([Partner, Friend]);
        Assert.Equal(SuccessionKind.GroupMemberSucceeds, group.Kind);
        Assert.Equal([Friend], group.Candidates);
    }

    [Fact]
    public void The_town_only_ends_without_anyone_able_to_lead()
    {
        Assert.Equal(SuccessionKind.Nobody, Plan([]).Kind);
        Assert.Equal(SuccessionKind.Nobody, Plan([Boy]).Kind);

        var orphans = Plan([Boy, Girl]);
        Assert.Equal((SuccessionKind.ChildSucceeds, Girl), (orphans.Kind, orphans.Candidates[0]));
    }

    private static SuccessionPlan Plan(Successor[] residents, int? named = null) =>
        SuccessionPlan.For(SuccessionData.Rule, residents, named);
}
