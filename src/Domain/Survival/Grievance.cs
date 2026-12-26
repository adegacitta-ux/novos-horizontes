namespace NovosHorizontes.Domain.Survival;

/// <summary>O que alguém fez que outra pessoa não perdoa. Só gênios que não combinam guardam mágoa.</summary>
public enum GrievanceKind
{
    /// <summary>Quebrou uma ferramenta de todos.</summary>
    BrokenTool,

    /// <summary>Ficou com a única ferramenta, e o outro trabalhou à mão.</summary>
    KeptTool,

    /// <summary>Descansou enquanto faltava algo e o outro trabalhava por isso.</summary>
    RestedInNeed,

    /// <summary>Tinha comido enquanto o outro passava fome.</summary>
    AteWhileHungry,

    /// <summary>Tirou comida do armazém escondido.</summary>
    Theft,

    /// <summary>Não pagou o combinado.</summary>
    Unpaid,

    /// <summary>Não devolveu o que o banco emprestou.</summary>
    LoanLost,
}

/// <summary>Um fato entre duas pessoas, guardado com elas. Sem ele, quem não combina só se evita.</summary>
/// <param name="ById">Quem fez; a outra pessoa da relação é quem ficou magoada.</param>
public sealed record Grievance(GrievanceKind Kind, long Minute, int ById, ToolKind? Tool = null, Goal? Goal = null);
