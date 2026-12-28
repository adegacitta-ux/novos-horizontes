using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O que a vila grande gasta a mais. Quando já não cabem todos em volta da fogueira, cada casa passa a ter o seu fogo; dias
/// depois, a roupa de pele começa a puir. As duas coisas avisam antes de pesar.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Dias entre um aviso de casa sem fogo e outro.</summary>
    private const int DaysBetweenHearthNews = 4;

    private const int ClothesRoll = 3100;

    /// <summary>O dia em que a vila soube do fogo em cada casa; nulo antes disso.</summary>
    private int? _hearthsDay;

    /// <summary>O dia em que as roupas passaram a gastar; nulo antes disso.</summary>
    private int? _clothesDay;

    /// <summary>Se a vila já sabe que uma fogueira só não chega para todos.</summary>
    public bool AreHearthsKnown => _hearthsDay is not null;

    /// <summary>O primeiro dia em que as casas gastam lenha; nulo se a vila ainda cabe em volta da fogueira.</summary>
    public int? HearthsFromDay => _hearthsDay + Rules.Consumption.Hearths.WarnDays;

    /// <summary>Se as roupas de pele já gastam.</summary>
    public bool AreClothesWearing => _clothesDay is not null;

    /// <summary>A noite de agora ou, de dia, a que passou, contada pelo dia em que começou.</summary>
    private int LastNight => Time.Hour >= Rules.NightStartHour ? Time.Day : Time.Day - 1;

    /// <summary>Se a noite de agora, ou a que passou, já foi de cada casa com o seu fogo.</summary>
    private bool HaveHearthsStarted => LastNight >= HearthsFromDay;

    /// <summary>Madeira para o fogo de todas as casas por uma noite; zero enquanto a vila cabe em volta da fogueira.</summary>
    public int HearthWoodPerNight => HearthWoodIn(Season);

    /// <summary>Madeira para a fogueira e para as casas por uma noite.</summary>
    public int WoodPerNight => FirewoodPerNight + HearthWoodPerNight;

    /// <summary>O que a noite de hoje pede. Nos dias de aviso, só a fogueira.</summary>
    public int WoodForTonight => Time.Day >= HearthsFromDay ? WoodPerNight : FirewoodPerNight;

    /// <summary>Quantas casas ficariam sem fogo esta noite com a madeira de agora.</summary>
    public int HomesWithoutWoodTonight
    {
        get
        {
            if (!(Time.Day >= HearthsFromDay))
            {
                return 0;
            }

            var left = Math.Max(0, _stock[ResourceKind.Wood] - FirewoodPerNight);
            var dark = 0;
            foreach (var home in HomesByNeed())
            {
                var cost = HearthWoodFor(home, Season);
                if (left >= cost)
                {
                    left -= cost;
                }
                else if (home.Wood < cost)
                {
                    dark++;
                }
            }

            return dark;
        }
    }

    /// <summary>Madeira que o fogo desta casa gasta em uma noite da estação.</summary>
    public int HearthWoodFor(Building home, Season season)
    {
        var rule = Rules.Consumption.Hearths;
        return ((rule.WoodPerNight[season] * rule.WoodPercent[home.Stage]) + 99) / 100;
    }

    /// <summary>Se faltou lenha para o fogo desta casa na noite de agora ou na que passou.</summary>
    public bool IsDark(Building home) => home.DarkDay > 0 && home.DarkDay == LastNight;

    /// <summary>Se o fogo desta casa está aceso agora, com a lenha dela.</summary>
    public bool IsHearthBurning(Building home) =>
        IsNight && HaveHearthsStarted && !IsDark(home) && HearthWoodFor(home, Season) > 0 && IsLivedIn(home);

    /// <summary>Se a pessoa mora em uma casa que ficou sem fogo.</summary>
    public bool IsHomeDark(Person person) => TentOf(person) is { } home && IsDark(home);

    /// <summary>A roupa de pele que é da pessoa.</summary>
    public Tool? CoatOf(Person person) => _tools.Find(t => t.HolderId == person.Id && Rules.Tools[t.Kind].IsClothing);

    /// <summary>As roupas em uso que pedem remendo.</summary>
    private IEnumerable<Tool> WornCoats => _tools.Where(t => Rules.Tools[t.Kind].IsClothing && t.HolderId is not null && t.MendWork == 0 && NeedsMending(t));

    private int HearthWoodIn(Season season) =>
        AreHearthsKnown ? _buildings.Where(IsLivedIn).Sum(b => HearthWoodFor(b, season)) : 0;

    private bool IsLivedIn(Building home) => home is { Kind: BuildingKind.Tent, IsComplete: true } && _people.Exists(p => p.IsAlive && TentOf(p) == home);

    /// <summary>As casas com gente, primeiro a de quem menos aguenta o frio: crianças, doentes e quem já está gelado.</summary>
    private IEnumerable<Building> HomesByNeed() => FromFrailest(_people.Where(p => p.IsAlive))
        .Select(TentOf).OfType<Building>().Where(b => b.IsComplete).Distinct();

    private void UpdateHearths()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        if (_hearthsDay is null && Time.Hour == Rules.NightEndHour && IsBiggerThanCircle)
        {
            _hearthsDay = Time.Day;
            Report(new GameEvent(EventKind.HearthsLearned, Time.TotalMinutes, Amount: HearthsFromDay!.Value));
        }

        if (!IsNight || !HaveHearthsStarted)
        {
            return;
        }

        // No começo da noite todas acendem; depois, só as que ficaram no escuro, se aparecer lenha.
        var isDusk = Time.Hour == Rules.NightStartHour;
        var dark = new List<Building>();
        foreach (var home in HomesByNeed().Where(b => isDusk || IsDark(b)).ToList())
        {
            if (LightHearth(home))
            {
                home.DarkDay = 0;
            }
            else
            {
                home.DarkDay = LastNight;
                dark.Add(home);
            }
        }

        if (isDusk && dark.Count > 0
            && _events.FindLast(e => e.Kind == EventKind.HearthsOut) is var last
            && (last is null || Time.TotalMinutes - last.Minute >= DaysBetweenHearthNews * GameTime.MinutesPerDay))
        {
            Report(new GameEvent(EventKind.HearthsOut, Time.TotalMinutes, dark[0].OwnerId, Amount: dark.Count, BuildingId: dark[0].Id));
        }
    }

    /// <summary>Primeiro a madeira do grupo, sem tocar na da fogueira; depois, a que a casa comprou.</summary>
    private bool LightHearth(Building home)
    {
        var cost = HearthWoodFor(home, Season);
        if (_stock[ResourceKind.Wood] - CampfireWoodLeft >= cost)
        {
            TakeFromStock(ResourceKind.Wood, cost, StockFlow.Hearths);
            return true;
        }

        if (home.Wood < cost)
        {
            return cost == 0;
        }

        home.Wood -= cost;
        return true;
    }

    /// <summary>O que a fogueira ainda vai queimar até amanhecer.</summary>
    private int CampfireWoodLeft
    {
        get
        {
            var hours = Time.Hour >= Rules.NightStartHour ? 24 - Time.Hour + Rules.NightEndHour : Rules.NightEndHour - Time.Hour;
            return (int)Math.Ceiling(Math.Max(0, (hours * MinutesPerHour) - FireFuel) / (double)MinutesPerWoodIn(Season));
        }
    }

    private void UpdateClothes()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        var rule = Rules.Consumption.Clothes;
        if (_clothesDay is null)
        {
            if (Time.Hour == Rules.NightEndHour && Time.Day >= _hearthsDay + rule.DaysAfterHearths)
            {
                StartWearingClothes();
            }

            return;
        }

        foreach (var person in _people.Where(p => p.IsAlive && !IsSheltered(p)).ToList())
        {
            var wear = (IsRaining ? rule.WearWet : 0)
                + (person.Order is { Kind: not (OrderKind.Move or OrderKind.Rest or OrderKind.Pastime) } ? rule.WearWorking : 0);
            if (wear == 0 || CoatOf(person) is not { } coat)
            {
                continue;
            }

            coat.UsesLeft -= wear;
            if (coat.UsesLeft <= 0)
            {
                _tools.Remove(coat);
                Report(new GameEvent(EventKind.ToolBroke, Time.TotalMinutes, person.Id, Tool: coat.Kind));
            }
        }
    }

    /// <summary>Cada roupa já tem uma idade diferente, para não puírem todas na mesma semana.</summary>
    private void StartWearingClothes()
    {
        _clothesDay = Time.Day;
        foreach (var coat in _tools.Where(t => Rules.Tools[t.Kind].IsClothing))
        {
            coat.UsesLeft = Rules.Tools[coat.Kind].Uses * (Rules.Mending.BelowPercent + 5 + Roll(coat.Id, ClothesRoll, 95 - Rules.Mending.BelowPercent)) / 100;
        }

        Report(new GameEvent(EventKind.ClothesLearned, Time.TotalMinutes));
    }

    private IEnumerable<Alert> ClothesWarnings()
    {
        var bare = WornCoats.Count(t => t.UsesLeft * 100 < Rules.Tools[t.Kind].Uses * Rules.Consumption.Clothes.AlertBelowPercent);
        if (bare > 0)
        {
            yield return new Alert(
                AlertKind.ClothesWorn, Tool: ToolKind.Coat, Amount: bare,
                Cause: _priorities[Goal.Works] == PriorityLevel.Stopped ? ShortageCause.Stopped
                    : !HasWorkbench || _stock[ResourceKind.Hide] < Rules.Consumption.Clothes.MendHides ? ShortageCause.NoSource
                    : _people.Exists(p => ToolBeingMendedBy(p) is { } tool && Rules.Tools[tool.Kind].IsClothing) ? ShortageCause.BeingSolved
                    : ShortageCause.NoWorkers);
        }
    }
}
