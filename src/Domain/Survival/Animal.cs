using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public enum AnimalKind
{
    Rabbit,
    Boar,

    /// <summary>Só aparece à noite, vindo da mata, e não é caçado.</summary>
    Wolf,
}

/// <summary>Um animal solto na ilha. Só a <see cref="Colony"/> altera seu estado.</summary>
public sealed class Animal
{
    internal Animal(int id, AnimalKind kind, GridPosition home, GridPosition position)
    {
        Id = id;
        Kind = kind;
        Home = home;
        Position = position;
    }

    public int Id { get; }

    public AnimalKind Kind { get; }

    /// <summary>Centro da área onde vive; para o lobo, o ponto da mata de onde veio.</summary>
    public GridPosition Home { get; }

    public GridPosition Position { get; internal set; }

    /// <summary>Célula vizinha para onde está andando, se houver.</summary>
    public GridPosition? StepTarget { get; internal set; }

    public int StepElapsed { get; internal set; }

    /// <summary>Para onde corre ao escapar de um caçador; nulo quando está à vontade.</summary>
    public GridPosition? FleeTarget { get; internal set; }

    /// <summary>Se o lobo já fez o que veio fazer, ou se assustou, e está voltando para a mata.</summary>
    public bool IsLeaving { get; internal set; }
}
