using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Da primeira manhã ao fim do dia 7: a escolha sobre os mantimentos, as histórias contadas junto do fogo e o desejo de
/// cada um. O que já foi contado ou cumprido está na crônica, sem outro registro.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Se a partida está nos dias guiados que seguem a primeira noite.</summary>
    public bool IsFirstWeek => Mission == MissionStage.Over && FirstNight is not null && Time.Day <= Rules.FirstWeek.LastDay;

    /// <summary>Se o grupo já fabricou algo além do que veio no barco.</summary>
    public bool HasMadeTool => _nextToolId > (_scenario?.Tools.Count ?? 0) + 1;

    /// <summary>O grupo escolheu poupar os mantimentos, e o corpo sente.</summary>
    public bool IsSparing => IsLiving(DilemmaChoice.SaveProvisions);

    /// <summary>O grupo comeu bem, e o trabalho cansa menos.</summary>
    public bool IsWellFed => IsLiving(DilemmaChoice.ShareProvisions);

    /// <summary>A parte da tarde em que todos se juntam ao fogo, nos dias em que alguém tem algo a contar.</summary>
    public bool IsStoryTime => IsFirstWeek && !IsRaining && IsFireLit && Time.Hour >= Rules.FirstWeek.StoryHour && !IsNight
        && (NextTeller is not null || _chronicle.Exists(e => e.Kind == ChronicleKind.StoryTold && new GameTime(e.Minute).Day == Time.Day));

    /// <summary>De quem é a vez hoje, antes e depois de contar.</summary>
    public Person? TellerToday => NextTeller ?? (_chronicle.FindLast(
        e => e.Kind == ChronicleKind.StoryTold && new GameTime(e.Minute).Day == Time.Day) is { } told ? _people.Find(p => p.Id == told.PersonId) : null);

    /// <summary>Quem conta a próxima história; nulo se ninguém tem o que contar hoje.</summary>
    public Person? NextTeller => _chronicle.Exists(e => e.Kind == ChronicleKind.StoryTold && new GameTime(e.Minute).Day == Time.Day) ? null
        : (from known in _scenario?.People ?? []
           where known.Story is not null && known.StoryDay <= Time.Day
           orderby known.StoryDay
           let person = _people.Find(p => p.Name == known.Name && p.IsAlive && !p.IsFounder)
           where person is not null && !IsStoryKnown(person)
           select person).FirstOrDefault();

    /// <summary>Se quem lidera dorme de verdade, dentro da barraca: deitar-se não basta.</summary>
    public bool IsFounderAsleep => IsNight && Founder is { IsAlive: true, Order.Kind: OrderKind.Rest } && IsSheltered(Founder);

    /// <summary>Se o grupo já ouviu de onde a pessoa veio.</summary>
    public bool IsStoryKnown(Person person) => _chronicle.Exists(e => e.Kind == ChronicleKind.StoryTold && e.PersonId == person.Id);

    /// <summary>De onde a pessoa veio, escrito no cenário; nulo antes de ela contar.</summary>
    public string? PastOf(Person person) => IsStoryKnown(person) ? _scenario?.People.FirstOrDefault(p => p.Name == person.Name)?.Story : null;

    /// <summary>O que a pessoa confessou querer ao contar a história; nulo antes disso.</summary>
    public Wish? WishOf(Person person) => IsStoryKnown(person) ? _scenario?.People.FirstOrDefault(p => p.Name == person.Name)?.Wish : null;

    public bool IsWishGranted(Person person) => _chronicle.Exists(e => e.Kind == ChronicleKind.WishGranted && e.PersonId == person.Id);

    /// <summary>Quanto do desejo já existe de verdade no acampamento.</summary>
    public (int Progress, int Target) ProgressOf(Wish wish) => wish.Kind switch
    {
        WishKind.Workbench => (_buildings.Exists(b => b is { Kind: BuildingKind.Workbench, IsComplete: true }) ? 1 : 0, 1),
        WishKind.FoodStock => (_stock[ResourceKind.Food], wish.Amount),
        _ => (_people.Count(p => p.IsAlive && HasCoat(p)), LivingCount),
    };

    private bool IsLiving(DilemmaChoice choice) => _decisions.Exists(
        d => d.Choice == choice && Time.Day - new GameTime(d.Minute).Day < Rules.FirstWeek.ProvisionsDays);

    /// <summary>A pergunta só cabe enquanto há do que falar: com o estoque quase vazio, não existe escolha.</summary>
    private bool ShouldAskAboutProvisions =>
        IsFirstWeek && Time.Day == Rules.FirstWeek.ProvisionsDay && Time.Hour >= Rules.FirstWeek.ProvisionsHour
        && _stock[ResourceKind.Food] >= 2 * ProvisionsMeal && !_decisions.Exists(d => d.Dilemma == DilemmaKind.Provisions);

    /// <summary>Comida gasta na refeição farta, a mais do que o grupo comeria.</summary>
    public int ProvisionsMeal => LivingCount * Rules.FirstWeek.MealPerPerson;

    private void ShareProvisions()
    {
        TakeFromStock(ResourceKind.Food, ProvisionsMeal, StockFlow.Shared);
        foreach (var person in _people.Where(p => p.IsAlive))
        {
            person.Needs[NeedKind.Food] = new Need(GameRules.Full, 0);
            person.Energy = GameRules.Full;
            if (person.StepTarget is null && !IsSheltered(person))
            {
                person.Refreshing = new Refreshment(NeedKind.Food, Rules.Needs[NeedKind.Food].ConsumeMinutes);
            }
        }
    }

    private void UpdateFirstWeek()
    {
        if (Mission != MissionStage.Over || FirstNight is null)
        {
            return;
        }

        if (Time.Day == Rules.FirstWeek.LastDay + 1 && Time.Hour == Rules.NightEndHour && Time.Minute == 0)
        {
            Report(new GameEvent(EventKind.FirstWeekOver, Time.TotalMinutes));
        }

        if (Time.Minute == 0)
        {
            foreach (var person in _people.Where(p => p.IsAlive && WishOf(p) is not null && !IsWishGranted(p)).ToList())
            {
                var (progress, target) = ProgressOf(WishOf(person)!);
                if (progress >= target && !IsNight)
                {
                    Report(new GameEvent(EventKind.WishGranted, Time.TotalMinutes, person.Id));
                }
            }
        }

        if (IsStoryTime && NextTeller is { } teller && IsByTheFire(teller))
        {
            // Espera por todos quase até escurecer; depois disso, conta para quem estiver ali.
            var others = _people.Where(p => p.IsAlive && !p.IsFounder && p != teller).ToList();
            var isLate = Time.Hour == Rules.NightStartHour - 1 && Time.Minute >= 45;
            if (others.Exists(IsByTheFire) && (isLate || (Time.Minute >= 20 && others.TrueForAll(IsByTheFire))))
            {
                Report(new GameEvent(EventKind.StoryTold, Time.TotalMinutes, teller.Id));
            }
        }
    }

    /// <summary>Se a pessoa está parada junto do fogo na hora das histórias.</summary>
    public bool IsByTheFire(Person person) =>
        IsStoryTime && person is { IsAlive: true, Order: null, StepTarget: null, IsTakingBreak: false } && person.Position.DistanceTo(Camp) <= 1;

    /// <summary>Guarda o que tem nas mãos e vai para junto do fogo.</summary>
    private Order? ChooseStoryPlace(Person person) =>
        person.Cargo is not null ? new Order(OrderKind.Deposit)
        : person.Position != Camp && person.Position.DistanceTo(Camp) <= 1 ? null
        : new Order(OrderKind.Move, FiresideFor(person));
}
