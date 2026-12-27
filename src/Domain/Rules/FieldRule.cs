namespace NovosHorizontes.Domain.Rules;

/// <summary>A lavoura: o trabalho de cada etapa, o que a faz render e o que a enfraquece. O vigor vai de 0 a 100.</summary>
public sealed record FieldRule
{
    /// <summary>O grupo só pensa em plantar depois de um inverno em que a comida chegou a durar menos do que isto, em dias.</summary>
    public required int LeanDays { get; init; }

    /// <summary>Minutos de trabalho, somando todos, para revirar a terra do canteiro inteiro.</summary>
    public required int TillMinutes { get; init; }

    public required int SowMinutes { get; init; }

    /// <summary>Minutos de trabalho por dia para regar ou capinar.</summary>
    public required int CareMinutes { get; init; }

    /// <summary>Minutos para colher uma unidade.</summary>
    public required int HarvestMinutes { get; init; }

    /// <summary>Água do estoque que um dia de rega gasta; com chuva, nenhuma.</summary>
    public required int WaterPerDay { get; init; }

    /// <summary>Esforço por minuto de trabalho.</summary>
    public required int Effort { get; init; }

    /// <summary>Quantas pessoas cabem ao mesmo tempo na terra e na colheita.</summary>
    public required int Workers { get; init; }

    /// <summary>Dias entre semear e amadurecer, se o outono já tiver chegado.</summary>
    public required int GrowDays { get; init; }

    /// <summary>Comida de uma lavoura com todo o vigor, já separada a semente do ano seguinte.</summary>
    public required int Harvest { get; init; }

    /// <summary>O vigor de uma lavoura recém-semeada.</summary>
    public required int StartVigor { get; init; }

    /// <summary>Por pior que tenha sido o ano, sobra isto: nunca falta semente para recomeçar.</summary>
    public required int MinVigor { get; init; }

    /// <summary>O que um dia de cuidado devolve.</summary>
    public required int CareGain { get; init; }

    /// <summary>O que se perde em um dia sem chuva e sem rega.</summary>
    public required int DroughtLoss { get; init; }

    /// <summary>O que se perde quando o mato cresce no meio, em um dia de chuva sem cuidado.</summary>
    public required int WeedsLoss { get; init; }

    /// <summary>O que se perde com dois dias seguidos de chuva; quem cuida abre valas e perde a metade.</summary>
    public required int FloodLoss { get; init; }

    /// <summary>A partir de quantos coelhos na ilha eles entram na lavoura.</summary>
    public required int RabbitsFrom { get; init; }

    /// <summary>O que os coelhos comem por noite; com alguém por perto todo dia, a metade.</summary>
    public required int RabbitLoss { get; init; }

    /// <summary>Quanto do que ficou no pé se perde a cada dia de inverno, em porcentagem da colheita.</summary>
    public required int FrostPercent { get; init; }

    internal bool IsValid => LeanDays > 0 && TillMinutes > 0 && SowMinutes > 0 && CareMinutes > 0 && HarvestMinutes > 0 && WaterPerDay >= 0
        && Workers is > 0 and <= 4 && GrowDays > 0 && Harvest > 0 && MinVigor > 0 && MinVigor < StartVigor && StartVigor <= 100
        && CareGain > 0 && DroughtLoss > 0 && WeedsLoss > 0 && FloodLoss > 0 && RabbitsFrom > 0 && RabbitLoss > 0 && FrostPercent is > 0 and <= 100;
}
