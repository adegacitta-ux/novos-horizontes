using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que passa de uma geração para a outra: a resposta à promessa, a história contada às crianças e o nome da família.</summary>
public static partial class Texts
{
    public const string LegacyTitle = "O que passa adiante";

    public const string LegacyNote = "O que a vila prometeu, o que contou às crianças e pelo que será lembrada. Cada linha vem de algo que aconteceu.";

    /// <summary>As palavras que valem hoje: as gravadas ou as que um herdeiro encurtou.</summary>
    public static string Words(Vow vow) => vow.IsAdapted ? AdaptedWords(vow.Kind) : Words(vow.Kind);

    private static string AdaptedWords(VowKind vow) => vow switch
    {
        VowKind.Forest => "Metade da mata de hoje fica de pé para quem vier depois.",
        VowKind.Wreck => $"O nome do {BoatName} fica guardado aqui. A madeira pode servir a quem ficou.",
        VowKind.OpenDoor => "Quem chegar pelo mar encontra lugar, enquanto houver comida para dividir.",
        _ => "Aqui nenhuma criança passa fome.",
    };

    /// <summary>A conversa de quem herdou, junto do fogo, com o que cada resposta quer dizer nesta partida.</summary>
    public static string VowTurnQuestion(Colony colony)
    {
        var (vow, leader, rule) = (colony.Vow!, colony.Founder, colony.Rules.Heritage);
        var opening = Contract($"Dia {colony.Time.Day}, noite. Agora é {leader.Name} quem cuida deste lugar, e a tábua que veio de {NameOf(colony, vow.PersonId)} continua de pé:\n\n\"{Words(vow)}\"\n\n");
        if (colony.VowTurnOptions is [VowTurnKind.Impossible])
        {
            return opening + "Não sobrou uma árvore grande na ilha. Não há mais o que guardar, e ninguém pode cobrar isso de quem chegou depois. " +
                "Dizer em voz alta que ela não pode ser cumprida não custa a confiança de ninguém.";
        }

        var opinion = colony.OpinionOf(leader) is { } own ? $"Pelo que viveu, {leader.Name} {LowerFirst(OpinionLine(own, colony))} Agir como pensa pesa menos; agir contra convence menos.\n\n" : "";
        var adapted = vow.IsAdapted ? "" : $"Adaptar: a palavra passa a ser \"{AdaptedWords(vow.Kind)}\" {AdaptedMeaning(vow.Kind, colony)}\n";
        return opening + $"{Standing(vow, colony)}. {opinion}" +
            "Manter: vale como está gravada, e o grupo confia mais.\n" + adapted +
            "Abandonar: ela deixa de valer daqui em diante. Custa confiança, mas menos do que faltar com ela depois.\n\n" +
            $"O que {leader.Name} faz com a promessa?";

        string AdaptedMeaning(VowKind kind, Colony now) => kind switch
        {
            VowKind.Forest => $"São {now.StandingTrees} árvores grandes de pé. Abaixo de {now.StandingTrees * rule.TreesKeptPercent / 100}, ela se quebra.",
            VowKind.Wreck => "Tirar as tábuas do casco deixa de quebrá-la.",
            VowKind.OpenDoor => $"Só se quebra se alguém for mandado embora com comida para {rule.DoorFoodDays} dias ou mais.",
            _ => "Só a fome de uma criança a quebra.",
        } + " Quem ela toca de perto perde um pouco da confiança.";
    }

    public static string Name(VowTurnKind turn) => turn switch
    {
        VowTurnKind.Kept => "Manter",
        VowTurnKind.Adapted => "Adaptar",
        VowTurnKind.Abandoned => "Abandonar",
        _ => "Dizer que não dá mais",
    };

    /// <summary>O que a pessoa faria com a promessa e o fato da vida dela que explica isso.</summary>
    public static string OpinionLine(VowOpinion opinion, Colony colony) => Contract(opinion.Leaning switch
    {
        VowTurnKind.Kept => "Manteria a promessa",
        VowTurnKind.Adapted => "Adaptaria a promessa",
        _ => "Deixaria a promessa para trás",
    } + $": {Because(opinion.Cause, colony)}.");

    private static string Because(Conviction cause, Colony colony)
    {
        var who = cause.OtherId is { } id ? NameOf(colony, id) : "";
        return cause.Kind switch
        {
            ConvictionKind.Hunger => $"perdeu {who} para a fome, no dia {cause.Day}",
            ConvictionKind.Rationing => $"viveu a comida repartida do dia {cause.Day}",
            ConvictionKind.Welcome when cause.OtherId is not null => $"{who} chegou pelo mar no dia {cause.Day} e encontrou lugar aqui",
            ConvictionKind.Welcome => $"chegou pelo mar no dia {cause.Day} e encontrou lugar aqui",
            ConvictionKind.Forest => "conhece a mata de perto",
            ConvictionKind.Boat => $"veio no {BoatName}",
            ConvictionKind.Truth => $"cresceu sabendo da mentira que pôs todos no {BoatName}, e o nome basta para lembrar",
            ConvictionKind.Believer => $"cresceu com a história bonita do {BoatName}",
            ConvictionKind.Deceived => $"a história do {BoatName} que ouviu na infância não era verdade",
            ConvictionKind.Grudge => $"nunca se acertou com {who}, de quem ela veio",
            ConvictionKind.Loyalty => $"ela veio de {who}, e isso conta muito",
            _ => "cresceu vendo a vila fazer isso",
        };
    }

    /// <summary>Por que quem vai continuar a vila pede essa obra; nulo quando nada da vida dessa pessoa fala dela.</summary>
    private static string? HeirPlea(Proposal proposal, Colony colony) =>
        colony.Heir is { } heir && heir.Id == proposal.PersonId && colony.ConvictionBehind(heir, proposal.Reason) is { } cause
            ? $"{heir.Name} vai cuidar deste lugar um dia, e não esquece: {Contract(Because(cause, colony))}."
            : null;

    private static string TellTurn(VowTurn turn, Vow vow, Colony colony)
    {
        var who = NameOf(colony, turn.PersonId);
        return turn.Kind switch
        {
            VowTurnKind.Kept => $"{who} herdou a promessa da vila e a manteve.",
            VowTurnKind.Adapted => $"{who} herdou a promessa da vila e a encurtou para o que dá para cumprir: \"{AdaptedWords(vow.Kind)}\"",
            VowTurnKind.Abandoned => $"{who} herdou a promessa da vila e disse, diante de todos, que ela não vale mais.",
            _ => $"{who} herdou uma promessa que ninguém mais podia cumprir, e disse isso em voz alta.",
        };
    }

    /// <summary>A pergunta da criança, com o que a vila já sabe e o que cada resposta custa.</summary>
    public static string TaleQuestion(Colony colony)
    {
        var (child, teller) = (colony.ChildWhoAsks!, colony.TaleTeller!);
        List<string> known = [];
        if (colony.Known(DiscoveryKind.Paper) is not null)
        {
            known.Add("o papel mandou mais gente depois de vocês");
        }

        if (colony.Known(DiscoveryKind.Crates) is not null)
        {
            known.Add("os caixotes embarcaram vazios");
        }

        if (colony.Known(DiscoveryKind.OldName) is not null)
        {
            known.Add($"por baixo de {BoatName} havia outro nome");
        }

        var proof = colony.Discoveries.Any(d => d is { HasObject: true, FoundAt: not null, Kind: not DiscoveryKind.OldBoard })
            ? " O que vocês acharam continua guardado, e um dia alguém pode ir ler." : "";
        return Contract($"Dia {colony.Time.Day}, junto do fogo. {child.Name}, com {colony.AgeOf(child)} anos, pergunta a {teller.Name}: “De onde a gente veio?”\n\n" +
            $"A conversa para. Todos aqui sabem que {Join(known)}.\n\n" +
            "A verdade: não havia terra nenhuma esperando. Quem carregava isso em silêncio fica mais leve, e as crianças crescem sabendo.\n" +
            $"Uma versão bonita: vocês saíram atrás de terra boa, e o mar escolheu esta. Pais e mães agradecem hoje.{proof}\n\n" +
            $"O que {child.Name} vai ouvir?");
    }

    public static string Name(TaleKind tale) => tale == TaleKind.Truth ? "A verdade" : "Uma versão bonita";

    private static string TellTale(Tale tale, Colony colony) => tale.Kind == TaleKind.Truth
        ? $"{NameOf(colony, tale.ChildId)} perguntou de onde a gente veio. {NameOf(colony, tale.TellerId)} contou a verdade: o papel mentia, e não havia terra nenhuma esperando."
        : $"{NameOf(colony, tale.ChildId)} perguntou de onde a gente veio. {NameOf(colony, tale.TellerId)} contou uma versão mais bonita, em que o mar escolheu esta ilha.";

    private static string TellUncovered(Tale tale, Colony colony) => tale.UncoveredById == tale.ChildId
        ? $"{NameOf(colony, tale.UncoveredById)} foi ler o que estava guardado e entendeu que a história da infância não tinha sido assim."
        : $"{NameOf(colony, tale.UncoveredById)} foi ler o que estava guardado e entendeu que a história contada às crianças não tinha sido assim.";

    public static string UncoveredNotice(Tale tale, Colony colony) => $"{NameOf(colony, tale.UncoveredById)} descobriu a verdade sobre o {BoatName}";

    /// <summary>O momento em que a versão bonita se desfaz.</summary>
    public static string UncoveredText(Tale tale, Colony colony)
    {
        var who = NameOf(colony, tale.UncoveredById);
        var isTellerHere = colony.People.Any(p => p.Id == tale.TellerId && p.IsAlive);
        return Contract($"{who} leu tudo de pé, sem chamar ninguém. Depois leu de novo.\n\n" +
            $"Quando era criança, a vila tinha uma história em que o mar escolheu esta ilha. {(isTellerHere ? $"À noite, {who} pergunta a {NameOf(colony, tale.TellerId)}: “Quando você ia me contar?”" : $"Quem a contou foi {NameOf(colony, tale.TellerId)}, que já não está aqui para responder.")}\n\n" +
            "Quem cresceu com aquela história confia menos em quem manda. Os outros também sentem. A Crônica guarda as duas versões.");
    }

    private static string Name(FamilyValue value) => value switch
    {
        FamilyValue.Hospitality => "A porta",
        FamilyValue.Forest => "A mata",
        FamilyValue.Word => "A palavra",
        FamilyValue.Sharing => "A mesa",
        _ => "O que se ensina",
    };

    private static string Tell(ValueRecord record)
    {
        var (good, bad) = (record.For, record.Against);
        return record.Value switch
        {
            FamilyValue.Hospitality => Both($"abriu a porta {Times(good)}", $"mandou gente embora {Times(bad)}"),
            FamilyValue.Forest => Both($"poupou a mata {Times(good)}", $"passou do limite com ela {Times(bad)}"),
            FamilyValue.Word => Both($"cumpriu a palavra {Times(good)}", $"faltou com ela {Times(bad)}"),
            FamilyValue.Sharing => Both($"dividiu a comida {Times(good)}", $"perdeu {Counted(bad, "pessoa", "pessoas")} para a fome"),
            _ => Both($"passou um ofício ou um lugar a {Counted(good, "pessoa mais nova", "pessoas mais novas")}", $"deixou {Counted(bad, "lugar", "lugares")} cair no esquecimento"),
        };

        string Both(string kept, string missed) => "A vila " + (bad == 0 ? kept : good == 0 ? missed : $"{kept} e {missed}") + ".";
    }

    private static string Times(int count) => Counted(count, "vez", "vezes");

    /// <summary>A página da Crônica com o que fica para quem vem depois. O que não aconteceu não aparece.</summary>
    public static IReadOnlyList<string> LegacyPage(Colony colony)
    {
        var page = new List<string>();
        if (colony.Vow is { } vow)
        {
            var state = vow.State switch
            {
                VowState.Broken => $"A vila faltou com ela no dia {new GameTime(vow.BrokenAt!.Value).Day}.",
                VowState.Abandoned => "Já não vale.",
                VowState.Impossible => "Não pode mais ser cumprida.",
                _ => $"{Standing(vow, colony)}.",
            };
            page.Add($"[color={LinkColor}]A promessa[/color]\n\"{Words(vow)}\"\n{Link($"Veio de {NameOf(colony, vow.PersonId)}, no dia {new GameTime(vow.Minute).Day}. {state}", colony, [vow.PersonId])}"
                + string.Concat(vow.Turns.Select(t => $"\n{Link($"Dia {new GameTime(t.Minute).Day}: {TellTurn(t, vow, colony)}", colony, [t.PersonId])}")));
        }

        if (colony.Tale is { } tale)
        {
            page.Add($"[color={LinkColor}]A história do {BoatName}[/color]\n{Link(TellTale(tale, colony), colony, [tale.ChildId, tale.TellerId])}"
                + (tale.UncoveredById is { } by ? $"\n{Link(TellUncovered(tale, colony), colony, [by])}" : ""));
        }

        page.AddRange(colony.FamilyValues.Select(v =>
            $"[color={LinkColor}]{Name(v.Value)}[/color]\n{Tell(v)}{(colony.IsKnownFor(v.Value) ? " É por isto que quem nasce aqui cresce sabendo o que fazer." : "")} [color={DimColor}]Último fato no dia {v.LastDay}.[/color]"));
        return page;
    }

    /// <summary>O que o fim da Crônica diz da história contada às crianças; nulo quando ninguém perguntou.</summary>
    private static string? EndingTale(Colony colony) => colony.Tale switch
    {
        null => null,
        { Kind: TaleKind.Truth } => $"Contaram às crianças a verdade sobre o {BoatName}. Foi assim que ela chegou até esta página.",
        { UncoveredById: { } who } => $"Contaram às crianças uma versão bonita do {BoatName}, até o dia em que {NameOf(colony, who)} leu a outra. Esta página guarda as duas.",
        _ => $"Contaram às crianças uma versão bonita do {BoatName}. Só esta página sabe que houve outra.",
    };

    /// <summary>O que se comenta na noite da resposta e no dia seguinte; nulo quando a promessa não mudou de mãos.</summary>
    private static IReadOnlyList<string>? TurnLines(Vow vow, bool isTouched) => vow.State == VowState.Broken || vow.Turns.LastOrDefault() is not { } turn ? null : turn.Kind switch
    {
        VowTurnKind.Kept => isTouched ? ["Achei que iam deixar isso de lado.", "Continua valendo. Que bom."] : ["Quem veio antes ia gostar."],
        VowTurnKind.Adapted => isTouched ? ["Não é a mesma promessa.", "Pelo menos sobrou alguma coisa dela."] : ["Melhor prometer o que dá para cumprir."],
        VowTurnKind.Abandoned => isTouched ? ["E quem gravou aquilo, ninguém pergunta?", "Então era só enquanto foi fácil."] : ["Ao menos disse na nossa cara."],
        _ => ["Não tinha mais o que guardar.", "Chegou tarde para isso."],
    };

    /// <summary>O que as crianças repetem da história que ouviram.</summary>
    public static IReadOnlyList<string> ChildTaleLines(Tale tale) =>
        tale.Kind == TaleKind.Truth || tale.UncoveredAt is not null ? ["Por que mentiram para vocês?", "Quando eu crescer, leio tudo antes de assinar."]
        : ["Foi o mar que escolheu a gente!", $"Um dia vou no {BoatName} também."];

    /// <summary>O que os outros comentam até o dia seguinte.</summary>
    public static IReadOnlyList<string> TaleLines(Tale tale, Person person, bool grewUpWithIt) =>
        tale.UncoveredAt is not null
            ? person.Id == tale.UncoveredById ? ["Todo mundo sabia. Menos a gente.", "Eu queria ter ouvido de vocês."]
                : grewUpWithIt ? ["E o que mais não contaram?"] : ["Uma hora ia aparecer.", "A gente só queria poupar vocês."]
            : tale.Kind == TaleKind.Truth ? ["Foi difícil de ouvir. Mais ainda de contar.", "Melhor assim, sem segredo."]
            : ["Deixa a criança dormir em paz.", "Bonita, a história. Pena."];
}
