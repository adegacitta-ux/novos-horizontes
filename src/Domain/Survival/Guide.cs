using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

public enum ObjectiveKind
{
    GetWater,
    GetFood,
    WoodForTent,
    PlaceTent,
    FinishTent,
    WoodForWarehouse,
    PlaceWarehouse,
    FinishWarehouse,
    WarmUp,
    StoreFoodForWinter,
}

/// <summary>Próximo passo sugerido, com o andamento quando ele é uma quantidade.</summary>
public sealed record Objective(ObjectiveKind Kind, int Progress = 0, int Target = 0);

/// <summary>
/// Ensina o jogo aos poucos: indica um passo por vez, só sobre desafios que o jogador já conhece.
/// O passo vem do estado da partida, então continua certo depois de carregar um save.
/// </summary>
public static class Guide
{
    /// <summary>Nulo quando não há nada novo para ensinar.</summary>
    public static Objective? Next(Colony colony)
    {
        if (colony.IsOver)
        {
            return null;
        }

        var tent = colony.TentOf(colony.Founder);
        if (tent is { IsComplete: true } && colony.IsNeedActive(NeedKind.Shelter)
            && colony.Founder.GetNeed(NeedKind.Shelter).Value < colony.Rules.Rain.WarmUpBelow
            && colony.Founder.Order?.Kind != OrderKind.Rest)
        {
            return new Objective(ObjectiveKind.WarmUp);
        }

        if (!IsSupplied(colony, NeedKind.Water, ResourceKind.Water, Assignment.Water))
        {
            return new Objective(ObjectiveKind.GetWater);
        }

        if (colony.IsNeedKnown(NeedKind.Food)
            && !IsSupplied(colony, NeedKind.Food, ResourceKind.Food, Assignment.Food))
        {
            return new Objective(ObjectiveKind.GetFood);
        }

        if (colony.IsAvailable(BuildingKind.Tent) && tent is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Tent, tent,
                ObjectiveKind.WoodForTent, ObjectiveKind.PlaceTent, ObjectiveKind.FinishTent);
        }

        var warehouse = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Storehouse);
        if (colony.IsAvailable(BuildingKind.Storehouse) && warehouse is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Storehouse, warehouse,
                ObjectiveKind.WoodForWarehouse, ObjectiveKind.PlaceWarehouse, ObjectiveKind.FinishWarehouse);
        }

        var food = colony.Stock[ResourceKind.Food];
        return colony.Season == Season.Autumn && food < colony.WinterFoodTarget
            ? new Objective(ObjectiveKind.StoreFoodForWinter, food, colony.WinterFoodTarget)
            : null;
    }

    /// <summary>Alguém já cuida do recurso, ou há o bastante para não ser urgente.</summary>
    private static bool IsSupplied(Colony colony, NeedKind need, ResourceKind resource, Assignment assignment) =>
        colony.People.Any(p => p.IsAlive && p.Assignment == assignment)
        || colony.Stock[resource] >= colony.StorageCapacity / 2
        || (colony.Founder.Order is { Kind: OrderKind.Gather } order
            && colony.Nodes.Any(n => n.Id == order.TargetId && colony.Rules.Nodes[n.Kind].Resource == resource)
            && colony.Founder.GetNeed(need).Value > GameRules.Full / 5);

    private static Objective ForBuilding(
        Colony colony, BuildingKind kind, Building? site,
        ObjectiveKind gather, ObjectiveKind place, ObjectiveKind finish)
    {
        var rule = colony.Rules.Buildings[kind];
        if (site is not null)
        {
            return new Objective(finish, site.WorkDone, rule.WorkMinutes);
        }

        var wood = colony.Stock[ResourceKind.Wood];
        return new Objective(wood < rule.WoodCost ? gather : place, wood, rule.WoodCost);
    }
}
