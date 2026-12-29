using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>O que o painel conta de cada construção e objeto. Nada aqui é suposto: tudo vem da simulação.</summary>
public static partial class Texts
{
    /// <summary>O que mostrar da coisa escolhida; nulo se ela não existe mais. Moradores e a roda têm painel próprio.</summary>
    public static Sheet? Describe(Thing thing, Colony colony) => thing.Kind switch
    {
        ThingKind.Building when colony.Buildings.FirstOrDefault(b => b.Id == thing.Id) is { } building =>
            building.IsComplete ? DescribeBuilding(colony, building) : DescribeSite(colony, building),
        ThingKind.Camp when colony.Mission != MissionStage.Landing => DescribeCamp(colony),
        ThingKind.Node when colony.Nodes.FirstOrDefault(n => n.Id == thing.Id) is { } node => DescribeNode(colony, node),
        ThingKind.Animal when colony.Animals.FirstOrDefault(a => a.Id == thing.Id) is { } animal => DescribeAnimal(colony, animal),
        ThingKind.Person when colony.People.FirstOrDefault(p => p.Id == thing.Id) is { IsAlive: false } person => DescribeGrave(colony, person),
        ThingKind.Boat => DescribeBoat(colony, thing.Id),
        ThingKind.Vow => DescribeVow(colony),
        ThingKind.Discovery => DescribeDiscovery(colony, (DiscoveryKind)thing.Id),
        ThingKind.WolfTrail => DescribeWolfTrail(colony),
        ThingKind.StreetSign => DescribeStreetSign(colony),
        _ => null,
    };

    /// <summary>A frase que aparece ao passar o mouse.</summary>
    public static string Hover(Colony colony, Pick pick)
    {
        switch (pick.Thing)
        {
            case { Kind: ThingKind.Person } thing when colony.FindPerson(thing.Id) is { } person:
                return person.IsAlive
                    ? $"{person.Name}{(person.IsFounder ? " (você)" : "")}: {LowerFirst(FirstLine(Activity(colony, person)))}. Clique para ver de perto"
                    : $"Túmulo de {person.Name}";
            case { Kind: ThingKind.Boat } thing:
                return DescribeBoat(colony, thing.Id)?.Title ?? "";
            case { Kind: ThingKind.Vow } when colony.Vow is { } vow:
                return $"A promessa da vila: {LowerFirst(Name(vow.Kind))}. Clique para ler";
            case { Kind: ThingKind.Discovery } thing:
                return DiscoveryHover(colony, (DiscoveryKind)thing.Id);
            case { Kind: ThingKind.Animal } thing when colony.Animals.FirstOrDefault(a => a.Id == thing.Id) is { } animal:
                return AnimalText(colony, animal);
            case { Kind: ThingKind.Animal } thing when colony.Carcasses.FirstOrDefault(c => c.Id == thing.Id) is { } carcass:
                return $"{Name(carcass.Kind)} abatido: clique para separar a carne e a pele";
            case { Kind: ThingKind.StreetSign }:
                return $"{StreetName(colony)}. Clique para ler a placa";
            case { Kind: ThingKind.WolfTrail }:
                return "Toca dos lobos. Clique para ver a trilha";
            case null when !colony.IsRevealed(pick.Cell):
                return "Ninguém daqui viu este lugar ainda. Clique para ir até lá";
            case null when colony.Overlooks.Contains(pick.Cell):
                return colony.HasUnseenLand ? "Alto do morro: de lá se vê longe. Clique para subir" : "Alto do morro";
            default:
                return DescribeCell(colony, pick.Cell);
        }
    }

    private static Sheet DescribeBuilding(Colony colony, Building building)
    {
        var lines = new List<SheetLine>();
        var actions = new List<SheetAction>();
        var state = "";
        var isRepairDue = colony.NeedsRepair(building);
        var canRepair = isRepairDue && colony.CanPayRepair(building);

        // O conserto vem antes de tudo: é o que o fundador faz primeiro em uma construção gasta.
        if (isRepairDue && building.Rebuild is null)
        {
            actions.Add(new SheetAction(
                SheetCommand.Use, $"Consertar ({Cost(colony.RepairOf(building).WoodCost, colony.RepairOf(building).StoneCost)})",
                canRepair ? null : Describe(colony.Stock[ResourceKind.Stone] < colony.RepairOf(building).StoneCost ? CommandResult.NotEnoughStone : CommandResult.NotEnoughWood)));
        }

        switch (building.Kind)
        {
            case BuildingKind.Storehouse:
                state = $"Cabem até {colony.StorageCapacity} de cada recurso. Este armazém soma {colony.Rules.Buildings[building.Kind].StorageBonus}.";
                AddStock(colony, lines);
                AddStoring(colony, actions);
                break;
            case BuildingKind.Tent:
                state = AddHome(colony, building, lines);
                AddHomeWork(colony, building, lines, actions);
                if (colony.TentOf(colony.Founder) == building && !canRepair && building.Rebuild is null)
                {
                    actions.Add(new SheetAction(
                        SheetCommand.Use, colony.IsNight ? "Entrar e dormir" : "Entrar e descansar",
                        colony.IsInTent(colony.Founder) ? "Você já está dentro." : null));
                }

                break;
            case BuildingKind.Workbench:
                state = "Aqui o grupo faz as ferramentas. O material sai do estoque.";
                AddCrafting(colony, lines, actions);
                break;
            case BuildingKind.Torch:
                state = colony.IsTorchLit(building) ? "Acesa: os lobos não chegam perto."
                    : colony.IsNight ? "Apagada: faltou madeira ao anoitecer." : "Acende ao anoitecer, com uma madeira do estoque.";
                lines.Add(new SheetLine("Madeira no estoque", $"{colony.Stock[ResourceKind.Wood]}", Resource: ResourceKind.Wood));
                lines.Add(new SheetLine("Ilumina em volta", $"{colony.Rules.Torches.Radius} quadrados"));
                break;
            case BuildingKind.Market:
                AddMarket(colony, lines, actions);
                state = ChestNote(colony);
                break;
            case BuildingKind.Workshop:
                state = AddWorkshop(colony, building, lines, actions);
                break;
            case BuildingKind.Bank:
                state = AddBank(colony, lines, actions);
                break;
            case BuildingKind.Board:
                state = AddBoard(colony, lines, actions);
                break;
            case BuildingKind.Field:
                state = AddField(colony, building, lines, actions);
                break;
            case var kind when colony.SpeciesOf(kind) is { } species:
                state = AddPen(colony, building, species, lines, actions);
                break;
        }

        AddCondition(colony, building, lines);
        if (building.Kind is BuildingKind.Storehouse or BuildingKind.Workbench or BuildingKind.Torch)
        {
            AddGoing(colony, building.Position, actions);
        }

        return new Sheet(TitleOf(colony, building), state, lines, actions, building.Kind == BuildingKind.Workbench);
    }

    private static string TitleOf(Colony colony, Building building) =>
        building.Kind == BuildingKind.Storehouse ? "Armazém"
        : building.Kind == BuildingKind.Workshop && colony.BusinessIn(building) is { } business ? Name(business, colony)
        : building.Kind == BuildingKind.Bank && colony.Bank is { } bank ? BankName(colony, bank)
        : BuildingName(colony, building);

    /// <summary>Obra: quanto falta, onde está cada parte do material e quem trabalha nela.</summary>
    private static Sheet DescribeSite(Colony colony, Building site)
    {
        var rule = colony.Rules.Buildings[site.Kind];
        var workers = colony.People.Where(p => p.IsAlive && IsWorkingAt(p, site)).ToList();
        var isWaiting = site.WorkDone >= colony.WorkAllowedAt(site);
        var stage = isWaiting ? "Parada até chegar o material."
            : site.WorkDone < colony.GroundWorkOf(site) ? "Preparando o chão." : "Subindo com o material que já chegou.";
        var done = 100 * site.WorkDone / rule.WorkMinutes;
        var lines = new List<SheetLine> { new("Pronta", $"{done}%", (float)site.WorkDone / rule.WorkMinutes) };
        AddMaterial(ResourceKind.Wood, rule.WoodCost, site.WoodToCarry);
        AddMaterial(ResourceKind.Stone, rule.StoneCost, site.StoneToCarry);
        lines.Add(new SheetLine("Trabalhadores", workers.Count == 0 ? "ninguém agora" : $"{workers.Count}", IsBad: workers.Count == 0));
        lines.AddRange(workers.Select(p => new SheetLine($"   {Called(p)}", LowerFirst(FirstLine(Activity(colony, p))))));
        return new Sheet($"{TitleOf(colony, site)}, em obra", stage, lines,
            workers.Contains(colony.Founder) ? [] : [new SheetAction(SheetCommand.Use, "Trabalhar na obra")]);

        void AddMaterial(ResourceKind resource, int cost, int atPile)
        {
            if (cost == 0)
            {
                return;
            }

            var carried = colony.People.Sum(p => p.Cargo is { Use: CargoUse.ForSite } cargo && cargo.SiteId == site.Id && cargo.Resource == resource ? cargo.Amount : 0);
            var arrived = cost - atPile - carried;
            lines.Add(new SheetLine(Name(resource), $"{arrived} de {cost} na obra", (float)arrived / cost, resource));
            if (atPile + carried > 0)
            {
                lines.Add(new SheetLine("   Falta chegar", string.Join(", ", new[]
                {
                    (Amount: atPile, Text: "na pilha do estoque"), (Amount: carried, Text: "a caminho"),
                }.Where(p => p.Amount > 0).Select(p => $"{p.Amount} {p.Text}"))));
            }
        }
    }

    private static bool IsWorkingAt(Person person, Building building) =>
        person.Order is { Kind: OrderKind.Build or OrderKind.Repair } order && order.TargetId == building.Id;

    private static Sheet DescribeCamp(Colony colony)
    {
        var lines = new List<SheetLine>();
        var actions = new List<SheetAction>();
        var state = "Queima sem gastar o estoque por enquanto.";
        var wood = colony.Stock[ResourceKind.Wood];
        if (!colony.IsFireBuilt)
        {
            var mission = colony.Rules.FirstMission;
            state = colony.IsFireLaid ? "Sendo montada." : "Ainda não foi montada.";
            lines.Add(colony.IsFireLaid
                ? new SheetLine("Pronta", $"{100 * colony.FireWork / mission.FireMinutes}%", (float)colony.FireWork / mission.FireMinutes)
                : new SheetLine("Madeira para acender", $"{wood} de {mission.FireWood}", Math.Min(1f, (float)wood / Math.Max(1, mission.FireWood)), ResourceKind.Wood, wood < mission.FireWood));
            actions.Add(new SheetAction(SheetCommand.LightFire, "Acender a fogueira",
                colony.Founder.Order?.Kind == OrderKind.LightFire ? "Você já está cuidando disso." : Describe(colony.CanLightFire())));
        }
        else if (colony.AreWolvesKnown)
        {
            var night = colony.FirewoodPerNight;
            state = !colony.IsFireLit ? "Apagada: acabou a madeira, e os lobos podem chegar."
                : colony.IsNight ? "Acesa: afasta os lobos." : "Acesa. De dia não gasta o estoque; de noite, sim.";
            if (colony.IsNight)
            {
                lines.Add(new SheetLine("A lenha no fogo dura", colony.FireFuel == 0 ? "acabou" : $"{colony.FireFuel} min", IsBad: colony.FireFuel == 0));
            }

            lines.Add(new SheetLine("Madeira no estoque", $"{wood}", Resource: ResourceKind.Wood, IsBad: wood == 0));
            lines.Add(new SheetLine("Uma noite inteira gasta", $"{night} de madeira", Math.Min(1f, (float)wood / Math.Max(1, night)), IsBad: !colony.IsNight && wood < night));
            if (colony.AreHearthsKnown)
            {
                lines.Add(new SheetLine("O fogo das casas gasta", $"{colony.HearthWoodPerNight} por noite", Resource: ResourceKind.Wood, IsBad: !colony.IsNight && colony.HomesWithoutWoodTonight > 0));
            }
        }

        if (colony.StoragePosition == colony.Camp)
        {
            lines.Add(new SheetLine("Estoque do grupo", $"até {colony.StorageCapacity} de cada"));
            AddStock(colony, lines);
        }

        AddStoring(colony, actions);
        if (colony.CraftPosition == colony.Camp)
        {
            AddCrafting(colony, lines, actions);
        }

        AddGoing(colony, colony.Camp, actions);
        return new Sheet("Fogueira", state, lines, actions);
    }

    private static Sheet DescribeNode(Colony colony, ResourceNode node)
    {
        if (node.Kind == NodeKind.FishSpot)
        {
            return DescribeShoal(colony, node);
        }

        if (node.Kind == NodeKind.Wreck)
        {
            return DescribeWreck(colony, node);
        }

        var rule = colony.Rules.Nodes[node.Kind];
        var isEmpty = colony.IsEmpty(node);
        var capacity = colony.CapacityOf(node);
        var title = node.Kind == NodeKind.Tree ? TreeName(node) : Name(node.Kind);
        var state = node.Kind == NodeKind.Tree && node.Stage != TreeStage.Adult ? TreeState(colony, node)
            : !isEmpty ? "Você pode colher aqui."
            : rule.RegrowMinutes == 0 ? "Não sobrou nada, e não se renova."
            : node.Kind == NodeKind.BerryBush && colony.Season == Season.Winter ? "Sem frutas. No inverno nenhuma cresce."
            : "Nada para colher agora.";
        var lines = colony.IsInfinite(node) ? new List<SheetLine>() :
            [new SheetLine(Name(rule.Resource), $"{node.Amount} de {capacity}", (float)node.Amount / capacity, rule.Resource)];
        var actions = new List<SheetAction>();
        if (colony.ForestOf(node) is { } forest)
        {
            lines.Add(new SheetLine(NameOfForest(colony, forest),
                $"{forest.AvailabilityPercent}% em pé, {ForestTrendText(forest.Trend)}",
                forest.AvailabilityPercent / 100f, ResourceKind.Wood,
                forest.Severity is ForestSeverity.Severe or ForestSeverity.Critical));
            if (forest.Stumps + forest.Seedlings + forest.Young > 0)
            {
                lines.Add(new SheetLine("Crescendo", Growing(forest)));
            }

            if (forest.BareStumps > 0)
            {
                lines.Add(new SheetLine("Sem semente", $"{(forest.BareStumps == 1 ? "1 toco só volta" : $"{forest.BareStumps} tocos só voltam")} com muda plantada"));
            }

            if (forest.IsOld)
            {
                lines.Add(new SheetLine("Árvores", $"grossas: até {colony.Rules.Nodes[NodeKind.Tree].Capacity + colony.Rules.Forest.OldForestWood} de madeira cada"));
            }

            lines.AddRange(WhoKnows(colony, colony.PlaceOf(node)!));
            lines.Add(new SheetLine("Pousio", forest.IsFallow
                ? $"em descanso: a coleta automática vai para {(colony.Forests.Count > 2 ? "as outras matas" : "a outra mata")}"
                : "a coleta automática pode vir para cá"));
            actions.Add(new SheetAction(SheetCommand.ToggleForestFallow,
                forest.IsFallow ? "Voltar a coletar nesta mata" : "Deixar esta mata em pousio"));
        }

        return new Sheet(title, state, lines, actions);
    }

    /// <summary>A árvore pela idade.</summary>
    internal static string TreeName(ResourceNode tree) => tree.Stage switch
    {
        TreeStage.Stump => "Toco de árvore",
        TreeStage.Seedling => tree.IsPlanted ? "Muda plantada" : "Muda de árvore",
        TreeStage.Young => "Árvore jovem",
        _ => Name(tree.Kind),
    };

    /// <summary>O que falta para ela dar madeira cheia, e quem pode ajudar.</summary>
    internal static string TreeState(Colony colony, ResourceNode tree)
    {
        if (colony.DaysToGrow(tree) is not { } days)
        {
            return "Não volta sozinho: não há árvore adulta por perto para dar semente. Só uma muda plantada traz a mata de volta aqui.";
        }

        var time = days == 1 ? "falta cerca de 1 dia" : $"faltam cerca de {days} dias";
        return tree.Stage switch
        {
            TreeStage.Stump => $"Não rebrota aqui. Uma muda nasce por perto, da semente das árvores adultas; até ela ser adulta, {time}.",
            TreeStage.Seedling => tree.IsPlanted
                ? $"Alguém plantou e cuida dela. Até ser adulta, {time}."
                : $"Nasceu da semente de uma árvore adulta. Até ser adulta, {time}.",
            _ => $"Ainda dá pouca madeira, e os moradores a poupam. Até ser adulta, {time}.",
        };
    }

    private static string Growing(ForestDiagnosis forest)
    {
        var parts = new List<string>();
        Add(forest.Stumps, "toco", "tocos");
        Add(forest.Seedlings, "muda", "mudas");
        Add(forest.Young, "jovem", "jovens");
        return Join(parts);

        void Add(int count, string one, string many)
        {
            if (count > 0)
            {
                parts.Add($"{count} {(count == 1 ? one : many)}");
            }
        }
    }

    internal static string Name(ForestName name) => name switch
    {
        ForestName.Kept => "Mata Guardada",
        ForestName.KeptToo => "Mata Poupada",
        ForestName.Reborn => "Mata Renascida",
        ForestName.RebornToo => "Mata Nova",
        ForestName.Lost => "Mata dos Tocos",
        _ => "Clareira Grande",
    };

    /// <summary>Por que a mata ganhou o nome, para o aviso e a Crônica.</summary>
    internal static string WhyNamed(ForestName name) => name switch
    {
        ForestName.Kept or ForestName.KeptToo => $"A mata que a vila deixou descansar voltou. Agora todos a chamam de {Name(name)}",
        ForestName.Reborn or ForestName.RebornToo => $"A mata que tinha ficado rala voltou a fechar. Agora todos a chamam de {Name(name)}",
        _ => $"De tanto corte, quase não sobrou árvore em uma mata. Agora todos a chamam de {Name(name)}",
    };

    /// <summary>
    /// O nome que a mata ganhou; sem ele, o tamanho dela diante da outra ou, com várias, o lado em que ela fica, sem inventar
    /// ponto cardeal.
    /// </summary>
    internal static string NameOfForest(Colony colony, ForestDiagnosis forest)
    {
        if (forest.Name is { } name)
        {
            return Name(name);
        }

        return colony.Forests.Count < 2 ? "A mata" : forest.IsOld ? "Mata antiga" : colony.Forests.Count == 2 ? "Mata menor" : SideOfForest(colony, forest);
    }

    /// <summary>De que lado do acampamento a mata fica na tela. Entre duas do mesmo lado, a de trás é a que fica mais longe.</summary>
    private static string SideOfForest(Colony colony, ForestDiagnosis forest)
    {
        var side = SideOf(forest);
        var isBehind = colony.Forests.Any(f => !f.IsOld && f.Anchor != forest.Anchor && SideOf(f) == side
            && f.Anchor.DistanceTo(colony.Camp) < forest.Anchor.DistanceTo(colony.Camp));
        return $"Mata {(isBehind ? "mais longe, " : "")}{side}";

        string SideOf(ForestDiagnosis wood) => SideOfCamp(colony, wood.Anchor);
    }

    internal static string ForestTrendText(ForestTrend trend) => trend switch
    {
        ForestTrend.Falling => "caindo na última estação",
        ForestTrend.Recovering => "se recuperando na última estação",
        ForestTrend.Stable => "estável na última estação",
        _ => "ainda sem histórico de uma estação",
    };

    /// <summary>De onde os lobos vêm, pelo que há em volta da toca.</summary>
    private static string WolfOrigin(Colony colony)
    {
        if (colony.WolfTrail is not [var den, ..])
        {
            return "de longe";
        }

        var isByRocks = colony.Map.Positions().Any(p => p.DistanceTo(den) <= 1 && colony.Map.GetTerrain(p) == TerrainType.Rock);
        return isByRocks ? "do outro lado da serra" : "do fundo da mata";
    }

    /// <summary>O mesmo lugar, dito de quem está lá.</summary>
    private static string WolfHome(Colony colony) => WolfOrigin(colony) is var origin && origin.StartsWith("do ", StringComparison.Ordinal) ? $"n{origin[1..]}" : "longe daqui";

    private static Sheet DescribeAnimal(Colony colony, Animal animal)
    {
        if (animal.Kind != AnimalKind.Wolf)
        {
            return new Sheet(Name(animal.Kind), "", [new SheetLine("Soltos na ilha", $"{colony.WildCountOf(animal.Kind)}")], []);
        }

        return new Sheet(Name(animal.Kind), animal.IsLeaving ? "Está voltando para a toca."
            : animal.Position.DistanceTo(colony.Camp) > colony.Rules.Wolves.FireRadius + 3 ? $"Veio {WolfOrigin(colony)} e se aproxima do acampamento."
            : colony.IsFireLit ? "Ronda o acampamento, na beira da luz." : "Ronda o acampamento, sem fogo que o segure.",
            [new SheetLine("Teme a luz da fogueira e das tochas"), new SheetLine("Você, com uma lança", $"faz recuar {OutOfTen(colony.SpearOdds(colony.Founder))}")], []);
    }

    /// <summary>O que se sabe do caminho dos lobos: se estão perto, quem o conhece e o que isso adianta.</summary>
    private static Sheet? DescribeWolfTrail(Colony colony)
    {
        if (colony.WolfTrailPlace is not { } trail)
        {
            return null;
        }

        var lines = new List<SheetLine>(WhoKnows(colony, trail))
        {
            new("Amanhã à noite", colony.DoWolvesComeTomorrow switch { true => "os lobos vêm", false => "não vêm", _ => "só quem conhece bem a trilha sabe dizer" }),
            new("Toca", colony.IsWolfDenFound ? WolfHome(colony) : "ninguém chegou até ela"),
            new("Você, com uma lança", $"faz recuar {OutOfTen(colony.SpearOdds(colony.Founder))} agora"),
        };
        return new Sheet("Trilha dos lobos", colony.WolfTracks switch
        {
            TrackAge.Fresh when colony.IsNight => "É por aqui que eles passam nesta noite.",
            TrackAge.Fresh => "Pegadas frescas: os lobos vêm nesta noite.",
            TrackAge.Old => "Pegadas de outra noite: hoje eles não vêm.",
            _ => "Sem pegadas hoje. O vento e a chuva apagaram as últimas.",
        }, lines,
        [
            new SheetAction(SheetCommand.FollowTracks, "Seguir as pegadas até a toca",
                colony.Founder.Order?.Kind == OrderKind.Track ? "Você já está seguindo." : colony.WolfTracks is null ? "Não há pegadas para seguir hoje."
                : colony.IsNight ? "De noite não se lê o chão, e eles andam por aqui." : null),
        ]);
    }

    private static Sheet DescribeGrave(Colony colony, Person person) => new(
        $"Túmulo de {person.Name}", $"{Activity(colony, person)}, no dia {new GameTime(person.DiedAt!.Value).Day}.", [], []);

    private static Sheet? DescribeBoat(Colony colony, int id)
    {
        if (id == 0)
        {
            return new Sheet("O barco em que o grupo chegou", "Está atracado na praia desde o primeiro dia.", [], []);
        }

        return colony.Boat is not { } boat ? null : new Sheet(
            "Barco de passagem",
            boat.LeftAt is not null ? "Está indo embora." : colony.Time.TotalMinutes < boat.LandsAt ? "Está chegando." : "Está parado na praia.",
            [.. colony.Visitors.Select(v => new SheetLine(v.Name, LowerFirst(FirstLine(Activity(colony, v)))))], []);
    }

    private static void AddStock(Colony colony, List<SheetLine> lines)
    {
        foreach (var resource in Enum.GetValues<ResourceKind>().Where(r => Hud.GameHud.IsResourceShown(colony, r)))
        {
            var amount = colony.Stock[resource];
            var isFull = amount >= colony.StorageCapacity;
            lines.Add(new SheetLine(
                Name(resource), $"{amount} de {colony.StorageCapacity}{(isFull ? ", cheio" : "")}", Math.Min(1f, (float)amount / colony.StorageCapacity), resource, isFull));
            if (colony.ReservedOf(resource) is > 0 and var reserved && colony.SavingFor is { } saving)
            {
                lines.Add(new SheetLine("   Reservado para", $"{Name(saving).ToLowerInvariant()}: {reserved}"));
            }
        }
    }

    private static void AddStoring(Colony colony, List<SheetAction> actions)
    {
        if (colony.Founder.Cargo is { } cargo)
        {
            actions.Add(new SheetAction(SheetCommand.Store, $"Guardar o que você carrega ({cargo.Amount} de {Name(cargo.Resource).ToLowerInvariant()})",
                colony.Founder.Order?.Kind == OrderKind.Deposit ? "Você já está levando." : null));
        }

        if (colony.IsLedgerKnown)
        {
            actions.Add(new SheetAction(SheetCommand.ShowStock, "Ver entradas e saídas"));
        }
    }

    private static string AddHome(Colony colony, Building tent, List<SheetLine> lines)
    {
        var residents = colony.People.Where(p => p.IsAlive && colony.TentOf(p) == tent).ToList();
        var isWarmthKnown = colony.IsNeedKnown(NeedKind.Shelter);

        // Casa cheia: uma linha por pessoa, para o painel caber na tela com o texto grande.
        var isFull = isWarmthKnown && residents.Count > 2;
        lines.Add(new SheetLine("Moradores", residents.Count == 0 ? "ninguém" : isFull ? $"{residents.Count}, e o calor de cada um" : $"{residents.Count}"));
        foreach (var person in residents)
        {
            var place = colony.IsInTent(person) ? colony.IsNight ? "dentro, dormindo" : "dentro" : "fora agora";
            var warmth = person.GetNeed(NeedKind.Shelter).Value;
            var (share, isCold) = ((float)warmth / GameRules.Full, warmth < colony.Rules.Rain.WarmUpBelow);
            lines.Add(isFull ? new SheetLine($"   {Called(person)}", place, share, IsBad: isCold) : new SheetLine($"   {Called(person)}", place));
            if (isWarmthKnown && !isFull)
            {
                lines.Add(new SheetLine("   Aquecido", $"{100 * warmth / GameRules.Full}%", share, IsBad: isCold));
            }
        }

        if (colony.AreHearthsKnown && residents.Count > 0)
        {
            var cost = colony.HearthWoodFor(tent, colony.Season);
            lines.Add(colony.IsDark(tent) ? new SheetLine("Fogo", colony.IsNight ? "apagado, faltou madeira" : "faltou madeira ontem à noite", IsBad: true)
                : new SheetLine("Fogo", cost == 0 ? "no verão não precisa" : $"gasta {cost} de madeira por noite", Resource: ResourceKind.Wood));
        }

        if (tent.Comfort > 0)
        {
            lines.Add(new SheetLine("Arrumada", Comforts(tent).TrimStart(',', ' ')));
        }

        var state = residents.Any(colony.IsInTent) ? "Tem gente dentro agora." : "Vazia agora.";
        var climate = colony.IsMoodKnown ? colony.HouseClimates.FirstOrDefault(c => c.House.Members.Any(residents.Contains)) : null;
        return climate?.Level is null ? state : $"{state} {ClimateLine(climate, colony)}";
    }

    private static void AddCrafting(Colony colony, List<SheetLine> lines, List<SheetAction> actions)
    {
        foreach (var job in colony.CraftJobs)
        {
            var part = (float)job.WorkDone / colony.Rules.Tools[job.Kind].WorkMinutes;
            var makers = colony.People.Where(p => p.Order is { Kind: OrderKind.Craft } order && order.TargetId == job.Id).Select(Called).ToList();
            lines.Add(new SheetLine(Name(job.Kind), $"{(int)(100 * part)}%{(makers.Count > 0 ? $", com {JoinNames(makers)}" : ", ninguém agora")}", part));
        }

        if (colony.CraftJobs.Count > 0)
        {
            actions.Add(new SheetAction(SheetCommand.Craft, "Trabalhar na peça",
                colony.Founder.Order is { Kind: OrderKind.Craft } at && colony.CraftJobs.Any(j => j.Id == at.TargetId) ? "Você já está nela."
                : colony.Founder.Cargo is not null ? "Antes, guarde o que você carrega." : null));
        }

        if (colony.HasWorkbench)
        {
            AddMending(colony, lines, actions);
        }
    }

    /// <summary>O conserto em andamento e a próxima ferramenta que vale consertar.</summary>
    private static void AddMending(Colony colony, List<SheetLine> lines, List<SheetAction> actions)
    {
        foreach (var tool in colony.Tools.Where(t => t.MendWork > 0))
        {
            var part = (float)tool.MendWork / colony.MendingMinutes(tool.Kind);
            var mender = colony.People.FirstOrDefault(p => colony.ToolBeingMendedBy(p) == tool);
            lines.Add(new SheetLine($"Conserto: {Name(tool.Kind).ToLowerInvariant()}",
                $"{Math.Min(100, (int)(100 * part))}%{(mender is null ? ", ninguém agora" : $", com {Called(mender)}")}", part));
        }

        if (colony.ToolBeingMendedBy(colony.Founder) is not null)
        {
            actions.Add(new SheetAction(SheetCommand.Mend, "Consertar ferramenta", "Você já está nela."));
        }
        else if (colony.ToolWorthMending is { } worn)
        {
            var (wood, stone) = colony.MendingCost(worn.Kind);
            if (worn.MendWork == 0)
            {
                lines.Add(new SheetLine(worn.Kind == ToolKind.Coat ? "Gasta: roupa de pele" : $"Gasto: {Name(worn.Kind).ToLowerInvariant()}",
                    $"resta {Math.Max(1, 100 * worn.UsesLeft / colony.Rules.Tools[worn.Kind].Uses)}%, conserto: {(worn.Kind == ToolKind.Coat ? Hides(colony.MendingHides(worn.Kind)) : LowerFirst(Cost(wood, stone)))}", IsBad: true));
            }

            actions.Add(new SheetAction(SheetCommand.Mend, worn.Kind == ToolKind.Coat ? $"Remendar {CoatName(colony, worn, colony.Founder)}" : $"Consertar: {Name(worn.Kind).ToLowerInvariant()}",
                colony.Founder.Cargo is not null ? "Antes, guarde o que você carrega." : Describe(colony.CanMend())));
        }
    }

    private static string Hides(int count) => count == 1 ? "1 pele" : $"{count} peles";

    /// <summary>"a própria roupa" ou "a roupa de Ana".</summary>
    private static string CoatName(Colony colony, Tool coat, Person mender) =>
        coat.HolderId == mender.Id ? "a própria roupa" : coat.HolderId is { } id ? $"a roupa de {NameOf(colony, id)}" : "uma roupa de pele";

    private static string AddPen(Colony colony, Building pen, AnimalKind species, List<SheetLine> lines, List<SheetAction> actions)
    {
        var animals = colony.AnimalsIn(pen).ToList();
        var capacity = colony.Rules.Livestock[species].Capacity;
        var young = animals.Count(colony.IsYoung);
        var plural = species == AnimalKind.Hen ? "Galinhas" : "Porcos";
        lines.Add(new SheetLine(plural, $"{animals.Count} de {capacity}{(young > 0 ? $", {young} {(young == 1 ? "filhote" : "filhotes")}" : "")}", (float)animals.Count / capacity));
        if (animals.Count == 0)
        {
            actions.Add(new SheetAction(SheetCommand.Tend, "Pegar um bicho solto"));
            return "Vazio.";
        }

        var feed = colony.FeedFor(pen);
        lines.Add(new SheetLine("Comem por dia", $"{feed} de comida", Resource: ResourceKind.Food, IsBad: colony.Stock[ResourceKind.Food] < feed));
        if (pen.Eggs > 0)
        {
            lines.Add(new SheetLine("Ovos para recolher", $"{pen.Eggs}"));
        }

        var isLit = colony.IsLitAtNight(pen.Position);
        lines.Add(new SheetLine("Luz à noite", isLit ? "sim" : "não: os lobos alcançam", IsBad: !isLit));
        actions.Add(new SheetAction(SheetCommand.Tend, "Tratar dos bichos",
            colony.IsTended(pen) ? Describe(CommandResult.AlreadyTended)
            : colony.Stock[ResourceKind.Food] < feed ? Describe(CommandResult.NotEnoughFood) : null));
        return colony.IsTended(pen) ? "Os bichos já foram tratados hoje." : "Os bichos ainda não foram tratados hoje.";
    }

    private static void AddMarket(Colony colony, List<SheetLine> lines, List<SheetAction> actions)
    {
        var rule = colony.Rules.Market;
        foreach (var good in colony.Goods)
        {
            lines.Add(new SheetLine(Name(good), $"{colony.OnSale(good)} de {rule.Capacity}, a {Coins(colony.PriceOf(good))}", (float)colony.OnSale(good) / rule.Capacity, good));
            lines.Add(new SheetLine($"   {PriceNote(colony, good)}"));
        }

        var founder = colony.Founder;
        actions.Add(founder.Cargo is { Hides: 0 } cargo && colony.Goods.Contains(cargo.Resource)
            ? new SheetAction(SheetCommand.Use, "Vender o que você carrega",
                colony.OnSale(cargo.Resource) >= rule.Capacity ? Describe(CommandResult.MarketFull) : null)
            : new SheetAction(SheetCommand.Use, "Comprar uma refeição",
                founder.Cargo is not null || colony.OnSale(ResourceKind.Food) == 0 || founder.GetNeed(NeedKind.Food).Value >= rule.MealBelow ? Describe(CommandResult.NothingToTrade)
                : colony.PurseOf(founder) < colony.PriceOf(ResourceKind.Food) ? Describe(CommandResult.NotEnoughCoins) : null));
        if (colony.AreCoinsKnown && colony.IsLedgerKnown)
        {
            actions.Add(new SheetAction(SheetCommand.ShowCoins, "Ver moedas e preços"));
        }
    }

    private static string AddWorkshop(Colony colony, Building workshop, List<SheetLine> lines, List<SheetAction> actions)
    {
        if (colony.BusinessIn(workshop) is not { } business)
        {
            if (colony.FounderBusiness is null)
            {
                var price = colony.Rules.Businesses.OpenCoins;
                actions.Add(new SheetAction(SheetCommand.Use, $"Abrir o seu negócio ({Coins(price)})",
                    !colony.AreBusinessesKnown ? Describe(CommandResult.NeedsMarket)
                    : colony.PurseOf(colony.Founder) < price ? Describe(CommandResult.NotEnoughCoins) : null));
            }

            return "Vazia, à espera de quem abra um negócio.";
        }

        lines.Add(new SheetLine("Dono", colony.FindPerson(business.OwnerId) is { } owner ? Called(owner) : NameOf(colony, business.OwnerId)));
        lines.Add(new SheetLine("Prepara", Name(business.Good).ToLowerInvariant(), Resource: business.Good));
        lines.Add(new SheetLine("Moedas do negócio", $"{business.Coins}"));
        lines.Add(new SheetLine("Contratados", business.Employees.Count == 0 ? "ninguém" : JoinNames(business.Employees.Select(e => NameOf(colony, e.PersonId)))));
        if (IsOurs(business, colony))
        {
            var cargo = colony.Founder.Cargo;
            actions.Add(new SheetAction(SheetCommand.Use, "Preparar o que você carrega",
                colony.Market is null ? Describe(CommandResult.NeedsMarket)
                : cargo is not { Hides: 0 } load || load.Resource != business.Good ? $"Traga {Name(business.Good).ToLowerInvariant()} nas mãos."
                : colony.OnSale(load.Resource) >= colony.Rules.Market.Capacity ? Describe(CommandResult.MarketFull) : null));
        }

        if (colony.IsLedgerKnown)
        {
            actions.Add(new SheetAction(SheetCommand.ShowBusinesses, "Ver as contas"));
        }

        return Reason(business, colony);
    }

    /// <summary>O estado da construção, nas que se gastam com o tempo.</summary>
    private static void AddCondition(Colony colony, Building building, List<SheetLine> lines)
    {
        if (!colony.Wears(building) || !colony.IsUpkeepKnown)
        {
            return;
        }

        lines.Add(new SheetLine("Conservação", $"{building.Condition}%", building.Condition / 100f, IsBad: colony.NeedsRepair(building)));
        if (colony.IsLeaking(building))
        {
            lines.Add(new SheetLine(building.Kind switch
            {
                BuildingKind.Tent => "   Tem goteira, e isso pesa no humor",
                BuildingKind.Storehouse => "   Tem goteira: a chuva estraga a comida",
                _ => "   A cerca caiu: os bichos podem fugir",
            }, IsBad: true));
        }

        var menders = colony.People.Where(p => IsWorkingAt(p, building)).Select(Called).ToList();
        if (menders.Count > 0 && building.Rebuild is null)
        {
            lines.Add(new SheetLine("   Consertando", JoinNames(menders)));
        }
    }

    private static void AddGoing(Colony colony, GridPosition cell, List<SheetAction> actions) =>
        actions.Add(new SheetAction(SheetCommand.GoThere, "Ir até aqui", colony.Founder is { StepTarget: null } founder && founder.Position == cell ? "Você já está aqui." : null));

    public static string Called(Person person) => person.IsFounder ? $"{person.Name} (você)" : person.Name;

    private static string FirstLine(string text) => text.Split('\n')[0];
}
