using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O que quem lidera faz sem ordem: espera um tempo e ajuda onde falta. Ver docs/FOUNDER_AUTONOMY.md.</summary>
public sealed partial class Colony
{
    private bool _hasFounderHelped;

    /// <summary>Se quem lidera já esperou o bastante e escolhe sozinho o que fazer, mesmo que não ache nada útil agora.</summary>
    public bool IsFounderHelping =>
        CanFounderHelp && Founder is { IsStaying: false, Order: null or { IsOwnIdea: true } } && Founder.WaitedMinutes >= Rules.Founder.HelpAfterMinutes;

    /// <summary>Se o trabalho que quem lidera tem pela frente só começa, ou recomeça, depois de um descanso.</summary>
    public bool IsFounderWinded =>
        Founder.Order is { Kind: OrderKind.Gather or OrderKind.Build or OrderKind.Craft or OrderKind.Repair or OrderKind.Tend or OrderKind.Farm or OrderKind.Hunt or OrderKind.Capture }
        && (Founder.IsTakingBreak || Founder.Energy < Rules.Energy.RestBelow);

    /// <summary>Minutos até começar a ajudar; nulo se tem ordem, se ficou de propósito ou se já ajuda.</summary>
    public int? MinutesUntilHelp =>
        CanFounderHelp && !IsNight && !IsFounderHelping && _heading == default && Founder is { IsStaying: false, Order: null }
            ? Rules.Founder.HelpAfterMinutes - Founder.WaitedMinutes : null;

    /// <summary>Na primeira missão, quem decide cada passo é o jogador.</summary>
    public bool CanFounderHelp => Mission is MissionStage.None or MissionStage.Over && Founder.IsAlive && CanWork(Founder);

    /// <summary>Se a pessoa segue a própria vontade agora: todos, menos quem lidera com uma ordem do jogador ou à espera dela.</summary>
    private bool IsOnOwn(Person person) => !person.IsFounder || IsFounderHelping;

    /// <summary>Fica onde está até a próxima ordem. À noite dorme, se tiver barraca.</summary>
    public CommandResult StayWithFounder()
    {
        if (!Founder.IsAlive)
        {
            return CommandResult.GameOver;
        }

        Founder.SetOrder(null);
        TakeOrders();
        Founder.IsStaying = true;
        return CommandResult.Ok;
    }

    /// <summary>Procura trabalho já, sem esperar.</summary>
    public CommandResult HelpWithFounder()
    {
        if (!CanFounderHelp)
        {
            return Founder.IsAlive ? CommandResult.NothingToDo : CommandResult.GameOver;
        }

        Founder.SetOrder(null);
        TakeOrders();
        Founder.WaitedMinutes = Rules.Founder.HelpAfterMinutes;
        return CommandResult.Ok;
    }

    /// <summary>O jogador falou: o que era ideia dele acaba, e a espera recomeça. A carga continua nas mãos.</summary>
    private void TakeOrders()
    {
        Founder.WaitedMinutes = 0;
        Founder.IsStaying = false;
        Founder.Choice = null;
        Founder.CuttingHalt = null;
    }

    /// <summary>De manhã quem lidera levanta com os outros e já ajuda. A espera só vale depois de uma ordem dada durante o dia.</summary>
    private void WakeFounder()
    {
        if (Time.Hour != Rules.NightEndHour || Time.Minute != 0 || !CanFounderHelp
            || Founder is not { IsStaying: false, Order: null or { Kind: OrderKind.Rest } })
        {
            return;
        }

        // A ordem de dormir não pode manter o fundador parado depois do amanhecer.
        if (Founder.Order?.Kind == OrderKind.Rest)
        {
            Founder.SetOrder(null);
        }

        Founder.IsTakingBreak = false;
        Founder.WaitedMinutes = Rules.Founder.HelpAfterMinutes;
    }

    /// <summary>De hora em hora, larga o que faz se outra coisa passou a ser mais útil. Sem ordem, a espera corre de dia.</summary>
    private void ReconsiderHelp(Person person)
    {
        if (!person.IsFounder || IsNight || !CanFounderHelp || person.IsStaying)
        {
            return;
        }

        if (person.Order is null)
        {
            person.WaitedMinutes = Math.Min(Rules.Founder.HelpAfterMinutes, person.WaitedMinutes + 1);
        }
        else if (person.Order is { IsOwnIdea: true, Kind: OrderKind.Gather or OrderKind.Build or OrderKind.Craft or OrderKind.Repair }
            && (Time.TotalMinutes + (person.Id * 7)) % Rules.Settlement.DecisionMinutes == 0 && BestWork(person)?.Goal != person.Choice?.Goal)
        {
            person.SetOrder(null);
        }
    }

    /// <summary>
    /// O trabalho mais útil pelas mesmas contas dos moradores, ou nulo. Não escolhe lugar de barraca, não gasta moedas,
    /// não abre negócio e não caça os últimos de uma espécie.
    /// </summary>
    private Order? ChooseHelp(Person person)
    {
        if (!IsFounderHelping)
        {
            return null;
        }

        if (ShouldStayHome(person))
        {
            return Own(new Order(OrderKind.Rest, TargetId: TentOf(person)!.Id));
        }

        if (IsGathering)
        {
            return ChooseEveningPlace(person) is { } place ? Own(place) : null;
        }

        if (IsFeasting || (Time.TotalMinutes + (person.Id * 7)) % IdleDecisionMinutes != 0)
        {
            return null;
        }

        // Primeiro termina o que ficou nas mãos com destino certo.
        if (person.Cargo is { Use: not CargoUse.Group })
        {
            return Own(new Order(OrderKind.Deposit));
        }

        var best = BestWork(person);
        var order = best is { } work ? OrderFrom(person, work.Work) : null;
        person.Choice = order is null ? null : new WorkChoice(best!.Value.Goal, ReasonFor(person, best.Value.Goal), IsTalented: false);
        if (order is null)
        {
            return person.Cargo is { } cargo && _stock[cargo.Resource] < StorageCapacity ? Own(new Order(OrderKind.Deposit)) : null;
        }

        person.CuttingHalt = null;
        if (!_hasFounderHelped)
        {
            _hasFounderHelped = true;
            Report(new GameEvent(EventKind.FounderHelps, Time.TotalMinutes, person.Id, Goal: best!.Value.Goal));
        }

        return Own(order);

        static Order Own(Order order) => order with { IsOwnIdea = true };
    }

    /// <summary>Quantos outros já estão na meta. Antes do assentamento, o que diz isso é a tarefa que o jogador deu.</summary>
    private int OthersOn(Person person, Goal goal) => _people.Count(p => p != person && p.IsAlive
        && (IsSettlement || p.IsFounder ? p.Choice?.Goal == goal : WaysTo(goal).Contains(p.Assignment)));
}
