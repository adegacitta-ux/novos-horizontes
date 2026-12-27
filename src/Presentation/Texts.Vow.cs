using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O naufrágio do Constância, o casco na praia e a promessa para quem vem depois.</summary>
public static partial class Texts
{
    /// <summary>O barco em que o grupo veio.</summary>
    public const string BoatName = "Constância";

    /// <summary>A conversa que antecede a promessa, com o que cada uma quer dizer nesta partida.</summary>
    public static string VowQuestion(Colony colony)
    {
        var options = colony.VowOptions.Select(v => $"{Name(v)}: {LowerFirst(Reason(v, colony))}");
        return $"Dia {colony.Time.Day}, noite. O fogo está alto, e hoje não falta nada.\n\n" +
            "Alguém pergunta o que vai ficar disto tudo para quem vier depois. O grupo quer gravar uma promessa em uma tábua e fincá-la onde todos vejam. " +
            "Ela não tem prazo.\n\n" + string.Join("\n", options) + "\n\nO que esta vila promete?";
    }

    public static string Name(VowKind vow) => vow switch
    {
        VowKind.Forest => "Deixar mata de pé",
        VowKind.Wreck => "Guardar o casco",
        VowKind.OpenDoor => "Receber quem chega",
        _ => "Ninguém com fome",
    };

    /// <summary>As palavras gravadas na tábua.</summary>
    public static string Words(VowKind vow) => vow switch
    {
        VowKind.Forest => "Quem vier depois ainda vai achar mata aqui.",
        VowKind.Wreck => $"O {BoatName} fica onde parou, para ninguém esquecer de onde viemos.",
        VowKind.OpenDoor => "Quem chegar pelo mar encontra lugar junto do fogo.",
        _ => "Aqui ninguém passa fome sozinho.",
    };

    /// <summary>De onde a promessa vem: um fato desta partida.</summary>
    private static string Reason(VowKind vow, Colony colony) => vow switch
    {
        VowKind.Forest => colony.CutForestPercent > 0
            ? $"{colony.CutForestPercent}% das árvores da ilha já estão ralas ou no toco. Derrubar sem deixar rebrotar quebra a palavra."
            : "A mata já deu lenha e abrigo, e ainda está de pé. Derrubar sem deixar rebrotar quebra a palavra.",
        VowKind.Wreck => $"O {BoatName} ainda está na praia. Tirar as tábuas dele quebra a palavra.",
        VowKind.OpenDoor => $"Quem chegou sem ter para onde ir, como {Newcomers(colony)}, hoje é da vila. Mandar alguém embora quebra a palavra.",
        _ => "Vocês atravessaram o inverno sem perder ninguém para a fome. Uma morte por fome quebra a palavra.",
    };

    private static int NewcomersCount(Colony colony) => colony.Chronicle.Count(e => e.Kind == ChronicleKind.Joined);

    private static string Newcomers(Colony colony)
    {
        var names = colony.Chronicle.Where(e => e.Kind == ChronicleKind.Joined).Select(e => NameOf(colony, e.PersonId)).Distinct().Take(3).ToList();
        return names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} e {names[^1]}";
    }

    private static Sheet? DescribeVow(Colony colony)
    {
        if (colony.Vow is not { } vow)
        {
            return null;
        }

        var lines = new List<SheetLine>
        {
            new($"Gravada no dia {new GameTime(vow.Minute).Day}, quando {NameOf(colony, vow.PersonId)} liderava"),
        };
        lines.AddRange(vow.Turns.Select(t => new SheetLine(Contract($"Dia {new GameTime(t.Minute).Day}: {t.Kind switch
        {
            VowTurnKind.Kept => "mantida",
            VowTurnKind.Adapted => "adaptada",
            VowTurnKind.Abandoned => "deixada para trás",
            _ => "dada como impossível",
        }} por {NameOf(colony, t.PersonId)}"), IsBad: t.Kind == VowTurnKind.Abandoned)));
        if (vow.BrokenAt is { } broken)
        {
            lines.Add(new SheetLine($"A palavra não valeu mais desde o dia {new GameTime(broken).Day}", IsBad: true));
        }
        else if (vow.State == VowState.Standing)
        {
            lines.Add(new SheetLine(Standing(vow, colony)));
        }

        return new Sheet("A promessa da vila", $"\"{Words(vow)}\"", lines, []);
    }

    /// <summary>Como a promessa está hoje, por um dado que se pode conferir.</summary>
    private static string Standing(Vow vow, Colony colony) => vow.Kind switch
    {
        VowKind.Forest when vow.IsAdapted => $"São {colony.StandingTrees} árvores grandes de pé, e a palavra vale enquanto houver {colony.VowTreeFloor}",
        VowKind.Wreck when vow.IsAdapted => "O nome do barco continua guardado",
        VowKind.Table when vow.IsAdapted => "Nenhuma criança morreu de fome desde então",
        VowKind.Forest => $"De cada cem árvores, {100 - colony.CutForestPercent} estão de pé",
        VowKind.Wreck => "O casco continua na praia",
        VowKind.OpenDoor => $"{Counted(NewcomersCount(colony), "pessoa já foi recebida", "pessoas já foram recebidas")}",
        _ => "Ninguém morreu de fome desde então",
    };

    private static string Counted(int amount, string one, string many) => $"{amount} {(amount == 1 ? one : many)}";

    /// <summary>O aviso, em uma decisão, de que uma das respostas quebra a promessa; nulo quando nenhuma quebra.</summary>
    public static string? VowAtStake(DilemmaKind dilemma, Colony colony) => colony.Vow is not { State: VowState.Standing } vow ? null : (vow.Kind, dilemma) switch
    {
        (VowKind.Forest, DilemmaKind.Forest) when vow.IsAdapted =>
            $"A vila prometeu: \"{Words(vow)}\" {Standing(vow, colony)}.",
        (VowKind.OpenDoor, DilemmaKind.Castaways or DilemmaKind.NewResident) when !colony.IsDoorPromised =>
            $"A vila prometeu: \"{Words(vow)}\" Hoje a comida não chega a {colony.Rules.Heritage.DoorFoodDays} dias, e mandar embora não quebra essa palavra.",
        (VowKind.Forest, DilemmaKind.Forest) => $"A vila prometeu: \"{Words(vow.Kind)}\" Seguir derrubando quebra essa palavra.",
        (VowKind.OpenDoor, DilemmaKind.Castaways or DilemmaKind.NewResident) => $"A vila prometeu: \"{Words(vow)}\" Mandar embora quebra essa palavra.",
        _ => null,
    };

    private static Sheet DescribeWreck(Colony colony, ResourceNode wreck)
    {
        var capacity = colony.Rules.Nodes[wreck.Kind].Capacity;
        var isPromised = colony.Vow is { Kind: VowKind.Wreck, State: VowState.Standing, IsAdapted: false };
        var state = isPromised ? $"Fica aqui: é a promessa da vila. O {BoatName} levava gente a quem prometeram terra em troca de trabalho."
            : colony.WreckRecord.IsBreaking ? "O grupo está tirando as tábuas. Quem cuida da madeira vem primeiro aqui."
            : $"Levava gente a quem prometeram terra em troca de trabalho. A tempestade o jogou nas pedras. As tábuas estão prontas e saem mais depressa do que uma árvore, mas só uma vez.";
        var actions = new List<SheetAction>
        {
            colony.WreckRecord.IsBreaking
                ? new SheetAction(SheetCommand.SpareWreck, "Deixar o casco como está")
                : new SheetAction(SheetCommand.BreakWreck, "Desmontar o casco",
                    colony.CanBreakWreck() is not CommandResult.Ok and var problem ? Describe(problem) : null),
        };
        if (colony.Discoveries.FirstOrDefault(d => d.Kind == DiscoveryKind.OldName && d.Place == wreck.Position) is { } name)
        {
            state += name.FoundAt is null ? " O inverno soltou a tábua da proa, e há letras por baixo da tinta." : $" Na proa, por baixo da tinta, lê-se {OldBoatName}.";
            actions.Insert(0, name.FoundAt is null ? new SheetAction(SheetCommand.GoThere, "Ir ler as letras") : new SheetAction(SheetCommand.ReadDiscovery, "Ler o nome antigo"));
        }

        return new Sheet($"O casco do {BoatName}", state,
            [new SheetLine("Madeira nas tábuas", $"{wreck.Amount} de {capacity}", (float)wreck.Amount / capacity, ResourceKind.Wood)], actions);
    }

    public static string WreckVowWarning() =>
        $"A vila prometeu: \"{Words(VowKind.Wreck)}\"\n\nTirar as tábuas quebra essa palavra. Todos vão se lembrar, e quem veio nele mais ainda.\n\nDesmontar mesmo assim?";

    /// <summary>O que as pessoas comentam na noite da promessa e no dia seguinte.</summary>
    public static IReadOnlyList<string> VowLines(Vow vow, bool isTouched) => vow.State == VowState.Broken
        ? isTouched ? ["Eu acreditei naquela tábua.", "Então era só uma tábua."] : ["A palavra durou pouco.", "Melhor nem olhar para aquela tábua."]
        : TurnLines(vow, isTouched) ?? vow.Kind switch
        {
            VowKind.Forest when isTouched => ["Meu pai ia gostar de ler isso.", "Que fique alguma sombra."],
            VowKind.Forest => ["Mata não volta de um dia para o outro."],
            VowKind.Wreck when isTouched => ["Ele nos trouxe até aqui.", "Ainda ouço aquela madeira estalando."],
            VowKind.Wreck => ["Vocês vieram mesmo naquilo?"],
            VowKind.OpenDoor when isTouched => ["Eu sei o que é bater na porta dos outros.", "Alguém abriu lugar para mim."],
            VowKind.OpenDoor => ["Sempre cabe mais um."],
            _ when isTouched => ["Desta vez, ninguém fica para trás.", "Divide, que dá."],
            _ => ["Pão dividido rende mais."],
        };
}
