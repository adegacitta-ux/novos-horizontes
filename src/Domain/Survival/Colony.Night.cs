using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Lobos que rondam à noite. A fogueira acesa os mantém longe do acampamento e queima a madeira do estoque;
/// quem dorme na barraca está seguro, e uma lança ajuda a afastá-los, sem ser garantia.
/// </summary>
public sealed partial class Colony
{
    private const int WolfRoll = 900;

    /// <summary>A quantas células um lobo já é um perigo para quem está na rua.</summary>
    private const int NearWolf = 6;

    /// <summary>A que distância outra pessoa, ou outro lobo, pesa no confronto, e quantas pessoas contam.</summary>
    private const int CompanyDistance = 3;
    private const int MostCompany = 2;

    /// <summary>Minutos que a última lenha ainda queima.</summary>
    public int FireFuel { get; private set; }

    /// <summary>Se o jogador já foi avisado dos lobos.</summary>
    public bool AreWolvesKnown => Time.TotalMinutes >= WolfNoticeMinute;

    /// <summary>A fogueira consome lenha durante todas as noites, desde a primeira vez que é acesa.</summary>
    public bool IsFireLit => IsFireBuilt && !_isFireAbandoned && (!NeedsFirewood || FireFuel > 0);

    /// <summary>Madeira para manter a fogueira acesa por uma noite.</summary>
    public int FirewoodPerNight => FirewoodPerNightIn(Season);

    private bool NeedsFirewood => IsNight;

    /// <summary>O aviso chega ao meio-dia da primeira noite com lobos.</summary>
    private long WolfNoticeMinute => ((Rules.Wolves.FirstDay - 1L) * GameTime.MinutesPerDay) + (GameTime.MinutesPerDay / 2);

    private int MinutesPerWoodIn(Season season) =>
        Math.Max(1, Rules.Wolves.MinutesPerWood * 100 / Rules.Seasons[season].FirewoodPercent);

    private int FirewoodPerNightIn(Season season) =>
        (int)Math.Ceiling((24 - Rules.NightStartHour + Rules.NightEndHour) * 60.0 / MinutesPerWoodIn(season));

    /// <summary>Se há um lobo rondando perto de alguém que está fora de casa.</summary>
    public bool IsWolfNearSomeone => _animals.Exists(a => a is { Kind: AnimalKind.Wolf, IsLeaving: false }
        && _people.Exists(p => p.IsAlive && !IsSheltered(p) && p.Position.DistanceTo(a.Position) <= NearWolf));

    private void UpdateNight()
    {
        if (Time.TotalMinutes == WolfNoticeMinute)
        {
            Report(new GameEvent(EventKind.WolvesAnnounced, Time.TotalMinutes));
        }

        FindFirstTracks();
        LightTorches();
        FeedFire();
        if (Time.Hour == Rules.Wolves.DepartHour && Time.Minute == 0 && DoWolvesComeOn(Time.Day))
        {
            CallWolves();
        }

        foreach (var wolf in _animals.Where(a => a.Kind == AnimalKind.Wolf).ToList())
        {
            // Ao amanhecer a decisão é imediata: nenhum lobo continua escolhendo vítimas durante o dia.
            if (!IsNight)
            {
                wolf.IsLeaving = true;
                wolf.IsStalking = false;
            }

            Prowl(wolf);
        }
    }

    private void FeedFire()
    {
        if (!NeedsFirewood || !IsFireBuilt)
        {
            return;
        }

        var isBurning = FireFuel > 0;
        FireFuel = Math.Max(0, FireFuel - 1);
        if (FireFuel == 0 && _stock[ResourceKind.Wood] > 0)
        {
            TakeFromStock(ResourceKind.Wood, 1, StockFlow.Campfire);
            FireFuel = MinutesPerWoodIn(Season);
        }

        // Avisa quando a lenha acaba ou quando a noite já começa sem ela.
        var isDusk = Time.Minute == 0 && Time.Hour == Rules.NightStartHour;
        if (FireFuel == 0 && (isBurning || isDusk))
        {
            Report(new GameEvent(EventKind.FireWentOut, Time.TotalMinutes));
        }
    }

    /// <summary>O sorteio depende só do dia, e por isso as pegadas avisam de verdade.</summary>
    private bool DoWolvesComeOn(int day) =>
        day == Rules.Wolves.FirstDay
        || (day > Rules.Wolves.FirstDay && Roll(day, WolfRoll, 100) < Rules.Seasons[SeasonOf(day)].WolfPercent);

    private void Prowl(Animal wolf)
    {
        if (!FinishStep(wolf, StepMinutesOf(wolf)))
        {
            return;
        }

        if (wolf.IsLeaving || !IsNight)
        {
            // Quem foi espantado corre; quem só vê amanhecer volta andando.
            var isCalm = !wolf.IsLeaving || wolf.IsStalking;
            wolf.IsLeaving = true;
            if (!Track(wolf, p => p == wolf.Home, isCalm))
            {
                _animals.Remove(wolf);
            }

            return;
        }

        var victim = _people
            .Where(p => p.IsAlive && !IsSheltered(p) && !IsProtected(p.Position))
            .MinBy(p => p.Position.DistanceTo(wolf.Position));
        if (FollowPack(wolf, victim))
        {
            return;
        }

        if (victim is not null)
        {
            if (victim.Position.DistanceTo(wolf.Position) <= 1)
            {
                Attack(wolf, victim);
            }
            else
            {
                wolf.IsLeaving = !Track(
                    wolf, p => p.DistanceTo(victim.Position) <= 1, victim.Position.DistanceTo(wolf.Position) > ChargeDistance);
            }
        }
        else if (ExposedPen(wolf) is { } pen)
        {
            if (IsScaredByWatch(wolf, pen))
            {
                return;
            }

            if (DistanceTo(pen, wolf.Position) <= 1)
            {
                Raid(wolf, pen);
            }
            else
            {
                wolf.IsLeaving = !Track(wolf, p => DistanceTo(pen, p) <= 1, isStalking: true);
            }
        }
        else if (!IsFireLit && _stock[ResourceKind.Food] > 0)
        {
            if (wolf.Position.DistanceTo(StoragePosition) <= 1)
            {
                Steal(wolf);
            }
            else
            {
                wolf.IsLeaving = !Track(wolf, p => p.DistanceTo(StoragePosition) <= 1, isStalking: true);
            }
        }
        else
        {
            Circle(wolf);
        }
    }

    private bool IsProtected(GridPosition cell) => (IsFireLit && cell.DistanceTo(Camp) <= Rules.Wolves.FireRadius)
        || _buildings.Exists(b => cell.DistanceTo(b.Position) <= Rules.Torches.Radius && IsTorchLit(b));

    private void Attack(Animal wolf, Person victim)
    {
        wolf.IsLeaving = true;
        wolf.IsStalking = false;
        var weapon = FreeWeapon(victim, AnimalKind.Wolf);
        if (weapon is not null)
        {
            var odds = SpearOdds(victim);
            Wear(weapon, victim);
            victim.FoughtAt = Time.TotalMinutes;
            if (Roll((int)Time.TotalMinutes, WolfRoll + 10 + (wolf.Id % 50), 100) < odds)
            {
                Report(new GameEvent(EventKind.WolfScared, Time.TotalMinutes, victim.Id));
                return;
            }
        }

        // Mesmo quando não basta, a lança mantém o lobo a distância, e a mordida é menor.
        Hurt(victim, Rules.Animals[AnimalKind.Wolf].Bite * (weapon is null ? 100 : Rules.Wolves.SpearBitePercent) / 100);
        Report(new GameEvent(EventKind.WolfBite, Time.TotalMinutes, victim.Id, Tool: weapon?.Kind));
    }

    /// <summary>
    /// De cada cem lobos que atacam, quantos a lança desta pessoa faz recuar agora. Gente por perto e conhecer o caminho
    /// deles ajudam; a fome do inverno e a matilha junta atrapalham. Nunca é certeza.
    /// </summary>
    public int SpearOdds(Person person)
    {
        var rule = Rules.Wolves;
        var company = _people.Count(p => p != person && p.IsAlive && CanWork(p) && p.Position.DistanceTo(person.Position) <= CompanyDistance);
        var pack = _animals.Count(a => a is { Kind: AnimalKind.Wolf, IsLeaving: false } && a.Position.DistanceTo(person.Position) <= CompanyDistance);
        var odds = rule.SpearPercent + (Math.Min(company, MostCompany) * rule.CompanyGain) + (KnowsWolfTrail(person) ? rule.TrailGain : 0)
            - (Season == Season.Winter ? rule.HungerLoss : 0) - (pack > 0 ? rule.PackLoss : 0);
        return Math.Clamp(odds, 10, 95);
    }

    /// <summary>Se a pessoa está de frente para um lobo, com a lança: por uns minutos ela não anda nem trabalha.</summary>
    public bool IsFendingWolf(Person person) => person.IsAlive && Time.TotalMinutes - person.FoughtAt < Rules.Wolves.FendMinutes;

    private void Steal(Animal wolf)
    {
        wolf.IsLeaving = true;
        wolf.IsStalking = false;
        var stolen = Math.Min(_stock[ResourceKind.Food], Rules.Wolves.FoodStolen);
        TakeFromStock(ResourceKind.Food, stolen, StockFlow.Wolves);
        Report(new GameEvent(EventKind.WolfStole, Time.TotalMinutes, Amount: stolen));
    }
}
