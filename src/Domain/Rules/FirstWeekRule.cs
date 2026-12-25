namespace NovosHorizontes.Domain.Rules;

/// <summary>Os dias seguintes à primeira noite: a escolha sobre os mantimentos do barco e as histórias junto do fogo.</summary>
public sealed record FirstWeekRule
{
    /// <summary>Último dia com objetivos próprios; na manhã seguinte a abertura termina.</summary>
    public required int LastDay { get; init; }

    /// <summary>Dia e hora em que o grupo decide o que fazer com os mantimentos do barco.</summary>
    public required int ProvisionsDay { get; init; }

    public required int ProvisionsHour { get; init; }

    /// <summary>Por quantos dias a escolha dos mantimentos vale, contando o da escolha.</summary>
    public required int ProvisionsDays { get; init; }

    /// <summary>Quem poupa come esta parte do comum e recupera esta parte do fôlego, em porcentagem.</summary>
    public required int SparingHungerPercent { get; init; }

    public required int SparingRestPercent { get; init; }

    /// <summary>Comida que cada um come na refeição farta.</summary>
    public required int MealPerPerson { get; init; }

    /// <summary>Quem comeu bem se cansa menos no trabalho, em porcentagem do comum.</summary>
    public required int WellFedEffortPercent { get; init; }

    /// <summary>Hora em que o grupo larga o trabalho e se junta ao fogo para ouvir alguém.</summary>
    public required int StoryHour { get; init; }

    /// <summary>Quanto passa a render quem viu o próprio desejo se cumprir, em porcentagem.</summary>
    public required int GrantedWorkPercent { get; init; }

    /// <summary>Estoque de água e de comida por pessoa que o grupo tenta alcançar no segundo dia.</summary>
    public required int SuppliesPerPerson { get; init; }
}
