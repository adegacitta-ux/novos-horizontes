using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>De que tipo é um aviso, do mais leve ao mais grave. O som e a tela usam a mesma divisão.</summary>
public enum NoticeFamily
{
    /// <summary>Aparece escrito, sem som.</summary>
    None,

    /// <summary>Algo a saber: dois sinos que sobem.</summary>
    News,

    /// <summary>Algo que deu certo: quatro sinos.</summary>
    Achievement,

    /// <summary>Algo a resolver: duas batidas de madeira que descem.</summary>
    Problem,

    /// <summary>Alguém ou a vila corre perigo agora: tambor grave.</summary>
    Danger,
}

/// <summary>
/// Junta cada acontecimento à sua família. Nada importante existe só no som: o aviso escrito leva a cor e o sinal da mesma
/// família. Ver docs/UI_UX.md, seção 10.
/// </summary>
public static class Notices
{
    /// <summary>O que traz o tempo de volta ao normal enquanto quem lidera dorme: perigos e novidades que pedem um olhar.</summary>
    public static bool WakesTime(EventKind kind) => kind is EventKind.WolvesCame or EventKind.WolfBite or EventKind.WolfStole or EventKind.WolfTookAnimal
        or EventKind.FireWentOut or EventKind.PersonDied or EventKind.PersonBrokeDown or EventKind.AnimalEscaped or EventKind.FoodStolen
        or EventKind.LeavingDecided or EventKind.BoatSighted or EventKind.OrphanLanded or EventKind.ChildBorn;

    public static NoticeFamily Of(GameEvent happened) => happened.Kind switch
    {
        EventKind.PersonDied or EventKind.WolvesAnnounced or EventKind.WolvesCame or EventKind.WolfBite or EventKind.HunterHurt or EventKind.WorkerHurt
            or EventKind.WolfStole or EventKind.WolfTookAnimal or EventKind.FireWentOut => NoticeFamily.Danger,

        EventKind.ToolBroke or EventKind.WinterNear or EventKind.ColdNightNear or EventKind.SpeciesScarce or EventKind.SpeciesDoomed or EventKind.ShoalThinned
            or EventKind.PlaceFading or EventKind.PlaceForgotten or EventKind.PersonBrokeDown or EventKind.LeavingConsidered or EventKind.LeavingDecided or EventKind.ResidentLeft
            or EventKind.BuildingWorn or EventKind.AnimalEscaped or EventKind.FoodStolen or EventKind.PromiseBroken or EventKind.VowBroken or EventKind.TaleUncovered or EventKind.TorchesOut
            or EventKind.TradeLeft or EventKind.WorkerLeft or EventKind.BusinessClosed or EventKind.NewsLeaked or EventKind.LoanRefused or EventKind.LoanLate or EventKind.LoanLost
            or EventKind.HearthsOut or EventKind.PestFound or EventKind.WorkScare or EventKind.ChoreComplaint
            or EventKind.VaultRanShort or EventKind.CropHurt or EventKind.CropLost or EventKind.BankClosing or EventKind.BankClosed => NoticeFamily.Problem,
        EventKind.BondFormed when happened.Bond == BondKind.Rivals => NoticeFamily.Problem,

        EventKind.PlaceLearned => happened.Amount > 0 ? NoticeFamily.Achievement : NoticeFamily.None,

        EventKind.ForestNamed => happened.Forest is ForestName.Lost or ForestName.LostToo ? NoticeFamily.Problem : NoticeFamily.Achievement,

        EventKind.CampChosen or EventKind.FireLit or EventKind.BuildingCompleted or EventKind.HomeRaised or EventKind.HomeShared or EventKind.ToolCrafted or EventKind.VisitorJoined
            or EventKind.LeavingGivenUp or EventKind.PromiseKept or EventKind.VowMade or EventKind.WreckGone or EventKind.FeastHeld or EventKind.MilestoneReached
            or EventKind.AnimalPenned or EventKind.HarvestDone or EventKind.AnimalBorn or EventKind.SkillLearned or EventKind.FirstPaving
            or EventKind.ChildBorn or EventKind.ChildExpected or EventKind.ChildAdopted or EventKind.WeddingHeld or EventKind.StreetNamed or EventKind.HeirNamed or EventKind.LeaderChanged
            or EventKind.TradeStarted or EventKind.TradeLearned or EventKind.TradeImproved or EventKind.CraftLearned or EventKind.WorkerHealed or EventKind.WatchDroveWolves or EventKind.SavingsReady
            or EventKind.MarketOpened or EventKind.FirstSale or EventKind.BusinessOpened or EventKind.BusinessInherited
            or EventKind.BankOpened or EventKind.BankInherited or EventKind.LoanGranted or EventKind.LoanRepaid
            or EventKind.BondFormed => NoticeFamily.Achievement,

        EventKind.FieldSown or EventKind.CropRipe or EventKind.SeedlingSprouted or EventKind.SightFound or EventKind.VowInherited or EventKind.TaleTold or EventKind.Discovered or EventKind.FirstNightOver or EventKind.ColdNightOver or EventKind.ChallengeAnnounced or EventKind.ChallengeStarted or EventKind.CraftingLearned
            or EventKind.HuntingLearned or EventKind.WolfTracksFound or EventKind.WolfDenFound or EventKind.WolvesForeseen or EventKind.MoodLearned or EventKind.BoatSighted or EventKind.TrailFormed or EventKind.HomeStarted
            or EventKind.UpkeepLearned or EventKind.HearthsLearned or EventKind.ClothesLearned or EventKind.LearningStarted or EventKind.RiskLearned or EventKind.ChoresLearned or EventKind.HensSighted or EventKind.OverlookSighted or EventKind.IslandOverlooked or EventKind.FamilyLearned or EventKind.WeddingNear or EventKind.GuestsGreeted or EventKind.ChildShownPlace or EventKind.OrphanLanded or EventKind.OrphanLeft or EventKind.ChildGrew or EventKind.FarewellNear
            or EventKind.TrustLearned or EventKind.BusinessesLearned or EventKind.FounderHelps or EventKind.NewspaperLearned
            or EventKind.EditionPublished or EventKind.LedgerLearned => NoticeFamily.News,

        _ => NoticeFamily.None,
    };

    public static string SoundOf(NoticeFamily family) => family switch
    {
        NoticeFamily.Danger => "danger",
        NoticeFamily.Problem => "problem",
        NoticeFamily.Achievement => "success",
        _ => "notice",
    };

    /// <summary>O sinal escrito antes do aviso, que não depende da cor.</summary>
    public static string SignOf(NoticeFamily family) => family switch
    {
        NoticeFamily.Danger => "!! ",
        NoticeFamily.Problem => "! ",
        _ => "",
    };

    public static Color ColorOf(NoticeFamily family) => family switch
    {
        NoticeFamily.Danger => Signals.Critical,
        NoticeFamily.Problem => Signals.Low,
        _ => Colors.Transparent,
    };
}
