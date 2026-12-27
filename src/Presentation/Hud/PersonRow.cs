using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Linha do painel do grupo: nome, atividade, necessidades e tarefa.</summary>
public partial class PersonRow : VBoxContainer
{
    private const int IconSize = 15;
    private const int CrowdedFrom = 6;

    /// <summary>O nome da barra, sem o sinal de falta.</summary>
    private const string NameMeta = "nome";

    private readonly Dictionary<NeedKind, ProgressBar> _needs = [];
    private readonly Label _title = new();
    private readonly Button _mood = GameHud.CreateButton("");
    private readonly TextureRect _follow = new()
    {
        Texture = Sprites.Icon("follow"),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(13, 13),
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        TooltipText = "Você acompanha esta pessoa",
        Visible = false,
    };
    private readonly Label _activity = new();
    private readonly Label _talent = new();
    private readonly ProgressBar _health = CreateBar();
    private readonly ProgressBar _energy = CreateBar();
    private readonly OptionButton _task = new() { FocusMode = FocusModeEnum.None };
    private readonly HBoxContainer _bars = new();
    private List<Assignment> _options = [];

    public PersonRow(Person person)
    {
        PersonId = person.Id;
        var header = new HBoxContainer();
        _mood.Name = $"Mood{person.Id}";
        _mood.Flat = true;
        _mood.Pressed += () => Chosen?.Invoke(PersonId);
        header.AddChild(_mood);
        header.AddChild(_follow);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        _task.AddThemeConstantOverride("icon_max_width", IconSize);
        _task.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        header.AddChild(_task);
        _talent.AddThemeFontSizeOverride("font_size", 11);
        _talent.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _talent.MouseFilter = MouseFilterEnum.Stop;
        header.AddChild(_talent);
        AddChild(header);

        _activity.AddThemeFontSizeOverride("font_size", 11);
        _activity.Modulate = new Color(1, 1, 1, 0.75f);
        AddChild(_activity);

        AddBar(_bars, "Saúde", _health);
        AddBar(_bars, "Fôlego", _energy);
        foreach (var kind in Enum.GetValues<NeedKind>())
        {
            _needs[kind] = CreateBar();
            AddBar(_bars, Texts.Name(kind), _needs[kind]);
        }

        AddChild(_bars);
        AddThemeConstantOverride("separation", 1);
        AddChild(new HSeparator());

        _task.ItemSelected += index => AssignmentChosen?.Invoke(PersonId, _options[(int)index]);
    }

    public int PersonId { get; }

    public event Action<int, Assignment>? AssignmentChosen;

    /// <summary>O jogador quer ver a pessoa de perto.</summary>
    public event Action<int>? Chosen;

    public void Refresh(Colony colony)
    {
        var person = colony.FindPerson(PersonId)!;
        _title.Text = $"{person.Name}{(person.IsFounder ? " (você)" : colony.Heir == person ? " (vai suceder)" : "")}, {Texts.Age(colony, person)}";
        _mood.Visible = (colony.IsMoodKnown || colony.IsStoryKnown(person)) && person.IsAlive;
        if (_mood.Visible)
        {
            GameHud.SetIcon(_mood, !colony.ShowsMood(person) ? Sprites.Icon("people") : Sprites.Icon(colony.MoodOf(person), person.Feeling), 18);
        }

        _mood.TooltipText = colony.IsMoodKnown ? "Ver humor e relações" : "Ver a história e as aptidões";
        _follow.Visible = colony.IsFollowed(person);
        _activity.Text = Texts.Activity(colony, person);

        // Lugar fixo para o motivo, para o painel não pular quando ele aparece.
        _activity.CustomMinimumSize = new Vector2(0, !person.IsFounder && !person.IsVisitor ? 36 : 0);

        // Com muita gente, as barras só aparecem para quem precisa de atenção.
        _bars.Visible = !person.IsVisitor && (person.IsFounder || colony.People.Count(p => p.IsAlive) <= CrowdedFrom
            || person.Health < GameRules.Full / 2 || Enum.GetValues<NeedKind>().Any(n => person.GetNeed(n).Value < GameRules.Full / 4));
        Modulate = person.IsAlive ? Colors.White : new Color(1, 1, 1, 0.5f);
        SetBar(_health, person.Health);
        SetBar(_energy, person.Energy);
        foreach (var (kind, bar) in _needs)
        {
            // Um desafio só aparece depois de começar.
            bar.GetParent<Control>().Visible = colony.IsNeedActive(kind);
            SetBar(bar, person.GetNeed(kind).Value);
        }

        _talent.Visible = colony.IsSettlement && person.IsAlive && colony.StageOf(person) != LifeStage.Child;
        if (_talent.Visible)
        {
            // O ofício diz mais sobre a pessoa do que o talento, que continua na dica.
            _talent.Text = person.Trade is { } trade ? $"vive {Texts.TradeOf(trade.Goal)}"
                : colony.TalentOf(person) is { } talent ? Texts.Talent(talent) : "";
            _talent.TooltipText = $"{Texts.TradeNote(colony, person)}\n{Texts.Skills(colony, person)}".Trim();
        }

        _task.Visible = !person.IsFounder && !person.IsVisitor && !colony.IsSettlement;
        if (_task.Visible)
        {
            RefreshTasks(colony, person);
        }
    }

    private void RefreshTasks(Colony colony, Person person)
    {
        var options = Enum.GetValues<Assignment>().Where(colony.IsAvailable).ToList();
        if (!options.SequenceEqual(_options))
        {
            _options = options;
            _task.Clear();
            foreach (var option in options)
            {
                AddTask(option);
            }
        }

        _task.Disabled = !person.IsAlive;
        var selected = options.IndexOf(person.Assignment);
        if (_task.Selected != selected)
        {
            _task.Select(selected);
        }
    }

    private void AddTask(Assignment option)
    {
        var icon = option switch
        {
            Assignment.Water => Sprites.Icon(ResourceKind.Water),
            Assignment.Food => Sprites.Icon(ResourceKind.Food),
            Assignment.Wood => Sprites.Icon(ResourceKind.Wood),
            Assignment.Stone => Sprites.Icon(ResourceKind.Stone),
            Assignment.Fish => Sprites.Icon("fish"),
            Assignment.Hunt => Sprites.Icon("hunt"),
            Assignment.Tend => Sprites.Icon("animals"),
            Assignment.Farm => Sprites.Icon("field"),
            Assignment.Build => Sprites.Icon("hammer"),
            _ => null,
        };
        if (icon is null)
        {
            _task.AddItem(Texts.Name(option));
            return;
        }

        _task.AddIconItem(icon, Texts.Name(option));
        _task.GetPopup().SetItemIconMaxWidth(_task.ItemCount - 1, IconSize);
    }

    private static void AddBar(HBoxContainer bars, string text, ProgressBar bar)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 10);
        label.SetMeta(NameMeta, text);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        column.AddChild(label);
        column.AddChild(bar);
        bars.AddChild(column);
    }

    private static ProgressBar CreateBar()
    {
        var bar = new ProgressBar
        {
            MaxValue = GameRules.Full,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(41, 4),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Signals.Good });
        return bar;
    }

    /// <summary>A cor e, no nome da barra, um ou dois sinais dizem quando falta.</summary>
    private static void SetBar(ProgressBar bar, int value)
    {
        bar.Value = value;
        var (color, sign) = value < GameRules.Full / 5 ? (Signals.Critical, " !!") : value < GameRules.Full / 2 ? (Signals.Low, " !") : (Signals.Good, "");
        ((StyleBoxFlat)bar.GetThemeStylebox("fill")).BgColor = color;
        var label = bar.GetParent().GetChild<Label>(0);
        label.Text = label.GetMeta(NameMeta).AsString() + sign;
        label.Modulate = new Color(1, 1, 1, sign == "" ? 0.6f : 1f);
    }
}
