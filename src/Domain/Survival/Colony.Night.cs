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
    public bool IsFireLit => IsFireBuilt && (!NeedsFirewood || FireFuel > 0);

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

        LightTorches();
        FeedFire();
        if (Time.Hour == Rules.Wolves.ArrivalHour && Time.Minute == 0 && DoWolvesCome())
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

    private bool DoWolvesCome() =>
        Time.Day == Rules.Wolves.FirstDay
        || (Time.Day > Rules.Wolves.FirstDay && Roll(Time.Day, WolfRoll, 100) < SeasonRule.WolfPercent);

    private void CallWolves()
    {
        var dens = Map.Positions()
            .Where(p => Map.GetTerrain(p) == TerrainType.Forest && p.DistanceTo(Camp) > Rules.Wolves.FireRadius + 2)
            .ToList();
        if (dens.Count == 0)
        {
            return;
        }

        var den = dens[Roll(Time.Day, WolfRoll + 1, dens.Count)];
        for (var i = 0; i < Rules.Wolves.PackSize; i++)
        {
            AddAnimal(AnimalKind.Wolf, den);
        }

        Report(new GameEvent(EventKind.WolvesCame, Time.TotalMinutes, Animal: AnimalKind.Wolf));
    }

    private void Prowl(Animal wolf)
    {
        if (!FinishStep(wolf, Rules.Animals[AnimalKind.Wolf].StepMinutes))
        {
            return;
        }

        if (wolf.IsLeaving || !IsNight)
        {
            wolf.IsLeaving = true;
            if (!StepTowards(wolf, p => p == wolf.Home))
            {
                _animals.Remove(wolf);
            }

            return;
        }

        var victim = _people
            .Where(p => p.IsAlive && !IsSheltered(p) && !IsProtected(p.Position))
            .MinBy(p => p.Position.DistanceTo(wolf.Position));
        if (victim is not null)
        {
            if (victim.Position.DistanceTo(wolf.Position) <= 1)
            {
                Attack(wolf, victim);
            }
            else
            {
                wolf.IsLeaving = !StepTowards(wolf, p => p.DistanceTo(victim.Position) <= 1);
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
                wolf.IsLeaving = !StepTowards(wolf, p => DistanceTo(pen, p) <= 1);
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
                wolf.IsLeaving = !StepTowards(wolf, p => p.DistanceTo(StoragePosition) <= 1);
            }
        }
        else
        {
            Circle(wolf);
        }
    }

    /// <summary>Com a fogueira acesa, os lobos rodeiam o acampamento na beira da luz.</summary>
    private void Circle(Animal wolf)
    {
        var distance = wolf.Position.DistanceTo(Camp);
        var ring = Rules.Wolves.FireRadius + 1;
        if (distance > ring + 1)
        {
            StepTowards(wolf, p => p.DistanceTo(Camp) <= ring);
            return;
        }

        var way = Roll((int)Time.TotalMinutes, WolfRoll + 10 + wolf.Id, 18);
        var next = new GridPosition(wolf.Position.X + (way % 3) - 1, wolf.Position.Y + (way / 3) - 1);
        if (way < 9 && next != wolf.Position && !IsProtected(next) && Pathfinder.CanStep(Map, wolf.Position, next))
        {
            wolf.StepTarget = next;
        }
    }

    private bool IsProtected(GridPosition cell) => (IsFireLit && cell.DistanceTo(Camp) <= Rules.Wolves.FireRadius)
        || _buildings.Exists(b => cell.DistanceTo(b.Position) <= Rules.Torches.Radius && IsTorchLit(b));

    private void Attack(Animal wolf, Person victim)
    {
        wolf.IsLeaving = true;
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
        var stolen = Math.Min(_stock[ResourceKind.Food], Rules.Wolves.FoodStolen);
        TakeFromStock(ResourceKind.Food, stolen, StockFlow.Wolves);
        Report(new GameEvent(EventKind.WolfStole, Time.TotalMinutes, Amount: stolen));
    }
}
