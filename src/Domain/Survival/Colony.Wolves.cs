using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Quão novas são as pegadas dos lobos.</summary>
public enum TrackAge
{
    /// <summary>Estão por perto e vêm nesta noite.</summary>
    Fresh,

    /// <summary>Ficaram de uma noite passada; hoje eles não vêm.</summary>
    Old,
}

/// <summary>
/// De onde os lobos vêm e por onde passam: uma toca longe do acampamento, sempre a mesma, e um caminho que se repete.
/// Nada disso é guardado na partida, porque sai do mapa, do acampamento e das construções.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Células além da beira da luz em que os lobos rondam.</summary>
    private const int ProwlDepth = 2;

    /// <summary>A esta distância de quem está exposto, o lobo deixa de andar e corre.</summary>
    private const int ChargeDistance = 5;

    /// <summary>Distância em que a matilha se mantém junta.</summary>
    private const int PackReach = 2;

    private static readonly GridPosition[] Bearings =
        [new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1), new(0, -1), new(1, -1)];

    private (GridPosition Camp, int Day, int Buildings) _trailKey = (default, -1, -1);
    private IReadOnlyList<GridPosition> _wolfTrail = [];

    /// <summary>Beira da luz da fogueira, até onde o caminho vai.</summary>
    private int WolfRing => Rules.Wolves.FireRadius + 1;

    /// <summary>Pegadas à vista agora, se houver.</summary>
    public TrackAge? WolfTracks
    {
        get
        {
            if (Mission == MissionStage.Landing || Time.TotalMinutes < FirstTracksMinute)
            {
                return null;
            }

            // Até amanhecer ainda vale a noite que começou ontem.
            var day = Time.Hour < Rules.NightEndHour ? Time.Day - 1 : Time.Day;
            return DoWolvesComeOn(day) ? TrackAge.Fresh
                : day < Rules.Wolves.FirstDay || DoWolvesComeOn(day - 1) ? TrackAge.Old : null;
        }
    }

    /// <summary>As primeiras pegadas aparecem ao meio-dia da véspera da primeira visita.</summary>
    private long FirstTracksMinute => WolfNoticeMinute - GameTime.MinutesPerDay;

    /// <summary>Da toca até a beira da luz da fogueira.</summary>
    public IReadOnlyList<GridPosition> WolfTrail
    {
        get
        {
            var key = (Camp, Time.Day, _buildings.Count);
            if (key != _trailKey)
            {
                _trailKey = key;
                _wolfTrail = FindWolfDen() is { } den
                    && Pathfinder.Find(Map, den, p => p.DistanceTo(Camp) <= WolfRing, isAvoided: IsShunned) is { } path ? [den, .. path] : [];
            }

            return _wolfTrail;
        }
    }

    /// <summary>
    /// O canto de terra firme mais longe do acampamento, a pé, com mata ou serra ao lado para se esconder.
    /// Um lugar construído, ou perto de uma construção, não serve.
    /// </summary>
    private GridPosition? FindWolfDen()
    {
        var steps = StepsFrom(Camp);
        return Map.Positions()
            .Where(p => steps.ContainsKey(p) && Map.GetTerrain(p) is TerrainType.Grass or TerrainType.Forest
                && Bearings.Any(d => new GridPosition(p.X + d.X, p.Y + d.Y) is var near && Map.Contains(near)
                    && Map.GetTerrain(near) is TerrainType.Forest or TerrainType.Rock)
                && NodeAt(p) is null && !_buildings.Exists(b => DistanceTo(b, p) <= PackReach))
            .OrderByDescending(p => steps[p])
            .Select(p => (GridPosition?)p)
            .FirstOrDefault();
    }

    private Dictionary<GridPosition, int> StepsFrom(GridPosition start)
    {
        var steps = new Dictionary<GridPosition, int> { [start] = 0 };
        var frontier = new Queue<GridPosition>([start]);
        while (frontier.TryDequeue(out var cell))
        {
            foreach (var way in Bearings)
            {
                var next = new GridPosition(cell.X + way.X, cell.Y + way.Y);
                if (Pathfinder.CanStep(Map, cell, next) && steps.TryAdd(next, steps[cell] + 1))
                {
                    frontier.Enqueue(next);
                }
            }
        }

        return steps;
    }

    /// <summary>Quem mais entende da natureza acha as primeiras pegadas e avisa os outros.</summary>
    private void FindFirstTracks()
    {
        if (Time.TotalMinutes != FirstTracksMinute || WolfTracks is null || WolfTrail.Count == 0)
        {
            return;
        }

        var finder = _people.Where(p => p.IsAlive && CanWork(p))
            .OrderByDescending(p => p.Id != Founder.Id)
            .ThenByDescending(p => p.Aptitudes.GetValueOrDefault(SkillKind.Nature))
            .FirstOrDefault();
        Report(new GameEvent(EventKind.WolfTracksFound, Time.TotalMinutes, finder?.Id, Animal: AnimalKind.Wolf));
    }

    /// <summary>A matilha sai da toca ao anoitecer e vem andando.</summary>
    private void CallWolves()
    {
        if (WolfTrail.Count == 0)
        {
            return;
        }

        var den = WolfTrail[0];
        for (var i = 0; i < Rules.Wolves.PackSize; i++)
        {
            var wolf = AddAnimal(AnimalKind.Wolf, den);
            wolf.Position = i == 0 ? den : FreeCellBy(den);
        }

        Report(new GameEvent(EventKind.WolvesCame, Time.TotalMinutes, Animal: AnimalKind.Wolf));
    }

    private GridPosition FreeCellBy(GridPosition den) => Bearings
        .Select(d => new GridPosition(den.X + d.X, den.Y + d.Y))
        .Where(p => Pathfinder.CanStep(Map, den, p) && !WolfTrail.Contains(p) && !_animals.Exists(a => a.Kind == AnimalKind.Wolf && a.Position == p))
        .Append(den)
        .First();

    /// <summary>Minutos que o bicho leva para atravessar uma célula agora.</summary>
    public int StepMinutesOf(Animal animal) => animal.FleeTarget is not null ? FleeStepMinutes
        : animal.IsStalking ? Rules.Wolves.StalkStepMinutes : Rules.Animals[animal.Kind].StepMinutes;

    /// <summary>Onde o lobo não pisa se puder dar a volta: na luz e nas construções.</summary>
    private bool IsShunned(GridPosition cell) => IsProtected(cell) || BuildingAt(cell) is not null;

    /// <summary>
    /// Um passo do lobo, sem entrar na luz e sem pisar em outro da matilha: quem vem atrás espera a vez.
    /// Falso se já chegou ou se não há como chegar.
    /// </summary>
    private bool Track(Animal wolf, Func<GridPosition, bool> isGoal, bool isStalking)
    {
        if (Pathfinder.Find(Map, wolf.Position, p => isGoal(p) && !IsProtected(p), isAvoided: IsShunned) is not { Count: > 0 } path
            || (IsProtected(path[0]) && !IsProtected(wolf.Position)))
        {
            return false;
        }

        if (!IsTakenByPack(wolf, path[0]))
        {
            wolf.IsStalking = isStalking;
            wolf.StepTarget = path[0];
        }

        return true;
    }

    /// <summary>Só quem vem atrás cede o lugar, e só a quem vai para o mesmo lado, para ninguém travar o caminho.</summary>
    private bool IsTakenByPack(Animal wolf, GridPosition cell) => _animals.Exists(
        a => a.Kind == AnimalKind.Wolf && a.Id < wolf.Id && a.IsLeaving == wolf.IsLeaving && (a.Position == cell || a.StepTarget == cell));

    /// <summary>
    /// Sem ninguém exposto por perto, quem não vai na frente segue quem vai, e a matilha usa um caminho só.
    /// Falso quando o lobo decide por si.
    /// </summary>
    private bool FollowPack(Animal wolf, Person? victim)
    {
        var lead = _animals.First(a => a.Kind == AnimalKind.Wolf && (a == wolf || !a.IsLeaving));
        if (lead == wolf || (victim is not null && victim.Position.DistanceTo(wolf.Position) <= ChargeDistance))
        {
            return false;
        }

        var isRoundCamp = wolf.Position.DistanceTo(Camp) <= WolfRing + ProwlDepth;
        if (lead.Position.DistanceTo(wolf.Position) > (isRoundCamp ? PackReach : 1))
        {
            return Track(wolf, p => p.DistanceTo(lead.Position) <= 1, isStalking: true);
        }

        return !isRoundCamp;
    }

    /// <summary>
    /// Com a fogueira acesa, a matilha ronda junta na beira da luz: dá a volta em um sentido, para, observa e segue.
    /// </summary>
    private void Circle(Animal wolf)
    {
        if (wolf.Position.DistanceTo(Camp) > WolfRing + ProwlDepth)
        {
            Track(wolf, p => p.DistanceTo(Camp) <= WolfRing, isStalking: true);
            return;
        }

        // Quem vai na frente espera os que ficaram para trás.
        if (_animals.Exists(a => a.Kind == AnimalKind.Wolf && !a.IsLeaving && a.Position.DistanceTo(wolf.Position) > PackReach))
        {
            return;
        }

        // A matilha inteira decide junta: o sentido vale por uma hora, e a parada, por vinte minutos.
        var minute = (int)Time.TotalMinutes;
        if (Roll(minute / 20, WolfRoll + 2, 100) < Rules.Wolves.WatchPercent)
        {
            return;
        }

        var turn = Roll(minute / 60, WolfRoll + 3, 2) == 0 ? 1 : -1;
        var (x, y) = (wolf.Position.X - Camp.X, wolf.Position.Y - Camp.Y);
        var next = Bearings
            .Where(d => turn * ((x * d.Y) - (y * d.X)) > 0)
            .OrderByDescending(d => turn * ((x * d.Y) - (y * d.X)))
            .Select(d => new GridPosition(wolf.Position.X + d.X, wolf.Position.Y + d.Y))
            .Where(p => p.DistanceTo(Camp) is var far && far >= WolfRing && far <= WolfRing + ProwlDepth
                && Pathfinder.CanStep(Map, wolf.Position, p) && !IsShunned(p)
                && !_animals.Exists(a => a != wolf && a.Kind == AnimalKind.Wolf && (a.Position == p || a.StepTarget == p)))
            .Select(p => (GridPosition?)p)
            .FirstOrDefault();
        if (next is not null)
        {
            wolf.IsStalking = true;
            wolf.StepTarget = next;
        }
    }
}
