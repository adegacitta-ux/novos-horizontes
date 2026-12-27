using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A mata que cresce: a árvore cortada até o fim deixa um toco e não volta ali. Se houver árvore adulta por perto, o toco
/// apodrece e uma muda nasce em outro ponto da mesma mata; ela passa por jovem e só adulta dá madeira cheia. Plantar é a
/// ajuda das pessoas: vale também onde não sobrou árvore para dar semente, e a muda cuidada cresce mais depressa.
/// </summary>
public sealed partial class Colony
{
    private const int SproutRoll = 6100;

    /// <summary>Quanta madeira cabe na fonte. Na mata antiga, a maior da ilha, as árvores são mais grossas.</summary>
    public int CapacityOf(ResourceNode node) =>
        RegionOf(node) is { } region ? WoodOf(region) : Rules.Nodes[node.Kind].Capacity;

    /// <summary>Dias, contando o que começa, até a árvore dar madeira cheia. Nulo para a adulta e para o toco sem semente por perto.</summary>
    public int? DaysToGrow(ResourceNode node)
    {
        var rule = Rules.Forest;
        var speed = node.IsPlanted ? Rules.Pastimes.PlantedGrowth : 1;
        // O toco vencido que espera chão livre ainda tem a muda inteira pela frente.
        var done = node.Stage == TreeStage.Stump ? Math.Min(node.RegrowProgress, rule.StumpDays * GameTime.MinutesPerDay) : node.RegrowProgress;
        var days = node.Stage switch
        {
            TreeStage.Stump when HasSeedNear(node) => rule.StumpDays + rule.SeedlingDays + rule.YoungDays,
            TreeStage.Seedling => rule.SeedlingDays + rule.YoungDays,
            TreeStage.Young => rule.YoungDays,
            _ => 0,
        };
        return days == 0 ? null
            : Math.Max(1, ((days * GameTime.MinutesPerDay) - done + (speed * GameTime.MinutesPerDay) - 1) / (speed * GameTime.MinutesPerDay));
    }

    /// <summary>Se ainda há de onde vir semente para o lugar deste toco.</summary>
    public bool HasSeedNear(ResourceNode stump) =>
        _nodes.Exists(n => IsAdult(n) && n.Position.DistanceTo(stump.Position) <= Rules.Forest.SeedReach);

    private static bool IsAdult(ResourceNode node) => node is { Kind: NodeKind.Tree, Stage: TreeStage.Adult, Amount: > 0 };

    private int WoodOf(ForestRegion region) =>
        Rules.Nodes[NodeKind.Tree].Capacity + (region.IsOld ? Rules.Forest.OldForestWood : 0);

    /// <summary>Na mata antiga, a árvore inteira tem mais madeira do que a regra comum.</summary>
    private void FillOldForest()
    {
        foreach (var tree in _forests.Where(f => f.IsOld).SelectMany(f => f.Trees).Where(t => t.Amount == Rules.Nodes[NodeKind.Tree].Capacity))
        {
            tree.Amount = CapacityOf(tree);
        }
    }

    /// <summary>A última madeira saiu: sobra o toco.</summary>
    private static void Fell(ResourceNode tree)
    {
        tree.Stage = TreeStage.Stump;
        tree.RegrowProgress = 0;
        tree.IsPlanted = false;
    }

    /// <summary>Um minuto na vida de uma árvore.</summary>
    private void GrowTree(ResourceNode tree)
    {
        var rule = Rules.Forest;
        if (Rules.Nodes[NodeKind.Tree].RegrowMinutes == 0)
        {
            return;
        }

        if (tree.Stage == TreeStage.Adult)
        {
            // A árvore em pé repõe os galhos tirados, como sempre.
            if (tree.Amount >= CapacityOf(tree))
            {
                tree.RegrowProgress = 0;
            }
            else if (++tree.RegrowProgress >= Rules.Nodes[NodeKind.Tree].RegrowMinutes)
            {
                tree.RegrowProgress = 0;
                AddWood(tree, 1);
            }

            return;
        }

        tree.RegrowProgress += tree.IsPlanted ? Rules.Pastimes.PlantedGrowth : 1;
        switch (tree.Stage)
        {
            case TreeStage.Stump:
                // Vencido o prazo, tenta uma vez por hora; sem árvore adulta ou sem chão livre por perto, o toco fica.
                if (tree.RegrowProgress >= rule.StumpDays * GameTime.MinutesPerDay && Time.Minute == 0 && !IsBeingPlanted(tree) && SproutCell(tree) is { } cell)
                {
                    _nodeByCell.Remove(tree.Position);
                    tree.Position = cell;
                    _nodeByCell[cell] = tree;
                    tree.Stage = TreeStage.Seedling;
                    tree.RegrowProgress = 0;
                    if (!_chronicle.Exists(e => e.Kind == ChronicleKind.FirstSeedling))
                    {
                        _chronicle.Add(new ChronicleEntry(_chronicle.Count + 1, ChronicleKind.FirstSeedling, Time.TotalMinutes, Place: cell));
                        Report(new GameEvent(EventKind.SeedlingSprouted, Time.TotalMinutes, NodeId: tree.Id));
                    }
                }

                break;
            case TreeStage.Seedling when tree.RegrowProgress >= rule.SeedlingDays * GameTime.MinutesPerDay:
                tree.Stage = TreeStage.Young;
                tree.RegrowProgress = 0;
                AddWood(tree, rule.YoungWood);
                break;
            case TreeStage.Young when tree.RegrowProgress >= rule.YoungDays * GameTime.MinutesPerDay:
                tree.Stage = TreeStage.Adult;
                tree.RegrowProgress = 0;
                tree.IsPlanted = false;
                AddWood(tree, CapacityOf(tree) - tree.Amount);
                break;
        }
    }

    private void AddWood(ResourceNode tree, int amount)
    {
        tree.Amount += amount;
        CountForestRegrowth(tree, amount);
    }

    /// <summary>
    /// Onde a muda nasce: terra livre perto do toco, com uma árvore adulta ao alcance, dentro da mata ou encostada nela.
    /// Nunca no mesmo ponto, em trilha nem junto de construção.
    /// </summary>
    private GridPosition? SproutCell(ResourceNode stump)
    {
        var reach = Rules.Forest.SeedReach;
        var seeds = _nodes.Where(n => IsAdult(n) && n.Position.DistanceTo(stump.Position) <= 2 * reach).Select(n => n.Position).ToList();
        if (seeds.Count == 0)
        {
            return null;
        }

        var cells = new List<GridPosition>();
        for (var y = -reach; y <= reach; y++)
        {
            for (var x = -reach; x <= reach; x++)
            {
                var cell = new GridPosition(stump.Position.X + x, stump.Position.Y + y);
                if (cell != stump.Position && CanSproutAt(cell) && seeds.Exists(s => s.DistanceTo(cell) <= reach))
                {
                    cells.Add(cell);
                }
            }
        }

        // As clareiras vêm antes do campo, para a mata não avançar sobre o terreno de construir.
        var clearings = cells.FindAll(IsForestGround);
        var chosen = clearings.Count > 0 ? clearings : cells;
        return chosen.Count == 0 ? null : chosen[Roll(stump.Id, SproutRoll, chosen.Count)];
    }

    /// <summary>Se alguém já vem com uma muda para este toco; ele espera a pessoa.</summary>
    private bool IsBeingPlanted(ResourceNode stump) =>
        _people.Exists(p => p.Order is { Pastime: PastimeKind.Plant } order && order.TargetId == stump.Id);

    private bool CanSproutAt(GridPosition cell) =>
        Map.Contains(cell) && NodeAt(cell) is null && !IsTrail(cell) && !IsBoardAt(cell) && cell != Vow?.Place
        && (Map.GetTerrain(cell) == TerrainType.Forest
            || (Map.GetTerrain(cell) == TerrainType.Grass && cell.DistanceTo(Camp) > Rules.Forest.ClearOfCamp && Neighbors(cell).Any(IsForestGround)))
        && _buildings.TrueForAll(b => DistanceTo(b, cell) >= 2)
        && _people.Concat(_visitors).All(p => p.Position != cell) && !_discoveries.Exists(d => d.Place == cell);

    private bool IsForestGround(GridPosition cell) => Map.Contains(cell) && Map.GetTerrain(cell) == TerrainType.Forest;
}
