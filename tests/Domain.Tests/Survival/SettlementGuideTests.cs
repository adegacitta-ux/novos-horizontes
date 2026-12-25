using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O assentamento não pode ficar sem rumo nem com todos sentados quando o estoque enche.</summary>
public class SettlementGuideTests
{
    [Fact]
    public void The_first_day_of_the_settlement_has_a_goal_and_things_to_do()
    {
        var colony = StartRich();
        Play(colony, untilDay: 13, untilHour: 7);
        Assert.True(colony.IsSettlement);
        var (idle, total) = (0, 0);
        while (colony.Time.Hour < 17)
        {
            colony.Tick();
            Manage(colony);
            Assert.NotNull(Guide.Next(colony));
            total += colony.People.Count - 1;
            idle += colony.People.Skip(1).Count(colony.IsAtLeisure);
        }

        Assert.True(idle * 100 < total * 35, $"parados {100 * idle / total}% do dia");
    }

    [Fact]
    public void Benches_require_the_community_to_have_learned_about_mood()
    {
        var colony = StartRich();
        Play(colony, untilDay: 13, untilHour: 7);

        Assert.True(colony.IsSettlement);
        Assert.False(colony.IsMoodKnown);
        Assert.False(colony.IsAvailable(BuildingKind.Benches));

        while (!colony.IsMoodKnown)
        {
            colony.Tick();
        }

        Assert.True(colony.IsAvailable(BuildingKind.Benches));
    }

    [Fact]
    public void The_settlement_always_has_a_next_step()
    {
        var colony = StartRich();
        Play(colony, untilDay: 13, untilHour: 7);
        while (colony.Time.Day < 40 && !colony.IsOver)
        {
            colony.Tick();
            Manage(colony);
            if (colony.Time.Minute == 0)
            {
                Assert.True(Guide.Next(colony) is not null, $"dia {colony.Time.Day}, {colony.Time.Hour}h, sem próximo passo");
            }
        }
    }

    [Fact]
    public void Choosing_a_priority_completes_the_first_step()
    {
        var colony = StartRich();
        Play(colony, untilDay: 13, untilHour: 7);
        for (var i = 0; i < 600 && Guide.Next(colony)?.Kind != ObjectiveKind.SetPriorities; i++)
        {
            colony.Tick();
            Manage(colony);
        }

        Assert.Equal(ObjectiveKind.SetPriorities, Guide.Next(colony)?.Kind);
        colony.SetPriority(Goal.Food, PriorityLevel.High);
        Assert.NotEqual(ObjectiveKind.SetPriorities, Guide.Next(colony)?.Kind);
    }

    /// <summary>Partida com estoque de sobra, para nada faltar.</summary>
    private static Colony StartRich() => Colony.Start(
        TestGame.Rules, TestGame.Map, TestGame.Scenario with { Stock = Enum.GetValues<ResourceKind>().ToDictionary(r => r, _ => 4000) });

    private static void Play(Colony colony, int untilDay, int untilHour)
    {
        while (colony.Time.Day < untilDay || colony.Time.Hour < untilHour)
        {
            colony.Tick();
            Manage(colony);
        }
    }

    /// <summary>Joga pelo jogador: constrói o que aparece, faz as ferramentas e responde às perguntas.</summary>
    private static void Manage(Colony colony)
    {
        if (colony.PendingDilemma is { } dilemma)
        {
            colony.Decide(Colony.ChoicesOf(dilemma)[0]);
        }

        if (colony.PendingSuccession is { } plan)
        {
            colony.ChooseSuccessor(plan.Candidates[0].PersonId);
        }

        if (colony.Time.Minute != 0)
        {
            return;
        }

        if (!colony.IsSettlement && colony.IsAvailable(Assignment.Build))
        {
            foreach (var person in colony.People.Skip(1))
            {
                colony.Assign(person.Id, Assignment.Build);
            }
        }

        foreach (var kind in Enum.GetValues<BuildingKind>().Where(_ => colony.Buildings.All(b => b.IsComplete)))
        {
            foreach (var cell in TestGame.Map.Positions().Where(p => p.DistanceTo(colony.Camp) is > 2 and < 9 && colony.CanPlace(kind, p) == CommandResult.Ok).Take(1).ToList())
            {
                colony.Place(kind, cell);
            }
        }

        foreach (var kind in Enum.GetValues<ToolKind>().Where(k => colony.CraftJobs.Count == 0 && (k == ToolKind.Coat || colony.Tools.All(t => t.Kind != k))))
        {
            if (colony.CanCraft(kind) == CommandResult.Ok)
            {
                colony.Craft(kind);
                return;
            }
        }
    }
}
