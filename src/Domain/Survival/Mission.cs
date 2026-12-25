namespace NovosHorizontes.Domain.Survival;

/// <summary>Em que ponto está a primeira missão, "Um lugar para chamar de abrigo".</summary>
public enum MissionStage
{
    /// <summary>A partida não tem a missão: começou antes de ela existir.</summary>
    None,

    /// <summary>O grupo está na praia, com os pertences nas mãos, e ainda não escolheu onde ficar.</summary>
    Landing,

    /// <summary>O lugar está escolhido; falta passar a primeira noite.</summary>
    Camping,
    Over,
}

/// <summary>O que o fundador pode reconhecer em volta antes de escolher o lugar.</summary>
public enum Sight
{
    Water,
    Trees,
    Food,

    /// <summary>Javalis soltos na mata.</summary>
    Danger,
}

/// <summary>Um dos objetivos da primeira missão, na ordem em que o jogador os vê.</summary>
public enum MissionGoal
{
    ChooseCamp,
    GatherWood,
    BuildTent,
    LightFire,
    FirstTool,
    ShelterAll,
}

/// <summary>O que o grupo viveu na primeira noite, para o relato da manhã.</summary>
public sealed record FirstNight(IReadOnlyList<int> Sheltered, IReadOnlyList<int> Outdoors, bool HadFire, int Water, int Food);

/// <summary>Quantos passos separam um lugar do que o acampamento vai precisar; nulo quando não há caminho.</summary>
public sealed record CampSurvey(int? Water, int? Trees, int? Food, int? Danger);
