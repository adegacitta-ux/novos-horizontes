using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// Acidentes em serviço pesado: madeira, pedra e obras. Nenhum acontece por azar puro. É preciso juntar causas que dá para
/// evitar, e antes do primeiro ferimento sempre vem um susto.
/// </summary>
public sealed record RiskRule
{
    /// <summary>Alguns dias depois de cada um aprender o serviço, para uma novidade não atropelar a outra.</summary>
    public required int StartDay { get; init; }

    /// <summary>Quanto cada causa pesa.</summary>
    public required IReadOnlyDictionary<RiskCause, int> Weights { get; init; }

    /// <summary>Quanto a pedra soma ao perigo, quando já há duas causas juntas.</summary>
    public required int StonePoints { get; init; }

    /// <summary>A soma a partir da qual há perigo de verdade.</summary>
    public required int DangerFrom { get; init; }

    /// <summary>Chance por hora de serviço, para cada ponto a partir do limite.</summary>
    public required int PercentPerPoint { get; init; }

    /// <summary>A mesma chance para quem já foi avisado e insiste, ou trabalha com um ferimento.</summary>
    public required int InsistPercentPerPoint { get; init; }

    /// <summary>Saúde abaixo da qual o corpo já não ajuda.</summary>
    public required int UnwellBelow { get; init; }

    /// <summary>Por quantos dias o susto deixa a pessoa mais prudente. Sem outro susto, ninguém se machuca depois disso.</summary>
    public required int WaryDays { get; init; }

    /// <summary>De cada cem moradores, quantos são teimosos e voltam ao serviço apesar do susto.</summary>
    public required int StubbornPercent { get; init; }

    /// <summary>Soma que transforma um primeiro ferimento em um grave.</summary>
    public required int GraveFrom { get; init; }

    public required WoundRule Light { get; init; }

    public required WoundRule Grave { get; init; }

    /// <summary>Quanto se recupera em um minuto só com o passar do tempo; em casa, com quem cuide e sem fome, soma-se mais.</summary>
    public required int HealPerMinute { get; init; }

    public required int RestHealPerMinute { get; init; }

    public required int CareHealPerMinute { get; init; }

    /// <summary>Até onde, em células, alguém da casa ou de confiança consegue cuidar.</summary>
    public required int CareWithin { get; init; }

    internal bool IsValid => StartDay > 0 && Enum.GetValues<RiskCause>().All(c => Weights.GetValueOrDefault(c) > 0) && Weights.Values.All(w => w < DangerFrom || w == Weights[RiskCause.Hurt])
        && StonePoints >= 0 && StubbornPercent is >= 0 and <= 100 && PercentPerPoint > 0 && InsistPercentPerPoint >= PercentPerPoint && InsistPercentPerPoint <= 100 && UnwellBelow is > 0 and < GameRules.Full && WaryDays > 0 && GraveFrom > DangerFrom
        && Light.IsValid && Grave.IsValid && Light.Damage < Grave.Damage && Light.HealPoints < Grave.HealPoints
        && HealPerMinute > 0 && RestHealPerMinute > 0 && CareHealPerMinute > 0 && CareWithin > 0;
}

/// <param name="Damage">Saúde que se perde na hora.</param>
/// <param name="HealPoints">Quanto é preciso recuperar até sarar.</param>
/// <param name="WorkPercent">Quanto rende quem trabalha assim.</param>
/// <param name="PacePercent">Em que passo anda.</param>
public sealed record WoundRule(int Damage, int HealPoints, int WorkPercent, int PacePercent)
{
    internal bool IsValid => Damage > 0 && HealPoints > 0 && WorkPercent is > 0 and <= 100 && PacePercent is > 0 and <= 100;
}
