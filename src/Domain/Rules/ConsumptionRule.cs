using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>O que uma vila grande gasta: lenha em cada casa, roupa que puí, conserto conforme a moradia e praga na lavoura.</summary>
public sealed record ConsumptionRule
{
    public required HearthRule Hearths { get; init; }

    public required ClothesRule Clothes { get; init; }

    /// <summary>O conserto de cada etapa da moradia; as outras construções seguem <see cref="UpkeepRule"/>.</summary>
    public required IReadOnlyDictionary<HomeStage, RepairRule> HomeRepairs { get; init; }

    public required PestRule Pest { get; init; }

    internal bool IsValid => Hearths.IsValid && Clothes.IsValid && Pest.IsValid
        && Enum.GetValues<HomeStage>().All(s => HomeRepairs.GetValueOrDefault(s) is { WoodCost: > 0, StoneCost: >= 0, Minutes: > 0 });
}

/// <summary>O fogo de cada casa, quando já não cabem todos em volta de uma fogueira só.</summary>
public sealed record HearthRule
{
    /// <summary>Dias entre a novidade e a primeira noite que gasta lenha, para dar tempo de juntar.</summary>
    public required int WarnDays { get; init; }

    /// <summary>Madeira por noite em uma barraca.</summary>
    public required IReadOnlyDictionary<Season, int> WoodPerNight { get; init; }

    /// <summary>Quanto dessa madeira cada etapa da moradia gasta: parede boa segura o calor.</summary>
    public required IReadOnlyDictionary<HomeStage, int> WoodPercent { get; init; }

    /// <summary>Quanto se descansa em uma casa sem fogo, em porcentagem.</summary>
    public required int DarkSleepPercent { get; init; }

    internal bool IsValid => WarnDays > 0 && DarkSleepPercent is > 0 and <= 100
        && Enum.GetValues<Season>().All(s => WoodPerNight.TryGetValue(s, out var wood) && wood >= 0)
        && Enum.GetValues<HomeStage>().All(s => WoodPercent.GetValueOrDefault(s) is > 0 and <= 100);
}

/// <summary>A roupa de pele que gasta com o tempo ruim e com o trabalho.</summary>
public sealed record ClothesRule
{
    /// <summary>Dias entre a novidade do fogo em cada casa e esta.</summary>
    public required int DaysAfterHearths { get; init; }

    /// <summary>Usos gastos em uma hora de trabalho.</summary>
    public required int WearWorking { get; init; }

    /// <summary>Usos gastos em uma hora na chuva ou na neve.</summary>
    public required int WearWet { get; init; }

    /// <summary>Peles para remendar uma roupa.</summary>
    public required int MendHides { get; init; }

    /// <summary>Abaixo disto a roupa está por um fio, e o jogo avisa.</summary>
    public required int AlertBelowPercent { get; init; }

    internal bool IsValid => DaysAfterHearths > 0 && WearWorking >= 0 && WearWet >= 0 && WearWorking + WearWet > 0 && MendHides > 0
        && AlertBelowPercent is > 0 and < 100;
}

public sealed record RepairRule
{
    public required int WoodCost { get; init; }

    public int StoneCost { get; init; }

    public required int Minutes { get; init; }
}

/// <summary>A lagarta do milho: começa em um canteiro e passa para os vizinhos se ninguém cata. A infestação vai de 0 a 100.</summary>
public sealed record PestRule
{
    /// <summary>Com menos canteiros crescendo do que isto, ela não aparece.</summary>
    public required int MinFields { get; init; }

    /// <summary>De cada cem amanheceres sem praga, em quantos ela começa.</summary>
    public required int StartPercent { get; init; }

    /// <summary>A infestação do canteiro em que ela acaba de chegar.</summary>
    public required int Start { get; init; }

    /// <summary>Quanto cresce por dia.</summary>
    public required int Growth { get; init; }

    /// <summary>A partir de quanto passa para os canteiros vizinhos.</summary>
    public required int SpreadsFrom { get; init; }

    /// <summary>Até que distância um canteiro é vizinho, em células.</summary>
    public required int Reach { get; init; }

    /// <summary>Minutos de trabalho para catar um canteiro inteiro.</summary>
    public required int PickMinutes { get; init; }

    /// <summary>Quanto uma cata tira.</summary>
    public required int Picked { get; init; }

    /// <summary>Os ovos que sempre ficam, até a colheita.</summary>
    public required int Eggs { get; init; }

    /// <summary>Quanto da infestação vira perda de vigor por dia, em porcentagem.</summary>
    public required int LossPercent { get; init; }

    internal bool IsValid => MinFields > 1 && StartPercent is > 0 and <= 100 && Start > 0 && Growth > 0 && SpreadsFrom > Start && Reach > 1
        && PickMinutes > 0 && Picked >= Start && Eggs > 0 && Eggs < Start && LossPercent > 0;
}
