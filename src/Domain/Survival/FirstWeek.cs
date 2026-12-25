namespace NovosHorizontes.Domain.Survival;

/// <summary>Um dos objetivos dos dias 2 a 7, na ordem em que aparecem.</summary>
public enum WeekGoal
{
    Provisions,
    Water,
    Food,
    GiveTasks,
    Storehouse,
    Tents,
    FirstTool,
    Firewood,
    KeepFire,
    WinterFood,

    /// <summary>Ouvir a história de alguém junto do fogo.</summary>
    Story,

    /// <summary>Cumprir o que alguém contou querer.</summary>
    Wish,
}

/// <summary>O andamento de um objetivo da semana, medido no estado da partida.</summary>
/// <param name="PersonId">De quem é a história ou o desejo.</param>
/// <param name="IsLate">Se vem de um dia anterior e ainda não foi feito.</param>
public sealed record WeekTask(WeekGoal Goal, int Progress, int Target, int? PersonId = null, bool IsLate = false)
{
    public bool IsDone => Progress >= Target;
}
