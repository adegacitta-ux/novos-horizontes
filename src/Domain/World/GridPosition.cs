namespace NovosHorizontes.Domain.World;

/// <summary>Posição de uma célula no mapa lógico, independente da projeção na tela.</summary>
public readonly record struct GridPosition(int X, int Y)
{
    /// <summary>Distância em passos, contando diagonais como um passo.</summary>
    public int DistanceTo(GridPosition other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));
}
