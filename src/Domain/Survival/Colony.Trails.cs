using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Chão gasto pelos passos. <paramref name="IsTrail"/> diz se já virou caminho, e <paramref name="IsPaved"/>, se foi calçado com pedra.
/// <paramref name="Steps"/> conta os passos de hoje, e <paramref name="Traffic"/>, a média dos últimos dias, em décimos de passo; nula até o
/// primeiro amanhecer.
/// </summary>
public sealed record TrailCell(GridPosition Position, int Wear, bool IsTrail = false, bool IsPaved = false, int Steps = 0, int? Traffic = null);

/// <summary>O que o movimento fez de um caminho, do menos ao mais usado.</summary>
public enum TrailRank
{
    /// <summary>Terra batida, sem calçamento.</summary>
    Path,

    /// <summary>Calçado, mas com pouca gente passando.</summary>
    Lane,
    Street,
    Main,
}

/// <summary>
/// Trilhas: ninguém as constrói. Cada passo gasta o chão, o mato volta um pouco por dia, e onde passa muita gente
/// surge um caminho em que se anda mais depressa. Por isso os caminhos novos procuram as trilhas que já existem.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Um minuto de caminhada, em centésimos, para a trilha render frações de minuto.</summary>
    private const int StepUnitsPerMinute = 100;

    private readonly Dictionary<GridPosition, TrailCell> _ground = [];
    private bool _isFirstTrailKnown;

    /// <summary>Muda sempre que uma trilha surge ou some, para quem desenha saber quando refazer.</summary>
    public int TrailVersion { get; private set; }

    /// <summary>Muda no amanhecer em que alguma rua ganha ou perde importância.</summary>
    public int TrafficVersion { get; private set; }

    public IEnumerable<GridPosition> Trails => _ground.Values.Where(c => c.IsTrail).Select(c => c.Position);

    /// <summary>Se a trilha foi calçada: não some mais, e nela se anda ainda mais depressa.</summary>
    public bool IsPaved(GridPosition cell) => _ground.TryGetValue(cell, out var ground) && ground.IsPaved;

    /// <summary>Passos por dia na célula, na média dos últimos dias. Nulo se ainda não passou uma manhã.</summary>
    public float? TrafficOf(GridPosition cell) => _ground.GetValueOrDefault(cell)?.Traffic / 10f;

    /// <summary>A importância do caminho. Calçada sem medida, de partida antiga, conta como rua até o amanhecer. Nulo fora das trilhas.</summary>
    public TrailRank? RankOf(GridPosition cell) => _ground.TryGetValue(cell, out var ground) && ground.IsTrail ? RankOf(ground) : null;

    private TrailRank RankOf(TrailCell ground) =>
        !ground.IsPaved ? TrailRank.Path
        : ground.Traffic is not { } traffic ? TrailRank.Street
        : traffic >= Rules.Trails.MainSteps * 10 ? TrailRank.Main
        : traffic >= Rules.Trails.StreetSteps * 10 ? TrailRank.Street : TrailRank.Lane;

    public bool IsTrail(GridPosition cell) => _ground.TryGetValue(cell, out var ground) && ground.IsTrail;

    /// <summary>Parte já andada do passo atual, de 0 a 1, com a fração do minuto que ainda não terminou.</summary>
    public float StepProgress(Person person, float minuteFraction) =>
        person.StepTarget is not { } target ? 0f
        : Math.Clamp((person.StepElapsed + (IsFendingWolf(person) ? 0f : minuteFraction * StepUnitsPerMinute)) / StepLength(person.Position, target), 0f, 1f);

    private int StepLength(GridPosition from, GridPosition to)
    {
        var length = StepMinutes(from, to) * StepUnitsPerMinute;
        return IsTrail(from) && IsTrail(to)
            ? Math.Max(StepUnitsPerMinute, length * 100 / (IsPaved(from) && IsPaved(to) ? Rules.Pastimes.PavedSpeedPercent : Rules.Trails.SpeedPercent))
            : length;
    }

    /// <summary>
    /// Avança um minuto do passo. Nulo se ele ainda não terminou; senão, o que sobrou do minuto para o próximo.
    /// </summary>
    private int? FinishStep(Person person)
    {
        if (person.StepTarget is not { } target)
        {
            return 0;
        }

        person.StepElapsed += StepUnitsPerMinute;
        var leftover = person.StepElapsed - StepLength(person.Position, target);
        if (leftover < 0)
        {
            return null;
        }

        person.Position = target;
        person.StepTarget = null;
        person.StepElapsed = 0;
        WearGround(target);
        return leftover;
    }

    private static void KeepPace(Person person, int leftover)
    {
        if (person.StepTarget is not null)
        {
            person.StepElapsed = leftover;
        }
    }

    private void WearGround(GridPosition cell)
    {
        var ground = _ground.GetValueOrDefault(cell) ?? new TrailCell(cell, 0);
        var wear = Math.Min(ground.Wear + 1, Rules.Trails.MaxWear);
        var isNew = !ground.IsTrail && wear >= Rules.Trails.AppearsFrom && cell != Camp;
        _ground[cell] = ground with { Wear = wear, IsTrail = ground.IsTrail || isNew, Steps = ground.Steps + 1 };
        if (!isNew)
        {
            return;
        }

        TrailVersion++;
        if (!_isFirstTrailKnown && Trails.Count() >= Rules.Trails.NoticedFrom)
        {
            _isFirstTrailKnown = true;
            Report(new GameEvent(EventKind.TrailFormed, Time.TotalMinutes));
        }
    }

    /// <summary>Ao amanhecer, os passos da véspera entram na média, e o mato recupera parte do chão que ninguém pisou o bastante.</summary>
    private void RegrowGround()
    {
        if (Time.Minute != 0 || Time.Hour != Rules.NightEndHour)
        {
            return;
        }

        var isChanged = false;
        foreach (var ground in _ground.Values.ToList())
        {
            var traffic = ground.Traffic is { } known ? ((known * (Rules.Trails.TrafficDays - 1)) + (ground.Steps * 10)) / Rules.Trails.TrafficDays : ground.Steps * 10;
            if (ground.IsPaved)
            {
                var next = ground with { Steps = 0, Traffic = traffic };
                isChanged |= RankOf(next) != RankOf(ground);
                _ground[ground.Position] = next;
                continue;
            }

            var wear = ground.Wear * (100 - Rules.Trails.RegrowPercent) / 100;
            var isTrail = ground.IsTrail && wear >= Rules.Trails.FadesBelow;
            TrailVersion += ground.IsTrail && !isTrail ? 1 : 0;
            if (wear == 0)
            {
                _ground.Remove(ground.Position);
            }
            else
            {
                _ground[ground.Position] = new TrailCell(ground.Position, wear, isTrail, Traffic: traffic);
            }
        }

        TrafficVersion += isChanged ? 1 : 0;
    }
}
