namespace NovosHorizontes.Domain.Survival;

/// <summary>As partes em que a história da vila se divide. Cada uma começa quando algo acontece, nunca por data.</summary>
public enum ChapterKind
{
    /// <summary>Do desembarque à primeira manhã.</summary>
    Arrival,

    /// <summary>Até haver onde guardar o que é de todos.</summary>
    Survival,

    /// <summary>Até o inverno passar e o acampamento virar assentamento.</summary>
    Permanence,

    /// <summary>Até alguém criar algo que dura mais do que uma estação: uma família ou um ofício.</summary>
    Community,

    /// <summary>Até quem lidera passar o lugar adiante.</summary>
    Legacy,

    /// <summary>Um por geração: começa quando outra pessoa assume.</summary>
    Inheritance,
}

/// <param name="Number">A posição do capítulo na história desta partida, a partir de 1.</param>
/// <param name="LeaderId">Quem assumiu, nos capítulos de herança.</param>
public sealed record Chapter(ChapterKind Kind, int Number, long FromMinute, long? ToMinute, int? LeaderId = null)
{
    public bool Covers(long minute) => minute >= FromMinute && (ToMinute is not { } end || minute < end);
}

public enum StoryNote
{
    /// <summary>Um fato da crônica.</summary>
    Fact,
    CampChosen,
    FirstFire,
    FirstTent,

    /// <summary>Uma construção que deixou de existir.</summary>
    Dismantled,

    /// <summary>O casco do naufrágio virou madeira.</summary>
    WreckGone,

    /// <summary>A promessa para quem vem depois, e o dia em que deixou de valer.</summary>
    VowMade,
    VowBroken,

    /// <summary>O que um herdeiro fez com a promessa.</summary>
    VowInherited,

    /// <summary>O que a vila contou às crianças, e o dia em que uma delas achou a verdade.</summary>
    TaleTold,
    TaleUncovered,

    /// <summary>A noite mais fria do primeiro inverno, com a causa e o que ela custou.</summary>
    ColdNight,

    /// <summary>Algo que a vila descobriu sobre o barco ou a ilha.</summary>
    Discovery,
}

/// <summary>Uma linha da história: um fato da crônica ou algo que a partida guardou à parte.</summary>
/// <param name="IsLandmark">Se é um marco da vila, e não o dia a dia.</param>
public sealed record StoryLine(
    StoryNote Note, long Minute, bool IsLandmark, ChronicleEntry? Entry = null, BuildingRecord? Building = null, int? PersonId = null,
    Discovery? Discovery = null, VowTurn? Turn = null, int? OtherId = null)
{
    public bool Involves(int personId) =>
        PersonId == personId || OtherId == personId || Discovery?.OtherId == personId || Entry?.Involves(personId) == true
        || (Building is { } home && (home.Builders.Contains(personId) || home.Dwellers.Contains(personId)));
}

/// <summary>O que aconteceu em um ano, só com o que ficou registrado.</summary>
/// <param name="Before">Como a vila estava no começo do ano; nulo no primeiro ano e em partidas antigas.</param>
public sealed record YearPage(
    int Year, IReadOnlyList<int> Born, IReadOnlyList<int> Died, IReadOnlyList<int> Joined, IReadOnlyList<int> Left,
    IReadOnlyList<(int One, int Other)> Couples, IReadOnlyList<BuildingKind> Built, IReadOnlyList<BuildingKind> Gone,
    int PromisesKept, int PromisesBroken, YearMark? Before, YearMark? After)
{
    /// <summary>Ninguém chegou, partiu, nasceu, morreu ou se casou, e nada foi erguido.</summary>
    public bool IsQuiet => Born.Count + Died.Count + Joined.Count + Left.Count + Couples.Count + Built.Count + Gone.Count + PromisesKept + PromisesBroken == 0;
}

public enum AimKind
{
    FirstNight,
    RoofAndStore,
    PrepareForWinter,
    ReachSpring,

    /// <summary>As metas longas da crônica, uma por vez.</summary>
    PutDownRoots,

    /// <summary>Com as metas longas feitas: ter com que passar o próximo inverno.</summary>
    LastAnotherWinter,
}

/// <summary>A meta da etapa em que a vila está.</summary>
/// <param name="Milestone">A conquista que está ao alcance agora, em <see cref="AimKind.PutDownRoots"/>.</param>
/// <param name="StepProgress">Quanto falta para essa conquista; zero nos dois quando ela não é uma quantidade.</param>
public sealed record Aim(AimKind Kind, int Progress, int Target, MilestoneKind? Milestone = null, int StepProgress = 0, int StepTarget = 0);

/// <summary>
/// Lê a partida como uma história: capítulos, páginas de cada ano e a meta da etapa. Tudo sai do que já está gravado, por
/// isso partidas antigas também têm capítulos, sem nada inventado.
/// </summary>
public static class Story
{
    public static IReadOnlyList<Chapter> Chapters(Colony colony)
    {
        var starts = new List<(ChapterKind Kind, long Minute, int? LeaderId)> { (ChapterKind.Arrival, 0, null) };
        Add(ChapterKind.Survival, colony.Mission is MissionStage.Landing or MissionStage.Camping ? null : Dawn(2));
        Add(ChapterKind.Permanence, Earliest(
            First(e => e is { Kind: ChronicleKind.FirstBuilding, Building: BuildingKind.Storehouse }), Dawn((colony.Rules.DaysPerSeason * 3) + 1)));
        var founded = First(e => e.Kind == ChronicleKind.SettlementFounded);
        Add(ChapterKind.Community, founded);
        var lasting = founded is null ? null : First(e => e.Minute >= founded
            && e.Kind is ChronicleKind.Couple or ChronicleKind.Born or ChronicleKind.TradeStarted or ChronicleKind.HeirNamed);
        Add(ChapterKind.Legacy, colony.Vow is { } vow ? Earliest(lasting, vow.Minute) : lasting);
        starts.AddRange(colony.Chronicle.Where(e => e.Kind == ChronicleKind.LeaderChanged).Select(e => (ChapterKind.Inheritance, e.Minute, e.PersonId)));

        // Quem lidera pode morrer cedo: a herança entra onde aconteceu, e os outros capítulos seguem depois dela.
        var inOrder = starts.OrderBy(s => s.Minute).ThenBy(s => s.Kind).ToList();
        return [.. inOrder.Select((s, i) => new Chapter(s.Kind, i + 1, s.Minute, i + 1 < inOrder.Count ? inOrder[i + 1].Minute : null, s.LeaderId))];

        void Add(ChapterKind kind, long? minute)
        {
            if (minute is { } start && start <= colony.Time.TotalMinutes)
            {
                starts.Add((kind, start, null));
            }
        }

        long? First(Func<ChronicleEntry, bool> isStart) => colony.Chronicle.FirstOrDefault(isStart)?.Minute;

        long Dawn(int day) => ((day - 1L) * GameTime.MinutesPerDay) + (colony.Rules.NightEndHour * 60);

        static long? Earliest(long? one, long other) => one is { } known && known < other ? known : other;
    }

    /// <summary>A história inteira, do começo para cá.</summary>
    public static IReadOnlyList<StoryLine> Lines(Colony colony)
    {
        var lines = colony.Chronicle.Select(e => new StoryLine(
            StoryNote.Fact, e.Minute, IsLandmark(e.Kind) || IsFirst(e), e, e.Kind == ChronicleKind.FirstBuilding ? FirstOf(e.Building) : null)).ToList();
        var start = colony.Beginnings;
        if (start.CampAt is { } camped)
        {
            lines.Add(new StoryLine(StoryNote.CampChosen, camped, true, PersonId: start.WasChosen ? colony.Terms[0].PersonId : null));
        }

        if (FirstOf(BuildingKind.Tent) is { BuiltAt: { } built } tent)
        {
            lines.Add(new StoryLine(StoryNote.FirstTent, built, true, Building: tent));
        }

        if (start.FireAt is { } lit)
        {
            lines.Add(new StoryLine(StoryNote.FirstFire, lit, true, PersonId: start.FireById));
        }

        if (colony.WreckRecord.GoneAt is { } gone)
        {
            lines.Add(new StoryLine(StoryNote.WreckGone, gone, true));
        }

        if (colony.ColdNight is { EndedAt: { } dawn } night)
        {
            lines.Add(new StoryLine(StoryNote.ColdNight, dawn, true, PersonId: night.GiverId));
        }

        if (colony.Vow is { } vow)
        {
            lines.Add(new StoryLine(StoryNote.VowMade, vow.Minute, true, PersonId: vow.PersonId));
            if (vow.BrokenAt is { } broken)
            {
                lines.Add(new StoryLine(StoryNote.VowBroken, broken, true));
            }

            lines.AddRange(vow.Turns.Select(t => new StoryLine(StoryNote.VowInherited, t.Minute, true, PersonId: t.PersonId, Turn: t)));
        }

        if (colony.Tale is { } tale)
        {
            lines.Add(new StoryLine(StoryNote.TaleTold, tale.Minute, true, PersonId: tale.TellerId, OtherId: tale.ChildId));
            if (tale.UncoveredAt is { } uncovered)
            {
                lines.Add(new StoryLine(StoryNote.TaleUncovered, uncovered, true, PersonId: tale.UncoveredById, OtherId: tale.TellerId));
            }
        }

        lines.AddRange(colony.Discoveries.Where(d => d.FoundAt is not null)
            .Select(d => new StoryLine(StoryNote.Discovery, d.FoundAt!.Value, true, PersonId: d.PersonId, Discovery: d)));
        lines.AddRange(colony.BuildingRecords.Where(r => r.GoneAt is not null).Select(r => new StoryLine(StoryNote.Dismantled, r.GoneAt!.Value, false, Building: r)));
        return [.. lines.OrderBy(l => l.Minute).ThenBy(l => l.Entry?.Id ?? int.MaxValue)];

        // O primeiro ofício e o primeiro negócio mudam a vila; os seguintes já são a vida dela.
        bool IsFirst(ChronicleEntry entry) =>
            entry.Kind is ChronicleKind.TradeStarted or ChronicleKind.BusinessOpened && colony.Chronicle.First(e => e.Kind == entry.Kind) == entry;

        BuildingRecord? FirstOf(BuildingKind? kind) => colony.BuildingRecords.FirstOrDefault(r => r.Kind == kind && r.BuiltAt is not null);
    }

    /// <summary>O que muda a vida de todos ou de alguém para sempre. O resto é o dia a dia, que se recolhe.</summary>
    private static bool IsLandmark(ChronicleKind kind) => kind is not (
        ChronicleKind.Friends or ChronicleKind.Rivals or ChronicleKind.FirstBuilding or ChronicleKind.PromiseMade or ChronicleKind.PromiseKept or ChronicleKind.PromiseRefused
        or ChronicleKind.FirstTamed or ChronicleKind.Theft or ChronicleKind.Feast or ChronicleKind.TradeStarted or ChronicleKind.TradeLearned or ChronicleKind.FirstSale
        or ChronicleKind.BusinessOpened or ChronicleKind.BusinessInherited or ChronicleKind.BusinessClosed or ChronicleKind.LoanLost or ChronicleKind.BankInherited
        or ChronicleKind.ForestFallow or ChronicleKind.ForestDegraded or ChronicleKind.ForestRecovered or ChronicleKind.FirstSeedling or ChronicleKind.PlaceKnown);

    /// <summary>Os anos que já terminaram.</summary>
    public static int WholeYears(Colony colony) => colony.Rules.YearOf(colony.Time.Day) - 1;

    public static YearPage Year(Colony colony, int year)
    {
        var from = (year - 1L) * colony.Rules.DaysPerYear * GameTime.MinutesPerDay;
        var to = from + ((long)colony.Rules.DaysPerYear * GameTime.MinutesPerDay);
        var facts = colony.Chronicle.Where(e => IsIn(e.Minute)).ToList();
        return new YearPage(
            year, People(ChronicleKind.Born), People(ChronicleKind.Died), People(ChronicleKind.Joined), People(ChronicleKind.Left),
            [.. facts.Where(e => e is { Kind: ChronicleKind.Couple, PersonId: not null, OtherId: not null }).Select(e => (e.PersonId!.Value, e.OtherId!.Value))],
            [.. colony.BuildingRecords.Where(r => IsIn(r.BuiltAt)).Select(r => r.Kind)], [.. colony.BuildingRecords.Where(r => IsIn(r.GoneAt)).Select(r => r.Kind)],
            facts.Count(e => e.Kind == ChronicleKind.PromiseKept), facts.Count(e => e.Kind == ChronicleKind.PromiseBroken),
            Mark(year - 1), Mark(year));

        bool IsIn(long? minute) => minute >= from && minute < to;

        IReadOnlyList<int> People(ChronicleKind kind) => [.. facts.Where(e => e.Kind == kind && e.PersonId is not null).Select(e => e.PersonId!.Value)];

        YearMark? Mark(int of) => colony.YearMarks.FirstOrDefault(m => m.Year == of);
    }

    /// <summary>A meta da etapa; nula só quando a partida acabou.</summary>
    public static Aim? AimOf(Colony colony)
    {
        if (colony.IsOver)
        {
            return null;
        }

        var living = colony.People.Count(p => p.IsAlive);
        if (colony.Mission is MissionStage.Landing or MissionStage.Camping)
        {
            var goals = Guide.MissionGoals(colony);
            return new Aim(AimKind.FirstNight, goals.Count(g => g.Progress >= g.Target), goals.Count);
        }

        // Até amanhecer a primavera, quando nasce o assentamento, o inverno ainda não ficou para trás.
        var length = colony.Rules.DaysPerSeason;
        var cold = colony.Time.Day - 1 - (length * 3);
        if (!colony.IsSettlement && cold >= 0)
        {
            return new Aim(AimKind.ReachSpring, Math.Min(cold, length), length);
        }

        var standing = colony.People.Count(p => p.IsAlive && colony.TentOf(p) is { IsComplete: true })
            + (colony.Buildings.Any(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }) ? 1 : 0);
        if (!colony.IsSettlement && standing <= living)
        {
            return new Aim(AimKind.RoofAndStore, standing, living + 1);
        }

        if (!colony.IsSettlement)
        {
            return ForWinter(AimKind.PrepareForWinter);
        }

        var all = Enum.GetValues<MilestoneKind>();
        if (colony.IsRooted)
        {
            return ForWinter(AimKind.LastAnotherWinter);
        }

        var next = Guide.NextMilestone(colony);
        return new Aim(AimKind.PutDownRoots, all.Count(colony.HasReached), all.Length, next?.Milestone, next?.Progress ?? 0, next?.Target ?? 0);

        // Comida, lenha e, quando já se sabe caçar, roupa quente: cada uma pesa o mesmo, em porcentagem.
        Aim ForWinter(AimKind kind)
        {
            var parts = new List<int>
            {
                Share(colony.Stock[ResourceKind.Food], colony.WinterFoodTarget),
                Share(colony.Stock[ResourceKind.Wood], colony.WinterWoodTarget),
            };
            if (colony.IsHuntingKnown)
            {
                parts.Add(Share(colony.People.Count(p => p.IsAlive && colony.HasCoat(p)), living));
            }

            return new Aim(kind, parts.Sum() / parts.Count, 100);
        }

        static int Share(int have, int wanted) => wanted <= 0 ? 100 : Math.Min(100, have * 100 / wanted);
    }
}
