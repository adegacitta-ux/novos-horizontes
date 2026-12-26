using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Como um morador recebeu quem lidera, com o motivo que mais pesou.</summary>
public sealed record LeaderView(AcceptanceLevel Level, AcceptanceCause? Cause);

/// <summary>Quantos apoiariam, aceitariam e desconfiariam de alguém no comando.</summary>
public sealed record Reception(int Supporters, int Accepting, int Doubters);

/// <summary>
/// A troca de liderança. <see cref="Founder"/> é sempre quem o jogador controla: o fundador e, depois, quem o sucede.
/// </summary>
public sealed partial class Colony
{
    private readonly List<LeadershipTerm> _terms = [];
    private int _heirNamedDay;

    /// <summary>Quem governou, do fundador até hoje.</summary>
    public IReadOnlyList<LeadershipTerm> Terms => _terms;

    /// <summary>A sucessão que espera o jogador. O tempo não anda até ela se resolver.</summary>
    public SuccessionPlan? PendingSuccession { get; private set; }

    /// <summary>O herdeiro anunciado ou, na regência, o filho que está crescendo.</summary>
    public Person? Heir => _heirId is { } id && _people.Find(p => p.Id == id) is { IsAlive: true } heir ? heir : null;

    private int? _heirId;

    /// <summary>Se quem lidera só cuida da cidade até o herdeiro crescer.</summary>
    public bool IsRegency => _terms[^1].How == SuccessionKind.Regency;

    /// <summary>De quem se conta o parentesco: na regência, do último líder de verdade.</summary>
    private int LineLeaderId => _terms.FindLast(t => t.How != SuccessionKind.Regency)!.PersonId;

    public CommandResult CanNameHeir(int personId) =>
        !Founder.IsAlive ? CommandResult.GameOver
        : !IsFamilyKnown || IsRegency ? CommandResult.NotAvailableYet
        : _people.Find(p => p.Id == personId) is not { IsAlive: true, IsFounder: false } person
            || KinshipOf(person) == Kinship.Unrelated ? CommandResult.InvalidTarget
        : StageOf(person) == LifeStage.Child ? CommandResult.TooYoung
        : _heirId == personId ? CommandResult.NothingToDo
        : CommandResult.Ok;

    /// <summary>Anuncia quem vai continuar a gestão. O grupo precisa de alguns dias para se acostumar com a ideia.</summary>
    public CommandResult NameHeir(int personId)
    {
        var result = CanNameHeir(personId);
        if (result == CommandResult.Ok)
        {
            (_heirId, _heirNamedDay) = (personId, Time.Day);
            Report(new GameEvent(EventKind.HeirNamed, Time.TotalMinutes, personId));
        }

        return result;
    }

    /// <summary>Como o grupo receberia o candidato, para o jogador pesar a escolha.</summary>
    public Reception ReceptionOf(int candidateId)
    {
        var views = ViewsOn(FindPerson(candidateId)!, PendingSuccession!).Select(v => v.View.Level).ToList();
        return new Reception(
            views.Count(v => v == AcceptanceLevel.Supports), views.Count(v => v == AcceptanceLevel.Accepts),
            views.Count(v => v == AcceptanceLevel.Doubts));
    }

    /// <summary>Entrega o comando a um dos candidatos da sucessão pendente.</summary>
    public CommandResult ChooseSuccessor(int personId)
    {
        if (PendingSuccession is not { } plan || plan.Candidates.All(c => c.PersonId != personId))
        {
            return CommandResult.InvalidTarget;
        }

        var (former, next) = (Founder, FindPerson(personId)!);
        foreach (var (person, view, trust) in ViewsOn(next, plan))
        {
            person.LeaderView = view;
            person.Trust = trust;
        }

        PendingSuccession = null;
        (_heirId, _heirNamedDay) = (plan.FutureHeirId, Time.Day);
        _terms[^1] = _terms[^1] with { ToDay = Time.Day };
        var kind = former == next ? SuccessionKind.GroupMemberSucceeds : plan.Kind;
        _terms.Add(new LeadershipTerm(next.Id, kind, Time.Day));
        if (former != next)
        {
            former.IsFounder = false;
            former.LeaderView = null;
            next.IsFounder = true;
            next.LeaderView = null;
            next.Assignment = Assignment.None;
            next.Choice = null;
            (next.WaitedMinutes, next.IsStaying) = (0, false);
            next.Trade = null;
            next.IsTakingTimeOff = next.WantsToLeave = false;
            next.UnhappyMinutes = 0;
            next.SetOrder(null);
            _heading = default;
            if (OwnTentOf(next) is null)
            {
                ClaimEmptyTent(next);
            }
        }

        Report(new GameEvent(EventKind.LeaderChanged, Time.TotalMinutes, next.Id, OtherId: former.Id, Succession: kind));
        return CommandResult.Ok;
    }

    private Kinship KinshipOf(Person person) => Lineage.KinshipOf(person.Id, LineLeaderId, _terms[0].PersonId);

    /// <summary>Se quem lidera morreu, vê quem pode assumir. Sem ninguém, a partida termina.</summary>
    private void PlanSuccession()
    {
        if (Founder.IsAlive)
        {
            EndRegency();
            return;
        }

        var residents = _people.Where(p => p is { IsAlive: true, IsFounder: false }).ToList();
        var plan = SuccessionPlan.For(Rules.Succession, [.. residents.Select(AsSuccessor)], _heirId);
        PendingSuccession = plan.Kind == SuccessionKind.Nobody ? null : plan;
        if (IsOver)
        {
            CloseStory();
        }
    }

    private Successor AsSuccessor(Person person) => new(
        person.Id, AgeOf(person), KinshipOf(person),
        _people.Where(p => p != person && p.IsAlive).Sum(p => BondBetween(person, p)?.Affinity ?? 0));

    /// <summary>Quando o herdeiro da regência vira adulto, o jogador decide entre ele e o regente.</summary>
    private void EndRegency()
    {
        if (!IsRegency)
        {
            return;
        }

        if (Heir is not { } heir)
        {
            // O herdeiro morreu ou partiu: vale outro filho menor ou, sem nenhum, o regente fica.
            _heirId = _people.Where(p => p is { IsAlive: true, IsFounder: false } && KinshipOf(p) == Kinship.Child)
                .MinBy(p => p.AgeFromDay)?.Id;
            if (_heirId is null)
            {
                _terms[^1] = _terms[^1] with { How = SuccessionKind.GroupMemberSucceeds };
            }
        }
        else if (IsAdult(heir) && !IsNight)
        {
            PendingSuccession = new SuccessionPlan(SuccessionKind.HeirComesOfAge, [AsSuccessor(heir), AsSuccessor(Founder)]);
        }
    }

    /// <summary>A opinião e a confiança inicial de cada morador se <paramref name="next"/> assumir.</summary>
    private List<(Person Person, LeaderView View, int Trust)> ViewsOn(Person next, SuccessionPlan plan)
    {
        var rule = Rules.Succession.Acceptance;
        var former = Founder;
        var kind = former == next ? SuccessionKind.GroupMemberSucceeds : plan.Kind;
        var change = new LeadershipChange(
            kind, AgeOf(next), Enum.GetValues<SkillKind>().Max(s => SkillPercent(next, s)) - 100,
            WasPrepared: _heirId == next.Id && Time.Day - _heirNamedDay >= rule.PreparedAfterDays,
            WasSudden: !former.IsAlive && StageOf(former) != LifeStage.Elder);
        var isFamilyChoice = plan.Kind is SuccessionKind.ChildSucceeds or SuccessionKind.RelativeSucceeds or SuccessionKind.HeirComesOfAge;
        var views = new List<(Person, LeaderView, int)>();
        foreach (var person in _people.Where(p => p.IsAlive && p != next && CanWork(p)))
        {
            var wasPassedOver = isFamilyChoice && person != former && plan.Candidates.Any(c => c.PersonId == person.Id);
            var factors = Acceptance.FactorsOf(rule, change, new Witness(
                BondBetween(person, next)?.Affinity ?? 0, BondBetween(person, former)?.Affinity ?? 0, wasPassedOver));
            var level = Acceptance.LevelOf(rule, factors);
            var cause = level switch
            {
                AcceptanceLevel.Supports => factors[0].Cause,
                AcceptanceLevel.Doubts => factors[^1].Cause,
                _ => (AcceptanceCause?)null,
            };
            // O regente que fica já é conhecido: a decisão soma ou tira, sem recomeçar do zero.
            var trust = former == next
                ? Math.Clamp(person.Trust + rule.Trust[level], 0, 100)
                : Acceptance.StartingTrust(rule, kind, level, person.Trust);
            views.Add((person, new LeaderView(level, cause), trust));
        }

        return views;
    }
}
