namespace NovosHorizontes.Domain.Rules;

/// <summary>Conhecimento do território: quanto trabalho leva para conhecer um lugar e o que isso muda.</summary>
public sealed record PlaceRule
{
    /// <summary>Minutos de trabalho em um lugar para dizer que já esteve nele.</summary>
    public required int VisitedMinutes { get; init; }

    /// <summary>Minutos de trabalho para conhecer bem uma mata.</summary>
    public required int ForestMinutes { get; init; }

    /// <summary>Minutos de pesca para conhecer bem um ponto.</summary>
    public required int ShoalMinutes { get; init; }

    /// <summary>Minutos lendo as pegadas para conhecer bem a trilha dos lobos.</summary>
    public required int TrailMinutes { get; init; }

    /// <summary>Quanto rende quem conhece bem; quem não conhece rende 100.</summary>
    public required int KnownWorkPercent { get; init; }

    /// <summary>Quanto aprende quem trabalha perto de alguém que conhece bem.</summary>
    public required int CompanyPercent { get; init; }

    /// <summary>A que distância, em quadrados, a companhia conta.</summary>
    public required int CompanyWithin { get; init; }

    /// <summary>Quanto aprende, por minuto, quem é levado ao lugar no tempo livre.</summary>
    public required int LessonPercent { get; init; }

    /// <summary>Até onde, a partir do acampamento, se leva alguém para ver um lugar.</summary>
    public required int LessonWithin { get; init; }

    /// <summary>Com quantas pessoas conhecendo bem um lugar o grupo deixa de levar gente até ele no tempo livre.</summary>
    public required int LessonKeepers { get; init; }

    /// <summary>Quanto se aprende em um lugar que já está na Crônica.</summary>
    public required int WrittenPercent { get; init; }

    /// <summary>Abaixo disto e caindo, quem conhece bem percebe.</summary>
    public required int FadingBelowPercent { get; init; }

    /// <summary>Quantos dias entre um aviso e outro sobre as matas, ou sobre os pontos de pesca.</summary>
    public required int DaysBetweenNotices { get; init; }

    /// <summary>Hora do dia em que se repara nisso.</summary>
    public required int NoticeHour { get; init; }

    /// <summary>Quantos quadrados calçados que se tocam já fazem uma rua.</summary>
    public required int StreetFrom { get; init; }

    internal bool IsValid => StreetFrom > 0 && VisitedMinutes > 0 && ForestMinutes > VisitedMinutes && ShoalMinutes > VisitedMinutes && TrailMinutes > VisitedMinutes && KnownWorkPercent >= 100
        && CompanyPercent >= 100 && LessonPercent > 0 && LessonKeepers > 1 && WrittenPercent >= 100 && FadingBelowPercent is > 0 and <= 100 && DaysBetweenNotices > 0 && NoticeHour is >= 0 and < 24;
}
