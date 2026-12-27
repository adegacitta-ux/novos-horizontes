using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O que passa de uma geração para a outra: a promessa que o herdeiro responde, a opinião que ele traz da vida que teve
/// e os valores pelos quais a família é lembrada. Nada disso bloqueia uma ordem do jogador.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Quando cada visitante que pediu para ficar ouviu um não. Contado a partir da 0.49.</summary>
    private readonly List<long> _turnedAway = [];

    /// <summary>Se quem herdou ainda precisa dizer o que faz com a promessa. Só a resposta do jogador encerra a conversa.</summary>
    public bool IsVowTurnDue { get; private set; }

    /// <summary>Árvores da ilha com pelo menos metade da madeira.</summary>
    public int StandingTrees => _nodes.Count(n => n.Kind == NodeKind.Tree && n.Amount * 100 >= CapacityOf(n) * TreeLowPercent);

    /// <summary>Com a promessa da mata adaptada, quantas árvores precisam ficar; zero fora disso.</summary>
    public int VowTreeFloor => Vow is { Kind: VowKind.Forest } vow && vow.Turns.LastOrDefault(t => t.Kind == VowTurnKind.Adapted) is { } turn
        ? turn.Amount * Rules.Heritage.TreesKeptPercent / 100
        : 0;

    /// <summary>Se mandar alguém embora agora quebra a promessa da porta aberta.</summary>
    public bool IsDoorPromised => Vow is { State: VowState.Standing, Kind: VowKind.OpenDoor } vow
        && (!vow.IsAdapted || TenthsOfDaysLeft(NeedKind.Food) >= Rules.Heritage.DoorFoodDays * 10);

    /// <summary>As respostas que cabem hoje. Sem o que guardar, só resta dizer que ela não pode mais ser cumprida.</summary>
    public IReadOnlyList<VowTurnKind> VowTurnOptions =>
        !IsVowTurnDue || Vow is not { } vow ? []
        : CanStillKeep(vow) ? vow.IsAdapted
            ? [VowTurnKind.Kept, VowTurnKind.Abandoned]
            : [VowTurnKind.Kept, VowTurnKind.Adapted, VowTurnKind.Abandoned]
        : [VowTurnKind.Impossible];

    /// <summary>A resposta de quem herdou. Uma promessa impossível não custa confiança a ninguém.</summary>
    public CommandResult AnswerVow(VowTurnKind turn)
    {
        if (!VowTurnOptions.Contains(turn))
        {
            return CommandResult.InvalidTarget;
        }

        var (vow, rule) = (Vow!, Rules.Heritage);
        var isSincere = OpinionOf(Founder) is not { } opinion ? (bool?)null : opinion.Leaning == turn;
        switch (turn)
        {
            case VowTurnKind.Kept:
                React(vow.Kind, Gain(rule.KeptTrust), Gain(rule.KeptTrustOfTouched));
                break;
            case VowTurnKind.Adapted:
                React(vow.Kind, 0, -Loss(rule.AdaptedTrustOfTouched));
                break;
            case VowTurnKind.Abandoned:
                React(vow.Kind, -Loss(rule.AbandonedTrust), -Loss(rule.AbandonedTrustOfTouched));
                break;
        }

        IsVowTurnDue = false;
        Vow = vow with
        {
            State = turn switch
            {
                VowTurnKind.Abandoned => VowState.Abandoned,
                VowTurnKind.Impossible => VowState.Impossible,
                _ => VowState.Standing,
            },
            Turns = [.. vow.Turns, new VowTurn(turn, Time.TotalMinutes, Founder.Id, turn == VowTurnKind.Adapted && vow.Kind == VowKind.Forest ? StandingTrees : 0)],
        };
        Report(new GameEvent(EventKind.VowInherited, Time.TotalMinutes, Founder.Id));
        return CommandResult.Ok;

        int Gain(int trust) => isSincere == false ? trust * rule.SincerePercent / 100 : trust;
        int Loss(int trust) => isSincere == true ? trust * rule.SincerePercent / 100 : trust;
    }

    private bool CanStillKeep(Vow vow) => vow.Kind != VowKind.Forest || StandingTrees > 0;

    /// <summary>Na primeira noite calma depois de assumir, quem herdou responde. A regência não: ela só guarda o lugar.</summary>
    private void UpdateHeirloom()
    {
        if (Vow is not { State: VowState.Standing } vow)
        {
            IsVowTurnDue = false;
        }
        else if (!IsVowTurnDue && IsCalmEvening && _terms.Count > 1 && !IsRegency && Time.Day > _terms[^1].FromDay
            && vow.PersonId != Founder.Id && !vow.Turns.Any(t => t.PersonId == Founder.Id))
        {
            IsVowTurnDue = true;
        }
    }

    /// <summary>A hora em que se fala do que importa: fogo aceso, nada faltando e nenhuma outra decisão no ar.</summary>
    private bool IsCalmEvening => Time.Hour == Rules.Vow.Hour && Time.Minute == 0 && IsFireLit && !IsRaining && EveningShortage is null
        && PendingDilemma is null && PendingSuccession is null;

    private void TurnSomeoneAway()
    {
        if (IsDoorPromised)
        {
            BreakVow(VowKind.OpenDoor);
        }
    }

    /// <summary>Adaptada, a promessa fala das crianças; inteira, de todos.</summary>
    private bool DoesHungerBreakVow(Person dead) => Vow is not { IsAdapted: true } || !IsAdult(dead);

    /// <summary>
    /// O que a pessoa faria com a promessa da vila, pelo fato da vida dela que mais pesa nesse assunto. Nulo quando nada do
    /// que ela viveu fala disso.
    /// </summary>
    public VowOpinion? OpinionOf(Person person)
    {
        if (Vow is not { } vow || vow.PersonId == person.Id)
        {
            return null;
        }

        foreach (var conviction in ConvictionsOf(person))
        {
            VowTurnKind? leaning = (conviction.Kind, vow.Kind) switch
            {
                (ConvictionKind.Hunger or ConvictionKind.Rationing, VowKind.Table) => VowTurnKind.Kept,
                (ConvictionKind.Hunger or ConvictionKind.Rationing, VowKind.OpenDoor or VowKind.Forest) => VowTurnKind.Adapted,
                (ConvictionKind.Welcome, VowKind.OpenDoor) => VowTurnKind.Kept,
                (ConvictionKind.Forest, VowKind.Forest) => VowTurnKind.Kept,
                (ConvictionKind.Boat or ConvictionKind.Believer, VowKind.Wreck) => VowTurnKind.Kept,
                (ConvictionKind.Truth, VowKind.Wreck) => VowTurnKind.Adapted,
                (ConvictionKind.Deceived, VowKind.Wreck) => VowTurnKind.Abandoned,
                (ConvictionKind.Grudge, _) => VowTurnKind.Abandoned,
                (ConvictionKind.Loyalty or ConvictionKind.Upbringing, _) => VowTurnKind.Kept,
                _ => null,
            };
            if (leaning is { } found)
            {
                return new VowOpinion(found, conviction);
            }
        }

        return null;
    }

    /// <summary>Os fatos da vida de alguém, do que mais pesa ao que menos pesa.</summary>
    public IReadOnlyList<Conviction> ConvictionsOf(Person person)
    {
        List<Conviction> facts = [];
        if (Kin(person).Where(p => p.DeathCause == NeedKind.Food).MaxBy(p => p.DiedAt) is { } starved)
        {
            facts.Add(new Conviction(ConvictionKind.Hunger, starved.Id, new GameTime(starved.DiedAt!.Value).Day));
        }

        if (JoinedDay(person) is { } joined)
        {
            facts.Add(new Conviction(ConvictionKind.Welcome, Day: joined));
        }

        if (TalentOf(person) == SkillKind.Nature || person.Habit == GestureKind.Stumps)
        {
            facts.Add(new Conviction(ConvictionKind.Forest));
        }

        if (IsTouchedBy(person, VowKind.Wreck) && IsFromOutside(person))
        {
            facts.Add(new Conviction(ConvictionKind.Boat));
        }

        if (Tale is { } tale && GrewUpWith(person, tale))
        {
            facts.Add(tale.Kind == TaleKind.Truth ? new Conviction(ConvictionKind.Truth, tale.TellerId)
                : tale.UncoveredAt is { } uncovered ? new Conviction(ConvictionKind.Deceived, tale.UncoveredById, new GameTime(uncovered).Day)
                : new Conviction(ConvictionKind.Believer, tale.TellerId));
        }

        if (Vow is { } vow && BondBetweenIds(person.Id, vow.PersonId) == BondKind.Rivals)
        {
            facts.Add(new Conviction(ConvictionKind.Grudge, vow.PersonId));
        }

        if (GuardiansOf(person).Select(g => (g.Id, Day: JoinedDay(g))).FirstOrDefault(g => g.Day is not null) is { Day: { } day } host)
        {
            facts.Add(new Conviction(ConvictionKind.Welcome, host.Id, day));
        }

        if (_decisions.FindLast(d => d.Choice == DilemmaChoice.Ration && LivedHere(person, new GameTime(d.Minute).Day)) is { } ration)
        {
            facts.Add(new Conviction(ConvictionKind.Rationing, Day: new GameTime(ration.Minute).Day));
        }

        if (Vow is { } made)
        {
            if (IsChildOf(person, made.PersonId) || BondBetweenIds(person.Id, made.PersonId) is BondKind.Friends or BondKind.Couple)
            {
                facts.Add(new Conviction(ConvictionKind.Loyalty, made.PersonId));
            }

            if (!IsFromOutside(person) && IsKnownFor(ValueOf(made.Kind)))
            {
                facts.Add(new Conviction(ConvictionKind.Upbringing));
            }
        }

        return facts;
    }

    private BondKind? BondBetweenIds(int one, int other) => _bonds.Between(one, other)?.Kind;

    /// <summary>Pais, filhos, irmãos e par, vivos ou não.</summary>
    private IEnumerable<Person> Kin(Person person) => Everyone.Where(p => p != person
        && (IsChildOf(p, person.Id) || IsChildOf(person, p.Id) || BondBetweenIds(p.Id, person.Id) == BondKind.Couple
            || p.ParentIds.Concat(p.AdopterIds).Intersect(person.ParentIds.Concat(person.AdopterIds)).Any()));

    private int? JoinedDay(Person person) =>
        _chronicle.Find(e => e.Kind == ChronicleKind.Joined && e.PersonId == person.Id) is { } entry ? new GameTime(entry.Minute).Day : null;

    /// <summary>Se a pessoa já estava na vila nesse dia.</summary>
    private bool LivedHere(Person person, int day) => IsFromOutside(person) ? (JoinedDay(person) ?? 0) <= day : person.BirthDay <= day;

    private static FamilyValue ValueOf(VowKind vow) => vow switch
    {
        VowKind.Forest => FamilyValue.Forest,
        VowKind.OpenDoor => FamilyValue.Hospitality,
        VowKind.Table => FamilyValue.Sharing,
        _ => FamilyValue.Word,
    };

    /// <summary>Se os fatos de um valor são muitos, e a maioria deles a favor.</summary>
    public bool IsKnownFor(FamilyValue value) =>
        ValueOf(value) is var record && record.For >= Rules.Heritage.KnownFor && record.For >= 2 * record.Against;

    /// <summary>Os valores que já têm algum fato, na ordem em que o jogo os apresenta.</summary>
    public IReadOnlyList<ValueRecord> FamilyValues =>
        [.. Enum.GetValues<FamilyValue>().Select(ValueOf).Where(r => r.For + r.Against > 0)];

    private ValueRecord ValueOf(FamilyValue value)
    {
        var (good, bad) = value switch
        {
            FamilyValue.Hospitality => (Facts(ChronicleKind.Joined).Concat(Chosen(DilemmaChoice.GiveFood)), Chosen(DilemmaChoice.Refuse).Concat(_turnedAway)),
            FamilyValue.Forest => (Chosen(DilemmaChoice.SpareForest).Concat(Facts(ChronicleKind.ForestFallow, ChronicleKind.ForestRecovered)), Chosen(DilemmaChoice.CutForest).Concat(Facts(ChronicleKind.ForestDegraded))),
            FamilyValue.Word => (Facts(ChronicleKind.PromiseKept).Concat(Turned(VowTurnKind.Kept)), Facts(ChronicleKind.PromiseBroken).Concat(Vow?.BrokenAt is { } at ? [at] : [])),
            FamilyValue.Sharing => (Chosen(DilemmaChoice.GiveFood, DilemmaChoice.OpenStore, DilemmaChoice.ShareProvisions).Concat(Facts(ChronicleKind.Feast)), Everyone.Where(p => p.DeathCause == NeedKind.Food).Select(p => p.DiedAt ?? 0)),
            // Uma criança aprende muitos lugares: conta quantas pessoas aprenderam, e não quantas vezes.
            _ => (_chronicle.Where(e => e.Kind is ChronicleKind.TradeLearned or ChronicleKind.ChildShownPlace).GroupBy(e => e.PersonId).Select(g => g.Max(e => e.Minute)), Facts(ChronicleKind.PlaceForgotten)),
        };
        var (kept, missed) = (good.ToList(), bad.ToList());
        return new ValueRecord(value, kept.Count, missed.Count, new GameTime(kept.Concat(missed).DefaultIfEmpty(0).Max()).Day);

        IEnumerable<long> Facts(params ChronicleKind[] kinds) => _chronicle.Where(e => kinds.Contains(e.Kind)).Select(e => e.Minute);
        IEnumerable<long> Chosen(params DilemmaChoice[] choices) => _decisions.Where(d => choices.Contains(d.Choice)).Select(d => d.Minute);
        IEnumerable<long> Turned(VowTurnKind kind) => Vow?.Turns.Where(t => t.Kind == kind).Select(t => t.Minute) ?? [];
    }
}
