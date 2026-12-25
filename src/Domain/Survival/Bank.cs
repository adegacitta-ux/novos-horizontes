namespace NovosHorizontes.Domain.Survival;

/// <summary>O que alguém vai fazer no balcão do banco.</summary>
public enum BankErrand
{
    Deposit,
    Withdraw,
    Borrow,
}

/// <summary>A resposta a um pedido de empréstimo. A ordem entra no arquivo salvo.</summary>
public enum LoanAnswerKind
{
    Granted,

    /// <summary>Quem pede e quem responde são rivais.</summary>
    Rivalry,

    /// <summary>Já deixou de pagar antes.</summary>
    BadRecord,

    /// <summary>Ainda paga outro.</summary>
    AlreadyOwes,

    /// <summary>Põe pouco do próprio dinheiro.</summary>
    LittleOfTheirOwn,

    /// <summary>O que o negócio ganha não paga a prestação.</summary>
    CannotPay,

    /// <summary>O cofre não tem o bastante, sem mexer na reserva de quem guardou.</summary>
    VaultShort,
}

public enum LoanState
{
    Open,
    Paid,

    /// <summary>O banco desistiu de receber.</summary>
    Lost,
}

/// <summary>Moedas guardadas em nome de alguém; nulo é a caixa comum.</summary>
public sealed record Deposit(int? PersonId, int Amount);

/// <summary>Um empréstimo. Cada pagamento abate primeiro o que foi emprestado e, no fim, os juros.</summary>
public sealed record Loan(int Id, int BorrowerId, int Amount, int Interest, int Installment, int TakenDay)
{
    public int Paid { get; init; }

    /// <summary>Dias seguidos sem pagar nada. Quem paga só uma parte ganha mais tempo.</summary>
    public int LateDays { get; init; }

    public LoanState State { get; init; }

    public int Left => Amount + Interest - Paid;

    /// <summary>O que falta do valor emprestado, sem os juros.</summary>
    public int PrincipalLeft => Math.Max(0, Amount - Paid);
}

/// <summary>Um pedido e a resposta, com as contas que a explicam.</summary>
/// <param name="Have">O que a pessoa ou o cofre tinha, conforme a resposta.</param>
/// <param name="Need">O que seria preciso.</param>
public sealed record LoanAnswer(int Day, int PersonId, int Amount, LoanAnswerKind Kind, int Have = 0, int Need = 0);

public enum BankEnd
{
    OwnerLeft,
    NoHeir,

    /// <summary>Perdeu mais do que tinha.</summary>
    Broke,
}

/// <summary>
/// O banco de uma casa. As moedas do cofre existem de verdade; o que está guardado e o que foi emprestado são contas a
/// pagar e a receber, e por isso nenhuma operação cria moedas.
/// </summary>
public sealed record Bank(int OwnerId, int BuildingId, int OpenedDay, int Vault)
{
    public IReadOnlyList<Deposit> Deposits { get; init; } = [];

    /// <summary>Todos os empréstimos, inclusive os que já acabaram: é a memória de quem paga e de quem não paga.</summary>
    public IReadOnlyList<Loan> Loans { get; init; } = [];

    /// <summary>As últimas respostas, da mais antiga à mais nova.</summary>
    public IReadOnlyList<LoanAnswer> Answers { get; init; } = [];

    /// <summary>Juros recebidos desde a última divisão.</summary>
    public int Interest { get; init; }

    /// <summary>O que a casa pôs do próprio dinheiro ao abrir.</summary>
    public int Capital { get; init; }

    /// <summary>Por que está fechando ou fechou. Fechando, ele só recebe o que falta e devolve o que guardou.</summary>
    public BankEnd? End { get; init; }

    public int? ClosedDay { get; init; }

    public int Saved => Deposits.Sum(d => d.Amount);

    /// <summary>O que ainda tem a receber, sem os juros.</summary>
    public int Lent => Loans.Where(l => l.State == LoanState.Open).Sum(l => l.PrincipalLeft);

    /// <summary>O que é da casa que o abriu, depois de devolver tudo o que guarda.</summary>
    public int Own => Vault + Lent - Saved;
}
