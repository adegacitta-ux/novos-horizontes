using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma casa na lista: o rosto do clima, quem mora nela, a causa e desde quando. Um clique leva à pessoa; a seta abre a casa
/// e mostra cada morador com o que ele faz agora.
/// </summary>
public partial class HouseRow : VBoxContainer
{
    private const int TextWidth = 270;
    private const int ToggleWidth = 40;
    private const string PersonMeta = "pessoa";
    private readonly Button _title = GameHud.CreateButton("");
    private readonly Label _line = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(TextWidth, 0),
        MouseFilter = MouseFilterEnum.Pass,
    };
    private readonly Button _toggle = GameHud.CreateButton("");
    private readonly VBoxContainer _members = new() { Visible = false };
    private int _personId;

    public HouseRow(int headId)
    {
        HeadId = headId;
        AddThemeConstantOverride("separation", 1);
        _title.Name = $"House{headId}";
        _title.Flat = true;
        _title.Alignment = HorizontalAlignment.Left;
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _title.CustomMinimumSize = new Vector2(TextWidth - ToggleWidth, 0);
        _title.Pressed += () => Chosen?.Invoke(_personId);
        var header = new HBoxContainer();
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        _toggle.Name = $"Members{headId}";
        _toggle.Flat = true;
        _toggle.Pressed += () => Toggled?.Invoke(HeadId);
        header.AddChild(_toggle);
        AddChild(header);
        _line.AddThemeFontSizeOverride("font_size", 11);
        _line.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Chosen?.Invoke(_personId);
            }
        };
        AddChild(_line);
        _members.AddThemeConstantOverride("separation", 0);
        AddChild(_members);
        AddChild(new HSeparator());
    }

    public int HeadId { get; }

    /// <summary>O jogador quer ver de perto a pessoa em quem o clima aparece.</summary>
    public event Action<int>? Chosen;

    /// <summary>O jogador abriu ou fechou a casa na lista.</summary>
    public event Action<int>? Toggled;

    public void Refresh(Colony colony, HouseClimate climate, bool isOpen)
    {
        ShowMembers(colony, climate.House, isOpen);
        _personId = climate.Person.Id;
        _title.Text = Texts.ShortNameOf(climate.House);
        _title.TooltipText = $"Ver {climate.Person.Name}";
        _line.TooltipText = _title.TooltipText;
        GameHud.SetIcon(_title, climate.Level is { } level ? Sprites.Icon(level, climate.Feeling) : Sprites.Icon("people"), 18);
        _line.Text = Texts.ClimateLine(climate, colony);
        var isBad = climate.Trouble is not null || climate.Level is MoodLevel.Stressed;
        _line.AddThemeColorOverride("font_color", isBad ? Signals.BadText : new Color(1, 1, 1, climate.Level is MoodLevel.Tense ? 0.95f : 0.75f));
    }

    private void ShowMembers(Colony colony, House house, bool isOpen)
    {
        // Quem mora sozinho já está inteiro na linha da casa.
        _toggle.Visible = house.Members.Count > 1;
        _toggle.Text = $"{(isOpen ? "▾" : "▸")} {house.Members.Count}";
        _toggle.TooltipText = isOpen ? "Fechar a casa" : "Ver quem mora aqui e o que cada um faz";
        _members.Visible = isOpen && _toggle.Visible;
        if (!_members.Visible)
        {
            return;
        }

        var buttons = _members.GetChildren().OfType<Button>().ToList();
        while (buttons.Count < house.Members.Count)
        {
            buttons.Add(CreateMember());
        }

        foreach (var (button, index) in buttons.Select((b, i) => (b, i)))
        {
            button.Visible = index < house.Members.Count;
            if (button.Visible)
            {
                var member = house.Members[index];
                button.Name = $"Member{member.Id}";
                button.SetMeta(PersonMeta, member.Id);
                button.Text = $"{Texts.Called(member)}: {Texts.LowerFirst(Texts.Activity(colony, member).Split('\n')[0])}";
                button.TooltipText = $"{Texts.Called(member)}: {Texts.Activity(colony, member)}";
                GameHud.SetIcon(button, colony.ShowsMood(member) ? Sprites.Icon(colony.MoodOf(member), member.Feeling) : Sprites.Icon("people"), 14);
            }
        }
    }

    private Button CreateMember()
    {
        var button = GameHud.CreateButton("");
        button.Flat = true;
        button.Alignment = HorizontalAlignment.Left;
        button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        button.CustomMinimumSize = new Vector2(TextWidth, 0);
        button.AddThemeFontSizeOverride("font_size", 11);
        button.Pressed += () => Chosen?.Invoke(button.GetMeta(PersonMeta).AsInt32());
        _members.AddChild(button);
        return button;
    }
}
