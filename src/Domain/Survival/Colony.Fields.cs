using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A primeira lavoura: um canteiro de milho, uma colheita por ano. Revira-se a terra e semeia-se na primavera, cuida-se
/// no verão, colhe-se no outono, e no inverno a terra descansa. Ver docs/GRASSLAND_AND_AGRICULTURE.md.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Um canteiro tem quatro quadrados, e cada pessoa trabalha em um.</summary>
    private const int FieldCells = 4;

    private const int PestRoll = 3300;

    /// <summary>O menor número de décimos de dia que a comida chegou a durar no último inverno do assentamento.</summary>
    private int? _winterLow;

    /// <summary>O mesmo, de um inverno até o fim do verão: a comida acaba antes da colheita, e não só no frio.</summary>
    private int? _yearLow;

    /// <summary>Se a vila já sentiu, em um inverno, que o que se acha na ilha pode não bastar.</summary>
    public bool IsFieldKnown { get; private set; }

    /// <summary>Quantos décimos de dia a comida chegou a durar no último inverno; nulo se ainda não houve um como assentamento.</summary>
    public int? WinterFoodLow => _winterLow;

    /// <summary>O pior momento da comida desde o começo do último inverno, até o fim do verão.</summary>
    public int? YearFoodLow => _yearLow ?? _winterLow;

    /// <summary>O canteiro pronto.</summary>
    public Building? Field => _buildings.Find(b => b is { Kind: BuildingKind.Field, IsComplete: true });

    /// <summary>O dia em que amadurece o que for semeado em um dia: no outono, e nunca antes de crescer o bastante.</summary>
    public int RipeDayFor(int sownDay) => Math.Max(FirstDayOf(Season.Autumn, sownDay), sownDay + Rules.Fields.GrowDays);

    /// <summary>Se o que for semeado hoje ainda amadurece com tempo de colher antes do inverno.</summary>
    public bool CanStillSow => Season < Season.Autumn && RipeDayFor(Time.Day) < FirstDayOf(Season.Winter, Time.Day) - 1;

    private int FirstDayOf(Season season, int day) => ((Rules.YearOf(day) - 1) * Rules.DaysPerYear) + ((int)season * Rules.DaysPerSeason) + 1;

    /// <summary>De 0 a 100, quanto a planta já cresceu; é o tamanho dela na tela.</summary>
    public int GrowthOf(Building field) => field.Crop is not { } crop ? 0 : crop.Stage switch
    {
        CropStage.Growing => (int)Math.Clamp(
            100 * (Time.TotalMinutes - DawnOf(crop.SownDay)) / Math.Max(1, DawnOf(RipeDayFor(crop.SownDay)) - DawnOf(crop.SownDay)), 0, 100),
        CropStage.Ripe => 100,
        _ => 0,
    };

    /// <summary>Quantos dos quatro quadrados já passaram pela etapa atual.</summary>
    public int CellsDone(Building field) => field.Crop is not { } crop ? 0
        : crop.Stage == CropStage.Ripe ? FieldCells - (int)Math.Ceiling(FieldCells * (double)crop.Food / Math.Max(1, crop.Yield))
        : FarmTaskOf(field) is { } task ? crop.Work * FieldCells / MinutesFor(task) : 0;

    /// <summary>O que a lavoura pede agora; nulo se é só esperar.</summary>
    public FarmTask? FarmTaskOf(Building field) => WhyNoFarming(field) is not null || field.Crop is not { } crop ? null : TaskFor(crop);

    /// <summary>Por que não há trabalho na lavoura agora; nulo se há.</summary>
    public FarmWait? WhyNoFarming(Building field) => field.Crop is not { } crop || !field.IsComplete ? FarmWait.Works : crop.Stage switch
    {
        CropStage.Fallow or CropStage.Tilled => CanStillSow ? null : FarmWait.Spring,
        CropStage.Growing => NeedsPicking(crop) ? null : IsTended(field) ? FarmWait.Tomorrow : _stock[ResourceKind.Water] < WaterFor(field) ? FarmWait.Water : null,
        _ => _stock[ResourceKind.Food] >= StorageCapacity ? FarmWait.Room : null,
    };

    /// <summary>A água que a rega de hoje gasta; nenhuma se chove em algum momento do dia.</summary>
    public int WaterFor(Building field) => field.Crop is { Stage: CropStage.Growing } && !HasRainOn(Time.Day) ? Rules.Fields.WaterPerDay : 0;

    /// <summary>O que a colheita daria, com o vigor de agora.</summary>
    public int ExpectedHarvest(Building field) => field.Crop is not { } crop ? 0
        : crop.Stage switch
        {
            CropStage.Growing => HarvestFor(crop.Vigor),
            CropStage.Ripe => crop.Food,
            _ => 0,
        };

    /// <summary>Quem está trabalhando no canteiro ou a caminho dele.</summary>
    public IReadOnlyList<Person> FarmersOf(Building field) =>
        [.. _people.Where(p => p.IsAlive && p.Order is { Kind: OrderKind.Farm } order && order.TargetId == field.Id).OrderBy(p => p.Id)];

    /// <summary>Trabalha no que a lavoura pede agora.</summary>
    public CommandResult FarmWithFounder(int fieldId)
    {
        if (_buildings.Find(b => b.Id == fieldId) is not { IsComplete: true, Crop: not null } field)
        {
            return CommandResult.InvalidTarget;
        }

        return WhyNoFarming(field) switch
        {
            FarmWait.Spring => CommandResult.WaitsForSpring,
            FarmWait.Tomorrow => CommandResult.AlreadyFarmed,
            FarmWait.Water => CommandResult.NotEnoughWater,
            FarmWait.Room => CommandResult.NoRoom,
            _ => GiveFounderOrder(
                new Order(OrderKind.Farm, TargetId: fieldId), field.Position, p => FootprintOf(field.Position, Rules.Buildings[field.Kind].Size).Contains(p)),
        };
    }

    /// <summary>O quadrado em que a pessoa trabalha: cada uma no seu, seguindo o que ainda falta.</summary>
    public GridPosition FarmCellOf(Person person, Building field)
    {
        var place = FarmersOf(field).TakeWhile(p => p != person).Count();
        var cell = Math.Min(FieldCells - 1, CellsDone(field) + place);
        return new GridPosition(field.Position.X + (cell % 2), field.Position.Y + (cell / 2));
    }

    /// <summary>Se há lagartas e ninguém as catou hoje.</summary>
    private bool NeedsPicking(Crop crop) => crop is { Stage: CropStage.Growing, Pest: > 0 } && crop.PickedDay < Time.Day;

    private static FarmTask TaskFor(Crop crop, bool isWet) => crop.Stage switch
    {
        CropStage.Fallow => FarmTask.Till,
        CropStage.Tilled => FarmTask.Sow,
        CropStage.Growing => isWet ? FarmTask.Weed : FarmTask.Water,
        _ => FarmTask.Harvest,
    };

    private FarmTask TaskFor(Crop crop) => NeedsPicking(crop) ? FarmTask.Pick : TaskFor(crop, HasRainOn(Time.Day));

    private int MinutesFor(FarmTask task) => task switch
    {
        FarmTask.Till => Rules.Fields.TillMinutes,
        FarmTask.Sow => Rules.Fields.SowMinutes,
        FarmTask.Harvest => Rules.Fields.HarvestMinutes,
        FarmTask.Pick => Rules.Consumption.Pest.PickMinutes,
        _ => Rules.Fields.CareMinutes,
    };

    private int HarvestFor(int vigor) => Math.Max(1, Rules.Fields.Harvest * vigor / 100);

    private bool HasRainOn(int day) => RainOn(day) is not null;

    /// <summary>Uma pessoa dá conta de cuidar; a terra e a colheita aceitam mais gente.</summary>
    private int RoomIn(Building field) => FarmTaskOf(field) switch
    {
        null => 0,
        FarmTask.Till or FarmTask.Sow => Rules.Fields.Workers,
        FarmTask.Harvest => Math.Min(Rules.Fields.Workers, (field.Crop!.Food + Rules.CarryCapacity - 1) / Rules.CarryCapacity),
        _ => 1,
    };

    private int FieldRoom => _buildings.Where(b => b.Kind == BuildingKind.Field).Sum(RoomIn);

    /// <summary>O canteiro que ainda tem lugar para esta pessoa.</summary>
    private Building? FieldFor(Person person) => _buildings
        .Where(b => b.Kind == BuildingKind.Field && FarmersOf(b).Count(p => p != person) < RoomIn(b))
        .MinBy(b => b.Position.DistanceTo(person.Position));

    private Order? ChooseFarming(Person person)
    {
        if (person.Cargo is { } cargo)
        {
            if (_stock[cargo.Resource] < StorageCapacity)
            {
                return new Order(OrderKind.Deposit);
            }

            person.Cargo = null;
        }

        return FieldFor(person) is { } field ? new Order(OrderKind.Farm, TargetId: field.Id) : null;
    }

    private bool Farm(Person person, Order order)
    {
        if (person.Cargo is not null)
        {
            return DeliverBeforeAnimals(person);
        }

        if (_buildings.Find(b => b.Id == order.TargetId) is not { Crop: { } crop } field || FarmTaskOf(field) is not { } task)
        {
            return false;
        }

        var travel = TravelTo(person, FarmCellOf(person, field), 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (!TryWork(person, Rules.Fields.Effort))
        {
            return true;
        }

        var work = WorkIn(person, SkillKind.Nature, 1);
        if (task == FarmTask.Harvest)
        {
            return Reap(person, field, crop, work);
        }

        // O que já foi feito fica na terra, e não em quem trabalha: outra pessoa continua de onde este parou.
        var before = CellsDone(field);
        crop.Work += work;
        if (crop.Work >= MinutesFor(task))
        {
            Finish(person, field, crop, task);
            return false;
        }

        // Entre um quadrado e outro, cada um pensa de novo se há algo mais urgente.
        return person.IsFounder || CellsDone(field) == before;
    }

    private void Finish(Person person, Building field, Crop crop, FarmTask task)
    {
        crop.Work = 0;
        switch (task)
        {
            case FarmTask.Till:
                crop.Stage = CropStage.Tilled;
                break;
            case FarmTask.Sow:
                (crop.Stage, crop.SownDay, crop.Vigor) = (CropStage.Growing, Time.Day, Rules.Fields.StartVigor);
                (crop.Food, crop.Yield, crop.Harvested) = (0, 0, 0);
                crop.NoteList.Clear();
                field.TendedDay = Time.Day;
                if (!OtherCrops(field).Any(c => c.Stage == CropStage.Growing))
                {
                    Report(new GameEvent(EventKind.FieldSown, Time.TotalMinutes, person.Id, Building: field.Kind, BuildingId: field.Id, Amount: RipeDayFor(Time.Day)));
                }

                break;
            case FarmTask.Pick:
                crop.PickedDay = Time.Day;
                crop.Pest = Math.Max(Rules.Consumption.Pest.Eggs, crop.Pest - Rules.Consumption.Pest.Picked);
                break;
            default:
                TakeFromStock(ResourceKind.Water, WaterFor(field), StockFlow.Fields);
                field.TendedDay = Time.Day;
                break;
        }
    }

    /// <summary>Colhe até encher os braços e leva para o estoque.</summary>
    private bool Reap(Person person, Building field, Crop crop, int work)
    {
        person.GatherProgress += work;
        var load = Math.Min(Rules.CarryCapacity, crop.Food);
        if (person.GatherProgress < load * Rules.Fields.HarvestMinutes)
        {
            return true;
        }

        person.GatherProgress = 0;
        crop.Food -= load;
        crop.Harvested += load;
        person.Cargo = new Cargo(ResourceKind.Food, load, Source: FoodSource.Crop);
        if (crop.Food == 0)
        {
            Rest(crop);
            if (!OtherCrops(field).Any(c => c.Stage == CropStage.Ripe))
            {
                Report(new GameEvent(EventKind.HarvestDone, Time.TotalMinutes, person.Id, Building: field.Kind, BuildingId: field.Id, Amount: HarvestedThisYear));
            }
        }

        person.SetOrder(new Order(OrderKind.Deposit));
        return true;
    }

    /// <summary>As plantações dos outros canteiros. A vila fala da lavoura como uma só: dez canteiros não são dez notícias.</summary>
    private IEnumerable<Crop> OtherCrops(Building? field) => _buildings.Where(b => b != field && b.Crop is not null).Select(b => b.Crop!);

    /// <summary>Quanto já se colheu do que foi semeado neste ano, em todos os canteiros.</summary>
    private int HarvestedThisYear => OtherCrops(null).Where(c => c.SownDay > 0 && Rules.YearOf(c.SownDay) == Rules.YearOf(Time.Day)).Sum(c => c.Harvested);

    private static void Rest(Crop crop) => (crop.Stage, crop.Work, crop.Food, crop.Pest) = (CropStage.Fallow, 0, 0, 0);

    private void UpdateFields()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        if (IsSettlement && Season != Season.Autumn)
        {
            var left = TenthsOfDaysLeft(NeedKind.Food);
            _yearLow = Time.Day == FirstDayOf(Season.Winter, Time.Day) && Time.Hour == 0 ? left : Math.Min(YearFoodLow ?? int.MaxValue, left);
        }

        if (IsSettlement && Season == Season.Winter)
        {
            var left = TenthsOfDaysLeft(NeedKind.Food);
            _winterLow = Time.Day == FirstDayOf(Season.Winter, Time.Day) && Time.Hour == 0 ? left : Math.Min(_winterLow ?? int.MaxValue, left);
        }

        if (Time.Hour != Rules.NightEndHour)
        {
            return;
        }

        // Um inverno apertado é o que faz alguém lembrar da semente guardada.
        IsFieldKnown = IsFieldKnown || (IsSettlement && Season == Season.Spring && _winterLow <= Rules.Fields.LeanDays * 10);
        foreach (var field in _buildings.Where(b => b is { Kind: BuildingKind.Field, IsComplete: true }))
        {
            StartDayOn(field, field.Crop!);
        }

        SpreadPest();

        // Os canteiros semeados juntos amadurecem juntos.
        if (_buildings.Find(b => b is { Kind: BuildingKind.Field, Crop.Stage: CropStage.Ripe } && RipeDayFor(b.Crop.SownDay) == Time.Day) is { } ripe)
        {
            Report(new GameEvent(
                EventKind.CropRipe, Time.TotalMinutes, Building: ripe.Kind, BuildingId: ripe.Id, Amount: OtherCrops(null).Where(c => c.Stage == CropStage.Ripe).Sum(c => c.Food)));
        }
    }

    /// <summary>Todo amanhecer a lavoura mostra o que o dia anterior fez com ela.</summary>
    private void StartDayOn(Building field, Crop crop)
    {
        switch (crop.Stage)
        {
            case CropStage.Tilled when !CanStillSow:
                // Terra revirada que não recebeu semente volta para o mato.
                Rest(crop);
                break;
            case CropStage.Growing when crop.SownDay < Time.Day:
                crop.Work = 0;
                Weigh(field, crop);
                if (Time.Day >= RipeDayFor(crop.SownDay))
                {
                    crop.Stage = CropStage.Ripe;
                    crop.Yield = crop.Food = HarvestFor(crop.Vigor);
                    crop.Pest = 0;
                }

                break;
            case CropStage.Ripe when Season is not Season.Autumn:
                var lost = Math.Min(crop.Food, Math.Max(1, crop.Yield * Rules.Fields.FrostPercent / 100));
                crop.Food -= lost;
                Change(field, crop, CropCause.Frost, -lost);
                if (crop.Food == 0)
                {
                    Rest(crop);
                    if (!OtherCrops(field).Any(c => c.Stage == CropStage.Ripe))
                    {
                        Report(new GameEvent(EventKind.CropLost, Time.TotalMinutes, Building: field.Kind, BuildingId: field.Id, Amount: HarvestedThisYear));
                    }
                }

                break;
        }
    }

    /// <summary>Soma e desconta do vigor o que aconteceu na véspera, uma causa por vez, para a tela poder contar.</summary>
    private void Weigh(Building field, Crop crop)
    {
        var rule = Rules.Fields;
        var wasCared = field.TendedDay >= Time.Day - 1;
        if (wasCared)
        {
            Change(field, crop, CropCause.Care, rule.CareGain);
        }
        else if (HasRainOn(Time.Day - 1))
        {
            Change(field, crop, CropCause.Weeds, -rule.WeedsLoss);
        }
        else
        {
            Change(field, crop, CropCause.Drought, -rule.DroughtLoss);
        }

        if (HasRainOn(Time.Day - 1) && Time.Day - 2 >= crop.SownDay && HasRainOn(Time.Day - 2))
        {
            Change(field, crop, CropCause.Flood, -(wasCared ? rule.FloodLoss / 2 : rule.FloodLoss));
        }

        if (CountOf(AnimalKind.Rabbit) >= rule.RabbitsFrom)
        {
            Change(field, crop, CropCause.Rabbits, -(wasCared ? rule.RabbitLoss / 2 : rule.RabbitLoss));
        }

        if (crop.Pest > 0)
        {
            Change(field, crop, CropCause.Pest, -Math.Max(1, crop.Pest * Rules.Consumption.Pest.LossPercent / 100));
        }
    }

    /// <summary>
    /// A praga chega a um canteiro só, ao amanhecer, e ainda não tirou nada: é o aviso. Catada todo dia, quase não pesa;
    /// largada, cresce e passa para os vizinhos.
    /// </summary>
    private void SpreadPest()
    {
        var rule = Rules.Consumption.Pest;
        var growing = _buildings.Where(b => b is { Kind: BuildingKind.Field, Crop: { Stage: CropStage.Growing } crop } && crop.SownDay < Time.Day).ToList();
        var sick = growing.Where(b => b.Crop!.Pest > 0).ToList();
        if (sick.Count == 0)
        {
            if (AreHearthsKnown && growing.Count >= rule.MinFields && Roll(Time.Day, PestRoll, 100) < rule.StartPercent)
            {
                var first = growing[Roll(Time.Day, PestRoll + 1, growing.Count)];
                first.Crop!.Pest = rule.Start;
                Report(new GameEvent(EventKind.PestFound, Time.TotalMinutes, Building: first.Kind, BuildingId: first.Id));
            }

            return;
        }

        foreach (var field in sick)
        {
            field.Crop!.Pest = Math.Min(100, field.Crop.Pest + rule.Growth);
        }

        // Quem pega hoje só passa adiante amanhã.
        var sources = sick.Where(b => b.Crop!.Pest >= rule.SpreadsFrom).ToList();
        foreach (var field in growing.Where(b => b.Crop!.Pest == 0 && sources.Exists(s => s.Position.DistanceTo(b.Position) <= rule.Reach)))
        {
            field.Crop!.Pest = rule.Start;
        }
    }

    private void Change(Building field, Crop crop, CropCause cause, int amount)
    {
        if (cause != CropCause.Frost)
        {
            var before = crop.Vigor;
            crop.Vigor = Math.Clamp(crop.Vigor + amount, Rules.Fields.MinVigor, 100);
            amount = crop.Vigor - before;
        }

        if (amount == 0)
        {
            return;
        }

        // Cada causa é notícia só na primeira vez do ano; as outras ficam na folha do canteiro.
        if (amount < 0 && !crop.NoteList.Exists(n => n.Cause == cause) && !OtherCrops(field).Any(c => c.NoteList.Exists(n => n.Cause == cause && n.Day >= crop.SownDay)))
        {
            Report(new GameEvent(EventKind.CropHurt, Time.TotalMinutes, Building: field.Kind, BuildingId: field.Id, Crop: cause, Amount: -amount));
        }

        crop.NoteList.Add(new CropNote(Time.Day, cause, amount));
    }

    /// <summary>Um aviso só para cada coisa que falta, com a soma do que está em risco em todos os canteiros.</summary>
    private IEnumerable<Alert> FieldWarnings() => LateFields()
        .GroupBy(a => (a.Farm, a.Cause))
        .Select(g => g.First() with { Amount = g.Sum(a => a.Amount), Target = g.Sum(a => a.Target) });

    /// <summary>Avisa enquanto ainda dá tempo: o dia da lavoura está acabando, ou a estação de cada trabalho.</summary>
    private IEnumerable<Alert> LateFields()
    {
        foreach (var field in _buildings.Where(b => b is { Kind: BuildingKind.Field, IsComplete: true }))
        {
            var crop = field.Crop!;
            var wait = WhyNoFarming(field);
            var isLate = crop.Stage switch
            {
                CropStage.Fallow or CropStage.Tilled => wait is null && !IsSowingTimeOn(Time.Day + 1),
                CropStage.Growing when NeedsPicking(crop) => true,
                CropStage.Growing => wait is null or FarmWait.Water && Time.Hour >= Rules.FreeTimeHour,
                _ => Season == Season.Winter || Time.Day == FirstDayOf(Season.Winter, Time.Day) - 1 || wait == FarmWait.Room,
            };
            if (isLate)
            {
                yield return new Alert(
                    AlertKind.FieldWaiting, Building: field.Kind, BuildingId: field.Id, Farm: TaskFor(crop), Amount: ExpectedHarvest(field), Target: WaterFor(field),
                    Cause: _priorities[Goal.Fields] == PriorityLevel.Stopped ? ShortageCause.Stopped
                        : wait is not null ? ShortageCause.NoSource
                        : WorkersOn(Goal.Fields) > 0 ? ShortageCause.BeingSolved
                        : ShortageCause.NoWorkers);
            }
        }

        bool IsSowingTimeOn(int day) => Rules.SeasonOf(day) < Season.Autumn && RipeDayFor(day) < FirstDayOf(Season.Winter, day) - 1;
    }
}
