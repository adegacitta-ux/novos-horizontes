using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Dilemas de quem vive junto: o roubo, a mata e o ritmo de trabalho. E as tochas contra os lobos.</summary>
public sealed partial class Colony
{
    private const int TreeLowPercent = 50;

    /// <summary>Quem pegou comida escondido, enquanto o caso espera uma decisão.</summary>
    public Person? Thief => PendingDilemma == DilemmaKind.Theft && _thiefId is { } id ? FindPerson(id) : null;

    private int? _thiefId;

    public int SharedFoodCost => LivingCount * Rules.Community.SharedFoodPerPerson;

    /// <summary>O que o grupo combinou sobre a mata, enquanto vale; nulo sem acordo.</summary>
    public DilemmaChoice? ForestPolicy => InForce(DilemmaKind.Forest, Rules.Community.ForestDays);

    /// <summary>O ritmo combinado para o outono, enquanto vale.</summary>
    public DilemmaChoice? WorkRhythm => InForce(DilemmaKind.Rhythm, Rules.Community.RhythmDays);

    /// <summary>Árvores ao alcance do acampamento com menos da metade da madeira, em porcentagem.</summary>
    public int CutForestPercent
    {
        get
        {
            var trees = _nodes.Where(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(Camp) <= Rules.Exploration.ForestWithin).ToList();
            var low = trees.Count(n => n.Amount * 100 < CapacityOf(n) * TreeLowPercent);
            return 100 * low / Math.Max(1, trees.Count);
        }
    }

    private DilemmaChoice? InForce(DilemmaKind dilemma, int days) =>
        _decisions.FindLast(d => d.Dilemma == dilemma) is { } last && Time.TotalMinutes - last.Minute < days * (long)GameTime.MinutesPerDay
            ? last.Choice
            : null;

    /// <summary>Um dilema de cada vez, com dias de folga entre eles.</summary>
    private void RaiseCommunityDilemmas()
    {
        var rule = Rules.Community;
        if (!IsTrustKnown || Time.Minute != 0 || Applicant is not null
            || Time.Day - LastDecisionDay < rule.DaysBetween)
        {
            return;
        }

        if (Season == Season.Autumn && Time.Day >= rule.FirstDay && !WasDecidedWithin(DilemmaKind.Rhythm, rule.RepeatDays / 2))
        {
            PendingDilemma = DilemmaKind.Rhythm;
        }
        else if (Time.Day >= rule.FirstDay && !WasDecidedWithin(DilemmaKind.Forest, rule.RepeatDays) && CutForestPercent >= rule.ForestCutPercent)
        {
            PendingDilemma = DilemmaKind.Forest;
        }
        else if (Time.Day >= rule.FirstDay && !WasDecidedWithin(DilemmaKind.Theft, rule.RepeatDays)
            && _stock[ResourceKind.Food] >= rule.FoodStolen * 2 && FindThief() is { } thief)
        {
            _thiefId = thief.Id;
            TakeFromStock(ResourceKind.Food, rule.FoodStolen, StockFlow.Theft);
            PendingDilemma = DilemmaKind.Theft;
            Report(new GameEvent(EventKind.FoodStolen, Time.TotalMinutes, thief.Id, Amount: rule.FoodStolen, Mood: MainWorry(thief)));
            Resent(thief, new Grievance(GrievanceKind.Theft, Time.TotalMinutes, thief.Id));
        }
        else
        {
            AskForPromise();
        }
    }

    private int LastDecisionDay => new GameTime(_decisions.Select(d => d.Minute).Concat(_promises.Select(p => p.Minute))
        .DefaultIfEmpty(0).Max()).Day;

    private bool WasDecidedWithin(DilemmaKind dilemma, int days) =>
        _decisions.Exists(d => d.Dilemma == dilemma && Time.Day - new GameTime(d.Minute).Day < days);

    /// <summary>Quem confia menos no grupo e vive mais tenso. Gente tranquila não rouba.</summary>
    private Person? FindThief() => _people
        .Where(p => HasMood(p) && !p.WantsToLeave && p.Stress - (p.Trust * 40) >= Rules.Community.ThiefFrom)
        .MaxBy(p => p.Stress - (p.Trust * 40));

    /// <summary>O efeito de cada escolha na confiança e no humor. O resto vem das políticas em vigor.</summary>
    private void ApplyCommunityChoice(DilemmaChoice choice)
    {
        var rule = Rules.Community;
        ChangeTrustOfAll(rule.TrustChange.GetValueOrDefault(choice));
        var thief = _thiefId is { } id ? FindPerson(id) : null;
        switch (choice)
        {
            case DilemmaChoice.Punish when thief is not null:
                ChangeTrust(thief, -rule.PunishedTrust);
                thief.PunishedAt = Time.TotalMinutes;
                break;
            case DilemmaChoice.Forgive when thief is not null:
                ChangeTrust(thief, rule.ForgivenTrust);
                break;
            case DilemmaChoice.OpenStore:
                TakeFromStock(ResourceKind.Food, SharedFoodCost, StockFlow.Shared);
                foreach (var person in _people.Where(p => p.IsAlive && p.Needs.ContainsKey(NeedKind.Food)))
                {
                    person.Needs[NeedKind.Food] = person.Needs[NeedKind.Food] with { Value = GameRules.Full };
                }

                break;
            case DilemmaChoice.SpareForest or DilemmaChoice.CutForest:
                // Adaptada, a promessa aceita derrubar até o limite combinado.
                if (choice == DilemmaChoice.CutForest && Vow is not { IsAdapted: true })
                {
                    BreakVow(VowKind.Forest);
                }

                // Quem tem olho para a mata sente mais a escolha.
                foreach (var person in _people.Where(p => HasMood(p) && TalentOf(p) == SkillKind.Nature))
                {
                    ChangeTrust(person, choice == DilemmaChoice.SpareForest ? rule.ForestTrust : -rule.ForestTrust);
                }

                break;
        }

        _thiefId = null;
    }

    /// <summary>Rendimento a mais ou a menos pelas políticas em vigor.</summary>
    private int PolicyPercent(NodeKind? source) =>
        (WorkRhythm == DilemmaChoice.PushHarder ? Rules.Community.PushWorkPercent : 100)
        * (source != NodeKind.Tree ? 100 : ForestPolicy switch
        {
            DilemmaChoice.SpareForest => Rules.Community.SpareWoodPercent,
            DilemmaChoice.CutForest => Rules.Community.CutWoodPercent,
            _ => 100,
        }) / 100;

    private bool IsRegrowing(NodeKind node) => node != NodeKind.Tree || ForestPolicy != DilemmaChoice.CutForest;

    /// <summary>Tochas acesas nesta noite.</summary>
    public int LitTorches => _buildings.Count(IsTorchLit);

    /// <summary>A tocha acende ao anoitecer, com uma madeira do estoque, e queima até o amanhecer.</summary>
    public bool IsTorchLit(Building building) =>
        building is { Kind: BuildingKind.Torch, IsComplete: true } && IsNight
        && building.TendedDay == (Time.Hour < Rules.NightEndHour ? Time.Day - 1 : Time.Day);

    /// <summary>Se o lugar fica na luz da fogueira ou de uma tocha, contando com a lenha da noite.</summary>
    public bool IsLitAtNight(GridPosition cell) => IsNearFire(cell)
        || _buildings.Exists(b => b is { Kind: BuildingKind.Torch, IsComplete: true } && cell.DistanceTo(b.Position) <= Rules.Torches.Radius);

    private void LightTorches()
    {
        if (Time.Minute != 0 || Time.Hour != Rules.NightStartHour)
        {
            return;
        }

        foreach (var torch in _buildings.Where(b => b is { Kind: BuildingKind.Torch, IsComplete: true }))
        {
            if (_stock[ResourceKind.Wood] <= FirewoodPerNight)
            {
                Report(new GameEvent(EventKind.TorchesOut, Time.TotalMinutes));
                return;
            }

            TakeFromStock(ResourceKind.Wood, 1, StockFlow.Torches);
            torch.TendedDay = Time.Day;
        }
    }
}
