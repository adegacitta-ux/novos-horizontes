using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Conhecimento do território: ver um lugar é só o começo (ver Colony.Exploration.cs), e o que se conquista é conhecê-lo. O grau sobe só com o
/// trabalho feito ali. Quem conhece bem rende um pouco mais, percebe antes o que está acabando e ensina levando junto. O que
/// está na Crônica ajuda quem vem depois, mas não substitui ter ido; e um lugar pode ser esquecido.
/// </summary>
public sealed partial class Colony
{
    private const int LorePerMinute = 100;
    private const int LessonTurnRoll = 6200;

    private readonly Dictionary<PlaceKind, int> _placeNotices = [];

    /// <summary>As matas e os pontos de pesca já vistos e, depois das primeiras pegadas, a trilha dos lobos, do mais perto do acampamento ao mais longe.</summary>
    public IReadOnlyList<IslandPlace> Places
    {
        get
        {
            EnsureForests();
            return
            [
                .. _forests.Where(f => f.Trees.Exists(t => IsRevealed(t.Position))).Select(f => new IslandPlace(PlaceKind.Forest, f.Anchor))
                    .Concat(_nodes.Where(n => n.Kind == NodeKind.FishSpot && IsRevealed(n.Position)).Select(n => new IslandPlace(PlaceKind.Shoal, n.Position)))
                    .Concat(WolfTrailPlace is { } trail ? [trail] : [])
                    .OrderBy(p => p.Position.DistanceTo(Camp)).ThenBy(p => p.Position.Y).ThenBy(p => p.Position.X),
            ];
        }
    }

    /// <summary>O lugar a que a fonte pertence; nulo para arbusto, pedra e água, que todos conhecem desde o primeiro dia.</summary>
    public IslandPlace? PlaceOf(ResourceNode node) =>
        node.Kind == NodeKind.FishSpot ? new IslandPlace(PlaceKind.Shoal, node.Position)
        : RegionOf(node) is { } region ? new IslandPlace(PlaceKind.Forest, region.Anchor) : null;

    public PlaceGrade GradeOf(Person person, IslandPlace place) =>
        person.Lore.GetValueOrDefault(place.Position) is var lore && lore >= LoreToKnow(place.Kind) ? PlaceGrade.Known
        : lore >= Rules.Places.VisitedMinutes * LorePerMinute ? PlaceGrade.Visited : PlaceGrade.Never;

    /// <summary>De 0 a 100, quanto falta para a pessoa conhecer bem o lugar.</summary>
    public int LorePercent(Person person, IslandPlace place) =>
        (int)Math.Min(100, person.Lore.GetValueOrDefault(place.Position) * 100L / LoreToKnow(place.Kind));

    /// <summary>Quem mora aqui e chegou a este grau.</summary>
    public IReadOnlyList<Person> PeopleWho(PlaceGrade grade, IslandPlace place) =>
        [.. _people.Where(p => p.IsAlive && GradeOf(p, place) == grade)];

    /// <summary>Quem conheceu o lugar primeiro. O ponto de pesca leva o nome dessa pessoa.</summary>
    public int? FirstToKnow(IslandPlace place) =>
        _chronicle.Find(e => e.Kind == ChronicleKind.PlaceKnown && e.Place == place.Position)?.PersonId;

    /// <summary>Se alguém já conheceu bem o lugar e hoje ninguém daqui conhece.</summary>
    public bool IsForgotten(IslandPlace place) => FirstToKnow(place) is not null && PeopleWho(PlaceGrade.Known, place).Count == 0;

    /// <summary>Os lugares que se perdem com esta pessoa.</summary>
    public IReadOnlyList<IslandPlace> OnlyKnownBy(Person person) =>
        [.. Places.Where(p => PeopleWho(PlaceGrade.Known, p) is [var only] && only == person)];

    private int LoreToKnow(PlaceKind kind) =>
        LorePerMinute * kind switch
        {
            PlaceKind.Forest => Rules.Places.ForestMinutes,
            PlaceKind.Shoal => Rules.Places.ShoalMinutes,
            _ => Rules.Places.TrailMinutes,
        };

    /// <summary>Quanto a mais rende quem conhece bem o lugar da fonte.</summary>
    private int PlaceWorkPercent(Person person, ResourceNode node) =>
        PlaceOf(node) is { } place && GradeOf(person, place) == PlaceGrade.Known ? Rules.Places.KnownWorkPercent : 100;

    /// <summary>Um minuto de trabalho no lugar. Ao lado de quem conhece bem, aprende-se mais depressa.</summary>
    private void LearnPlaceByWork(Person person, ResourceNode node)
    {
        if (PlaceOf(node) is not { } place || person.IsVisitor || GradeOf(person, place) == PlaceGrade.Known)
        {
            return;
        }

        var guide = _people.Find(p => p != person && p.IsAlive && p.Position.DistanceTo(person.Position) <= Rules.Places.CompanyWithin
            && p.Order is { Kind: OrderKind.Gather } order && _nodes.Find(n => n.Id == order.TargetId) is { } theirs && PlaceOf(theirs) == place
            && GradeOf(p, place) == PlaceGrade.Known);
        LearnPlace(person, place, guide is null ? 100 : Rules.Places.CompanyPercent, guide);
    }

    private void LearnPlace(Person person, IslandPlace place, int percent, Person? guide)
    {
        if (GradeOf(person, place) == PlaceGrade.Known)
        {
            return;
        }

        var isFirstTime = GradeOf(person, place) == PlaceGrade.Never;
        var written = FirstToKnow(place) is null ? 100 : Rules.Places.WrittenPercent;
        person.Lore[place.Position] = person.Lore.GetValueOrDefault(place.Position) + (LorePerMinute * percent / 100 * written / 100);
        if (isFirstTime && GradeOf(person, place) != PlaceGrade.Never && guide is not null && !CanWork(person) && GuardiansOf(person).Contains(guide))
        {
            Report(new GameEvent(EventKind.ChildShownPlace, Time.TotalMinutes, guide.Id, OtherId: person.Id, Place: place.Position));
        }

        if (GradeOf(person, place) != PlaceGrade.Known)
        {
            return;
        }

        // Só o primeiro, ou quem recupera um lugar esquecido, vai para a Crônica.
        var isNews = PeopleWho(PlaceGrade.Known, place).Count == 1;
        Report(new GameEvent(EventKind.PlaceLearned, Time.TotalMinutes, person.Id, OtherId: guide?.Id, Place: place.Position, Amount: isNews ? 1 : 0));
    }

    /// <summary>A pessoa morreu ou foi embora: o que só ela conhecia se perde.</summary>
    private void ForgetPlacesOf(Person person)
    {
        foreach (var place in Places.Where(p => GradeOf(person, p) == PlaceGrade.Known && IsForgotten(p)))
        {
            Report(new GameEvent(EventKind.PlaceForgotten, Time.TotalMinutes, person.Id, Place: place.Position));
        }
    }

    /// <summary>Uma vez por dia, quem conhece bem um lugar avisa antes de ele ficar ralo.</summary>
    private void WatchPlaces()
    {
        if (Time.Minute != 0 || Time.Hour != Rules.Places.NoticeHour)
        {
            return;
        }

        ForeseeWolves();
        foreach (var kind in (ReadOnlySpan<PlaceKind>)[PlaceKind.Forest, PlaceKind.Shoal])
        {
            if (_placeNotices.TryGetValue(kind, out var lastDay) && Time.Day - lastDay < Rules.Places.DaysBetweenNotices)
            {
                continue;
            }

            var fading = Places.Where(p => p.Kind == kind)
                .Select(p => (Place: p, State: StateOf(p), Watcher: PeopleWho(PlaceGrade.Known, p).OrderBy(w => w.IsFounder).FirstOrDefault()))
                .Where(p => p.Watcher is not null && p.State.IsFalling && p.State.Left < Rules.Places.FadingBelowPercent)
                .OrderBy(p => p.State.Left).FirstOrDefault();
            if (fading.Watcher is { } watcher)
            {
                _placeNotices[kind] = Time.Day;
                Report(new GameEvent(EventKind.PlaceFading, Time.TotalMinutes, watcher.Id, Place: fading.Place.Position, Amount: fading.State.Left));
            }
        }
    }

    private (int Left, bool IsFalling) StateOf(IslandPlace place)
    {
        if (place.Kind == PlaceKind.Shoal)
        {
            var shoal = NodeAt(place.Position)!;
            return (shoal.Amount * 100 / Rules.Nodes[NodeKind.FishSpot].Capacity, TrendOf(shoal) == ShoalTrend.Falling);
        }

        var region = _forests.Find(f => f.Anchor == place.Position)!;
        return (AvailabilityPercent(region), region.Trend == ForestTrend.Falling);
    }

    /// <summary>
    /// Ensinar é ir junto: quem conhece bem leva alguém que não conhece. Primeiro o lugar que menos gente
    /// conhece; com gente bastante sabendo dele, o resto se aprende trabalhando.
    /// Quem está no fim da vida e é a única pessoa que conhece um lugar também chama quem está em outro passatempo.
    /// </summary>
    private Order? PlanPlaceLesson(Person teacher, bool isUrgent = false)
    {
        if (Time.Hour >= Rules.NightStartHour - Rules.Pastimes.StrollHoursBeforeNight)
        {
            return null;
        }

        var known = Places.Where(p => GradeOf(teacher, p) == PlaceGrade.Known && (p.Kind == PlaceKind.WolfTrail ? WolfTracks is not null : p.Position.DistanceTo(Camp) <= Rules.Places.LessonWithin))
            .Select(p => (Place: p, PeopleWho(PlaceGrade.Known, p).Count))
            .Where(p => p.Count < Rules.Places.LessonKeepers)
            .OrderBy(p => p.Count).Select(p => p.Place);
        foreach (var place in known)
        {
            var learner = _people
                .Where(p => p != teacher && (IsAtLoose(p) || (isUrgent && IsPassingTime(p))) && GradeOf(p, place) != PlaceGrade.Known && BondBetween(teacher, p)?.Kind != BondKind.Rivals)
                .MaxBy(p => (LorePercent(p, place), -p.Id));
            if (learner is null || SightOf(place) is not { } sight || FreeCellsAround(sight, teacher).Take(2).ToList() is not [var first, var second])
            {
                continue;
            }

            learner.SetOrder(new Order(OrderKind.Pastime, second, teacher.Id, Pastime: PastimeKind.Learn, Place: place.Position));
            return new Order(OrderKind.Pastime, first, learner.Id, Pastime: PastimeKind.Teach, Place: place.Position);
        }

        return null;
    }

    /// <summary>
    /// Quem conhece bem um lugar leva o próprio filho para ver, um por dia. Criança de colo fica em casa, e à toca dos lobos
    /// ninguém leva criança.
    /// </summary>
    private Order? PlanFamilyOuting(Person parent)
    {
        if (!IsFamilyKnown || IsRaining || Season == Season.Winter || Time.Hour >= Rules.NightStartHour - Rules.Pastimes.StrollHoursBeforeNight)
        {
            return null;
        }

        foreach (var child in ChildrenOf(parent).Where(c => c is { IsAlive: true, IsVisitor: false, StepTarget: null, Cargo: null, Order: null or { Kind: OrderKind.Move } }
            && !CanWork(c) && !IsBaby(c) && c.StrolledDay < Time.Day).OrderBy(c => c.BirthDay).ThenBy(c => c.Id))
        {
            var place = Places
                .Where(p => p.Kind != PlaceKind.WolfTrail && p.Position.DistanceTo(Camp) <= Rules.Places.LessonWithin
                    && GradeOf(parent, p) == PlaceGrade.Known && GradeOf(child, p) != PlaceGrade.Known)
                .OrderByDescending(p => LorePercent(child, p)).ThenBy(p => p.Position.DistanceTo(Camp)).FirstOrDefault();
            if (place is null || SightOf(place) is not { } sight || FreeCellsAround(sight, parent).Where(c => CanReach(child, c)).Take(2).ToList() is not [var first, var second])
            {
                continue;
            }

            child.StrolledDay = Time.Day;
            child.SetOrder(new Order(OrderKind.Pastime, second, parent.Id, Pastime: PastimeKind.Learn, Place: place.Position));
            return new Order(OrderKind.Pastime, first, child.Id, Pastime: PastimeKind.Teach, Place: place.Position);
        }

        return null;
    }

    /// <summary>Se a pessoa está em um passatempo que pode ficar para depois.</summary>
    private bool IsPassingTime(Person person) =>
        person is { IsAlive: true, IsFounder: false, Cargo: null, Order: { Kind: OrderKind.Pastime, Pastime: not (PastimeKind.Teach or PastimeKind.Learn) } } && CanWork(person);

    /// <summary>A água do ponto de pesca, o fim da trilha dos lobos, ou a árvore da mata mais perto do acampamento com chão em volta para os dois.</summary>
    private GridPosition? SightOf(IslandPlace place) => place.Kind == PlaceKind.Shoal ? place.Position
        : place.Kind == PlaceKind.WolfTrail ? WolfTrail.Count > 0 ? WolfTrail[^1] : null
        : _forests.Find(f => f.Anchor == place.Position)!.Trees.Where(t => t.Stage == TreeStage.Adult)
            .OrderBy(t => t.Position.DistanceTo(Camp)).ThenBy(t => t.Id)
            .FirstOrDefault(t => FreeCellsAround(t.Position, null).Skip(1).Any())?.Position;
}
