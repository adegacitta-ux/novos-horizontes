using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O que os moradores fazem por gosto quando não falta nada: ajeitar a barraca, ensinar, cuidar dos bichos e passear.
/// O trabalho vem sempre antes: quem está em um passatempo larga tudo quando uma meta precisa de gente.
/// </summary>
public sealed partial class Colony
{
    private const int PastimeRoll = 3100;
    private const int StrollRoll = 3300;
    private const int StrollChoices = 5;

    private static readonly PastimeKind[] Pastimes =
        [PastimeKind.Home, PastimeKind.Pave, PastimeKind.Teach, PastimeKind.Plant, PastimeKind.Animals, PastimeKind.Stroll];

    /// <summary>Se a pessoa já chegou ao lugar do passatempo.</summary>
    public bool IsEnjoyingPastime(Person person) =>
        person is { IsAlive: true, StepTarget: null, IsTakingBreak: false, Order: { Kind: OrderKind.Pastime } order }
        && (order.Pastime == PastimeKind.Home
            ? HomeOf(order) is { } home && person.Position.DistanceTo(home.Position) <= 1
            : person.Position == order.Cell);

    /// <summary>Com quem a pessoa passa o tempo, na lição ou no passeio; nulo se ela está só.</summary>
    public Person? CompanionOf(Person person) =>
        person.Order is { Kind: OrderKind.Pastime, Pastime: PastimeKind.Teach or PastimeKind.Learn or PastimeKind.Stroll, TargetId: { } id }
            ? _people.Find(p => p.Id == id) : null;

    private Building? HomeOf(Order order) => _buildings.Find(b => b.Id == order.TargetId && b is { Kind: BuildingKind.Tent, IsComplete: true });

    /// <summary>Se a pessoa está de cabeça livre, na roda ou em boa companhia.</summary>
    private bool IsUnwinding(Person person) =>
        IsAtLeisure(person) || (person.Order?.Pastime is not (null or PastimeKind.Home or PastimeKind.Pave) && IsEnjoyingPastime(person));

    /// <summary>Se dá para convidar a pessoa agora.</summary>
    private bool IsAtLoose(Person person) =>
        person is { IsAlive: true, IsFounder: false, IsVisitor: false, Order: null, StepTarget: null, Choice: null, Cargo: null, IsTakingTimeOff: false, IsTakingBreak: false }
        && CanWork(person) && !ShouldStayHome(person);

    /// <summary>
    /// Escolhe um passatempo de tempos em tempos. Cada pessoa alterna: a cada poucas rodadas ela fica na roda, e nas
    /// outras tenta primeiro algo diferente.
    /// </summary>
    private Order? ChoosePastime(Person person)
    {
        var rule = Rules.Pastimes;
        if (Time.Day < rule.StartDay || IsFeasting || !IsAtLoose(person) || (Time.TotalMinutes + (person.Id * 7)) % IdleDecisionMinutes != 0)
        {
            return null;
        }

        var turn = (int)((Time.TotalMinutes + (person.Id * 23)) / rule.TurnMinutes);
        if (DaysLeftOf(person) <= Rules.Succession.FarewellDays && OnlyKnownBy(person).Count > 0 && PlanPlaceLesson(person, isUrgent: true) is { } lastLesson)
        {
            return lastLesson;
        }

        if ((turn + person.Id) % rule.TurnsPerRest == 0)
        {
            return null;
        }

        if (PlanSupply(person) is { } supply)
        {
            return supply;
        }

        if (PlanFamilyOuting(person) is { } outing)
        {
            return outing;
        }

        if (PlanReading(person) is { } reading)
        {
            return reading;
        }

        var first = Roll(turn, PastimeRoll + person.Id, Pastimes.Length);
        for (var i = 0; i < Pastimes.Length; i++)
        {
            var order = Pastimes[(first + i) % Pastimes.Length] switch
            {
                PastimeKind.Home => PlanHomeCare(person),
                PastimeKind.Teach => Roll(turn, LessonTurnRoll + person.Id, 2) == 0 || OnlyKnownBy(person).Count > 0
                    ? PlanPlaceLesson(person) ?? PlanLesson(person) : PlanLesson(person) ?? PlanPlaceLesson(person),
                PastimeKind.Pave => PlanPaving(),
                PastimeKind.Plant => PlanPlanting(person),
                PastimeKind.Animals => PlanAnimalCare(person),
                _ => PlanStroll(person, turn),
            };
            if (order is not null)
            {
                return order;
            }
        }

        return null;
    }

    /// <summary>Primeiro a própria barraca; depois, a do fundador, se a pessoa confia nele.</summary>
    private Order? PlanHomeCare(Person person)
    {
        if (_priorities[Goal.Works] == PriorityLevel.Stopped)
        {
            return null;
        }

        var home = new[] { TentOf(person), Trusts(person) ? TentOf(Founder) : null }
            .FirstOrDefault(t => t is { IsComplete: true, Rebuild: null } && t.Comfort < Rules.Pastimes.HomeLevels && !NeedsRepair(t)
                && (HasOwnComfortWood(t) || (IsMet(Goal.Wood) && CanPayComfort(t)))
                && !_people.Exists(p => p != person && p.Order is { Pastime: PastimeKind.Home } o && o.TargetId == t.Id));
        return home is null ? null : new Order(OrderKind.Pastime, TargetId: home.Id, Pastime: PastimeKind.Home);
    }

    private bool HasOwnComfortWood(Building home) => home.Wood >= Rules.Pastimes.HomeWoodCost;

    /// <summary>
    /// Só gasta madeira do grupo que sobra, fora a que está guardada para uma obra. Com a banca aberta, enfeitar a casa
    /// é despesa de cada um; a barraca de quem lidera continua por conta do grupo, que a ajeita por confiança.
    /// </summary>
    private bool CanPayComfort(Building home) => (Market is null || home == TentOf(Founder)) && _stock[ResourceKind.Wood] >= Rules.Pastimes.HomeWoodCost + ReservedOf(ResourceKind.Wood) + Math.Max(WoodPerNight, TargetOf(Goal.Wood) / 2);

    /// <summary>Quem tem talento chama alguém que sabe menos, e os dois vão para onde o trabalho é feito.</summary>
    private Order? PlanLesson(Person teacher)
    {
        if (TalentOf(teacher) is not { } skill)
        {
            return null;
        }

        var learner = _people
            .Where(p => p != teacher && IsAtLoose(p) && CanStillLearn(p, skill)
                && SkillPercent(teacher, skill) - SkillPercent(p, skill) >= Rules.Pastimes.TeachesFrom
                && BondBetween(teacher, p)?.Kind != BondKind.Rivals)
            .MinBy(p => (SkillPercent(p, skill), p.Id));
        if (learner is null || LessonPlace(teacher, skill) is not { } place
            || FreeCellsAround(place, teacher).Take(2).ToList() is not [var first, var second])
        {
            return null;
        }

        learner.SetOrder(new Order(OrderKind.Pastime, second, teacher.Id, Pastime: PastimeKind.Learn, Skill: skill));
        return new Order(OrderKind.Pastime, first, learner.Id, Pastime: PastimeKind.Teach, Skill: skill);
    }

    private bool CanStillLearn(Person person, SkillKind skill) =>
        person.Practice.GetValueOrDefault(skill) < Rules.Settlement.MaxPracticePercent * Rules.Settlement.PracticeMinutesPerPercent;

    /// <summary>A árvore, a bancada ou o arbusto onde se mostra como fazer.</summary>
    private GridPosition? LessonPlace(Person teacher, SkillKind skill) => skill switch
    {
        SkillKind.Handcraft => HasWorkbench ? CraftPosition : null,
        SkillKind.Strength => NearestSource(NodeKind.Tree),
        _ => NearestSource(NodeKind.BerryBush),
    };

    private GridPosition? NearestSource(NodeKind kind) => _nodes
        .Where(n => n.Kind == kind && !IsEmpty(n) && IsRevealed(n.Position) && n.Position.DistanceTo(Camp) <= Rules.Pastimes.LessonWithin)
        .OrderBy(n => n.Position.DistanceTo(Camp)).ThenBy(n => n.Id)
        .FirstOrDefault(n => FreeCellsAround(n.Position, null).Skip(1).Any())?.Position;

    /// <summary>Células livres coladas ao lugar, das mais perto da pessoa às mais longe.</summary>
    private IEnumerable<GridPosition> FreeCellsAround(GridPosition place, Person? from)
    {
        var cells = Enumerable.Range(0, 9)
            .Select(i => new GridPosition(place.X + (i % 3) - 1, place.Y + (i / 3) - 1))
            .Where(c => c != place && IsOpenGround(c));
        return from is null ? cells : cells.OrderBy(c => c.DistanceTo(from.Position)).ThenBy(c => c.Y).ThenBy(c => c.X);
    }

    /// <summary>Chão livre, sem ninguém nele nem a caminho.</summary>
    private bool IsOpenGround(GridPosition cell) =>
        Pathfinder.IsWalkable(Map, cell) && IsRevealed(cell) && cell != Camp && BuildingAt(cell) is null && NodeAt(cell) is null
        && !_people.Concat(_visitors).Any(p => p.IsAlive && (p.Position == cell || p.Order?.Cell == cell));

    private Order? PlanAnimalCare(Person person)
    {
        var pen = _buildings.Find(b => SpeciesOf(b.Kind) is not null && b.IsComplete && b.CaredDay < Time.Day && AnimalsIn(b).Any()
            && IsOpenGround(GateOf(b)));
        return pen is null ? null : new Order(OrderKind.Pastime, GateOf(pen), pen.Id, Pastime: PastimeKind.Animals);
    }

    /// <summary>A trilha com movimento de rua mais perto do acampamento que ninguém está calçando; a de pouca gente fica de terra.</summary>
    private GridPosition? TrailToPave()
    {
        if (!IsSettlement || Time.Day < Rules.Pastimes.PaveDay || _priorities[Goal.Works] == PriorityLevel.Stopped)
        {
            return null;
        }

        return _ground.Values
            .Where(g => g is { IsTrail: true, IsPaved: false } && g.Wear >= Rules.Pastimes.PaveWear
                && (g.Traffic is null || g.Traffic >= Rules.Trails.StreetSteps * 10) && BuildingAt(g.Position) is null
                && !_people.Exists(p => p.Order is { Pastime: PastimeKind.Pave } o && o.Cell == g.Position))
            .OrderBy(g => g.Position.DistanceTo(Camp)).ThenBy(g => g.Position.Y).ThenBy(g => g.Position.X)
            .FirstOrDefault()?.Position;
    }

    /// <summary>Só gasta a pedra que passa da reserva das ferramentas e da obra.</summary>
    private bool CanPayPaving() => _stock[ResourceKind.Stone]
        >= Rules.Pastimes.PaveStoneCost + ReservedOf(ResourceKind.Stone) + (Rules.Settlement.ReservePerPerson[ResourceKind.Stone] * LivingCount);

    private Order? PlanPaving() => CanPayPaving() && TrailToPave() is { } cell
        ? new Order(OrderKind.Pastime, cell, Pastime: PastimeKind.Pave) : null;

    private Order? PlanPlanting(Person person)
    {
        if (!IsRegrowing(NodeKind.Tree))
        {
            return null;
        }

        var stump = _nodes
            .Where(n => n is { Kind: NodeKind.Tree, Stage: TreeStage.Stump } && n.Position.DistanceTo(Camp) <= Rules.Pastimes.PlantWithin && !IsBeingPlanted(n))
            .OrderBy(n => n.Position.DistanceTo(person.Position)).ThenBy(n => n.Id)
            .FirstOrDefault();
        return stump is not null && FreeCellsAround(stump.Position, person).Cast<GridPosition?>().FirstOrDefault() is { } beside
            ? new Order(OrderKind.Pastime, beside, stump.Id, Pastime: PastimeKind.Plant) : null;
    }

    /// <summary>Um passeio até a praia, com um amigo se houver algum livre. Ninguém sai com chuva nem perto da noite.</summary>
    private Order? PlanStroll(Person person, int turn)
    {
        var rule = Rules.Pastimes;
        if (IsRaining || person.StrolledDay == Time.Day || Time.Hour >= Rules.NightStartHour - rule.StrollHoursBeforeNight)
        {
            return null;
        }

        var shore = Map.Positions()
            .Where(c => Map.GetTerrain(c) == TerrainType.Sand && c.DistanceTo(Camp) >= rule.StrollFrom && c.DistanceTo(Camp) <= rule.StrollTo
                && IsByWater(c) && IsOpenGround(c))
            .OrderBy(c => c.DistanceTo(Camp)).ThenBy(c => c.Y).ThenBy(c => c.X)
            .ToList();
        if (shore.Count == 0)
        {
            return null;
        }

        person.StrolledDay = Time.Day;

        // Sorteia entre alguns lugares espalhados pela costa, para nem todos irem ao mesmo.
        var cell = shore[Roll(turn, StrollRoll + person.Id, StrollChoices) * shore.Count / StrollChoices];
        var friend = _people
            .Where(p => p != person && IsAtLoose(p) && p.StrolledDay < Time.Day && BondBetween(person, p)?.Kind is BondKind.Friends or BondKind.Couple)
            .OrderByDescending(p => BondBetween(person, p)!.Affinity).ThenBy(p => p.Id)
            .FirstOrDefault();
        if (friend is not null && FreeCellsAround(cell, person).Where(c => Pathfinder.CanStep(Map, cell, c)).Cast<GridPosition?>().FirstOrDefault() is { } beside)
        {
            friend.StrolledDay = Time.Day;
            friend.SetOrder(new Order(OrderKind.Pastime, beside, person.Id, Pastime: PastimeKind.Stroll));
            return new Order(OrderKind.Pastime, cell, friend.Id, Pastime: PastimeKind.Stroll);
        }

        return new Order(OrderKind.Pastime, cell, Pastime: PastimeKind.Stroll);
    }

    private bool IsByWater(GridPosition cell) => Enumerable.Range(0, 9)
        .Select(i => new GridPosition(cell.X + (i % 3) - 1, cell.Y + (i / 3) - 1))
        .Any(c => Map.Contains(c) && Map.GetTerrain(c) == TerrainType.Water);

    private bool EnjoyPastime(Person person, Order order)
    {
        if (order.Pastime == PastimeKind.Home)
        {
            return CareForHome(person, order);
        }

        var companion = CompanionOf(person);
        if (order.Cell is not { } cell || (order.Pastime is PastimeKind.Teach or PastimeKind.Learn && !IsWith(companion, person)))
        {
            return false;
        }

        var travel = TravelTo(person, cell, 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var rule = Rules.Pastimes;
        switch (order.Pastime)
        {
            case PastimeKind.Animals:
                if (_buildings.Find(b => b.Id == order.TargetId) is not { } pen)
                {
                    return false;
                }

                if (++person.GatherProgress < rule.AnimalMinutes)
                {
                    return true;
                }

                pen.CaredDay = Time.Day;
                return false;

            case PastimeKind.Read:
                return ReadNews(person);

            case PastimeKind.Pave:
                if (!CanPayPaving() || !IsTrail(cell) || IsPaved(cell))
                {
                    return false;
                }

                if (!TryWork(person, rule.PaveEffort) || (person.GatherProgress += WorkIn(person, SkillKind.Strength, 1)) < rule.PaveMinutes)
                {
                    return true;
                }

                TakeFromStock(ResourceKind.Stone, rule.PaveStoneCost, StockFlow.Paving);
                _ground[cell] = _ground[cell] with { IsPaved = true };
                TrailVersion++;
                if (_ground.Values.Count(g => g.IsPaved) == 1)
                {
                    Report(new GameEvent(EventKind.FirstPaving, Time.TotalMinutes, person.Id));
                }

                return false;

            case PastimeKind.Plant:
                if (_nodes.Find(n => n.Id == order.TargetId) is not { Stage: TreeStage.Stump } stump)
                {
                    return false;
                }

                if (!TryWork(person, rule.PlantEffort) || ++person.GatherProgress < rule.PlantMinutes)
                {
                    return true;
                }

                stump.Stage = TreeStage.Seedling;
                stump.RegrowProgress = 0;
                stump.IsPlanted = true;
                return false;

            case PastimeKind.Teach or PastimeKind.Learn:
                // A lição só anda com os dois no lugar.
                if (!IsEnjoyingPastime(companion!))
                {
                    return true;
                }

                if (order is { Pastime: PastimeKind.Learn, Place: { } at } && Places.FirstOrDefault(p => p.Position == at) is { } place)
                {
                    LearnPlace(person, place, Rules.Places.LessonPercent, companion);
                }
                else if (order is { Pastime: PastimeKind.Learn, Skill: { } skill })
                {
                    Learn(person, companion!, skill);
                }

                return ++person.GatherProgress < rule.LessonMinutes;

            default:
                return ++person.GatherProgress < rule.StrollMinutes && !IsRaining;
        }
    }

    private static bool IsWith(Person? companion, Person person) =>
        companion?.Order is { Kind: OrderKind.Pastime } order && order.TargetId == person.Id;

    private void Learn(Person learner, Person teacher, SkillKind skill)
    {
        var hadTalent = SkillPercent(learner, skill) >= TalentPercent;
        learner.Practice[skill] = learner.Practice.GetValueOrDefault(skill) + Rules.Pastimes.LessonPractice;
        if (learner.Crafts is { } known && Crafts.FirstOrDefault(g => SkillFor(g) == skill && Teaches(teacher, g) && KnowledgeOf(learner, g) < 100, Goal.Water) is var goal and not Goal.Water)
        {
            known[goal] = known.GetValueOrDefault(goal) + Rules.Learning.TaughtPercent;
            if (KnowledgeOf(learner, goal) >= 100)
            {
                Report(new GameEvent(EventKind.CraftLearned, Time.TotalMinutes, learner.Id, OtherId: teacher.Id, Goal: goal));
            }
        }

        if (!hadTalent && SkillPercent(learner, skill) >= TalentPercent)
        {
            Report(new GameEvent(EventKind.SkillLearned, Time.TotalMinutes, learner.Id, OtherId: teacher.Id, Skill: skill));
        }
    }

    private bool CareForHome(Person person, Order order)
    {
        var rule = Rules.Pastimes;
        if (HomeOf(order) is not { } home || home.Comfort >= rule.HomeLevels || !(HasOwnComfortWood(home) || CanPayComfort(home)))
        {
            return false;
        }

        if (FetchTool(person, t => t.ForBuilding) is { } isFetching)
        {
            return isFetching;
        }

        var travel = TravelTo(person, home.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var tool = HeldTool(person, t => t.ForBuilding);
        if (!TryWork(person, EffortWith(tool, rule.HomeEffort)))
        {
            return true;
        }

        // O que já foi feito fica na barraca: dá para parar e voltar outro dia.
        home.ComfortWork += WorkIn(person, SkillKind.Handcraft, 1);
        if (home.ComfortWork < rule.HomeMinutes)
        {
            return true;
        }

        home.ComfortWork = 0;
        home.Comfort++;
        if (HasOwnComfortWood(home))
        {
            home.Wood -= rule.HomeWoodCost;
        }
        else
        {
            TakeFromStock(ResourceKind.Wood, rule.HomeWoodCost, StockFlow.Homes);
        }

        Report(new GameEvent(EventKind.HomeImproved, Time.TotalMinutes, home.OwnerId, Amount: home.Comfort, OtherId: person.Id));
        return false;
    }
}
