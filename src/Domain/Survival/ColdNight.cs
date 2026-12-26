namespace NovosHorizontes.Domain.Survival;

/// <summary>O que se pode fazer na noite mais fria. Cada uma só aparece se faltar o que ela resolve.</summary>
public enum ColdNightChoice
{
    /// <summary>Cada um atravessa a noite com o que tem.</summary>
    AsWeAre,

    /// <summary>Alguém da vila cede a própria roupa a quem está mais fraco.</summary>
    GiftedCoat,

    /// <summary>Quem lidera cede a própria roupa.</summary>
    LeaderCoat,

    /// <summary>Mais lenha no fogo até amanhecer.</summary>
    HighFire,

    /// <summary>Quem está mais fraco come primeiro.</summary>
    FeedTheWeak,

    /// <summary>Quem vai buscar comida de manhã come primeiro.</summary>
    FeedTheAble,
}

/// <summary>A noite mais fria do primeiro inverno: o que havia, o que se escolheu e como amanheceu.</summary>
/// <param name="Wood">Lenha guardada quando a vila contou o que tinha.</param>
/// <param name="WoodNeeded">Lenha para a fogueira chegar ao amanhecer.</param>
/// <param name="FoodNeeded">Comida para todos até a refeição do dia seguinte.</param>
public sealed record ColdNight(long Minute, int Wood, int WoodNeeded, int Food, int FoodNeeded)
{
    /// <summary>Quem não tinha roupa de pele.</summary>
    public IReadOnlyList<int> WithoutCoat { get; init; } = [];

    /// <summary>Quem já estava fraco, do mais fraco para o menos.</summary>
    public IReadOnlyList<int> Frail { get; init; } = [];

    /// <summary>Nulo enquanto ninguém respondeu, e para sempre se não faltava nada.</summary>
    public ColdNightChoice? Choice { get; init; }

    /// <summary>Quem cedeu a roupa por esta noite, e a quem.</summary>
    public int? GiverId { get; init; }

    public int? ReceiverId { get; init; }

    /// <summary>Quem come primeiro; vazio quando a comida é de todos.</summary>
    public IReadOnlyList<int> FedFirst { get; init; } = [];

    /// <summary>Quem perdeu todo o calor do corpo durante a noite.</summary>
    public IReadOnlyList<int> Chilled { get; init; } = [];

    /// <summary>Quem passou a noite sem nada no estômago.</summary>
    public IReadOnlyList<int> Hungry { get; init; } = [];

    /// <summary>Quando a fogueira apagou por falta de lenha.</summary>
    public long? FireOutAt { get; init; }

    /// <summary>O amanhecer; nulo enquanto a noite dura.</summary>
    public long? EndedAt { get; init; }

    public bool IsFoodShort => Food < FoodNeeded;

    public bool IsWoodShort => Wood < WoodNeeded;
}
