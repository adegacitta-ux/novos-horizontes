using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A gravidez, o nascimento e o nome de quem nasce.</summary>
public sealed partial class Colony
{
    private const int SexRoll = 7510;

    /// <summary>O nome da primeira criança que nasce na ilha, em toda partida.</summary>
    private const string FirstChildName = "Ronan";

    /// <summary>Quanto do tempo já passou, de 0 a 1; zero para quem não espera um filho.</summary>
    public float ExpectingProgressOf(Person person) => person.Expecting is { } pregnancy
        ? Math.Clamp((Time.TotalMinutes - DawnOf(pregnancy.SinceDay)) / (float)(Rules.Succession.Births.ExpectingDays * GameTime.MinutesPerDay), 0f, 1f)
        : 0f;

    /// <summary>Dias que faltam para nascer; nulo para quem não espera um filho.</summary>
    public int? DaysToBirthOf(Person person) =>
        person.Expecting is { } pregnancy ? Math.Max(0, pregnancy.SinceDay + Rules.Succession.Births.ExpectingDays - Time.Day) : null;

    /// <summary>Se está perto de dar à luz e, por isso, deixa o trabalho pesado para os outros.</summary>
    public bool IsNearBirth(Person person) => DaysToBirthOf(person) <= Rules.Succession.Births.LightWorkDays;

    /// <summary>Quem espera um filho não caça; perto de nascer, também não derruba, não quebra pedra, não ergue nem lavra.</summary>
    private bool IsSparedFrom(Person person, Assignment assignment) => person.Expecting is not null
        && (assignment == Assignment.Hunt
            || (IsNearBirth(person) && assignment is Assignment.Wood or Assignment.Stone or Assignment.Build or Assignment.Farm));

    private void UpdateBirths()
    {
        foreach (var mother in _people.Where(p => p.IsAlive && DaysToBirthOf(p) == 0).ToList())
        {
            GiveBirth(mother, FindPerson(mother.Expecting!.OtherParentId)!);
        }

        foreach (var bond in _bonds.Where(b => b.Kind == BondKind.Couple).ToList())
        {
            if (_people.Find(p => p.Id == bond.FirstId) is { IsAlive: true } one
                && _people.Find(p => p.Id == bond.SecondId) is { IsAlive: true } other
                && Offspring.IsConceivedOn(CoupleOf(one, other), Time.Day))
            {
                var (mother, father) = one.IsWoman ? (one, other) : (other, one);
                mother.Expecting = new Pregnancy(father.Id, Time.Day);
                Report(new GameEvent(EventKind.ChildExpected, Time.TotalMinutes, mother.Id, OtherId: father.Id, Amount: Rules.Succession.Births.ExpectingDays));
            }
        }
    }

    private void GiveBirth(Person mother, Person father)
    {
        var id = Everyone.Max(p => p.Id) + 1;
        var (name, isWoman, namesake) = NameNewborn(id, mother, father);
        var place = TentOf(mother) is { IsComplete: true } home ? home.Position : mother.Position;
        _people.Add(new Person(id, name, Time.Day, false, place)
        {
            IsWoman = isWoman,
            NamesakeId = namesake,
            Aptitudes = Offspring.AptitudesFor(id, isWoman, mother.Aptitudes, father.Aptitudes),
            ParentIds = [mother.Id, father.Id],
        });
        mother.Expecting = null;
        Report(new GameEvent(EventKind.ChildBorn, Time.TotalMinutes, id, OtherId: mother.Id));
    }

    /// <summary>
    /// A primeira criança chama-se Ronan. Quem a mãe esperou durante um inverno leva o nome de alguém que ele levou e de
    /// quem os pais gostavam; se o inverno não levou ninguém e a criança nasceu nele, o nome vem da neve.
    /// </summary>
    private (string Name, bool IsWoman, int? NamesakeId) NameNewborn(int id, Person mother, Person father)
    {
        if (!Everyone.Any(p => p.ParentIds.Count > 0 && p.BirthDay > 0))
        {
            return (Everyone.Any(p => p.IsAlive && p.Name == FirstChildName) ? $"{FirstChildName} Júnior" : FirstChildName, false, null);
        }

        var since = mother.Expecting?.SinceDay ?? Time.Day;
        var winter = Enumerable.Range(since, Time.Day - since + 1).Where(d => SeasonOf(d) == Season.Winter).Select(YearOf).ToHashSet();
        var lost = Everyone.Where(p => p.DiedAt is { } at && new GameTime(at).Day is var day && SeasonOf(day) == Season.Winter && winter.Contains(YearOf(day))
                && !Everyone.Any(o => o.NamesakeId == p.Id || (o.IsAlive && o.Name == p.Name)))
            .Select(p => (Person: p, Fondness: new[] { mother, father }.Max(parent => Lineage.AreKin(parent.Id, p.Id) ? GameRules.Full : BondBetween(parent, p)?.Affinity ?? 0)))
            .Where(p => p.Fondness > 0).OrderByDescending(p => p.Fondness).ThenBy(p => p.Person.Id).Select(p => p.Person).FirstOrDefault();
        if (lost is not null)
        {
            return (lost.Name, lost.IsWoman, lost.Id);
        }

        var isWoman = SeededRoll.Next(Seed, id, SexRoll, 2) == 0;
        var snow = isWoman ? "Nívea" : "Névio";
        return Season == Season.Winter && Everyone.All(p => p.Name != snow)
            ? (snow, isWoman, null)
            : (NameFor(id, _scenario?.ChildNames.For(isWoman), "Criança"), isWoman, null);
    }

    private int YearOf(int day) => (day - 1) / Rules.DaysPerYear;
}
