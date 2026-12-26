using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Bench;

/// <summary>Monta uma vila de qualquer tamanho a partir da vila de teste do jogo.</summary>
internal static class Town
{
    /// <summary>Cada célula vira escala x escala; as fontes se multiplicam na mesma proporção da área.</summary>
    public static (WorldMap Map, Scenario Scenario) Grow(WorldMap map, Scenario scenario, int scale)
    {
        if (scale == 1)
        {
            return (map, scenario);
        }

        var grown = new WorldMap(map.Width * scale, map.Height * scale,
            [.. from y in Enumerable.Range(0, map.Height * scale) from x in Enumerable.Range(0, map.Width * scale)
                select map.GetTerrain(new(x / scale, y / scale))]);
        GridPosition Middle(GridPosition p) => new((p.X * scale) + (scale / 2), (p.Y * scale) + (scale / 2));
        GridPosition Near(GridPosition p, Func<GridPosition, bool> fits)
        {
            var from = Middle(p);
            return grown.Positions().Where(fits).MinBy(c => (Math.Abs(c.X - from.X) + Math.Abs(c.Y - from.Y), c.Y, c.X));
        }

        bool IsLand(GridPosition c) => Pathfinder.IsWalkable(grown, c);
        bool IsShoreWater(GridPosition c) => grown.GetTerrain(c) == TerrainType.Water
            && (IsLand(c with { X = c.X - 1 }) || IsLand(c with { X = c.X + 1 }) || IsLand(c with { Y = c.Y - 1 }) || IsLand(c with { Y = c.Y + 1 }));
        var used = new HashSet<GridPosition>();
        var nodes = new List<ScenarioNode>();
        foreach (var node in scenario.Nodes)
        {
            // Água doce não acaba; basta crescer com a beira do lago.
            for (var i = 0; i < (node.Kind == NodeKind.FreshWater ? scale : scale * scale); i++)
            {
                var cell = node.Kind == NodeKind.BerryBush
                    ? Near(node.Position, c => IsLand(c) && grown.GetTerrain(c) != TerrainType.Forest && !used.Contains(c) && used.All(u => u.DistanceTo(c) > 1))
                    : Near(node.Position, c => IsShoreWater(c) && !used.Contains(c));
                used.Add(cell);
                nodes.Add(new ScenarioNode(node.Kind, cell));
            }
        }

        var animals = scenario.Animals.SelectMany(a => Enumerable.Repeat(a with { Position = Middle(a.Position) }, scale * scale)).ToList();
        return (grown, scenario with
        {
            Nodes = nodes,
            Animals = animals,
            Camp = Middle(scenario.Camp),
            LooseHens = [.. scenario.LooseHens.Select(Middle)],
            Arrival = new ScenarioArrival(Middle(scenario.Arrival.Sea), Middle(scenario.Arrival.Mooring), Middle(scenario.Arrival.Shore),
                Middle(scenario.Arrival.VisitorMooring), Middle(scenario.Arrival.VisitorShore)),
        });
    }

    public static ColonySnapshot Populate(GameRules rules, WorldMap map, Scenario scenario, ColonySnapshot village, int population, int bondsEach, int seed, out string report)
    {
        var random = new Random(1000 + seed);
        var camp = scenario.Camp;
        var isOriginal = map.Width == 40;
        var nodes = isOriginal ? village.Nodes : [.. Colony.Start(rules, map, scenario with { FirstMission = false }, seed).ToSnapshot().Nodes];
        var taken = nodes.Select(n => n.Position).Append(camp).ToHashSet();
        var buildings = new List<BuildingSnapshot>();
        var nextId = 1;
        void Take(GridPosition p, int reach)
        {
            for (var y = -reach; y <= reach; y++)
            {
                for (var x = -reach; x <= reach; x++)
                {
                    taken.Add(new(p.X + x, p.Y + y));
                }
            }
        }

        var ground = map.Positions()
            .Where(p => map.GetTerrain(p) is TerrainType.Grass or TerrainType.Sand)
            .OrderBy(p => p.DistanceTo(camp)).ThenBy(p => Math.Abs(p.X - camp.X) + Math.Abs(p.Y - camp.Y)).ToList();
        if (isOriginal)
        {
            // A vila de teste fica como está, menos banca, oficina e banco, para a economia não depender de quem é dono do quê.
            foreach (var b in village.Buildings.Where(b => b.Kind is not (BuildingKind.Market or BuildingKind.Workshop or BuildingKind.Bank or BuildingKind.Tent)))
            {
                buildings.Add(b with { Id = nextId++, OwnerId = null });
                var size = rules.Buildings[b.Kind].Size;
                for (var i = 0; i < size * size; i++)
                {
                    Take(new(b.Position.X + (i % size), b.Position.Y + (i / size)), b.Kind == BuildingKind.Torch ? 0 : 1);
                }
            }
        }

        bool Build(BuildingKind kind, int? owner, int gap)
        {
            var cell = ground.Cast<GridPosition?>().FirstOrDefault(c => c!.Value.DistanceTo(camp) >= 2 && !taken.Contains(c.Value)
                && Pathfinder.Find(map, camp, p => p == c.Value) is not null);
            if (cell is not { } place)
            {
                return false;
            }

            buildings.Add(new BuildingSnapshot(nextId++, kind, place, rules.Buildings[kind].WorkMinutes, true, owner, 95));
            Take(place, gap);
            return true;
        }

        if (!isOriginal)
        {
            Build(BuildingKind.Benches, null, 2);
            Build(BuildingKind.Workbench, null, 1);
            Build(BuildingKind.Board, null, 2);
        }

        // Dois terços adultos, em casais; o resto, filhos de até 17 anos. É a vila que as regras de hoje formariam.
        var adults = Math.Max(4, population * 2 / 3);
        var people = new List<PersonSnapshot>();
        var tents = 0;
        string[] names = [.. scenario.TravelerNames, .. scenario.ChildNames];
        var today = new GameTime(village.Minute).Day;
        for (var id = 1; id <= population; id++)
        {
            var isAdult = id <= adults;
            var model = village.People[(id - 1) % village.People.Count];
            var age = isAdult ? 20 + random.Next(30) : 1 + random.Next(17);
            var parent = isAdult ? 0 : 1 + (((id - adults - 1) * 2) % (adults - 1));
            people.Add(model with
            {
                Id = id, Name = id <= 7 ? model.Name : $"{names[id % names.Length]} {id}", IsFounder = id == 1,
                BirthDay = today - (age * 12) - random.Next(12), AgeFromDay = null, ParentIds = isAdult ? [] : [parent, parent + 1],
                Position = camp, StepTarget = null, StepElapsed = 0, Order = null, Choice = null, Cargo = null, Path = [], PathTarget = null,
                Assignment = Assignment.None, Coins = 0, Trade = null, StoringMinutes = 0, GatherProgress = 0,
                Energy = 6000 + random.Next(4000), Stress = 2000 + random.Next(2000), Leisure = 5000 + random.Next(4000), WantsToLeave = false, UnhappyMinutes = 0,
            });
            if (isAdult && Build(BuildingKind.Tent, id, 1))
            {
                tents++;
                people[^1] = people[^1] with { Position = buildings[^1].Position };
            }
        }

        while (buildings.Count(b => b.Kind == BuildingKind.Storehouse) < 1 + (population / rules.Settlement.PeoplePerStorehouse) && Build(BuildingKind.Storehouse, null, 1))
        {
        }

        var bonds = new List<Bond>();
        for (var id = 1; id + 1 <= adults; id += 2)
        {
            bonds.Add(new Bond(id, id + 1, 9500, BondKind.Couple));
        }

        var seen = bonds.Select(b => (b.FirstId, b.SecondId)).ToHashSet();
        var wanted = Math.Min(population * bondsEach / 2, population * (population - 1) / 2);
        for (var gap = 1; gap < population && bonds.Count < wanted; gap++)
        {
            for (var id = 1; id + gap <= population && bonds.Count < wanted; id++)
            {
                if (seen.Add((id, id + gap)))
                {
                    var affinity = random.Next(-2500, 8000);
                    bonds.Add(new Bond(id, id + gap, affinity, affinity > 3000 && gap < 6 ? BondKind.Friends : BondKind.None));
                }
            }
        }

        var tools = new List<ToolSnapshot>();
        foreach (var kind in Enum.GetValues<ToolKind>())
        {
            for (var i = 0; i < (kind == ToolKind.Coat ? population : Math.Max(1, population / 7)); i++)
            {
                tools.Add(new ToolSnapshot(tools.Count + 1, kind, rules.Tools[kind].Uses, kind == ToolKind.Coat ? i + 1 : null));
            }
        }

        var animals = isOriginal ? village.Animals!.Where(a => a.PenId is null).ToList()
            : [.. scenario.Animals.Select((a, i) => new AnimalSnapshot(i + 1, a.Kind, a.Position, a.Position))];
        report = $"adultos={adults} barracas={tents} armazens={buildings.Count(b => b.Kind == BuildingKind.Storehouse)} fontes={nodes.Count}";
        return village with
        {
            Seed = seed, Camp = camp, People = people, Buildings = buildings, NextBuildingId = nextId, Nodes = nodes, Tools = tools, NextToolId = tools.Count + 1,
            CraftJobs = [], Bonds = bonds, Animals = animals, NextAnimalId = 10000, Visitors = [], Departed = [], Boat = null, NextBoatDay = 9999,
            Ground = isOriginal ? village.Ground : [], Bank = null, Businesses = [], ForSale = [], Prices = new Dictionary<ResourceKind, int>(), Chest = 0, CoinsIssued = 0,
            Editions = [], EditorId = null, Promises = [], Followed = [], Events = [], Chronicle = [], Terms = [], HeirId = null, ThiefId = null, PendingDilemma = null,
            Stock = village.Stock.ToDictionary(s => s.Key, s => s.Key == ResourceKind.Hide ? s.Value : Math.Min(population * 6, 40 + (80 * (1 + (population / 6))))),
        };
    }

    /// <summary>O jogador automático: responde ao que para a partida.</summary>
    public static void Answer(Colony colony)
    {
        if (colony.PendingDilemma is { } dilemma)
        {
            foreach (var choice in Colony.ChoicesOf(dilemma))
            {
                if (colony.Decide(choice) == CommandResult.Ok)
                {
                    break;
                }
            }
        }

        if (colony.PendingSuccession is { } plan)
        {
            colony.ChooseSuccessor(plan.Candidates[0].PersonId);
        }
    }
}
