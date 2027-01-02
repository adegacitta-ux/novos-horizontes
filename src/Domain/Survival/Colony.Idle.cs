using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Por que alguém está sem trabalho durante o dia, das causas que o jogador mais pode resolver às que só pedem espera.</summary>
public enum IdleKind
{
    /// <summary>Antes do assentamento, ninguém deu uma tarefa à pessoa.</summary>
    NoTask,

    /// <summary>Há o que fazer, mas a meta está em Parar.</summary>
    Stopped,

    /// <summary>Há árvores, mas todas estão em matas que o jogador deixou em pousio.</summary>
    ForestFallow,

    /// <summary>As árvores que sobraram são novas, e o grupo as poupa.</summary>
    TreesGrowing,

    /// <summary>O grupo não tem a ferramenta que o trabalho exige.</summary>
    NoTool,

    /// <summary>As ferramentas existem, e todas estão com alguém.</summary>
    ToolInUse,
    NoMaterial,
    StockFull,
    NoPlaceForTent,
    Unreachable,
    NothingToBuild,

    /// <summary>A fonte existe, mas nada cresceu de novo.</summary>
    SourceEmpty,

    /// <summary>Ninguém achou ainda onde há isso; está na parte coberta da ilha.</summary>
    NotFoundYet,

    /// <summary>Os cardumes estão ralos, e o grupo espera que se recuperem.</summary>
    ShoalsThin,

    /// <summary>Restam só os casais, e o grupo não os caça.</summary>
    TooFewAnimals,

    /// <summary>Quem já está nisso basta.</summary>
    EnoughHands,
    GoalsMet,

    /// <summary>Há trabalho para a pessoa, e ela o pega na próxima vez que pensar.</summary>
    Deciding,

    /// <summary>O fundador parou de cortar por causa da noite e continua de manhã.</summary>
    Nightfall,

    /// <summary>Acordou mal e parou mais cedo; nada falta para a noite.</summary>
    StoppedEarly,

    /// <summary>Machucou-se no trabalho e se recupera.</summary>
    Recovering,

    /// <summary>No rodízio, já fez a sua parte do serviço ruim.</summary>
    DidTheirTurn,

    /// <summary>Dorme de dia, depois de uma noite de vigia.</summary>
    AfterWatch,

    /// <summary>Levou um susto e espera o perigo passar.</summary>
    Wary,

    /// <summary>Nenhuma causa conhecida: é falha a corrigir, e a tela não inventa um motivo.</summary>
    Unknown,
}

/// <param name="Count">Pessoas já no trabalho, ferramentas em uso ou material que há, conforme a causa.</param>
/// <param name="Target">Material necessário.</param>
public sealed record IdleCause(IdleKind Kind, Assignment Work = Assignment.None, Goal? Goal = null, int Count = 0, int Target = 0, ToolKind? Tool = null);

public sealed partial class Colony
{
    /// <summary>
    /// A causa confirmada pelas mesmas contas com que a pessoa escolhe o trabalho; nulo para quem não escolhe agora:
    /// de noite, quem lidera à espera do jogador, crianças, visitas e quem já faz algo.
    /// </summary>
    public IdleCause? WhyIdle(Person person)
    {
        if ((person.IsFounder && !IsFounderHelping) || person.IsVisitor || !person.IsAlive || IsNight || IsGathering || IsOver || !CanWork(person)
            || person.Order is { Kind: not (OrderKind.Move or OrderKind.Pastime) })
        {
            return null;
        }

        if (!IsSettlement && !person.IsFounder)
        {
            return person.Assignment == Assignment.None ? new IdleCause(IdleKind.NoTask)
                : WhyBlocked(person, person.Assignment) ?? new IdleCause(IdleKind.Deciding);
        }

        if (!person.IsFounder && IsAvailable(BuildingKind.Tent) && TentOf(person) is not { IsComplete: true })
        {
            return WhyNoTent(person);
        }

        if (IsSleepingAfterWatch(person))
        {
            return new IdleCause(IdleKind.AfterWatch);
        }

        if (person.Wound is not null && person.Choice is null)
        {
            return new IdleCause(IdleKind.Recovering);
        }

        if (HasStoppedEarly(person) && person.Choice is null)
        {
            return new IdleCause(IdleKind.StoppedEarly);
        }

        if (person.Choice is { } choice && person.Assignment != Assignment.None)
        {
            return (WhyBlocked(person, person.Assignment) ?? new IdleCause(IdleKind.Deciding)) with { Goal = choice.Goal };
        }

        var causes = Enum.GetValues<Goal>().Select(goal => (Goal: goal, Cause: WhyNot(person, goal))).Where(c => c.Cause is not null).ToList();
        return causes.Count == 0 ? new IdleCause(IdleKind.GoalsMet)
            : causes.Exists(c => c.Cause!.Kind == IdleKind.Deciding) ? new IdleCause(IdleKind.Deciding)
            : causes.OrderBy(c => c.Cause!.Kind is IdleKind.EnoughHands or IdleKind.DidTheirTurn or IdleKind.Unknown ? 1 : 0)
                .ThenByDescending(c => UrgencyOf(c.Goal, isOnIt: false, LevelIfMoving(c.Goal)) * Rules.Settlement.Weights[c.Goal])
                .First().Cause! with
            { Goal = causes.Count == 1 ? causes[0].Goal : null };
    }

    /// <summary>A prioridade da meta ou, se está em Parar, a que ela teria sem isso.</summary>
    private PriorityLevel LevelIfMoving(Goal goal) => _priorities[goal] == PriorityLevel.Stopped ? PriorityLevel.Normal : _priorities[goal];

    /// <summary>Por que a pessoa não atende à meta; nulo se nada falta nela.</summary>
    private IdleCause? WhyNot(Person person, Goal goal)
    {
        if (UrgencyOf(goal, isOnIt: false, LevelIfMoving(goal)) == 0)
        {
            return null;
        }

        if (AvoidsDanger(person, goal))
        {
            return new IdleCause(IdleKind.Wary);
        }

        if (HasDoneTurn(person, goal))
        {
            return new IdleCause(IdleKind.DidTheirTurn, Goal: goal);
        }

        var ways = WaysTo(goal).Where(IsAvailable).ToList();
        if (ways.Count == 0)
        {
            return null;
        }

        var blocks = ways.Select(way => WhyBlocked(person, way)).ToList();
        if (_priorities[goal] == PriorityLevel.Stopped)
        {
            return blocks.Contains(null) ? new IdleCause(IdleKind.Stopped, ways[blocks.IndexOf(null)], goal) : null;
        }

        if (!blocks.Contains(null))
        {
            return blocks.OfType<IdleCause>().MinBy(b => b.Kind)! with { Goal = goal };
        }

        var others = OthersOn(person, goal);
        return new IdleCause(HasEnoughHands(goal, others) ? IdleKind.EnoughHands : IdleKind.Deciding, ways[blocks.IndexOf(null)], goal, others);
    }

    /// <summary>O que impede a pessoa de fazer o trabalho agora; nulo se nada impede.</summary>
    private IdleCause? WhyBlocked(Person person, Assignment work)
    {
        switch (work)
        {
            case Assignment.Build:
                return HelpNearestSite(person) is not null ? null
                    : _buildings.Exists(b => b.IsUnderWork) ? new IdleCause(IdleKind.Unreachable, work)
                    : !_buildings.Exists(NeedsRepair) ? new IdleCause(IdleKind.NothingToBuild, work)
                    : !_buildings.Exists(b => NeedsRepair(b) && CanPayRepair(b))
                        ? new IdleCause(IdleKind.NoMaterial, work, Count: _stock[ResourceKind.Wood], Target: _buildings.Where(NeedsRepair).Min(b => RepairOf(b).WoodCost))
                    : new IdleCause(IdleKind.EnoughHands, work, Count: _people.Count(p => p.Order is { Kind: OrderKind.Repair }));
            case Assignment.Tend:
                return FindLivestockTask(person) is not null ? null
                    : new IdleCause(IdleKind.EnoughHands, work, Count: _people.Count(p => p != person && p.IsAlive && p.Choice?.Goal == Goal.Animals));
            case Assignment.Farm:
                return FieldFor(person) is not null ? null
                    : new IdleCause(IdleKind.EnoughHands, work, Count: _people.Count(p => p != person && p.IsAlive && p.Order is { Kind: OrderKind.Farm }));
            case Assignment.Clean:
                return LitterFor(person) is not null ? null
                    : new IdleCause(IdleKind.EnoughHands, work, Count: _people.Count(p => p != person && p.IsAlive && p.Order is { Kind: OrderKind.Clean }));
            case Assignment.Hunt:
                return WhyNoHunt(person);
            case Assignment.None:
                return new IdleCause(IdleKind.NoTask);
        }

        return WhyNoGathering(person, work, work switch
        {
            Assignment.Water => NodeKind.FreshWater,
            Assignment.Food => NodeKind.BerryBush,
            Assignment.Wood => NodeKind.Tree,
            Assignment.Stone => NodeKind.Boulder,
            _ => NodeKind.FishSpot,
        });
    }

    private IdleCause? WhyNoGathering(Person person, Assignment work, NodeKind kind)
    {
        if (_stock[Rules.Nodes[kind].Resource] >= StorageCapacity)
        {
            return new IdleCause(IdleKind.StockFull, work);
        }

        if (Rules.Nodes[kind].RequiresTool && !HasFreeTool(person, kind))
        {
            return WhyNoTool(work, k => Rules.Tools[k].Node == kind);
        }

        if (IsStillUnseen(work))
        {
            return new IdleCause(IdleKind.NotFoundYet, work);
        }

        var full = _nodes.Where(n => n.Kind == kind && !IsEmpty(n) && IsRevealed(n.Position)).ToList();
        if (full.Count == 0)
        {
            return new IdleCause(IdleKind.SourceEmpty, work);
        }

        var open = full.Where(CanGatherAutomatically).ToList();
        if (open.Count == 0)
        {
            return new IdleCause(full.Exists(IsInFallow) ? IdleKind.ForestFallow : IdleKind.TreesGrowing, work);
        }

        open.RemoveAll(n => !WouldGather(n));
        if (open.Count == 0)
        {
            return new IdleCause(IdleKind.ShoalsThin, work);
        }

        var free = open.Where(n => HasRoomFor(person, n)).ToList();
        if (free.Count == 0)
        {
            return new IdleCause(IdleKind.EnoughHands, work, Count: _people.Count(
                p => p != person && p.Order is { Kind: OrderKind.Gather } order && open.Exists(n => n.Id == order.TargetId)));
        }

        return Nearest(person, free, n => n.Position) is null ? new IdleCause(IdleKind.Unreachable, work) : null;
    }

    private IdleCause? WhyNoHunt(Person person)
    {
        if (_stock[ResourceKind.Food] >= StorageCapacity && MissingHides == 0)
        {
            return new IdleCause(IdleKind.StockFull, Assignment.Hunt);
        }

        if (CarcassFor(person) is not null || FindPrey(person) is not null)
        {
            return null;
        }

        if (IsStillUnseen(Assignment.Hunt))
        {
            return new IdleCause(IdleKind.NotFoundYet, Assignment.Hunt);
        }

        var prey = _animals.Where(a => IsRevealed(a.Position)).Select(a => a.Kind).Distinct().Where(k => Rules.Animals[k].CatchMinutes > 0 && IsPlentiful(k)).ToList();
        return prey.Count == 0 ? new IdleCause(IdleKind.TooFewAnimals, Assignment.Hunt)
            : prey.Exists(k => FreeWeapon(person, k) is not null)
                ? new IdleCause(IdleKind.EnoughHands, Assignment.Hunt, Count: _people.Count(p => p != person && p.Order is { Kind: OrderKind.Hunt }))
            : WhyNoTool(Assignment.Hunt, k => Rules.Tools[k].Prey.Any(prey.Contains));
    }

    private IdleCause WhyNoTool(Assignment work, Func<ToolKind, bool> serves)
    {
        var owned = _tools.Where(t => serves(t.Kind)).ToList();
        return owned.Count > 0 ? new IdleCause(IdleKind.ToolInUse, work, Count: owned.Count, Tool: owned[0].Kind)
            : new IdleCause(IdleKind.NoTool, work, Tool: Enum.GetValues<ToolKind>().Where(k => serves(k) && Rules.Tools.ContainsKey(k))
                .OrderByDescending(k => CanCraft(k) == CommandResult.Ok).Select(k => (ToolKind?)k).FirstOrDefault());
    }

    private IdleCause WhyNoTent(Person person)
    {
        var trees = _nodes.Where(n => n.Kind == NodeKind.Tree && !IsEmpty(n) && IsRevealed(n.Position)).ToList();
        var open = trees.Where(CanGatherAutomatically).ToList();
        return person.Cargo?.Amount >= Rules.Buildings[BuildingKind.Tent].WoodCost && ChooseHomeCell() is null ? new IdleCause(IdleKind.NoPlaceForTent)
            : IsStillUnseen(Assignment.Wood) ? new IdleCause(IdleKind.NotFoundYet, Assignment.Wood)
            : trees.Count == 0 ? new IdleCause(IdleKind.SourceEmpty, Assignment.Wood)
            : open.Count == 0 ? new IdleCause(trees.Exists(IsInFallow) ? IdleKind.ForestFallow : IdleKind.TreesGrowing, Assignment.Wood)
            : Nearest(person, open, n => n.Position) is null ? new IdleCause(IdleKind.Unreachable, Assignment.Wood)
            : new IdleCause(IdleKind.Deciding);
    }
}
