namespace NovosHorizontes.Domain.Rules;

/// <summary>O jornal: uma folha no mural, escrita por um morador a cada estação, só com o que aconteceu.</summary>
public sealed record NewspaperRule
{
    /// <summary>Hora em que a pessoa que escreve começa.</summary>
    public required int Hour { get; init; }

    /// <summary>Depois desta hora, a edição sai mesmo que falte algo ao grupo; e ninguém começa mais tarde do que <see cref="LastHour"/>.</summary>
    public required int LateHour { get; init; }

    public required int LastHour { get; init; }

    public required int WriteMinutes { get; init; }

    public required int ReadMinutes { get; init; }

    /// <summary>Dias, no mínimo, entre duas edições.</summary>
    public required int MinDays { get; init; }

    /// <summary>Quantos dias para trás a primeira edição conta.</summary>
    public required int FirstDays { get; init; }

    public required int MaxNews { get; init; }

    /// <summary>Confiança que muda em quem lê uma promessa cumprida, ou uma notícia ruim sobre quem lidera.</summary>
    public required int GoodNewsTrust { get; init; }

    public required int BadNewsTrust { get; init; }

    /// <summary>Confiança de quem escreve, quando a notícia sai e quando é segurada.</summary>
    public required int EditorTrust { get; init; }

    public required int HeldEditorTrust { get; init; }

    /// <summary>Chance de a notícia segurada se espalhar, quantos dias depois, e a confiança que todos perdem.</summary>
    public required int LeakPercent { get; init; }

    public required int LeakDays { get; init; }

    public required int LeakTrust { get; init; }

    internal void Validate()
    {
        if (Hour < 0 || LateHour < Hour || LastHour < LateHour || LastHour > 23 || WriteMinutes < 1 || ReadMinutes < 1 || MinDays < 1 || FirstDays < 1
            || MaxNews < 1 || LeakPercent is < 0 or > 100 || LeakDays < 1
            || new[] { GoodNewsTrust, BadNewsTrust, EditorTrust, HeldEditorTrust, LeakTrust }.Any(t => t < 0))
        {
            throw new InvalidDataException("Regras do jornal inválidas.");
        }
    }
}
