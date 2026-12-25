using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>A primeira missão: objetivos, avaliação do lugar e o relato da primeira manhã.</summary>
public static partial class Texts
{
    public const string MissionTitle = "Um lugar para chamar de abrigo";

    public static string Describe(MissionGoal goal) => goal switch
    {
        MissionGoal.ChooseCamp => "Escolher o lugar do acampamento",
        MissionGoal.GatherWood => "Juntar madeira",
        MissionGoal.BuildTent => "Montar a primeira barraca",
        MissionGoal.LightFire => "Acender a fogueira",
        MissionGoal.FirstTool => "Fabricar a primeira ferramenta",
        _ => "Abrigar os sobreviventes",
    };

    /// <summary>O que o lugar oferece, só com o que o fundador já viu.</summary>
    public static string Describe(CampSurvey survey, Colony colony)
    {
        var parts = new[]
        {
            (Sight.Water, "água", survey.Water), (Sight.Trees, "mata", survey.Trees),
            (Sight.Food, "frutas", survey.Food), (Sight.Danger, "javalis", survey.Danger),
        };
        var known = parts.Where(p => colony.Sights.Contains(p.Item1) && p.Item3 is not null)
            .Select(p => $"{p.Item2} a {(p.Item3 <= 1 ? "um passo" : $"{p.Item3} passos")}").ToList();
        var unknown = parts.Where(p => !colony.Sights.Contains(p.Item1) && p.Item1 != Sight.Danger).Select(p => p.Item2).ToList();
        return "Acampar aqui"
            + (known.Count > 0 ? $": {string.Join(", ", known)}" : "")
            + (unknown.Count > 0 ? $". Ainda não se sabe onde há {Join(unknown)}" : "");
    }

    /// <summary>A primeira noite como ela foi: quem teve teto, o que o fogo mudou e o que sobrou.</summary>
    public static string FirstMorning(Colony colony, FirstNight night)
    {
        var inside = night.Sheltered.Select(id => NameOf(colony, id)).ToList();
        var outside = night.Outdoors.Select(id => NameOf(colony, id)).ToList();
        var parts = new List<string> { "A PRIMEIRA NOITE PASSOU" };
        if (inside.Count > 0)
        {
            parts.Add($"{Join(inside)} {(inside.Count == 1 ? "dormiu" : "dormiram")} sob um teto e {(inside.Count == 1 ? "acordou" : "acordaram")} com as forças de volta.");
        }

        if (outside.Count > 0)
        {
            var worst = night.Outdoors.Min(id => colony.FindPerson(id)?.Energy ?? GameRules.Full) * 100 / GameRules.Full;
            parts.Add(
                $"{Join(outside)} {(outside.Count == 1 ? "passou" : "passaram")} a noite ao relento, "
                + (night.HadFire ? "perto do fogo" : "no escuro e no frio")
                + (worst < 95 ? $", e {(outside.Count == 1 ? "começa" : "começam")} o dia com o corpo cansado: fôlego em {worst}%." : "."));
        }

        parts.Add(night.HadFire
            ? "A fogueira ficou acesa até de manhã."
            : "Ninguém acendeu a fogueira. Ainda dá tempo: em alguns dias as noites vão pedir fogo.");
        var days = night.Water / System.Math.Max(1.0, colony.People.Count(p => p.IsAlive) * 3.5);
        parts.Add(
            $"No estoque restam {night.Water} de água e {night.Food} de comida. "
            + (days < 1.5 ? "A água não chega a amanhã: é o primeiro cuidado de hoje." : "A água está em dia; a comida é o cuidado de hoje."));
        var pending = Guide.MissionGoals(colony).Where(g => g.Progress < g.Target && g.Goal != MissionGoal.GatherWood).Select(g => Describe(g.Goal).ToLowerInvariant()).ToList();
        if (pending.Count > 0)
        {
            parts.Add($"Ficou por fazer: {Join(pending)}. Nada disso se perdeu; pode ser hoje.");
        }

        return string.Join("\n\n", parts);
    }

    private static string Join(IReadOnlyList<string> names) =>
        names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} e {names[^1]}";
}
