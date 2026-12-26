using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma casa na lista: o rosto do clima, quem mora nela, a causa e desde quando. Um clique leva à pessoa.</summary>
public partial class HouseRow : VBoxContainer
{
    private const int TextWidth = 262;
    private readonly Button _title = GameHud.CreateButton("");
    private readonly Label _line = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(TextWidth, 0),
        MouseFilter = MouseFilterEnum.Pass,
    };
    private int _personId;

    public HouseRow(int headId)
    {
        HeadId = headId;
        AddThemeConstantOverride("separation", 1);
        _title.Name = $"House{headId}";
        _title.Flat = true;
        _title.Alignment = HorizontalAlignment.Left;
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _title.CustomMinimumSize = new Vector2(TextWidth, 0);
        _title.Pressed += () => Chosen?.Invoke(_personId);
        AddChild(_title);
        _line.AddThemeFontSizeOverride("font_size", 11);
        _line.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Chosen?.Invoke(_personId);
            }
        };
        AddChild(_line);
        AddChild(new HSeparator());
    }

    public int HeadId { get; }

    /// <summary>O jogador quer ver de perto a pessoa em quem o clima aparece.</summary>
    public event Action<int>? Chosen;

    public void Refresh(Colony colony, HouseClimate climate)
    {
        _personId = climate.Person.Id;
        _title.Text = Texts.NameOf(climate.House);
        _title.TooltipText = $"Ver {climate.Person.Name}";
        _line.TooltipText = _title.TooltipText;
        GameHud.SetIcon(_title, climate.Level is { } level ? Sprites.Icon(level) : Sprites.Icon("people"), 18);
        _line.Text = Texts.ClimateLine(climate, colony);
        var isBad = climate.Trouble is not null || climate.Level is MoodLevel.Stressed;
        _line.AddThemeColorOverride("font_color", isBad ? Signals.BadText : new Color(1, 1, 1, climate.Level is MoodLevel.Tense ? 0.95f : 0.75f));
    }
}
