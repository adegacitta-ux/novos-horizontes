namespace NovosHorizontes.Domain.Survival;

/// <summary>Quanto a pessoa domina o ofício.</summary>
public enum TradeLevel
{
    Beginner,
    Skilled,
    Master,
}

/// <summary>O ofício de uma pessoa: a que meta ela se dedica, desde quando e há quantos dias ele está parado.</summary>
public sealed record Trade(Goal Goal, int SinceDay, int IdleDays = 0);
