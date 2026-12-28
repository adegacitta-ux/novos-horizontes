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
    GetStone,
    CraftAxe,

    /// <summary>A primeira ferramenta feita na ilha: só precisa de madeira.</summary>
    WoodForBucket,
    CraftBucket,
    FinishCraft,
    WoodForWorkbench,
    StoneForWorkbench,
    PlaceWorkbench,
    FinishWorkbench,
    CraftRod,
    GoFishing,
    GetFirewood,
    CraftSpear,
    GoHunting,
    CraftCoat,
    StoreWoodForWinter,
    WoodForBenches,
    PlaceBenches,
    FinishBenches,
    WoodForHenHouse,
    PlaceHenHouse,
    FinishHenHouse,
    WoodForPigPen,
    PlacePigPen,
    FinishPigPen,

    WoodForField,
    PlaceField,
    FinishField,

    WoodForTorch,
    PlaceTorch,
    FinishTorch,

    WoodForMarket,
    PlaceMarket,
    FinishMarket,

    WoodForBoard,
    PlaceBoard,
    FinishBoard,

    /// <summary>Alguém cuida do que já está cheio enquanto falta madeira ou pedra.</summary>
    ChangeTask,

    /// <summary>Primeira missão: andar pelas redondezas; o andamento conta o que já foi reconhecido.</summary>
    LookAround,
    ChooseCamp,

    /// <summary>Levar ao acampamento o que veio no barco.</summary>
    Unload,
    WoodForFire,
    LightFire,

    /// <summary>Uma barraca para cada sobrevivente.</summary>
    ShelterAll,
    SpendFirstNight,

    /// <summary>No assentamento: responder a quem propôs uma obra.</summary>
    AnswerProposal,

    /// <summary>O grupo junta o material da obra aceita; não há nada a fazer.</summary>
    GroupGathers,

    /// <summary>O material está junto, e quem lidera quis escolher o lugar.</summary>
    PlaceProposed,

    /// <summary>O grupo ergue a obra que um morador propôs.</summary>
    GroupBuilds,

    /// <summary>No assentamento: dizer o que vem primeiro.</summary>
    SetPriorities,

    /// <summary>No assentamento: a próxima conquista da crônica.</summary>
    ReachMilestone,

    /// <summary>Depois de garantir o inverno, conhecer a parte ainda desconhecida da ilha.</summary>
    ExploreIsland,
}

/// <summary>Próximo passo sugerido, com o andamento quando ele é uma quantidade.</summary>
public sealed record Objective(ObjectiveKind Kind, int Progress = 0, int Target = 0, MilestoneKind? Milestone = null, BuildingKind? Building = null);

/// <summary>
/// Ensina o jogo aos poucos: indica um passo por vez, só sobre desafios que o jogador já conhece.
/// O passo vem do estado da partida, então continua certo depois de carregar um save.
/// </summary>
public static class Guide
{
    /// <summary>Nulo quando não há nada novo para ensinar.</summary>
    public static Objective? Next(Colony colony) =>
        NextStep(colony) ?? (colony.CountToReassign() is > 0 and var count ? new Objective(ObjectiveKind.ChangeTask, 0, count) : null);

    private static Objective? NextStep(Colony colony)
    {
        if (colony.IsOver)
        {
            return null;
        }

        if (MissionStep(colony) is { } mission)
        {
            return mission;
        }

        var tent = colony.TentOf(colony.Founder);
        if (tent is { IsComplete: true } && colony.IsNeedActive(NeedKind.Shelter)
            && colony.Founder.GetNeed(NeedKind.Shelter).Value < colony.Rules.Rain.WarmUpBelow
            && colony.Founder.Order?.Kind != OrderKind.Rest)
        {
            return new Objective(ObjectiveKind.WarmUp);
        }

        // No assentamento, os moradores cuidam da água e da comida por conta própria.
        var isCamping = colony.Mission == MissionStage.Camping;
        if (!colony.IsSettlement && !isCamping && !IsSupplied(colony, NeedKind.Water, ResourceKind.Water, Assignment.Water))
        {
            return new Objective(ObjectiveKind.GetWater);
        }

        if (!colony.IsSettlement && !isCamping && colony.IsNeedKnown(NeedKind.Food)
            && !IsSupplied(colony, NeedKind.Food, ResourceKind.Food, Assignment.Food))
        {
            return new Objective(ObjectiveKind.GetFood);
        }

        if (colony.Proposal is { State: ProposalState.Asked } asked)
        {
            return new Objective(ObjectiveKind.AnswerProposal, Building: asked.Building);
        }

        if (colony.Proposal is { State: ProposalState.AwaitingPlace } ready && colony.AreSavingsReady)
        {
            return new Objective(ObjectiveKind.PlaceProposed, Building: ready.Building);
        }

        if (FirstTool(colony, tent) is { } first)
        {
            return first;
        }

        if (isCamping)
        {
            return ShelterStep(colony);
        }

        if (colony.IsAvailable(BuildingKind.Tent) && tent is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Tent, tent,
                ObjectiveKind.WoodForTent, ObjectiveKind.PlaceTent, ObjectiveKind.FinishTent);
        }

        var warehouse = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Storehouse);
        if (Asks(warehouse) && colony.IsAvailable(BuildingKind.Storehouse) && warehouse is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Storehouse, warehouse,
                ObjectiveKind.WoodForWarehouse, ObjectiveKind.PlaceWarehouse, ObjectiveKind.FinishWarehouse);
        }

        var benches = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Benches);
        if (Asks(benches) && colony.IsMoodKnown && benches is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Benches, benches,
                ObjectiveKind.WoodForBenches, ObjectiveKind.PlaceBenches, ObjectiveKind.FinishBenches);
        }

        var henHouse = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.HenHouse);
        if (Asks(henHouse) && colony.IsAvailable(BuildingKind.HenHouse) && henHouse is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.HenHouse, henHouse,
                ObjectiveKind.WoodForHenHouse, ObjectiveKind.PlaceHenHouse, ObjectiveKind.FinishHenHouse);
        }

        var pigPen = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.PigPen);
        if (Asks(pigPen) && colony.IsAvailable(BuildingKind.PigPen) && pigPen is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.PigPen, pigPen,
                ObjectiveKind.WoodForPigPen, ObjectiveKind.PlacePigPen, ObjectiveKind.FinishPigPen);
        }

        var field = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Field);
        if (Asks(field) && colony.IsAvailable(BuildingKind.Field) && field is not { IsComplete: true } && (field is not null || colony.CanStillSow))
        {
            return ForBuilding(
                colony, BuildingKind.Field, field,
                ObjectiveKind.WoodForField, ObjectiveKind.PlaceField, ObjectiveKind.FinishField);
        }

        var torch = colony.Buildings.FirstOrDefault(b => b is { Kind: BuildingKind.Torch, IsComplete: false, ProposedBy: null });
        if (torch is not null || (Asks(null) && colony.IsAvailable(BuildingKind.Torch) && colony.ExposedPens > 0
            && colony.Buildings.Count(b => b.Kind == BuildingKind.Torch) < colony.LimitOf(BuildingKind.Torch)))
        {
            return ForBuilding(
                colony, BuildingKind.Torch, torch,
                ObjectiveKind.WoodForTorch, ObjectiveKind.PlaceTorch, ObjectiveKind.FinishTorch);
        }

        var market = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Market);
        if (Asks(market) && colony.IsAvailable(BuildingKind.Market) && market is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Market, market,
                ObjectiveKind.WoodForMarket, ObjectiveKind.PlaceMarket, ObjectiveKind.FinishMarket);
        }

        var board = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Board);
        if (Asks(board) && colony.IsSettlement && colony.IsAvailable(BuildingKind.Board) && board is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Board, board,
                ObjectiveKind.WoodForBoard, ObjectiveKind.PlaceBoard, ObjectiveKind.FinishBoard);
        }

        if (!colony.IsSettlement && colony.AreWolvesKnown && !colony.IsNight && colony.Stock[ResourceKind.Wood] < colony.FirewoodPerNight)
        {
            return new Objective(ObjectiveKind.GetFirewood, colony.Stock[ResourceKind.Wood], colony.FirewoodPerNight);
        }

        // No outono a roupa vem antes da vara: quem passa a noite mais fria sem ela enfraquece.
        if (colony.IsCraftingKnown && (colony.Season == Season.Autumn
            ? NextHunt(colony) ?? NextTool(colony) : NextTool(colony) ?? NextHunt(colony)) is { } step)
        {
            return step;
        }

        if (ProposedStep(colony) is { } proposed)
        {
            return proposed;
        }

        if (colony.IsSettlement && colony.Season != Season.Autumn)
        {
            return SettlementStep(colony);
        }

        if (colony.Season == Season.Autumn)
        {
            var food = colony.Stock[ResourceKind.Food];
            var wood = colony.Stock[ResourceKind.Wood];
            if (food < colony.WinterFoodTarget)
            {
                return new Objective(ObjectiveKind.StoreFoodForWinter, food, colony.WinterFoodTarget);
            }

            if (wood < colony.WinterWoodTarget)
            {
                return new Objective(ObjectiveKind.StoreWoodForWinter, wood, colony.WinterWoodTarget);
            }
        }

        // Dias 8 a 11: com a reserva de inverno garantida, a próxima etapa é conhecer a ilha.
        if (!colony.IsSettlement && colony.Time.Day is >= 8 and <= 11
            && colony.Stock[ResourceKind.Food] >= colony.WinterFoodTarget
            && colony.Stock[ResourceKind.Wood] >= colony.WinterWoodTarget
            && colony.HasUnseenLand)
        {
            return new Objective(ObjectiveKind.ExploreIsland, colony.ExploredPercent, 100);
        }

        return colony.IsSettlement ? SettlementStep(colony) : null;

        // Quando a própria vila propõe as obras, o guia só fala das que o jogador começou.
        bool Asks(Building? site) => site is null ? !colony.ProposesWorks : site.ProposedBy is null;
    }

    /// <summary>O andamento da obra que um morador propôs: o material que falta ou o trabalho do grupo.</summary>
    private static Objective? ProposedStep(Colony colony)
    {
        if (colony.Proposal is { } open && !colony.AreSavingsReady)
        {
            return new Objective(
                ObjectiveKind.GroupGathers,
                Gathered(ResourceKind.Wood) + Gathered(ResourceKind.Stone),
                colony.ReservedOf(ResourceKind.Wood) + colony.ReservedOf(ResourceKind.Stone),
                Building: open.Building);
        }

        return colony.Buildings.FirstOrDefault(b => b is { IsComplete: false, ProposedBy: not null }) is { } site
            ? new Objective(ObjectiveKind.GroupBuilds, site.WorkDone, colony.Rules.Buildings[site.Kind].WorkMinutes, Building: site.Kind) : null;

        int Gathered(ResourceKind resource) => Math.Min(colony.Stock[resource], colony.ReservedOf(resource));
    }

    /// <summary>
    /// Entre uma novidade e outra, o assentamento sempre tem um rumo: primeiro as prioridades, depois a próxima conquista
    /// da crônica que já está ao alcance e, com todas feitas, a reserva do próximo inverno.
    /// </summary>
    private static Objective? SettlementStep(Colony colony)
    {
        if (!colony.IsMoodKnown && colony.Priorities.Values.All(p => p == PriorityLevel.Normal))
        {
            return new Objective(ObjectiveKind.SetPriorities);
        }

        if (NextMilestone(colony) is { } next)
        {
            return next;
        }

        var (food, wood) = (colony.Stock[ResourceKind.Food], colony.Stock[ResourceKind.Wood]);
        return food < colony.StorageCapacity * 9 / 10 ? new Objective(ObjectiveKind.StoreFoodForWinter, food, colony.StorageCapacity)
            : wood < colony.StorageCapacity * 9 / 10 ? new Objective(ObjectiveKind.StoreWoodForWinter, wood, colony.StorageCapacity)
            : null;
    }

    /// <summary>A próxima conquista da crônica que já está ao alcance; nulo quando nenhuma está.</summary>
    internal static Objective? NextMilestone(Colony colony)
    {
        var living = colony.People.Count(p => p.IsAlive);
        if (colony.IsTrustKnown && !colony.HasReached(MilestoneKind.Trusted))
        {
            return Reach(MilestoneKind.Trusted, colony.AverageTrust, colony.Rules.Trust.TrustsFrom);
        }

        if (colony.IsAvailable(BuildingKind.PigPen) && !colony.HasReached(MilestoneKind.Herds))
        {
            return Reach(MilestoneKind.Herds);
        }

        if (colony.IsAvailable(BuildingKind.Torch) && !colony.HasReached(MilestoneKind.SafeNights))
        {
            return Reach(MilestoneKind.SafeNights, Math.Min(colony.Buildings.Count(b => b is { Kind: BuildingKind.Torch, IsComplete: true }), colony.Rules.Torches.SafeFrom), colony.Rules.Torches.SafeFrom);
        }

        if (colony.IsMoodKnown && !colony.HasReached(MilestoneKind.FirstCouple))
        {
            return Reach(MilestoneKind.FirstCouple);
        }

        if (colony.Time.Day >= colony.Rules.Visits.FirstDay && !colony.HasReached(MilestoneKind.FullHouse))
        {
            return Reach(MilestoneKind.FullHouse, living, colony.Rules.Visits.MaxPeople);
        }

        if (colony.IsTrustKnown && !colony.HasReached(MilestoneKind.WordKept))
        {
            return Reach(MilestoneKind.WordKept);
        }

        return null;
    }

    /// <summary>Os objetivos da primeira missão e o andamento de cada um; vazio em partidas sem ela.</summary>
    public static IReadOnlyList<(MissionGoal Goal, int Progress, int Target)> MissionGoals(Colony colony)
    {
        if (colony.Mission == MissionStage.None)
        {
            return [];
        }

        var tent = colony.TentOf(colony.Founder);
        var cost = colony.Rules.Buildings[BuildingKind.Tent].WoodCost;
        var living = colony.People.Count(p => p.IsAlive);
        return
        [
            (MissionGoal.ChooseCamp, colony.Mission == MissionStage.Landing ? 0 : 1, 1),
            (MissionGoal.GatherWood, tent is not null ? cost : Math.Min(cost, colony.Stock[ResourceKind.Wood]), cost),
            (MissionGoal.BuildTent, tent is { IsComplete: true } ? 1 : 0, 1),
            (MissionGoal.LightFire, colony.IsFireBuilt ? 1 : 0, 1),
            (MissionGoal.FirstTool, colony.HasMadeTool ? 1 : 0, 1),
            (MissionGoal.ShelterAll, colony.People.Count(p => p.IsAlive && colony.TentOf(p) is { IsComplete: true }), living),
        ];
    }

    /// <summary>
    /// O que cabe ao dia de hoje na primeira semana, mais o que ficou dos dias anteriores e ainda importa. Vazio fora dela.
    /// </summary>
    public static IReadOnlyList<WeekTask> WeekTasks(Colony colony)
    {
        if (!colony.IsFirstWeek)
        {
            return [];
        }

        var rule = colony.Rules.FirstWeek;
        var (day, living) = (colony.Time.Day, colony.People.Count(p => p.IsAlive));
        var tasks = new List<WeekTask>();
        var supplies = living * rule.SuppliesPerPerson;

        // Só o dia de hoje cobra água e comida: elas voltam a faltar, e os avisos já cuidam disso.
        if (day == 2)
        {
            Add(2, WeekGoal.Provisions, colony.Decisions.Any(d => d.Dilemma == DilemmaKind.Provisions) ? 1 : 0, 1);
            Add(2, WeekGoal.Water, colony.Stock[ResourceKind.Water], supplies);
            Add(2, WeekGoal.Food, colony.Stock[ResourceKind.Food], supplies);
        }

        Add(2, WeekGoal.Tents, colony.People.Count(p => p.IsAlive && colony.TentOf(p) is { IsComplete: true }), living);
        Add(2, WeekGoal.FirstTool, colony.HasMadeTool ? 1 : 0, 1);
        if (day == 3)
        {
            Add(3, WeekGoal.GiveTasks, colony.People.Count(p => p.IsAlive && !p.IsFounder && p.Assignment != Assignment.None), living - 1);
        }

        Add(4, WeekGoal.Storehouse, colony.Buildings.Any(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }) ? 1 : 0, 1);
        if (day is 5 or 6)
        {
            var needed = colony.FirewoodPerNight * 2;
            Add(day, WeekGoal.Firewood, colony.Stock[ResourceKind.Wood], needed);
        }

        if (day == 6)
        {
            Add(6, WeekGoal.KeepFire, colony.IsFireLit ? 1 : 0, 1);
        }

        if (day == 7)
        {
            Add(7, WeekGoal.WinterFood, colony.Stock[ResourceKind.Food], colony.WinterFoodTarget);
        }

        foreach (var person in colony.People.Where(p => p.IsAlive))
        {
            if (colony.WishOf(person) is { } wish)
            {
                var (progress, target) = colony.IsWishGranted(person) ? (1, 1) : colony.ProgressOf(wish);
                tasks.Add(new WeekTask(WeekGoal.Wish, Math.Min(progress, target), target, person.Id));
            }
        }

        return tasks;

        void Add(int due, WeekGoal goal, int progress, int target)
        {
            // O que já estava feito antes do dia em que caberia não vira tarefa.
            if (due > day || (due < day && progress >= target))
            {
                return;
            }

            tasks.Add(new WeekTask(goal, Math.Min(progress, target), target, IsLate: due < day));
        }
    }

    /// <summary>
    /// Os passos da primeira missão até a fogueira acesa: conhecer o entorno, escolher o lugar, descarregar, montar a
    /// barraca. Falta de água passa à frente de tudo.
    /// </summary>
    private static Objective? MissionStep(Colony colony)
    {
        if (colony.Mission == MissionStage.Landing)
        {
            // Água e árvores bastam para uma boa escolha; o resto é curiosidade.
            return colony.Sights.Contains(Sight.Water) && colony.Sights.Contains(Sight.Trees)
                ? new Objective(ObjectiveKind.ChooseCamp)
                : new Objective(ObjectiveKind.LookAround, colony.Sights.Count, Enum.GetValues<Sight>().Length);
        }

        var tent = colony.TentOf(colony.Founder);
        if (colony.Mission != MissionStage.Camping)
        {
            return !colony.IsFireBuilt && tent is { IsComplete: true } ? FireStep(colony) : null;
        }

        if (colony.StillUnloading is > 0 and var carrying)
        {
            var living = colony.People.Count(p => p.IsAlive);
            return new Objective(ObjectiveKind.Unload, living - carrying, living);
        }

        if (colony.Stock[ResourceKind.Water] < colony.Rules.FirstMission.UrgentWater
            && !IsSupplied(colony, NeedKind.Water, ResourceKind.Water, Assignment.Water))
        {
            return new Objective(ObjectiveKind.GetWater);
        }

        if (tent is not { IsComplete: true })
        {
            return ForBuilding(
                colony, BuildingKind.Tent, tent,
                ObjectiveKind.WoodForTent, ObjectiveKind.PlaceTent, ObjectiveKind.FinishTent);
        }

        return colony.IsFireBuilt ? null : FireStep(colony);
    }

    private static Objective FireStep(Colony colony)
    {
        var rule = colony.Rules.FirstMission;
        return colony.IsFireLaid
            ? new Objective(ObjectiveKind.LightFire, colony.FireWork, rule.FireMinutes)
            : colony.Stock[ResourceKind.Wood] < rule.FireWood
                ? new Objective(ObjectiveKind.WoodForFire, colony.Stock[ResourceKind.Wood], rule.FireWood)
                : new Objective(ObjectiveKind.LightFire, 0, rule.FireMinutes);
    }

    /// <summary>Com a fogueira acesa, falta um teto para cada um; à noite, resta esperar a manhã.</summary>
    private static Objective ShelterStep(Colony colony)
    {
        var living = colony.People.Count(p => p.IsAlive);
        var sheltered = colony.People.Count(p => p.IsAlive && colony.TentOf(p) is { IsComplete: true });
        if (!colony.IsNight && sheltered < living)
        {
            return new Objective(ObjectiveKind.ShelterAll, sheltered, living);
        }

        // Com o dia ainda claro, alguém pode adiantar a água e a comida de amanhã.
        return colony.IsNight ? new Objective(ObjectiveKind.SpendFirstNight)
            : !HasHands(colony, Assignment.Water, ResourceKind.Water) ? new Objective(ObjectiveKind.GetWater)
            : colony.IsNeedKnown(NeedKind.Food) && !HasHands(colony, Assignment.Food, ResourceKind.Food) ? new Objective(ObjectiveKind.GetFood)
            : new Objective(ObjectiveKind.SpendFirstNight);
    }

    private static bool HasHands(Colony colony, Assignment assignment, ResourceKind resource) =>
        colony.People.Any(p => p.IsAlive && p.Assignment == assignment) || colony.Stock[resource] >= colony.StorageCapacity * 3 / 4;

    private static Objective Reach(MilestoneKind milestone, int progress = 0, int target = 0) =>
        new(ObjectiveKind.ReachMilestone, progress, target, milestone);

    /// <summary>No primeiro dia, um balde ensina a juntar madeira e a fabricar. Depois da barraca, o conselho é outro.</summary>
    private static Objective? FirstTool(Colony colony, Building? tent)
    {
        if (!colony.IsCraftingKnown || tent is { IsComplete: false } || (tent is not null && colony.Time.Day > 2) || colony.IsNight || colony.Tools.Any(t => t.Kind is not (ToolKind.Axe or ToolKind.Knife)))
        {
            return null;
        }

        if (colony.CraftJobs.Count > 0)
        {
            return NextTool(colony);
        }

        var (wood, cost) = (colony.Stock[ResourceKind.Wood], colony.Rules.Tools[ToolKind.Bucket].WoodCost);
        return new Objective(wood < cost ? ObjectiveKind.WoodForBucket : ObjectiveKind.CraftBucket, wood, cost);
    }

    /// <summary>Do machado novo à pescaria, passando pela bancada.</summary>
    private static Objective? NextTool(Colony colony)
    {
        if (colony.CraftJobs.Count > 0)
        {
            var job = colony.CraftJobs[0];
            return new Objective(ObjectiveKind.FinishCraft, job.WorkDone, colony.Rules.Tools[job.Kind].WorkMinutes);
        }

        if (colony.Tools.All(t => t.Kind != ToolKind.Axe))
        {
            return ForTool(colony, ToolKind.Axe, ObjectiveKind.CraftAxe);
        }

        if (!colony.HasWorkbench)
        {
            if (!colony.IsAvailable(BuildingKind.Workbench))
            {
                return null;
            }

            var rule = colony.Rules.Buildings[BuildingKind.Workbench];
            var stone = colony.Stock[ResourceKind.Stone];
            var site = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Workbench);
            return site is null && stone < rule.StoneCost
                ? new Objective(ObjectiveKind.StoneForWorkbench, stone, rule.StoneCost)
                : ForBuilding(
                    colony, BuildingKind.Workbench, site,
                    ObjectiveKind.WoodForWorkbench, ObjectiveKind.PlaceWorkbench, ObjectiveKind.FinishWorkbench);
        }

        // Pescar deixa de ser novidade quando a primeira vara é usada; daí em diante o jogador decide.
        var fishing = colony.Tools.Where(t => colony.Rules.Tools[t.Kind].Node == NodeKind.FishSpot).ToList();
        if (fishing.Count == 0)
        {
            return colony.Events.Any(e => e is { Kind: EventKind.ToolBroke, Tool: ToolKind.FishingRod or ToolKind.Net })
                ? null
                : ForTool(colony, ToolKind.FishingRod, ObjectiveKind.CraftRod);
        }

        return !colony.IsSettlement && fishing.All(t => t.UsesLeft == colony.Rules.Tools[t.Kind].Uses && t.HolderId is null)
            && colony.People.All(p => p.Assignment != Assignment.Fish)
                ? new Objective(ObjectiveKind.GoFishing)
                : null;
    }

    /// <summary>Da primeira lança à roupa quente de todos.</summary>
    private static Objective? NextHunt(Colony colony)
    {
        var dressed = colony.People.Count(p => p.IsAlive && colony.HasCoat(p));
        var living = colony.People.Count(p => p.IsAlive);
        if (!colony.IsHuntingKnown || dressed == living)
        {
            return null;
        }

        if (colony.Stock[ResourceKind.Hide] >= colony.Rules.Tools[ToolKind.Coat].HideCost)
        {
            return new Objective(ObjectiveKind.CraftCoat, dressed, living);
        }

        if (colony.Tools.All(t => t.Kind != ToolKind.Spear))
        {
            return ForTool(colony, ToolKind.Spear, ObjectiveKind.CraftSpear);
        }

        var hasPrey = colony.IsPlentiful(AnimalKind.Rabbit) || colony.IsPlentiful(AnimalKind.Boar);
        return hasPrey && colony.Founder.Order?.Kind != OrderKind.Hunt && colony.People.All(p => p.Assignment != Assignment.Hunt)
            ? new Objective(ObjectiveKind.GoHunting)
            : null;
    }

    private static Objective ForTool(Colony colony, ToolKind kind, ObjectiveKind craft)
    {
        var rule = colony.Rules.Tools[kind];
        var stone = colony.Stock[ResourceKind.Stone];
        return stone < rule.StoneCost
            ? new Objective(ObjectiveKind.GetStone, stone, rule.StoneCost)
            : new Objective(craft);
    }

    /// <summary>Alguém já cuida do recurso, ou há o bastante para não ser urgente.</summary>
    private static bool IsSupplied(Colony colony, NeedKind need, ResourceKind resource, Assignment assignment) =>
        colony.People.Any(p => p.IsAlive
            && (p.Assignment == assignment || (resource == ResourceKind.Food && p.Assignment == Assignment.Fish)))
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
