using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O clima de cada casa e as mágoas de onde nascem as rivalidades. Os dois apontam para um fato e para um dia.</summary>
public sealed partial class Colony
{
    /// <summary>As casas, da que precisa de mais atenção à que está melhor.</summary>
    public IReadOnlyList<HouseClimate> HouseClimates =>
    [
        .. _people.Where(p => p.IsAlive).Select(HouseOf).DistinctBy(h => h.Head.Id).Select(ClimateOf)
            .OrderBy(c => c.Trouble ?? (HouseTrouble)int.MaxValue).ThenByDescending(c => c.Level ?? MoodLevel.Calm).ThenBy(c => c.House.Head.Id),
    ];

    /// <summary>As mágoas de uma pessoa, guardadas por ela ou contra ela, que ainda não viraram rivalidade.</summary>
    public IReadOnlyList<Bond> GrudgesOf(Person person) =>
        [.. _bonds.Where(b => b.Has(person.Id) && b is { Kind: BondKind.None, Grievance: not null } && FindPerson(b.Other(person.Id)) is { IsAlive: true, DepartedAt: null })];

    public HouseClimate ClimateOf(House house)
    {
        var troubled = house.Members.Select(m => (Member: m, Trouble: TroubleOf(m))).Where(t => t.Trouble is not null).OrderBy(t => t.Trouble).FirstOrDefault();
        var worst = house.Members.Where(HasMood).MaxBy(m => m.Stress);
        var person = troubled.Member ?? worst ?? house.Head;
        return new HouseClimate(house, worst is null ? null : MoodOf(worst), person, HasMood(person) ? person.Feeling : null, troubled.Trouble);
    }

    private HouseTrouble? TroubleOf(Person person)
    {
        return IsLow(NeedKind.Food) ? HouseTrouble.Hunger
            : IsLow(NeedKind.Water) ? HouseTrouble.Thirst
            : IsLow(NeedKind.Shelter) ? HouseTrouble.Cold
            : person.WantsToLeave ? HouseTrouble.Leaving
            : person.Health < GameRules.Full / 2 ? HouseTrouble.Hurt
            : person.Feeling is { Cause: MoodCause.Grief, Level: MoodLevel.Tense or MoodLevel.Stressed } ? HouseTrouble.Grief
            : null;

        bool IsLow(NeedKind kind) => IsNeedActive(kind) && person.GetNeed(kind).Value < Rules.Mood.NeedBelow;
    }

    /// <summary>De hora em hora, para a causa não trocar a cada passo: a de antes fica enquanto ainda pesa quase o mesmo.</summary>
    private void UpdateFeeling(Person person)
    {
        var level = MoodOf(person);
        var isHeavy = level is MoodLevel.Tense or MoodLevel.Stressed;
        var factors = MoodFactorsOf(person).Where(f => isHeavy ? f.Amount > 0 : f.Amount < 0).ToList();
        var top = factors.MaxBy(f => Math.Abs(f.Amount));
        if (person.Feeling is { } feeling && isHeavy == feeling.Level is MoodLevel.Tense or MoodLevel.Stressed
            && (top is null ? feeling.Cause is null : factors.Find(f => f.Cause == feeling.Cause && f.PersonId == feeling.PersonId) is { } same
                && Math.Abs(same.Amount) * 100 >= Math.Abs(top.Amount) * Rules.Mood.CauseHoldsPercent))
        {
            person.Feeling = feeling with { Level = level };
            return;
        }

        person.Feeling = new Feeling(level, top?.Cause, top?.PersonId, top is null ? Time.TotalMinutes : BeganAt(person, top));
    }

    /// <summary>Quando a causa começou: o dia do fato, se houver um; senão, agora.</summary>
    private long BeganAt(Person person, MoodFactor factor) => factor.Cause switch
    {
        MoodCause.Grief when factor.PersonId is { } id => FindPerson(id)?.DiedAt ?? Time.TotalMinutes,
        MoodCause.Missing when factor.PersonId is { } id => FindPerson(id)?.DepartedAt ?? Time.TotalMinutes,
        MoodCause.Rival when factor.PersonId is { } id => FindPerson(id) is { } other && BondBetween(person, other)?.Grievance is { } fact ? fact.Minute : Time.TotalMinutes,
        MoodCause.Punished => person.PunishedAt ?? Time.TotalMinutes,
        _ => Time.TotalMinutes,
    };

    /// <summary>Uma pessoa, a de gênio mais contrário, guarda o que a outra fez. Amigos e quem mora junto deixam passar.</summary>
    private void Resent(Person by, Grievance fact, Func<Person, bool>? isHurt = null)
    {
        // Não se repete a mesma briga na vila toda semana, e nos primeiros dias todos ainda se ajeitam.
        if (Time.Day < Rules.Mood.GrievancesFromDay
            || _bonds.Exists(b => b.Grievance is { } last && last.Kind == fact.Kind && Time.Day - new GameTime(last.Minute).Day < Rules.Mood.GrievanceRepeatDays))
        {
            return;
        }

        var hurt = _people
            .Where(p => p != by && p.IsAlive && CanWork(p) && (isHurt is null || isHurt(p)) && CanResent(p, by))
            .OrderBy(p => BondBetween(p, by)!.Affinity).ThenBy(p => p.Id).FirstOrDefault();
        if (hurt is null)
        {
            return;
        }

        var index = _bonds.FindIndex(b => b.Has(hurt.Id) && b.Has(by.Id));
        _bonds[index] = _bonds[index] with
        {
            Grievance = fact,
            Affinity = Math.Max(-GameRules.Full, _bonds[index].Affinity - Rules.Mood.GrievanceCost),
        };
    }

    private bool CanResent(Person one, Person other) =>
        BondBetween(one, other) is { Kind: BondKind.None, Grievance: null } && Temperament(one, other) < 0 && !HouseOf(one).Members.Contains(other);

    /// <summary>As mágoas que se veem no dia a dia, conferidas de hora em hora enquanto se trabalha.</summary>
    private void UpdateGrievances()
    {
        if (IsNight)
        {
            return;
        }

        foreach (var person in _people.Where(p => p is { IsAlive: true, IsVisitor: false } && CanWork(p)).ToList())
        {
            if (person.Choice is { } choice && IsShort(choice.Goal) && person.Order is { Kind: OrderKind.Gather })
            {
                foreach (var idle in _people.Where(p => p is { IsAlive: true, IsTakingTimeOff: true } && CanWork(p)).ToList())
                {
                    Resent(idle, new Grievance(GrievanceKind.RestedInNeed, Time.TotalMinutes, idle.Id, Goal: choice.Goal), p => p == person);
                }
            }

            if (person.Order is { Kind: OrderKind.Gather, TargetId: { } id } && person.GatherProgress > 0 && _nodes.Find(n => n.Id == id) is { } node
                && _tools.FindAll(t => Rules.Tools[t.Kind].Node == node.Kind) is [{ HolderId: { } holder } only] && holder != person.Id && FindPerson(holder) is { IsAlive: true } keeper)
            {
                Resent(keeper, new Grievance(GrievanceKind.KeptTool, Time.TotalMinutes, keeper.Id, only.Kind), p => p == person);
            }

            if (_stock[ResourceKind.Food] == 0 && person.GetNeed(NeedKind.Food).Value < GameRules.Full / 10
                && _people.Where(p => p.IsAlive && CanWork(p) && p.GetNeed(NeedKind.Food).Value > GameRules.Full / 2).MaxBy(p => p.GetNeed(NeedKind.Food).Value) is { } fed)
            {
                Resent(fed, new Grievance(GrievanceKind.AteWhileHungry, Time.TotalMinutes, fed.Id), p => p == person);
            }
        }
    }
}
