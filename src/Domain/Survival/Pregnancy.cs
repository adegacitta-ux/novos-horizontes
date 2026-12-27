namespace NovosHorizontes.Domain.Survival;

/// <summary>Uma gravidez em curso.</summary>
/// <param name="OtherParentId">O pai da criança; continua sendo, mesmo que morra ou parta antes do nascimento.</param>
/// <param name="SinceDay">Dia em que começou.</param>
public sealed record Pregnancy(int OtherParentId, int SinceDay);
