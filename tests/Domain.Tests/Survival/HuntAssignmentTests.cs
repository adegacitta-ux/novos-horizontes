using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

public sealed class HuntAssignmentTests
{
    [Fact]
    public void Hunt_assignment_needs_weapon_when_the_inventory_is_empty()
    {
        var colony = StartWithTools();

        Assert.Equal(CommandResult.NeedsWeapon, colony.Assign(2, Assignment.Hunt));
    }

    [Fact]
    public void Hunt_assignment_needs_weapon_when_inventory_tools_cannot_hunt_any_island_animal()
    {
        var colony = StartWithTools(new ScenarioTool(ToolKind.Axe, 80));

        Assert.Equal(CommandResult.NeedsWeapon, colony.Assign(2, Assignment.Hunt));
    }

    [Fact]
    public void Hunt_assignment_is_accepted_when_inventory_has_a_compatible_weapon()
    {
        // A faca caça coelhos; a regra de compatibilidade é lida dos dados reais do jogo.
        var colony = StartWithTools(new ScenarioTool(ToolKind.Knife, 50));

        Assert.Contains(AnimalKind.Rabbit, TestGame.Rules.Tools[ToolKind.Knife].Prey);
        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Hunt));
    }

    private static Colony StartWithTools(params ScenarioTool[] tools)
    {
        var scenario = TestGame.Scenario with { Tools = tools };
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, scenario);
        colony.RunUntilTime(4, 7);
        return colony;
    }
}
