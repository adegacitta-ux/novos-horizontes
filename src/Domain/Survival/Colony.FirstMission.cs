using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A primeira missão: o grupo desembarca com os pertences nas mãos, conhece o entorno, escolhe onde ficar, monta junto a
/// primeira barraca, acende a fogueira e passa a noite. Tudo é estado comum da partida; a missão só abre as portas em ordem.
/// </summary>
public sealed partial class Colony
{
    private readonly SortedSet<Sight> _sights = [];

    public MissionStage Mission { get; private set; }

    /// <summary>O que o fundador já reconheceu na ilha.</summary>
    public IReadOnlyCollection<Sight> Sights => _sights;

    /// <summary>Se a fogueira já foi montada; apagá-la por falta de lenha não a desmonta.</summary>
    public bool IsFireBuilt { get; private set; } = true;

    /// <summary>Se a madeira da fogueira já saiu do estoque.</summary>
    public bool IsFireLaid => IsFireBuilt || _hasFireWood;

    /// <summary>Trabalho já feito na fogueira.</summary>
    public int FireWork { get; private set; }

    /// <summary>Como foi a primeira noite; nulo antes da manhã do segundo dia.</summary>
    public FirstNight? FirstNight { get; private set; }

    /// <summary>Quantos ainda levam nas mãos o que veio no barco.</summary>
    public int StillUnloading => _people.Count(p => p.IsAlive && p.Cargo is { Use: CargoUse.Belongings });

    private bool _hasFireWood;

    /// <summary>A barraca de quem lidera, feita por todos: na primeira missão ela vem antes das outras.</summary>
    private bool IsFirstTentPending => Mission == MissionStage.Camping && OwnTentOf(Founder) is not { IsComplete: true };

    private void BeginMission(Scenario scenario)
    {
        Mission = MissionStage.Landing;
        IsFireBuilt = false;
        Camp = scenario.Arrival.Shore;
        var beach = Map.Positions()
            .Where(p => p != Camp && Pathfinder.IsWalkable(Map, p) && NodeAt(p) is null)
            .OrderBy(p => p.DistanceTo(Camp)).ThenBy(p => Math.Abs(p.X - Camp.X) + Math.Abs(p.Y - Camp.Y))
            .ToList();

        // Água e comida repartidas nas mãos: um barril ou um cesto para cada um.
        for (var i = 0; i < _people.Count; i++)
        {
            _people[i].Position = beach[i];
        }

        foreach (var (resource, first) in new[] { (ResourceKind.Food, 0), (ResourceKind.Water, 1) })
        {
            var carriers = _people.Where((_, i) => i % 2 == first).ToList();
            if (carriers.Count == 0)
            {
                continue;
            }

            for (var i = 0; i < carriers.Count; i++)
            {
                var share = (_stock[resource] / carriers.Count) + (i < _stock[resource] % carriers.Count ? 1 : 0);
                carriers[i].Cargo = share > 0 ? new Cargo(resource, share, Use: CargoUse.Belongings) : null;
            }

            _stock[resource] = 0;
        }

        CoverIsland();
    }

    /// <summary>Distância a pé, em passos, do que já se viu e um acampamento precisa ou deve evitar.</summary>
    public CampSurvey SurveyFrom(GridPosition cell)
    {
        return new CampSurvey(
            Steps(_nodes.Where(n => n.Kind == NodeKind.FreshWater && IsRevealed(n.Position)).Select(n => n.Position)),
            Steps(_nodes.Where(n => n.Kind == NodeKind.Tree && IsRevealed(n.Position)).Select(n => n.Position)),
            Steps(_nodes.Where(n => n.Kind == NodeKind.BerryBush && IsRevealed(n.Position)).Select(n => n.Position)),
            Steps(_animals.Where(a => a.Kind == AnimalKind.Boar && IsRevealed(a.Home)).Select(a => a.Home)));

        int? Steps(IEnumerable<GridPosition> places)
        {
            var near = places.OrderBy(p => p.DistanceTo(cell)).Take(6).ToHashSet();
            return near.Count == 0 ? null : Pathfinder.Find(Map, cell, c => near.Any(p => p.DistanceTo(c) <= 1))?.Count;
        }
    }

    public CommandResult CanCamp(GridPosition cell) => CanCamp(cell, isByDefault: false);

    private CommandResult CanCamp(GridPosition cell, bool isByDefault)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (Mission != MissionStage.Landing)
        {
            return CommandResult.AlreadyBuilt;
        }

        if (!isByDefault && !IsRevealed(cell))
        {
            return CommandResult.NotExplored;
        }

        var isDry = Map.Contains(cell) && Map.GetTerrain(cell) is TerrainType.Grass or TerrainType.Sand;
        if (!isDry || NodeAt(cell) is not null || Pathfinder.Find(Map, Camp, p => p == cell) is null)
        {
            return CommandResult.InvalidPlace;
        }

        var rule = Rules.FirstMission;
        return Map.Positions().Count(p => p.DistanceTo(cell) <= rule.CampReach && Map.GetTerrain(p) is TerrainType.Grass or TerrainType.Sand && NodeAt(p) is null)
            < rule.CampRoom ? CommandResult.NeedsCampRoom : CommandResult.Ok;
    }

    /// <summary>Marca o acampamento; todos seguem para lá com o que trazem do barco.</summary>
    public CommandResult ChooseCamp(GridPosition cell) => ChooseCamp(cell, isByDefault: false);

    private CommandResult ChooseCamp(GridPosition cell, bool isByDefault)
    {
        var result = CanCamp(cell, isByDefault);
        if (result == CommandResult.Ok)
        {
            Camp = cell;
            Mission = MissionStage.Camping;
            Beginnings = Beginnings with { CampAt = Time.TotalMinutes, WasChosen = !isByDefault };
            foreach (var person in _people.Where(p => p.IsAlive))
            {
                person.SetOrder(new Order(OrderKind.Deposit));
            }

            Report(new GameEvent(EventKind.CampChosen, Time.TotalMinutes));
        }

        return result;
    }

    /// <summary>Se dá para montar a fogueira agora.</summary>
    public CommandResult CanLightFire() =>
        IsOver ? CommandResult.GameOver
        : IsFireBuilt ? CommandResult.AlreadyBuilt
        : Mission == MissionStage.Landing ? CommandResult.ChooseCampFirst
        : IsFireLaid || _stock[ResourceKind.Wood] >= Rules.FirstMission.FireWood ? CommandResult.Ok : CommandResult.NotEnoughWood;

    public CommandResult LightFireWithFounder() => CanLightFire() is not CommandResult.Ok and var problem
        ? problem : GiveFounderOrder(new Order(OrderKind.LightFire), Camp, p => p.DistanceTo(Camp) <= 1);

    private void UpdateMission()
    {
        if (Mission is MissionStage.None or MissionStage.Over)
        {
            return;
        }

        if (Mission == MissionStage.Landing)
        {
            LookAround();
            if (Time.Hour >= Rules.FirstMission.SettleHour || Time.Day > 1)
            {
                SettleAnywhere();
            }
        }

        if (Time is { Day: 2, Hour: var hour, Minute: 0 } && hour == Rules.NightEndHour - 1)
        {
            // Quem dorme sob um teto a esta hora passou a noite nele.
            var living = _people.Where(p => p.IsAlive).ToList();
            FirstNight = new FirstNight(
                [.. living.Where(IsSheltered).Select(p => p.Id)], [.. living.Where(p => !IsSheltered(p)).Select(p => p.Id)],
                IsFireLit, _stock[ResourceKind.Water], _stock[ResourceKind.Food]);
        }
        else if (Time.Day >= 2 && !IsNight)
        {
            Mission = MissionStage.Over;
            Report(new GameEvent(EventKind.FirstNightOver, Time.TotalMinutes, Amount: FirstNight?.Sheltered.Count ?? 0));
        }
    }

    private void LookAround()
    {
        var eye = Founder.Position;
        var range = Rules.FirstMission.SightRange;
        See(Sight.Water, _nodes.Exists(n => n.Kind == NodeKind.FreshWater && n.Position.DistanceTo(eye) <= range && IsRevealed(n.Position)));
        See(Sight.Trees, _nodes.Exists(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(eye) <= range && IsRevealed(n.Position)));
        See(Sight.Food, _nodes.Exists(n => n.Kind == NodeKind.BerryBush && n.Position.DistanceTo(eye) <= range && IsRevealed(n.Position)));
        See(Sight.Danger, _animals.Exists(a => a.Kind == AnimalKind.Boar && a.Position.DistanceTo(eye) <= range && IsRevealed(a.Position)));

        void See(Sight sight, bool isNear)
        {
            if (isNear && _sights.Add(sight))
            {
                Report(new GameEvent(EventKind.SightFound, Time.TotalMinutes, Founder.Id, Sight: sight));
            }
        }
    }

    /// <summary>A tarde avança sem escolha: o grupo anda até achar um bom lugar e se instala, mesmo que ninguém o tivesse visto.</summary>
    private void SettleAnywhere()
    {
        var cell = _scenario is { } scenario && CanCamp(scenario.Camp, isByDefault: true) == CommandResult.Ok
            ? scenario.Camp
            : Map.Positions().Where(p => CanCamp(p) == CommandResult.Ok).OrderBy(p => p.DistanceTo(Camp)).Cast<GridPosition?>().FirstOrDefault();
        if (cell is { } place)
        {
            ChooseCamp(place, isByDefault: true);
        }
    }

    /// <summary>
    /// Antes de a primeira barraca ficar pronta, quem está livre junta a madeira do grupo e ergue a barraca. Nulo quando
    /// não há o que fazer até o jogador marcar o lugar.
    /// </summary>
    private Order? ChooseFirstTentWork(Person person)
    {
        if (OwnTentOf(Founder) is { } site)
        {
            return new Order(OrderKind.Build, TargetId: site.Id);
        }

        var needed = Rules.Buildings[BuildingKind.Tent].WoodCost + Rules.FirstMission.FireWood;
        return _stock[ResourceKind.Wood] < needed ? ChooseGathering(person, NodeKind.Tree)
            : person.Cargo is not null ? new Order(OrderKind.Deposit) : null;
    }

    /// <summary>A fogueira espera a barraca, menos perto da noite.</summary>
    private Order? ChooseFireWork(Person person)
    {
        if (IsFireBuilt || Mission == MissionStage.Landing || _people.Exists(p => p != person && p.Order?.Kind == OrderKind.LightFire))
        {
            return null;
        }

        // Por iniciativa própria, só acende com a lenha da noite inteira já juntada; acender antes é escolha do jogador.
        // E só um junta essa lenha: os outros seguem para a própria barraca, senão a primeira noite fica sem teto.
        if (_stock[ResourceKind.Wood] >= Math.Max(Rules.FirstMission.FireWood, FirewoodPerNight))
        {
            return new Order(OrderKind.LightFire);
        }

        return TentOf(Founder) is { IsComplete: true }
            && _people.Exists(p => p != person && p.Order?.Kind == OrderKind.Gather)
            ? null
            : ChooseGathering(person, NodeKind.Tree);
    }

    private bool LightFire(Person person)
    {
        if (CanLightFire() != CommandResult.Ok)
        {
            return false;
        }

        if (person.Cargo is not null)
        {
            var delivery = Deposit(person);
            return delivery == Travel.OnTheWay || (delivery == Travel.Arrived && person.Cargo is null);
        }

        var travel = TravelTo(person, Camp, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (!_hasFireWood)
        {
            TakeFromStock(ResourceKind.Wood, Rules.FirstMission.FireWood, StockFlow.Campfire);
            _hasFireWood = true;
        }

        if (++FireWork < Rules.FirstMission.FireMinutes)
        {
            return true;
        }

        IsFireBuilt = true;
        // A madeira posta para acender já é parte da lenha da noite; o resto vai para a fogueira fora do estoque,
        // onde ninguém o gasta em outra coisa antes do anoitecer.
        var tonight = Math.Min(_stock[ResourceKind.Wood], Math.Max(0, FirewoodPerNight - Rules.FirstMission.FireWood));
        TakeFromStock(ResourceKind.Wood, tonight, StockFlow.Campfire);
        FireFuel = (Rules.FirstMission.FireWood + tonight) * MinutesPerWoodIn(Season);
        Beginnings = Beginnings with { FireAt = Time.TotalMinutes, FireById = person.Id };
        Report(new GameEvent(EventKind.FireLit, Time.TotalMinutes, person.Id));
        return false;
    }
}
