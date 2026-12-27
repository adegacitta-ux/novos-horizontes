using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// O livro da vila: os capítulos e os anos de um lado, a página aberta do outro. Os marcos vêm em destaque e o dia a dia
/// fica recolhido. Os nomes abrem as pessoas, e os lugares levam a câmera até lá.
/// </summary>
public partial class ChroniclePanel : VBoxContainer
{
    private const int Everyone = -1;
    private const int OnlyFollowed = -2;

    /// <summary>A primeira página, antes do primeiro capítulo: a história do barco.</summary>
    private const int Prologue = 0;

    /// <summary>A página do que fica para quem vem depois.</summary>
    private const int Legacy = -2;

    private static readonly Color Gold = new("d9bd78");
    private static readonly Color Done = new("9fb27a");
    private static readonly Color Dim = new("a89f8c");

    private readonly VBoxContainer _index = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _page = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _pageScroll = new()
    {
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        CustomMinimumSize = new Vector2(500, 270),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private readonly OptionButton _who = new() { FocusMode = FocusModeEnum.None };
    private readonly Button _daily = GameHud.CreateButton("Mostrar o dia a dia", toggle: true);
    private string _shown = "";
    private string _listed = "";
    private int _person = Everyone;

    /// <summary>Capítulo aberto; nulo é o último, que muda sozinho quando a história vira a página.</summary>
    private int? _chapter;

    /// <summary>Página do ano aberta, no lugar do capítulo.</summary>
    private int? _year;

    public ChroniclePanel()
    {
        Name = "Chronicle";
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        header.AddChild(new Label { Text = "Crônica", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        header.AddChild(_daily);
        _who.TooltipText = "De quem é a história";
        _who.AddThemeFontSizeOverride("font_size", 12);
        _who.ItemSelected += index => _person = _who.GetItemId((int)index) is var id && id >= Offset ? id - Offset : -1 - id;
        header.AddChild(_who);
        AddChild(header);
        AddChild(new HSeparator());
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 18);
        var indexScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(230, 270),
        };
        indexScroll.AddChild(_index);
        columns.AddChild(indexScroll);
        _pageScroll.AddChild(_page);
        columns.AddChild(_pageScroll);
        AddChild(columns);
    }

    /// <summary>O jogador clicou em um nome.</summary>
    public event Action<int>? PersonChosen;

    /// <summary>O jogador clicou em um lugar.</summary>
    public event Action<GridPosition>? PlaceChosen;

    /// <summary>Os números das pessoas na lista começam aqui; antes ficam as opções que valem para todos.</summary>
    private const int Offset = 10;

    /// <summary>Abre a página de um ano, qualquer que seja o filtro.</summary>
    public void OpenYear(int year) => (_year, _chapter, _person) = (year, null, Everyone);

    public void Refresh(Colony colony)
    {
        RefreshNames(colony);
        var chapters = Story.Chapters(colony);
        var lines = Story.Lines(colony);

        // Só refaz a página quando há algo novo para mostrar. O dia entra porque algumas linhas contam o tempo que passou.
        var shown = $"{chapters.Count}:{lines.Count}:{colony.Time.Day}:{string.Join(",", colony.Followed)}:{_daily.ButtonPressed}:{_person}:{_chapter}:{_year}"
            + $":{colony.BuildingRecords.Sum(r => r.Dwellers.Count)}";
        if (shown == _shown)
        {
            return;
        }

        var isSamePage = _shown != "" && PageKey(shown) == PageKey(_shown);
        _shown = shown;
        Clear(_page);
        _page.RemoveThemeConstantOverride("separation");
        if (_person != Everyone)
        {
            ShowOnly(colony, chapters, lines);
        }
        else if (_year is { } year)
        {
            ShowYear(colony, year);
        }
        else if (_chapter == Prologue)
        {
            ShowPrologue(colony);
        }
        else if (_chapter == Legacy)
        {
            AddTitle(Texts.LegacyTitle, Texts.LegacyNote);
            _page.AddThemeConstantOverride("separation", 10);
            foreach (var part in Texts.LegacyPage(colony))
            {
                _page.AddChild(Rich(part, 13, Colors.White));
            }
        }
        else
        {
            ShowChapter(colony, chapters[Math.Min(_chapter ?? chapters.Count, chapters.Count) - 1], lines);
        }

        if (!isSamePage)
        {
            _pageScroll.ScrollVertical = 0;
        }

        // Filtrar por pessoa mostra a vida dela inteira: não há dia a dia a recolher.
        _daily.Visible = _person == Everyone && _year is null && _chapter is not (Prologue or Legacy);
        ShowIndex(colony, chapters);

        static string PageKey(string key) => string.Join(":", key.Split(':')[^4..^1]);
    }

    /// <summary>Volta ao capítulo de agora ao trocar de partida.</summary>
    public void Reset()
    {
        (_chapter, _year, _person) = (null, null, Everyone);
        _daily.ButtonPressed = false;
        (_shown, _listed) = ("", "");
    }

    private void RefreshNames(Colony colony)
    {
        var people = colony.People.OrderBy(p => p.IsAlive ? 0 : 1).ThenBy(p => p.Id).ToList();
        var listed = string.Join(",", people.Select(p => $"{p.Id}{p.IsAlive}")) + $":{_person}";
        if (listed == _listed)
        {
            return;
        }

        _listed = listed;
        _who.Clear();
        _who.AddItem("De todos", -1 - Everyone);
        _who.AddItem("De quem acompanho", -1 - OnlyFollowed);
        foreach (var person in people)
        {
            _who.AddItem($"De {person.Name}{(person.IsAlive ? "" : " (em memória)")}", person.Id + Offset);
        }

        _who.Select(_who.GetItemIndex(_person >= 0 ? _person + Offset : -1 - _person));
    }

    private void ShowIndex(Colony colony, IReadOnlyList<Chapter> chapters)
    {
        Clear(_index);
        var isStory = _person == Everyone;
        var open = _year is null && isStory ? Math.Min(_chapter ?? chapters.Count, chapters.Count) : -1;
        AddLink(Texts.PrologueTitle, open == Prologue, () => (_chapter, _year, _person) = (Prologue, null, Everyone));
        foreach (var chapter in chapters)
        {
            var isLast = chapter.Number == chapters.Count;
            AddLink(Texts.TitleOf(chapter, colony), chapter.Number == open, () => (_chapter, _year, _person) = (isLast ? null : chapter.Number, null, Everyone));
        }

        if (colony.FamilyValues.Count > 0 || colony.Vow is not null || colony.Tale is not null)
        {
            AddLink(Texts.LegacyTitle, open == Legacy, () => (_chapter, _year, _person) = (Legacy, null, Everyone));
        }

        for (var year = 1; year <= Story.WholeYears(colony); year++)
        {
            var chosen = year;
            AddLink($"Página do ano {year}", isStory && _year == year, () => OpenYear(chosen));
        }

        // As metas longas só fazem sentido depois do primeiro inverno.
        if (!colony.IsSettlement)
        {
            return;
        }

        _index.AddChild(new HSeparator());
        var goals = Enum.GetValues<MilestoneKind>();
        _index.AddChild(Line($"Criar raízes: {goals.Count(colony.HasReached)} de {goals.Length}", Gold));
        foreach (var goal in goals)
        {
            var isDone = colony.HasReached(goal);
            _index.AddChild(Line($"{(isDone ? "✓" : "•")} {Texts.Name(goal)}", isDone ? Done : new Color("c9c2b0")));
        }

        void AddLink(string text, bool isOpen, Action choose)
        {
            var button = GameHud.CreateButton(text, toggle: true);
            button.Alignment = HorizontalAlignment.Left;
            button.AddThemeFontSizeOverride("font_size", 12);
            button.SetPressedNoSignal(isOpen);
            button.Pressed += () =>
            {
                // A lista de nomes acompanha, porque abrir uma página tira o filtro.
                choose();
                _shown = "";
            };
            _index.AddChild(button);
        }
    }

    private void ShowChapter(Colony colony, Chapter chapter, IReadOnlyList<StoryLine> all)
    {
        AddTitle(Texts.TitleOf(chapter, colony), $"{Texts.Span(chapter, colony)}. {Texts.Question(chapter.Kind)}");
        var lines = all.Where(l => chapter.Covers(l.Minute)).ToList();
        var hidden = _daily.ButtonPressed ? 0 : lines.Count(l => !l.IsLandmark);
        _daily.Text = hidden > 0 ? $"Mostrar o dia a dia ({hidden})" : _daily.ButtonPressed ? "Só os marcos" : "Mostrar o dia a dia";
        _daily.Disabled = hidden == 0 && !_daily.ButtonPressed;
        var visible = lines.Where(l => _daily.ButtonPressed || l.IsLandmark).ToList();
        AddLines(colony, visible);
        if (visible.Count == 0)
        {
            _page.AddChild(Line(hidden == 0 ? "Esta página ainda está em branco." : "Nenhum marco ainda, só o dia a dia.", Dim));
        }
    }

    private void ShowPrologue(Colony colony)
    {
        AddTitle(Texts.PrologueTitle, Texts.PrologueNote);
        _page.AddThemeConstantOverride("separation", 8);
        foreach (var part in Texts.Opening(colony))
        {
            _page.AddChild(Rich(part.Replace("[", "[lb]"), 14, Colors.White));
        }
    }

    private void ShowOnly(Colony colony, IReadOnlyList<Chapter> chapters, IReadOnlyList<StoryLine> all)
    {
        var mine = all.Where(l => _person == OnlyFollowed ? colony.Followed.Any(l.Involves) : l.Involves(_person)).ToList();
        foreach (var chapter in chapters)
        {
            var lines = mine.Where(l => chapter.Covers(l.Minute)).ToList();
            if (lines.Count > 0)
            {
                AddTitle(Texts.TitleOf(chapter, colony), null);
                AddLines(colony, lines);
            }
        }

        if (mine.Count == 0)
        {
            _page.AddChild(Line(
                _person == OnlyFollowed && colony.Followed.Count == 0
                    ? "Você ainda não acompanha ninguém. Clique no rosto de um morador e em Acompanhar."
                    : "Nada marcante ainda.", Dim));
        }
    }

    private void ShowYear(Colony colony, int year)
    {
        var first = ((year - 1) * colony.Rules.DaysPerYear) + 1;
        AddTitle($"Ano {year}", $"Dias {first} a {first + colony.Rules.DaysPerYear - 1}");
        foreach (var line in Texts.Describe(Story.Year(colony, year), colony))
        {
            _page.AddChild(Rich(line, 13, Colors.White));
        }
    }

    private void AddTitle(string title, string? note)
    {
        var label = Line(title, Gold);
        label.AddThemeFontSizeOverride("font_size", 16);
        _page.AddChild(label);
        if (note is not null)
        {
            _page.AddChild(Line(note, Dim));
        }
    }

    private void AddLines(Colony colony, IReadOnlyList<StoryLine> lines)
    {
        // Um capítulo longo atravessa anos: um título pequeno separa cada um.
        var years = lines.Select(l => colony.Rules.YearOf(new GameTime(l.Minute).Day)).Distinct().Count();
        var last = 0;
        foreach (var line in lines)
        {
            var year = colony.Rules.YearOf(new GameTime(line.Minute).Day);
            if (years > 1 && year != last)
            {
                _page.AddChild(Line($"Ano {year}", Gold));
                last = year;
            }

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            var day = new Label { Text = $"Dia {new GameTime(line.Minute).Day}", CustomMinimumSize = new Vector2(46, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
            day.AddThemeFontSizeOverride("font_size", 11);
            day.AddThemeColorOverride("font_color", Dim);
            row.AddChild(day);
            var isFollowed = colony.Followed.Any(line.Involves);
            row.AddChild(Rich(
                Texts.Tell(line, colony), line.IsLandmark ? 14 : 12, isFollowed ? new Color("ecd9a4") : line.IsLandmark ? Colors.White : new Color("c9c2b0")));
            _page.AddChild(row);
        }
    }

    private RichTextLabel Rich(string text, int size, Color color)
    {
        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            Text = text,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,

            // A roda do mouse continua rolando a página por cima do texto.
            MouseFilter = MouseFilterEnum.Pass,
            MetaUnderlined = false,
        };
        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeColorOverride("default_color", color);
        label.MetaClicked += meta => Follow(meta.AsString());
        return label;
    }

    private void Follow(string link)
    {
        var parts = link.Split(':');
        var numbers = parts.Skip(1).Select(n => int.Parse(n, CultureInfo.InvariantCulture)).ToList();
        if (parts[0] == Texts.PersonLink)
        {
            PersonChosen?.Invoke(numbers[0]);
        }
        else
        {
            PlaceChosen?.Invoke(new GridPosition(numbers[0], numbers[1]));
        }
    }

    /// <summary>Mostra só a história de uma pessoa: é o que resta de quem morreu ou partiu.</summary>
    public void ShowPerson(int personId) => (_person, _year, _chapter) = (personId, null, null);

    private static Label Line(string text, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static void Clear(Container container)
    {
        foreach (var child in container.GetChildren())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }
}
