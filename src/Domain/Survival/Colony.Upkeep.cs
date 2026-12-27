using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Desgaste das construções e variedade da comida: o que mantém um lugar bom de morar.</summary>
public sealed partial class Colony
{
    /// <summary>Último dia em que cada tipo de comida chegou ao estoque.</summary>
    private readonly Dictionary<FoodSource, int> _foodDays = [];

    /// <summary>Se o tempo já começou a gastar as construções.</summary>
    public bool IsUpkeepKnown => IsSettlement && Time.Day >= Rules.Upkeep.StartDay;

    /// <summary>Se a construção precisa de conserto, e alguém vai cuidar dela.</summary>
    public bool NeedsRepair(Building building) => building.IsComplete && building.Condition < Rules.Upkeep.RepairBelow;

    /// <summary>Se está tão gasta que deixa de cumprir o seu papel: telhado com goteira, cerca caída.</summary>
    public bool IsLeaking(Building building) => building.IsComplete && building.Condition < Rules.Upkeep.LeaksBelow;

    /// <summary>Se a variedade da comida já conta no humor.</summary>
    public bool IsVarietyKnown => IsMoodKnown && Time.Day >= Rules.Upkeep.VarietyDay;

    /// <summary>Tipos de comida que chegaram ao estoque nos últimos dias.</summary>
    public IReadOnlyList<FoodSource> RecentFoods =>
        [.. _foodDays.Where(f => Time.Day - f.Value < Rules.Upkeep.VarietyDays).Select(f => f.Key).Order()];

    /// <summary>Se o tempo e a chuva gastam esta construção.</summary>
    public bool Wears(Building building) => building.IsComplete && building.Kind is not (BuildingKind.Workbench or BuildingKind.Benches or BuildingKind.Torch or BuildingKind.Market or BuildingKind.Workshop or BuildingKind.Board or BuildingKind.Bank or BuildingKind.Field);

    private void UpdateUpkeep()
    {
        if (!IsUpkeepKnown)
        {
            return;
        }

        var rule = Rules.Upkeep;
        if (Time.Minute == 0 && Time.Hour == Rules.NightEndHour)
        {
            if (Time.Day == rule.StartDay)
            {
                Report(new GameEvent(EventKind.UpkeepLearned, Time.TotalMinutes));
            }

            foreach (var building in _buildings.Where(Wears))
            {
                // Um pouco a mais ou a menos, para não gastarem todas no mesmo dia.
                Damage(building, rule.WearPerDay + Roll(Time.Day, 2900 + building.Id, rule.WearPerDay));
            }
        }

        if (!IsRaining || Time.Minute != 0)
        {
            return;
        }

        foreach (var building in _buildings.Where(Wears))
        {
            Damage(building, rule.WearPerWetHour);
            if (building.Kind == BuildingKind.Storehouse && IsLeaking(building) && _stock[ResourceKind.Food] > 0)
            {
                TakeFromStock(ResourceKind.Food, 1, StockFlow.Spoiled);
            }
        }
    }

    private void Damage(Building building, int amount)
    {
        // Tábua e pedra aguentam mais do que a lona.
        amount = building.Kind == BuildingKind.Tent ? Math.Max(1, amount * Rules.Homes.WearPercent[building.Stage] / 100) : amount;
        var wasLeaking = IsLeaking(building);
        building.Condition = Math.Max(0, building.Condition - amount);
        if (IsLeaking(building) && !wasLeaking)
        {
            Report(new GameEvent(EventKind.BuildingWorn, Time.TotalMinutes, building.OwnerId, Building: building.Kind));
        }
    }

    /// <summary>A construção mais gasta que ninguém está consertando; a própria barraca vem antes.</summary>
    private Building? FindRepair(Person person) =>
        _buildings
            .Where(b => NeedsRepair(b) && CanPayRepair(b) && !_people.Exists(p => p != person && p.Order is { Kind: OrderKind.Repair } o && o.TargetId == b.Id))
            .OrderBy(b => b.Shelters(person.Id) ? 0 : 1)
            .ThenBy(b => b.Condition)
            .ThenBy(b => b.Id)
            .FirstOrDefault();

    /// <summary>O que custa consertar: a moradia pede mais conforme a etapa, e a casa, também pedra.</summary>
    public RepairRule RepairOf(Building building) => building.Kind == BuildingKind.Tent
        ? Rules.Consumption.HomeRepairs[building.Stage]
        : new RepairRule { WoodCost = Rules.Upkeep.WoodCost, Minutes = Rules.Upkeep.RepairMinutes };

    /// <summary>Se há material para o conserto. A madeira da própria casa vem antes da do grupo.</summary>
    public bool CanPayRepair(Building building) => RepairOf(building) is var cost
        && Math.Max(building.Wood, _stock[ResourceKind.Wood]) >= cost.WoodCost && _stock[ResourceKind.Stone] >= cost.StoneCost;

    private bool Repair(Person person, Order order)
    {
        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsComplete: true } building
            || building.Condition >= 100 || !CanPayRepair(building))
        {
            return false;
        }

        if (FetchTool(person, t => t.ForBuilding) is { } isFetching)
        {
            return isFetching;
        }

        var travel = TravelTo(person, WorkPlaceOf(building), 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var tool = HeldTool(person, t => t.ForBuilding);
        if (!TryWork(person, EffortWith(tool, Rules.Buildings[building.Kind].Effort)))
        {
            return true;
        }

        if (Time.TotalMinutes % BuildMinutesPerUse == 0)
        {
            Wear(tool, person);
        }

        person.GatherProgress += WorkIn(person, SkillKind.Handcraft, PowerOf(tool));
        var cost = RepairOf(building);
        if (person.GatherProgress < cost.Minutes)
        {
            return true;
        }

        person.GatherProgress = 0;
        if (building.Wood >= cost.WoodCost)
        {
            building.Wood -= cost.WoodCost;
        }
        else
        {
            TakeFromStock(ResourceKind.Wood, cost.WoodCost, StockFlow.Repairs);
        }

        TakeFromStock(ResourceKind.Stone, cost.StoneCost, StockFlow.Repairs);

        building.Condition = 100;
        return false;
    }

    /// <summary>De onde se trabalha em uma construção: a porteira do cercado ou ela mesma.</summary>
    public GridPosition WorkPlaceOf(Building building) =>
        Rules.Buildings[building.Kind].Size > 1 ? GateOf(building) : building.Position;

    /// <summary>Onde só se pisa por necessidade: a fogueira, os cercados, as construções e as obras.</summary>
    private bool IsAvoided(GridPosition cell) => cell == Camp || BuildingAt(cell) is not null;

    /// <summary>Distância até a célula mais perto da construção.</summary>
    private int DistanceTo(Building building, GridPosition cell)
    {
        var last = Rules.Buildings[building.Kind].Size - 1;
        return cell.DistanceTo(new GridPosition(
            Math.Clamp(cell.X, building.Position.X, building.Position.X + last),
            Math.Clamp(cell.Y, building.Position.Y, building.Position.Y + last)));
    }

    private void RememberFood(FoodSource? source)
    {
        if (source is { } food)
        {
            _foodDays[food] = Time.Day;
        }
    }

    private IEnumerable<Alert> UpkeepWarnings() => _buildings
        .Where(IsLeaking)
        .GroupBy(b => b.Kind)
        .Select(g => new Alert(
            AlertKind.BuildingsWorn, Building: g.Key, Amount: g.Count(),
            Cause: _priorities[Goal.Works] == PriorityLevel.Stopped ? ShortageCause.Stopped
                : !g.Any(CanPayRepair) ? ShortageCause.NoSource
                : WorkersOn(Goal.Works) > 0 ? ShortageCause.BeingSolved
                : ShortageCause.NoWorkers));
}
