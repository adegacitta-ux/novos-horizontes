using System;
using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>O que se diz dos cardumes: primeiro para onde vão, depois os números.</summary>
public static partial class Texts
{
    private static Sheet DescribeShoal(Colony colony, ResourceNode shoal)
    {
        var capacity = colony.Rules.Nodes[shoal.Kind].Capacity;
        var catchPercent = colony.CatchPercentOf(shoal);
        var advice = shoal.IsThin
            ? "Os moradores o deixam em paz até se recuperar, a não ser que a comida esteja acabando."
            : colony.TrendOf(shoal) == ShoalTrend.Falling ? "Sai mais peixe do que nasce. Pescar em outro ponto ajuda." : "";
        return new Sheet(NameOfShoal(colony, shoal), string.Join(" ", new[] { ShoalState(shoal, colony) + ".", advice }.Where(t => t.Length > 0)), [
            new SheetLine("Peixes", $"{shoal.Amount} de {capacity}", (float)shoal.Amount / capacity, IsBad: shoal.IsThin),
            new SheetLine("Rendimento", shoal.Amount == 0 ? "nenhum" : catchPercent == 100 ? "normal" : $"{catchPercent}% do normal", IsBad: catchPercent < 100),
            .. WhoKnows(colony, colony.PlaceOf(shoal)!),
        ], []);
    }

    /// <summary>"Cardume" até alguém conhecer bem o ponto e dar nome a ele.</summary>
    private static string NameOfShoal(Colony colony, ResourceNode shoal) =>
        colony.PlaceOf(shoal) is { } place && colony.FirstToKnow(place) is not null ? NameOfPlace(colony, place) : Name(shoal.Kind);

    /// <summary>Quanto há e para onde vai: "Cheio", "Pouco peixe, se recuperando".</summary>
    private static string ShoalState(ResourceNode shoal, Colony colony)
    {
        var share = 100 * shoal.Amount / colony.Rules.Nodes[shoal.Kind].Capacity;
        var amount = shoal.Amount == 0 ? "Sem peixe" : share <= colony.Rules.Shoals.ThinBelow ? "Quase sem peixe"
            : share < colony.Rules.Shoals.RecoveredAt ? "Pouco peixe" : share < 90 ? "Bastante peixe" : "Cheio de peixe";
        return amount + colony.TrendOf(shoal) switch
        {
            ShoalTrend.Falling => ", diminuindo",
            ShoalTrend.Rising when share < 90 => ", se recuperando",
            _ when shoal.IsThin && colony.Season == Season.Winter => ". No inverno, demora mais a voltar",
            _ => "",
        };
    }

    /// <summary>De que lado do acampamento ele fica na tela, que nunca gira.</summary>
    private static string PlaceOfShoal(Colony colony, int? id)
    {
        if (colony.Nodes.FirstOrDefault(n => n.Id == id) is not { } shoal)
        {
            return "da costa";
        }

        return $"{SideOfCamp(colony, shoal.Position)} do acampamento";
    }

    private static string SideOfCamp(Colony colony, GridPosition place)
    {
        var (x, y) = (place.X - colony.Camp.X, place.Y - colony.Camp.Y);
        var (right, down) = (x - y, (x + y) / 2);
        return Math.Abs(right) >= Math.Abs(down) ? right > 0 ? "à direita" : "à esquerda" : down > 0 ? "abaixo" : "acima";
    }

    private static string ShoalAdvice(Colony colony) =>
        colony.Nodes.Any(n => n is { Kind: NodeKind.FishSpot, IsThin: false }) ? "Pesque em outro ponto até ele se recuperar"
        : colony.Season == Season.Winter ? "Cace e guarde o estoque até os peixes voltarem" : "Colha ou cace até os peixes voltarem";
}
