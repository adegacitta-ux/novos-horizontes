using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public enum DilemmaKind
{
    /// <summary>Repartir pouca comida no inverno ou alimentar todos bem.</summary>
    WinterFood,

    /// <summary>Acolher náufragos famintos.</summary>
    Castaways,

    /// <summary>Um visitante quer morar aqui.</summary>
    NewResident,
}

public enum DilemmaChoice
{
    Ration,
    EatWell,
    Welcome,
    GiveFood,
    Refuse,
    AcceptVisitor,
    DeclineVisitor,
}

/// <summary>Uma escolha do jogador. Fica guardada para as pessoas se lembrarem dela.</summary>
public sealed record Decision(DilemmaKind Dilemma, DilemmaChoice Choice, long Minute);

/// <summary>Dilemas: escolhas em que toda opção tem um preço.</summary>
public sealed partial class Colony
{
    private readonly List<Decision> _decisions = [];

    /// <summary>Cenário da partida; sem ele, nenhum náufrago aparece.</summary>
    private Scenario? _scenario;

    /// <summary>O dilema que espera uma resposta do jogador. O tempo só para se a interface o parar.</summary>
    public DilemmaKind? PendingDilemma { get; private set; }

    public IReadOnlyList<Decision> Decisions => _decisions;

    /// <summary>Se o grupo escolheu comer menos neste inverno.</summary>
    public bool IsRationing => Season == Season.Winter && _decisions.Exists(
        d => d.Choice == DilemmaChoice.Ration && Time.Day - new GameTime(d.Minute).Day < Rules.DaysPerSeason);

    private int HungerPercent => IsRationing ? Rules.Dilemmas.RationHungerPercent : SeasonRule.HungerPercent;

    public static IReadOnlyList<DilemmaChoice> ChoicesOf(DilemmaKind dilemma) => dilemma switch
    {
        DilemmaKind.WinterFood => [DilemmaChoice.Ration, DilemmaChoice.EatWell],
        DilemmaKind.NewResident => [DilemmaChoice.AcceptVisitor, DilemmaChoice.DeclineVisitor],
        _ => [DilemmaChoice.Welcome, DilemmaChoice.GiveFood, DilemmaChoice.Refuse],
    };

    public CommandResult CanDecide(DilemmaChoice choice)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (PendingDilemma is not { } dilemma || !ChoicesOf(dilemma).Contains(choice))
        {
            return CommandResult.InvalidTarget;
        }

        return choice == DilemmaChoice.GiveFood && _stock[ResourceKind.Food] < Rules.Dilemmas.FoodGift
            ? CommandResult.NotEnoughFood
            : CommandResult.Ok;
    }

    public CommandResult Decide(DilemmaChoice choice)
    {
        var result = CanDecide(choice);
        if (result != CommandResult.Ok)
        {
            return result;
        }

        // Visitas se repetem: cada resposta fica no histórico, mas não entra na lista dos dilemas únicos.
        if (Applicant is { } visitor)
        {
            PendingDilemma = null;
            AnswerApplicant(visitor, choice == DilemmaChoice.AcceptVisitor);
            return result;
        }

        _decisions.Add(new Decision(PendingDilemma!.Value, choice, Time.TotalMinutes));
        PendingDilemma = null;
        Report(new GameEvent(EventKind.DecisionMade, Time.TotalMinutes, Choice: choice));
        if (choice == DilemmaChoice.GiveFood)
        {
            _stock[ResourceKind.Food] -= Rules.Dilemmas.FoodGift;
        }
        else if (choice == DilemmaChoice.Welcome)
        {
            WelcomeCastaways();
        }

        return CommandResult.Ok;
    }

    private void RaiseDilemmas()
    {
        if (PendingDilemma is not null || Time.Hour < Rules.Dilemmas.Hour || IsNight)
        {
            return;
        }

        // Cada dilema aparece uma vez. O da comida só faz sentido no inverno.
        if (Time.Day >= Rules.Dilemmas.WinterFoodDay && Season == Season.Winter && !WasDecided(DilemmaKind.WinterFood))
        {
            PendingDilemma = DilemmaKind.WinterFood;
        }
        else if (Time.Day >= Rules.Dilemmas.CastawaysDay && _scenario is { Castaways.Count: > 0 }
            && !WasDecided(DilemmaKind.Castaways))
        {
            PendingDilemma = DilemmaKind.Castaways;
        }

        bool WasDecided(DilemmaKind kind) => _decisions.Exists(d => d.Dilemma == kind);
    }

    /// <summary>Os náufragos entram para o grupo com fome e cansaço, a partir da praia.</summary>
    private void WelcomeCastaways()
    {
        foreach (var castaway in _scenario!.Castaways)
        {
            var person = CreatePerson(castaway, _scenario.Arrival.Shore);
            person.Health = Rules.Dilemmas.CastawayHealth;
            person.Energy = GameRules.Full / 2;
            person.Needs[NeedKind.Food] = new Need(Rules.Dilemmas.CastawayFood, 0);
            person.SetOrder(new Order(OrderKind.Move, Camp));
            _people.Add(person);
        }
    }
}
