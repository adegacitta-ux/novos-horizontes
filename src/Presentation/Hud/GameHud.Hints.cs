using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// As dicas dos controles: uma por vez, sempre no mesmo lugar, acima da barra de baixo, com uma moldura no que elas
/// explicam. Não param o tempo e somem quando o jogador faz o que elas dizem. Ver docs/TUTORIAL_AND_KNOWLEDGE.md, seção 3.2.
/// </summary>
public partial class GameHud
{
    /// <summary>Respiro entre uma dica e outra, e por quanto tempo fica o sinal de que deu certo.</summary>
    private const double HintPause = 2.5;
    private const double HintDoneSeconds = 1.4;

    /// <summary>Com menos largura que esta, a dica fica só com o que é preciso fazer, para não cobrir o mapa.</summary>
    private const float WideHint = 330f;

    private readonly HBoxContainer _hintGlyphs = new() { SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _hintTitle = new() { Name = "HintTitle" };
    private readonly Label _hintText = new() { Name = "HintText", AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _hintVoice = new() { Name = "HintVoice", AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly HBoxContainer _hintButtons = new();
    private readonly Panel _hintFrame = new() { Name = "HintFrame", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private PanelContainer _hintPanel = null!;
    private HintKind? _hint;
    private const int HintMargin = 12;
    private double _hintWait = 1;
    private double _hintDone;
    private double _hintAge;

    /// <summary>O que o jogador já sabe dos controles.</summary>
    public Hints Hints { get; set; } = null!;

    private void AddHints()
    {
        var outline = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("ecc873") };
        outline.SetBorderWidthAll(2);
        outline.SetCornerRadiusAll(4);
        _hintFrame.AddThemeStyleboxOverride("panel", outline);
        AddChild(_hintFrame);

        _hintTitle.AddThemeColorOverride("font_color", new Color("ecc873"));
        _hintTitle.AddThemeFontSizeOverride("font_size", 15);
        _hintGlyphs.AddThemeConstantOverride("separation", 4);
        var know = CreateButton("Entendi");
        know.Pressed += () =>
        {
            if (_hint is { } hint)
            {
                Hints.Learn(hint);
                EndHint();
            }
        };
        var skip = CreateButton("Desligar as dicas");
        skip.Modulate = new Color(1, 1, 1, 0.7f);
        skip.Pressed += () =>
        {
            Hints.Skip();
            EndHint();
            ShowToast(Texts.HintsSkipped);
        };
        _hintButtons.AddThemeConstantOverride("separation", 8);
        _hintButtons.AddChild(know);
        _hintButtons.AddChild(skip);
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddChild(_hintTitle);
        _hintVoice.AddThemeColorOverride("font_color", new Color("b9ab8b"));
        words.AddChild(_hintVoice);
        words.AddChild(_hintText);
        words.AddChild(_hintButtons);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(_hintGlyphs);
        row.AddChild(words);
        _hintPanel = CreatePanel(0.95f);
        _hintPanel.Name = "Hint";
        _hintPanel.Visible = false;
        var style = (StyleBoxFlat)_hintPanel.GetThemeStylebox("panel");
        style.BorderColor = new Color("8a744a");
        style.SetBorderWidthAll(1);
        style.SetContentMarginAll(11);
        _hintPanel.AddChild(row);
        AddChild(_hintPanel);

        // Quem gira a roda com o mouse em cima da dica também aproxima: é o que ela pede.
        _hintPanel.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel)
            {
                Input.ParseInputEvent(new InputEventAction { Action = wheel.ButtonIndex == MouseButton.WheelUp ? "camera_zoom_in" : "camera_zoom_out", Pressed = true });
            }
        };
    }

    private void HideHints() => _hintPanel.Visible = _hintFrame.Visible = false;

    private void EndHint() => (_hint, _hintWait, _hintDone) = (null, HintPause, 0);

    private void RefreshHints(Colony colony, double delta)
    {
        LearnFromPanels();
        if (IsBlocking || colony.IsOver)
        {
            HideHints();
            return;
        }

        if (_hint is { } current && Hints.IsLearned(current))
        {
            if (_hintDone == 0)
            {
                _hintTitle.Text = Texts.HintDone;
                _hintText.Visible = _hintButtons.Visible = false;
            }

            _hintDone += delta;
            if (_hintDone >= HintDoneSeconds)
            {
                EndHint();
            }
        }
        else if (_hint is { } shown && !IsUseful(shown, colony))
        {
            EndHint();
        }
        else if (_hint is null)
        {
            _hintWait -= delta;
            if (_hintWait <= 0 && Hints.Next(colony.Time.Day, k => IsUseful(k, colony)) is { } next)
            {
                StartHint(next, colony);
            }
        }

        _hintAge += delta;
        PlaceHint();
    }

    /// <summary>Abrir o painel de que a dica fala já é aprender onde ele fica.</summary>
    private void LearnFromPanels()
    {
        Learn(_personFrame.Visible, HintKind.People);
        Learn(_toolFrame.Visible, HintKind.Tools);
        Learn(_chroniclePanel.IsVisibleInTree(), HintKind.Chronicle);
        Learn(_knowledgePanel.IsVisibleInTree(), HintKind.Knowledge);
        Learn(Menu.Visible && !Menu.IsTitle, HintKind.Menu);

        void Learn(bool isOpen, HintKind kind)
        {
            if (isOpen)
            {
                Hints.Learn(kind);
            }
        }
    }

    /// <summary>Uma dica só aparece quando dá para fazer, naquela hora, o que ela ensina.</summary>
    private bool IsUseful(HintKind kind, Colony colony) => kind switch
    {
        HintKind.Walk or HintKind.Goal or HintKind.Zoom or HintKind.Pan => true,
        HintKind.DayTwo => colony.IsFirstWeek && colony.Time.Day == 2,
        HintKind.Home => Hints.IsLearned(HintKind.Pan),
        HintKind.Turn => _turnButtons[0].Visible,
        HintKind.Build => colony.Mission != MissionStage.Landing && NextBuild() is not null,
        HintKind.Assignments => !colony.IsSettlement && colony.Mission != MissionStage.Landing && _peopleFrame.Visible,
        HintKind.Priorities => colony.IsSettlement && Hints.IsLearned(HintKind.People),
        HintKind.Tools => _tools.Visible,
        HintKind.Chronicle => _chronicle.Visible,

        // Na chegada só importa andar e olhar; o resto vem com o acampamento.
        _ => colony.Mission != MissionStage.Landing,
    };

    private Button? NextBuild() => _buildButtons.Values.FirstOrDefault(b => b is { Visible: true, Disabled: false });

    private void StartHint(HintKind kind, Colony colony)
    {
        (_hint, _hintDone, _hintAge) = (kind, 0, 0);
        (_hintTitle.Text, _hintText.Text) = Texts.Describe(kind, colony);
        _hintVoice.Text = Texts.VoiceOf(kind, colony) ?? "";
        _hintText.Visible = _hintButtons.Visible = true;
        foreach (var child in _hintGlyphs.GetChildren())
        {
            _hintGlyphs.RemoveChild(child);
            child.QueueFree();
        }

        Control[] glyphs = kind switch
        {
            HintKind.Walk or HintKind.Work or HintKind.People or HintKind.Assignments => [new ControlGlyph(Gesture.Click)],
            HintKind.Priorities => [CreateIcon("priorities")],
            HintKind.Goal => [new ControlGlyph(Gesture.Arrow)],
            HintKind.Zoom => [new ControlGlyph(Gesture.Wheel)],
            HintKind.Pan => [new ControlGlyph(Gesture.DragRight)],
            HintKind.Home => [CreateKey("camera_home")],
            HintKind.Turn => [CreateKey("camera_turn_left"), CreateKey("camera_turn_right")],
            HintKind.Time => [CreateKey("time_pause"), CreateKey("time_normal"), CreateKey("time_fast"), CreateKey("time_fastest")],
            HintKind.Build => [CreateIcon("hammer")],
            HintKind.Stock => [CreateIcon("stock")],
            HintKind.Tools => [CreateIcon("axe")],
            HintKind.Chronicle => [CreateIcon("chronicle")],
            HintKind.Knowledge => [CreateIcon("knowledge")],
            _ => [],
        };
        foreach (var glyph in glyphs)
        {
            _hintGlyphs.AddChild(glyph);
        }
    }

    private static TextureRect CreateIcon(string name) => new()
    {
        Texture = Sprites.Icon(name),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(34, 34),
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Uma tecla desenhada, com a letra que o jogador escolheu para a ação.</summary>
    private static PanelContainer CreateKey(string action)
    {
        var cap = new StyleBoxFlat { BgColor = new Color("cdbf9f"), BorderColor = new Color("8a7d62"), BorderWidthBottom = 4 };
        cap.SetCornerRadiusAll(4);
        (cap.ContentMarginLeft, cap.ContentMarginRight, cap.ContentMarginTop, cap.ContentMarginBottom) = (10, 10, 4, 8);
        var name = new Label { Text = KeyBindings.FirstNameOf(action), HorizontalAlignment = HorizontalAlignment.Center };
        name.AddThemeColorOverride("font_color", new Color("1d1b17"));
        name.AddThemeFontSizeOverride("font_size", 15);
        var key = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        key.AddThemeStyleboxOverride("panel", cap);
        key.AddChild(name);
        return key;
    }

    /// <summary>A parte da tela de que a dica fala; nula quando ela fala do mundo.</summary>
    private Control? TargetOf(HintKind kind) => kind switch
    {
        HintKind.Goal => _reportsFrame,
        HintKind.Work => _cellPanel,
        HintKind.Build => Inside(NextBuild(), DockGroup.Build),
        HintKind.Zoom or HintKind.Turn or HintKind.Home => _cameraButtons,
        HintKind.Stock => _stock,
        HintKind.Time => _speedButtons[0].GetParent<Control>(),
        HintKind.DayTwo => _dock[DockGroup.Work],
        HintKind.Clock => _clock,
        HintKind.People or HintKind.Assignments => _peopleFrame.Visible ? _peopleFrame : _dock[DockGroup.People],
        HintKind.Priorities => _dock[DockGroup.Work],
        HintKind.Tools => Inside(_tools, DockGroup.Work),
        HintKind.Chronicle => Inside(_chronicle, DockGroup.Story),
        HintKind.Menu => _menuButton,
        HintKind.Knowledge => Inside(_knowledge, DockGroup.Story),
        _ => null,
    };

    /// <summary>O botão, se o grupo dele está aberto; senão, o grupo, que é o primeiro clique.</summary>
    private Control Inside(Control? button, DockGroup group) => button is not null && button.IsVisibleInTree() ? button : _dock[group];

    private void PlaceHint()
    {
        // A mesma largura dos avisos do alto, para não passar por cima das colunas dos lados.
        var width = _toast.CustomMinimumSize.X;
        _hintGlyphs.Visible = width >= WideHint && _hintGlyphs.GetChildCount() > 0;
        _hintVoice.Visible = width >= WideHint && _hintText.Visible && _hintVoice.Text != "";
        _hintPanel.CustomMinimumSize = new Vector2(_hintText.Visible ? width : 0, 0);
        _hintPanel.ResetSize();

        // A bandeja de obras é alta: em cima dela, a dica ficaria no meio da tela, onde se joga.
        var isBeside = _buildHeader.IsVisibleInTree() && !_peopleFrame.Visible && !_personFrame.Visible;
        _hintPanel.Position = new Vector2(
            isBeside ? HintMargin : (Size.X - _hintPanel.Size.X) / 2, (_buildFrame.GlobalPosition.Y / _scale) - _hintPanel.Size.Y - 10);
        // Surge aos poucos: o tamanho leva um instante para se ajustar ao texto.
        _hintPanel.Modulate = new Color(1, 1, 1, (float)Mathf.Clamp((_hintAge - 0.1) * 4, 0, 1));
        _hintPanel.Visible = _hint is not null && !IsUnderPanel(_hintPanel);
        var target = _hintPanel.Visible && _hintDone == 0 ? TargetOf(_hint!.Value) : null;
        _hintFrame.Visible = target is not null && target.IsVisibleInTree();
        if (_hintFrame.Visible)
        {
            var area = target!.GetGlobalRect();
            _hintFrame.Position = (area.Position / _scale) - new Vector2(4, 4);
            _hintFrame.Size = target.Size + new Vector2(8, 8);
            _hintFrame.Modulate = new Color(1, 1, 1, 0.65f + (0.35f * Mathf.Sin((float)_pulse * 4f)));
        }
    }
}
