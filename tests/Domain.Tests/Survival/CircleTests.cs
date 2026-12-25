using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class CircleTests
{
    private const int CircleId = 9;
    private static readonly GridPosition Table = new(17, 22);

    [Fact]
    public void The_storehouse_and_the_circle_keep_their_distance()
    {
        var withCircle = Start(Table);
        var around = TestGame.Map.Positions().Where(c => c.DistanceTo(Table) <= 1).ToList();

        // Nenhuma construção entra no lugar dos bancos, nem na ponta deles.
        Assert.All(around, c => Assert.NotEqual(CommandResult.Ok, withCircle.CanPlace(BuildingKind.Workbench, c)));

        // O armazém e as pilhas, que ficam para o lado de lá dele, também não.
        Assert.Equal(CommandResult.NeedsRoom, withCircle.CanPlace(BuildingKind.Storehouse, new(Table.X - 2, Table.Y - 2)));
    }

    [Fact]
    public void An_old_circle_inside_the_storehouse_moves_to_free_ground_once()
    {
        var clear = Start(null);
        var storehouse = clear.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Storehouse)?.Position;
        var (table, snapshot) = storehouse is { } known
            ? (new GridPosition(known.X + 1, known.Y + 1), clear.ToSnapshot())
            : (Table, clear.ToSnapshot() with
            {
                Buildings = [.. clear.ToSnapshot().Buildings, new BuildingSnapshot(8, BuildingKind.Storehouse, new(Table.X - 1, Table.Y), 240, true)],
            });
        snapshot = snapshot with
        {
            Buildings = [.. snapshot.Buildings, new BuildingSnapshot(CircleId, BuildingKind.Benches, table, 120, true)],
        };

        var colony = Load(snapshot);
        var moved = CircleOf(colony);
        var store = colony.Buildings.First(b => b.Kind == BuildingKind.Storehouse).Position;

        Assert.NotEqual(table, moved);
        Assert.True(moved.DistanceTo(table) <= 6);
        Assert.True(moved.DistanceTo(store) > 1);
        Assert.All(Colony.BenchSides, side => Assert.True(colony.HasBench(moved, side)));
        Assert.Equal(moved, CircleOf(Load(colony.ToSnapshot())));
    }

    [Fact]
    public void A_circle_with_room_stays_where_it_is() => Assert.Equal(Table, CircleOf(Start(Table)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void A_click_on_the_circle_sits_the_founder_down_to_rest(int x, int y)
    {
        var colony = Start(Table);
        var clicked = new GridPosition(Table.X + x, Table.Y + y);

        Assert.True(colony.IsCircleAt(clicked));
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(clicked));
        Assert.Contains(colony.Founder, colony.CircleGoers);
        Assert.False(colony.IsAtCircle(colony.Founder));
        TestGame.RunUntil(colony, () => colony.IsFounderOnBench, 240);

        Assert.True(colony.IsFounderOnBench);
        Assert.True(colony.IsAtCircle(colony.Founder));
        var tired = colony.Founder.Energy;
        for (var i = 0; i < 10; i++)
        {
            colony.Tick();
        }

        Assert.True(colony.Founder.Energy > tired || tired == GameRules.Full);
        Assert.True(colony.IsFounderOnBench);

        // Qualquer outra ordem o levanta.
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(colony.Camp));
        Assert.False(colony.IsFounderOnBench);
    }

    [Fact]
    public void The_founder_never_takes_the_seat_of_someone_else()
    {
        var full = TestGame.Map.Positions().Where(c => c.DistanceTo(Table) == 1).ToList();
        var snapshot = Start(Table).ToSnapshot();
        var others = snapshot.People.Where(p => !p.IsFounder).ToList();
        var extra = Enumerable.Range(0, full.Count - others.Count).Select(i => others[0] with { Id = 50 + i });
        var seated = others.Concat(extra).Select((p, i) => p with { Position = full[i] });
        var crowded = Load(snapshot with { People = [.. snapshot.People.Where(p => p.IsFounder), .. seated] });

        Assert.Equal(CommandResult.NoSeat, crowded.MoveFounder(Table));
    }

    private static GridPosition CircleOf(Colony colony) => colony.Buildings.Single(b => b.Kind == BuildingKind.Benches).Position;

    private static Colony Start(GridPosition? circle)
    {
        var snapshot = SettlementTests.StartSettlement(SettlementTests.Plenty).ToSnapshot();
        return Load(snapshot with
        {
            NextBuildingId = CircleId + 1,
            People = [.. snapshot.People.Select(p => p with { Energy = GameRules.Full / 2 })],
            Buildings = circle is { } table
                ? [.. snapshot.Buildings, new BuildingSnapshot(CircleId, BuildingKind.Benches, table, 120, true)] : snapshot.Buildings,
        });
    }

    private static Colony Load(ColonySnapshot snapshot) =>
        Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)), TestGame.Scenario);
}
