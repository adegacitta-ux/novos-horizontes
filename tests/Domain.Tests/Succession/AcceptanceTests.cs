using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

public class AcceptanceTests
{
    private static readonly AcceptanceRule Rule = SuccessionData.Rule.Acceptance;
    private static readonly LeadershipChange Calm = new(
        SuccessionKind.ChildSucceeds, HeirAge: 25, HeirBestSkill: 10, WasPrepared: false, WasSudden: false);
    private static readonly Witness Neutral = new(0, 0);

    [Fact]
    public void Friends_support_and_rivals_doubt_the_same_heir()
    {
        Assert.Equal(AcceptanceLevel.Supports, LevelOf(Calm, new(6000, 0)));
        Assert.Equal(AcceptanceLevel.Accepts, LevelOf(Calm, Neutral));
        Assert.Equal(AcceptanceLevel.Doubts, LevelOf(Calm, new(-6000, 0)));
    }

    [Fact]
    public void Preparing_the_heir_wins_people_over()
    {
        var skilled = Calm with { HeirBestSkill = 20 };

        Assert.Equal(AcceptanceLevel.Accepts, LevelOf(skilled, Neutral));
        Assert.Equal(AcceptanceLevel.Supports, LevelOf(skilled with { WasPrepared = true }, Neutral));
    }

    [Fact]
    public void A_sudden_loss_with_an_unready_heir_shakes_the_town()
    {
        Assert.Equal(AcceptanceLevel.Doubts, LevelOf(Calm with { HeirAge = 18, WasSudden = true }, Neutral));
        Assert.Equal(AcceptanceLevel.Doubts, LevelOf(Calm with { Kind = SuccessionKind.GroupMemberSucceeds }, Neutral));
        Assert.Equal(AcceptanceLevel.Accepts, LevelOf(Calm with { Kind = SuccessionKind.Regency }, new(6000, 0)));
    }

    [Fact]
    public void A_sibling_left_out_resents_it_unless_they_are_close()
    {
        Assert.Equal(AcceptanceLevel.Doubts, LevelOf(Calm, new(0, 0, WasPassedOver: true)));
        Assert.Equal(AcceptanceLevel.Accepts, LevelOf(Calm, new(6000, 6000, WasPassedOver: true)));
    }

    [Fact]
    public void Feelings_for_the_old_leader_pass_only_to_the_family()
    {
        Assert.Contains(FactorsOf(Calm, new(0, 6000)), f => f.Cause == AcceptanceCause.LikedLeader);
        Assert.DoesNotContain(
            FactorsOf(Calm with { Kind = SuccessionKind.GroupMemberSucceeds }, new(0, 6000)),
            f => f.Cause == AcceptanceCause.LikedLeader);
    }

    [Fact]
    public void Reasons_go_from_the_best_to_the_worst()
    {
        var factors = FactorsOf(Calm with { WasPrepared = true, HeirAge = 18 }, new(6000, -6000, WasPassedOver: true));

        Assert.Equal(AcceptanceCause.LikesHeir, factors[0].Cause);
        Assert.Equal(AcceptanceCause.PassedOver, factors[^1].Cause);
    }

    [Theory]
    [InlineData(SuccessionKind.ChildSucceeds, AcceptanceLevel.Supports, 90, 80)]
    [InlineData(SuccessionKind.ChildSucceeds, AcceptanceLevel.Accepts, 10, 30)]
    [InlineData(SuccessionKind.ChildSucceeds, AcceptanceLevel.Doubts, 90, 55)]
    [InlineData(SuccessionKind.GroupMemberSucceeds, AcceptanceLevel.Doubts, 90, 20)]
    [InlineData(SuccessionKind.Regency, AcceptanceLevel.Accepts, 10, 35)]
    public void The_family_inherits_part_of_the_name_the_leader_left(
        SuccessionKind kind, AcceptanceLevel level, int former, int expected) =>
        Assert.Equal(expected, Acceptance.StartingTrust(Rule, kind, level, former));

    private static IReadOnlyList<AcceptanceFactor> FactorsOf(LeadershipChange change, Witness witness) =>
        Acceptance.FactorsOf(Rule, change, witness);

    private static AcceptanceLevel LevelOf(LeadershipChange change, Witness witness) =>
        Acceptance.LevelOf(Rule, FactorsOf(change, witness));
}
