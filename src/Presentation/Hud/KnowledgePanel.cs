using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>O guia Conhecimento: os assuntos que a partida já apresentou de um lado, a explicação do outro. Não para o tempo.</summary>
public partial class KnowledgePanel : VBoxContainer
{
    private static readonly Color Gold = new("d9bd78");

    private readonly VBoxContainer _index = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _title = new() { Name = "LessonTitle" };
    private readonly Label _text = new()
    {
        Name = "LessonText",
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private readonly ScrollContainer _pageScroll = new()
    {
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        CustomMinimumSize = new Vector2(420, 250),
    };

    private string _shown = "";
    private string? _open;

    public KnowledgePanel()
    {
        Name = "Knowledge";
        AddChild(new Label { Text = "Conhecimento" });
        AddChild(new HSeparator());
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 18);
        var indexScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(190, 250),
        };
        indexScroll.AddChild(_index);
        columns.AddChild(indexScroll);
        var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _title.AddThemeFontSizeOverride("font_size", 16);
        _title.AddThemeColorOverride("font_color", Gold);
        page.AddChild(_title);
        page.AddChild(_text);
        _pageScroll.AddChild(page);
        columns.AddChild(_pageScroll);
        AddChild(columns);
    }

    public void Refresh(Colony colony)
    {
        var lessons = Texts.Lessons(colony);
        var open = lessons.FirstOrDefault(l => l.Title == _open) ?? lessons[0];
        _text.Text = open.Text;

        // O índice só é refeito quando muda, para o botão não sumir debaixo do clique.
        var shown = $"{open.Title}|{string.Join("|", lessons.Select(l => l.Title))}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _title.Text = open.Title;
        _pageScroll.ScrollVertical = 0;
        ShowIndex(lessons, open);
    }

    /// <summary>Volta ao primeiro assunto ao trocar de partida.</summary>
    public void Reset() => (_shown, _open) = ("", null);

    private void ShowIndex(IReadOnlyList<Lesson> lessons, Lesson open)
    {
        StorageParts.Clear(_index);
        foreach (var group in lessons.GroupBy(l => l.Group))
        {
            var name = new Label { Text = group.Key };
            name.AddThemeFontSizeOverride("font_size", 12);
            name.AddThemeColorOverride("font_color", Gold);
            _index.AddChild(name);
            foreach (var lesson in group)
            {
                var button = GameHud.CreateButton(lesson.Title, toggle: true);
                button.Alignment = HorizontalAlignment.Left;
                button.AddThemeFontSizeOverride("font_size", 12);
                button.SetPressedNoSignal(lesson == open);
                button.Pressed += () => (_open, _shown) = (lesson.Title, "");
                _index.AddChild(button);
            }
        }
    }
}
