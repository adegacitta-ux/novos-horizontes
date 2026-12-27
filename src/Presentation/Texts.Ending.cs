using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>A última página da Crônica. Cada frase vem de um fato da partida; o que não aconteceu não aparece.</summary>
public static partial class Texts
{
    public const string FamiliesTitle = "Famílias que passaram por aqui";

    public static string EndingSpan(Colony colony) =>
        colony.Time.Day == 1 ? "Um dia nesta ilha" : $"{colony.Time.Day} dias nesta ilha, até o ano {colony.Rules.YearOf(colony.Time.Day)}";

    public static IReadOnlyList<string> EndingPage(Colony colony)
    {
        var end = Ending.Of(colony);
        var page = new List<string>();

        var people = new List<string> { $"{Names(end.Founders)} {(end.Founders.Count == 1 ? "chegou" : "chegaram")} pelo mar." };
        if (end.Joined.Count > 0)
        {
            people.Add($"Depois {(end.Joined.Count == 1 ? "veio" : "vieram")} {Names(end.Joined)}.");
        }

        if (end.Born.Count > 0)
        {
            people.Add($"Aqui {(end.Born.Count == 1 ? "nasceu" : "nasceram")} {Names(end.Born)}.");
        }

        page.Add(string.Join(" ", people));

        if (end.Built.Count > 0)
        {
            page.Add($"Ergueram {Works(end.Built)}.");
        }

        page.Add(end.Winters switch
        {
            0 => "Não chegaram a ver a segunda primavera.",
            1 => "Atravessaram um inverno.",
            _ => $"Atravessaram {end.Winters} invernos.",
        });

        if (colony.Known(DiscoveryKind.OldBoard) is not null)
        {
            page.Add($"Acharam a tábua de quem viveu aqui antes: “{BoardWords}”");
        }

        if (colony.Vow is { } vow)
        {
            var heirs = vow.Turns.Count(t => t.Kind == VowTurnKind.Kept);
            page.Add(vow.State switch
            {
                VowState.Broken => $"Gravaram uma promessa que não conseguiram guardar: \"{Words(vow)}\"",
                VowState.Abandoned => $"Gravaram uma promessa, e {NameOf(colony, vow.Turns[^1].PersonId)} a deixou para trás: \"{Words(vow)}\"",
                VowState.Impossible => $"Gravaram uma promessa que o tempo tornou impossível: \"{Words(vow)}\"",
                _ when vow.IsAdapted => $"Gravaram uma promessa, encurtaram-na para o que dava para cumprir e a guardaram até o fim: \"{Words(vow)}\"",
                _ => $"Gravaram uma promessa e a guardaram até o fim{(heirs > 0 ? $", passando por {Counted(heirs, "herdeiro", "herdeiros")}" : "")}: \"{Words(vow)}\"",
            });
        }

        if (EndingTale(colony) is { } tale)
        {
            page.Add(tale);
        }

        if (colony.Terms.Count > 1)
        {
            page.Add($"Cuidaram deste lugar, um depois do outro: {Names([.. colony.Terms.Select(t => t.PersonId).Distinct()])}.");
        }

        if (end.Left.Count > 0)
        {
            page.Add($"{Names(end.Left)} {(end.Left.Count == 1 ? "partiu" : "partiram")} antes, em outro barco.");
        }

        if (end.Lost.Count > 0)
        {
            page.Add($"{Names(end.Lost)} {(end.Lost.Count == 1 ? "ficou" : "ficaram")} pelo caminho.");
        }

        if (end.Last is { PersonId: { } last } death)
        {
            var hadCompany = end.Lost.Count + end.Left.Count + end.Founders.Count + end.Joined.Count + end.Born.Count > 1;
            var (name, story) = (NameOf(colony, last), Describe(death, colony));
            page.Add(!hadCompany ? story
                : story.StartsWith(name + " ", StringComparison.Ordinal) ? $"{name} foi quem ficou por último, e{story[name.Length..]}"
                : $"{name} foi quem ficou por último. {story}");
        }

        if (end.Rescued.Count > 0)
        {
            page.Add(end.Rescued.Count == 1
                ? $"Restou uma criança, {Names(end.Rescued)}, pequena demais para ficar só. Um barco a levou para longe da ilha."
                : $"Restaram as crianças, {Names(end.Rescued)}, pequenas demais para ficar sós. Um barco as levou para longe da ilha.");
        }

        var forest = $"{100 - colony.CutForestPercent}% da mata";
        page.Add(end.Standing.Count > 0 && Works(end.Standing) == Works(end.Built)
            ? $"Tudo o que ergueram continua de pé, com {forest}."
            : end.Standing.Count > 0 ? $"Continuam de pé {Works(end.Standing)} e {forest}." : $"Continua de pé {forest}.");
        return page;

        string Names(IReadOnlyList<int> ids) => Join([.. ids.Select(id => NameOf(colony, id))]);
    }

    /// <summary>"3 barracas, um armazém e uma oficina", na ordem em que o jogo apresenta as construções.</summary>
    private static string Works(IEnumerable<BuildingKind> kinds) => Join([.. kinds.GroupBy(k => k).OrderBy(g => g.Key).Select(g =>
        g.Count() == 1 ? $"{(IsFeminine(g.Key) ? "uma" : "um")} {Name(g.Key).ToLowerInvariant()}" : $"{g.Count()} {Plural(g.Key)}")]);

    /// <summary>"barracas", "rodas de conversa": só a primeira palavra varia.</summary>
    private static string Plural(BuildingKind kind)
    {
        var words = Name(kind).ToLowerInvariant().Split(' ', 2);
        var first = words[0].EndsWith('m') ? words[0][..^1] + "ns"
            : words[0].EndsWith('l') ? words[0][..^1] + "is"
            : words[0].EndsWith('s') ? words[0] + "es"
            : words[0].EndsWith('r') ? words[0] + "es" : words[0] + "s";
        return words.Length == 1 ? first : $"{first} {words[1]}";
    }
}
