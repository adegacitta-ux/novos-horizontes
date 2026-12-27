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

    /// <summary>Alguém pegou comida escondido.</summary>
    Theft,

    /// <summary>A mata perto do assentamento está acabando.</summary>
    Forest,

    /// <summary>Apertar o ritmo antes do inverno ou manter as folgas.</summary>
    Rhythm,

    /// <summary>Um morador pede uma promessa ao fundador.</summary>
    Request,

    /// <summary>Os mantimentos do barco: uma refeição farta ou poupar.</summary>
    Provisions,

    /// <summary>O jornal vai sair com uma notícia ruim sobre quem lidera.</summary>
    BadNews,

    /// <summary>Uma criança sem família precisa de um lar, e a família de quem lidera pode acolhê-la.</summary>
    Adoption,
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
    Punish,
    Forgive,
    OpenStore,
    SpareForest,
    CutForest,
    PushHarder,
    KeepRest,
    MakePromise,
    DeclinePromise,
    ShareProvisions,
    SaveProvisions,
    LetItOut,
    HoldItBack,
    Adopt,
    DeclineAdoption,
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

    /// <summary>Comida para comer bem, só com o estoque, nos dias de inverno que faltam, contando hoje.</summary>
    public int FoodToEndOfWinter =>
        WinterFoodTarget * (Rules.DaysPerSeason - ((Time.Day - 1) % Rules.DaysPerSeason)) / Rules.DaysPerSeason;

    private bool IsShortForWinter => _stock[ResourceKind.Food] < FoodToEndOfWinter * Rules.Dilemmas.ShortWinterPercent / 100;

    private int HungerPercent => IsRationing ? Rules.Dilemmas.RationHungerPercent
        : IsSparing ? SeasonRule.HungerPercent * Rules.FirstWeek.SparingHungerPercent / 100 : SeasonRule.HungerPercent;

    public static IReadOnlyList<DilemmaChoice> ChoicesOf(DilemmaKind dilemma) => dilemma switch
    {
        DilemmaKind.WinterFood => [DilemmaChoice.Ration, DilemmaChoice.EatWell],
        DilemmaKind.NewResident => [DilemmaChoice.AcceptVisitor, DilemmaChoice.DeclineVisitor],
        DilemmaKind.Theft => [DilemmaChoice.Punish, DilemmaChoice.Forgive, DilemmaChoice.OpenStore],
        DilemmaKind.Forest => [DilemmaChoice.SpareForest, DilemmaChoice.CutForest],
        DilemmaKind.Rhythm => [DilemmaChoice.PushHarder, DilemmaChoice.KeepRest],
        DilemmaKind.Provisions => [DilemmaChoice.ShareProvisions, DilemmaChoice.SaveProvisions],
        DilemmaKind.BadNews => [DilemmaChoice.LetItOut, DilemmaChoice.HoldItBack],
        DilemmaKind.Adoption => [DilemmaChoice.Adopt, DilemmaChoice.DeclineAdoption],
        DilemmaKind.Request => [DilemmaChoice.MakePromise, DilemmaChoice.DeclinePromise],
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

        var cost = choice switch
        {
            DilemmaChoice.GiveFood => Rules.Dilemmas.FoodGift,
            DilemmaChoice.OpenStore => SharedFoodCost,
            DilemmaChoice.ShareProvisions => ProvisionsMeal,
            _ => 0,
        };
        return _stock[ResourceKind.Food] < cost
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
            if (choice == DilemmaChoice.DeclineVisitor)
            {
                BreakVow(VowKind.OpenDoor);
            }

            return result;
        }

        if (ChildToAdopt is { } child)
        {
            PendingDilemma = null;
            AnswerAdoption(child, choice == DilemmaChoice.Adopt);
            return result;
        }

        if (Request is { } request && PendingDilemma == DilemmaKind.Request)
        {
            PendingDilemma = null;
            Settle(request, choice == DilemmaChoice.MakePromise ? PromiseState.Open : PromiseState.Refused);
            return result;
        }

        _decisions.Add(new Decision(PendingDilemma!.Value, choice, Time.TotalMinutes));
        PendingDilemma = null;
        Report(new GameEvent(EventKind.DecisionMade, Time.TotalMinutes, Choice: choice));
        if (choice == DilemmaChoice.GiveFood)
        {
            TakeFromStock(ResourceKind.Food, Rules.Dilemmas.FoodGift, StockFlow.Shared);
            LeavePaper(choice);
        }
        else if (choice == DilemmaChoice.Welcome)
        {
            WelcomeCastaways();
        }
        else if (choice == DilemmaChoice.Refuse)
        {
            BreakVow(VowKind.OpenDoor);
            LeavePaper(choice);
            ApplyCommunityChoice(choice);
        }
        else if (choice == DilemmaChoice.ShareProvisions)
        {
            ShareProvisions();
        }
        else if (choice is DilemmaChoice.LetItOut or DilemmaChoice.HoldItBack)
        {
            SettleBadNews(choice);
        }
        else
        {
            ApplyCommunityChoice(choice);
        }

        return CommandResult.Ok;
    }

    private void RaiseDilemmas()
    {
        if (PendingDilemma is null && ShouldAskAboutProvisions)
        {
            PendingDilemma = DilemmaKind.Provisions;
        }

        if (PendingDilemma is not null || Time.Hour < Rules.Dilemmas.Hour || IsNight)
        {
            return;
        }

        // Cada dilema aparece uma vez. O da comida, que só faz sentido no inverno, volta nos invernos apertados.
        if (Time.Day >= Rules.Dilemmas.WinterFoodDay && Season == Season.Winter
            && (!WasDecided(DilemmaKind.WinterFood) || (IsShortForWinter && !WasDecidedWithin(DilemmaKind.WinterFood, Rules.DaysPerSeason))))
        {
            PendingDilemma = DilemmaKind.WinterFood;
        }
        else if (Time.Day >= Rules.Dilemmas.CastawaysDay && _scenario is { Castaways.Count: > 0 }
            && !WasDecided(DilemmaKind.Castaways))
        {
            PendingDilemma = DilemmaKind.Castaways;
        }
        else
        {
            RaiseCommunityDilemmas();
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
            Remember(new GameEvent(EventKind.VisitorJoined, Time.TotalMinutes, person.Id));
        }
    }
}
