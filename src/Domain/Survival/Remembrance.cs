using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O que fica de uma construção, mesmo depois de demolida. As tochas, muitas e iguais, não entram.</summary>
/// <param name="BuiltAt">Nulo quando a partida é anterior a este registro: ninguém anotou.</param>
/// <param name="Builders">Quem trabalhou na obra, na ordem em que chegou.</param>
/// <param name="Dwellers">Quem morou ali, na ordem em que chegou.</param>
/// <param name="ProposedBy">De quem foi a ideia; nulo quando não veio de um morador.</param>
public sealed record BuildingRecord(
    int Id, BuildingKind Kind, GridPosition Place, long? BuiltAt, IReadOnlyList<int> Builders, IReadOnlyList<int> Dwellers, long? GoneAt = null, int? ProposedBy = null,
    IReadOnlyList<HomeStep>? Steps = null);

/// <summary>Uma etapa de uma moradia: quando ficou pronta e quem a ergueu.</summary>
public sealed record HomeStep(HomeStage Stage, long Minute, IReadOnlyList<int> Builders);

/// <summary>O começo de tudo: quando o lugar foi escolhido e quem acendeu o fogo.</summary>
/// <param name="WasChosen">Falso quando a tarde avançou sem escolha e o grupo se instalou por conta própria.</param>
public sealed record Beginnings(long? CampAt = null, bool WasChosen = false, long? FireAt = null, int? FireById = null);

/// <summary>Como a vila estava na virada do ano.</summary>
/// <param name="Year">O ano que terminou.</param>
/// <param name="CutForestPercent">De cada cem árvores, quantas estavam ralas ou no toco.</param>
public sealed record YearMark(int Year, int People, int CutForestPercent);
