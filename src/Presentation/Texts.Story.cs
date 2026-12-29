using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>A história da vila: capítulos, páginas de cada ano e a meta da etapa. As ligações levam a pessoas e lugares.</summary>
public static partial class Texts
{
    /// <summary>Começo do endereço de uma ligação que abre uma pessoa; o número dela vem depois.</summary>
    public const string PersonLink = "p";

    /// <summary>Começo do endereço de uma ligação que leva a câmera a um lugar; vêm depois as duas coordenadas.</summary>
    public const string PlaceLink = "l";

    private const string LinkColor = "#e3c98a";
    private const string DimColor = "#a89f8c";

    public static string Name(ChapterKind chapter) => chapter switch
    {
        ChapterKind.Arrival => "Chegada",
        ChapterKind.Survival => "Sobrevivência",
        ChapterKind.Permanence => "Permanência",
        ChapterKind.Community => "Comunidade",
        ChapterKind.Legacy => "Legado",
        _ => "Herança",
    };

    /// <summary>"4. Comunidade", ou "6. Herança de Ana".</summary>
    public static string TitleOf(Chapter chapter, Colony colony) =>
        $"{chapter.Number}. {Name(chapter.Kind)}{(chapter.LeaderId is null ? "" : $" de {NameOf(colony, chapter.LeaderId)}")}";

    /// <summary>A pergunta que o capítulo faz ao jogador.</summary>
    public static string Question(ChapterKind chapter) => chapter switch
    {
        ChapterKind.Arrival => "Chegamos ao dia seguinte?",
        ChapterKind.Survival => "Este lugar é a nossa casa?",
        ChapterKind.Permanence => "O que guardamos basta para o inverno?",
        ChapterKind.Community => "Quem faz o quê, e para quem?",
        ChapterKind.Legacy => "O que vai durar depois de nós?",
        _ => "O que fazemos com o que recebemos?",
    };

    public static string Span(Chapter chapter, Colony colony)
    {
        // Um capítulo que vira de manhã deixa o dia da virada para o seguinte.
        var from = new GameTime(chapter.FromMinute).Day;
        var to = chapter.ToMinute is { } end ? Math.Max(from, new GameTime(end - (colony.Rules.NightEndHour * 60) - 1).Day) : (int?)null;
        return to is null ? $"Desde o dia {from}" : to == from ? $"Dia {from}" : $"Dias {from} a {to}";
    }

    /// <summary>A meta da etapa, com o andamento, e por que ela importa.</summary>
    public static (string Title, string Reason) Describe(Aim aim, Colony colony) => aim.Kind switch
    {
        AimKind.FirstNight => (MissionTitle, "Quem dorme ao relento acorda cansado, e a ilha à noite não é de ninguém."),
        AimKind.RoofAndStore => (
            $"Um teto para cada um e um armazém: {aim.Progress} de {aim.Target}", "Sem teto ninguém descansa de verdade, e sem armazém nada sobra para amanhã."),
        AimKind.PrepareForWinter when aim.Progress >= aim.Target => (
            "Esperar o inverno com tudo pronto", $"Ele chega no dia {(colony.Rules.DaysPerSeason * 3) + 1}. O que passar do pedido é a folga para um imprevisto."),
        AimKind.PrepareForWinter => (
            $"Preparar o inverno: {aim.Progress}% pronto", $"Ele chega no dia {(colony.Rules.DaysPerSeason * 3) + 1}, com poucas frutas e poucos peixes. Comida, lenha e roupa quente que faltarem agora vão faltar lá."),
        AimKind.ReachSpring when aim.Progress >= aim.Target => (
            "Amanhecer na primavera", "Falta só esta noite. O inverno ficou para trás, e quem está aqui passou por ele junto."),
        AimKind.ReachSpring => (
            $"Chegar à primavera: faltam {DayCount(aim.Target - aim.Progress)}", "O frio cobra agora o que foi guardado antes. Fogo aceso e roupa de pele valem mais do que pressa."),
        AimKind.LastAnotherWinter => (
            $"Ter com que passar o próximo inverno: {aim.Progress}% pronto", "A vila criou raízes. Agora ela precisa durar mais do que quem a fundou."),
        _ => (
            $"Criar raízes: {aim.Progress} de {aim.Target}" + (aim.Milestone is { } next ? $". Agora, {Name(next)}{(aim.StepTarget > 0 ? $" ({aim.StepProgress} de {aim.StepTarget})" : "")}" : ""),
            aim.Milestone is { } milestone ? Reason(milestone) : "Quem só sobrevive vai embora na primeira chance. Quem cria raízes fica."),
    };

    private static string DayCount(int count) => count == 1 ? "1 dia" : $"{count} dias";

    private static string Reason(MilestoneKind milestone) => milestone switch
    {
        MilestoneKind.Trusted => "Sem confiança, cada um cuida só de si, e as suas prioridades não valem nada.",
        MilestoneKind.Herds => "Bichos no cercado alimentam no inverno, quando a mata não dá nada.",
        MilestoneKind.SafeNights => "Enquanto a noite for dos lobos, o que é vivo no cercado não está a salvo.",
        MilestoneKind.FirstCouple => "Uma vila sem família termina com quem a fundou.",
        MilestoneKind.FullHouse => "Mais gente traz mais mãos, outros ofícios e outras histórias.",
        MilestoneKind.WordKept => "As pessoas se lembram do que você prometeu, e contam umas às outras.",
        _ => "O primeiro inverno mostra se este lugar é mesmo uma casa.",
    };

    /// <summary>Uma linha da história, com ligações para as pessoas e os lugares, e o efeito dela em uma segunda linha.</summary>
    public static string Tell(StoryLine line, Colony colony)
    {
        var (entry, record) = (line.Entry, line.Building);
        var text = line.Note switch
        {
            StoryNote.CampChosen => line.PersonId is { } chooser
                ? $"{NameOf(colony, chooser)} escolheu onde ficar, e todos levaram para lá o que veio no barco."
                : "A tarde avançou sem uma escolha, e o grupo se instalou por conta própria.",
            StoryNote.FirstFire => $"{NameOf(colony, line.PersonId)} acendeu a fogueira.",
            StoryNote.FirstTent => "Ficou de pé a primeira barraca.",
            StoryNote.Dismantled => $"{Name(record!.Kind)} {(IsFeminine(record.Kind) ? "desmontada" : "desmontado")}.",
            StoryNote.WreckGone => $"O casco do {BoatName} virou madeira para a vila.",
            StoryNote.VowMade => $"A vila gravou uma promessa: \"{Words(colony.Vow!.Kind)}\"",
            StoryNote.ColdNight => ColdNightStory(colony, colony.ColdNight!),
            StoryNote.Discovery => Tell(line.Discovery!, colony),
            StoryNote.VowInherited => TellTurn(line.Turn!, colony.Vow!, colony),
            StoryNote.TaleTold => TellTale(colony.Tale!, colony),
            StoryNote.TaleUncovered => TellUncovered(colony.Tale!, colony),
            StoryNote.VowBroken => "A vila faltou com a promessa que tinha gravado.",
            _ => Describe(entry!, colony),
        };
        var ids = new[] { line.PersonId, line.OtherId, line.Discovery?.OtherId, entry?.PersonId, entry?.OtherId }.Concat(
            entry?.Kind == ChronicleKind.Born && entry.PersonId is { } child && colony.FindPerson(child) is { } born ? colony.ParentsOf(born).Append(colony.FindPerson(born.NamesakeId ?? 0)).Select(p => p?.Id)
            : entry?.Kind == ChronicleKind.Adopted && entry.PersonId is { } taken && colony.FindPerson(taken) is { } adopted ? colony.GuardiansOf(adopted).Select(p => (int?)p.Id) : []);
        if (line.Note == StoryNote.ColdNight)
        {
            ids = ids.Concat(colony.ColdNight!.WithoutCoat.Concat(colony.ColdNight.FedFirst).Append(colony.ColdNight.ReceiverId ?? line.PersonId ?? 0).Where(i => colony.FindPerson(i) is not null).Select(i => (int?)i)).Distinct();
        }

        var place = line.Note is StoryNote.CampChosen or StoryNote.FirstFire ? colony.Camp : line.Note is StoryNote.VowMade ? colony.Vow!.Place : line.Note is StoryNote.WreckGone ? colony.Wreck?.Position : line.Discovery is { IsTold: false } found ? found.Place : entry?.Kind is ChronicleKind.PlaceKnown or ChronicleKind.PlaceForgotten ? entry.Place : record?.Place;
        var linked = Link(text, colony, ids.OfType<int>()) + (place is { } at ? $" {PlaceLinkTo(at)}" : "");
        return Effect(line, colony) is not { } effect ? linked : $"{linked}\n[color={DimColor}]{effect}[/color]";
    }

    /// <summary>O que veio depois, tirado do estado de agora; nulo quando não há nada a acrescentar.</summary>
    private static string? Effect(StoryLine line, Colony colony)
    {
        if (line.Note == StoryNote.WreckGone && colony.WreckRecord.Workers.Count > 0)
        {
            return $"Trabalho de {Names(colony.WreckRecord.Workers)}.";
        }

        if (line.Note == StoryNote.ColdNight)
        {
            return ColdNightCost(colony, colony.ColdNight!);
        }

        if (line.Note == StoryNote.VowMade)
        {
            return colony.Vow is { State: VowState.Standing } vow ? $"{Standing(vow, colony)}." : null;
        }

        if (line.Building is { } record)
        {
            var parts = new List<string>();
            if (line.Note != StoryNote.Dismantled && IdeaOf(record.ProposedBy, colony) is { } idea)
            {
                parts.Add(idea);
            }

            if (record.Builders.Count > 0)
            {
                parts.Add($"Obra de {Names(record.Builders)}.");
            }

            if (record.Dwellers.Count > 0)
            {
                parts.Add($"{(record.GoneAt is null ? "Casa" : "Foi casa")} de {Names(record.Dwellers)}.");
            }

            if (line.Note != StoryNote.Dismantled && record.GoneAt is { } gone)
            {
                parts.Add($"Não existe mais desde o dia {new GameTime(gone).Day}.");
            }

            return parts.Count == 0 ? null : string.Join(" ", parts);
        }

        if (line.Entry is not { } entry || entry.PersonId is not { } id || colony.FindPerson(id) is not { } person)
        {
            return null;
        }

        switch (entry.Kind)
        {
            case ChronicleKind.Rivals when entry.OtherId is { } otherId && colony.FindPerson(otherId) is { IsAlive: true, DepartedAt: null } other && person is { IsAlive: true, DepartedAt: null }:
                var days = colony.Time.Day - new GameTime(entry.Minute).Day;
                return colony.BondBetween(person, other)?.Kind == BondKind.Rivals
                    ? days == 0 ? null : $"Ainda não se falam, {DayCount(days)} depois."
                    : "Depois, voltaram a se falar.";
            case ChronicleKind.StoryTold when colony.WishOf(person) is { } wish:
                return $"Desejo: {Name(wish)}{(colony.IsWishGranted(person) ? ". Já se cumpriu." : ".")}";
            case ChronicleKind.PromiseKept:
                return "A confiança em quem lidera cresceu.";
            case ChronicleKind.PromiseBroken:
                return "A confiança em quem lidera caiu.";
            default:
                return null;
        }

        string Names(IEnumerable<int> ids)
        {
            var known = ids.ToList();
            return Link(Join([.. known.Select(i => NameOf(colony, i))]), colony, known);
        }
    }

    /// <summary>Sem nome escolhido, quem lidera se chama Fundador, e o artigo faz falta.</summary>
    private static string Contract(string text) => text
        .Replace(" de Fundadora", " da Fundadora").Replace(" de Fundador", " do Fundador")
        .Replace(" a Fundadora", " à Fundadora").Replace(" a Fundador", " ao Fundador")
        .Replace(" por Fundadora", " pela Fundadora").Replace(" por Fundador", " pelo Fundador");

    /// <summary>Transforma os nomes destas pessoas em ligações. O resto do texto não pode virar marcação.</summary>
    private static string Link(string text, Colony colony, IEnumerable<int> ids)
    {
        var known = ids.Distinct().GroupBy(id => NameOf(colony, id)).ToDictionary(g => g.Key, g => g.First());
        var safe = Contract(text.Replace("[", "[lb]"));
        return known.Count == 0 ? safe : Regex.Replace(
            safe, $@"\b(?:{string.Join("|", known.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape))})\b",
            m => $"[url={PersonLink}:{known[m.Value]}][color={LinkColor}]{m.Value}[/color][/url]");
    }

    private static string PlaceLinkTo(GridPosition place) => $"[url={PlaceLink}:{place.X}:{place.Y}][color={LinkColor}]ver o lugar[/color][/url]";

    /// <summary>A página de um ano, em linhas; um ano tranquilo aparece como tranquilo.</summary>
    public static IReadOnlyList<string> Describe(YearPage page, Colony colony)
    {
        var lines = new List<string>();

        // Primeiro, quem passou a fazer parte da vida da vila — ou deixou de estar nela.
        Add(page.Born, "Nasceu", "Nasceram");
        Add(page.Joined, "Chegou para ficar", "Chegaram para ficar");
        lines.AddRange(page.Couples.Select(c => $"{Link($"{NameOf(colony, c.One)} e {NameOf(colony, c.Other)}", colony, [c.One, c.Other])} passaram a formar um casal."));
        Add(page.Left, "Foi embora", "Foram embora");
        Add(page.Died, "Morreu", "Morreram");

        // A palavra vem antes das obras: cumprir ou quebrar uma promessa muda relações, não só o placar.
        if (page.PromisesKept + page.PromisesBroken > 0)
        {
            var kept = page.PromisesKept == 1 ? "Uma promessa foi cumprida" : $"{page.PromisesKept} promessas foram cumpridas";
            var broken = page.PromisesBroken == 1
                ? page.PromisesKept > 0 ? "uma foi quebrada" : "Uma promessa foi quebrada"
                : page.PromisesKept > 0 ? $"{page.PromisesBroken} foram quebradas" : $"{page.PromisesBroken} promessas foram quebradas";
            lines.Add(page.PromisesBroken == 0 ? $"{kept}." : page.PromisesKept == 0 ? $"{broken}." : $"{kept} e {broken}.");
        }

        if (page.Built.Count > 0)
        {
            lines.Add($"A vila ganhou: {Works(page.Built)}.");
        }

        if (page.Gone.Count > 0)
        {
            lines.Add($"Deixou de existir: {Works(page.Gone)}.");
        }

        if (page.IsQuiet)
        {
            lines.Add("Um ano tranquilo. Ninguém chegou nem partiu, e a vida seguiu.");
        }

        if (page.After is { } after)
        {
            var before = page.Before?.CutForestPercent ?? (page.Year == 1 ? 0 : (int?)null);
            lines.Add($"Da mata, {100 - after.CutForestPercent}% continuava de pé no fim do ano"
                + (before is not { } was || was == after.CutForestPercent ? "." : $"; no começo, {100 - was}%."));
            lines.Add($"O ano terminou com {(after.People == 1 ? "1 pessoa" : $"{after.People} pessoas")} vivendo aqui.");
        }

        return lines;

        void Add(IReadOnlyList<int> ids, string one, string many)
        {
            if (ids.Count > 0)
            {
                lines.Add($"{(ids.Count == 1 ? one : many)}: {Link(Join([.. ids.Select(id => NameOf(colony, id))]), colony, ids)}.");
            }
        }

        static string Works(IReadOnlyList<BuildingKind> kinds) => Join([.. kinds.GroupBy(k => k).OrderBy(g => g.Key)
            .Select(g => g.Count() == 1 ? Name(g.Key).ToLowerInvariant() : $"{Name(g.Key).ToLowerInvariant()} ({g.Count()})")]);
    }

    public static string YearNotice(int year) => $"O ano {year} ganhou uma página na Crônica";
}
