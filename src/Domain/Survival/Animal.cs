using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public enum AnimalKind
{
    Rabbit,
    Boar,

    /// <summary>Só aparece à noite, vindo da mata, e não é caçado.</summary>
    Wolf,

    /// <summary>De criação: solta na ilha ou no galinheiro.</summary>
    Hen,

    /// <summary>Javali amansado no chiqueiro.</summary>
    Pig,
}

/// <summary>Os passos da caça, na ordem em que se veem.</summary>
public enum HuntStage
{
    /// <summary>Indo atrás do bicho, em pé.</summary>
    Searching,

    /// <summary>Chegando perto, abaixado.</summary>
    Stalking,

    /// <summary>Ao alcance, parado, com a arma pronta.</summary>
    Aiming,
    Striking,

    /// <summary>O golpe falhou, o bicho fugiu, e a pessoa ainda não está pronta para outro.</summary>
    Missed,

    /// <summary>Separando a carne e a pele.</summary>
    Dressing,
}

/// <summary>Um bicho abatido. O número é o que ele tinha em vida.</summary>
public sealed record Carcass(int Id, AnimalKind Kind, GridPosition Position, int FellOn);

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

    public AnimalKind Kind { get; internal set; }

    /// <summary>Centro da área onde vive; para o lobo, a toca de onde veio.</summary>
    public GridPosition Home { get; internal set; }

    public GridPosition Position { get; internal set; }

    /// <summary>Célula vizinha para onde está andando, se houver.</summary>
    public GridPosition? StepTarget { get; internal set; }

    public int StepElapsed { get; internal set; }

    /// <summary>Para onde corre ao escapar de um caçador; nulo quando está à vontade.</summary>
    public GridPosition? FleeTarget { get; internal set; }

    /// <summary>Se o lobo já fez o que veio fazer, ou se assustou, e está voltando para a toca.</summary>
    public bool IsLeaving { get; internal set; }

    /// <summary>Se o lobo anda devagar, à espreita, em vez de correr.</summary>
    public bool IsStalking { get; internal set; }

    /// <summary>Cercado em que vive; nulo para quem está solto.</summary>
    public int? PenId { get; internal set; }

    /// <summary>Quem o leva amarrado para o cercado.</summary>
    public int? LeaderId { get; internal set; }

    /// <summary>Dia em que nasceu, para saber quando deixa de ser filhote.</summary>
    public int BornDay { get; internal set; }
}
