namespace NovosHorizontes.Domain.Rules;

/// <summary>Adoção de quem perdeu os pais, na vila ou no mar.</summary>
public sealed record AdoptionRule
{
    /// <summary>Dias de luto antes de um casal da vila acolher uma criança que ficou só.</summary>
    public required int WaitDays { get; init; }

    /// <summary>Dia a partir do qual um barco pode trazer uma criança sem família.</summary>
    public required int FirstDay { get; init; }

    /// <summary>Chance de um barco de passagem trazer uma criança sem família, quando há casal que possa acolhê-la.</summary>
    public required int ArrivalChancePercent { get; init; }

    /// <summary>Dias entre uma criança e outra vindas do mar.</summary>
    public required int DaysBetweenArrivals { get; init; }

    public required int MinAge { get; init; }

    public required int MaxAge { get; init; }

    internal bool IsValid => WaitDays >= 0 && ArrivalChancePercent is >= 0 and <= 100 && DaysBetweenArrivals > 0 && MinAge >= 0 && MinAge <= MaxAge;
}
