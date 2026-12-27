using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>As obras que os moradores propõem, e a aparência de quem fundou o lugar.</summary>
public class ProposalTests
{
    [Fact]
    public void A_yes_is_enough_for_the_group_to_build_the_whole_thing()
    {
        var colony = Asked();
        var asked = colony.Proposal!;
        Assert.Equal((BuildingKind.Benches, ProposalReason.NoCircle, ProposalState.Asked), (asked.Building, asked.Reason, asked.State));
        Assert.False(colony.FindPerson(asked.PersonId)!.IsFounder);
        Assert.Equal(new Objective(ObjectiveKind.AnswerProposal, Building: BuildingKind.Benches), Guide.Next(colony));

        Assert.Equal(CommandResult.Ok, colony.Answer(ProposalAnswer.Accept));
        colony.RunUntil(() => HasCircle(colony), 3 * GameTime.MinutesPerDay);

        Assert.Equal(asked.PersonId, colony.BuildingRecords.Single(r => r.Kind == BuildingKind.Benches).ProposedBy);
        Assert.Null(colony.Proposal);
        Assert.Null(colony.SavingFor);
    }

    [Fact]
    public void The_group_gathers_what_is_missing_before_starting()
    {
        var colony = Asked(wood: 11);
        colony.Answer(ProposalAnswer.Accept);
        Assert.Equal(ProposalState.Underway, colony.Proposal!.State);
        Assert.Equal(BuildingKind.Benches, colony.SavingFor);
        colony.RunUntil(() => HasCircle(colony), 4 * GameTime.MinutesPerDay);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.SavingsReady);
    }

    [Fact]
    public void After_a_not_now_nobody_insists_and_neither_does_the_guide()
    {
        var colony = Asked();
        Assert.Equal(CommandResult.Ok, colony.Answer(ProposalAnswer.NotNow));
        var until = Assert.Single(colony.PostponedWorks).UntilDay;
        while (colony.Time.Day <= until)
        {
            colony.Tick();
            Assert.NotEqual(BuildingKind.Benches, colony.Proposal?.Building);
            Assert.DoesNotContain(Guide.Next(colony)?.Kind, new ObjectiveKind?[] { ObjectiveKind.WoodForBenches, ObjectiveKind.PlaceBenches });
            if (colony.Proposal is { State: ProposalState.Asked })
            {
                colony.Answer(ProposalAnswer.NotNow);
            }
        }
    }

    [Fact]
    public void The_leader_may_choose_the_place_of_the_proposed_work()
    {
        var colony = Asked();
        var proposer = colony.Proposal!.PersonId;
        colony.Answer(ProposalAnswer.ChoosePlace);
        colony.RunMinutes(120);
        Assert.DoesNotContain(colony.Buildings, b => b.Kind == BuildingKind.Benches);
        Assert.Equal(ObjectiveKind.PlaceProposed, Guide.Next(colony)!.Kind);

        var cell = colony.Map.Positions().First(c => colony.CanPlace(BuildingKind.Benches, c) == CommandResult.Ok);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Benches, cell));
        Assert.Equal(proposer, colony.Buildings.Single(b => b.Kind == BuildingKind.Benches).ProposedBy);
        Assert.Null(colony.Proposal);
    }

    [Fact]
    public void Building_it_first_ends_the_conversation()
    {
        var colony = Asked();
        colony.Place(BuildingKind.Benches, colony.Map.Positions().First(c => colony.CanPlace(BuildingKind.Benches, c) == CommandResult.Ok));
        Assert.Null(colony.Proposal);
        Assert.Equal(CommandResult.InvalidTarget, colony.Answer(ProposalAnswer.Accept));
    }

    [Fact]
    public void With_works_stopped_nobody_proposes_and_the_guide_teaches_again()
    {
        var colony = CommunityTests.Start(day: 14, change: Settled);
        colony.SetPriority(Goal.Works, PriorityLevel.Stopped);
        colony.RunUntilTime(14, 12);
        Assert.Null(colony.Proposal);
        Assert.Contains(Guide.Next(colony)?.Kind, new ObjectiveKind?[] { ObjectiveKind.WoodForBenches, ObjectiveKind.PlaceBenches });
    }

    [Theory]
    [InlineData(null)]
    [InlineData(ProposalAnswer.Accept)]
    [InlineData(ProposalAnswer.ChoosePlace)]
    [InlineData(ProposalAnswer.NotNow)]
    public void A_proposal_goes_on_the_same_after_a_save(ProposalAnswer? answer)
    {
        var colony = Asked(wood: 11);
        if (answer is { } given)
        {
            colony.Answer(given);
        }

        var loaded = Reload(colony);
        Assert.Equal(colony.Proposal, loaded.Proposal);
        Assert.Equal(colony.PostponedWorks, loaded.PostponedWorks);
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void The_looks_and_the_words_of_the_founder_change_no_rule()
    {
        var plain = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Landing, 7, "Teresa");
        var chosen = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Landing, 7, "Teresa", 9, Address.Feminine);
        plain.RunMinutes(3 * GameTime.MinutesPerDay);
        chosen.RunMinutes(3 * GameTime.MinutesPerDay);

        var founder = Reload(chosen).Founder;
        Assert.Equal((9, Address.Feminine), (founder.Look, founder.Address));
        // A aparência diz se é homem ou mulher, que só importa para ter filhos.
        Assert.Equal((false, true), (plain.Founder.IsWoman, founder.IsWoman));
        var same = chosen.ToSnapshot();
        same = same with { People = [same.People[0] with { Look = null, Address = Address.Masculine, IsWoman = false }, .. same.People.Skip(1)] };
        Assert.Equal(SaveFile.Serialize(plain.ToSnapshot()), SaveFile.Serialize(same));
    }

    /// <summary>A manhã em que alguém sente falta de um lugar para sentar.</summary>
    private static Colony Asked(int wood = 60)
    {
        var colony = CommunityTests.Start(day: 14, change: s => Settled(s) with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = wood, [ResourceKind.Food] = 60, [ResourceKind.Water] = 60 },
        });
        colony.RunUntil(() => colony.Proposal is not null, GameTime.MinutesPerDay);
        return colony;
    }

    /// <summary>Dez minutos antes da hora das propostas, com armazém e bancada de pé.</summary>
    private static ColonySnapshot Settled(ColonySnapshot s) => s with
    {
        Minute = s.Minute - 10,
        Buildings =
        [
            .. s.Buildings,
            new BuildingSnapshot(91, BuildingKind.Storehouse, new GridPosition(s.Camp.X - 3, s.Camp.Y), 240, true),
            new BuildingSnapshot(92, BuildingKind.Workbench, new GridPosition(s.Camp.X - 3, s.Camp.Y - 3), 150, true),
        ],
    };

    private static bool HasCircle(Colony colony) => colony.Buildings.Any(b => b is { Kind: BuildingKind.Benches, IsComplete: true });

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
