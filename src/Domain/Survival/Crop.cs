namespace NovosHorizontes.Domain.Survival;

/// <summary>Em que ponto do ano a lavoura está.</summary>
public enum CropStage
{
    /// <summary>Terra em descanso, com o mato ou o restolho por cima.</summary>
    Fallow,

    /// <summary>Terra revirada, à espera da semente.</summary>
    Tilled,
    Growing,

    /// <summary>No ponto de colher.</summary>
    Ripe,
}

/// <summary>O trabalho que a lavoura pede agora.</summary>
public enum FarmTask
{
    Till,
    Sow,

    /// <summary>Levar água em dia seco.</summary>
    Water,

    /// <summary>Arrancar o mato em dia de chuva.</summary>
    Weed,

    /// <summary>Catar as lagartas, antes de regar ou limpar.</summary>
    Pick,
    Harvest,
}

/// <summary>O que mudou o vigor da lavoura de um dia para o outro.</summary>
public enum CropCause
{
    Care,
    Drought,
    Weeds,
    Flood,
    Rabbits,
    Frost,

    /// <summary>As lagartas comeram a folha.</summary>
    Pest,
}

/// <summary>Por que a lavoura não pede trabalho agora.</summary>
public enum FarmWait
{
    /// <summary>A terra ainda está sendo cercada.</summary>
    Works,

    /// <summary>Já passou o tempo de semear este ano.</summary>
    Spring,

    /// <summary>Já teve o cuidado do dia.</summary>
    Tomorrow,

    /// <summary>Falta água no estoque para regar.</summary>
    Water,

    /// <summary>O estoque de comida está cheio.</summary>
    Room,
}

/// <summary>Quanto o vigor mudou em um dia e por quê.</summary>
public sealed record CropNote(int Day, CropCause Cause, int Change);

/// <summary>A cultura de um canteiro, da terra revirada à colheita.</summary>
public sealed class Crop
{
    internal Crop()
    {
    }

    public CropStage Stage { get; internal set; }

    /// <summary>Minutos já feitos da etapa, somando todos os que trabalharam.</summary>
    public int Work { get; internal set; }

    public int SownDay { get; internal set; }

    /// <summary>De 0 a 100: a parte da colheita inteira que vem, se nada mudar.</summary>
    public int Vigor { get; internal set; }

    /// <summary>De 0 a 100, quanto a praga já tomou do canteiro; zero sem praga.</summary>
    public int Pest { get; internal set; }

    /// <summary>O último dia em que alguém catou as lagartas.</summary>
    public int PickedDay { get; internal set; }

    /// <summary>O que ainda está no pé, depois de maduro.</summary>
    public int Food { get; internal set; }

    /// <summary>O que havia no pé quando amadureceu.</summary>
    public int Yield { get; internal set; }

    /// <summary>O que já foi levado este ano.</summary>
    public int Harvested { get; internal set; }

    /// <summary>O que fez a cultura deste ano crescer ou enfraquecer, na ordem em que aconteceu.</summary>
    public IReadOnlyList<CropNote> Notes => NoteList;

    internal List<CropNote> NoteList { get; init; } = [];

    internal CropSnapshot ToSnapshot() => new(Stage, Work, SownDay, Vigor, Food, Yield, Harvested, [.. NoteList], Pest, PickedDay);

    internal static Crop From(CropSnapshot saved) => new()
    {
        Stage = saved.Stage,
        Work = saved.Work,
        SownDay = saved.SownDay,
        Vigor = saved.Vigor,
        Food = saved.Food,
        Yield = saved.Yield,
        Harvested = saved.Harvested,
        NoteList = [.. saved.Notes ?? []],
        Pest = saved.Pest,
        PickedDay = saved.PickedDay,
    };
}

public sealed record CropSnapshot(
    CropStage Stage, int Work = 0, int SownDay = 0, int Vigor = 0, int Food = 0, int Yield = 0, int Harvested = 0, IReadOnlyList<CropNote>? Notes = null,
    int Pest = 0, int PickedDay = 0);
