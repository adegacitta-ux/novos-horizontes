namespace NovosHorizontes.Domain.Rules;

/// <summary>A noite mais fria de cada inverno e a escolha que ela pede quando falta alguma coisa.</summary>
public sealed record ColdNightRule
{
    /// <summary>Dia do inverno em que ela começa, contando de 1.</summary>
    public required int DayOfWinter { get; init; }

    /// <summary>Hora da véspera em que o vento muda e o aviso chega.</summary>
    public required int WarningHour { get; init; }

    /// <summary>Hora em que a vila, já recolhida, conta o que tem.</summary>
    public required int Hour { get; init; }

    /// <summary>Quanto o frio dentro da barraca aperta nessa noite, para quem não tem roupa de pele.</summary>
    public required int ColdPercent { get; init; }

    /// <summary>Quanto o ar esfria a mais, em décimos de °C, no fundo dessa noite.</summary>
    public required int ExtraCold { get; init; }

    /// <summary>Lenha a mais para um fogo alto a noite toda, e quanto do frio ainda passa.</summary>
    public required int HighFireWood { get; init; }

    public required int HighFireColdPercent { get; init; }

    /// <summary>Hora do dia seguinte até a qual a comida precisa durar.</summary>
    public required int MealHour { get; init; }

    /// <summary>Saúde ou fome abaixo da qual alguém é contado entre os fracos.</summary>
    public required int FrailBelow { get; init; }

    /// <summary>Quanto a afinidade cresce entre quem cede a roupa e quem a recebe.</summary>
    public required int Gratitude { get; init; }

    public void Validate()
    {
        if (DayOfWinter < 1 || WarningHour is < 0 or > 23 || Hour is < 20 or > 23 || ColdPercent < 100 || ExtraCold < 0 || Gratitude < 0 || HighFireWood < 1
            || HighFireColdPercent is < 0 or > 100 || MealHour is < 6 or > 23 || FrailBelow is < 0 or > GameRules.Full)
        {
            throw new ArgumentException("Regras da noite mais fria fora dos limites.");
        }
    }
}
