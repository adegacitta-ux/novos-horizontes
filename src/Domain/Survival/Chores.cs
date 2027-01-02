using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Os serviços de que ninguém gosta e que alguém precisa fazer.</summary>
public enum ChoreKind
{
    /// <summary>Varrer a vila.</summary>
    Cleaning,

    /// <summary>Quebrar e carregar pedra.</summary>
    Stone,

    /// <summary>Passar a noite acordado, de vigia.</summary>
    Watch,
}

/// <summary>Como a vila divide o serviço ruim. É escolha do jogador, e nenhuma sai de graça.</summary>
public enum ChoreShare
{
    /// <summary>Faz quem rende mais. Anda depressa, e recai sempre sobre os mesmos.</summary>
    Volunteers,

    /// <summary>Cada adulto na sua vez. Ninguém se queixa, e quem não tem jeito também faz.</summary>
    Turns,

    /// <summary>Quem faz come uma porção a mais. Ninguém se queixa enquanto houver comida para isso.</summary>
    Reward,
}

/// <summary>Sujeira no chão da vila.</summary>
/// <param name="Work">Minutos de vassoura já dados.</param>
public sealed record Litter(GridPosition Cell, int Work = 0);
