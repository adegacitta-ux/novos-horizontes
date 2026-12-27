using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A ilha coberta e o que muda enquanto ninguém viu um lugar.</summary>
public class ExplorationTests
{
    private static readonly GridPosition Clearing = new(20, 21);

    [Fact]
    public void Only_the_beach_and_its_sea_are_seen_at_first()
    {
        var colony = TestGame.Land();
        Assert.True(colony.IsRevealed(TestGame.Landing.Arrival.Shore));
        Assert.True(colony.IsRevealed(TestGame.Landing.Arrival.Mooring));

        // O barco vem de fora do mapa, e a chegada inteira aparece.
        Assert.True(colony.IsRevealed(TestGame.Landing.Arrival.Sea));
        Assert.False(colony.IsRevealed(Clearing));
        Assert.False(colony.IsRevealed(new(0, 0)));
        Assert.InRange(colony.ExploredPercent, 5, 25);
        Assert.DoesNotContain(colony.Places, p => !colony.IsRevealed(p.Position) && p.Kind == PlaceKind.Shoal);
    }

    [Fact]
    public void Walking_uncovers_the_way_for_good()
    {
        var colony = TestGame.Land();
        colony.MoveFounder(Clearing);
        colony.RunUntil(() => colony.Founder.Position == Clearing, 400);
        Assert.True(colony.IsRevealed(Clearing));
        var seen = colony.ExploredPercent;
        var version = colony.RevealVersion;
        colony.MoveFounder(TestGame.Landing.Arrival.Shore);
        colony.RunUntil(() => colony.Founder.Position == TestGame.Landing.Arrival.Shore, 400);
        Assert.True(colony.IsRevealed(Clearing));
        Assert.True(colony.ExploredPercent >= seen);
        colony.RunMinutes(5);
        Assert.InRange(colony.RevealVersion, version, version + 12);
    }

    [Fact]
    public void The_leader_walks_towards_any_covered_point()
    {
        var colony = TestGame.Land();
        var rock = TestGame.Map.Positions().First(c => TestGame.Map.GetTerrain(c) == TerrainType.Rock);
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(rock));
        Assert.True(Pathfinder.IsWalkable(TestGame.Map, colony.Founder.Order!.Cell!.Value));

        // No canto do mar, vai até a costa mais perto dele.
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(0, 0)));
        Assert.True(Pathfinder.IsWalkable(TestGame.Map, colony.Founder.Order!.Cell!.Value));

        // O mar à vista continua sendo mar.
        Assert.Equal(CommandResult.Unreachable, colony.MoveFounder(TestGame.Landing.Arrival.Mooring with { Y = 37 }));
    }

    [Fact]
    public void Nobody_builds_or_gathers_where_no_one_has_been()
    {
        var colony = TestGame.Land();
        Assert.Equal(CommandResult.Ok, colony.WalkAndCamp(Clearing));
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] >= 5, 600);
        var hidden = TestGame.Map.Positions().First(c => TestGame.Map.GetTerrain(c) == TerrainType.Grass && !colony.IsRevealed(c));
        Assert.Equal(CommandResult.NotExplored, colony.CanPlace(BuildingKind.Tent, hidden));
        Assert.Equal(CommandResult.NotExplored, colony.GatherWithFounder(colony.Nodes.First(n => !colony.IsRevealed(n.Position)).Id));
        Assert.All(
            colony.People.Where(p => p.Order?.Kind == OrderKind.Gather),
            p => Assert.True(colony.IsRevealed(colony.Nodes.First(n => n.Id == p.Order!.TargetId).Position)));
    }

    [Fact]
    public void Someone_goes_looking_when_nothing_is_known()
    {
        // Um acampamento de onde não se vê água: quem cuida dela sai para procurar, e acha.
        var colony = TestGame.Land();
        var place = TestGame.Map.Positions()
            .Where(c => colony.CanCamp(c) == CommandResult.Ok && colony.Nodes.Where(n => n.Kind == NodeKind.FreshWater).All(n => !colony.IsRevealed(n.Position)))
            .OrderByDescending(c => c.Y).First();
        Assert.Equal(CommandResult.Ok, colony.ChooseCamp(place));
        colony.RunUntil(() => colony.StillUnloading == 0, 240);
        Assert.DoesNotContain(colony.Nodes, n => n.Kind == NodeKind.FreshWater && colony.IsRevealed(n.Position));

        // As duas pessoas têm a mesma tarefa, mas só uma sai.
        colony.Assign(2, Assignment.Water);
        colony.Assign(3, Assignment.Water);
        colony.RunMinutes(1);
        var scout = Assert.Single(colony.People, p => p.Order is { Kind: OrderKind.Explore, Sought: Assignment.Water });
        var other = colony.People.Single(p => p.Id is 2 or 3 && p != scout);
        Assert.Equal(IdleKind.NotFoundYet, colony.WhyIdle(other)?.Kind);
        colony.RunUntil(() => colony.Stock[ResourceKind.Water] > TestGame.Landing.Stock[ResourceKind.Water], 600);
    }

    [Fact]
    public void What_was_seen_survives_saving()
    {
        var colony = TestGame.Land();
        colony.WalkAndCamp(Clearing);
        colony.RunMinutes(30);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var copy = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Landing);
        Assert.All(TestGame.Map.Positions(), c => Assert.Equal(colony.IsRevealed(c), copy.IsRevealed(c)));
        Assert.Equal(colony.ExploredPercent, copy.ExploredPercent);
        colony.RunMinutes(300);
        copy.RunMinutes(300);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));

        // As marcas de outro mapa não servem.
        var other = colony.ToSnapshot() with { Revealed = Convert.ToBase64String(new byte[3]) };
        Assert.Throws<FormatException>(() => Colony.FromSnapshot(colony.Rules, colony.Map, other, TestGame.Landing));
    }

    [Fact]
    public void An_older_game_keeps_the_whole_island_in_sight()
    {
        var colony = TestGame.Land();
        var copy = Colony.FromSnapshot(colony.Rules, colony.Map, colony.ToSnapshot() with { Revealed = null }, TestGame.Landing);
        Assert.False(copy.HasUnseenLand);
        Assert.Equal(100, copy.ExploredPercent);
        Assert.All(TestGame.Map.Positions(), c => Assert.True(copy.IsRevealed(c)));
    }
}
