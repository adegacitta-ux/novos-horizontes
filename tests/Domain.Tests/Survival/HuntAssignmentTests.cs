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

    [Fact]
    public void Hunt_assignment_accepts_a_compatible_weapon_held_by_another_resident()
    {
        var colony = StartWithTools(new ScenarioTool(ToolKind.Knife, 50));
        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Hunt));
        var snapshot = colony.ToSnapshot();
        var held = Colony.FromSnapshot(colony.Rules, colony.Map, snapshot with
        {
            Tools = [.. snapshot.Tools!.Select(t => t with { HolderId = 2, IsOnRack = false })],
        }, TestGame.Scenario);

        Assert.Equal(CommandResult.Ok, held.Assign(3, Assignment.Hunt));
    }

    [Fact]
    public void Hunt_assignment_is_rechecked_after_the_only_carcass_is_dressed_without_any_weapon()
    {
        var rules = TestGame.Rules with
        {
            CraftingDay = 1,
            CraftingHour = 6,
            HuntingDay = 1,
            Wolves = TestGame.Rules.Wolves with { FirstDay = 30 },
        };
        var scenario = TestGame.Scenario with
        {
            Tools = [new ScenarioTool(ToolKind.Spear, 30)],
        };
        var hunter = Colony.Start(rules, TestGame.Map, scenario);
        var rabbit = hunter.Animals.First(a => a.Kind == AnimalKind.Rabbit);
        Assert.Equal(CommandResult.Ok, hunter.HuntWithFounder(rabbit.Id));
        hunter.RunUntil(() => hunter.Carcasses.Count == 1);

        var snapshot = hunter.ToSnapshot();
        var withoutWeapon = Colony.FromSnapshot(rules, hunter.Map, snapshot with
        {
            Tools = [],
            People = [.. snapshot.People.Select(p => p with
            {
                Order = null,
                Assignment = Assignment.None,
                Cargo = null,
            })],
        }, scenario);

        Assert.Equal(CommandResult.Ok, withoutWeapon.Assign(2, Assignment.Hunt));
        withoutWeapon.RunUntil(() => withoutWeapon.Carcasses.Count == 0);
        Assert.Equal(CommandResult.NeedsWeapon, withoutWeapon.Assign(3, Assignment.Hunt));
    }

    private static Colony StartWithTools(params ScenarioTool[] tools)
    {
        var scenario = TestGame.Scenario with { Tools = tools };
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, scenario);
        colony.RunUntilTime(4, 7);
        return colony;
    }
}
