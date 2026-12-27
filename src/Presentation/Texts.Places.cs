using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>O que os moradores sabem da ilha: o nome dos lugares, quem os conhece e o que se perde com alguém.</summary>
public static partial class Texts
{
    private const int NamesShown = 4;

    private static IslandPlace? PlaceAt(Colony colony, GridPosition? position) => colony.Places.FirstOrDefault(p => p.Position == position);

    /// <summary>O nome do lugar em um título: "Mata antiga", "Pesqueiro de Ana".</summary>
    internal static string NameOfPlace(Colony colony, IslandPlace place)
    {
        if (place.Kind == PlaceKind.Forest)
        {
            return colony.Forests.FirstOrDefault(f => f.Anchor == place.Position) is { } forest ? NameOfForest(colony, forest) : "Mata";
        }

        if (place.Kind == PlaceKind.WolfTrail)
        {
            return "Trilha dos lobos";
        }

        if (colony.FirstToKnow(place) is not { } id)
        {
            return $"Pesqueiro {PlaceOfShoal(colony, colony.NodeAt(place.Position)?.Id)}";
        }

        // Quem abriu mais de um pesqueiro dá nome a todos, na ordem.
        var order = colony.Places.Where(p => p.Kind == PlaceKind.Shoal && colony.FirstToKnow(p) == id)
            .OrderBy(p => colony.Chronicle.First(e => e.Kind == ChronicleKind.PlaceKnown && e.Place == p.Position).Id).ToList().IndexOf(place);
        return (order switch { 0 => "Pesqueiro", 1 => "Segundo Pesqueiro", 2 => "Terceiro Pesqueiro", 3 => "Quarto Pesqueiro", 4 => "Quinto Pesqueiro", 5 => "Sexto Pesqueiro", _ => $"{order + 1}º Pesqueiro" })
            + $" de {NameOf(colony, id)}";
    }

    /// <summary>O lugar no meio de uma frase, com o artigo: "a mata antiga", "o Pesqueiro de Ana".</summary>
    private static string ThePlace(Colony colony, IslandPlace place)
    {
        var name = NameOfPlace(colony, place);
        return place.Kind == PlaceKind.Shoal ? $"o {(colony.FirstToKnow(place) is null ? LowerFirst(name) : name)}"
            : colony.Forests.FirstOrDefault(f => f.Anchor == place.Position)?.Name is not null ? $"a {name}"
            : name.StartsWith("A ", StringComparison.Ordinal) ? LowerFirst(name) : $"a {LowerFirst(name)}";
    }

    private static string PlaceIn(Colony colony, GridPosition? position) => PlaceAt(colony, position) is { } place ? ThePlace(colony, place) : "um lugar da ilha";

    private static string DescribePlace(Colony colony, GameEvent happened)
    {
        var who = NameOf(colony, happened.PersonId);
        var place = PlaceIn(colony, happened.Place);
        if (PlaceAt(colony, happened.Place)?.Kind == PlaceKind.WolfTrail && (happened.Kind == EventKind.PlaceForgotten || happened.Amount > 0))
        {
            return happened.Kind == EventKind.PlaceForgotten
                ? $"{Forgotten(who, place)} Quem voltar a ler as pegadas aprende mais depressa, porque a Crônica guardou."
                : $"{Learned(colony, happened.PersonId, happened.Place, happened.Minute)} Agora dá para saber na véspera quando os lobos vêm, e a lança dessa pessoa vale mais.";
        }

        var isForest = PlaceAt(colony, happened.Place)?.Kind != PlaceKind.Shoal;
        switch (happened.Kind)
        {
            case EventKind.PlaceForgotten:
                return $"{Forgotten(who, place)} Quem voltar a trabalhar ali aprende mais depressa, porque a Crônica guardou.";
            case EventKind.PlaceFading:
                return isForest
                    ? $"{who} conhece bem {place} e percebeu cedo: restam {happened.Amount}% dela em pé, e continua caindo. Mudas ou descanso ainda resolvem."
                    : $"{who} conhece bem {place} e percebeu cedo: o peixe está diminuindo ali. Pescar em outro ponto ajuda.";
            default:
                return happened.Amount == 0
                    ? $"{who} passou a conhecer bem {place}{(happened.OtherId is null ? "" : $", ao lado de {NameOf(colony, happened.OtherId)}")}."
                    : $"{Learned(colony, happened.PersonId, happened.Place, happened.Minute)} Quem conhece rende um pouco mais ali e ensina os outros.";
        }
    }

    /// <summary>A primeira pessoa a conhecer o lugar, ou a que trouxe de volta o que tinha se perdido.</summary>
    private static string Learned(Colony colony, int? personId, GridPosition? position, long minute)
    {
        var who = NameOf(colony, personId);
        var place = PlaceIn(colony, position);
        return colony.Chronicle.Any(e => e.Kind == ChronicleKind.PlaceKnown && e.Place == position && e.Minute < minute)
                ? $"{who} trouxe de volta o que se sabia: conhece bem {place}, que ninguém mais conhecia."
            : PlaceAt(colony, position)?.Kind == PlaceKind.Shoal ? $"{who} conhece bem um ponto de pesca, e ele ganhou nome: {place[2..]}."
            : $"{who} conhece bem {place}, antes de qualquer outra pessoa da vila.";
    }

    private static string Forgotten(string who, string place) => $"{who} era a última pessoa que conhecia bem {place}. Ninguém daqui conhece mais.";

    /// <summary>O que se perde com quem está no fim da vida; vazio se outra pessoa também conhece.</summary>
    private static string LastToKnow(Colony colony, int? personId)
    {
        if (personId is not { } id || colony.FindPerson(id) is not { IsAlive: true } person || colony.OnlyKnownBy(person) is not { Count: > 0 } places)
        {
            return "";
        }

        return $" Só {(person.IsFounder ? "você" : person.Name)} conhece bem {Join([.. places.Select(p => ThePlace(colony, p))])}. "
            + (person.IsFounder ? "Quem trabalhar ali ao seu lado ainda aprende." : "Ainda dá tempo de mostrar a alguém.");
    }

    /// <summary>Os lugares que a pessoa conhece, no painel dela.</summary>
    public static string PlacesOf(Colony colony, Person person)
    {
        var lines = colony.Places.Select(p => (Place: p, Grade: colony.GradeOf(person, p)))
            .Where(p => p.Grade != PlaceGrade.Never)
            .OrderByDescending(p => colony.LorePercent(person, p.Place))
            .Select(p => $"{NameOfPlace(colony, p.Place)}: "
                + (p.Grade == PlaceGrade.Known ? "conhece bem" : $"já esteve, {colony.LorePercent(person, p.Place)}%"))
            .ToList();
        return lines.Count == 0 ? "Nenhum lugar ainda.\nCortar madeira e pescar ensinam." : string.Join("\n", lines);
    }

    /// <summary>Quem conhece o lugar, no painel dele.</summary>
    private static IEnumerable<SheetLine> WhoKnows(Colony colony, IslandPlace place)
    {
        var known = colony.PeopleWho(PlaceGrade.Known, place);
        yield return new SheetLine("Conhece bem", known.Count > 0 ? Some(known)
            : colony.IsForgotten(place) ? "ninguém mais; o que se sabia está na Crônica" : "ninguém daqui ainda", IsBad: colony.IsForgotten(place));
        if (colony.PeopleWho(PlaceGrade.Visited, place) is { Count: > 0 } visited)
        {
            yield return new SheetLine("Já esteve", Some(visited));
        }

        static string Some(IReadOnlyList<Person> people) => people.Count <= NamesShown ? Join([.. people.Select(p => p.Name)])
            : $"{string.Join(", ", people.Take(NamesShown - 1).Select(p => p.Name))} e mais {people.Count - NamesShown + 1}";
    }

    private static string PlacesLesson(Colony colony) =>
        (colony.HasUnseenLand
            ? $"A ilha aparece por onde alguém daqui passa, e o que já se viu não se cobre mais: até agora, {colony.ExploredPercent}% dela. Ninguém busca nem constrói onde ainda não se viu; se falta algo que ninguém achou, alguém sai de dia para procurar. Do alto de um morro se vê mais longe.\n\n"
                + "Conhecer um lugar é outra coisa. "
            : "A ilha está toda à vista, mas conhecer um lugar é outra coisa. ") +
        "Quem corta madeira em uma mata ou pesca em um ponto vai conhecendo aquele lugar; clicar nele não ensina.\n\n" +
        $"Quem conhece bem rende {colony.Rules.Places.KnownWorkPercent - 100}% a mais ali e percebe antes quando algo está acabando. Quem não conhece trabalha como sempre.\n\n" +
        "Ao lado de quem conhece se aprende mais depressa, e no tempo livre os moradores levam uns aos outros. Pais e mães também levam os filhos para ver um lugar que conhecem. Quando morre ou parte a última pessoa que conhecia um lugar, " +
        "resta o que ficou na Crônica: ajuda a reaprender, mas não substitui ir lá.\n\n" +
        (colony.WolfTrailPlace is null ? "" : "A trilha dos lobos se aprende lendo as pegadas. Quem a conhece bem avisa na véspera que eles vêm.\n\n") +
        "O painel de cada pessoa mostra o que ela conhece. Clique em uma árvore ou em um ponto de pesca para ver quem o conhece.";
}
