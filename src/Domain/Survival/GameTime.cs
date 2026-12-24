namespace NovosHorizontes.Domain.Survival;

/// <summary>Instante do jogo, em minutos desde a meia-noite do primeiro dia.</summary>
public readonly record struct GameTime(long TotalMinutes)
{
    public const int MinutesPerDay = 24 * 60;

    /// <summary>Dia da partida, a partir de 1.</summary>
    public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;

    public int Hour => (int)(TotalMinutes % MinutesPerDay) / 60;

    public int Minute => (int)(TotalMinutes % 60);

    public GameTime Next() => new(TotalMinutes + 1);
}
