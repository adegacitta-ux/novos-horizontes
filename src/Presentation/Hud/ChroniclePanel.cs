using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// O livro da vila. À esquerda, o capítulo com a gravura e o resumo do ano; à direita, o que aconteceu, dia a dia. Os
/// marcadores levam aos capítulos, e os números embaixo, aos anos. Os nomes e os rostos abrem as pessoas, e os lugares
/// levam a câmera até lá.
/// </summary>
public partial class ChroniclePanel : HBoxContainer
{
    private const int Everyone = -1;
    private const int OnlyFollowed = -2;

    /// <summary>A primeira página, antes do primeiro capítulo: a história do barco.</summary>
    private const int Prologue = 0;

    /// <summary>A página do que fica para quem vem depois, a última do livro.</summary>
    private const int Legacy = int.MaxValue;

    /// <summary>Os números das pessoas na lista começam aqui; antes ficam as opções que valem para todos.</summary>
    private const int Offset = 10;

    private const int MostFaces = 5;
    private const float RibbonWidth = 34;
    private const float RibbonHeight = 40;
    private const float SmallRibbon = 18;
    private const float WideBook = 1056;
    private const float TallBook = 560;

    private readonly BookPages _book = new() { SizeFlagsVertical = SizeFlags.ShrinkBegin };
    private readonly VBoxContainer _ribbons = new();
    private readonly VBoxContainer _chapter = new();
    private readonly VBoxContainer _lines = new();
    private readonly ScrollContainer _chapterScroll;
    private readonly ScrollContainer _linesScroll;
    private readonly HFlowContainer _years = new() { Name = "Years", Alignment = FlowContainer.AlignmentMode.Center };
    private readonly Button _back = BookParts.Link("‹ Voltar a página");
    private readonly Button _next = BookParts.Link("Virar a página ›");
    private readonly OptionButton _who = new() { Name = "Who", FitToLongestItem = false, TooltipText = "De quem é a história" };
    private readonly Button _daily = BookParts.Link("Mostrar o dia a dia", isToggle: true);
    private string _shown = "";
    private string _listed = "";
    private int _person = Everyone;

    /// <summary>A página aberta; nula é a de agora, que muda sozinha quando a história vira a página.</summary>
    private Page? _open;

    /// <summary>O ano que um aviso pediu para abrir.</summary>
    private int? _wantedYear;

    public ChroniclePanel()
    {
        Name = "Chronicle";
        AddThemeConstantOverride("separation", 0);
        _chapter.AddThemeConstantOverride("separation", 5);
        _lines.AddThemeConstantOverride("separation", 0);
        _chapterScroll = BookParts.Scroll(_chapter);
        _linesScroll = BookParts.Scroll(_lines);
        _book.Left.AddChild(_chapterScroll);
        _back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _book.Left.AddChild(_back);
        _book.Right.AddChild(_linesScroll);
        _years.AddThemeConstantOverride("h_separation", 1);
        _years.AddThemeConstantOverride("v_separation", 0);
        _book.Right.AddChild(BookParts.Rule());
        _book.Right.AddChild(_years);
        var foot = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        foot.AddThemeConstantOverride("h_separation", 8);
        foot.AddThemeConstantOverride("v_separation", 0);
        BookParts.WriteOnPaper(_who, 15);
        _who.AddThemeColorOverride("font_pressed_color", BookParts.Rust);
        _who.AddThemeColorOverride("font_hover_pressed_color", BookParts.Rust);
        _who.AddThemeStyleboxOverride("pressed", _who.GetThemeStylebox("hover"));
        _who.AddThemeStyleboxOverride("hover_pressed", _who.GetThemeStylebox("hover"));
        _who.ItemSelected += index => _person = _who.GetItemId((int)index) is var id && id >= Offset ? id - Offset : -1 - id;
        (_back.Name, _next.Name, _daily.Name) = ("PreviousPage", "NextPage", "Daily");
        foot.AddChild(_daily);
        foot.AddChild(_who);
        foot.AddChild(_next);
        _book.Right.AddChild(foot);
        AddChild(_book);
        _ribbons.AddThemeConstantOverride("separation", 4);
        var tabs = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        tabs.AddThemeConstantOverride("margin_top", 26);
        tabs.AddChild(_ribbons);
        AddChild(tabs);
        _back.Pressed += () => Turn(-1);
        _next.Pressed += () => Turn(1);
    }

    /// <summary>O jogador clicou em um nome ou em um rosto.</summary>
    public event Action<int>? PersonChosen;

    /// <summary>O jogador clicou em um lugar.</summary>
    public event Action<GridPosition>? PlaceChosen;

    /// <summary>Uma página é um ano de um capítulo. As duas das pontas, o barco e o que passa adiante, não têm ano.</summary>
    private readonly record struct Page(int Chapter, int Year);

    private List<Page> _pages = [];

    /// <summary>Abre a página de um ano, qualquer que seja o filtro.</summary>
    public void OpenYear(int year) => (_wantedYear, _person) = (year, Everyone);

    /// <summary>Mostra só a história de uma pessoa: é o que resta de quem morreu ou partiu.</summary>
    public void ShowPerson(int personId) => _person = personId;

    /// <summary>Volta à página de agora ao trocar de partida.</summary>
    public void Reset()
    {
        (_open, _wantedYear, _person) = (null, null, Everyone);
        _daily.ButtonPressed = false;
        (_shown, _listed) = ("", "");
    }

    /// <summary>O livro cabe neste espaço, com os marcadores do lado.</summary>
    public void Fit(Vector2 room)
    {
        // Largura par: no meio da tela, os botões de cima ficam no mesmo lugar nas três páginas.
        _book.CustomMinimumSize = new Vector2(2 * Mathf.Floor(Mathf.Min(WideBook, room.X - RibbonWidth) / 2), Mathf.Floor(Mathf.Min(TallBook, room.Y)));
        var count = Math.Max(1, _ribbons.GetChildCount());
        var tall = Mathf.Clamp(((_book.CustomMinimumSize.Y - 52) / count) - 4, SmallRibbon, RibbonHeight);
        foreach (var ribbon in _ribbons.GetChildren().OfType<Button>())
        {
            ribbon.CustomMinimumSize = new Vector2(RibbonWidth, tall);
        }
    }

    public void Refresh(Colony colony)
    {
        RefreshNames(colony);
        var chapters = Story.Chapters(colony);
        var lines = Story.Lines(colony);
        _pages = PagesOf(colony, chapters);
        if (_wantedYear is { } wanted)
        {
            // Um ano que passa por vários capítulos tem o resumo no último deles.
            var found = _pages.FindLastIndex(p => p.Year == wanted);
            (_open, _wantedYear) = (found < 0 ? null : _pages[found], null);
        }

        var last = _pages.FindLastIndex(p => p.Chapter != Legacy);
        var index = _open is { } open ? _pages.IndexOf(open) : last;
        index = index < 0 ? last : index;
        var page = _pages[index];

        // Só refaz a página quando há algo novo para mostrar. O dia entra porque algumas linhas contam o tempo que passou.
        var place = $"{_person}:{page}";
        var shown = $"{place}|{chapters.Count}:{lines.Count}:{colony.Time.Day}:{string.Join(",", colony.Followed)}:{_daily.ButtonPressed}"
            + $":{colony.BuildingRecords.Sum(r => r.Dwellers.Count)}";
        if (shown == _shown)
        {
            return;
        }

        var isSamePage = _shown.StartsWith(place + "|", StringComparison.Ordinal);
        _shown = shown;
        StorageParts.Clear(_chapter);
        StorageParts.Clear(_lines);
        var isStory = _person == Everyone;
        if (!isStory)
        {
            ShowOnly(colony, chapters, lines);
        }
        else if (page.Chapter == Prologue)
        {
            ShowPrologue(colony);
        }
        else if (page.Chapter == Legacy)
        {
            ShowLegacy(colony);
        }
        else
        {
            ShowChapter(colony, chapters[page.Chapter - 1], page, lines);
        }

        if (!isSamePage)
        {
            (_chapterScroll.ScrollVertical, _linesScroll.ScrollVertical) = (0, 0);
        }

        // Filtrar por pessoa mostra a vida dela inteira: não há dia a dia a recolher nem página a virar.
        _daily.Visible = isStory && page.Chapter is not (Prologue or Legacy);
        (_back.Visible, _next.Visible) = (isStory, isStory);
        (_back.Disabled, _next.Disabled) = (index == 0, index == _pages.Count - 1);
        ShowRibbons(colony, chapters, isStory ? page : null);
        ShowYears(chapters, lines, colony, isStory ? page : null);
    }

    private static List<Page> PagesOf(Colony colony, IReadOnlyList<Chapter> chapters)
    {
        var pages = new List<Page> { new(Prologue, 0) };
        foreach (var chapter in chapters)
        {
            var from = colony.Rules.YearOf(new GameTime(chapter.FromMinute).Day);
            var to = colony.Rules.YearOf(new GameTime(Math.Max(chapter.FromMinute, (chapter.ToMinute ?? colony.Time.TotalMinutes + 1) - 1)).Day);
            pages.AddRange(Enumerable.Range(from, to - from + 1).Select(year => new Page(chapter.Number, year)));
        }

        // As metas longas só fazem sentido depois do primeiro inverno.
        if (colony.IsSettlement || colony.FamilyValues.Count > 0 || colony.Vow is not null || colony.Tale is not null)
        {
            pages.Add(new Page(Legacy, 0));
        }

        return pages;
    }

    private void Turn(int step)
    {
        var last = _pages.FindLastIndex(p => p.Chapter != Legacy);
        Open(Math.Clamp((_open is { } open ? _pages.IndexOf(open) : last) + step, 0, _pages.Count - 1));
    }

    /// <summary>A página de agora fica sem marca, para acompanhar a história.</summary>
    private void Open(int index) => (_open, _person) = (index == _pages.FindLastIndex(p => p.Chapter != Legacy) ? null : _pages[index], Everyone);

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

    /// <summary>Os marcadores do lado do livro: a história do barco, um por capítulo e o que passa adiante.</summary>
    private void ShowRibbons(Colony colony, IReadOnlyList<Chapter> chapters, Page? page)
    {
        StorageParts.Clear(_ribbons);
        Add("A", "Prologue", Texts.PrologueTitle, Prologue);
        foreach (var chapter in chapters)
        {
            Add(Roman(chapter.Number), $"Chapter{chapter.Number}", $"{Texts.TitleOf(chapter, colony)}\n{Texts.Span(chapter, colony)}", chapter.Number);
        }

        if (_pages[^1].Chapter == Legacy)
        {
            Add("★", "Legacy", Texts.LegacyTitle, Legacy);
        }

        void Add(string mark, string name, string title, int chapter)
        {
            var isOpen = page?.Chapter == chapter;
            var ribbon = new Button { Name = name, Text = mark, TooltipText = title, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand };
            ribbon.AddThemeFontOverride("font", MenuStyle.TitleFont());
            ribbon.AddThemeFontSizeOverride("font_size", 14);
            foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            {
                ribbon.AddThemeColorOverride(state, isOpen ? BookParts.Ink : BookParts.Cream);
            }

            foreach (var (state, light) in new[] { ("normal", 0f), ("hover", 0.12f), ("pressed", 0.2f) })
            {
                var cloth = new StyleBoxFlat { BgColor = (isOpen ? new Color("c9a662") : BookParts.Rust).Lightened(light), CornerRadiusTopRight = 4, CornerRadiusBottomRight = 4 };
                ribbon.AddThemeStyleboxOverride(state, cloth);
            }

            // Um capítulo que ainda corre abre no ano de agora; os outros, no começo.
            var isCurrent = chapter == chapters.Count;
            ribbon.Pressed += () => Open(isCurrent ? _pages.FindLastIndex(p => p.Chapter == chapter) : _pages.FindIndex(p => p.Chapter == chapter));
            _ribbons.AddChild(ribbon);
        }
    }

    private static string Roman(int number)
    {
        var text = "";
        foreach (var (value, sign) in new[] { (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
        {
            for (; number >= value; number -= value)
            {
                text += sign;
            }
        }

        return text;
    }

    /// <summary>Os anos do capítulo aberto. Os que têm um marco levam a cor da tinta forte.</summary>
    private void ShowYears(IReadOnlyList<Chapter> chapters, IReadOnlyList<StoryLine> lines, Colony colony, Page? page)
    {
        StorageParts.Clear(_years);
        var years = page is { } open ? _pages.Where(p => p.Chapter == open.Chapter).ToList() : [];
        _years.Visible = years.Count > 1;
        if (!_years.Visible)
        {
            return;
        }

        var chapter = chapters[page!.Value.Chapter - 1];
        var marked = lines.Where(l => l.IsLandmark && chapter.Covers(l.Minute)).Select(l => colony.Rules.YearOf(new GameTime(l.Minute).Day)).ToHashSet();
        foreach (var each in years)
        {
            var button = BookParts.Link($"{each.Year}", 13, isToggle: true);
            button.Name = $"Year{each.Year}";
            button.AddThemeFontOverride("font", MenuStyle.TitleFont());
            button.TooltipText = $"Ano {each.Year}{(marked.Contains(each.Year) ? "" : ", só o dia a dia")}";
            button.SetPressedNoSignal(each == page);
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
            {
                var style = button.GetThemeStylebox(state);
                (style.ContentMarginLeft, style.ContentMarginRight) = (4, 4);
            }

            if (!marked.Contains(each.Year))
            {
                button.AddThemeColorOverride("font_color", BookParts.Faded with { A = 0.7f });
            }

            button.Pressed += () =>
            {
                Open(_pages.IndexOf(each));
                _shown = "";
            };
            _years.AddChild(button);
        }
    }

    private void ShowChapter(Colony colony, Chapter chapter, Page page, IReadOnlyList<StoryLine> all)
    {
        var lines = all.Where(l => chapter.Covers(l.Minute) && colony.Rules.YearOf(new GameTime(l.Minute).Day) == page.Year).ToList();
        var isLong = _pages.Count(p => p.Chapter == page.Chapter) > 1;
        AddTitle(Texts.TitleOf(chapter, colony), isLong ? $"Ano {page.Year}. {Texts.Span(chapter, colony)}" : Texts.Span(chapter, colony));
        _chapter.AddChild(BookParts.Engraving(PictureOf(chapter, page, lines)));
        AddOpening(Texts.Question(chapter.Kind));

        // O resumo de um ano inteiro fica no capítulo em que ele termina.
        if (page.Year <= Story.WholeYears(colony) && _pages.FindLast(p => p.Year == page.Year) == page)
        {
            var first = ((page.Year - 1) * colony.Rules.DaysPerYear) + 1;
            _chapter.AddChild(BookParts.Heading($"O ano {page.Year}, dias {first} a {first + colony.Rules.DaysPerYear - 1}"));
            foreach (var line in Texts.Describe(Story.Year(colony, page.Year), colony))
            {
                _chapter.AddChild(Rich(line, 16));
            }
        }

        var hidden = _daily.ButtonPressed ? 0 : lines.Count(l => !l.IsLandmark);
        _daily.Text = hidden > 0 ? $"Mostrar o dia a dia ({hidden})" : _daily.ButtonPressed ? "Só os marcos" : "Mostrar o dia a dia";
        _daily.Disabled = hidden == 0 && !_daily.ButtonPressed;
        var visible = lines.Where(l => _daily.ButtonPressed || l.IsLandmark).ToList();
        AddLines(colony, visible);
        if (visible.Count == 0)
        {
            _lines.AddChild(BookParts.Wrapped(hidden == 0 ? "Esta página ainda está em branco." : "Nenhum marco, só o dia a dia.", 16, BookParts.Faded));
        }
    }

    /// <summary>A gravura fala do que está escrito ao lado; sem um fato forte, os lugares da vila se revezam.</summary>
    private static string PictureOf(Chapter chapter, Page page, IReadOnlyList<StoryLine> lines)
    {
        switch (chapter.Kind)
        {
            case ChapterKind.Arrival:
                return "wreck";
            case ChapterKind.Survival:
                return "camp";
            case ChapterKind.Permanence:
                return "winter";
            case ChapterKind.Community:
                return "village";
        }

        foreach (var line in lines.Where(l => l.IsLandmark))
        {
            switch (line.Entry?.Kind)
            {
                case ChronicleKind.LeaderChanged:
                    return "dusk";
                case ChronicleKind.Wedding or ChronicleKind.Born or ChronicleKind.Feast:
                    return "fire";
                case ChronicleKind.FirstSowing or ChronicleKind.FirstHarvest or ChronicleKind.CropLost:
                    return "crop";
                case ChronicleKind.BusinessOpened or ChronicleKind.BankOpened or ChronicleKind.FirstSale:
                    return "market";
            }
        }

        string[] places = ["isle", "houses", "fields", "crop", "dusk"];
        return places[page.Year % places.Length];
    }

    private void ShowPrologue(Colony colony)
    {
        AddTitle(Texts.PrologueTitle, Texts.PrologueNote);
        _chapter.AddChild(BookParts.Engraving("wreck", 0.62f));
        foreach (var part in Texts.Opening(colony))
        {
            _lines.AddChild(Rich(part.Replace("[", "[lb]"), 17));
            _lines.AddChild(Gap(8));
        }
    }

    private void ShowLegacy(Colony colony)
    {
        AddTitle(Texts.LegacyTitle, Texts.LegacyNote);
        _chapter.AddChild(BookParts.Engraving("isle", 0.4f));
        if (colony.IsSettlement)
        {
            var goals = Enum.GetValues<MilestoneKind>();
            _chapter.AddChild(BookParts.Heading($"Criar raízes: {goals.Count(colony.HasReached)} de {goals.Length}"));
            foreach (var goal in goals)
            {
                var isDone = colony.HasReached(goal);
                _chapter.AddChild(BookParts.Wrapped($"{(isDone ? "✓" : "•")} {Texts.Name(goal)}", 16, isDone ? BookParts.Ink : BookParts.Faded));
            }
        }

        var parts = Texts.LegacyPage(colony);
        foreach (var part in parts)
        {
            _lines.AddChild(Rich(part, 16));
            _lines.AddChild(Gap(10));
        }

        if (parts.Count == 0)
        {
            _lines.AddChild(BookParts.Wrapped("Esta página ainda está em branco. O que a vila prometer e o que ela repetir muitas vezes fica escrito aqui.", 16, BookParts.Faded));
        }
    }

    private void ShowOnly(Colony colony, IReadOnlyList<Chapter> chapters, IReadOnlyList<StoryLine> all)
    {
        if (_person == OnlyFollowed)
        {
            AddTitle("Quem você acompanha", "Só o que aconteceu com estas pessoas");
            var faces = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
            foreach (var person in colony.Followed.Select(colony.FindPerson).OfType<Person>())
            {
                faces.AddChild(BookParts.Face(colony, person, Choose, 64));
            }

            _chapter.AddChild(faces);
        }
        else if (colony.FindPerson(_person) is { } person)
        {
            AddTitle(person.Name, person.IsAlive ? "A história de uma pessoa" : "Em memória");
            _chapter.AddChild(BookParts.Face(colony, person, Choose, 150));
        }

        var whole = BookParts.Link("‹ A história de todos", 16);
        whole.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        whole.Pressed += () => _person = Everyone;
        _chapter.AddChild(whole);

        var mine = all.Where(l => _person == OnlyFollowed ? colony.Followed.Any(l.Involves) : l.Involves(_person)).ToList();
        foreach (var chapter in chapters)
        {
            var lines = mine.Where(l => chapter.Covers(l.Minute)).ToList();
            if (lines.Count > 0)
            {
                _lines.AddChild(BookParts.Heading(Texts.TitleOf(chapter, colony)));
                AddLines(colony, lines);
            }
        }

        if (mine.Count == 0)
        {
            _lines.AddChild(BookParts.Wrapped(
                _person == OnlyFollowed && colony.Followed.Count == 0
                    ? "Você ainda não acompanha ninguém. Clique no rosto de um morador e em Acompanhar."
                    : "Nada marcante ainda.", 16, BookParts.Faded));
        }
    }

    private void AddTitle(string title, string note)
    {
        _chapter.AddChild(BookParts.Title(title));
        _chapter.AddChild(BookParts.Subtitle(note));
    }

    /// <summary>A pergunta do capítulo, com a primeira letra grande.</summary>
    private void AddOpening(string text)
    {
        var line = Rich($"[dropcap font=res://assets/fonts/cinzel_600.woff2 font_size=40 margins=0,-6,5,-8 color={BookParts.Rust.ToHtml(false)}]{text[0]}[/dropcap]{text[1..]}", 18);
        line.CustomMinimumSize = new Vector2(0, 42);
        _chapter.AddChild(line);
    }

    private void AddLines(Colony colony, IReadOnlyList<StoryLine> lines)
    {
        foreach (var line in lines)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
            row.AddThemeConstantOverride("separation", 7);
            var day = BookParts.Written($"Dia {new GameTime(line.Minute).Day}", 13, BookParts.Rust);
            day.AddThemeFontOverride("font", MenuStyle.TitleFont());
            day.HorizontalAlignment = HorizontalAlignment.Right;
            (day.CustomMinimumSize, day.SizeFlagsVertical) = (new Vector2(52, 0), SizeFlags.ShrinkBegin);
            row.AddChild(day);
            row.AddChild(new TimelineMark(line.IsLandmark));
            var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
            words.AddThemeConstantOverride("separation", 3);

            // Quem o jogador acompanha tem a linha em letra forte, além do rosto.
            var isFollowed = colony.Followed.Any(line.Involves);
            var text = Texts.Tell(line, colony);
            words.AddChild(Rich(isFollowed ? $"[b]{text}[/b]" : text, line.IsLandmark ? 17 : 15, line.IsLandmark ? BookParts.Ink : BookParts.Faded));
            var people = line.IsLandmark ? Texts.PeopleIn(line, colony).Select(colony.FindPerson).OfType<Person>().ToList() : [];
            if (people.Count > 0)
            {
                var faces = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
                faces.AddThemeConstantOverride("separation", 6);
                foreach (var person in people.Take(MostFaces))
                {
                    faces.AddChild(BookParts.Face(colony, person, Choose));
                }

                words.AddChild(faces);
            }

            words.AddChild(Gap(line.IsLandmark ? 7 : 3));
            row.AddChild(words);
            _lines.AddChild(row);
        }
    }

    private static Control Gap(float height) => new() { CustomMinimumSize = new Vector2(0, height), MouseFilter = MouseFilterEnum.Ignore };

    private RichTextLabel Rich(string text, int size, Color? color = null) => BookParts.Rich(text, size, color ?? BookParts.Ink, Follow);

    private void Choose(int personId) => PersonChosen?.Invoke(personId);

    private void Follow(string link)
    {
        var parts = link.Split(':');
        var numbers = parts.Skip(1).Select(n => int.Parse(n, CultureInfo.InvariantCulture)).ToList();
        if (parts[0] == Texts.PersonLink)
        {
            Choose(numbers[0]);
        }
        else
        {
            PlaceChosen?.Invoke(new GridPosition(numbers[0], numbers[1]));
        }
    }

    /// <summary>O fio que liga os dias, com um ponto em cada um: cheio nos marcos, vazado no dia a dia.</summary>
    private sealed partial class TimelineMark : Control
    {
        private const float DotHeight = 11;

        private readonly bool _isLandmark;

        public TimelineMark(bool isLandmark)
        {
            _isLandmark = isLandmark;
            CustomMinimumSize = new Vector2(11, 0);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            var middle = Size.X / 2;
            DrawLine(new Vector2(middle, 0), new Vector2(middle, Size.Y), BookParts.Faded with { A = 0.6f }, 1);
            var dot = new Vector2(middle, DotHeight);
            DrawCircle(dot, 5.5f, new Color("ecdcb8"));
            if (_isLandmark)
            {
                DrawCircle(dot, 4, BookParts.Rust, antialiased: true);
            }
            else
            {
                DrawCircle(dot, 3, BookParts.Faded, filled: false, width: 1.2f, antialiased: true);
            }
        }
    }
}
