using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Risco no trabalho. Cortar árvore, quebrar pedra e levantar obra ficam perigosos quando duas causas ou mais se juntam.
/// Primeiro vem um susto; quem insiste se machuca; e só morre quem trabalha machucado, ou muito fraco depois do aviso.
/// </summary>
public sealed partial class Colony
{
    private const int RiskRoll = 11300;
    private const int StubbornRoll = 12100;
    private const int RiskBeat = 60;

    private static readonly Goal[] Heavy = [Goal.Wood, Goal.Stone, Goal.Works];

    private readonly List<(Person Person, Goal Goal, IReadOnlyList<RiskCause> Causes)> _accidents = [];
    private readonly List<Person> _leaving = [];
    private int? _riskDay;

    /// <summary>Se o serviço pesado já pode machucar.</summary>
    public bool IsRiskKnown => _riskDay is not null;

    /// <summary>Os serviços em que alguém pode se machucar.</summary>
    public static IReadOnlyList<Goal> HeavyGoals => Heavy;

    /// <summary>O serviço pesado que a pessoa faz agora; nulo no resto. Na bancada não há queda nem tora.</summary>
    public Goal? HeavyWorkOf(Person person) => person.Order?.Kind is OrderKind.Gather or OrderKind.Build or OrderKind.Repair
        && CraftNowOf(person) is { } goal && Heavy.Contains(goal) ? goal : null;

    /// <summary>O que torna o serviço perigoso para a pessoa neste momento.</summary>
    public IReadOnlyList<RiskCause> RiskCausesOf(Person person, Goal goal)
    {
        if (!IsRiskKnown || !Heavy.Contains(goal) || !person.IsAlive || !CanWork(person))
        {
            return [];
        }

        var isAlone = CraftNowOf(person) == goal ? TeacherOf(person) is null : !CanApprentice(person, goal);
        return
        [
            .. new (RiskCause Cause, bool Holds)[]
            {
                (RiskCause.Hurt, person.Wound is not null),
                (RiskCause.Unwell, person.Health < Rules.Risk.UnwellBelow),
                (RiskCause.Tired, person.Energy < Rules.Energy.TiredBelow),
                (RiskCause.Novice, IsLearningKnown && KnowledgeOf(person, goal) < 100 && isAlone),
                (RiskCause.WornTool, _tools.Exists(t => t.HolderId == person.Id && !t.IsOnRack && !Rules.Tools[t.Kind].IsClothing && IsWorn(t))),
                (RiskCause.Wet, IsRaining || IsSnowing),
                (RiskCause.LowSpirits, DispositionLevelOf(person) == DispositionLevel.Low),
            }.Where(c => c.Holds).Select(c => c.Cause),
        ];
    }

    /// <summary>Se as causas juntas já bastam para um acidente.</summary>
    public bool IsDangerous(Person person, Goal goal) => DangerOf(person, goal) >= Rules.Risk.DangerFrom;

    /// <summary>Se um susto recente ainda deixa a pessoa prudente.</summary>
    public bool IsWary(Person person) => person.ScaredAt is { } at && Time.TotalMinutes - at < Rules.Risk.WaryDays * GameTime.MinutesPerDay;

    /// <summary>Quem é assim não muda de serviço por causa de um susto. O ferimento, esse, qualquer um respeita.</summary>
    public bool IsStubborn(Person person) => !person.IsFounder && Roll(0, StubbornRoll + person.Id, 100) < Rules.Risk.StubbornPercent;

    /// <summary>Quanto já se recuperou, de 0 a 100; 100 para quem não se machucou.</summary>
    public int RecoveryOf(Person person) => person.Wound is { } wound ? wound.Healed * 100 / WoundRuleOf(wound).HealPoints : 100;

    /// <summary>Quem está ao lado e cuida do ferimento: alguém da casa ou de confiança.</summary>
    public Person? CarerOf(Person person) => person.Wound is null ? null
        : _people.Find(p => p != person && p is { IsAlive: true, IsVisitor: false, Wound: not { IsGrave: true } } && CanWork(p)
            && p.Position.DistanceTo(person.Position) <= Rules.Risk.CareWithin
            && BondBetween(p, person)?.Kind is var bond && bond != BondKind.Rivals
            && (bond is BondKind.Friends or BondKind.Couple || (TentOf(p) is { } home && home == TentOf(person))));

    private int DangerOf(Person person, Goal goal) => DangerOf(goal, RiskCausesOf(person, goal));

    private int DangerOf(Goal goal, IReadOnlyList<RiskCause> causes) =>
        causes.Sum(c => Rules.Risk.Weights[c]) + (causes.Count > 1 && goal == Goal.Stone ? Rules.Risk.StonePoints : 0);

    private WoundRule WoundRuleOf(Wound wound) => wound.IsGrave ? Rules.Risk.Grave : Rules.Risk.Light;

    private int WoundWorkPercent(Person person) => person.Wound is { } wound ? WoundRuleOf(wound).WorkPercent : 100;

    /// <summary>Quanto a pessoa anda em um minuto, em centésimos.</summary>
    private int PaceOf(Person person) => StepUnitsPerMinute * (person.Wound is { } wound ? WoundRuleOf(wound).PacePercent : 100) / 100;

    /// <summary>Quem se feriu de verdade fica em casa até sarar.</summary>
    private static bool NeedsBed(Person person) => person.Wound is { IsGrave: true };

    /// <summary>
    /// Por conta própria, quem levou um susto espera o perigo passar, a não ser os teimosos, e quem se machucou deixa o serviço pesado. A falta de
    /// madeira para a noite e a prioridade alta do jogador vencem esse cuidado, menos o de quem está de cama.
    /// </summary>
    public bool AvoidsDanger(Person person, Goal goal) => IsRiskKnown && Heavy.Contains(goal)
        && (NeedsBed(person) || (!IsShort(goal) && _priorities[goal] != PriorityLevel.High
            && (person.Wound is not null || (IsWary(person) && !IsStubborn(person) && IsDangerous(person, goal)))));

    /// <summary>De hora em hora de serviço pesado, vê se algo dá errado. O que acontece fica para o fim do minuto, com o serviço já contado.</summary>
    private void FaceDanger(Person person)
    {
        if (!IsRiskKnown || (Time.TotalMinutes + (person.Id * 11)) % RiskBeat != 0 || HeavyWorkOf(person) is not { } goal)
        {
            return;
        }

        // Quem está prudente percebe o perigo antes e para. Quem lidera, com uma ordem do jogador, segue.
        if (IsOnOwn(person) && AvoidsDanger(person, goal))
        {
            _leaving.Add(person);
            return;
        }

        var over = DangerOf(person, goal) - Rules.Risk.DangerFrom + 1;
        var percent = person.Wound is not null || IsWary(person) ? Rules.Risk.InsistPercentPerPoint : Rules.Risk.PercentPerPoint;
        if (over > 0 && Roll((int)(Time.TotalMinutes / RiskBeat), RiskRoll + person.Id, 100) < over * percent)
        {
            _accidents.Add((person, goal, RiskCausesOf(person, goal)));
        }
    }

    private void SufferAccident(Person person, Goal goal, IReadOnlyList<RiskCause> causes)
    {
        // Sem aviso recente, é só um susto.
        if (person.Wound is null && !IsWary(person))
        {
            Report(new GameEvent(EventKind.WorkScare, Time.TotalMinutes, person.Id, Goal: goal, Risks: causes));
        }
        else
        {
            var isGrave = person.Wound is not null || DangerOf(goal, causes) >= Rules.Risk.GraveFrom;
            var damage = (isGrave ? Rules.Risk.Grave : Rules.Risk.Light).Damage;
            if (isGrave && (NeedsBed(person) || person.Health <= damage))
            {
                person.Health = 0;
                person.FatalWork = goal;
                Die(person, null);
                return;
            }

            Hurt(person, damage);
            person.Wound = new Wound(isGrave, goal, Time.TotalMinutes);
            Report(new GameEvent(EventKind.WorkerHurt, Time.TotalMinutes, person.Id, Amount: isGrave ? 1 : 0, Goal: goal, Risks: causes));
        }

        person.ScaredAt = Time.TotalMinutes;
        Pause(person, GestureKind.Scare, person.Position);

        // Larga o serviço quem decide por si. A ordem do jogador para quem lidera continua valendo: insistir é escolha dele.
        if (IsOnOwn(person) && AvoidsDanger(person, goal))
        {
            LeaveWork(person);
        }
    }

    private static void LeaveWork(Person person)
    {
        person.SetOrder(null);
        person.Choice = null;
        person.Assignment = Assignment.None;
    }

    /// <summary>No fim do minuto, com o serviço de todos já contado.</summary>
    private void ResolveAccidents()
    {
        foreach (var (person, goal, causes) in _accidents.Where(a => a.Person.IsAlive))
        {
            SufferAccident(person, goal, causes);
        }

        _accidents.Clear();
        _leaving.Where(p => p.IsAlive).ToList().ForEach(LeaveWork);
        _leaving.Clear();
    }

    /// <summary>O dia em que o risco começa e, dali em diante, quem se recupera um pouco.</summary>
    private void UpdateRisk()
    {
        if (_riskDay is null)
        {
            if (!IsLearningKnown || Time.Day < Rules.Risk.StartDay || Time.Minute != 0 || IsNight)
            {
                return;
            }

            _riskDay = Time.Day;
            Report(new GameEvent(EventKind.RiskLearned, Time.TotalMinutes));
        }

        foreach (var person in _people)
        {
            Heal(person);
        }
    }

    private void Heal(Person person)
    {
        if (person is not { IsAlive: true, Wound: { } wound } || person.Needs.Values.Any(n => n.Value == 0))
        {
            return;
        }

        var rule = Rules.Risk;
        var healed = wound.Healed + rule.HealPerMinute + (IsSheltered(person) ? rule.RestHealPerMinute : 0) + (CarerOf(person) is null ? 0 : rule.CareHealPerMinute);
        if (healed < WoundRuleOf(wound).HealPoints)
        {
            person.Wound = wound with { Healed = healed };
            return;
        }

        person.Wound = null;
        Report(new GameEvent(EventKind.WorkerHealed, Time.TotalMinutes, person.Id, Amount: wound.IsGrave ? 1 : 0, Goal: wound.Goal));
    }
}
