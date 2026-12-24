namespace NovosHorizontes.Domain.World;

/// <summary>Posição de uma célula no mapa lógico, independente da projeção na tela.</summary>
public readonly record struct GridPosition(int X, int Y);
