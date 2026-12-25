namespace NovosHorizontes.Domain.Survival;

/// <summary>Por que um negócio fechou. A ordem entra no arquivo salvo: motivos novos vão para o fim.</summary>
public enum BusinessEnd
{
    /// <summary>Dias seguidos sem produzir nem vender.</summary>
    NoWork,

    /// <summary>Quem era dono morreu, e ninguém adulto da família pôde assumir.</summary>
    NoHeir,

    /// <summary>Quem era dono foi embora da ilha.</summary>
    OwnerLeft,

    /// <summary>A oficina foi desmontada.</summary>
    Dismantled,
}

/// <summary>Por que alguém deixou o emprego.</summary>
public enum JobEnd
{
    /// <summary>O salário faltou dias seguidos.</summary>
    Unpaid,

    /// <summary>Não havia serviço.</summary>
    NoWork,

    /// <summary>Virou rival de quem é dono.</summary>
    Rivalry,
}

/// <summary>O que o negócio pode fazer agora.</summary>
public enum BusinessState
{
    /// <summary>A oficina ainda está em obra.</summary>
    UnderConstruction,

    /// <summary>Falta algo para o dia, e todos trabalham para o grupo.</summary>
    GroupComesFirst,

    /// <summary>A banca está cheia do que ele faz.</summary>
    StallFull,

    /// <summary>Uma carga vendida não paga quem a fez.</summary>
    PayTooHigh,
    Working,
}

/// <summary>Quem trabalha em um negócio e recebe por carga.</summary>
public sealed record Employee(int PersonId, int SinceDay, int UnpaidDays = 0, int IdleDays = 0);

/// <summary>As contas de um dia: o que entrou de vendas, o que saiu em salários e quantas cargas ficaram prontas.</summary>
public sealed record BusinessDay(int Day, int Income = 0, int Wages = 0, int Loads = 0);

/// <summary>
/// Um negócio. O nome guarda quem o abriu; o dono pode mudar, e o caixa, a oficina, os empregados e a história ficam.
/// </summary>
public sealed record Business(int Id, int FounderId, int OwnerId, ResourceKind Good, int WorkshopId, int OpenedDay, int Coins, int Wage)
{
    public IReadOnlyList<Employee> Employees { get; init; } = [];

    public IReadOnlyList<BusinessDay> Days { get; init; } = [];

    public int IdleDays { get; init; }

    public int? ClosedDay { get; init; }

    public BusinessEnd? End { get; init; }

    public bool IsClosed => ClosedDay is not null;
}
