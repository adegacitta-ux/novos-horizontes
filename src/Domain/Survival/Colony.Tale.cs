using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O que a vila conta às crianças sobre a própria origem. A versão fica na crônica, muda o que os descendentes pensam e
/// dizem, e a bonita pode ser desfeita por quem cresceu com ela.
/// </summary>
public sealed partial class Colony
{
    private int _talePostponedUntil;

    public Tale? Tale { get; private set; }

    /// <summary>Se uma criança perguntou e espera a resposta. Só a do jogador encerra a conversa.</summary>
    public bool IsTaleDue { get; private set; }

    /// <summary>A primeira criança nascida aqui com idade para perguntar; nulo se ainda não há nenhuma.</summary>
    public Person? ChildWhoAsks => _people
        .Where(p => p.IsAlive && !IsFromOutside(p) && AgeOf(p) >= Rules.Heritage.AsksFrom && AgeOf(p) < Rules.Heritage.UncoversFrom)
        .OrderByDescending(AgeOf).ThenBy(p => p.Id).FirstOrDefault();

    /// <summary>A quem ela pergunta: a quem a cria ou, sem essa pessoa, a quem lidera.</summary>
    public Person? TaleTeller => ChildWhoAsks is not { } child ? null
        : GuardiansOf(child).Where(IsHere).OrderByDescending(p => p.IsFounder).ThenBy(p => p.Id).FirstOrDefault() ?? Founder;

    /// <summary>Se a pessoa ouviu essa versão quando criança, ou nasceu depois dela.</summary>
    public bool GrewUpWith(Person person, Tale tale) =>
        !IsFromOutside(person) && new GameTime(tale.Minute).Day - person.BirthDay < Rules.Succession.AdultFrom * Rules.Succession.DaysPerYearOfLife;

    /// <summary>Grava a versão, ou deixa a pergunta para outro dia quando <paramref name="kind"/> é nulo.</summary>
    public CommandResult TellTale(TaleKind? kind)
    {
        if (!IsTaleDue || ChildWhoAsks is not { } child || TaleTeller is not { } teller)
        {
            return CommandResult.InvalidTarget;
        }

        IsTaleDue = false;
        if (kind is not { } chosen)
        {
            _talePostponedUntil = Time.Day + Rules.Heritage.DaysAfterNo;
            return CommandResult.Ok;
        }

        Tale = new Tale(chosen, Time.TotalMinutes, child.Id, teller.Id);
        var rule = Rules.Heritage;
        foreach (var person in _people.Where(HasMood))
        {
            ChangeTrust(person, chosen == TaleKind.Truth
                ? _discoveries.Exists(d => d.FoundAt is not null && d.PersonId == person.Id) ? rule.TruthTrustOfWitness : rule.TruthTrust
                : _people.Exists(p => p.IsAlive && !IsAdult(p) && IsChildOf(p, person.Id)) ? rule.PrettyTrustOfParents : rule.PrettyTrust);
        }

        Report(new GameEvent(EventKind.TaleTold, Time.TotalMinutes, teller.Id, OtherId: child.Id));
        return CommandResult.Ok;
    }

    private void UpdateTale()
    {
        // A criança pode crescer, partir ou morrer com a pergunta no ar.
        if (IsTaleDue && ChildWhoAsks is null)
        {
            IsTaleDue = false;
        }

        if (Tale is null && !IsTaleDue && IsCalmEvening && !IsVowDue && !IsVowTurnDue && Time.Day >= _talePostponedUntil
            && KnowsTheTruth && ChildWhoAsks is not null)
        {
            IsTaleDue = true;
        }
    }

    /// <summary>Sem ter descoberto nada, a vila não teria o que esconder.</summary>
    private bool KnowsTheTruth => Past is not null && _discoveries.Exists(d => d.FoundAt is not null && IsAboutTheLie(d.Kind));

    private static bool IsAboutTheLie(DiscoveryKind kind) => kind is DiscoveryKind.Paper or DiscoveryKind.OldName or DiscoveryKind.Crates;

    /// <summary>Pelo menos um ano depois, quem cresceu com a versão bonita e já tem idade para desconfiar vai ler o que ficou guardado.</summary>
    private Discovery? WantsToSeeProof(Person person) =>
        Tale is { Kind: TaleKind.Pretty, UncoveredAt: null } tale && AgeOf(person) >= Rules.Heritage.UncoversFrom
            && Time.TotalMinutes - tale.Minute >= Rules.DaysPerYear * (long)GameTime.MinutesPerDay && GrewUpWith(person, tale)
            ? _discoveries.Find(d => d is { HasObject: true, FoundAt: not null } && IsAboutTheLie(d.Kind))
            : null;

    private void UncoverTale(Person person, GridPosition place)
    {
        var tale = Tale! with { UncoveredAt = Time.TotalMinutes, UncoveredById = person.Id };
        Tale = tale;
        var rule = Rules.Heritage;
        foreach (var other in _people.Where(HasMood))
        {
            ChangeTrust(other, GrewUpWith(other, tale) ? -rule.UncoveredTrustOfDeceived : -rule.UncoveredTrust);
        }

        if (person.StepTarget is null && person.Position.DistanceTo(place) == 1)
        {
            Pause(person, GestureKind.Found, place);
        }

        Report(new GameEvent(EventKind.TaleUncovered, Time.TotalMinutes, person.Id, OtherId: tale.TellerId, Place: place));
    }
}
