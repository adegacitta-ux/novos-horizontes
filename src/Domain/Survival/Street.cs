using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A rua que leva o nome de quem fundou a vila: um ponto dela basta, porque o calçamento não some.</summary>
public sealed record Street(int PersonId, GridPosition Place, int NamedDay);
