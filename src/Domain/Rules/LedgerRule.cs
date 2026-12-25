namespace NovosHorizontes.Domain.Rules;

/// <summary>As contas do estoque: quando o jogador passa a vê-las e por quanto tempo elas ficam guardadas.</summary>
public sealed record LedgerRule
{
    public required int StartDay { get; init; }

    /// <summary>Dias guardados, contando o de hoje.</summary>
    public required int KeepDays { get; init; }

    /// <summary>Dias completos usados para dizer quanto entra e sai por dia.</summary>
    public required int AverageDays { get; init; }

    /// <summary>Um gasto que não é comer nem beber entra no aviso de falta a partir desta parte do total.</summary>
    public required int NotablePercent { get; init; }

    internal void Validate()
    {
        if (StartDay < 1 || AverageDays < 1 || KeepDays <= AverageDays || NotablePercent is < 1 or > 100)
        {
            throw new InvalidDataException("Regras das contas do estoque inválidas.");
        }
    }
}
