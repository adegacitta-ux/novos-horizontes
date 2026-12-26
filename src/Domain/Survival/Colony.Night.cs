using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Lobos que rondam à noite. A fogueira acesa os mantém longe do acampamento e queima a madeira do estoque;
/// quem dorme na barraca está seguro, e quem tem uma lança os espanta.
/// </summary>
public sealed partial class Colony
{
    private const int WolfRoll = 900;

    /// <summary>Minutos que a última lenha ainda queima.</summary>
    public int FireFuel { get; private set; }

    /// <summary>Se o jogador já foi avisado dos lobos.</summary>
    public bool AreWolvesKnown => Time.TotalMinutes >= WolfNoticeMinute;

    /// <summary>A fogueira só gasta madeira depois do aviso dos lobos; antes disso fica sempre acesa.</summary>
    public bool IsFireLit => IsFireBuilt && !_isFireAbandoned && (!NeedsFirewood || FireFuel > 0);

    /// <summary>Madeira para manter a fogueira acesa por uma noite.</summary>
    public int FirewoodPerNight => FirewoodPerNightIn(Season);

    private bool NeedsFirewood => IsNight && Time.TotalMinutes >= WolfNoticeMinute;

    /// <summary>O aviso chega ao meio-dia da primeira noite com lobos.</summary>
    private long WolfNoticeMinute => ((Rules.Wolves.FirstDay - 1L) * GameTime.MinutesPerDay) + (GameTime.MinutesPerDay / 2);

    private int MinutesPerWoodIn(Season season) =>
        Math.Max(1, Rules.Wolves.MinutesPerWood * 100 / Rules.Seasons[season].FirewoodPercent);

    private int FirewoodPerNightIn(Season season) =>
        (int)Math.Ceiling((24 - Rules.NightStartHour + Rules.NightEndHour) * 60.0 / MinutesPerWoodIn(season));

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
        if (FreeWeapon(victim, AnimalKind.Wolf) is { } weapon)
        {
            weapon.HolderId = victim.Id;
            Wear(weapon, victim);
            Report(new GameEvent(EventKind.WolfScared, Time.TotalMinutes, victim.Id));
            return;
        }

        Hurt(victim, Rules.Animals[AnimalKind.Wolf].Bite);
        Report(new GameEvent(EventKind.WolfBite, Time.TotalMinutes, victim.Id));
    }

    private void Steal(Animal wolf)
    {
        wolf.IsLeaving = true;
        wolf.IsStalking = false;
        var stolen = Math.Min(_stock[ResourceKind.Food], Rules.Wolves.FoodStolen);
        TakeFromStock(ResourceKind.Food, stolen, StockFlow.Wolves);
        Report(new GameEvent(EventKind.WolfStole, Time.TotalMinutes, Amount: stolen));
    }
}
