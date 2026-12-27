using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O que levou alguém a propor a obra. Sempre algo que se vê no estado da vila.</summary>
public enum ProposalReason
{
    /// <summary>Há bichos no cercado, longe de qualquer luz.</summary>
    DarkPen,

    /// <summary>O que o grupo junta quase não cabe mais.</summary>
    FullStore,

    /// <summary>Não há armazém nenhum.</summary>
    NoStore,

    /// <summary>Não há bancada para fazer ferramentas melhores.</summary>
    NoWorkbench,

    /// <summary>Ninguém tem onde sentar e conversar.</summary>
    NoCircle,

    /// <summary>Há bichos soltos por perto, e nenhum cercado para eles.</summary>
    NoPen,

    /// <summary>As casas já têm ofícios e trocam de mão em mão.</summary>
    NoMarket,

    /// <summary>As notícias correm de boca em boca.</summary>
    NoBoard,

    /// <summary>Poucas luzes em volta das casas.</summary>
    DarkNights,

    /// <summary>No último inverno a comida quase não deu.</summary>
    LeanWinter,

    /// <summary>A lavoura que existe já não chega para todos.</summary>
    MoreMouths,
}

public enum ProposalState
{
    /// <summary>Espera a resposta de quem lidera.</summary>
    Asked,

    /// <summary>O grupo junta o material e começa a obra sozinho.</summary>
    Underway,

    /// <summary>O grupo junta o material, e quem lidera escolhe o lugar.</summary>
    AwaitingPlace,
}

public enum ProposalAnswer
{
    Accept,
    ChoosePlace,
    NotNow,
}

/// <summary>Uma obra que alguém da vila quer ver de pé.</summary>
/// <param name="PersonId">Quem propôs.</param>
/// <param name="Place">Onde o grupo faria, se o lugar continuar livre.</param>
public sealed record Proposal(BuildingKind Building, int PersonId, ProposalReason Reason, GridPosition Place, long Minute, ProposalState State = ProposalState.Asked);

/// <summary>Uma obra recusada por enquanto.</summary>
/// <param name="UntilDay">Até este dia, ninguém volta ao assunto.</param>
public sealed record PostponedWork(BuildingKind Building, int UntilDay);
