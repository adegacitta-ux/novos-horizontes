using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma pessoa de perto: o humor com as causas, as relações e as aptidões.</summary>
public partial class PersonPanel : VBoxContainer
{
    /// <summary>Largura do que está dentro da gaveta.</summary>
    private const float Room = 384;
    private const float BarWidth = 90f;
    private const float TightHeight = 420;
    private const float FaceSize = 32;
    private const float BondWidth = 180;
    private const int VisibleMemories = 4;
    private const int ScrollBarWidth = 12;

    /// <summary>Leva o peso das causas da visita à escala das do humor.</summary>
    private const int VisitWeight = 1000;

    /// <summary>Leva os pontos da disposição à escala das causas do humor.</summary>
    private const int WakingWeight = 300;

    private readonly Portrait _portrait = new(108, 122);
    private readonly TextureRect _face = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(20, 20),
        SizeFlagsVertical = SizeFlags.ShrinkBegin,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
    };
    private readonly Label _title = new();
    private readonly Label _activity = new();
    private readonly Label _reason = new();
    private readonly Label _effect = new();
    private readonly VBoxContainer _causes = new();
    private readonly VBoxContainer _causesColumn;
    private readonly Label _waking = new();
    private readonly VBoxContainer _wakingCauses = new();
    private readonly VBoxContainer _wakingColumn;
    private readonly VBoxContainer _pastColumn;
    private readonly VBoxContainer _head = new();
    private readonly HBoxContainer _header = new();
    private readonly VBoxContainer _pages = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _now = CreatePage("PersonNow");
    private readonly VBoxContainer _lifePage = CreatePage("PersonLife");
    private readonly Button _nowTab = GameHud.CreateButton("Agora", toggle: true);
    private readonly Button _lifeTab = GameHud.CreateButton("Vida", toggle: true);
    private readonly NeedBars _needs = new(54);
    private readonly Control _bondsColumn;
    private readonly Control _skillsColumn;
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly Label _past = new();
    private readonly HFlowContainer _bonds = new();
    private readonly Label _skills = new();
    private readonly Label _places = new();
    private readonly Control _placesColumn;
    private readonly Label _trust = new();
    private readonly VBoxContainer _memories = new();
    private readonly Button _follow = GameHud.CreateButton("Acompanhar", toggle: true);
    private readonly Button _followPartner = GameHud.CreateButton("");
    private readonly VBoxContainer _family = new();
    private readonly Label _life = new();
    private readonly Label _learning = new() { Name = "Learning" };
    private readonly Label _risk = new() { Name = "Risk" };
    private readonly Label _chores = new() { Name = "Chores" };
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
        CustomMinimumSize = new Vector2(Room, 0);
        AddThemeConstantOverride("separation", 6);
        var top = new HBoxContainer();
        var back = GameHud.CreateButton("‹ Todos");
        back.Name = "BackToPeople";
        back.TooltipText = "Voltar à lista de moradores";
        back.Pressed += () => BackChosen?.Invoke();
        top.AddChild(back);
        top.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var close = GameHud.CreateButton("Fechar");
        close.Pressed += () => Closed?.Invoke();
        top.AddChild(close);
        AddChild(top);

        _header.AddThemeConstantOverride("separation", 12);
        _header.AddChild(_portrait);
        var names = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        names.AddThemeConstantOverride("separation", 0);
        names.AddChild(Small(_title));
        HudStyle.Write(_title, 21, MenuStyle.Gold, isBold: true);
        names.AddChild(Small(_activity));
        HudStyle.Write(_activity, 15, Colors.White, isBold: true);
        names.AddChild(Small(_reason));
        HudStyle.Write(_reason, 14, HudStyle.Muted);
        var mood = new HBoxContainer();
        mood.AddChild(_face);
        _effect.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        mood.AddChild(Small(_effect));
        names.AddChild(mood);
        names.AddChild(Small(_life));
        _header.AddChild(names);
        _head.AddThemeConstantOverride("separation", 6);
        _head.AddChild(_header);
        _head.AddChild(_needs);
        AddChild(_head);
        var buttons = new HFlowContainer();
        foreach (var button in new[] { _stay, _help, _marry, _nameHeir, _followPartner, _follow, _find })
        {
            HudStyle.Write(button, 14, HudStyle.Text);
            buttons.AddChild(button);
        }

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

        var tabs = new HBoxContainer();
        var pages = new ButtonGroup();
        foreach (var (tab, name, page) in new[] { (_nowTab, "PersonNowTab", _now), (_lifeTab, "PersonLifeTab", _lifePage) })
        {
            tab.Name = name;
            tab.ButtonGroup = pages;
            HudStyle.Write(tab, 15, HudStyle.Text);
            tab.Pressed += () => ShowPage(page);
            tabs.AddChild(tab);
        }

        _nowTab.TooltipText = "Como acordou, o que pesa no humor, as relações e a família";
        _lifeTab.TooltipText = "De onde veio, o que não esquece, no que é bom e os lugares que conhece";
        AddChild(tabs);

        var facts = new VBoxContainer();
        facts.AddThemeConstantOverride("separation", 0);
        foreach (var label in new[] { _risk, _chores, _learning, _trade, _purse, _trust, _view })
        {
            facts.AddChild(Small(label));
        }

        _now.AddChild(facts);
        _causesColumn = Column("O que pesa no humor", _causes);
        _bondsColumn = Column("Relações", _bonds);
        var waking = new VBoxContainer();
        waking.AddChild(Small(_waking));
        waking.AddChild(_wakingCauses);
        _wakingColumn = Column("Como acordou hoje", waking);
        _wakingColumn.Name = "Waking";
        _now.AddChild(_wakingColumn);
        _now.AddChild(_causesColumn);
        _now.AddChild(_bondsColumn);
        _now.AddChild(Column("Família", _family));
        _pastColumn = Column("De onde veio", Small(_past));
        _skillsColumn = Column("Aptidões", Small(_skills));
        _placesColumn = Column("Lugares que conhece", Small(_places));
        _lifePage.AddChild(_pastColumn);
        _lifePage.AddChild(Column("O que não esquece", _memories));
        _lifePage.AddChild(_skillsColumn);
        _lifePage.AddChild(_placesColumn);
        _pages.AddThemeConstantOverride("separation", 6);
        _pages.AddChild(_now);
        _pages.AddChild(_lifePage);
        _scroll.AddChild(_pages);
        AddChild(_scroll);
        AddChild(buttons);
        ShowPage(_now);
    }

    /// <summary>A gaveta tem sempre a mesma largura; o que não cabe na altura rola.</summary>
    public void Fit(float height)
    {
        // Com pouca altura (texto a 150%), o retrato rola junto com a página, e o que se lê fica com o espaço.
        var parent = height < TightHeight ? _pages : (Node)this;
        if (_head.GetParent() != parent)
        {
            _head.Reparent(parent, keepGlobalTransform: false);
            parent.MoveChild(_head, parent == this ? 1 : 0);
        }

        var rest = GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y;
        _scroll.CustomMinimumSize = new Vector2(Room, Mathf.Min(_pages.GetCombinedMinimumSize().Y, Mathf.Max(80, height - rest)));
    }

    private void ShowPage(VBoxContainer page)
    {
        (_now.Visible, _lifePage.Visible) = (page == _now, page == _lifePage);
        _nowTab.SetPressedNoSignal(_now.Visible);
        _lifeTab.SetPressedNoSignal(_lifePage.Visible);
        _scroll.ScrollVertical = 0;
    }

    private static VBoxContainer CreatePage(string name)
    {
        var page = new VBoxContainer { Name = name, CustomMinimumSize = new Vector2(Room - ScrollBarWidth, 0) };
        page.AddThemeConstantOverride("separation", 10);
        return page;
    }

    /// <summary>O jogador quer voltar à lista de moradores.</summary>
    public event Action? BackChosen;

    /// <summary>O jogador quer ver de perto alguém das relações.</summary>
    public event Action<int>? PersonChosen;

    public event Action? Closed;

    public event Action<int>? FollowToggled;

    public event Action<int>? FindChosen;

    public event Action? StayChosen;

    public event Action? HelpChosen;

    public event Action<int>? MarriageChosen;

    public event Action<int>? HeirChosen;

    public void Refresh(Colony colony, Person person)
    {
        if (_personId != person.Id)
        {
            _personId = person.Id;
            ShowPage(_now);
        }

        _portrait.Show(colony, person);
        _needs.Visible = !person.IsVisitor;
        _needs.Refresh(colony, person);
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
        var activity = Texts.Activity(colony, person).Split('\n', 2);
        _activity.Text = activity[0];
        _reason.Text = activity.Length > 1 ? activity[1] : "";
        _reason.Visible = _reason.Text != "";
        RefreshFamily(colony, person);
        _learning.Text = Texts.LearningNote(colony, person);
        _learning.Visible = _learning.Text != "";
        _risk.Text = Texts.RiskNote(colony, person);
        _risk.Visible = _risk.Text != "";
        _risk.AddThemeColorOverride("font_color", person.Wound is not null || (colony.HeavyWorkOf(person) is { } heavy && colony.IsDangerous(person, heavy)) ? Signals.BadText : new Color("c9c2b0"));
        _chores.Text = Texts.ChoreNote(colony, person);
        _chores.Visible = _chores.Text != "";
        _chores.AddThemeColorOverride("font_color", person.Resents is not null ? Signals.BadText : new Color("c9c2b0"));
        _trade.Visible = person.Trade is not null;
        _trade.Text = Texts.TradeNote(colony, person);
        _purse.Text = Texts.PurseNote(colony, person);
        _purse.Visible = _purse.Text != "";
        _face.Visible = colony.ShowsMood(person);
        _causesColumn.Visible = person.IsVisitor || colony.ShowsMood(person);
        ((Label)_causesColumn.GetChild(0)).Text = person.IsVisitor ? "O que acha do lugar" : "O que pesa no humor";
        _wakingColumn.Visible = colony.HasDisposition(person);
        _waking.Text = Texts.DispositionNote(colony, person);
        var waking = _wakingColumn.Visible ? person.Disposition!.Factors : [];
        var mood = colony.MoodOf(person);
        var isMourning = colony.IsMourning(person);
        _face.Texture = isMourning ? Sprites.Icon("mood_grief") : Sprites.Icon(mood);
        _effect.Text = person.IsVisitor ? Texts.VisitorMind(colony, person)
            : !colony.IsMoodKnown ? "" : !colony.HasMood(person) && colony.ShowsMood(person) ? Texts.SilentMood(mood, isMourning, person.IsFounder)
            : colony.HasMood(person) ? Texts.Describe(mood, isMourning, colony.Rules.Mood.WorkPercent[mood]) : "";
        _effect.Visible = _effect.Text != "";
        _skills.Text = Texts.Skills(colony, person);
        _places.Text = Texts.PlacesOf(colony, person);

        // Antes de o grupo se conhecer, só se sabe quem é a pessoa e o que ela faz agora.
        var isKnown = colony.IsMoodKnown || colony.IsStoryKnown(person);
        _bondsColumn.Visible = _skillsColumn.Visible = isKnown;
        _placesColumn.Visible = !person.IsVisitor && isKnown;
        _past.Text = Texts.PastNote(colony, person);
        _pastColumn.Visible = _past.Text != "";
        _nowTab.Visible = _lifeTab.Visible = isKnown || person.IsVisitor || _pastColumn.Visible;

        // No humor, peso positivo piora; na visita, atrai. As barras mostram sempre o ruim em vermelho.
        List<(string Text, int Harm)> factors = colony.IsWaitingForHome(person) ? [] : person.IsVisitor
            ? [.. colony.VisitFactorsOf(person).Select(f => (Texts.Describe(f, colony), -f.Amount * VisitWeight))]
            : colony.ShowsMood(person)
                ? [.. colony.MoodFactorsOf(person).Where(f => Math.Abs(f.Amount) >= 100).Select(f => (Texts.Describe(f, colony), f.Amount))]
                : [];
        var bonds = colony.BondsOf(person);
        var grudges = Texts.Grudges(colony, person).ToList();
        var family = Texts.Family(colony, person);
        _family.GetParent<Control>().Visible = isKnown && family.Count > 0;
        var memories = person.IsVisitor ? [] : colony.MemoriesOf(person);
        _memories.GetParent<Control>().Visible = !person.IsVisitor && isKnown;

        // Só refaz as listas quando algo que se vê mudou.
        var shown = $"{person.Id}:{string.Join(",", waking.Select(f => $"{f.Cause}{f.Amount}"))}:{string.Join(",", family)}:{string.Join(",", factors.Select(f => $"{f.Text}{f.Harm / 100}"))}:{string.Join(",", bonds.Select(b => $"{b.FirstId}{b.SecondId}{b.Kind}"))}:{string.Join(",", grudges)}:{string.Join(",", memories.Select(m => m.Entry.Id))}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        Clear(_wakingCauses);
        foreach (var factor in waking)
        {
            AddCause(_wakingCauses, Texts.Describe(factor, person), -factor.Amount * WakingWeight, "Atrapalha o dia", "Ajuda o dia");
        }

        if (_wakingColumn.Visible && waking.Count == 0)
        {
            _wakingCauses.AddChild(Small(new Label { Text = "Nada em especial." }));
        }

        Clear(_causes);
        foreach (var (text, harm) in factors)
        {
            AddCause(_causes, text, harm, person.IsVisitor ? "Afasta" : "Piora o humor", person.IsVisitor ? "Atrai" : "Melhora o humor");
        }

        if (factors.Count == 0)
        {
            _causes.AddChild(Small(new Label { Text = "Nada em especial." }));
        }

        Clear(_family);
        foreach (var text in family)
        {
            _family.AddChild(Small(new Label { Text = text }));
        }

        ShowMemories(colony, memories);
        Clear(_bonds);
        foreach (var bond in bonds)
        {
            var other = colony.FindPerson(bond.Other(person.Id))!;
            var isShort = bond.Grievance is null;
            var line = Small(new Label { Text = Texts.Describe(bond.Kind, other.Name) + (isShort ? "" : $".{Texts.GrievanceNote(bond.Grievance!, colony)}") });
            line.AddThemeColorOverride("font_color", bond.Kind == BondKind.Rivals ? Signals.BadText : Signals.GoodText);
            line.CustomMinimumSize = new Vector2(isShort ? BondWidth - FaceSize - 6 : Room - ScrollBarWidth - FaceSize - 6, 0);
            line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var face = new Button { Name = $"Bond{other.Id}", Flat = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(FaceSize, FaceSize), TooltipText = $"Ver {other.Name}", Disabled = !other.IsAlive || other.DepartedAt is not null };
            var portrait = new Portrait(FaceSize, FaceSize);
            portrait.Show(colony, other);
            face.AddChild(portrait);
            face.Pressed += () => PersonChosen?.Invoke(other.Id);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            row.AddChild(face);
            row.AddChild(line);
            _bonds.AddChild(row);
        }

        foreach (var grudge in grudges)
        {
            var line = Small(new Label { Text = grudge });
            line.AddThemeColorOverride("font_color", Signals.BadText);
            line.CustomMinimumSize = new Vector2(Room - ScrollBarWidth, 0);
            _bonds.AddChild(line);
        }

        if (bonds.Count + grudges.Count == 0)
        {
            var nobody = Small(new Label { Text = "Ainda ninguém próximo. A convivência aproxima ou afasta as pessoas." });
            nobody.CustomMinimumSize = new Vector2(Room - ScrollBarWidth, 0);
            _bonds.AddChild(nobody);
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

    private static void AddCause(Container causes, string text, int amount, string harms, string helps)
    {
        var row = new HBoxContainer
        {
            TooltipText = amount > 0 ? harms : helps,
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
        causes.AddChild(row);
    }

    private static VBoxContainer Column(string title, Control content)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        var label = new Label { Text = title };
        HudStyle.Write(label, 16, MenuStyle.Gold, isBold: true);
        column.AddChild(label);
        column.AddChild(content);
        return column;
    }

    /// <summary>Texto corrido, que quebra a linha na largura da gaveta.</summary>
    private static Label Small(Label label)
    {
        HudStyle.Write(label, 15, HudStyle.Text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(40, 0);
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
