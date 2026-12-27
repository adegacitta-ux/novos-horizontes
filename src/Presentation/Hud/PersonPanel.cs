using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma pessoa de perto: o humor com as causas, as relações e as aptidões.</summary>
public partial class PersonPanel : VBoxContainer
{
    private const float BarWidth = 90f;
    private const int VisibleMemories = 4;

    /// <summary>Leva o peso das causas da visita à escala das do humor.</summary>
    private const int VisitWeight = 1000;


    private readonly TextureRect _face = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(34, 34),
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
    };
    private readonly Label _title = new();
    private readonly Label _activity = new();
    private readonly Label _effect = new();
    private readonly VBoxContainer _causes = new();
    private readonly VBoxContainer _causesColumn;
    private readonly VBoxContainer _pastColumn;
    private const int ColumnGap = 22;
    private const int ScrollBarWidth = 10;
    private readonly VBoxContainer _middle = new();
    private readonly HFlowContainer _columns = new();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly Label _past = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250, 0) };
    private readonly VBoxContainer _bonds = new();
    private readonly Label _skills = new();
    private readonly Label _places = new();
    private readonly Control _placesColumn;
    private readonly Label _trust = new();
    private readonly VBoxContainer _memories = new();
    private readonly Button _follow = GameHud.CreateButton("Acompanhar", toggle: true);
    private readonly Button _followPartner = GameHud.CreateButton("");
    private readonly VBoxContainer _family = new();
    private readonly Label _life = new();
    private readonly Label _trade = new();
    private readonly Label _purse = new();
    private readonly Label _view = new();
    private readonly Button _stay = GameHud.CreateButton("Ficar aqui");
    private readonly Button _help = GameHud.CreateButton("Ajudar o grupo");
    private readonly Button _marry = GameHud.CreateButton("Casar");
    private readonly Button _nameHeir = GameHud.CreateButton("Anunciar para suceder você");
    private readonly Button _find = GameHud.CreateButton("Ver no mapa");
    private int _personId;
    private int? _partnerId;
    private string _shown = "";

    public PersonPanel()
    {
        Name = "Person";
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 10);
        header.AddChild(_face);
        var names = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        names.AddThemeConstantOverride("separation", 0);
        _title.AddThemeFontSizeOverride("font_size", 15);
        names.AddChild(_title);
        names.AddChild(Small(_activity));
        names.AddChild(Small(_effect));
        names.AddChild(Small(_life));
        names.AddChild(Small(_trade));
        names.AddChild(Small(_purse));
        names.AddChild(Small(_trust));
        names.AddChild(Small(_view));
        header.AddChild(names);
        var buttons = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2, Alignment = FlowContainer.AlignmentMode.End };
        foreach (var button in new[] { _stay, _help, _marry, _nameHeir, _followPartner, _follow, _find })
        {
            button.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            buttons.AddChild(button);
        }

        header.AddChild(buttons);

        _stay.Name = "Stay";
        _stay.TooltipText = "Fica parado neste lugar até a sua próxima ordem. À noite, dorme na barraca";
        _stay.Pressed += () => StayChosen?.Invoke();
        _help.Name = "Help";
        _help.TooltipText = "Procura já o que é mais útil, sem esperar. Qualquer ordem sua interrompe";
        _help.Pressed += () => HelpChosen?.Invoke();
        _marry.Name = "Marry";
        _marry.Pressed += () => MarriageChosen?.Invoke(_personId);
        _nameHeir.Name = "NameHeir";
        _nameHeir.Pressed += () => HeirChosen?.Invoke(_personId);
        _follow.Name = "Follow";
        _follow.TooltipText = "Mostra o nome no mapa e destaca o que acontece com a pessoa";
        GameHud.SetIcon(_follow, Sprites.Icon("follow"), 15);
        _follow.Pressed += () => FollowToggled?.Invoke(_personId);
        _followPartner.Pressed += () => FollowToggled?.Invoke(_partnerId ?? _personId);
        _find.Pressed += () => FindChosen?.Invoke(_personId);
        var close = GameHud.CreateButton("Fechar");
        close.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        close.Pressed += () => Closed?.Invoke();
        header.AddChild(close);
        AddChild(header);
        AddChild(new HSeparator());
        var columns = _columns;
        columns.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddThemeConstantOverride("h_separation", ColumnGap);
        columns.AddThemeConstantOverride("v_separation", 10);
        _pastColumn = Column("De onde veio", Small(_past), 250);
        columns.AddChild(_pastColumn);
        _causesColumn = Column("O que pesa no humor", _causes, 250);
        columns.AddChild(_causesColumn);
        var middle = _middle;
        middle.AddThemeConstantOverride("separation", 8);
        middle.AddChild(Column("Relações", _bonds, 0));
        middle.AddChild(Column("Família", _family, 0));
        middle.AddChild(Column("Aptidões", Small(_skills), 0));
        _placesColumn = Column("Lugares que conhece", Small(_places), 0);
        middle.AddChild(_placesColumn);
        columns.AddChild(middle);
        columns.AddChild(Column("O que não esquece", _memories, 270));
        _scroll.AddChild(columns);
        AddChild(_scroll);
    }

    /// <summary>Com o texto grande, as colunas que não cabem lado a lado descem, e o que ainda sobra rola.</summary>
    public void Fit(Vector2 room)
    {
        var shown = _columns.GetChildren().OfType<Control>().Where(c => c.Visible).ToList();
        var wanted = shown.Sum(c => c.GetCombinedMinimumSize().X) + (ColumnGap * (shown.Count - 1)) + ScrollBarWidth;
        var rest = GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y;
        var height = _columns.GetCombinedMinimumSize().Y;
        _scroll.CustomMinimumSize = new Vector2(Mathf.Min(wanted, room.X), Mathf.Min(height, Mathf.Max(80, room.Y - rest)));
    }

    public event Action? Closed;

    public event Action<int>? FollowToggled;

    public event Action<int>? FindChosen;

    public event Action? StayChosen;

    public event Action? HelpChosen;

    public event Action<int>? MarriageChosen;

    public event Action<int>? HeirChosen;

    public void Refresh(Colony colony, Person person)
    {
        _personId = person.Id;
        _stay.Visible = person is { IsFounder: true, IsAlive: true, IsStaying: false } && colony.Mission != MissionStage.Landing;
        _help.Visible = person.IsFounder && colony.CanFounderHelp && !colony.IsFounderHelping;
        _follow.Visible = !person.IsVisitor;
        _follow.SetPressedNoSignal(colony.IsFollowed(person));
        var partner = colony.PartnerOf(person);
        _partnerId = partner?.Id;
        _followPartner.Visible = partner is { IsAlive: true, DepartedAt: null } && colony.IsFollowed(person) && !colony.IsFollowed(partner);
        _followPartner.Text = $"Acompanhar também {partner?.Name}";
        _trust.Visible = colony.IsTrustKnown && colony.HasMood(person);
        if (_trust.Visible)
        {
            _trust.Text = Texts.Trust(colony, person);
            _trust.AddThemeColorOverride("font_color", colony.Distrusts(person) ? Signals.BadText : colony.Trusts(person) ? Signals.GoodText : new Color("c9c2b0"));
        }

        _title.Text = $"{person.Name}, {Texts.Age(colony, person)}";
        var activity = Texts.Activity(colony, person);
        _activity.Text = person.IsFounder ? activity.Replace("\n", ". ", StringComparison.Ordinal) : activity.Split('\n')[0];
        RefreshFamily(colony, person);
        _trade.Visible = person.Trade is not null;
        _trade.Text = Texts.TradeNote(colony, person);
        _purse.Text = Texts.PurseNote(colony, person);
        _purse.Visible = _purse.Text != "";
        _face.Visible = colony.ShowsMood(person);
        _causesColumn.Visible = person.IsVisitor || colony.ShowsMood(person);
        ((Label)_causesColumn.GetChild(0)).Text = person.IsVisitor ? "O que acha do lugar" : "O que pesa no humor";
        var mood = colony.MoodOf(person);
        var isMourning = colony.IsMourning(person);
        _face.Texture = isMourning ? Sprites.Icon("mood_grief") : Sprites.Icon(mood);
        _effect.Text = person.IsVisitor ? Texts.VisitorMind(colony, person)
            : !colony.IsMoodKnown ? "" : !colony.HasMood(person) && colony.ShowsMood(person) ? Texts.SilentMood(mood, isMourning, person.IsFounder)
            : colony.HasMood(person) ? Texts.Describe(mood, isMourning, colony.Rules.Mood.WorkPercent[mood]) : "";
        _effect.Visible = _effect.Text != "";
        _skills.Text = Texts.Skills(colony, person);
        _places.Text = Texts.PlacesOf(colony, person);
        _placesColumn.Visible = !person.IsVisitor;

        // Antes de o grupo se conhecer, só se sabe quem é a pessoa e o que ela faz agora.
        var isKnown = colony.IsMoodKnown || colony.IsStoryKnown(person);
        _middle.Visible = isKnown;
        _past.Text = Texts.PastNote(colony, person);
        _pastColumn.Visible = _past.Text != "";

        // No humor, peso positivo piora; na visita, atrai. As barras mostram sempre o ruim em vermelho.
        List<(string Text, int Harm)> factors = colony.IsWaitingForHome(person) ? [] : person.IsVisitor
            ? [.. colony.VisitFactorsOf(person).Select(f => (Texts.Describe(f, colony), -f.Amount * VisitWeight))]
            : colony.ShowsMood(person)
                ? [.. colony.MoodFactorsOf(person).Where(f => Math.Abs(f.Amount) >= 100).Select(f => (Texts.Describe(f, colony), f.Amount))]
                : [];
        var bonds = colony.BondsOf(person);
        var grudges = Texts.Grudges(colony, person).ToList();
        var family = Texts.Family(colony, person);
        _family.GetParent<Control>().Visible = family.Count > 0;
        var memories = person.IsVisitor ? [] : colony.MemoriesOf(person);
        _memories.GetParent<Control>().Visible = !person.IsVisitor && isKnown;

        // Só refaz as listas quando algo que se vê mudou.
        var shown = $"{person.Id}:{string.Join(",", family)}:{string.Join(",", factors.Select(f => $"{f.Text}{f.Harm / 100}"))}:{string.Join(",", bonds.Select(b => $"{b.FirstId}{b.SecondId}{b.Kind}"))}:{string.Join(",", grudges)}:{string.Join(",", memories.Select(m => m.Entry.Id))}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        Clear(_causes);
        foreach (var (text, harm) in factors)
        {
            AddCause(text, harm, person.IsVisitor);
        }

        if (factors.Count == 0)
        {
            _causes.AddChild(Small(new Label { Text = "Nada em especial." }));
        }

        Clear(_family);
        foreach (var text in family)
        {
            _family.AddChild(Small(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(230, 0) }));
        }

        ShowMemories(colony, memories);
        Clear(_bonds);
        foreach (var bond in bonds)
        {
            var other = colony.FindPerson(bond.Other(person.Id))!;
            var line = Small(new Label
            {
                Text = Texts.Describe(bond.Kind, other.Name) + (bond.Grievance is null ? "" : $".{Texts.GrievanceNote(bond.Grievance, colony)}"),
                AutowrapMode = bond.Grievance is null ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(bond.Grievance is null ? 0 : 200, 0),
            });
            line.AddThemeColorOverride("font_color", bond.Kind == BondKind.Rivals ? Signals.BadText : Signals.GoodText);
            _bonds.AddChild(line);
        }

        foreach (var grudge in grudges)
        {
            var line = Small(new Label { Text = grudge, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(200, 0) });
            line.AddThemeColorOverride("font_color", Signals.BadText);
            _bonds.AddChild(line);
        }

        if (bonds.Count + grudges.Count == 0)
        {
            _bonds.AddChild(Small(new Label { Text = "Ainda ninguém próximo.\nA convivência aproxima ou\nafasta as pessoas." }));
        }
    }

    /// <summary>A fase da vida, a opinião sobre quem lidera e os botões de casar e de anunciar quem vai suceder.</summary>
    private void RefreshFamily(Colony colony, Person person)
    {
        _life.Text = person.IsVisitor ? "" : Texts.LifeNote(colony, person);
        _life.Visible = _life.Text != "";
        _view.Visible = person is { LeaderView: not null, IsFounder: false, IsVisitor: false };
        _view.Text = _view.Visible ? Texts.Describe(person.LeaderView!) : "";

        // Os botões só aparecem para quem um dia poderia; o que falta agora vem na dica.
        var marriage = colony.CanMarry(person.Id);
        _marry.Visible = marriage is CommandResult.Ok or CommandResult.NeedsFriendship && !person.IsVisitor;
        _marry.Disabled = marriage != CommandResult.Ok;
        _marry.TooltipText = Texts.Describe(marriage) ?? $"Formar uma família com {person.Name}";
        var naming = colony.CanNameHeir(person.Id);
        _nameHeir.Visible = naming is CommandResult.Ok or CommandResult.TooYoung;
        _nameHeir.Disabled = naming != CommandResult.Ok;
        _nameHeir.TooltipText = Texts.Describe(naming) ?? "Com tempo para se acostumar, o grupo aceita melhor a troca. Dá para mudar depois.";
    }

    private void ShowMemories(Colony colony, IReadOnlyList<Memory> memories)
    {
        Clear(_memories);
        foreach (var memory in memories.Take(VisibleMemories))
        {
            // As que nunca somem aparecem em destaque; as outras vão perdendo a força.
            var line = Small(new Label
            {
                Text = $"{Texts.Date(colony.Rules, new GameTime(memory.Entry.Minute).Day)}: {Texts.Describe(memory.Entry, colony)}",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(270, 0),
                TooltipText = memory.IsLasting ? "Esta lembrança nunca some" : "Esta lembrança perde força com os dias",
                MouseFilter = MouseFilterEnum.Stop,
            });
            line.Modulate = memory.IsLasting ? Colors.White : new Color(1, 1, 1, 0.6f);
            _memories.AddChild(line);
        }

        if (memories.Count == 0)
        {
            _memories.AddChild(Small(new Label { Text = "Nada marcante ainda." }));
        }
    }

    private void AddCause(string text, int amount, bool isVisitor)
    {
        var row = new HBoxContainer
        {
            TooltipText = (amount > 0, isVisitor) switch
            {
                (true, true) => "Afasta",
                (false, true) => "Atrai",
                (true, false) => "Piora o humor",
                _ => "Melhora o humor",
            },
        };
        var label = Small(new Label { Text = amount > 0 ? $"! {text}" : text });
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        var track = new Control { CustomMinimumSize = new Vector2(BarWidth, 6), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        track.AddChild(new ColorRect
        {
            Color = amount > 0 ? Signals.BadText : Signals.Good,
            Size = new Vector2(Mathf.Clamp(Math.Abs(amount) / 4000f, 0.05f, 1f) * BarWidth, 6),
        });
        row.AddChild(track);
        _causes.AddChild(row);
    }

    private static VBoxContainer Column(string title, Control content, float width)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        var label = new Label { Text = title };
        label.AddThemeColorOverride("font_color", new Color("d9bd78"));
        column.AddChild(label);
        column.AddChild(content);
        return column;
    }

    private static Label Small(Label label)
    {
        label.AddThemeFontSizeOverride("font_size", 12);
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
