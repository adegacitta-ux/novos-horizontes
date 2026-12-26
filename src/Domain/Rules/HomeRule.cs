using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>A moradia que cresce no mesmo lugar: o custo de cada etapa e o quanto ela protege.</summary>
public sealed record HomeRule
{
    /// <summary>Dias de folga entre o fim de uma obra de moradia e o começo de outra que não seja a de um casal.</summary>
    public required int DaysBetween { get; init; }

    /// <summary>Da barraca à cabana.</summary>
    public required BuildingRule Cabin { get; init; }

    /// <summary>Da cabana à casa de madeira e pedra.</summary>
    public required BuildingRule House { get; init; }

    /// <summary>Da barraca direto à casa: a obra de quem se casa.</summary>
    public required BuildingRule WholeHouse { get; init; }

    /// <summary>Quanto do frio da barraca ainda entra, em porcentagem.</summary>
    public required IReadOnlyDictionary<HomeStage, int> ColdPercent { get; init; }

    /// <summary>Quanto do desgaste da barraca a moradia sofre, em porcentagem.</summary>
    public required IReadOnlyDictionary<HomeStage, int> WearPercent { get; init; }

    public BuildingRule RuleFor(HomeStage next, HomeStage from) =>
        next == HomeStage.Cabin ? Cabin : from == HomeStage.Tent ? WholeHouse : House;

    internal void Validate()
    {
        GameRules.Require(DaysBetween > 0, "As obras de moradia precisam de folga entre uma e outra.");
        GameRules.Require(new[] { Cabin, House, WholeHouse }.All(r => r is { WoodCost: > 0, WorkMinutes: > 0 }), "Cada etapa da moradia precisa de madeira e trabalho.");
        GameRules.Require(
            Enum.GetValues<HomeStage>().All(s => ColdPercent.GetValueOrDefault(s) is > 0 and <= 100 && WearPercent.GetValueOrDefault(s) is > 0 and <= 100),
            "Cada etapa da moradia diz quanto frio e quanto desgaste deixa passar.");
    }
}
