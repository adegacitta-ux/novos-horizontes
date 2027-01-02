using System.Runtime.CompilerServices;
using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>
/// O movimento da interface: curto, para mostrar de onde cada painel vem. Quem liga "Reduzir movimento" vê tudo já no lugar.
/// O mundo (vento, fogo, chuva e gente andando) não passa por aqui.
/// </summary>
public static class Motion
{
    /// <summary>Quanto dura a entrada de um painel.</summary>
    public const double EnterSeconds = 0.28;

    /// <summary>Se o jogador pediu menos movimento.</summary>
    public static bool IsReduced { get; set; }

    private static readonly ConditionalWeakTable<Control, Tween> Running = [];

    /// <summary>Um brilho que vai e vem, ou o meio dele, parado, para quem pediu menos movimento.</summary>
    public static float Wave(double elapsed, float speed) => IsReduced ? 0.5f : Mathf.Sin((float)elapsed * speed);

    /// <summary>
    /// Traz o painel de um lado até o lugar dele. Só o desenho anda: o lugar e os cliques valem desde o começo, e nada em
    /// volta se mexe.
    /// </summary>
    public static void Enter(Control panel, Vector2 from, double seconds = EnterSeconds)
    {
        Finish(panel);
        if (IsReduced || !panel.IsInsideTree())
        {
            return;
        }

        (panel.OffsetTransformEnabled, panel.OffsetTransformVisualOnly, panel.OffsetTransformPosition) = (true, true, from);
        panel.Modulate = Colors.Transparent;
        var tween = panel.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(panel, "offset_transform_position", Vector2.Zero, seconds);
        tween.TweenProperty(panel, "modulate", Colors.White, seconds * 0.7);
        Running.Add(panel, tween);
        tween.Chain().TweenCallback(Callable.From(() => panel.OffsetTransformEnabled = false));
    }

    /// <summary>Põe o painel no lugar, inteiro, sem esperar a entrada terminar.</summary>
    public static void Finish(Control panel)
    {
        if (Running.TryGetValue(panel, out var tween))
        {
            tween.Kill();
            Running.Remove(panel);
        }

        (panel.Modulate, panel.OffsetTransformEnabled) = (Colors.White, false);
    }

    /// <summary>Acende devagar, sem sair do lugar.</summary>
    public static void Appear(Control panel, double seconds) => Enter(panel, Vector2.Zero, seconds);
}
