using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// No assentamento, quem sente falta de uma obra vem propor. Com um sim, o grupo junta o material, começa e termina.
/// O jogador continua podendo construir por conta própria, a qualquer hora.
/// </summary>
public sealed partial class Colony
{
    private readonly List<PostponedWork> _postponed = [];

    /// <summary>A obra proposta: à espera de resposta ou com o material sendo juntado. Uma por vez.</summary>
    public Proposal? Proposal { get; private set; }

    /// <summary>As obras que quem lidera adiou, com o dia em que alguém pode voltar ao assunto.</summary>
    public IReadOnlyList<PostponedWork> PostponedWorks => _postponed;

    /// <summary>Se a vila cuida de pensar nas próximas obras. Com as obras em "Parar", ninguém propõe nada.</summary>
    public bool ProposesWorks => IsSettlement && _priorities[Goal.Works] != PriorityLevel.Stopped;

    public CommandResult Answer(ProposalAnswer answer)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (Proposal is not { State: ProposalState.Asked } asked)
        {
            return CommandResult.InvalidTarget;
        }

        if (answer == ProposalAnswer.NotNow)
        {
            Postpone(asked.Building);
            return CommandResult.Ok;
        }

        _fieldsToOpen = asked.Reason == ProposalReason.MoreMouths ? FieldsInProposal - 1 : 0;
        Proposal = asked with { State = answer == ProposalAnswer.Accept ? ProposalState.Underway : ProposalState.AwaitingPlace };
        (SavingFor, _areSavingsReported) = (asked.Building, false);
        StartProposedWork();
        return CommandResult.Ok;
    }

    private void Postpone(BuildingKind kind)
    {
        _postponed.RemoveAll(p => p.Building == kind);
        _postponed.Add(new PostponedWork(kind, Time.Day + Rules.Proposals.DaysAfterNo));
        Proposal = null;
    }

    private void UpdateProposals()
    {
        OpenFields();
        if (Proposal is { } open)
        {
            // Quem lidera já fez a obra, ou mandou juntar para outra: a conversa acabou.
            if (HasReachedLimit(open.Building) || (open.State != ProposalState.Asked && SavingFor != open.Building)
                || FindPerson(open.PersonId) is not { IsAlive: true, DepartedAt: null })
            {
                SavingFor = SavingFor == open.Building ? null : SavingFor;
                Proposal = null;
            }
            else
            {
                StartProposedWork();
            }

            return;
        }

        if (Time.Hour != Rules.Proposals.Hour || Time.Minute != 0 || !ProposesWorks || Time.Day <= Rules.Settlement.StartDay)
        {
            return;
        }

        _postponed.RemoveAll(p => Time.Day > p.UntilDay);

        // No inverno a madeira é da fogueira; com uma obra em pé ou material guardado para outra, uma coisa por vez.
        if (Season == Season.Winter || EveningShortage is not null || SavingFor is not null
            || _buildings.Exists(b => !b.IsComplete && b.Kind != BuildingKind.Tent))
        {
            return;
        }

        foreach (var (kind, reason) in WantedWorks())
        {
            if (IsAvailable(kind) && !HasReachedLimit(kind) && !_postponed.Exists(p => p.Building == kind)
                && ProposerOf(reason) is { } person && ChooseSite(kind, reason) is { } place)
            {
                Proposal = new Proposal(kind, person.Id, reason, place, Time.TotalMinutes);
                return;
            }
        }
    }

    /// <summary>O que faz falta agora, do mais urgente ao que pode esperar.</summary>
    private IEnumerable<(BuildingKind Kind, ProposalReason Reason)> WantedWorks()
    {
        // A primavera é curta: se há o que semear, isto vem antes.
        if (CanStillSow && Field is null)
        {
            yield return (BuildingKind.Field, ProposalReason.LeanWinter);
        }
        else if (IsFieldShort)
        {
            yield return (BuildingKind.Field, ProposalReason.MoreMouths);
        }

        if (ExposedPens > 0)
        {
            yield return (BuildingKind.Torch, ProposalReason.DarkPen);
        }

        if (!_buildings.Exists(b => b.Kind == BuildingKind.Storehouse))
        {
            yield return (BuildingKind.Storehouse, ProposalReason.NoStore);
        }
        else if (FullestResource is not null)
        {
            yield return (BuildingKind.Storehouse, ProposalReason.FullStore);
        }

        yield return (BuildingKind.Workbench, ProposalReason.NoWorkbench);
        if (IsMoodKnown)
        {
            yield return (BuildingKind.Benches, ProposalReason.NoCircle);
        }

        yield return (BuildingKind.HenHouse, ProposalReason.NoPen);
        yield return (BuildingKind.PigPen, ProposalReason.NoPen);
        yield return (BuildingKind.Market, ProposalReason.NoMarket);
        yield return (BuildingKind.Board, ProposalReason.NoBoard);
        if (_buildings.Count(b => b.Kind == BuildingKind.Torch) < Rules.Torches.SafeFrom && DarkHomes().Any())
        {
            yield return (BuildingKind.Torch, ProposalReason.DarkNights);
        }
    }

    /// <summary>O que mais enche o estoque, se já quase não cabe.</summary>
    public ResourceKind? FullestResource =>
        new[] { ResourceKind.Food, ResourceKind.Wood, ResourceKind.Stone }
            .Where(r => _stock[r] * 100 >= StorageCapacity * Rules.Proposals.FullPercent)
            .OrderByDescending(r => _stock[r]).Cast<ResourceKind?>().FirstOrDefault();

    /// <summary>O fato da vida da pessoa que a leva a pedir essa obra; nulo quando nenhum fala dela.</summary>
    public Conviction? ConvictionBehind(Person person, ProposalReason reason) => ConvictionsOf(person).FirstOrDefault(c => c.Kind switch
    {
        ConvictionKind.Hunger or ConvictionKind.Rationing =>
            reason is ProposalReason.LeanWinter or ProposalReason.MoreMouths or ProposalReason.NoStore or ProposalReason.FullStore,
        ConvictionKind.Welcome => reason is ProposalReason.NoCircle or ProposalReason.NoBoard,
        _ => false,
    });

    /// <summary>Quem mais sente a falta: a obra vem de quem lida com aquilo todo dia.</summary>
    private Person? ProposerOf(ProposalReason reason)
    {
        // Quem vai continuar a vila fala primeiro do que a própria vida ensinou.
        if (Heir is { } heir && IsAdult(heir) && !heir.WantsToLeave && ConvictionBehind(heir, reason) is not null)
        {
            return heir;
        }

        var adults = _people.Where(p => p is { IsAlive: true, IsFounder: false, WantsToLeave: false } && StageOf(p) is LifeStage.Adult or LifeStage.Elder);
        return adults
            .OrderByDescending(p => reason switch
            {
                ProposalReason.DarkPen or ProposalReason.NoPen or ProposalReason.LeanWinter or ProposalReason.MoreMouths => SkillPercent(p, SkillKind.Nature),
                ProposalReason.NoCircle => p.Stress,
                ProposalReason.NoMarket => (p.Trade is null ? 0 : 1000) + SkillPercent(p, SkillKind.Handcraft),
                ProposalReason.NoBoard => _bonds.Count(b => b.Kind is BondKind.Friends or BondKind.Couple && b.Has(p.Id)),
                ProposalReason.DarkNights => TentOf(p) is { } home && !IsLitAtNight(home.Position) ? 1 : 0,
                ProposalReason.FullStore => SkillPercent(p, SkillKind.Strength),
                _ => SkillPercent(p, SkillKind.Handcraft),
            })
            .ThenBy(p => p.Id)
            .FirstOrDefault();
    }

    private IEnumerable<Building> DarkHomes() => _buildings.Where(b => b is { Kind: BuildingKind.Tent, IsComplete: true } && !IsLitAtNight(b.Position));

    /// <summary>Lugar mais perto de quem precisa da obra, com folga em volta e fora das trilhas quando possível.</summary>
    private GridPosition? ChooseSite(BuildingKind kind, ProposalReason reason)
    {
        if (reason == ProposalReason.MoreMouths)
        {
            return ChooseFieldSite();
        }

        var size = Rules.Buildings[kind].Size;
        var toLight = reason switch
        {
            ProposalReason.DarkPen => _buildings.Where(b => b.IsComplete && AnimalsIn(b).Any() && !IsLitAtNight(b.Position)).Select(b => b.Position).ToList(),
            ProposalReason.DarkNights => DarkHomes().Select(b => b.Position).ToList(),
            _ => [],
        };
        var sites = Map.Positions().Where(c => c.DistanceTo(Camp) <= Rules.Proposals.Reach && IsFree(c) && !FootprintOf(c, size).Any(IsOnPlaza));
        if (kind == BuildingKind.Torch)
        {
            // A tocha vai onde ilumina mais do que está no escuro.
            sites = sites.Where(c => LitFrom(c) > 0).OrderBy(c => IsTrail(c)).ThenByDescending(LitFrom).ThenBy(c => c.DistanceTo(Camp));
        }
        else
        {
            sites = sites
                .OrderBy(c => FootprintOf(c, size).Any(IsTrail) ? 2 : FootprintOf(c, size).All(g => _buildings.TrueForAll(b => DistanceTo(b, g) >= 2)) ? 0 : 1)
                .ThenBy(c => FootprintOf(c, size).Any(g => _nodes.Exists(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(g) <= 1)))
                .ThenBy(c => c.DistanceTo(Camp))
                .ThenBy(c => Math.Abs(c.X - Camp.X) + Math.Abs(c.Y - Camp.Y));
        }

        return sites.Cast<GridPosition?>().FirstOrDefault(c => CheckGround(kind, c!.Value) == CommandResult.Ok);

        int LitFrom(GridPosition cell) => toLight.Count(h => h.DistanceTo(cell) <= Rules.Torches.Radius);
    }

    private static IEnumerable<GridPosition> FootprintOf(GridPosition cell, int size) =>
        Enumerable.Range(0, size * size).Select(i => new GridPosition(cell.X + (i % size), cell.Y + (i / size)));

    /// <summary>Com o material junto, o grupo abre a obra no lugar combinado ou, se ele foi ocupado, no melhor que restar.</summary>
    private void StartProposedWork()
    {
        if (Proposal is not { State: ProposalState.Underway } underway || !AreSavingsReady
            || (Season == Season.Winter && _stock[ResourceKind.Wood] - ReservedOf(ResourceKind.Wood) < WoodPerNight * DaysLeftInSeason))
        {
            return;
        }

        var place = CheckGround(underway.Building, underway.Place) == CommandResult.Ok ? underway.Place : ChooseSite(underway.Building, underway.Reason);
        if (place is { } cell)
        {
            Place(underway.Building, cell);
        }
        else
        {
            // Não sobrou lugar nenhum: a ideia fica para outro dia.
            SavingFor = null;
            Postpone(underway.Building);
        }
    }

    private int DaysLeftInSeason => Rules.DaysPerSeason - ((Time.Day - 1) % Rules.DaysPerSeason);
}
