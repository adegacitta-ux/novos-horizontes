using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>As dicas dos controles e de onde fica cada informação, com as teclas que o jogador escolheu.</summary>
public static partial class Texts
{
    public const string HintDone = "✓ Isso mesmo";
    public const string HintsSkipped = "Dicas desligadas. Para reler, abra História, embaixo, e depois Caderno. Para vê-las de novo, vá ao Menu, em Controles.";
    public const string HintsRestarted = "As dicas vão aparecer de novo na partida.";

    public static (string Title, string Text) Describe(HintKind hint, Colony colony) => hint switch
    {
        HintKind.Walk => ("Andar", "Clique no chão, e o fundador vai até lá."),
        HintKind.Goal => (
            "O que fazer agora",
            "Neste cartão ficam a meta e o próximo passo. Clique nele para ver o motivo e o que aconteceu. A seta amarela no mapa mostra onde é."),
        HintKind.DayTwo => (
            "Começou o segundo dia",
            "A primeira noite ficou para trás. Confira o estoque e as necessidades de cada morador. Comece pelo que não pode esperar: água e comida. Use o cartão de objetivo à direita para ver a necessidade atual e a seta no mapa para encontrar o lugar. Em Moradores, distribua tarefas. Depois, abra Trabalho e entre em Ferramentas: ali você vê quais ferramentas podem ser fabricadas, quais estão faltando e os materiais necessários. Não precisa fazer tudo sozinho; escolha o que ajuda nas necessidades atuais."),
        HintKind.Work => (
            "Trabalhar",
            "Passe o mouse por uma árvore, pela água ou por um arbusto: uma linha no canto de baixo diz o que é. Clique, e o fundador vai trabalhar ali."),
        HintKind.Build => (
            "Construir",
            "Em Construir, escolha a obra e clique em um lugar do chão. Verde pode, vermelho não pode. Esc desiste."),
        HintKind.Zoom => ("Aproximar e afastar", "Gire a roda do mouse, ou use os dois botões de lupa no canto de baixo."),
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
            "Acelerar e desacelerar o tempo",
            $"Os botões no alto mudam a velocidade: {KeyBindings.NameOf("time_normal")} é normal, {KeyBindings.NameOf("time_fast")} acelera e {KeyBindings.NameOf("time_fastest")} acelera ainda mais. {KeyBindings.NameOf("time_pause")} pausa para você observar, escolher tarefas e dar ordens. Você pode mudar a velocidade a qualquer momento."),
        HintKind.People => (
            "As pessoas",
            $"Abra Moradores, embaixo, e clique no nome de {Companion(colony)}, ou na própria pessoa, no mapa. Você vê como ela está, o que faz e do que precisa."),
        HintKind.Assignments => (
            "Distribuir tarefas",
            "Em Moradores, use o menu ao lado do nome de cada pessoa para escolher no que ela vai trabalhar: água, comida, madeira, pedra, pesca, caça ou construção. A escolha vale para aquela pessoa; observe a atividade para confirmar o que ela conseguiu fazer."),
        HintKind.Priorities => (
            "Prioridades do grupo",
            "Depois que a comunidade se firma, abra Trabalho e escolha Prioridades. Aumente ou diminua cada meta para orientar o grupo inteiro. Os rostos mostram quem está trabalhando em cada objetivo; ninguém é teleportado e as necessidades urgentes ainda influenciam as escolhas."),
        HintKind.Clock => (
            "O dia e o clima",
            "Em cima, à esquerda, ficam o dia, o ano, o mês, a estação, a hora, o céu e a temperatura. Cada estação muda o que a ilha dá."),
        HintKind.Tools => ("As ferramentas", "Em Trabalho, na página Ferramentas, você escolhe o que fabricar e vê o que falta para cada ferramenta."),
        HintKind.Chronicle => ("A história do grupo", "Em História, a Crônica guarda o que aconteceu, dia a dia, e quem estava lá."),
        HintKind.Menu => (
            "Salvar e ajustar",
            "O jogo salva sozinho a cada amanhecer. No Menu, em cima, ou com Esc, você salva quando quiser e muda som, tela e teclas."),
        _ => ("Reler quando quiser", "Em História, a página Caderno guarda tudo o que o jogo já explicou, inclusive os controles e onde fica cada informação."),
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
        HintKind.DayTwo => ("Ana", "A noite passou. Vamos ver quem precisa de água e comida antes de pensar no resto."),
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
            HintKind.Assignments => ("Bento", "Se cada um pegar uma tarefa, a gente consegue cuidar de mais coisas."),
            HintKind.Priorities => ("Clara", "Diga o que vem primeiro. A gente se organiza, mas cada um ainda tem seu jeito."),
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
        "Aproximar e afastar: gire a roda do mouse, ou use os botões de lupa no canto de baixo.\n\n" +
        $"Mover: {KeyBindings.NameOfMoves()}, o botão direito arrastado ou o mouse na borda da tela levam a câmera a outro lugar, e ela fica lá.\n\n" +
        $"Voltar: {KeyBindings.NameOf("camera_home")}, ou o botão ao lado das lupas, acompanha o fundador de novo. {KeyBindings.NameOf("camera_camp")} mostra o acampamento.\n\n" +
        $"Girar, só no mundo em 3D: {KeyBindings.NameOf("camera_turn_left")} e {KeyBindings.NameOf("camera_turn_right")}, ou arraste com o botão do meio do mouse.\n\n" +
        "As teclas podem ser trocadas no menu, em Controles. Lá também dá para ver as dicas de novo.";

    private const string ScreenLesson =
        "Em cima: o dia, a hora, o céu e a temperatura; o que o grupo tem guardado; as velocidades, o som e o Menu. Passe o mouse em um desenho para ler o nome.\n\n" +
        "À direita: a meta e o próximo passo. Clique no cartão para ver o motivo, o que preocupa e o que acabou de acontecer.\n\n" +
        "Embaixo: Construir tem as obras; Moradores, as pessoas e as casas; Trabalho, as prioridades e as ferramentas; Armazém, o estoque, as moedas, " +
        "os negócios e o banco; História, a Crônica, o jornal e esta página. Cada um aparece quando a vila precisa dele.\n\n" +
        "Nos cantos de baixo: à esquerda, o que está sob o mouse; à direita, os botões da câmera.\n\n" +
        "No mapa: clique em uma construção pronta para ver para que serve e o que dá para fazer nela.\n\n" +
        "Sem mouse: Enter contorna um botão em dourado. As setas ou Tab passam aos outros, Enter usa e Esc volta. O Espaço continua sendo a pausa.";
}
