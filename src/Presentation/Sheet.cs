using System.Collections.Generic;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que um botão do painel manda fazer. Cada um leva a um comando que o jogo já tem.</summary>
public enum SheetCommand
{
    /// <summary>O que a construção oferece ao fundador: entrar, trabalhar, vender, abrir o negócio, consertar.</summary>
    Use,
    Tend,

    /// <summary>Seguir as pegadas dos lobos até a toca.</summary>
    FollowTracks,

    /// <summary>Fazer o que a lavoura pede agora.</summary>
    Farm,
    Store,
    LightFire,
    Craft,
    Mend,
    GoThere,

    /// <summary>Mostra de novo a descoberta inteira.</summary>
    ReadDiscovery,
    ShowStock,
    ShowCoins,
    ShowBusinesses,
    ShowBank,
    BankDeposit,
    BankWithdraw,
    BankBorrow,

    /// <summary>Ir ao mural e abrir a folha mais nova.</summary>
    ReadNews,

    /// <summary>Mandar tirar as tábuas do casco, ou deixá-lo como está.</summary>
    BreakWreck,
    SpareWreck,

    /// <summary>Deixar a mata da árvore escolhida em pousio, ou voltar a coletar nela.</summary>
    ToggleForestFallow,

    /// <summary>Começar a próxima etapa de uma moradia.</summary>
    RaiseHome,
}

/// <summary>Um botão do painel; com um problema, aparece apagado e diz por quê.</summary>
public sealed record SheetAction(SheetCommand Command, string Text, string? Problem = null);

/// <summary>Uma linha do painel: o que é, quanto é e, se couber, uma barra de 0 a 1 e o desenho do recurso.</summary>
public sealed record SheetLine(string Text, string Value = "", float? Fill = null, ResourceKind? Resource = null, bool IsBad = false);

/// <summary>O que se sabe de uma construção ou de um objeto, lido da simulação e pronto para mostrar.</summary>
public sealed record Sheet(string Title, string State, IReadOnlyList<SheetLine> Lines, IReadOnlyList<SheetAction> Actions, bool HasTools = false);
