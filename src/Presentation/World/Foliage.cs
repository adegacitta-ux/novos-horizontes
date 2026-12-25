using System;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>As folhas ao longo do ano. Cada planta muda no próprio dia, e o 2D e o 3D mostram a mesma mata.</summary>
public static class Foliage
{
    /// <summary>Em quantos dias da estação todas as plantas mudam.</summary>
    private const float TurningDays = 1.6f;

    /// <summary>Fim do nome do modelo com as folhas de hoje: vazio, "_autumn" ou "_winter", sem folhas.</summary>
    public static string StageOf(Colony colony, GridPosition cell)
    {
        var hasTurned = DaysIntoSeason(colony) >= Sprites.Vary(cell.X, cell.Y, 11, 100) * TurningDays / 100f;
        return colony.Season switch
        {
            Season.Autumn when hasTurned => "_autumn",
            Season.Winter => hasTurned ? "_winter" : "_autumn",
            Season.Spring when !hasTurned && HadWinter(colony) => "_winter",
            _ => "",
        };
    }

    /// <summary>Quanto o chão está seco, de 0 a 1: seca no outono, fica assim no inverno e verdeja na primavera.</summary>
    public static float DrynessOf(Colony colony)
    {
        var turned = Mathf.Clamp(DaysIntoSeason(colony) / TurningDays, 0f, 1f);
        return colony.Season switch
        {
            Season.Autumn => turned,
            Season.Winter => 1f,
            Season.Spring when HadWinter(colony) => 1f - turned,
            _ => 0f,
        };
    }

    private static bool HadWinter(Colony colony) => colony.Time.Day > colony.Rules.DaysPerSeason;

    private static float DaysIntoSeason(Colony colony) =>
        (float)(colony.Time.TotalMinutes % ((long)colony.Rules.DaysPerSeason * GameTime.MinutesPerDay)) / GameTime.MinutesPerDay;
}
