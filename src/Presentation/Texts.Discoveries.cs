using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que a vila descobre sobre o Constância e sobre quem viveu na ilha antes. Ver docs/CONSTANCIA_STORY.md, seção 3.</summary>
public static partial class Texts
{
    /// <summary>O nome que o barco tinha antes de o papel existir.</summary>
    public const string OldBoatName = "Regresso";

    private const string BoardWords = "Quem vier depois ainda acha fogo aqui.";

    public static string Name(DiscoveryKind kind) => kind switch
    {
        DiscoveryKind.Paper => "O papel dos náufragos",
        DiscoveryKind.OldName => "O nome por baixo da tinta",
        DiscoveryKind.Crates => "Os caixotes do porto",
        DiscoveryKind.OldBoard => "A tábua de quem veio antes",
        _ => "Um nome na tábua",
    };

    /// <summary>O aviso no alto da tela.</summary>
    public static string DiscoveryNotice(Discovery found, Colony colony) => found.Kind switch
    {
        DiscoveryKind.Paper => "Os náufragos tinham assinado o mesmo papel",
        DiscoveryKind.OldName => "Há outro nome por baixo da tinta do barco",
        DiscoveryKind.Crates when found.IsTold => $"{NameOf(colony, found.PersonId)} contou algo que vinha calando",
        DiscoveryKind.Crates => $"{NameOf(colony, found.PersonId)} abriu um caixote do {BoatName}",
        DiscoveryKind.OldBoard => $"{NameOf(colony, found.PersonId)} achou uma tábua antiga na mata",
        _ => $"{NameOf(colony, found.PersonId)} achou um nome na tábua",
    };

    /// <summary>A descoberta inteira, como quem lê o aviso a recebe.</summary>
    public static string DiscoveryText(Discovery found, Colony colony) =>
        $"{Name(found.Kind).ToUpperInvariant()}\n\n{Scene(found, colony)}\n\n{Meaning(found, colony)}";

    private static string Scene(Discovery found, Colony colony)
    {
        var who = NameOf(colony, found.PersonId);
        var past = colony.Past;
        return found.Kind switch
        {
            DiscoveryKind.Paper => $"{PaperSource(colony, who)}\n\n“Quem assina dá dez anos de trabalho em terra nova. No fim deles, recebe um pedaço dessa terra, com o seu nome.”",
            DiscoveryKind.OldName => $"{(IsOnWreck(found, colony) ? "O inverno soltou a tábua da proa." : "A tábua da proa se soltou do casco, e a tinta lascou.")} " +
                $"Foi {who} quem reparou: por baixo de {BoatName} há outro nome, entalhado mais fundo na madeira.\n\n{OldBoatName}",
            DiscoveryKind.Crates when found.IsTold => "“Fui eu que carreguei os caixotes no porto. Nas tampas estava escrito ferramenta, semente, prego. " +
                "Eram leves demais. Quem carrega pedra há vinte anos sabe o peso de um caixote vazio. Eu soube, e não disse nada a ninguém.”\n\n" +
                $"{who} contou isso a {NameOf(colony, found.OtherId)}, junto do fogo. Desde a noite mais fria, não conseguia mais guardar.",
            DiscoveryKind.Crates => $"O mar soltou um caixote que estava preso no casco, e {who} o abriu. Na tampa está escrito FERRAMENTAS. Dentro só há palha. Os pregos nunca tinham sido tirados.\n\n" +
                $"Por baixo, a carvão, com a letra de {past?.Loader}: “Leve demais. Carreguei, e não disse nada a ninguém.”",
            DiscoveryKind.OldBoard => $"{who} afastou as folhas e achou uma tábua fincada no chão. Do lado, lenha empilhada, seca, coberta com casca.\n\n“{BoardWords}”\n\n" +
                $"Embaixo, seis nomes: {Join([.. past?.Names ?? []])}. E dois riscos fundos, um para cada inverno.",
            _ => $"{who} passou o dedo pelos nomes da tábua e parou em {past?.Sought}. O S está virado ao contrário.\n\n“Ele sempre fez assim. Nosso pai ria disso.”",
        };
    }

    private static string PaperSource(Colony colony, string who) => ChoiceOnCastaways(colony) switch
    {
        DilemmaChoice.Welcome => $"{who} trazia o papel dobrado por dentro da roupa e o abriu junto do fogo. Vocês já conheciam cada palavra:",
        DilemmaChoice.GiveFood => "Os náufragos deixaram o papel em troca da comida, preso com uma pedra. Vocês já conheciam cada palavra:",
        _ => $"Quem vocês mandaram embora deixou um papel na areia, preso com uma pedra. {who} o abriu e já conhecia cada palavra:",
    };

    private static DilemmaChoice? ChoiceOnCastaways(Colony colony) => colony.Decisions.LastOrDefault(d => d.Dilemma == DilemmaKind.Castaways)?.Choice;

    /// <summary>O que se entende com ela. O jogo diz o que a vila sabe, e deixa o resto para quem lê.</summary>
    private static string Meaning(Discovery found, Colony colony) => found.Kind switch
    {
        DiscoveryKind.Paper => $"Só a data é outra. Ele foi assinado depois que o {BoatName} partiu.\n\nContinuam mandando gente.",
        DiscoveryKind.OldName => "Um barco com esse nome levava gente de volta para casa. Alguém o comprou e mandou pintar por cima.",
        DiscoveryKind.Crates => "Não havia ferramenta, nem semente, nem prego. Quem ofereceu o papel sabia que não existia fazenda nenhuma.",
        DiscoveryKind.OldBoard => "Houve gente aqui antes de vocês. Aguentaram dois invernos e, antes de partir, pensaram em quem viria.",
        _ => $"Quem grava o próprio nome depois do segundo inverno estava vivo quando foi embora. Os seis saíram daqui. {NameOf(colony, found.PersonId)} já sabe para que lado olhar.",
    };

    private static bool IsOnWreck(Discovery found, Colony colony) => found.Place == colony.Wreck?.Position;

    /// <summary>A linha da crônica.</summary>
    private static string Tell(Discovery found, Colony colony)
    {
        var who = NameOf(colony, found.PersonId);
        return found.Kind switch
        {
            DiscoveryKind.Paper => ChoiceOnCastaways(colony) switch
            {
                DilemmaChoice.Welcome => $"{who} abriu junto do fogo um papel igual ao nosso, com data mais nova.",
                DilemmaChoice.GiveFood => "Os náufragos deixaram um papel igual ao nosso, com data mais nova.",
                _ => $"{who} achou na areia o papel dos náufragos que mandamos embora. Era igual ao nosso, com data mais nova.",
            },
            DiscoveryKind.OldName => $"{who} leu o nome que havia por baixo de {BoatName}: {OldBoatName}.",
            DiscoveryKind.Crates when found.IsTold => $"{who} contou a {NameOf(colony, found.OtherId)} que os caixotes do porto estavam vazios, e que sabia disso.",
            DiscoveryKind.Crates => $"{who} abriu um caixote do {BoatName}. Estava vazio, com um recado de {colony.Past?.Loader}.",
            DiscoveryKind.OldBoard => $"{who} achou na mata a tábua de quem viveu aqui antes: “{BoardWords}”",
            _ => $"{who} achou na tábua antiga o nome do irmão, {colony.Past?.Sought}.",
        };
    }

    /// <summary>O painel do objeto. O que ninguém viu de perto ainda só mostra o que se vê de longe.</summary>
    private static Sheet? DescribeDiscovery(Colony colony, DiscoveryKind kind)
    {
        if (colony.Discoveries.FirstOrDefault(d => d.Kind == kind) is not { HasObject: true } thing)
        {
            return null;
        }

        if (thing.FoundAt is not { } at)
        {
            return new Sheet(FromAfar(kind), "Ninguém chegou perto ainda.", [],
                [new SheetAction(SheetCommand.GoThere, "Ir ver", colony.Founder.IsAlive ? null : Describe(CommandResult.GameOver))]);
        }

        var lines = new List<SheetLine> { new($"{(kind == DiscoveryKind.Paper && ChoiceOnCastaways(colony) != DilemmaChoice.Refuse ? "Aqui" : "Descoberta")} desde o dia {new GameTime(at).Day}") };
        if (kind == DiscoveryKind.OldBoard)
        {
            lines.Add(new SheetLine($"Seis nomes: {Join([.. colony.Past?.Names ?? []])}"));
            lines.Add(new SheetLine("Dois riscos, um para cada inverno"));
            if (colony.Known(DiscoveryKind.Brother) is { } known)
            {
                lines.Add(new SheetLine($"{colony.Past?.Sought} é irmão de {NameOf(colony, known.PersonId)}"));
            }
        }

        return new Sheet(Name(kind), Glance(kind, colony), lines, [new SheetAction(SheetCommand.ReadDiscovery, "Ler tudo de novo")]);
    }

    /// <summary>O que se lê no próprio objeto.</summary>
    private static string Glance(DiscoveryKind kind, Colony colony) => kind switch
    {
        DiscoveryKind.Paper => $"As mesmas palavras que vocês assinaram, com uma data depois da partida do {BoatName}.",
        DiscoveryKind.OldName => $"A tábua da proa ficou guardada aqui. Por baixo de {BoatName}, está entalhado {OldBoatName}.",
        DiscoveryKind.Crates => $"Na tampa, FERRAMENTAS. Dentro, palha. Por baixo, a letra de {colony.Past?.Loader}: “Leve demais.”",
        _ => $"“{BoardWords}” Ninguém teve coragem de queimar a lenha que está do lado.",
    };

    private static string FromAfar(DiscoveryKind kind) => kind switch
    {
        DiscoveryKind.Paper => "Um papel preso na areia",
        DiscoveryKind.Crates => $"Um caixote do {BoatName}",
        DiscoveryKind.OldName => "Letras por baixo da tinta",
        _ => "Uma tábua fincada no chão",
    };

    private static string DiscoveryHover(Colony colony, DiscoveryKind kind) =>
        colony.Known(kind) is null ? $"{FromAfar(kind)}. Clique para ir ver" : $"{Name(kind)}. Clique para ler";

    /// <summary>O que as pessoas comentam até o dia seguinte. Quem viveu aquilo de perto fala de outro jeito.</summary>
    public static IReadOnlyList<string> DiscoveryLines(Discovery found, Person person) => found.Kind switch
    {
        DiscoveryKind.Paper when found.PersonId == person.Id => ["Eu achei que era o único a ter acreditado.", "Guardei para não esquecer quem fez isso."],
        DiscoveryKind.Paper => ["Quantos barcos já saíram depois do nosso?", "Eu assinei aquilo sem perguntar nada."],
        DiscoveryKind.OldName => [$"{OldBoatName}. Quem troca um nome desses?", "Nunca quis dizer constância, então."],
        DiscoveryKind.Crates when found.PersonId == person.Id && found.IsTold => ["Agora pelo menos já disse.", "Vinte anos de porto, e fiquei quieto."],
        DiscoveryKind.Crates => ["Mandaram a gente com palha.", "Nem um prego. Nem um."],
        DiscoveryKind.OldBoard when found.PersonId == person.Id => ["A lenha ainda está seca. Alguém cobriu com cuidado.", "Quase pisei nela."],
        DiscoveryKind.OldBoard => ["Dois invernos. E a gente mal passou um.", "Para onde será que eles foram?"],
        _ when found.PersonId == person.Id => ["Ele estava vivo.", "O S ao contrário. Só podia ser ele."],
        _ => ["Se os seis saíram, tem outro lugar aí fora."],
    };
}
