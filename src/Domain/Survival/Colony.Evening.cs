using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A vida fora do trabalho: no fim da tarde o grupo se senta junto, come e conversa, e depois cada um se recolhe na sua
/// hora. Só a falta de água, comida ou lenha tira esse tempo de alguém.
/// </summary>
public sealed partial class Colony
{
    private const int BedtimeRoll = 4100;

    /// <summary>Último dia em que o grupo parou mais cedo. Decidido uma vez por dia, para ninguém ficar indo e voltando.</summary>
    private int _eveningDay;

    /// <summary>Se é a parte da tarde reservada para estar junto. A chuva manda cada um para o seu canto.</summary>
    public bool IsEvening => !IsNight && _eveningDay == Time.Day && Time.Hour >= Rules.Evening.StartHour && IsFireLit && !IsRaining;

    /// <summary>Sem uma roda de conversa pronta, o fim do dia é colado ao fogo.</summary>
    private bool GathersByTheFire => IsFirstWeek || LeisureCircle is null;

    /// <summary>Se todos largam o trabalho agora, pelo fim do dia ou por uma história.</summary>
    private bool IsGathering => IsEvening || IsStoryTime;

    /// <summary>
    /// Se a pessoa ainda está de conversa depois de escurecer. Quem cansou vai primeiro, quem tem um amigo ali demora
    /// mais, e ninguém fica sozinho.
    /// </summary>
    public bool IsUpLate(Person person) =>
        IsLingering(person) && _people.Exists(p => p != person && IsLingering(p));

    /// <summary>O que falta para o grupo poder parar hoje; nulo se nada falta.</summary>
    public Goal? EveningShortage =>
        IsRunningLow(NeedKind.Water) ? Goal.Water
        : IsRunningLow(NeedKind.Food) ? Goal.Food
        : AreWolvesKnown && _stock[ResourceKind.Wood] < FirewoodPerNight ? Goal.Wood
        : null;

    private bool IsRunningLow(NeedKind need) => IsNeedActive(need) && TenthsOfDaysLeft(need) < Rules.Evening.ShortTenths;

    private void UpdateEvening()
    {
        if (Time.Hour == Rules.Evening.StartHour && Time.Minute == 0 && Time.Day >= Rules.Evening.FirstDay
            && Mission is MissionStage.None or MissionStage.Over && EveningShortage is null)
        {
            _eveningDay = Time.Day;
        }
    }

    private bool NeedsTentTonight(Person person) => !IsStoryTime && IsNeedActive(NeedKind.Shelter) && TentOf(person) is not { IsComplete: true };

    /// <summary>Quem está com frio não fica de conversa: vai direto para a barraca.</summary>
    private bool IsChilled(Person person) =>
        IsNeedActive(NeedKind.Shelter) && person.GetNeed(NeedKind.Shelter).Value < Rules.Evening.ChilledBelow;

    private bool IsLingering(Person person)
    {
        if (!IsNight || _eveningDay != Time.Day || !IsFireLit || IsRaining || !IsOnOwn(person) || !CanWork(person)
            || !IsSettledNear(person, LeisurePosition, LeisureRadius) || TentOf(person)?.Position == person.Position
            || !IsProtected(person.Position) || IsChilled(person))
        {
            return false;
        }

        return ((Time.Hour - Rules.NightStartHour) * 60) + Time.Minute < MinutesUpLate(person);
    }

    private int MinutesUpLate(Person person)
    {
        var rule = Rules.Evening;
        var friends = _bonds.Count(b => b.Has(person.Id) && b.Kind is BondKind.Friends or BondKind.Couple
            && _people.Exists(p => p.Id == b.Other(person.Id) && IsSettledNear(p, LeisurePosition, LeisureRadius)));
        return rule.StayMinutes + (rule.RestedMinutes * person.Energy / GameRules.Full)
            + (rule.FriendMinutes * Math.Min(friends, rule.FriendsThatCount)) + Roll(Time.Day, BedtimeRoll + person.Id, rule.SpreadMinutes);
    }

    private static bool IsSettledNear(Person person, GridPosition place, int radius) =>
        person is { IsAlive: true, Order: null, StepTarget: null, IsTakingBreak: false, Gesture: null } && person.Position.DistanceTo(place) <= radius;

    /// <summary>Guarda o que tem nas mãos e vai para junto dos outros.</summary>
    private Order? ChooseEveningPlace(Person person)
    {
        if (person.Cargo is { } cargo && (cargo.Use != CargoUse.Group || _stock[cargo.Resource] < StorageCapacity))
        {
            return new Order(OrderKind.Deposit);
        }

        // Com noites frias, quem não tem onde dormir termina primeiro a barraca.
        if (NeedsTentTonight(person) && ChooseFreeTimeWork(person) is { } home)
        {
            return home;
        }

        if (TidyTools(person, out var way))
        {
            return way;
        }

        return GathersByTheFire ? ChooseStoryPlace(person) : ChooseLeisure(person);
    }

    /// <summary>
    /// Na refeição em comum come quem já está sentado e tem fome para uma porção. É a comida que ele comeria sozinho
    /// mais tarde, e o estoque não gasta mais por isso.
    /// </summary>
    private bool IsAtSupper(Person person) => IsEvening && Time.Hour >= Rules.Evening.SupperHour && IsAtLeisure(person);
}
