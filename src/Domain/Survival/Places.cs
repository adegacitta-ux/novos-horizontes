using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Os lugares da ilha que se aprende trabalhando neles.</summary>
public enum PlaceKind
{
    Forest,
    Shoal,

    /// <summary>O caminho dos lobos; a posição é a da toca, só pelo terreno.</summary>
    WolfTrail,
}

/// <summary>Quanto alguém conhece um lugar.</summary>
public enum PlaceGrade
{
    Never,
    Visited,
    Known,
}

/// <summary>Um lugar: a mata pela âncora dela, o ponto de pesca pela posição. O nome da mata pode mudar; isto, não.</summary>
public sealed record IslandPlace(PlaceKind Kind, GridPosition Position);

/// <summary>O dia em que alguém avisou pela última vez que uma mata, ou um ponto de pesca, está acabando.</summary>
public sealed record PlaceNotice(PlaceKind Kind, int Day);

/// <summary>O que alguém já trabalhou em um lugar, em centésimos de minuto.</summary>
public sealed record PlaceLore(GridPosition Place, int Lore);
