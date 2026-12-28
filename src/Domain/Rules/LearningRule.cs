namespace NovosHorizontes.Domain.Rules;

/// <summary>Aprender um serviço: quem começa demora mais e estraga, e quem já sabe ensina trabalhando ao lado.</summary>
public sealed record LearningRule
{
    /// <summary>Dois dias depois dos ofícios, para uma novidade não atropelar a outra.</summary>
    public required int StartDay { get; init; }

    /// <summary>Minutos de trabalho até a pessoa saber o serviço, sem ninguém para ensinar.</summary>
    public required int NoviceMinutes { get; init; }

    /// <summary>Quanto rende no primeiro minuto; sobe aos poucos até 100.</summary>
    public required int NovicePercent { get; init; }

    /// <summary>Minutos em um serviço que fazem de alguém um bom professor dele.</summary>
    public required int TeachesFrom { get; init; }

    public required int TeachWithin { get; init; }

    /// <summary>Quanto mais depressa se aprende ao lado de quem sabe.</summary>
    public required int TaughtPercent { get; init; }

    /// <summary>Quanto mais quem não sabe prefere um serviço em que haja quem ensine.</summary>
    public required int ApprenticePercent { get; init; }

    /// <summary>Quantas vezes mais a ferramenta se gasta na mão de quem não sabe.</summary>
    public required int ToolWear { get; init; }

    /// <summary>Chance, por hora de obra, de estragar uma peça de madeira.</summary>
    public required int SpoilPercent { get; init; }

    internal bool IsValid => StartDay > 0 && NoviceMinutes > 0 && NovicePercent is > 0 and < 100 && TeachesFrom >= NoviceMinutes && TeachWithin > 0
        && TaughtPercent >= 100 && ApprenticePercent >= 100 && ToolWear >= 1 && SpoilPercent is >= 0 and <= 100;
}
