using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A narração da abertura: as frases acendem uma a uma sobre a parte de baixo da cena, que escurece para elas.</summary>
public sealed partial class NarrationPanel : Control
{
    private const float TextWidth = 900;
    private const float FadeSeconds = 0.9f;

    private readonly TextureRect _shade = new()
    {
        Texture = new GradientTexture2D
        {
            Gradient = new Gradient { Offsets = [0f, 0.45f, 1f], Colors = [new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.55f), new Color(0, 0, 0, 0.82f)] },
            FillFrom = Vector2.Zero,
            FillTo = Vector2.Down,
            Width = 4,
            Height = 128,
        },
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private readonly RichTextLabel _text = new()
    {
        Name = "Story",
        BbcodeEnabled = true,
        FitContent = true,
        ScrollActive = false,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private readonly Label _hint = new() { Name = "Hint", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Button _skip = new() { Name = "Skip", Text = "Pular", CustomMinimumSize = new Vector2(104, 38), MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.All };
    public event Action? SkipRequested;
    private IReadOnlyList<(string Sentence, float At)> _sentences = [];
    private string _told = "";
    private string _shown = "";

    public NarrationPanel()
    {
        Name = "Narration";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    /// <summary>O texto inteiro da cena, mesmo antes de todas as frases acenderem.</summary>
    public string Told => _told;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // A letra dos livros: é a primeira página da Crônica que se ouve.
        _text.AddThemeFontOverride("normal_font", BookParts.Font());
        _text.AddThemeFontSizeOverride("normal_font_size", 24);
        _text.AddThemeConstantOverride("line_separation", 2);
        _text.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f));
        _text.AddThemeConstantOverride("outline_size", 5);
        _hint.AddThemeFontSizeOverride("font_size", 12);
        _hint.Modulate = new Color(1, 1, 1, 0.6f);
        HudStyle.Write(_skip, 16, MenuStyle.Gold);
        foreach (var (state, light) in new[] { ("normal", 0.55f), ("hover", 0.8f), ("pressed", 0.9f), ("focus", 0f) })
        {
            var style = HudStyle.Pill(light);
            style.BorderColor = state == "normal" ? MenuStyle.OldGold : MenuStyle.Gold;
            style.SetBorderWidthAll(1);
            style.DrawCenter = state != "focus";
            _skip.AddThemeStyleboxOverride(state, style);
        }

        AddChild(_shade);
        AddChild(_text);
        AddChild(_hint);
        AddChild(_skip);
        _skip.Pressed += () => SkipRequested?.Invoke();
    }

    /// <param name="elapsed">Segundos desde o começo da cena.</param>
    /// <param name="level">De 0 a 1: a narração some com a cena.</param>
    /// <param name="isCentered">No meio da tela, quando não há cena para ver.</param>
    public void Tell(string text, double elapsed, float level, bool isCentered, string hint)
    {
        if (text != _told)
        {
            (_told, _sentences) = (text, Texts.Narration(text));
        }

        // As frases que ainda não acenderam já ocupam o lugar delas, para o texto não andar enquanto se lê.
        var lit = string.Join(" ", _sentences.Select(s =>
        {
            var light = Mathf.RoundToInt(255 * Mathf.SmoothStep(0f, 1f, Mathf.Clamp(((float)elapsed - s.At) / FadeSeconds, 0f, 1f)));
            return $"[color=#efe6d2{light:x2}][outline_color=#000000{light * 3 / 5:x2}]{s.Sentence.Replace("[", "[lb]")}[/outline_color][/color]";
        }));
        if (lit != _shown)
        {
            _shown = lit;
            _text.Text = $"[center]{lit}[/center]";
        }

        _hint.Text = hint;
        _hint.Visible = false;
        _skip.Visible = hint == "Pular";
        _text.Modulate = new Color(1, 1, 1, level);
        _shade.Visible = !isCentered;
        var width = Math.Min(TextWidth, Size.X - 48);
        _text.Size = new Vector2(width, 0);
        var height = _text.GetContentHeight();
        _hint.Size = new Vector2(Size.X, 0);
        _hint.Position = new Vector2(0, Size.Y - 30);
        _skip.Size = _skip.CustomMinimumSize;
        _skip.Position = new Vector2(Size.X - _skip.Size.X - 24, Size.Y - _skip.Size.Y - 22);
        _text.Position = new Vector2((Size.X - width) / 2, isCentered ? (Size.Y - height) / 2 : Size.Y - 44 - height);
        var top = Math.Max(0, _text.Position.Y - 70);
        _shade.Position = new Vector2(0, top);
        _shade.Size = new Vector2(Size.X, Size.Y - top);
    }
}
