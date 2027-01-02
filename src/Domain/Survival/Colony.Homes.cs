using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A moradia que cresce: a barraca bem cuidada vira cabana e, com pedra, casa; quem se casa ergue logo a casa dos dois.
/// A obra é no mesmo lugar, e quem mora ali continua dormindo na barraca até ela ficar pronta.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Hora em que os moradores resolvem começar uma obra em casa.</summary>
    private const int HomePlanHour = 8;

    /// <summary>Custo, trabalho e esforço da obra: a de sempre ou, na moradia que cresce, a da etapa que vem.</summary>
    public BuildingRule WorkRuleOf(Building building) =>
        building.Rebuild is { } next ? Rules.Homes.RuleFor(next, building.Stage) : Rules.Buildings[building.Kind];

    /// <summary>A próxima etapa de uma moradia; nula para a casa pronta e para o que não é moradia.</summary>
    public static HomeStage? NextStageOf(Building home) =>
        home.Kind == BuildingKind.Tent && home.Stage < HomeStage.House ? home.Stage + 1 : null;

    /// <summary>Se quem lidera pode mandar começar a próxima etapa desta moradia e, se não, por quê.</summary>
    public CommandResult CanRaiseHome(int buildingId)
    {
        if (_buildings.Find(b => b.Id == buildingId) is not { IsComplete: true, Rebuild: null } home || NextStageOf(home) is not { } next)
        {
            return CommandResult.InvalidTarget;
        }

        if (home.Comfort < Rules.Pastimes.HomeLevels || NeedsRepair(home))
        {
            return CommandResult.NeedsCare;
        }

        var rule = Rules.Homes.RuleFor(next, home.Stage);
        return CheckMaterials(rule.WoodCost, rule.StoneCost, 0);
    }

    public CommandResult RaiseHome(int buildingId)
    {
        var result = CanRaiseHome(buildingId);
        if (result == CommandResult.Ok)
        {
            var home = _buildings.Find(b => b.Id == buildingId)!;
            StartRaising(home, NextStageOf(home)!.Value);
        }

        return result;
    }

    /// <summary>O casal que ainda dorme em duas barracas, ou em uma que não é dos dois.</summary>
    private IEnumerable<(Person One, Person Other)> CouplesWithoutHome() => _bonds
        .Where(b => b.Kind == BondKind.Couple && !_weddings.Exists(w => w.Has(b.FirstId) && w.Has(b.SecondId)))
        .Select(b => (One: _people.Find(p => p.Id == b.FirstId && p.IsAlive), Other: _people.Find(p => p.Id == b.SecondId && p.IsAlive)))
        .Where(c => c is { One: not null, Other: not null } && !SharesHome(c.One!, c.Other!))
        .Select(c => (c.One!, c.Other!));

    private bool SharesHome(Person one, Person other) => OwnTentOf(one) is { } home && home.Shelters(one.Id) && home.Shelters(other.Id);

    /// <summary>A barraca que dá lugar à casa dos dois: a mais adiantada, já contando a obra que começou; empatadas, a que está de pé há mais tempo.</summary>
    private Building? HomeForBoth(Person one, Person other) => new[] { OwnTentOf(one), OwnTentOf(other) }
        .OfType<Building>()
        .Where(b => b.IsComplete)
        .OrderByDescending(b => b.Rebuild ?? b.Stage).ThenByDescending(b => b.Stage).ThenByDescending(b => b.Comfort).ThenBy(b => b.Id)
        .FirstOrDefault();

    private void UpdateHomes()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        foreach (var home in _buildings.Where(b => b.PartnerId is not null))
        {
            // Quem fica viúvo continua na casa.
            if (!LivesHere(home.PartnerId))
            {
                home.PartnerId = null;
            }
            else if (!LivesHere(home.OwnerId))
            {
                (home.OwnerId, home.PartnerId) = (home.PartnerId, null);
            }
        }

        if (Time.Hour != HomePlanHour || !IsSettlement)
        {
            return;
        }

        // Quem se casa com alguém que já tem uma casa pronta só leva as coisas.
        foreach (var (one, other) in CouplesWithoutHome().ToList())
        {
            if (HomeForBoth(one, other) is { Stage: HomeStage.House, Rebuild: null } ready)
            {
                MoveInTogether(ready, one, other);
                Report(new GameEvent(EventKind.HomeShared, Time.TotalMinutes, ready.OwnerId, OtherId: ready.PartnerId, BuildingId: ready.Id));
            }
        }

        if (_priorities[Goal.Works] == PriorityLevel.Stopped || Season == Season.Winter || _buildings.Exists(b => b.Rebuild is not null || !b.IsComplete))
        {
            return;
        }

        foreach (var (one, other) in CouplesWithoutHome())
        {
            if (HomeForBoth(one, other) is { } site && CanSpare(Rules.Homes.RuleFor(HomeStage.House, site.Stage)))
            {
                StartRaising(site, HomeStage.House);
                return;
            }
        }

        // Um casal à espera de material vem antes de quem só quer melhorar a barraca.
        if (CouplesWithoutHome().Any(c => HomeForBoth(c.One, c.Other) is not null))
        {
            return;
        }

        if (_records.SelectMany(r => r.Steps ?? []).Any(s => Time.TotalMinutes - s.Minute < Rules.Homes.DaysBetween * GameTime.MinutesPerDay))
        {
            return;
        }

        var next = _buildings
            .Where(b => NextStageOf(b) is { } stage && b.Comfort >= Rules.Pastimes.HomeLevels && !NeedsRepair(b)
                && !b.Shelters(Founder.Id) && LivesHere(b.OwnerId) && CanSpare(Rules.Homes.RuleFor(stage, b.Stage)))
            .OrderBy(b => b.Stage).ThenByDescending(b => _people.Count(p => p.IsAlive && TentOf(p) == b)).ThenBy(b => b.Id)
            .FirstOrDefault();
        if (next is not null)
        {
            StartRaising(next, NextStageOf(next)!.Value);
        }
    }

    private bool LivesHere(int? personId) => _people.Exists(p => p.Id == personId && p.IsAlive);

    /// <summary>Só o que sobra, fora a lenha e o que já está guardado para outra obra.</summary>
    private bool CanSpare(BuildingRule rule) =>
        _stock[ResourceKind.Wood] >= rule.WoodCost + ReservedOf(ResourceKind.Wood) + Math.Max(WoodPerNight, TargetOf(Goal.Wood) / 3)
        && _stock[ResourceKind.Stone] >= rule.StoneCost + ReservedOf(ResourceKind.Stone);

    private void StartRaising(Building home, HomeStage stage)
    {
        var rule = Rules.Homes.RuleFor(stage, home.Stage);
        TakeFromStock(ResourceKind.Wood, rule.WoodCost, StockFlow.Construction);
        TakeFromStock(ResourceKind.Stone, rule.StoneCost, StockFlow.Construction);
        (home.Rebuild, home.WorkDone, home.WoodToCarry, home.StoneToCarry) = (stage, 0, rule.WoodCost, rule.StoneCost);
        home.Builders.Clear();
        var (owner, partner) = PeopleOf(home);
        Report(new GameEvent(EventKind.HomeStarted, Time.TotalMinutes, owner, OtherId: partner, Stage: stage, BuildingId: home.Id));
    }

    /// <summary>De quem é a obra. O casal conta desde já, mesmo com cada um ainda na sua barraca.</summary>
    private (int? Owner, int? Partner) PeopleOf(Building home) =>
        (home.OwnerId, home.PartnerId ?? (FindPerson(home.OwnerId ?? 0) is { } owner && home.Rebuild == HomeStage.House && PartnerOf(owner) is { } partner
            && HomeForBoth(owner, partner) == home ? partner.Id : null));

    private void FinishRaising(Building home)
    {
        var (owner, partner) = PeopleOf(home);
        var stage = home.Rebuild!.Value;
        (home.Stage, home.Rebuild, home.WorkDone, home.Condition) = (stage, null, Rules.Buildings[home.Kind].WorkMinutes, 100);
        RecordRaised(home);
        if (partner is not null && home.PartnerId is null && FindPerson(owner ?? 0) is { } one && FindPerson(partner.Value) is { } other)
        {
            MoveInTogether(home, one, other);
        }

        Report(new GameEvent(EventKind.HomeRaised, Time.TotalMinutes, owner, OtherId: partner, Stage: stage, BuildingId: home.Id));
        home.Builders.Clear();
    }

    /// <summary>Os dois passam a morar juntos, e a outra barraca é desmontada: o tapete, o varal e a madeira dela vêm junto.</summary>
    private void MoveInTogether(Building home, Person one, Person other)
    {
        foreach (var left in new[] { OwnTentOf(one), OwnTentOf(other) }.OfType<Building>().Where(b => b != home).Distinct().ToList())
        {
            home.Comfort = Math.Max(home.Comfort, left.Comfort);
            home.Wood += left.Wood;
            left.Wood = 0;
            if (left is { Stage: HomeStage.Tent } or { IsUnderWork: true })
            {
                TakeDown(left);
            }
            else
            {
                // Cabana e casa não se desmontam à toa: ficam vazias, para quem chegar ou crescer.
                (left.OwnerId, left.PartnerId) = (null, null);
            }
        }

        home.PartnerId = home.OwnerId == one.Id ? other.Id : one.Id;
    }
}
