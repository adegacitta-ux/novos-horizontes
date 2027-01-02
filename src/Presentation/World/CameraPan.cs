using Godot;

namespace NovosHorizontes.Presentation.World;

/// <summary>Quanto a câmera anda com as teclas ou com o mouse na borda da janela, como nos jogos de estratégia.</summary>
public partial class CameraPan : Node
{
    /// <summary>Faixa junto à borda, em pontos da tela; estreita, para não atrapalhar os botões dos cantos.</summary>
    private const float Margin = 6f;

    /// <summary>Pontos da tela por segundo, e quanto tempo leva para chegar a isso.</summary>
    private const float Speed = 900f;
    private const float RampSeconds = 0.35f;

    private bool _isInside;
    private Vector2 _mouse;
    private float _ramp;

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseEnter)
        {
            _isInside = true;
        }
        else if (what == NotificationWMMouseExit || what == NotificationWMWindowFocusOut)
        {
            _isInside = false;
        }
    }

    public override void _Input(InputEvent @event)
    {
        // Ao voltar para a janela com o mouse já dentro dela, não há outro aviso de entrada.
        if (@event is InputEventMouseMotion { Device: not Hud.GameHud.KeyboardMouse } motion)
        {
            _isInside = true;
            _mouse = motion.Position;
        }
    }

    /// <summary>Quanto andar neste quadro, em pontos da tela; zero sem tecla e longe da borda.</summary>
    /// <param name="hasEdge">Se a borda da janela também move a câmera.</param>
    /// <param name="areArrowsBusy">Se as setas estão andando pelos painéis, e não pelo mapa.</param>
    public Vector2 Read(bool hasEdge, bool areArrowsBusy, double delta)
    {
        var size = GetViewport().GetVisibleRect().Size;
        var isTyping = GetViewport().GuiGetFocusOwner() is LineEdit;
        var way = isTyping || areArrowsBusy ? Vector2.Zero : Input.GetVector("camera_left", "camera_right", "camera_up", "camera_down");
        if (way == Vector2.Zero && hasEdge && _isInside && !Input.IsActionPressed("camera_drag"))
        {
            way = new Vector2(Side(_mouse.X, size.X), Side(_mouse.Y, size.Y));
        }

        if (way == Vector2.Zero)
        {
            _ramp = 0f;
            return way;
        }

        _ramp = Mathf.MoveToward(_ramp, 1f, (float)delta / RampSeconds);
        return way.Normalized() * Speed * Mathf.Lerp(0.25f, 1f, _ramp) * (float)delta;

        static float Side(float at, float size) => at <= Margin ? -1f : at >= size - 1f - Margin ? 1f : 0f;
    }
}
