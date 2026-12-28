using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Quem perde os pais ganha outra casa: um casal da vila acolhe a criança. Algumas chegam de barco, sem ninguém. Só a
/// família de quem lidera é perguntada; os outros casais decidem por si.
/// </summary>
public sealed partial class Colony
{
    private const int AdoptionRoll = 7700;

    /// <summary>Crianças que quem lidera não quis acolher; não se pergunta de novo.</summary>
    private readonly HashSet<int> _declinedAdoptions = [];
    private int? _adoptionId;
    private int? _lastOrphanDay;

    /// <summary>A criança que espera a resposta de quem lidera.</summary>
    public Person? ChildToAdopt => PendingDilemma == DilemmaKind.Adoption && _adoptionId is { } id ? FindPerson(id) : null;

    /// <summary>Quem cria a pessoa: os pais adotivos ou, sem eles, os de nascimento.</summary>
    public IReadOnlyList<Person> GuardiansOf(Person person) =>
        person.AdopterIds.Count > 0 ? [.. person.AdopterIds.Select(FindPerson).OfType<Person>()] : ParentsOf(person);

    /// <summary>Se é criança de passagem, sem família, à espera de um lar.</summary>
    public bool IsWaitingForHome(Person person) => person.IsVisitor && !person.IsBoarding && !IsAdult(person);

    private static bool IsChildOf(Person child, int personId) => child.ParentIds.Contains(personId) || child.AdopterIds.Contains(personId);

    private void UpdateAdoptions()
    {
        foreach (var child in _people.Where(IsOrphanInCare).ToList())
        {
            OfferChild(child);
        }
    }

    /// <summary>Menor da vila sem ninguém que o crie, passados os dias de luto.</summary>
    private bool IsOrphanInCare(Person person)
    {
        if (!person.IsAlive || person.IsFounder || IsAdult(person))
        {
            return false;
        }

        var guardians = GuardiansOf(person);
        return !guardians.Any(IsHere)
            && guardians.Select(g => new GameTime(g.DiedAt ?? g.DepartedAt ?? Time.TotalMinutes).Day).DefaultIfEmpty(0).Max() + Rules.Adoptions.WaitDays <= Time.Day;
    }

    private bool IsHere(Person person) => person.IsAlive && _people.Contains(person);

    /// <summary>
    /// Os casais que podem acolher, dos parentes aos que têm menos filhos. Quem não pode ter filhos vem antes de quem pode.
    /// </summary>
    private List<(Person One, Person Other)> HomesFor(Person? child) =>
    [
        .. _bonds.Where(b => b.Kind == BondKind.Couple && !_weddings.Exists(w => w.Has(b.FirstId)))
            .Select(b => (One: _people.Find(p => p.Id == b.FirstId), Other: _people.Find(p => p.Id == b.SecondId)))
            .Where(c => c is { One.IsAlive: true, Other.IsAlive: true } && CanRaise(c.One!) && CanRaise(c.Other!))
            .Select(c => (One: c.One!, Other: c.Other!, Status: CoupleOf(c.One!, c.Other!)))
            .Where(c => c.Status is { HasHome: true, HasFood: true } && Time.Day - c.Status.CoupleSinceDay >= Rules.Succession.Births.CoupleDays
                && c.Status.Children < Rules.Succession.Births.MaxChildren
                && !(child is not null && _declinedAdoptions.Contains(child.Id) && (c.One.IsFounder || c.Other.IsFounder)))
            .OrderByDescending(c => child is not null && (Lineage.AreKin(c.One.Id, child.Id) || Lineage.AreKin(c.Other.Id, child.Id)))
            .ThenBy(c => c.Status.Children)
            .ThenBy(c => Offspring.ObstacleFor(c.Status, Time.Day) is BirthObstacle.OnlyAdoption or BirthObstacle.TooOld ? 0 : 1)
            .ThenBy(c => c.One.Id)
            .Select(c => (c.One, c.Other)),
    ];

    private bool CanRaise(Person person) => StageOf(person) == LifeStage.Adult && !person.WantsToLeave;

    /// <summary>Se a criança já tem para onde ir ou se a resposta está nas mãos de quem lidera.</summary>
    private bool OfferChild(Person child)
    {
        if (HomesFor(child) is not [var (one, other), ..])
        {
            return false;
        }

        if (!one.IsFounder && !other.IsFounder)
        {
            Adopt(child, one, other);
        }
        else if (PendingDilemma is null)
        {
            (_adoptionId, PendingDilemma) = (child.Id, DilemmaKind.Adoption);
        }

        return true;
    }

    private void AnswerAdoption(Person child, bool isAccepted)
    {
        _adoptionId = null;
        if (isAccepted && PartnerOf(Founder) is { } partner)
        {
            Adopt(child, Founder, partner);
            return;
        }

        // Outro casal pode querer; se ninguém quiser, a vila continua cuidando ou o barco leva a criança.
        _declinedAdoptions.Add(child.Id);
        OfferChild(child);
    }

    private void Adopt(Person child, Person one, Person other)
    {
        var isFromSea = child.IsVisitor;
        if (isFromSea)
        {
            Settle(child);
        }

        child.AdopterIds = [one.Id, other.Id];
        _lineage = null;
        Report(new GameEvent(EventKind.ChildAdopted, Time.TotalMinutes, child.Id, OtherId: one.Id, Amount: isFromSea ? 1 : 0));
    }

    /// <summary>Uma criança sem família no barco de passagem, quando algum casal daqui pode acolhê-la.</summary>
    private Person? BringOrphan()
    {
        var rule = Rules.Adoptions;
        if (Time.Day < rule.FirstDay || !IsFamilyKnown || _scenario is null || !HasRoomFor(LivingCount, Rules.Visits.MaxPeople) || HomesFor(null).Count == 0
            || (_lastOrphanDay is { } last && Time.Day - last < rule.DaysBetweenArrivals) || Roll(Time.Day, AdoptionRoll, 100) >= rule.ArrivalChancePercent)
        {
            return null;
        }

        _lastOrphanDay = Time.Day;
        var id = Everyone.Max(p => p.Id) + 1;
        var isWoman = SeededRoll.Next(Seed, id, SexRoll, 2) == 0;
        var none = new Dictionary<SkillKind, int>();
        return CreatePerson(
            new ScenarioPerson(NameFor(id, _scenario.ChildNames.For(isWoman), "Criança"), rule.MinAge + Roll(id, AdoptionRoll + 1, rule.MaxAge - rule.MinAge + 1))
            {
                IsWoman = isWoman,
                Aptitudes = Offspring.AptitudesFor(id, isWoman, none, none),
            },
            Shore);
    }
}
