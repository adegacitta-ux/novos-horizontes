using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>O caderno: os assuntos que a partida já apresentou em uma folha, a explicação na outra. Não para o tempo.</summary>
public partial class KnowledgePanel : MarginContainer
{
    private const float WideBook = 1056;
    private const float TallBook = 560;
    private const float DrawingHeight = 130;

    /// <summary>Com pouca altura, a explicação vale mais do que o desenho.</summary>
    private const float LowBook = 400;

    private readonly BookPages _book = new();
    private readonly VBoxContainer _index = new();
    private readonly Label _title = BookParts.Title();
    private readonly HBoxContainer _drawings = new() { Name = "LessonDrawings", Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Label _text = BookParts.Wrapped("", 17, BookParts.Ink);
    private readonly ScrollContainer _pageScroll;
    private string _shown = "";
    private string? _open;

    public KnowledgePanel()
    {
        Name = "Knowledge";
        (_title.Name, _text.Name) = ("LessonTitle", "LessonText");
        _book.Left.AddChild(BookParts.Title("Caderno"));
        _book.Left.AddChild(BookParts.Subtitle("O que a ilha já ensinou"));
        _index.AddThemeConstantOverride("separation", 2);
        _book.Left.AddChild(BookParts.Scroll(_index));
        _book.Right.AddChild(_title);
        _drawings.AddThemeConstantOverride("separation", 22);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 8);
        page.AddChild(_drawings);
        page.AddChild(_text);
        _pageScroll = BookParts.Scroll(page);
        _book.Right.AddChild(_pageScroll);
        AddChild(_book);
    }

    public void Fit(Vector2 room)
    {
        _book.CustomMinimumSize = new Vector2(2 * Mathf.Floor(Mathf.Min(WideBook, room.X) / 2), Mathf.Floor(Mathf.Min(TallBook, room.Y)));
        _drawings.Visible = room.Y >= LowBook && _drawings.GetChildCount() > 0;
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
        StorageParts.Clear(_drawings);
        foreach (var drawing in DrawingsOf(open.Title))
        {
            _drawings.AddChild(drawing);
        }

        ShowIndex(lessons, open);
    }

    /// <summary>Volta ao primeiro assunto ao trocar de partida.</summary>
    public void Reset() => (_shown, _open) = ("", null);

    private void ShowIndex(IReadOnlyList<Lesson> lessons, Lesson open)
    {
        StorageParts.Clear(_index);
        foreach (var group in lessons.GroupBy(l => l.Group))
        {
            _index.AddChild(BookParts.Heading(group.Key));
            var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 6);
            grid.AddThemeConstantOverride("v_separation", 0);
            foreach (var lesson in group)
            {
                var button = BookParts.Link(lesson.Title, 16, isToggle: true);
                button.Alignment = HorizontalAlignment.Left;
                button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                (button.ClipText, button.TextOverrunBehavior, button.TooltipText) = (true, TextServer.OverrunBehavior.TrimEllipsis, lesson.Title);
                button.AddThemeFontOverride("font", BookParts.Font());
                button.AddThemeColorOverride("font_color", BookParts.Ink);
                button.SetPressedNoSignal(lesson == open);
                button.Pressed += () => (_open, _shown) = (lesson.Title, "");
                grid.AddChild(button);
            }

            _index.AddChild(grid);
        }
    }

    /// <summary>Os desenhos de um assunto, os mesmos dos cartões de obras, ferramentas e estoque. Nem todo assunto tem.</summary>
    private static IEnumerable<TextureRect> DrawingsOf(string title)
    {
        var size = new Vector2(DrawingHeight * 1.25f, DrawingHeight);
        return title switch
        {
            "Água" => [Of(ResourceKind.Water), Tool(ToolKind.Bucket)],
            "Comida" => [Of(ResourceKind.Food), Flow(StockFlow.Fished)],
            "Fogueira" or "O fogo de cada casa" => [Of(ResourceKind.Wood)],
            "Frio, chuva e neve" or "A noite mais fria" => [Build(BuildingKind.Tent), Of(ResourceKind.Hide)],
            "Roupa que se gasta" => [Of(ResourceKind.Hide)],
            "Caça e roupas" => [Tool(ToolKind.Spear), Of(ResourceKind.Hide)],
            "Lobos" => [Tool(ToolKind.Spear), Build(BuildingKind.Torch)],
            "Construir" => [Tool(ToolKind.Hammer), Of(ResourceKind.Wood)],
            "Cabanas e casas" => [Build(BuildingKind.Tent)],
            "Armazém" or "Contas do estoque" or "Conservação" => [Build(BuildingKind.Storehouse)],
            "Ferramentas" => [Tool(ToolKind.Axe), Tool(ToolKind.Hammer)],
            "Conserto de ferramentas" => [Build(BuildingKind.Workbench), Tool(ToolKind.Axe)],
            "A mata que cresce" => [Tool(ToolKind.Axe), Of(ResourceKind.Wood)],
            "Criação" => [Build(BuildingKind.HenHouse), Build(BuildingKind.PigPen)],
            "A lavoura" => [Build(BuildingKind.Field), Flow(StockFlow.Harvested)],
            "Banca e moedas" or "Negócios" => [Build(BuildingKind.Market)],
            "Jornal" => [Build(BuildingKind.Board)],
            "Banco" => [Build(BuildingKind.Bank)],
            "Humor e amizades" => [Build(BuildingKind.Benches)],
            _ => [],
        };

        TextureRect Of(ResourceKind kind) => Picture.Of(Picture.TextureOf(kind), size);
        TextureRect Tool(ToolKind kind) => Picture.Of(kind, size);
        TextureRect Build(BuildingKind kind) => Picture.Of(kind, size);
        TextureRect Flow(StockFlow flow) => Picture.Of(flow, ResourceKind.Food, size);
    }
}
