using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que a bandeja de obras diz de cada uma.</summary>
public static partial class Texts
{
    /// <summary>Para que serve uma obra, em uma frase, antes de o jogador gastar com ela.</summary>
    public static string WhatFor(BuildingKind kind, GameRules rules) => kind switch
    {
        BuildingKind.Tent => "Onde você dorme, longe da chuva e do frio.",
        BuildingKind.Storehouse => $"Guarda mais {rules.Buildings[kind].StorageBonus} de cada coisa.",
        BuildingKind.Workbench => "Para fazer e consertar ferramentas.",
        BuildingKind.Benches => "Onde o grupo descansa, conversa e faz amizades.",
        BuildingKind.HenHouse => "Galinhas dão ovos e comem todo dia.",
        BuildingKind.PigPen => "Porcos dão carne e pele e comem todo dia.",
        BuildingKind.Torch => "Ilumina à noite, afasta os lobos e queima uma madeira por noite.",
        BuildingKind.Market => "Com ela aberta, as casas trocam o que têm por moedas.",
        BuildingKind.Workshop => "O seu próprio negócio, com o que você decidir fazer nele.",
        BuildingKind.Board => "Traz o jornal da vila.",
        BuildingKind.Bank => "Guarda as moedas de quem tem de sobra e empresta a quem precisa.",
        BuildingKind.Field => "Semeada na primavera e cuidada no verão, dá comida no outono.",
        _ => "",
    };

    /// <summary>Por que não dá para fabricar agora, no espaço de um cartão. O material que falta já está marcado no custo.</summary>
    public static string ShortProblem(CommandResult result) => result switch
    {
        CommandResult.NotEnoughWood or CommandResult.NotEnoughStone or CommandResult.NotEnoughHide => "",
        CommandResult.NeedsWorkbench => "Precisa da bancada",
        CommandResult.QueueFull => "Três na fila já",
        CommandResult.EnoughAlready => "Todos vestidos",
        _ => Describe(result) ?? "",
    };
}
