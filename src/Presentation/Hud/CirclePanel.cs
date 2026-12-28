using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A roda de conversa de perto: para que serve, quem decide usá-la, quem está nela e o efeito em cada um.</summary>
public partial class CirclePanel : VBoxContainer
{
    private const float TextWidth = 340f;

    /// <summary>Com mais gente do que isto, a lista vai para duas colunas e o painel continua a caber na tela.</summary>
    private const int MostInColumn = 6;

    private readonly Label _purpose = Line();
    private readonly Label _choice = Line();
    private readonly Label _count = new();
    private readonly GridContainer _people = new();
    private string _shown = "";

    public CirclePanel()
    {
        Name = "Circle";
        AddThemeConstantOverride("separation", 6);
        var header = new HBoxContainer();
        var title = new Label { Text = Texts.Name(BuildingKind.Benches), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 15);
        header.AddChild(title);
        var close = GameHud.CreateButton("Fechar");
        close.Pressed += () => Closed?.Invoke();
        header.AddChild(close);
        AddChild(header);
        AddChild(_purpose);
        _choice.AddThemeColorOverride("font_color", new Color("c9c2b0"));
        AddChild(_choice);
        AddChild(new HSeparator());
        _count.AddThemeColorOverride("font_color", new Color("d9bd78"));
        AddChild(_count);
        _people.AddThemeConstantOverride("v_separation", 6);
        _people.AddThemeConstantOverride("h_separation", 18);
        AddChild(_people);
    }

    public event Action? Closed;

    public void Refresh(Colony colony)
    {
        _purpose.Text = Texts.CirclePurpose(colony);
        _choice.Text = Texts.CircleChoice(colony);
        var people = colony.CircleGoers;
        var seated = people.Count(colony.IsAtCircle);
        _count.Text = seated == 0 ? colony.IsNight ? "Vazia agora: de noite o grupo dorme" : "Ninguém na roda agora" : $"Na roda agora: {seated}";

        // Só refaz a lista quando algo que se vê mudou.
        var rows = people.Select(p => (Person: p, Effect: Texts.CircleEffect(colony, p), Time: Texts.CircleTime(colony, p))).ToList();
        var shown = string.Join("|", rows.Select(r => $"{r.Person.Id}{r.Effect}{r.Time}{colony.MoodOf(r.Person)}"));
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        StorageParts.Clear(_people);
        _people.Columns = rows.Count > MostInColumn ? 2 : 1;
        foreach (var (person, effect, time) in rows)
        {
            _people.AddChild(CreateRow(colony, person, effect, time));
        }
    }

    private static HBoxContainer CreateRow(Colony colony, Person person, string effect, string time)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new TextureRect
        {
            // Quem lidera, as crianças e as visitas não têm humor; o espaço fica, para os nomes se alinharem.
            Texture = colony.ShowsMood(person) ? Sprites.Icon(colony.MoodOf(person)) : null,
            TooltipText = colony.ShowsMood(person) ? Texts.Name(colony.MoodOf(person)) : "",
            CustomMinimumSize = new Vector2(24, 24),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        var heading = new HBoxContainer();
        heading.AddThemeConstantOverride("separation", 8);
        heading.AddChild(new Label { Text = person.IsFounder ? $"{person.Name} (você)" : person.Name });
        var note = StorageParts.Small(time);
        note.AddThemeColorOverride("font_color", new Color("a49c8b"));
        heading.AddChild(note);
        words.AddChild(heading);
        words.AddChild(StorageParts.Small(effect));
        row.AddChild(words);
        return row;
    }

    private static Label Line()
    {
        var line = StorageParts.Small("");
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        line.CustomMinimumSize = new Vector2(TextWidth, 0);
        return line;
    }
}
