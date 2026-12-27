using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>As dicas dos controles e de onde fica cada informação, com as teclas que o jogador escolheu.</summary>
public static partial class Texts
{
    public const string HintDone = "✓ Isso mesmo";
    public const string HintsSkipped = "Dicas desligadas. Para reler, abra Conhecimento, na barra de baixo. Para vê-las de novo, vá ao Menu, em Controles.";
    public const string HintsRestarted = "As dicas vão aparecer de novo na partida.";

    public static (string Title, string Text) Describe(HintKind hint, Colony colony) => hint switch
    {
        HintKind.Walk => ("Andar", "Clique no chão, e o fundador vai até lá."),
        HintKind.Goal => (
            "O que fazer agora",
            "Na coluna da direita fica o próximo passo, com o motivo dele. A seta amarela no mapa mostra onde é."),
        HintKind.Work => (
            "Trabalhar",
            "Passe o mouse por uma árvore, pela água ou por um arbusto: a linha aqui embaixo diz o que é. Clique, e o fundador vai trabalhar ali."),
        HintKind.Build => (
            "Construir",
            "Clique no botão com o martelo e depois em um lugar do chão. Verde pode, vermelho não pode. Esc desiste."),
        HintKind.Zoom => ("Aproximar e afastar", "Gire a roda do mouse, ou use os dois botões de lupa aqui embaixo."),
        HintKind.Pan => (
            "Olhar em volta",
            $"{KeyBindings.NameOfMoves()} levam a câmera a outro lugar. Também dá para arrastar com o botão direito do mouse."),
        HintKind.Home => ("Voltar ao fundador", $"{KeyBindings.NameOf("camera_home")} traz a câmera de volta, e ela passa a acompanhar o fundador."),
        HintKind.Turn => (
            "Girar a câmera",
            $"{KeyBindings.NameOf("camera_turn_left")} e {KeyBindings.NameOf("camera_turn_right")} giram o mundo. Ou arraste com o botão do meio do mouse."),
        HintKind.Stock => (
            "O que o grupo tem",
            "Em cima fica o estoque, que é de todos. Passe o mouse em um ícone para saber o que ele é e quanto cabe."),
        HintKind.Time => (
            "O tempo",
            $"{KeyBindings.NameOf("time_pause")} para o tempo, e em pausa você ainda pode olhar tudo e dar ordens. " +
            $"{KeyBindings.NameOf("time_normal")}, {KeyBindings.NameOf("time_fast")} e {KeyBindings.NameOf("time_fastest")} mudam a velocidade, como os botões em cima."),
        HintKind.People => (
            "As pessoas",
            $"Clique no nome de {Companion(colony)}, à esquerda, ou na própria pessoa, no mapa. Você vê como ela está, o que faz e do que precisa."),
        HintKind.Clock => (
            "O dia e o clima",
            "Em cima, à esquerda, ficam o ano, a estação, o dia, a hora, o céu e a temperatura. Cada estação muda o que a ilha dá."),
        HintKind.Tools => ("As ferramentas", "Neste botão você escolhe o que fabricar e vê o que falta para cada ferramenta."),
        HintKind.Chronicle => ("A história do grupo", "A Crônica guarda o que aconteceu, dia a dia, e quem estava lá."),
        HintKind.Menu => (
            "Salvar e ajustar",
            "O jogo salva sozinho a cada amanhecer. No Menu, em cima, ou com Esc, você salva quando quiser e muda som, tela e teclas."),
        _ => ("Reler quando quiser", "Conhecimento guarda tudo o que o jogo já explicou, inclusive os controles e onde fica cada informação."),
    };

    /// <summary>
    /// Quem do grupo dá o motivo da dica, com uma fala curta. A tecla e o botão ficam no texto neutro, para ninguém da ilha
    /// falar de mouse. Nula quando a dica é só do jogo ou quando a pessoa não está mais aqui.
    /// </summary>
    public static string? VoiceOf(HintKind hint, Colony colony)
    {
        (string Name, string Line)? voice = hint switch
        {
            HintKind.Walk => ("Ana", "Ficar na areia não ajuda ninguém. Vamos ver o que há aqui."),
            HintKind.Goal => ("Clara", "Uma coisa de cada vez. Primeiro o que não pode esperar."),
            HintKind.Work => ("Bento", "Se cada um pegar em alguma coisa, a gente termina mais cedo."),
            HintKind.Build => ("Clara", "A madeira já dá. Diga onde, que a gente levanta."),
            HintKind.Zoom => ("Ana", "Olha de perto. De longe quase nada se vê."),
            HintKind.Pan => ("Bento", "E para lá do barco, o que será que tem?"),
            HintKind.Home => ("Clara", "Não se afaste demais da gente."),
            HintKind.Turn => ("Ana", "Atrás das árvores pode ter alguma coisa."),
            HintKind.Stock => ("Bento", "Vou contando o que temos. É de todos, e acaba."),
            HintKind.Time => ("Clara", "Pensar antes também é trabalhar."),
            HintKind.Clock => ("Bento", "De olho no céu. A noite não avisa duas vezes."),
            HintKind.People => ("Ana", "Pergunte como a gente está. Nem sempre alguém diz."),
            HintKind.Tools => ("Clara", "Com as mãos a gente faz. Com ferramenta, faz melhor."),
            HintKind.Chronicle => ("Ana", "Alguém precisa lembrar do que passamos."),
            HintKind.Knowledge => ("Clara", "O que se aprende aqui não pode se perder."),
            _ => null,
        };
        return voice is { } said && colony.People.Any(p => p is { IsAlive: true, IsFounder: false } && p.Name == said.Name) ? $"{said.Name}: “{said.Line}”" : null;
    }

    private static string Companion(Colony colony)
    {
        var others = colony.People.Where(p => p is { IsAlive: true, IsFounder: false }).Select(p => p.Name).ToList();
        return others.Contains("Bento") ? "Bento" : others.FirstOrDefault() ?? "alguém";
    }

    private static string CameraLesson =>
        "Aproximar e afastar: gire a roda do mouse, ou use os botões de lupa da barra de baixo.\n\n" +
        $"Mover: {KeyBindings.NameOfMoves()}, o botão direito arrastado ou o mouse na borda da tela levam a câmera a outro lugar, e ela fica lá.\n\n" +
        $"Voltar: {KeyBindings.NameOf("camera_home")}, ou o botão da barra de baixo, acompanha o fundador de novo. {KeyBindings.NameOf("camera_camp")} mostra o acampamento.\n\n" +
        $"Girar, só no mundo em 3D: {KeyBindings.NameOf("camera_turn_left")} e {KeyBindings.NameOf("camera_turn_right")}, ou arraste com o botão do meio do mouse.\n\n" +
        "As teclas podem ser trocadas no menu, em Controles. Lá também dá para ver as dicas de novo.";

    private const string ScreenLesson =
        "Em cima: o dia, a hora, o tempo que faz e a temperatura; as velocidades; o que o grupo tem guardado; o Menu e o som.\n\n" +
        "À esquerda: os moradores e o que cada um faz agora. Clique em um nome para ver a pessoa de perto.\n\n" +
        "À direita: a meta, o próximo passo, o que preocupa e o que acabou de acontecer.\n\n" +
        "Embaixo: o que dá para construir e os botões que abrem os painéis. Botões novos aparecem quando a vila precisa deles. " +
        "Logo abaixo deles, uma linha diz o que está sob o mouse.\n\n" +
        "No mapa: clique em uma construção pronta para ver para que serve e o que dá para fazer nela.";
}
