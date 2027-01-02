using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Os painéis sem mouse: Enter acende um contorno dourado, as setas e Tab o levam de botão em botão, Enter usa o que está
/// contornado e Esc volta. O foco do Godot fica de fora porque nele o Espaço aperta o botão, e aqui o Espaço é a pausa.
/// Ver docs/UI_UX.md, seção 19.9.
/// </summary>
public partial class GameHud
{
    /// <summary>Marca o botão que faz o mesmo que o cartão em volta dele.</summary>
    internal const string SameAsCard = "same_as_card";

    /// <summary>De onde vêm os cliques feitos pelas teclas, para a borda da tela não levar a câmera por causa deles.</summary>
    internal const int KeyboardMouse = 64;

    private const float RingGap = 3;
    private const float CaptionWidth = 380;

    /// <summary>Um alvo fora da linha da seta vale menos que outro mais longe, mas à frente.</summary>
    private const float SidewaysCost = 2.5f;

    /// <summary>Quantos quadros um painel que acabou de abrir tem para arrumar o que mostra.</summary>
    private const int SettleFrames = 3;

    private readonly Panel _ring = new() { Name = "KeyboardRing", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly PanelContainer _captionFrame = new() { Name = "KeyboardCaption", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _caption = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Dictionary<Control, bool> _wasShown = [];
    private bool _isByKeyboard;
    /// <summary>Aceso só para responder a uma pergunta: respondida, as setas voltam à câmera.</summary>
    private bool _isForAnswer;
    private bool _isPushing;
    private bool _wasBlocking;
    private Control? _current;
    private Control? _opened;
    private int _openedWait;
    private string _currentName = "";
    private Vector2 _currentPlace;

    /// <summary>Onde o mouse de verdade está; fora da janela enquanto ele não aparece.</summary>
    private Vector2 _mouse = new(-100, -100);
    private Control? _layer;

    /// <summary>Se as setas estão andando pelos painéis, e não levando a câmera.</summary>
    public bool AreArrowsBusy => _isByKeyboard && (Input.IsPhysicalKeyPressed(Key.Left) || Input.IsPhysicalKeyPressed(Key.Right)
        || Input.IsPhysicalKeyPressed(Key.Up) || Input.IsPhysicalKeyPressed(Key.Down));

    /// <summary>De que lado cada painel entra.</summary>
    private (Control[] Panels, Vector2 From)[] Entrances =>
    [
        ([_peopleFrame, _personFrame], new Vector2(-48, 0)),
        ([_priorityFrame, _toolFrame, _stockFrame, _circleFrame, _thingFrame, _soundFrame], new Vector2(48, 0)),
        ([_tray], new Vector2(0, 32)),
        ([_storyFrame], new Vector2(0, 36)),
    ];

    private IEnumerable<Control> EnteringPanels => Entrances.SelectMany(e => e.Panels);

    /// <summary>Apaga o contorno; falso se ele já estava apagado.</summary>
    public bool LeaveKeyboard()
    {
        var was = _isByKeyboard;
        _isByKeyboard = false;
        (_current, _opened) = (null, null);
        _ring.Visible = _captionFrame.Visible = false;
        return was;
    }

    public override void _Input(InputEvent @event)
    {
        if (_isPushing)
        {
            return;
        }

        if (@event is InputEventMouse mouse)
        {
            _mouse = mouse.Position;
            if (@event is InputEventMouseButton { Pressed: true })
            {
                LeaveKeyboard();
            }

            return;
        }

        if (@event is InputEventKey { Pressed: true } key && !key.CtrlPressed && !key.AltPressed && !key.MetaPressed && TakeKey(key))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        EnterPanels();
        RefreshRing();
    }

    private void AddRing()
    {
        var line = new StyleBoxFlat { DrawCenter = false, BorderColor = MenuStyle.Gold, ShadowColor = new Color(0, 0, 0, 0.55f), ShadowSize = 3 };
        line.SetBorderWidthAll(3);
        line.SetCornerRadiusAll(5);
        _ring.AddThemeStyleboxOverride("panel", line);
        AddChild(_ring);
        var pill = HudStyle.Pill(0.95f);
        pill.BorderColor = MenuStyle.OldGold;
        pill.SetBorderWidthAll(1);
        pill.SetCornerRadiusAll(6);
        _captionFrame.AddThemeStyleboxOverride("panel", pill);
        HudStyle.Write(_caption, 15, HudStyle.Text);
        _captionFrame.AddChild(_caption);
        AddChild(_captionFrame);
    }

    /// <summary>Verdadeiro se a tecla era do contorno.</summary>
    private bool TakeKey(InputEventKey key)
    {
        if (Layer() is not { } layer)
        {
            return false;
        }

        var code = key.Keycode is Key.Up or Key.Down or Key.Left or Key.Right or Key.Tab or Key.Backtab or Key.Enter or Key.KpEnter ? key.Keycode : Key.None;
        if (code == Key.None)
        {
            return false;
        }

        // Quem está escrevendo usa as setas no texto; Tab e Enter saem dele.
        if (GetViewport().GuiGetFocusOwner() is LineEdit field)
        {
            if (!_isByKeyboard || code is not (Key.Tab or Key.Backtab or Key.Enter or Key.KpEnter))
            {
                return false;
            }

            field.ReleaseFocus();
            return true;
        }

        var isEnter = code is Key.Enter or Key.KpEnter;
        if (!_isByKeyboard)
        {
            // Nas perguntas qualquer uma dessas teclas acende; na partida as setas são da câmera, e Tab abre as colunas.
            var isWaiting = IsDialogOpen || Ending.IsBookOpen;
            if (key.Echo || (!isEnter && !isWaiting) || (isEnter && IsDialogOpen && IsOnlyToContinue))
            {
                return false;
            }

            (_isByKeyboard, _isForAnswer) = (true, IsDialogOpen);
            _layer = layer;
            Choose(First(layer));
            return true;
        }

        if (isEnter)
        {
            if (!key.Echo && !(IsDialogOpen && Time.GetTicksMsec() - _dialogOpenedAt < DialogGuardMsec))
            {
                Callable.From(Use).CallDeferred();
            }
        }
        else if (code is Key.Tab or Key.Backtab)
        {
            Step(layer, key.ShiftPressed || code == Key.Backtab ? -1 : 1);
        }
        else
        {
            Move(layer, code switch
            {
                Key.Up => Vector2.Up,
                Key.Down => Vector2.Down,
                Key.Left => Vector2.Left,
                _ => Vector2.Right,
            });
        }

        return true;
    }

    /// <summary>O que está por cima de tudo e pode ser usado agora; nulo no menu, que tem foco próprio, e nas cenas.</summary>
    private Control? Layer() => Menu.Visible || Narration.Visible ? null
        : _dialog.Visible ? _dialogFrame
        : _coldShade.Visible ? _coldFrame
        : Ending.Visible ? (Ending.IsBookOpen ? Ending : null)
        : _buildFrame.Visible ? this : null;

    private List<Control> Candidates(Control layer)
    {
        List<Control> found = [];
        Collect(layer);
        return found;

        void Collect(Node node)
        {
            foreach (var child in node.GetChildren())
            {
                // Os botões da câmera já têm teclas próprias.
                if (child is not Control control || !control.Visible || control == _cameraFrame || control == Ending && layer == this)
                {
                    continue;
                }

                if (control.MouseFilter != MouseFilterEnum.Ignore && control.Size.X > 1 && !control.HasMeta(SameAsCard)
                    && (control is BaseButton { Disabled: false } or LineEdit { Editable: true } or Slider { Editable: true }
                        || (control is not BaseButton && control.MouseDefaultCursorShape == CursorShape.PointingHand)))
                {
                    found.Add(control);
                }

                Collect(control);
            }
        }
    }

    /// <summary>Começa pelo painel aberto; sem nenhum, pelos grupos de baixo.</summary>
    private Control? First(Control layer)
    {
        var all = Candidates(layer);
        if (layer != this)
        {
            return all.FirstOrDefault();
        }

        var open = EnteringPanels.Reverse().FirstOrDefault(p => p.IsVisibleInTree() && p != _tray) ?? (_tray.IsVisibleInTree() ? _tray : null);
        return (open is null ? null : FirstIn(open, all)) ?? all.FirstOrDefault(c => c is DockButton) ?? all.FirstOrDefault();
    }

    /// <summary>Dentro de um painel, o conteúdo vem antes de "Fechar", que Esc já faz.</summary>
    private static Control? FirstIn(Control panel, List<Control> all)
    {
        var inside = all.Where(panel.IsAncestorOf).ToList();
        return inside.FirstOrDefault(c => c is not (Button { Text: "Fechar" } or LineEdit)) ?? inside.FirstOrDefault();
    }

    private void Choose(Control? control)
    {
        _current = control;
        if (control is null)
        {
            return;
        }

        for (var parent = control.GetParent(); parent is not null and not GameHud; parent = parent.GetParent())
        {
            if (parent is ScrollContainer scroll)
            {
                scroll.EnsureControlVisible(control);
            }
        }

        Remember();
    }

    private void Remember() => (_currentName, _currentPlace) = (_current!.Name, _current.GetGlobalRect().GetCenter());

    private void Step(Control layer, int step)
    {
        var all = Candidates(layer);
        if (all.Count > 0)
        {
            var at = _current is null ? -1 : all.IndexOf(_current);
            Choose(all[Mathf.PosMod(at < 0 ? 0 : at + step, all.Count)]);
        }
    }

    /// <summary>O alvo mais perto na direção da seta. Em uma barra de volume, os lados mudam o valor.</summary>
    private void Move(Control layer, Vector2 way)
    {
        if (_current is Slider slider && way.X != 0)
        {
            slider.Value += way.X * (slider.MaxValue - slider.MinValue) / 20;
            return;
        }

        if (_current is null)
        {
            Choose(First(layer));
            return;
        }

        var from = _current.GetGlobalRect();
        var best = Candidates(layer)
            .Where(c => c != _current && !c.IsAncestorOf(_current) && !_current.IsAncestorOf(c))
            .Select(c => (Control: c, Cost: Cost(from, c.GetGlobalRect(), way)))
            .Where(c => c.Cost is not null)
            .OrderBy(c => c.Cost)
            .Select(c => c.Control)
            .FirstOrDefault();

        // Um cartão com botões dentro: a seta entra nele quando não há mais nada daquele lado.
        best ??= Candidates(layer).Where(c => c.IsAncestorOf(_current) || _current.IsAncestorOf(c)).FirstOrDefault(c => c != _current);
        if (best is not null)
        {
            Choose(best);
        }
    }

    private static float? Cost(Rect2 from, Rect2 to, Vector2 way)
    {
        var isSideways = way.X != 0;
        var ahead = (to.GetCenter() - from.GetCenter()).Dot(way);
        var gap = isSideways
            ? way.X > 0 ? to.Position.X - from.End.X : from.Position.X - to.End.X
            : way.Y > 0 ? to.Position.Y - from.End.Y : from.Position.Y - to.End.Y;
        if (ahead < 4 || gap < -6)
        {
            return null;
        }

        var (a0, a1, b0, b1) = isSideways ? (from.Position.Y, from.End.Y, to.Position.Y, to.End.Y) : (from.Position.X, from.End.X, to.Position.X, to.End.X);
        var aside = Mathf.Max(0, Mathf.Max(b0 - a1, a0 - b1));
        return Mathf.Max(0, gap) + (SidewaysCost * aside) + (0.1f * Mathf.Abs(((a0 + a1) - (b0 + b1)) / 2));
    }

    /// <summary>Usa o que está contornado como um clique usaria, para valer tudo o que o painel já faz com o mouse.</summary>
    private void Use()
    {
        if (_current is not { } target || !IsInstanceValid(target) || !target.IsVisibleInTree())
        {
            return;
        }

        if (target is LineEdit field)
        {
            field.GrabFocus();
            return;
        }

        var viewport = GetViewport();
        _isPushing = true;
        if (PointOn(target) is { } place)
        {
            viewport.PushInput(Press(place, true), true);
            viewport.PushInput(Press(place, false), true);
        }
        else if (target is BaseButton button)
        {
            // Outro painel por cima: o botão ainda responde a quem chegou nele pelo teclado.
            if (button.ToggleMode)
            {
                button.ButtonPressed = !button.ButtonPressed;
            }

            button.EmitSignal(BaseButton.SignalName.Pressed);
        }

        viewport.PushInput(new InputEventMouseMotion { Device = KeyboardMouse, Position = _mouse, GlobalPosition = _mouse }, true);
        _isPushing = false;

        static InputEventMouseButton Press(Vector2 at, bool isDown) =>
            new() { Device = KeyboardMouse, Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = isDown, ButtonMask = isDown ? MouseButtonMask.Left : 0 };
    }

    /// <summary>Um ponto do alvo que o clique alcança, sem cair em outro botão que esteja dentro dele ou por cima.</summary>
    private Vector2? PointOn(Control target)
    {
        var (viewport, area) = (GetViewport(), target.GetGlobalRect());
        foreach (var part in new Vector2[] { new(0.5f, 0.5f), new(0.15f, 0.5f), new(0.5f, 0.15f), new(0.5f, 0.85f), new(0.85f, 0.5f), new(0.1f, 0.1f), new(0.9f, 0.1f), new(0.1f, 0.9f) })
        {
            var at = area.Position + (area.Size * part);
            viewport.PushInput(new InputEventMouseMotion { Device = KeyboardMouse, Position = at, GlobalPosition = at }, true);
            for (Node? node = viewport.GuiGetHoveredControl(); node is Control under; node = node.GetParent())
            {
                if (under == target)
                {
                    return at;
                }

                if (under is BaseButton or LineEdit or Slider || under.MouseDefaultCursorShape == CursorShape.PointingHand)
                {
                    break;
                }
            }
        }

        return null;
    }

    /// <summary>O painel que acabou de abrir entra pelo lado dele. Trocar um por outro no mesmo lugar não repete a entrada.</summary>
    private void EnterPanels()
    {
        var isBlocking = IsBlocking;
        foreach (var (panels, from) in Entrances)
        {
            var hadOne = panels.Any(p => _wasShown.GetValueOrDefault(p));
            foreach (var panel in panels)
            {
                var (was, isShown) = (_wasShown.GetValueOrDefault(panel), panel.IsVisibleInTree());
                _wasShown[panel] = isShown;
                if (!isShown || was || isBlocking || _wasBlocking)
                {
                    continue;
                }

                if (!hadOne)
                {
                    Motion.Enter(panel, from);
                }

                if (_isByKeyboard)
                {
                    (_opened, _openedWait) = (panel, SettleFrames);
                }
            }
        }

        _wasBlocking = isBlocking;
    }

    private void RefreshRing()
    {
        if (!_isByKeyboard)
        {
            return;
        }

        if (Layer() is not { } layer)
        {
            LeaveKeyboard();
            return;
        }

        // Uma pergunta que se abre ou se fecha leva o contorno junto, e um painel que se abre o recebe.
        if (layer != _layer)
        {
            if (_isForAnswer && !IsDialogOpen)
            {
                LeaveKeyboard();
                return;
            }

            (_layer, _current) = (layer, null);
        }

        if (_opened is not null && --_openedWait <= 0)
        {
            Choose(_opened.IsVisibleInTree() ? FirstIn(_opened, Candidates(layer)) ?? _current : _current);
            _opened = null;
        }

        if (_current is null || !IsInstanceValid(_current) || !_current.IsVisibleInTree() || _current is BaseButton { Disabled: true })
        {
            // A lista foi escrita de novo, ou o painel se fechou: fica no de mesmo nome ou no mais perto de onde estava.
            var all = Candidates(layer);
            var near = all.Where(c => c.Name == _currentName).Concat(all.OrderBy(c => c.GetGlobalRect().GetCenter().DistanceSquaredTo(_currentPlace))).FirstOrDefault();
            Choose(_current is null ? First(layer) : near);
        }

        if (_current is null)
        {
            _ring.Visible = _captionFrame.Visible = false;
            return;
        }

        Remember();
        var area = _current.GetGlobalRect();
        _ring.Position = (area.Position / _scale) - new Vector2(RingGap, RingGap);
        _ring.Size = (area.Size / _scale) + new Vector2(2 * RingGap, 2 * RingGap);
        _ring.Visible = true;
        ShowCaption(_current);
    }

    /// <summary>O que o mouse parado em cima diria.</summary>
    private void ShowCaption(Control control)
    {
        var text = control.TooltipText;
        _captionFrame.Visible = text != "";
        if (text == "")
        {
            return;
        }

        _caption.Text = text;
        var (font, size) = (_caption.GetThemeFont("font"), _caption.GetThemeFontSize("font_size"));
        var wide = text.Split('\n').Max(l => font.GetStringSize(l, HorizontalAlignment.Left, -1, size).X) + 2;
        _caption.CustomMinimumSize = new Vector2(Mathf.Min(CaptionWidth, wide), 0);
        _captionFrame.ResetSize();
        var box = _captionFrame.Size;
        var below = _ring.Position.Y + _ring.Size.Y + 6;
        var y = below + box.Y > Size.Y - 4 ? _ring.Position.Y - box.Y - 6 : below;
        var x = _ring.Position.X + ((_ring.Size.X - box.X) / 2);
        _captionFrame.Position = new Vector2(Mathf.Clamp(x, 6, Mathf.Max(6, Size.X - box.X - 6)), Mathf.Max(4, y));
    }
}
