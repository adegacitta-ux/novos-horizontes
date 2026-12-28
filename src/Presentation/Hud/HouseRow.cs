using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma casa na lista: o desenho dela, quem mora nela, o clima, a causa e desde quando. Um clique leva à pessoa, e cada rosto,
/// ao seu dono; a seta abre a casa e mostra cada morador com o que ele faz agora.
/// </summary>
public partial class HouseRow : VBoxContainer
{
    private const int PictureWidth = 84;
    private const int TextWidth = 384 - PictureWidth - 10;
    private const int FaceSize = 34;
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
    private readonly HFlowContainer _faces = new() { MouseFilter = MouseFilterEnum.Pass };
    private readonly TextureRect _picture = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(PictureWidth, 72),
        SizeFlagsVertical = SizeFlags.ShrinkBegin,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore,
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
        _title.CustomMinimumSize = new Vector2(TextWidth - ToggleWidth, 0);
        _title.Pressed += () => Chosen?.Invoke(_personId);
        HudStyle.Write(_title, 16, HudStyle.Text, isBold: true);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(_picture);
        var words = new VBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        words.AddThemeConstantOverride("separation", 1);
        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        _toggle.Name = $"Members{headId}";
        _toggle.Flat = true;
        _toggle.Pressed += () => Toggled?.Invoke(HeadId);
        header.AddChild(_toggle);
        words.AddChild(header);
        HudStyle.Write(_line, 14, HudStyle.Muted);
        _line.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Chosen?.Invoke(_personId);
            }
        };
        words.AddChild(_line);
        _faces.AddThemeConstantOverride("h_separation", 4);
        _faces.AddThemeConstantOverride("v_separation", 4);
        words.AddChild(_faces);
        row.AddChild(words);
        AddChild(row);
        _members.AddThemeConstantOverride("separation", 0);
        AddChild(_members);
        AddChild(new HSeparator());
    }

    public int HeadId { get; }

    /// <summary>Desenho da moradia de uma pessoa, o mesmo do mundo; nulo para quem ainda não tem uma.</summary>
    public static Func<Person, Texture2D?> HomeOf { get; set; } = _ => null;

    /// <summary>O jogador quer ver de perto a pessoa em quem o clima aparece.</summary>
    public event Action<int>? Chosen;

    /// <summary>O jogador abriu ou fechou a casa na lista.</summary>
    public event Action<int>? Toggled;

    public void Refresh(Colony colony, HouseClimate climate, bool isOpen)
    {
        ShowMembers(colony, climate.House, isOpen);
        ShowFaces(colony, climate.House);
        _picture.Texture = HomeOf(climate.House.Head) ?? Sprites.Icon("camp");
        _personId = climate.Person.Id;
        _title.Text = Texts.ShortNameOf(climate.House);
        _title.TooltipText = $"Ver {climate.Person.Name}";
        _line.TooltipText = _title.TooltipText;
        GameHud.SetIcon(_title, climate.Level is { } level ? Sprites.Icon(level, climate.Feeling) : Sprites.Icon("people"), 18);
        _line.Text = Texts.ClimateLine(climate, colony);
        var isBad = climate.Trouble is not null || climate.Level is MoodLevel.Stressed;
        _line.AddThemeColorOverride("font_color", isBad ? Signals.BadText : climate.Level is MoodLevel.Tense ? HudStyle.Text : HudStyle.Muted);
    }

    private void ShowFaces(Colony colony, House house)
    {
        var faces = _faces.GetChildren().OfType<Button>().ToList();
        while (faces.Count < house.Members.Count)
        {
            var button = new Button { Flat = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(FaceSize, FaceSize) };
            button.AddChild(new Portrait(FaceSize, FaceSize));
            button.Pressed += () => Chosen?.Invoke(button.GetMeta(PersonMeta).AsInt32());
            _faces.AddChild(button);
            faces.Add(button);
        }

        foreach (var (button, index) in faces.Select((b, i) => (b, i)))
        {
            button.Visible = index < house.Members.Count;
            if (button.Visible)
            {
                var member = house.Members[index];
                button.Name = $"Face{member.Id}";
                button.SetMeta(PersonMeta, member.Id);
                button.TooltipText = $"{Texts.Called(member)}: {Texts.Activity(colony, member)}";
                button.GetChild<Portrait>(0).Show(colony, member);
            }
        }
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
        button.CustomMinimumSize = new Vector2(TextWidth + PictureWidth + 10, 0);
        HudStyle.Write(button, 14, HudStyle.Text);
        button.Pressed += () => Chosen?.Invoke(button.GetMeta(PersonMeta).AsInt32());
        _members.AddChild(button);
        return button;
    }
}
