using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Os ofícios: quando algo falta muitas vezes, uma casa resolve se dedicar a isso por conta própria. Quem tem ofício
/// cuida dele antes do resto, melhora com o tempo e o passa aos filhos. É daqui que nascem, depois, os negócios.
/// </summary>
public sealed partial class Colony
{
    private readonly Dictionary<Goal, int> _tradeNeed = [];
    private int _lastTradeDay;

    /// <summary>Se as casas já podem se dedicar a um ofício.</summary>
    public bool AreTradesKnown => IsSettlement && IsMoodKnown && Time.Day >= Rules.Trades.StartDay;

    /// <summary>Quem vive de cada coisa, de quem está há mais tempo ao mais novo.</summary>
    public IReadOnlyList<Person> TradersOf(Goal goal) =>
        [.. _people.Where(p => p.IsAlive && p.Trade?.Goal == goal).OrderBy(p => p.Trade!.SinceDay).ThenBy(p => p.Id)];

    /// <summary>Minutos que a pessoa já trabalhou para a meta.</summary>
    public int MinutesOn(Person person, Goal goal) => person.GoalMinutes.GetValueOrDefault(goal);

    public TradeLevel TradeLevelOf(Person person) => LevelFor(person.Trade is { } trade ? MinutesOn(person, trade.Goal) : 0);

    /// <summary>De 0 a 100, quanto a falta de algo já pede uma casa dedicada; zero se já há gente bastante nisso.</summary>
    public int TradeNeedPercent(Goal goal) => !HasRoomInTrade(goal) ? 0 : Math.Min(100, 100 * _tradeNeed.GetValueOrDefault(goal) / Rules.Trades.NeedFrom);

    private bool HasRoomInTrade(Goal goal) => TradersOf(goal).Count * Rules.Trades.PeoplePerTrade < LivingCount;

    private TradeLevel LevelFor(int minutes) =>
        minutes >= Rules.Trades.MasterFrom ? TradeLevel.Master
        : minutes >= Rules.Trades.SkilledFrom ? TradeLevel.Skilled
        : TradeLevel.Beginner;

    /// <summary>Conta um minuto de trabalho e devolve quanto o ofício ajuda nele.</summary>
    private int PracticeTrade(Person person)
    {
        // O que se busca para vender também é prática do ofício.
        var own = person.Order is { ForSale: true, Good: { } good } ? (Goal?)(good == ResourceKind.Food ? Goal.Food : Goal.Wood) : null;
        if ((own ?? person.Choice?.Goal) is not { } goal || person.Order is { Kind: OrderKind.Pastime } or { ForHome: true })
        {
            return 100;
        }

        var before = LevelFor(MinutesOn(person, goal));
        person.GoalMinutes[goal] = MinutesOn(person, goal) + 1;
        if (person.Trade?.Goal != goal)
        {
            return 100;
        }

        person.TradeMinutesToday++;
        var level = TradeLevelOf(person);
        if (level != before)
        {
            Report(new GameEvent(EventKind.TradeImproved, Time.TotalMinutes, person.Id, Goal: goal, Amount: (int)level));
        }

        return Rules.Trades.WorkPercent[level];
    }

    private void UpdateTrades()
    {
        if (!AreTradesKnown || Time.Minute != 0)
        {
            return;
        }

        if (!IsNight)
        {
            foreach (var goal in Enum.GetValues<Goal>().Where(g => IsTrade(g) && UrgencyOf(g, isOnIt: false) > 0))
            {
                _tradeNeed[goal] = _tradeNeed.GetValueOrDefault(goal) + (_priorities[goal] == PriorityLevel.High ? Rules.Trades.HighPriorityPercent : 100) / 100;
            }
        }

        if (Time.Hour != Rules.Trades.Hour)
        {
            return;
        }

        foreach (var person in _people.Where(p => p.IsAlive && p.Trade is not null).ToList())
        {
            ReviewTrade(person);
        }

        foreach (var youth in _people.Where(p => p is { IsAlive: true, IsFounder: false, Trade: null }
            && AgeOf(p) == Rules.Succession.YouthFrom).ToList())
        {
            LearnFromParents(youth);
        }

        if (Time.Day - _lastTradeDay >= Rules.Trades.DaysBetween)
        {
            StartTrade();
        }

        foreach (var goal in _tradeNeed.Keys.ToList())
        {
            _tradeNeed[goal] = _tradeNeed[goal] * Rules.Trades.NeedKeptPercent / 100;
        }
    }

    /// <summary>As roupas saem da caça de quem cuida da comida; não viram ofício sozinhas.</summary>
    private static bool IsTrade(Goal goal) => goal is not (Goal.Hides or Goal.Fields or Goal.Cleaning);

    /// <summary>Um ofício que ficou dias sem serviço acaba, e a pessoa volta a fazer de tudo.</summary>
    private void ReviewTrade(Person person)
    {
        var trade = person.Trade!;
        var idle = person.TradeMinutesToday < Rules.Trades.IdleBelow ? trade.IdleDays + 1 : 0;
        person.TradeMinutesToday = 0;
        person.Trade = trade with { IdleDays = idle };
        if (idle >= Rules.Trades.IdleDays)
        {
            person.Trade = null;
            Report(new GameEvent(EventKind.TradeLeft, Time.TotalMinutes, person.Id, Goal: trade.Goal));
        }
    }

    /// <summary>Quem cresceu vendo o ofício em casa e leva jeito para ele começa ajudando os pais.</summary>
    private void LearnFromParents(Person youth)
    {
        var teacher = GuardiansOf(youth).FirstOrDefault(p => p is { IsAlive: true, Trade: not null } && _people.Contains(p)
            && SkillPercent(youth, SkillFor(p.Trade.Goal)) >= 100);
        if (teacher is not null)
        {
            youth.Trade = new Trade(teacher.Trade!.Goal, Time.Day);
            Report(new GameEvent(EventKind.TradeLearned, Time.TotalMinutes, youth.Id, OtherId: teacher.Id, Goal: youth.Trade.Goal));
        }
    }

    /// <summary>Procura, da maior falta à menor, uma casa que queira se dedicar a ela.</summary>
    private void StartTrade()
    {
        var workers = _people.Count(p => p is { IsAlive: true, IsFounder: false } && CanWork(p));
        if ((_people.Count(p => p.IsAlive && p.Trade is not null) + 1) * 100 > workers * Rules.Trades.MaxPeoplePercent)
        {
            return;
        }

        var needs = _tradeNeed
            .Where(n => n.Value >= Rules.Trades.NeedFrom && _priorities[n.Key] != PriorityLevel.Stopped
                && HasRoomInTrade(n.Key))
            .OrderByDescending(n => n.Value).ThenBy(n => n.Key);
        foreach (var (goal, _) in needs)
        {
            var person = _people
                .Where(p => p.Trade is null && !p.WantsToLeave && HasMood(p) && MoodOf(p) != MoodLevel.Stressed && StageOf(p) == LifeStage.Adult
                    && OwnTentOf(p) is { IsComplete: true } && MinutesOn(p, goal) >= Rules.Trades.PracticeFrom)
                .MaxBy(p => ((long)MinutesOn(p, goal) * SkillPercent(p, SkillFor(goal)), -p.Id));
            if (person is null)
            {
                continue;
            }

            person.Trade = new Trade(goal, Time.Day);

            // O par entra junto: é a casa que se dedica, não só uma pessoa.
            var partner = PartnerOf(person) is { IsFounder: false, IsVisitor: false, Trade: null } other && IsAdult(other) ? other : null;
            if (partner is not null)
            {
                partner.Trade = new Trade(goal, Time.Day);
            }

            _tradeNeed[goal] = 0;
            _lastTradeDay = Time.Day;
            Report(new GameEvent(EventKind.TradeStarted, Time.TotalMinutes, person.Id, OtherId: partner?.Id, Goal: goal));
            return;
        }
    }

    private static SkillKind SkillFor(Goal goal) => SkillOf(WaysTo(goal)[0]);

    /// <summary>Quanto o ofício pesa na escolha: o próprio vem antes, e o que tem dono fica para ele, se não for urgente.</summary>
    private int TradePercent(Person person, Goal goal) =>
        person.Trade?.Goal == goal ? Rules.Trades.OwnWorkPercent
        : !IsShort(goal) && _people.Exists(p => p != person && p.IsAlive && p.Trade?.Goal == goal && !p.IsTakingTimeOff) ? Rules.Trades.OthersWorkPercent
        : 100;
}
