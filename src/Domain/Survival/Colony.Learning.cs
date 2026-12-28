using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Aprender um serviço. Quem nunca o fez demora mais, gasta mais ferramenta e estraga madeira; a prática resolve, e
/// trabalhar ao lado de quem sabe resolve mais depressa. Quem já vivia aqui sabe o que praticou.
/// </summary>
public sealed partial class Colony
{
    private const int SpoilRoll = 9700;
    private const int LearningBeat = 60;

    /// <summary>Água qualquer um busca, e a caça conta com a comida.</summary>
    private static readonly Goal[] Crafts = [Goal.Food, Goal.Wood, Goal.Stone, Goal.Works, Goal.Animals, Goal.Fields];

    private int? _learningDay;

    /// <summary>Os serviços que se aprendem.</summary>
    public static IReadOnlyList<Goal> LearnableGoals => Crafts;

    /// <summary>Se saber ou não um serviço já faz diferença: uns dias depois de as casas começarem a ter ofícios.</summary>
    public bool IsLearningKnown => _learningDay is not null;

    /// <summary>De 0 a 100, quanto a pessoa já sabe do serviço.</summary>
    public int KnowledgeOf(Person person, Goal goal) => person.Crafts is not { } known || !Crafts.Contains(goal) ? 100
        : (int)Math.Min(100, known.GetValueOrDefault(goal) / (long)Rules.Learning.NoviceMinutes);

    /// <summary>Os serviços que a pessoa ainda está aprendendo, do que mais sabe ao que menos sabe; os que nunca tentou ficam de fora.</summary>
    public IReadOnlyList<Goal> LearningOf(Person person) => person.Crafts is null ? []
        : [.. Crafts.Where(g => KnowledgeOf(person, g) < 100 && person.Crafts.GetValueOrDefault(g) > 0).OrderByDescending(g => KnowledgeOf(person, g))];

    /// <summary>O serviço que a pessoa faz agora; nulo no tempo livre e no que não se aprende.</summary>
    public Goal? CraftNowOf(Person person) => person.Order?.Kind switch
    {
        OrderKind.Gather => _nodes.Find(n => n.Id == person.Order.TargetId)?.Kind switch
        {
            NodeKind.Tree or NodeKind.Wreck => Goal.Wood,
            NodeKind.Boulder => Goal.Stone,
            NodeKind.BerryBush or NodeKind.FishSpot => Goal.Food,
            _ => null,
        },
        OrderKind.Hunt => Goal.Food,
        OrderKind.Build or OrderKind.Repair or OrderKind.Craft => Goal.Works,
        OrderKind.Tend or OrderKind.Capture or OrderKind.Slaughter => Goal.Animals,
        OrderKind.Farm => Goal.Fields,
        _ => null,
    };

    /// <summary>Se a pessoa faz agora algo que ainda não sabe fazer direito.</summary>
    public bool IsNoviceNow(Person person) => person is { IsAlive: true, Crafts: not null } && CraftNowOf(person) is { } goal && KnowledgeOf(person, goal) < 100;

    /// <summary>Quem sabe o serviço, trabalha nele e está perto o bastante para mostrar como se faz.</summary>
    public Person? TeacherOf(Person person) => !IsNoviceNow(person) ? null
        : CraftNowOf(person) is { } goal ? _people.Find(p => p != person && Teaches(p, goal) && CraftNowOf(p) == goal
            && p.Position.DistanceTo(person.Position) <= Rules.Learning.TeachWithin && BondBetween(p, person)?.Kind != BondKind.Rivals) : null;

    /// <summary>Se a pessoa tem prática bastante para ensinar.</summary>
    public bool Teaches(Person person, Goal goal) => person is { IsAlive: true, IsVisitor: false } && CanWork(person)
        && KnowledgeOf(person, goal) >= 100 && MinutesOn(person, goal) >= Rules.Learning.TeachesFrom;

    private int CraftPercent(Person person, Goal goal) => !IsLearningKnown ? 100
        : Rules.Learning.NovicePercent + ((100 - Rules.Learning.NovicePercent) * KnowledgeOf(person, goal) / 100);

    /// <summary>Se a pessoa não sabe o serviço e há quem o ensine trabalhando nele agora.</summary>
    private bool CanApprentice(Person person, Goal goal) => IsLearningKnown && KnowledgeOf(person, goal) < 100
        && _people.Exists(p => p != person && p.Choice?.Goal == goal && Teaches(p, goal) && BondBetween(p, person)?.Kind != BondKind.Rivals);

    /// <summary>Um minuto de serviço: o quanto a pessoa rende nele e o que aprende.</summary>
    private int LearnByWork(Person person)
    {
        if (!IsLearningKnown || person.Crafts is not { } known || CraftNowOf(person) is not { } goal || KnowledgeOf(person, goal) >= 100)
        {
            return 100;
        }

        var percent = CraftPercent(person, goal);
        var teacher = TeacherOf(person);

        // Quem leva jeito aprende mais depressa.
        var pace = 100 + person.Aptitudes.GetValueOrDefault(SkillFor(goal));
        known[goal] = known.GetValueOrDefault(goal) + (teacher is null ? pace : pace * Rules.Learning.TaughtPercent / 100);
        if (KnowledgeOf(person, goal) >= 100)
        {
            Report(new GameEvent(EventKind.CraftLearned, Time.TotalMinutes, person.Id, OtherId: teacher?.Id, Goal: goal));
        }
        else if (goal == Goal.Works && teacher is null)
        {
            SpoilWood(person);
        }

        return percent;
    }

    /// <summary>Uma peça cortada errado vira lenha ruim. Nunca toca na madeira da noite.</summary>
    private void SpoilWood(Person person)
    {
        if ((Time.TotalMinutes + person.Id) % LearningBeat != 0 || _stock[ResourceKind.Wood] <= WoodForTonight
            || Roll((int)(Time.TotalMinutes / LearningBeat), SpoilRoll + person.Id, 100) >= Rules.Learning.SpoilPercent)
        {
            return;
        }

        TakeFromStock(ResourceKind.Wood, 1, StockFlow.Spoiled);
        person.SpoiledAt = Time.TotalMinutes;
    }

    private int WearOf(Person person) => IsLearningKnown && IsNoviceNow(person) && TeacherOf(person) is null ? Rules.Learning.ToolWear : 1;

    /// <summary>De hora em hora, quem acabou de chegar ou de crescer passa a ter o que sabe na conta.</summary>
    private void UpdateLearning()
    {
        if (!AreTradesKnown || Time.Minute != 0 || (_learningDay is null && (Time.Day < Rules.Learning.StartDay || IsNight)))
        {
            return;
        }

        foreach (var person in _people.Where(p => p is { IsAlive: true, IsVisitor: false, Crafts: null } && CanWork(p)))
        {
            person.Crafts = WhatIsKnownBy(person);
        }

        if (_learningDay is null)
        {
            _learningDay = Time.Day;
            Report(new GameEvent(EventKind.LearningStarted, Time.TotalMinutes));
        }
    }

    /// <summary>
    /// Quem lidera já passou por tudo. Os outros sabem o que fizeram: a prática antiga, de quando havia só tarefas, vale
    /// para madeira, comida e obras. Quem veio adulto de fora sabe também o que fazia antes.
    /// </summary>
    private Dictionary<Goal, int> WhatIsKnownBy(Person person)
    {
        var isFromAway = person.ParentIds.Count + person.AdopterIds.Count == 0 && Life.StageOf(AgeOf(person)) is LifeStage.Adult or LifeStage.Elder;
        var best = Enum.GetValues<SkillKind>().MaxBy(s => person.Aptitudes.GetValueOrDefault(s));
        return Crafts.ToDictionary(g => g, g =>
        {
            var isCommon = g is Goal.Wood or Goal.Food or Goal.Works;
            var minutes = Math.Max(MinutesOn(person, g), isCommon ? person.Practice.GetValueOrDefault(SkillFor(g)) : 0);
            return person.IsFounder || (isCommon && isFromAway && SkillFor(g) == best) ? Rules.Learning.NoviceMinutes * 100
                : Math.Min(Rules.Learning.NoviceMinutes, minutes) * 100;
        });
    }
}
