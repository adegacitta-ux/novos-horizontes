namespace NovosHorizontes.Domain.Rules;

/// <summary>A primeira missão: do desembarque à manhã do segundo dia.</summary>
public sealed record FirstMissionRule
{
    /// <summary>A que distância do fundador, em células, o grupo percebe o que há em volta.</summary>
    public required int SightRange { get; init; }

    /// <summary>Células livres em volta do acampamento para caberem as barracas, e a distância em que elas contam.</summary>
    public required int CampRoom { get; init; }

    public required int CampReach { get; init; }

    /// <summary>Hora em que o grupo se instala por conta própria, se ninguém escolheu o lugar.</summary>
    public required int SettleHour { get; init; }

    /// <summary>Madeira e trabalho para montar a fogueira.</summary>
    public required int FireWood { get; init; }

    public required int FireMinutes { get; init; }

    /// <summary>Abaixo disto a água do barco fica curta, e buscá-la passa à frente do acampamento.</summary>
    public required int UrgentWater { get; init; }

    /// <summary>Hora em que o grupo pensa na comida do dia seguinte.</summary>
    public required int FoodNoticeHour { get; init; }

    /// <summary>Fôlego por minuto de quem passa a primeira noite ao relento, com e sem fogueira.</summary>
    public required int OutdoorsWithFire { get; init; }

    public required int OutdoorsWithoutFire { get; init; }
}

/// <summary>Como a ilha coberta se revela.</summary>
public sealed record ExplorationRule
{
    /// <summary>Até quantas horas antes da noite alguém ainda sai para procurar o que falta.</summary>
    public required int HoursBeforeNight { get; init; }

    /// <summary>Até que distância do acampamento, em células, uma árvore cortada pesa na conta da mata da vila.</summary>
    public required int ForestWithin { get; init; }

    /// <summary>Até onde se vê, em células, de cima de um lugar alto.</summary>
    public required int OverlookRange { get; init; }
}

/// <summary>Como o material chega às obras.</summary>
public sealed record HaulingRule
{
    /// <summary>Viagens em que uma obra pequena se divide; as grandes levam uma carga cheia por viagem.</summary>
    public required int Trips { get; init; }

    /// <summary>Parte do trabalho que é preparar o chão, em porcentagem; dá para fazer sem material.</summary>
    public required int GroundPercent { get; init; }
}
