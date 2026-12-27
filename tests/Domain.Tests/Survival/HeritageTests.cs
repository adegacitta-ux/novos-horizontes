using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class HeritageTests
{
    private const int Today = 40;
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Child = 90;

    [Fact]
    public void The_new_leader_answers_the_promise_once_on_a_calm_evening()
    {
        var colony = Inherited(VowKind.Table);
        Assert.False(colony.IsVowTurnDue);
        WaitFor(colony, () => colony.IsVowTurnDue, 4 * GameTime.MinutesPerDay);
        Assert.True(colony.IsVowTurnDue);
        Assert.Equal([VowTurnKind.Kept, VowTurnKind.Adapted, VowTurnKind.Abandoned], colony.VowTurnOptions);

        Assert.Equal(CommandResult.Ok, colony.AnswerVow(VowTurnKind.Kept));
        Assert.Equal(VowState.Standing, colony.Vow!.State);
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.VowInherited && l.PersonId == Ana);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.False(colony.IsVowTurnDue);
        Assert.Equal(CommandResult.InvalidTarget, colony.AnswerVow(VowTurnKind.Kept));
    }

    [Fact]
    public void Who_made_the_promise_and_who_only_keeps_the_seat_are_not_asked()
    {
        var author = Inherited(VowKind.Table, s => s with { Vow = s.Vow! with { PersonId = Ana } });
        var regent = Inherited(VowKind.Table, s => s with { Terms = [s.Terms[0], s.Terms[1] with { How = SuccessionKind.Regency }], People = [.. s.People, NewChild(s, 8)], HeirId = Child });
        foreach (var colony in new[] { author, regent })
        {
            colony.RunMinutes(3 * GameTime.MinutesPerDay);
            Assert.False(colony.IsVowTurnDue);
        }
    }

    [Fact]
    public void Letting_it_go_costs_less_than_breaking_it_and_the_next_heir_is_not_asked_again()
    {
        var (colony, before) = Asked(VowKind.Table);
        var rule = colony.Rules.Heritage;
        colony.AnswerVow(VowTurnKind.Abandoned);
        Assert.Equal(VowState.Abandoned, colony.Vow!.State);
        Assert.Null(colony.Vow.BrokenAt);
        Assert.All(before, b => Assert.InRange(b.Value - colony.FindPerson(b.Key)!.Trust, 1, rule.AbandonedTrustOfTouched));
        Assert.True(rule.AbandonedTrust < colony.Rules.Vow.BrokenTrust && rule.AbandonedTrustOfTouched < colony.Rules.Vow.BrokenTrustOfTouched);
        Assert.Empty(colony.VowTurnOptions);
    }

    [Fact]
    public void Without_a_tree_standing_the_promise_is_impossible_and_nobody_is_blamed()
    {
        var colony = Inherited(VowKind.Forest, s => s with
        {
            Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.Tree ? n with { Amount = 0 } : n)],
            IsVowTurnDue = true,
        });
        Assert.Equal([VowTurnKind.Impossible], colony.VowTurnOptions);
        var before = Trusts(colony);
        Assert.Equal(CommandResult.Ok, colony.AnswerVow(VowTurnKind.Impossible));
        Assert.Equal(VowState.Impossible, colony.Vow!.State);
        Assert.Equal(before, Trusts(colony));
    }

    [Fact]
    public void The_adapted_forest_allows_cutting_until_half_of_it_is_gone()
    {
        var (colony, _) = Asked(VowKind.Forest);
        var standing = colony.StandingTrees;
        colony.AnswerVow(VowTurnKind.Adapted);
        Assert.Equal(standing / 2, colony.VowTreeFloor);
        colony.Tick();
        Assert.Equal(VowState.Standing, colony.Vow!.State);

        var trees = colony.Nodes.Where(n => n.Kind == NodeKind.Tree && n.Amount > 0).Select(n => n.Id).Take(standing - (standing / 2) + 1).ToHashSet();
        var cut = Load(colony.ToSnapshot() is var s ? s with { Nodes = [.. s.Nodes.Select(n => trees.Contains(n.Id) ? n with { Amount = 0 } : n)] } : s, colony);
        cut.Tick();
        Assert.Equal(cut.StandingTrees < cut.VowTreeFloor ? VowState.Broken : VowState.Standing, cut.Vow!.State);
        Assert.Equal(VowState.Broken, cut.Vow.State);
    }

    [Theory]
    [InlineData(20, VowState.Standing)]
    [InlineData(100, VowState.Broken)]
    public void The_adapted_door_may_close_only_when_there_is_no_food_to_share(int food, VowState expected)
    {
        var colony = Inherited(VowKind.OpenDoor, s => s with
        {
            Vow = s.Vow! with { Turns = [new VowTurn(VowTurnKind.Adapted, s.Minute, Ana)] },
            PendingDilemma = DilemmaKind.Castaways,
            Decisions = [.. s.Decisions.Where(d => d.Dilemma != DilemmaKind.Castaways)],
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Food] = food },
        });
        Assert.Equal(expected == VowState.Broken, colony.IsDoorPromised);
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.Refuse));
        Assert.Equal(expected, colony.Vow!.State);
    }

    [Fact]
    public void The_adapted_wreck_gives_its_planks_and_the_word_still_stands()
    {
        var (colony, _) = Asked(VowKind.Wreck);
        colony.AnswerVow(VowTurnKind.Adapted);
        Assert.Equal(CommandResult.Ok, colony.BreakWreck());
        Assert.Equal(VowState.Standing, colony.Vow!.State);
    }

    [Theory]
    [InlineData(NeedKind.Food, VowKind.Table, ConvictionKind.Hunger, VowTurnKind.Kept)]
    [InlineData(NeedKind.Food, VowKind.OpenDoor, ConvictionKind.Hunger, VowTurnKind.Adapted)]
    public void An_opinion_points_to_what_the_person_lived(NeedKind cause, VowKind vow, ConvictionKind expected, VowTurnKind leaning)
    {
        var colony = Inherited(vow, s => s with
        {
            People = [.. s.People, NewChild(s, 6) with { DiedAt = 20 * GameTime.MinutesPerDay, DeathCause = cause }],
            Vow = s.Vow! with { Minute = 30 * GameTime.MinutesPerDay },
        });
        var opinion = colony.OpinionOf(colony.FindPerson(Ana)!)!;
        Assert.Equal((leaning, expected, Child), (opinion.Leaning, opinion.Cause.Kind, opinion.Cause.OtherId));
        Assert.NotNull(colony.ConvictionBehind(colony.FindPerson(Ana)!, ProposalReason.LeanWinter));
        Assert.Null(colony.OpinionOf(colony.FindPerson(Founder)!));
    }

    [Fact]
    public void Acting_as_one_thinks_halves_the_loss_and_acting_against_it_halves_the_gain()
    {
        int Change(BondKind bond, VowTurnKind turn)
        {
            var (colony, before) = Asked(VowKind.Table, s => s with { Bonds = [.. s.Bonds.Where(b => !(b.Has(Ana) && b.Has(Founder))), new Bond(Founder, Ana, 9000, bond)] });
            colony.AnswerVow(turn);
            return colony.FindPerson(Bento)!.Trust - before[Bento];
        }

        Assert.True(Change(BondKind.Rivals, VowTurnKind.Abandoned) > Change(BondKind.Friends, VowTurnKind.Abandoned));
        Assert.True(Change(BondKind.Rivals, VowTurnKind.Kept) < Change(BondKind.Friends, VowTurnKind.Kept));
    }

    [Fact]
    public void Family_values_count_facts_on_both_sides_and_say_nothing_without_them()
    {
        var colony = Inherited(VowKind.Table, s => s with
        {
            Decisions = [new Decision(DilemmaKind.Castaways, DilemmaChoice.GiveFood, 12 * GameTime.MinutesPerDay), new Decision(DilemmaKind.Forest, DilemmaChoice.CutForest, 20 * GameTime.MinutesPerDay)],
            Chronicle = [],
            TurnedAway = [22 * GameTime.MinutesPerDay],
        });
        Assert.Equal(
            [new ValueRecord(FamilyValue.Hospitality, 1, 1, 23), new ValueRecord(FamilyValue.Forest, 0, 1, 21), new ValueRecord(FamilyValue.Sharing, 1, 0, 13)],
            colony.FamilyValues);
        Assert.False(colony.IsKnownFor(FamilyValue.Sharing));
        Assert.Empty(Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Landing, 3).FamilyValues);
    }

    [Fact]
    public void A_child_asks_only_when_the_village_has_something_to_hide()
    {
        var unknowing = WithChild(5, knows: false);
        var tooYoung = WithChild(3);
        foreach (var colony in new[] { unknowing, tooYoung })
        {
            colony.RunMinutes(2 * GameTime.MinutesPerDay);
            Assert.False(colony.IsTaleDue);
        }

        var asked = WithChild(5);
        WaitFor(asked, () => asked.IsTaleDue, 4 * GameTime.MinutesPerDay);
        Assert.True(asked.IsTaleDue);
        Assert.Equal((Child, Founder), (asked.ChildWhoAsks!.Id, asked.TaleTeller!.Id));

        asked.TellTale(null);
        Assert.Null(asked.Tale);
        var day = asked.Time.Day;
        WaitFor(asked, () => asked.IsTaleDue, 10 * GameTime.MinutesPerDay);
        Assert.True(asked.Time.Day >= day + asked.Rules.Heritage.DaysAfterNo);
    }

    [Fact]
    public void The_pretty_version_pleases_at_once_and_is_undone_by_who_grew_up_with_it()
    {
        var colony = WithChild(14, s => s with { Tale = new Tale(TaleKind.Pretty, s.Minute - (100 * GameTime.MinutesPerDay), Child, Founder) });
        var child = colony.FindPerson(Child)!;
        Assert.Contains(colony.ConvictionsOf(child), c => c.Kind == ConvictionKind.Believer);
        colony.RunUntil(() => colony.Tale!.UncoveredAt is not null, 5 * GameTime.MinutesPerDay);
        Assert.Equal(Child, colony.Tale!.UncoveredById);
        Assert.Contains(colony.ConvictionsOf(child), c => c.Kind == ConvictionKind.Deceived);
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.TaleUncovered);
    }

    [Theory]
    [InlineData(TaleKind.Truth, ConvictionKind.Truth)]
    [InlineData(TaleKind.Pretty, ConvictionKind.Believer)]
    public void The_version_told_stays_with_the_child(TaleKind kind, ConvictionKind expected)
    {
        var colony = WithChild(6, s => s with { IsTaleDue = true });
        var before = Trusts(colony);
        Assert.Equal(CommandResult.Ok, colony.TellTale(kind));
        Assert.All(Trusts(colony), t => Assert.True(t.Value > before[t.Key]));
        Assert.Contains(colony.ConvictionsOf(colony.FindPerson(Child)!), c => c.Kind == expected);
        Assert.DoesNotContain(colony.ConvictionsOf(colony.FindPerson(Bento)!), c => c.Kind == expected);
        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.False(colony.IsTaleDue);
    }

    [Fact]
    public void The_inheritance_goes_on_the_same_after_a_save()
    {
        var (colony, _) = Asked(VowKind.Forest);
        colony.AnswerVow(VowTurnKind.Adapted);
        var loaded = Load(SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), colony);
        Assert.Equal(colony.Vow, loaded.Vow);
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void Old_games_open_without_an_invented_answer_or_tale()
    {
        var save = new SaveFile(Path.Combine(AppContext.BaseDirectory, "OldSaves", "0.48-dia-86.json")).Open();
        var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, save.Game, TestGame.Scenario);
        Assert.Null(colony.Tale);
        Assert.False(colony.IsTaleDue || colony.IsVowTurnDue);
        Assert.Empty(colony.Vow?.Turns ?? []);
    }

    /// <summary>Outras decisões podem aparecer antes: cada uma recebe a primeira resposta, e a espera segue.</summary>
    private static void WaitFor(Colony colony, Func<bool> condition, int minutes) => colony.RunUntil(
        () =>
        {
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(Colony.ChoicesOf(dilemma).First(c => colony.CanDecide(c) == CommandResult.Ok));
            }

            if (colony.IsVowDue)
            {
                colony.MakeVow(null);
            }

            return condition();
        },
        minutes);

    private static Dictionary<int, int> Trusts(Colony colony) => colony.People.Where(colony.HasMood).ToDictionary(p => p.Id, p => p.Trust);

    private static (Colony Colony, Dictionary<int, int> Before) Asked(VowKind vow, Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var colony = Inherited(vow, s => (change?.Invoke(s) ?? s) with { IsVowTurnDue = true });
        return (colony, Trusts(colony));
    }

    /// <summary>Ana lidera há um dia, e a promessa é de quem veio antes.</summary>
    private static Colony Inherited(VowKind vow, Func<ColonySnapshot, ColonySnapshot>? change = null) => CommunityTests.Start(Today, s =>
    {
        var inherited = s with
        {
            People = [.. s.People.Select(p => p with { IsFounder = p.Id == Ana, Trust = 50 })],
            Terms = [new LeadershipTerm(Founder, null, 1, Today - 1), new LeadershipTerm(Ana, SuccessionKind.GroupMemberSucceeds, Today - 1)],
            Vow = new Vow(vow, 20 * GameTime.MinutesPerDay, Founder, new GridPosition(14, 33)),
        };
        return change?.Invoke(inherited) ?? inherited;
    });

    private static Colony WithChild(int age, Func<ColonySnapshot, ColonySnapshot>? change = null, bool knows = true) => CommunityTests.Start(Today, s =>
    {
        var grown = s with
        {
            People = [.. s.People, NewChild(s, age)],
            Discoveries = [new Discovery(DiscoveryKind.Paper, 0, new GridPosition(s.Camp.X + 2, s.Camp.Y), FoundAt: knows ? 1 : null, PersonId: knows ? Bento : null)],
        };
        return change?.Invoke(grown) ?? grown;
    });

    private static PersonSnapshot NewChild(ColonySnapshot s, int age) => s.People.Single(p => p.Id == Ana) with
    {
        Id = Child,
        Name = "Rosa",
        IsFounder = false,
        ParentIds = [Founder, Ana],
        BirthDay = Today - (age * TestGame.Rules.Succession.DaysPerYearOfLife),
        AgeFromDay = null,
    };

    private static Colony Load(ColonySnapshot snapshot, Colony from) => Colony.FromSnapshot(from.Rules, from.Map, snapshot, TestGame.Scenario);
}
