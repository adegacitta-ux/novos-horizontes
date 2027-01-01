using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Um morador na galeria: o rosto, o nome e o que faz agora. Com pouca gente é uma linha larga, com necessidades e tarefa; com
/// a vila crescida, um cartão estreito.
/// </summary>
public partial class PersonRow : VBoxContainer
{
    public const int CardWidth = 122;
    private const int WideWidth = 384;
    private const int IconSize = 15;

    private readonly bool _isWide;
    private readonly Portrait _portrait;
    private readonly Label _title = new();
    private readonly Button _face = new() { Flat = true, FocusMode = FocusModeEnum.None };
    private readonly TextureRect _mood = CreateBadge();
    private readonly TextureRect _follow = CreateBadge();
    private readonly Label _activity = new();
    private readonly Label _talent = new();
    private readonly Label _alarm = new();
    private readonly OptionButton _task = new() { FocusMode = FocusModeEnum.None };
    private readonly NeedBars _bars;
    private List<Assignment> _options = [];

    public PersonRow(Person person, bool isWide)
    {
        PersonId = person.Id;
        _isWide = isWide;
        _portrait = isWide ? new Portrait(56, 62) : new Portrait(76, 80);
        _bars = new NeedBars(46);

        // O rosto é o botão; o resto do cartão responde do mesmo jeito.
        _face.Name = $"Mood{person.Id}";
        _face.CustomMinimumSize = _portrait.CustomMinimumSize;
        _face.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _face.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        _face.Pressed += () => Chosen?.Invoke(PersonId);
        _face.AddChild(_portrait);
        _mood.Position = new Vector2(_portrait.CustomMinimumSize.X - 15, _portrait.CustomMinimumSize.Y - 15);
        _face.AddChild(_mood);
        _follow.Texture = Sprites.Icon("follow");
        _follow.Position = new Vector2(-3, -3);
        _face.AddChild(_follow);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        GuiInput += input =>
        {
            if (!_face.Disabled && input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                Chosen?.Invoke(PersonId);
            }
        };

        HudStyle.Write(_title, 16, HudStyle.Text, isBold: true);
        HudStyle.Write(_talent, 14, new Color("e3c98f"));
        HudStyle.Write(_activity, 14, HudStyle.Muted);
        HudStyle.Write(_alarm, 14, Signals.BadText, isBold: true);
        AddThemeConstantOverride("separation", 0);
        if (isWide)
        {
            AddWide();
        }
        else
        {
            AddCard();
        }

        _task.ItemSelected += index => AssignmentChosen?.Invoke(PersonId, _options[(int)index]);
    }

    public int PersonId { get; }

    public event Action<int, Assignment>? AssignmentChosen;

    /// <summary>O jogador quer ver a pessoa de perto.</summary>
    public event Action<int>? Chosen;

    public void Refresh(Colony colony)
    {
        var person = colony.FindPerson(PersonId)!;
        _portrait.Show(colony, person);
        var role = person.IsFounder ? "você" : colony.Heir == person ? "vai suceder" : "";
        _title.Text = $"{person.Name}{(_isWide && role != "" ? $" ({role})" : "")}, {Texts.Age(colony, person)}";
        _face.Disabled = !person.IsAlive;
        _face.TooltipText = !person.IsAlive ? "" : colony.IsMoodKnown ? "Ver humor e relações" : "Ver a história e as aptidões";
        _mood.Visible = colony.ShowsMood(person);
        if (_mood.Visible)
        {
            _mood.Texture = Sprites.Icon(colony.MoodOf(person), person.Feeling);
        }

        _follow.Visible = colony.IsFollowed(person);
        var activity = Texts.Activity(colony, person);
        _activity.Text = _isWide ? activity : activity.Split('\n')[0];
        TooltipText = $"{_title.Text}\n{activity}\n{Texts.DispositionNote(colony, person)}".TrimEnd();
        if (_isWide)
        {
            // Lugar fixo para o motivo, para o painel não pular quando ele aparece.
            _activity.CustomMinimumSize = new Vector2(0, !person.IsFounder && !person.IsVisitor ? 40 : 0);
        }

        var need = Texts.NeedOf(colony, person);
        var blocked = IsBlocked(activity);
        _alarm.Visible = !_isWide && (need is not null || blocked);
        _alarm.Text = need is not null ? $"! {need}" : blocked ? "!" : "";
        _alarm.TooltipText = blocked ? activity : need ?? "";
        _bars.Visible = _isWide && !person.IsVisitor;
        if (_bars.Visible)
        {
            _bars.Refresh(colony, person);
        }

        Modulate = person.IsAlive ? Colors.White : new Color(1, 1, 1, 0.5f);
        RefreshTalent(colony, person, role);
        _task.Visible = _isWide && !person.IsFounder && !person.IsVisitor && !colony.IsSettlement;
        if (_task.Visible)
        {
            RefreshTasks(colony, person);
        }
    }

    /// <summary>Cartões estreitos destacam bloqueios que, na linha larga, já aparecem por extenso.</summary>
    private static bool IsBlocked(string activity) =>
        activity.StartsWith("Parado:", StringComparison.Ordinal)
        || activity.StartsWith("Conserto parado:", StringComparison.Ordinal)
        || activity.StartsWith("Estoque cheio.", StringComparison.Ordinal);

    private void RefreshTalent(Colony colony, Person person, string role)
    {
        // O ofício diz mais sobre a pessoa do que o talento, que continua na explicação.
        var talent = !colony.IsSettlement || !person.IsAlive || colony.StageOf(person) == LifeStage.Child ? ""
            : person.Trade is { } trade ? $"vive {Texts.TradeOf(trade.Goal)}"
            : colony.TalentOf(person) is { } gift ? Texts.Talent(gift) : "";
        _talent.Text = _isWide || role == "" ? talent : talent == "" ? role : $"{role}, {talent}";
        _talent.Visible = _talent.Text != "";
        _talent.TooltipText = talent == "" ? "" : $"{Texts.TradeNote(colony, person)}\n{Texts.Skills(colony, person)}".Trim();
    }

    private void AddWide()
    {
        CustomMinimumSize = new Vector2(WideWidth, 0);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(_face);
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        words.AddThemeConstantOverride("separation", 0);
        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        header.AddChild(_title);
        _task.AddThemeConstantOverride("icon_max_width", IconSize);
        _task.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        header.AddChild(_task);
        _talent.MouseFilter = MouseFilterEnum.Pass;
        header.AddChild(_talent);
        words.AddChild(header);
        words.AddChild(_activity);
        words.AddChild(_bars);
        row.AddChild(words);
        AddChild(row);
        AddChild(new HSeparator());
    }

    private void AddCard()
    {
        CustomMinimumSize = new Vector2(CardWidth, 0);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        column.AddThemeConstantOverride("separation", -1);
        column.AddChild(_face);
        foreach (var label in new[] { _title, _talent, _activity, _alarm })
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.CustomMinimumSize = new Vector2(CardWidth, 0);
            column.AddChild(label);
        }

        _talent.MouseFilter = MouseFilterEnum.Pass;

        // No cartão estreito, a falta vem escrita, e a tarefa já não se escolhe por pessoa.
        column.AddChild(_bars);
        column.AddChild(_task);
        AddChild(column);
    }

    private static TextureRect CreateBadge() => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        Size = new Vector2(18, 18),
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore,
        Visible = false,
    };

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
}
