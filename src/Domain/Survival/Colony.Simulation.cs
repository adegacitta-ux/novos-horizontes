using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public sealed partial class Colony
{
    /// <summary>Direção mantida pelo jogador. É entrada, não estado: não vai para o save.</summary>
    private GridPosition _heading;

    private enum Travel
    {
        Arrived,
        OnTheWay,
        Blocked,
    }

    /// <summary>Avança um minuto de jogo.</summary>
    public void Tick()
    {
        if (!Founder.IsAlive || PendingSuccession is not null)
        {
            return;
        }

        Time = Time.Next();
        UpdateFamilies();
        ReportChallenges();
        UpdateMission();
        UpdateFirstWeek();
        WakeFounder();
        UpdateEvening();
        UpdateHeadStart();
        AnnounceCrafting();
        UpdateWeather();
        ReturnTools();
        RegrowNodes();
        UpdateForest();
        WatchPlaces();
        NameStreet();
        UpdateAnimals();
        RaiseDilemmas();
        UpdateSettlement();
        UpdateUpkeep();
        UpdateHearths();
        UpdateClothes();
        UpdateWeddings();
        UpdateHomes();
        UpdateLivestock();
        UpdateFields();
        UpdateMood();
        UpdateDisposition();
        UpdateTrades();
        UpdateLearning();
        UpdateRisk();
        UpdateMarket();
        UpdateBusinesses();
        UpdateBank();
        UpdateNewspaper();
        UpdateProposals();
        UpdateDiscoveries();
        UpdateVow();
        UpdateTale();
        UpdateColdNight();
        UpdateLedger();
        UpdatePromises();
        UpdateMilestones();
        UpdateRemembrance();
        RegrowGround();
        UpdateVisits();
        UpdateGreeting();
        foreach (var person in _people)
        {
            if (person.IsAlive)
            {
                UpdateNeeds(person);
                UpdateHealth(person);
                UpdateEnergy(person);
            }

            if (person.IsAlive)
            {
                Act(person);
            }
        }

        ResolveAccidents();
        ReconcileWorkCoverages();

        LookFromEveryone();

        // Por último, para que um save feito agora chegue à mesma lista de candidatos.
        PlanSuccession();
    }

    /// <summary>Minutos para andar entre células vizinhas, fora das trilhas.</summary>
    private int StepMinutes(GridPosition from, GridPosition to) =>
        Math.Max(1, Pathfinder.StepCost(from, to) * Rules.MinutesPerStraightStep / 2);

    private HeadStart _headStart;

    /// <summary>
    /// Com o estoque cheio, esperar pelo próximo desafio é tempo perdido: a água cheia traz o assunto da comida, e os
    /// dois cheios mostram para que serve um armazém.
    /// </summary>
    private void UpdateHeadStart()
    {
        if (Mission == MissionStage.Landing || IsFirstTentPending)
        {
            return;
        }

        if (_headStart == HeadStart.None && !IsNeedKnown(NeedKind.Food) && _stock[ResourceKind.Water] >= StorageCapacity)
        {
            _headStart = HeadStart.Food;
            Report(new GameEvent(EventKind.ChallengeAnnounced, Time.TotalMinutes, Need: NeedKind.Food));
        }
        else if (_headStart != HeadStart.Storehouse && Time.Day == 1 && IsNeedKnown(NeedKind.Food)
            && _stock[ResourceKind.Water] >= StorageCapacity && _stock[ResourceKind.Food] >= StorageCapacity)
        {
            _headStart = HeadStart.Storehouse;
        }
    }

    private void ReportChallenges()
    {
        foreach (var need in Enum.GetValues<NeedKind>().Where(n => Rules.Needs[n].StartDay > 1))
        {
            if (Time.TotalMinutes == NoticeMinute(need) && !(need == NeedKind.Food && _headStart != HeadStart.None))
            {
                Report(new GameEvent(EventKind.ChallengeAnnounced, Time.TotalMinutes, Need: need));
            }
            else if (Time.TotalMinutes == StartMinute(need))
            {
                Report(new GameEvent(EventKind.ChallengeStarted, Time.TotalMinutes, Need: need));
            }
        }
    }

    private void RegrowNodes()
    {
        var percent = Time.TotalMinutes % 100;
        foreach (var node in _nodes)
        {
            if (node.Kind == NodeKind.FishSpot)
            {
                RegrowShoal(node);
                continue;
            }

            if (node.Kind == NodeKind.Tree)
            {
                if (IsRegrowing(node.Kind))
                {
                    GrowTree(node);
                }

                continue;
            }

            if (!IsRegrowing(node.Kind) || (node.Kind == NodeKind.BerryBush && percent >= SeasonRule.BerryGrowthPercent))
            {
                continue;
            }

            var rule = Rules.Nodes[node.Kind];
            if (rule.RegrowMinutes == 0 || node.Amount >= rule.Capacity)
            {
                node.RegrowProgress = 0;
            }
            else if (++node.RegrowProgress >= rule.RegrowMinutes)
            {
                node.RegrowProgress = 0;
                node.Amount++;
            }
        }
    }

    private void UpdateNeeds(Person person)
    {
        foreach (var kind in Enum.GetValues<NeedKind>().Where(IsNeedActive))
        {
            var rule = Rules.Needs[kind];
            var change = kind switch
            {
                NeedKind.Shelter => WarmthChange(person),
                NeedKind.Food => -(FoodLossThisMinute(rule.LossPerMinute)
                    * (CanWork(person) ? 100 : Rules.Succession.ChildFoodPercent) / 100),
                _ => -rule.LossPerMinute,
            };
            var need = person.GetNeed(kind);
            var value = Math.Clamp(need.Value + change, 0, GameRules.Full);
            var eatsBelow = kind == NeedKind.Food && IsAtSupper(person) ? Math.Max(rule.ConsumeBelow, GameRules.Full - rule.RestoredPerUnit) : rule.ConsumeBelow;
            if (value < eatsBelow && kind != NeedKind.Shelter && !(kind == NeedKind.Food && WaitsToEat(person))
                && !(value > rule.ConsumeBelow / 2 && IsAttentiveToVows(person)) && TryConsume(person, ResourceFor(kind)))
            {
                value = Math.Min(value + rule.RestoredPerUnit, GameRules.Full);
                if (rule.ConsumeMinutes > 0 && !IsSheltered(person))
                {
                    person.Refreshing = new Refreshment(kind, rule.ConsumeMinutes);
                }
            }

            person.Needs[kind] = new Need(value, value == 0 ? need.MinutesEmpty + 1 : 0);
        }
    }

    /// <summary>
    /// Fome de um adulto neste minuto. Ao poupar, a parte quebrada é distribuída pelos minutos: arredondar cada um para
    /// baixo faria 60% de 3 virar 1, um terço em vez de pouco mais da metade.
    /// </summary>
    private int FoodLossThisMinute(int lossPerMinute)
    {
        var percent = lossPerMinute * HungerPercent;
        return IsSparing && !IsRationing
            ? (int)((((Time.TotalMinutes + 1L) * percent) / 100) - ((Time.TotalMinutes * (long)percent) / 100))
            : percent / 100;
    }

    /// <summary>Fôlego fora do trabalho; o esforço do trabalho é descontado em <see cref="TryWork"/>.</summary>
    private void UpdateEnergy(Person person)
    {
        var rule = Rules.Energy;
        var change = person switch
        {
            { StepTarget: not null } => -rule.WalkingLoss,
            { IsTakingBreak: true } => WithRations(rule.RestRecovery),
            // Quem gela na noite mais fria treme em vez de dormir, e amanhece cansado.
            _ when IsSheltered(person) && IsColdestNight && person.GetNeed(NeedKind.Shelter).Value == 0 => -rule.IdleRecovery,
            _ when IsSheltered(person) && IsNight && IsHomeDark(person) => WithRations(rule.SleepRecovery * Rules.Consumption.Hearths.DarkSleepPercent / 100),
            _ when IsSheltered(person) => WithRations(rule.SleepRecovery),
            { Order: null } when IsNight && Mission is MissionStage.Landing or MissionStage.Camping =>
                IsFireLit ? Rules.FirstMission.OutdoorsWithFire : Rules.FirstMission.OutdoorsWithoutFire,
            { Order: null } => rule.IdleRecovery,
            _ => 0,
        };
        person.Energy = Math.Clamp(person.Energy + change, 0, GameRules.Full);

        // Quem come pouco descansa mal.
        int WithRations(int recovery) =>
            IsRationing ? recovery * Rules.Dilemmas.RationRestPercent / 100
            : IsSparing ? recovery * Rules.FirstWeek.SparingRestPercent / 100 : recovery;
    }

    /// <summary>Gasta fôlego em um minuto de trabalho. Sem fôlego, a pessoa para e descansa.</summary>
    private bool TryWork(Person person, int effort)
    {
        if (person.Energy >= RestsBelow(person))
        {
            person.Strain += IsMoodKnown ? effort : 0;
            person.Energy = Math.Max(0, person.Energy - EffortToday(person, IsWellFed ? effort * Rules.FirstWeek.WellFedEffortPercent / 100 : effort));
            return true;
        }

        person.IsTakingBreak = true;
        if (!_events.Exists(e => e.Kind == EventKind.FirstBreak))
        {
            Report(new GameEvent(EventKind.FirstBreak, Time.TotalMinutes, person.Id));
        }

        return false;
    }

    /// <summary>A pausa acaba com o fôlego de volta, ao anoitecer ou quando o jogador move o fundador.</summary>
    private bool IsBreakOver(Person person) =>
        person.Energy >= Rules.Energy.RestUntil
        || (IsOnOwn(person) ? IsNight : person.Order is null or { Kind: OrderKind.Move or OrderKind.Rest });

    private void UpdateHealth(Person person)
    {
        var empty = person.Needs.Where(n => n.Value.Value == 0).ToList();
        if (empty.Count > 0)
        {
            person.Health = Math.Max(0, person.Health - (empty.Count * Rules.Health.LossPerMinute));
            if (person.Health == 0)
            {
                // A causa é a necessidade que ficou zerada por mais tempo.
                Die(person, empty.MaxBy(n => n.Value.MinutesEmpty).Key);
            }
        }
        else if (person.Needs.Values.All(n => n.Value > Rules.Health.RecoverAbove))
        {
            person.Health = Math.Min(GameRules.Full, person.Health + Rules.Health.RecoveryPerMinute);
        }
    }

    /// <summary>Usa o estoque comum ou, na falta dele, o que a própria pessoa carrega.</summary>
    private bool TryConsume(Person person, ResourceKind resource)
    {
        if (_stock[resource] > 0)
        {
            TakeFromStock(resource, 1, StockFlow.Consumed);
            return true;
        }

        // Na praia, a água e a comida do barco ainda estão nas mãos de alguém, e são de todos.
        var holder = Mission == MissionStage.Landing ? _people.Find(p => p.IsAlive && p.Cargo?.Resource == resource) ?? person : person;
        if (holder.Cargo is { } cargo && cargo.Resource == resource)
        {
            holder.Cargo = cargo.Amount > 1 ? cargo with { Amount = cargo.Amount - 1 } : null;
            return true;
        }

        return false;
    }

    private bool IsSheltered(Person person) =>
        IsAboard(person)
        || (person.StepTarget is null
            && (person.Order is null || person.Order.Kind == OrderKind.Rest)
            && TentOf(person) is { IsComplete: true } tent
            && tent.Position == person.Position);

    private void Act(Person person)
    {
        if (IsFendingWolf(person) && Time.TotalMinutes != person.FoughtAt)
        {
            return;
        }

        if (FinishStep(person) is { } leftover)
        {
            Decide(person);
            KeepPace(person, leftover);
        }
    }

    private void Decide(Person person)
    {
        if (person.IsFounder && _heading != default)
        {
            person.IsTakingBreak = false;
            person.Refreshing = null;
            person.Gesture = null;
            Steer(person);
            return;
        }

        if (person.Refreshing is { } pause)
        {
            TryStartGatherCoverage(person, pause);
            person.Refreshing = pause.MinutesLeft > 1 ? pause with { MinutesLeft = pause.MinutesLeft - 1 } : null;
            return;
        }

        // Enquanto outra pessoa termina uma unidade da coleta, o trabalhador original não disputa o mesmo nó.
        if (_workCoverages.Exists(c => c.OriginalPersonId == person.Id && c.Status == WorkCoverageStatus.Active))
        {
            return;
        }

        if (person.Gesture is { } gesture)
        {
            person.Gesture = gesture.MinutesLeft > 1 ? gesture with { MinutesLeft = gesture.MinutesLeft - 1 } : null;
            return;
        }

        if (person.IsTakingBreak)
        {
            if (!IsBreakOver(person))
            {
                return;
            }

            person.IsTakingBreak = false;
        }

        if (IsOnOwn(person) && IsNight && person.Order is { Kind: not (OrderKind.Rest or OrderKind.Move) })
        {
            person.SetOrder(null);
        }

        if (IsOnOwn(person) && ShouldStayHome(person) && person.Order is { Kind: not OrderKind.Rest })
        {
            person.IsTakingBreak = false;
            person.SetOrder(null);
        }

        if (StopAtStump(person) || GoLook(person))
        {
            return;
        }

        ReconsiderWork(person);
        ReconsiderHelp(person);

        if (IsCalledToWedding(person) && person.Order is { Kind: not (OrderKind.Move or OrderKind.Deposit) })
        {
            person.SetOrder(null);
            person.Choice = null;
        }

        // Quem recebe larga o que fazia, inclusive um caminho para outro lugar: quem desembarcou espera na praia.
        if (IsCalledToGreet(person) && person.Order is { } current
            && current.Kind != OrderKind.Deposit
            && !(current.Kind == OrderKind.Move && current.Cell is { } cell && cell.DistanceTo(Shore) <= 1))
        {
            person.SetOrder(null);
            person.Choice = null;
        }

        if (IsOnOwn(person) && IsGathering
            && person.Order is { Kind: not (OrderKind.Rest or OrderKind.Move or OrderKind.Deposit or OrderKind.Shop or OrderKind.Bank) } && !(person.Order.ForHome && NeedsTentTonight(person)))
        {
            person.SetOrder(null);
            person.Choice = null;
        }

        if (PlanOwnMending(person) is { } mending)
        {
            person.SetOrder(mending);
        }

        // No tempo livre, termina a entrega que está fazendo antes de cuidar da barraca.
        if (person is { Cargo: null, Order: { Kind: OrderKind.Gather or OrderKind.Hunt, ForHome: false, BusinessId: null } }
            && ChooseFreeTimeWork(person) is { } better && !IsSameWork(person.Order, better))
        {
            person.SetOrder(better);
        }

        if (person.Order is null)
        {
            person.SetOrder(BringingToolBack(person, ChooseOrder(person)));
        }

        if (person.Order is { } order && !Execute(person, order))
        {
            person.SetOrder(order.Cutting is null ? null : KeepCutting(person));
        }
    }

    /// <summary>Se as duas ordens buscam o mesmo tipo de coisa para o mesmo fim: trocar uma pela outra só perderia o que já foi feito.</summary>
    private bool IsSameWork(Order current, Order other) =>
        current.Kind == other.Kind && current.ForHome == other.ForHome
        && _nodes.Find(n => n.Id == current.TargetId)?.Kind == _nodes.Find(n => n.Id == other.TargetId)?.Kind;

    private void Steer(Person person)
    {
        // Encostado em um obstáculo na diagonal, desliza ao longo dele.
        var from = person.Position;
        GridPosition[] options =
        [
            new(from.X + _heading.X, from.Y + _heading.Y),
            new(from.X + _heading.X, from.Y),
            new(from.X, from.Y + _heading.Y),
        ];
        foreach (var option in options)
        {
            if (option != from && Pathfinder.CanStep(Map, from, option) && !IsBlocked(person, option))
            {
                person.StepTarget = option;
                return;
            }
        }
    }

    private Order? ChooseOrder(Person person)
    {
        if (IsCalledToWedding(person))
        {
            return ChooseWeddingPlace(person);
        }

        if (IsCalledToGreet(person))
        {
            return ChooseGreetingPlace(person);
        }

        if (IsNight)
        {
            if (TentOf(person) is { IsComplete: true } tent)
            {
                if (IsUpLate(person))
                {
                    return null;
                }

                return CheckTents(person, out var way) ? way : new Order(OrderKind.Rest, TargetId: tent.Id);
            }

            // Sem barraca, passa a noite junto da fogueira, e não em cima dela.
            return !IsOnOwn(person) || person.Position.DistanceTo(Camp) <= 1 ? null
                : new Order(OrderKind.Move, FiresideFor(person)) { IsOwnIdea = person.IsFounder };
        }

        if (person is { IsFounder: true, CuttingHalt.Kind: IdleKind.Nightfall })
        {
            return KeepCutting(person);
        }

        if (person.IsFounder || Mission == MissionStage.Landing)
        {
            return person.IsFounder ? ChooseHelp(person) : null;
        }

        if (ShouldStayHome(person))
        {
            return new Order(OrderKind.Rest, TargetId: TentOf(person)!.Id);
        }

        if (IsGathering && CanWork(person))
        {
            return ChooseEveningPlace(person);
        }

        if (!CanWork(person))
        {
            return ChoosePlay(person);
        }

        // O que não é do grupo tem destino certo: a banca ou a própria casa.
        if (person.Cargo is { Use: not CargoUse.Group })
        {
            return new Order(OrderKind.Deposit);
        }

        if (PlanWriting(person) is { } writing)
        {
            return writing;
        }

        if (PlanShopping(person) is { } shopping)
        {
            return shopping;
        }

        if (PlanBanking(person) is { } banking)
        {
            return banking;
        }

        if (PlanJob(person) is { } job)
        {
            return job;
        }

        if (ChooseFreeTimeWork(person) is { } own)
        {
            return own;
        }

        return OrderFrom(person, person.Assignment) ?? HelpElsewhere(person);
    }

    private GridPosition FiresideFor(Person person) => Map.Positions()
        .Where(p => p != Camp && p.DistanceTo(Camp) == 1 && Pathfinder.CanStep(Map, Camp, p) && BuildingAt(p) is null && NodeAt(p) is null)
        .OrderBy(p => _people.Count(other => other != person && (other.Order?.Cell ?? other.Position) == p))
        .ThenBy(p => Math.Abs(p.X - person.Position.X) + Math.Abs(p.Y - person.Position.Y))
        .DefaultIfEmpty(Camp)
        .First();

    private Order? OrderFrom(Person person, Assignment assignment) =>
        assignment switch
        {
            Assignment.Water => ChooseGathering(person, NodeKind.FreshWater),
            Assignment.Food => ChooseGathering(person, NodeKind.BerryBush),
            Assignment.Wood => ChooseGathering(person, NodeKind.Tree),
            Assignment.Stone => ChooseGathering(person, NodeKind.Boulder),
            Assignment.Fish => ChooseGathering(person, NodeKind.FishSpot),
            Assignment.Hunt => ChooseHunting(person),
            Assignment.Build => HelpNearestSite(person),
            Assignment.Tend => ChooseTending(person),
            Assignment.Farm => ChooseFarming(person),
            _ => IsSettlement ? ChoosePastime(person) ?? ChooseLeisure(person) : null,
        };

    /// <summary>
    /// Antes do assentamento, quem encheu o estoque da sua tarefa ajuda numa obra ou no que está mais vazio, e volta à
    /// tarefa assim que houver espaço. A madeira que juntam assim só dá para o armazém: o resto é escolha do jogador,
    /// porque é ela que decide como o grupo chega ao inverno.
    /// </summary>
    private Order? HelpElsewhere(Person person)
    {
        if (IsSettlement || ResourceOf(person.Assignment) is not { } own || _stock[own] < StorageCapacity)
        {
            return null;
        }

        var needsWood = !IsNeedActive(NeedKind.Shelter) && _stock[ResourceKind.Wood] < Rules.Buildings[BuildingKind.Storehouse].WoodCost;
        return HelpNearestSite(person) ?? new[] { Assignment.Water, Assignment.Food, Assignment.Wood }
            .Where(a => IsAvailable(a) && (a != Assignment.Wood || needsWood) && _stock[ResourceOf(a)!.Value] < StorageCapacity)
            .OrderBy(a => _stock[ResourceOf(a)!.Value])
            .Select(a => OrderFrom(person, a))
            .FirstOrDefault(o => o is not null);
    }

    /// <summary>Quantos cuidam de um estoque quase cheio enquanto a madeira ou a pedra está abaixo da metade.</summary>
    public int CountToReassign()
    {
        var isMissing = !IsOver && !IsSettlement
            && ((IsAvailable(Assignment.Wood) && _stock[ResourceKind.Wood] * 2 < StorageCapacity)
                || (IsAvailable(Assignment.Stone) && _stock[ResourceKind.Stone] * 2 < StorageCapacity));
        return !isMissing ? 0 : _people.Count(
            p => p is { IsAlive: true, IsFounder: false } && ResourceOf(p.Assignment) is { } own && _stock[own] * 10 >= StorageCapacity * 9);
    }

    private static ResourceKind? ResourceOf(Assignment assignment) => assignment switch
    {
        Assignment.Water => ResourceKind.Water,
        Assignment.Food or Assignment.Fish or Assignment.Hunt => ResourceKind.Food,
        Assignment.Wood => ResourceKind.Wood,
        Assignment.Stone => ResourceKind.Stone,
        _ => null,
    };

    /// <summary>O estoque cheio que levou a pessoa a ajudar fora da sua tarefa; nulo quando ela está nela.</summary>
    public ResourceKind? FullStockBehind(Person person) =>
        !IsSettlement && !person.IsFounder && ResourceOf(person.Assignment) is { } own && _stock[own] >= StorageCapacity
        && person.Order is { ForHome: false, Kind: OrderKind.Gather or OrderKind.Build or OrderKind.Craft or OrderKind.Repair }
            ? own : null;

    /// <summary>
    /// Larga uma carga que não serve para o trabalho novo e não cabe no estoque. Sem isso, a pessoa ficaria
    /// parada até sobrar espaço.
    /// </summary>
    private void DropCargoWithoutRoom(Person person, ResourceKind wanted)
    {
        if (person.Cargo is { Use: CargoUse.Group } cargo && cargo.Resource != wanted && cargo.Hides == 0 && _stock[cargo.Resource] >= StorageCapacity)
        {
            person.Cargo = null;
        }
    }

    private Order? ChooseGathering(Person person, NodeKind kind)
    {
        var resource = Rules.Nodes[kind].Resource;
        DropCargoWithoutRoom(person, resource);
        if (person.Cargo is { } cargo && (cargo.Resource != resource || cargo.Amount >= Rules.CarryCapacity))
        {
            return _stock[cargo.Resource] < StorageCapacity ? new Order(OrderKind.Deposit) : null;
        }

        if (_stock[resource] >= StorageCapacity)
        {
            return null;
        }

        if (kind == NodeKind.Tree && WreckToBreak(person) is { } wreck)
        {
            return new Order(OrderKind.Gather, TargetId: wreck.Id);
        }

        var canGather = !Rules.Nodes[kind].RequiresTool || HasFreeTool(person, kind);
        var sources = _nodes.Where(n => n.Kind == kind && canGather && WouldGather(n) && HasRoomFor(person, n));
        if ((kind == NodeKind.FishSpot ? BestShoal(person, sources) : Nearest(person, sources, n => n.Position)) is { } node)
        {
            return new Order(OrderKind.Gather, TargetId: node.Id);
        }

        return person.Cargo is null ? canGather ? ChooseScouting(person, SearchFor(kind)) : null : new Order(OrderKind.Deposit);
    }

    /// <summary>
    /// Se ainda há o que tirar para mais uma pessoa, contando quem já vai para lá. Sem isso, o grupo inteiro corre
    /// atrás da mesma fruta.
    /// </summary>
    private bool HasRoomFor(Person person, ResourceNode node) =>
        IsInfinite(node)
        || _people.Count(p => p != person && p.Order is { Kind: OrderKind.Gather } order && order.TargetId == node.Id)
            * Rules.CarryCapacity < node.Amount;

    /// <summary>O alvo com o caminho mais curto a partir da pessoa, entre os alcançáveis.</summary>
    private T? Nearest<T>(Person person, IEnumerable<T> targets, Func<T, GridPosition> positionOf)
        where T : class
    {
        var byPosition = targets.ToDictionary(positionOf);
        if (byPosition.Count == 0)
        {
            return null;
        }

        T? found = null;
        Pathfinder.Find(Map, person.Position, cell =>
        {
            for (var y = cell.Y - 1; y <= cell.Y + 1 && found is null; y++)
            {
                for (var x = cell.X - 1; x <= cell.X + 1 && found is null; x++)
                {
                    byPosition.TryGetValue(new GridPosition(x, y), out found);
                }
            }

            return found is not null;
        }, IsTrail, IsAvoided);
        return found;
    }

    /// <summary>
    /// O que a pessoa faz por iniciativa própria no tempo livre: primeiro a sua barraca, depois ajuda nas obras
    /// dos outros e do grupo. Nulo quando não é hora ou não há o que fazer.
    /// </summary>
    private Order? ChooseFreeTimeWork(Person person)
    {
        var canBuildHome = IsAvailable(BuildingKind.Tent);
        var isHomeless = canBuildHome && TentOf(person) is not { IsComplete: true };
        var needsHome = isHomeless || (canBuildHome && IsAdult(person) && OwnTentOf(person) is not { IsComplete: true });
        if (person.IsFounder || !CanWork(person)
            || (person.Assignment != Assignment.None && Time.Hour < Rules.FreeTimeHour && !(IsSettlement && isHomeless)))
        {
            return null;
        }

        if (IsFirstTentPending && (OwnTentOf(Founder) is not null || Time.Hour < Rules.FreeTimeHour))
        {
            return ChooseFirstTentWork(person);
        }

        if (!IsFireBuilt && ChooseFireWork(person) is { } fire)
        {
            return fire;
        }

        return needsHome ? ChooseHomeWork(person)
            : person.IsTakingTimeOff || _priorities[Goal.Works] == PriorityLevel.Stopped ? null
            : AvoidsDanger(person, Goal.Works) ? null : HelpNearestSite(person);
    }

    /// <summary>Ajuda na obra mais perto; sem obras, na fabricação de ferramentas e, por fim, nos consertos.</summary>
    private Order? HelpNearestSite(Person person) =>
        Nearest(person, _buildings.Where(b => b.IsUnderWork), WorkPlaceOf) is { } site
            ? new Order(OrderKind.Build, TargetId: site.Id)
            : ChooseFireWork(person) is { } fire ? fire
            : _craftJobs.Count > 0 ? new Order(OrderKind.Craft, TargetId: _craftJobs[0].Id)
            : FindMending(person) is { } mending ? mending
            : FindRepair(person) is { } worn ? new Order(OrderKind.Repair, TargetId: worn.Id) : null;

    /// <summary>Próximo passo da própria barraca: juntar a madeira, escolher o lugar e montar.</summary>
    private Order? ChooseHomeWork(Person person)
    {
        if (OwnTentOf(person) is { } site)
        {
            return new Order(OrderKind.Build, TargetId: site.Id, ForHome: true);
        }

        if (ClaimEmptyTent(person))
        {
            return null;
        }

        var cost = Rules.Buildings[BuildingKind.Tent].WoodCost;
        if (person.Cargo is { } cargo && cargo.Resource != ResourceKind.Wood)
        {
            if (_stock[cargo.Resource] < StorageCapacity)
            {
                return new Order(OrderKind.Deposit);
            }

            DropCargoWithoutRoom(person, ResourceKind.Wood);
        }
        else if (person.Cargo?.Amount >= cost && ChooseHomeCell() is { } cell)
        {
            var left = person.Cargo.Value.Amount - cost;
            AddToStock(ResourceKind.Wood, left, StockFlow.Gathered);
            var home = StartHome(person, cell);
            person.Cargo = new Cargo(ResourceKind.Wood, cost, Use: CargoUse.ForSite, SiteId: home.TargetId);
            return home;
        }
        else if (person.Cargo is null && StoragePosition != Camp && _stock[ResourceKind.Wood] >= cost
            && ChooseHomeCell() is { } sharedCell)
        {
            // Com o armazém pronto, a madeira do grupo também serve para as barracas.
            TakeFromStock(ResourceKind.Wood, cost, StockFlow.Construction);
            var home = StartHome(person, sharedCell);
            _buildings[^1].WoodToCarry = cost;
            return home;
        }

        var trees = _nodes.Where(n => n.Kind == NodeKind.Tree && WouldGather(n));
        return person.Cargo?.Amount >= cost ? null
            : Nearest(person, trees, n => n.Position) is not { } tree ? person.Cargo is null ? ChooseScouting(person, Assignment.Wood) : null
            : new Order(OrderKind.Gather, TargetId: tree.Id, ForHome: true);
    }

    private Order StartHome(Person person, GridPosition cell)
    {
        var tent = new Building(_nextBuildingId++, BuildingKind.Tent, cell, person.Id);
        _buildings.Add(tent);
        return new Order(OrderKind.Build, TargetId: tent.Id, ForHome: true);
    }

    /// <summary>Lugar livre mais perto do acampamento, fora da praça e com espaço em volta quando possível.</summary>
    private GridPosition? ChooseHomeCell()
    {
        var free = Map.Positions()
            .Where(IsFree)
            .OrderBy(c => HasSpace(c) ? 0 : IsOnPlaza(c) ? 2 : 1)
            .ThenBy(c => c.DistanceTo(Camp))
            .ThenBy(c => Math.Abs(c.X - Camp.X) + Math.Abs(c.Y - Camp.Y));
        foreach (var cell in free)
        {
            if (Pathfinder.Find(Map, Camp, p => p == cell) is not null)
            {
                return cell;
            }
        }

        return null;

        bool HasSpace(GridPosition cell) =>
            !IsOnPlaza(cell) && !IsTrail(cell)
            && _buildings.TrueForAll(b => DistanceTo(b, cell) >= 2)
            && NodeAt(cell) is null && Around(cell).All(c => NodeAt(c) is null);
    }

    /// <summary>Executa um minuto da ordem. Devolve falso quando ela terminou ou não pode continuar.</summary>
    private bool Execute(Person person, Order order)
    {
        var handled = person.StoringMinutes;
        var isGoingOn = Perform(person, order);
        if (!isGoingOn && order.TargetId is int targetId)
        {
            EndCoverageForSubstitute(person, targetId, WorkCoverageStatus.Aborted);
        }

        if (person.StoringMinutes == handled)
        {
            // Quem parou de pegar ou de guardar no meio não fica abaixado.
            person.StoringMinutes = 0;
        }

        return isGoingOn;
    }

    private bool Perform(Person person, Order order) => order.Kind switch
    {
        OrderKind.Move => order.Cell is { } cell && TravelTo(person, cell, 0) == Travel.OnTheWay,
        OrderKind.Gather => Gather(person, order),
        OrderKind.Deposit => Deposit(person) == Travel.OnTheWay,
        OrderKind.Build => Build(person, order),
        OrderKind.Rest => Rest(person, order),
        OrderKind.Craft => Craft(person, order),
        OrderKind.Hunt => Hunt(person, order),
        OrderKind.Repair => Repair(person, order),
        OrderKind.Tend => Tend(person, order),
        OrderKind.Capture => Capture(person, order),
        OrderKind.Slaughter => Slaughter(person, order),
        OrderKind.Pastime => EnjoyPastime(person, order),
        OrderKind.Shop => Shop(person, order),
        OrderKind.LightFire => LightFire(person),
        OrderKind.Write => WriteNews(person, order),
        OrderKind.Bank => VisitBank(person, order),
        OrderKind.Farm => Farm(person, order),
        OrderKind.Track => FollowTracks(person, order),
        OrderKind.Explore => Explore(person, order),
        _ => false,
    };

    private bool Gather(Person person, Order order)
    {
        if (_nodes.Find(n => n.Id == order.TargetId) is not { } node)
        {
            return false;
        }

        var coverage = _workCoverages.Find(c => c.Status == WorkCoverageStatus.Active
            && c.SubstitutePersonId == person.Id && c.NodeId == node.Id);

        // Entre uma carga e outra, para se já não falta madeira ou se anoiteceu.
        if (order.Cutting == CuttingStep.Following && person.Cargo is null && person.GatherProgress == 0 && WhyStopCutting(person) is not null)
        {
            return false;
        }

        // Só a palavra do jogador, com o fundador, insiste em um cardume ralo. Em uma mata em pousio, ela vale para a árvore
        // que ele apontou, e não para as seguintes do corte contínuo.
        var isOver = person.IsFounder && !order.IsOwnIdea
            ? IsEmpty(node) || (order.Cutting != CuttingStep.Asked && !CanGatherAutomatically(node))
            : !WouldGather(node);
        var rule = Rules.Nodes[node.Kind];
        if (order.ForHome && person.Cargo is { Resource: ResourceKind.Wood } wood
            && wood.Amount >= Rules.Buildings[BuildingKind.Tent].WoodCost)
        {
            return false;
        }

        DropCargoWithoutRoom(person, rule.Resource);
        if (person.Cargo is { } cargo
            && (cargo.Resource != rule.Resource || cargo.Amount >= Rules.CarryCapacity || (isOver && !order.ForHome)
                || cargo.Use != UseOf(order)))
        {
            // Com o estoque cheio, a carga fica com a pessoa e a ordem termina.
            var delivery = Deposit(person);
            return delivery == Travel.OnTheWay || (delivery == Travel.Arrived && person.Cargo is null && !order.ForSale);
        }

        if (isOver)
        {
            return false;
        }

        if (FetchTool(person, t => t.Node == node.Kind, rule.RequiresTool || (person.Cargo is null && person.GatherProgress == 0)) is { } isFetching)
        {
            return isFetching;
        }

        var travel = TravelTo(person, node.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var tool = HeldTool(person, t => t.Node == node.Kind);
        if (tool is null && rule.RequiresTool)
        {
            return false;
        }

        if (!TryWork(person, EffortWith(tool, rule.Effort)))
        {
            return true;
        }

        LearnPlaceByWork(person, node);
        person.GatherProgress += WorkIn(person, SkillOf(node.Kind), PowerOf(tool), node.Kind);
        if (person.GatherProgress >= MinutesPerUnitAt(node, person))
        {
            person.GatherProgress = 0;
            Wear(tool, person);
            person.Cargo = new Cargo(rule.Resource, (person.Cargo?.Amount ?? 0) + 1, Source: SourceOf(node.Kind), Use: UseOf(order), BusinessId: order.BusinessId);
            if (!IsInfinite(node))
            {
                node.Amount--;
                CountForestExtraction(node);
            }

            if (node.Kind == NodeKind.Wreck)
            {
                RecordWreckWork(person, node);
            }
            else if (IsEmpty(node))
            {
                if (node.Kind == NodeKind.Tree)
                {
                    Fell(node);
                }

                Report(new GameEvent(EventKind.NodeDepleted, Time.TotalMinutes, person.Id, Node: node.Kind));
            }
        }

        // A cobertura só termina quando a unidade foi efetivamente coletada.
        // Antes disso, Gather pode retornar true durante deslocamento ou acumular progresso parcial.
        if (coverage is not null && person.Cargo is not null)
        {
            EndWorkCoverage(coverage, WorkCoverageStatus.Completed);
            // A cobertura entrega uma unidade e não se transforma em uma nova jornada de coleta.
            person.SetOrder(new Order(OrderKind.Deposit));
        }

        return true;
    }

    private void TryStartGatherCoverage(Person original, Refreshment pause)
    {
        var order = original.Order;
        if (pause.Need is not (NeedKind.Water or NeedKind.Food)
            || original.IsFounder
            || original.Assignment == Assignment.None
            || order is null
            || order.Kind != OrderKind.Gather
            || order.ForHome
            || order.ForSale
            || order.BusinessId is not null
            || order.Cutting is not null
            || original.Cargo is not null
            || _workCoverages.Exists(c => c.OriginalPersonId == original.Id && c.Status == WorkCoverageStatus.Active))
        {
            return;
        }

        var node = _nodes.Find(n => n.Id == order.TargetId);
        if (node is null || !WouldGather(node))
        {
            return;
        }

        // A escolha é estável: primeiro ID entre moradores livres com a mesma atribuição.
        var substitute = _people
            .Where(p => p.Id != original.Id
                && !p.IsFounder
                && p.IsAlive
                && !p.IsVisitor
                && p.Assignment == original.Assignment
                && p.Order is null
                && p.Cargo is null
                && p.Refreshing is null
                && !p.IsTakingBreak
                && !p.IsTakingTimeOff
                && p.StepTarget is null
                && CanWork(p)
                && !_workCoverages.Exists(c => c.SubstitutePersonId == p.Id && c.Status == WorkCoverageStatus.Active))
            .OrderBy(p => p.Id)
            .FirstOrDefault();

        if (substitute is null)
        {
            return;
        }

        _workCoverages.Add(new WorkCoverage(
            original.Id,
            substitute.Id,
            original.Assignment,
            node.Id,
            pause.Need,
            Time.TotalMinutes));
        substitute.SetOrder(new Order(OrderKind.Gather, TargetId: node.Id));
    }

    private void EndCoverageForSubstitute(Person substitute, int nodeId, WorkCoverageStatus status)
    {
        var coverage = _workCoverages.Find(c => c.Status == WorkCoverageStatus.Active
            && c.SubstitutePersonId == substitute.Id && c.NodeId == nodeId);
        if (coverage is not null)
        {
            EndWorkCoverage(coverage, status);
        }
    }

    private void EndWorkCoverage(WorkCoverage coverage, WorkCoverageStatus status)
    {
        var index = _workCoverages.FindIndex(c => c == coverage && c.Status == WorkCoverageStatus.Active);
        if (index >= 0)
        {
            _workCoverages[index] = coverage with { Status = status, EndedAt = Time.TotalMinutes };
        }
    }

    private void ReconcileWorkCoverages()
    {
        foreach (var coverage in _workCoverages.Where(c => c.Status == WorkCoverageStatus.Active).ToArray())
        {
            var original = _people.Find(p => p.Id == coverage.OriginalPersonId);
            var substitute = _people.Find(p => p.Id == coverage.SubstitutePersonId);
            if (original is not { IsAlive: true } || substitute is not { IsAlive: true })
            {
                EndWorkCoverage(coverage, WorkCoverageStatus.Aborted);
                continue;
            }

            var originalOrder = original.Order;
            var substituteOrder = substitute.Order;
            if (original.Assignment != coverage.Assignment
                || originalOrder is null
                || originalOrder.Kind != OrderKind.Gather
                || originalOrder.TargetId != coverage.NodeId)
            {
                EndWorkCoverage(coverage, WorkCoverageStatus.Cancelled);
            }
            else if (substituteOrder is null
                || substituteOrder.Kind != OrderKind.Gather
                || substituteOrder.TargetId != coverage.NodeId)
            {
                EndWorkCoverage(coverage, WorkCoverageStatus.Aborted);
            }
        }
    }

    private static CargoUse UseOf(Order order) => order.ForSale ? CargoUse.ForSale : CargoUse.Group;

    private static FoodSource? SourceOf(NodeKind node) => node switch
    {
        NodeKind.BerryBush => FoodSource.Fruit,
        NodeKind.FishSpot => FoodSource.Fish,
        _ => null,
    };

    private int PowerOf(Tool? tool) => tool is null ? 1 : Rules.Tools[tool.Kind].Power;

    private int EffortWith(Tool? tool, int effort) =>
        tool is null ? effort : effort * Rules.Tools[tool.Kind].EffortPercent / 100;

    private Travel Deposit(Person person)
    {
        if (person.Cargo is not { } cargo)
        {
            return Travel.Arrived;
        }

        if (cargo.Use == CargoUse.ForSite)
        {
            if (_buildings.Find(b => b.Id == cargo.SiteId) is { } site)
            {
                return Deliver(person, site);
            }

            person.Cargo = null;
            return Travel.Arrived;
        }

        if (cargo.Use is CargoUse.ForSale or CargoUse.ForHouse)
        {
            return DeliverOwn(person, cargo);
        }

        var travel = TravelTo(person, StorageNear(person.Position), 1);
        if (travel == Travel.Arrived)
        {
            // Guardar leva um instante; sem lugar, não há o que guardar.
            if (person.StoringMinutes < Rules.StoreMinutes && _stock[cargo.Resource] < StorageCapacity)
            {
                person.StoringMinutes++;
                return Travel.OnTheWay;
            }

            person.StoringMinutes = 0;

            // A carne que não cabe no estoque estraga.
            var isGame = cargo.Source == FoodSource.Meat;
            RememberFood(cargo.Source);
            AddToStock(ResourceKind.Hide, cargo.Hides, StockFlow.Butchered);
            var left = cargo.Amount - AddToStock(
                cargo.Resource, cargo.Amount, cargo.Use == CargoUse.Bought ? StockFlow.Bought : cargo.Use == CargoUse.Belongings ? StockFlow.Landed : FlowFor(cargo.Source));
            if (isGame && left > 0)
            {
                // Não chega a entrar no estoque, mas a conta mostra a perda.
                Note(cargo.Resource, StockFlow.Butchered, left);
                Note(cargo.Resource, StockFlow.Spoiled, left);
                left = 0;
            }

            person.Cargo = left > 0 ? cargo with { Amount = left } : null;
        }

        return travel;
    }

    private bool Build(Person person, Order order)
    {
        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsUnderWork: true } site)
        {
            return false;
        }

        if (FetchTool(person, t => t.ForBuilding, person.Cargo is null) is { } isFetching)
        {
            return isFetching;
        }

        if (Haul(person, site) is { } isGoingOn)
        {
            return isGoingOn;
        }

        var travel = TravelTo(person, WorkPlaceOf(site), 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        // O resto do material está a caminho, nas mãos de outra pessoa.
        var allowed = WorkAllowedAt(site);
        if (site.WorkDone >= allowed)
        {
            return true;
        }

        var tool = HeldTool(person, t => t.ForBuilding);
        if (!TryWork(person, EffortWith(tool, WorkRuleOf(site).Effort)))
        {
            return true;
        }

        if (Time.TotalMinutes % BuildMinutesPerUse == 0)
        {
            Wear(tool, person);
        }

        if (!site.Builders.Contains(person.Id))
        {
            site.Builders.Add(person.Id);
        }

        site.WorkDone = Math.Min(site.WorkDone + WorkIn(person, SkillKind.Handcraft, PowerOf(tool)), allowed);
        if (site.WorkDone < WorkRuleOf(site).WorkMinutes)
        {
            return true;
        }

        if (site.Rebuild is not null)
        {
            FinishRaising(site);
            return false;
        }

        site.IsComplete = true;
        RecordBuilt(site);
        if (site.ProposedBy is { } proposer && FindPerson(proposer) is { } dreamer && IsTrustKnown)
        {
            ChangeTrust(dreamer, Rules.Proposals.Trust);
        }

        OpenWorkshop(site);
        OpenBankHouse(site);
        Report(new GameEvent(EventKind.BuildingCompleted, Time.TotalMinutes, site.OwnerId, Building: site.Kind));
        return false;
    }

    private bool Rest(Person person, Order order)
    {
        // A casa pode mudar enquanto a pessoa dorme: um filho cresce, um pai morre. Na de outro ela não se aquece.
        if (TentOf(person) is not { IsComplete: true } shelter || shelter.Id != order.TargetId)
        {
            return false;
        }

        // De dia dura até a pessoa se aquecer ou sarar; à noite, até amanhecer.
        var travel = TravelTo(person, shelter.Position, 0);
        var isCold = IsNeedActive(NeedKind.Shelter)
            && person.GetNeed(NeedKind.Shelter).Value < Rules.Rain.WarmUntil;
        return travel == Travel.OnTheWay || (travel == Travel.Arrived && (IsNight || isCold || NeedsBed(person)));
    }

    private Travel TravelTo(Person person, GridPosition target, int reach)
    {
        if (person.Position.DistanceTo(target) <= reach)
        {
            person.ClearPath();
            return Travel.Arrived;
        }

        if (person.PathTarget != target || person.Path.Count == 0)
        {
            if (PathTo(person.Position, target, p => p.DistanceTo(target) <= reach, p => p != target && IsAvoided(p)) is not { } path)
            {
                return Travel.Blocked;
            }

            person.Path = path;
            person.PathTarget = target;
        }

        person.StepTarget = person.Path[0];
        person.Path.RemoveAt(0);
        return Travel.OnTheWay;
    }
}