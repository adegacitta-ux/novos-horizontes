using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma faixa por meta do assentamento: estoque, meta, o rosto de quem está nela e a prioridade.</summary>
public partial class PriorityPanel : VBoxContainer
{
    /// <summary>De quem são os rostos à vista, para só refazê-los quando alguém muda.</summary>
    private const string ShownMeta = "quem";
    private const int MostFaces = 3;
    private const int Room = 468;

    private readonly Dictionary<Goal, (Control Row, Label Stock, HBoxContainer Workers, LevelPicker Level)> _rows = [];
    private readonly VBoxContainer _chores = new() { Name = "Chores" };
    private readonly Label _shareNote = Note();
    private readonly Label _watchNote = Note();
    private readonly Label _complaints = Note();
    private readonly Dictionary<ChoreShare, Button> _shares = [];
    private readonly Button _watch = GameHud.CreateButton("Vigia à noite", toggle: true);
    private readonly HBoxContainer _community = new();
    private readonly Label _trust = new();
    private readonly Label _trades = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button _feast = GameHud.CreateButton("");

    public PriorityPanel()
    {
        AddThemeConstantOverride("separation", 4);
        var help = new Label
        {
            Text = "A prioridade muda a meta do estoque e a vontade de trabalhar nela.",
        };
        HudStyle.Write(help, 14, HudStyle.Muted);
        AddChild(help);
        foreach (var goal in Enum.GetValues<Goal>())
        {
            AddRow(goal);
        }

        AddChores();
        _trades.CustomMinimumSize = new Vector2(Room, 0);
        HudStyle.Write(_trades, 14, MenuStyle.Gold);
        AddChild(_trades);
        _community.AddThemeConstantOverride("separation", 14);
        _trust.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HudStyle.Write(_trust, 14, HudStyle.Text);
        _trust.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _community.AddChild(_trust);
        _feast.Name = "Feast";
        _feast.Pressed += () => FeastChosen?.Invoke();
        _community.AddChild(_feast);
        AddChild(_community);
    }

    private static Label Note() => new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Room, 0) };

    /// <summary>Como dividir o serviço que ninguém quer, e se alguém vigia à noite.</summary>
    private void AddChores()
    {
        _chores.AddThemeConstantOverride("separation", 3);
        var title = new Label { Text = "O serviço que ninguém quer" };
        HudStyle.Write(title, 16, HudStyle.Text, isBold: true);
        _chores.AddChild(title);
        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 6);
        foreach (var share in Enum.GetValues<ChoreShare>())
        {
            var button = GameHud.CreateButton(Texts.Name(share), toggle: true);
            button.Name = $"Share{share}";
            button.Pressed += () => ShareChosen?.Invoke(share);
            _shares[share] = button;
            choices.AddChild(button);
        }

        choices.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _watch.Name = "Watch";
        _watch.Pressed += () => WatchChosen?.Invoke(_watch.ButtonPressed);
        choices.AddChild(_watch);
        _chores.AddChild(choices);
        foreach (var (note, color) in new[] { (_shareNote, HudStyle.Muted), (_watchNote, HudStyle.Muted), (_complaints, Signals.BadText) })
        {
            HudStyle.Write(note, 14, color);
            _chores.AddChild(note);
        }

        AddChild(_chores);
    }

    private void RefreshChores(Colony colony)
    {
        _chores.Visible = colony.AreChoresKnown;
        if (!_chores.Visible)
        {
            return;
        }

        foreach (var (share, button) in _shares)
        {
            button.SetPressedNoSignal(share == colony.ChoreShare);
            button.TooltipText = Texts.Describe(share, colony);
        }

        _watch.SetPressedNoSignal(colony.KeepsWatch);
        _shareNote.Text = Texts.Describe(colony.ChoreShare, colony);
        _watchNote.Text = Texts.WatchNote(colony);
        _complaints.Text = Texts.ResentSummary(colony);
        _complaints.Visible = _complaints.Text != "";
    }

    private void AddRow(Goal goal)
    {
        var row = new PanelContainer();
        var plate = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.045f) };
        plate.SetCornerRadiusAll(3);
        (plate.ContentMarginLeft, plate.ContentMarginRight, plate.ContentMarginTop, plate.ContentMarginBottom) = (8, 4, 2, 2);
        row.AddThemeStyleboxOverride("panel", plate);
        var parts = new HBoxContainer();
        parts.AddThemeConstantOverride("separation", 10);
        parts.AddChild(Picture.Of(IconOf(goal), new Vector2(26, 26)));
        var words = new VBoxContainer { CustomMinimumSize = new Vector2(112, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        words.AddThemeConstantOverride("separation", -4);
        var name = new Label { Text = Texts.Name(goal) };
        HudStyle.Write(name, 16, HudStyle.Text, isBold: true);
        words.AddChild(name);
        var stock = new Label();
        HudStyle.Write(stock, 14, HudStyle.Muted);
        words.AddChild(stock);
        parts.AddChild(words);
        var workers = new HBoxContainer { CustomMinimumSize = new Vector2(112, 34), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        workers.AddThemeConstantOverride("separation", 3);
        parts.AddChild(workers);
        var level = new LevelPicker(goal);
        level.Chosen += chosen => PriorityChosen?.Invoke(goal, chosen);
        parts.AddChild(level);
        row.AddChild(parts);
        AddChild(row);
        _rows[goal] = (row, stock, workers, level);
    }

    /// <summary>Os primeiros rostos e quantos mais; os nomes de todos ficam na explicação.</summary>
    private static void ShowWorkers(HBoxContainer row, Colony colony, Goal goal)
    {
        var people = colony.People.Where(p => p.IsAlive && p.Choice?.Goal == goal).ToList();
        var shown = string.Join(",", people.Select(p => p.Id));
        if (row.HasMeta(ShownMeta) && row.GetMeta(ShownMeta).AsString() == shown)
        {
            return;
        }

        row.SetMeta(ShownMeta, shown);
        foreach (var child in row.GetChildren())
        {
            row.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var person in people.Take(MostFaces))
        {
            var face = new Portrait(30, 32);
            face.Show(colony, person);
            row.AddChild(face);
        }

        var rest = people.Count - MostFaces;
        if (people.Count == 0 || rest > 0)
        {
            var label = new Label { Text = rest > 0 ? $"+{rest}" : "ninguém agora", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            HudStyle.Write(label, 14, HudStyle.Muted);
            row.AddChild(label);
        }

        row.TooltipText = string.Join(", ", people.Select(p => p.Name));
    }

    public event Action<Goal, PriorityLevel>? PriorityChosen;

    public event Action? FeastChosen;

    public event Action<ChoreShare>? ShareChosen;

    public event Action<bool>? WatchChosen;

    public void Refresh(Colony colony)
    {
        _trades.Visible = colony.AreTradesKnown;
        _trades.Text = _trades.Visible ? Texts.TradeSummary(colony) : "";
        _community.Visible = colony.IsTrustKnown;
        if (_community.Visible)
        {
            var doubters = colony.People.Where(colony.Distrusts).Select(p => p.Name).ToList();
            _trust.Text = $"Confiança do grupo em você: {colony.AverageTrust} de 100." +
                (doubters.Count > 0 ? $" Não seguem as prioridades: {string.Join(", ", doubters)}." : "");
            var problem = colony.CanHoldFeast();
            _feast.Text = colony.IsFeasting ? "Festa em andamento" : $"Fazer uma festa ({colony.FeastCost} de comida)";
            _feast.Disabled = problem != CommandResult.Ok;
            _feast.TooltipText = problem == CommandResult.EnoughAlready
                ? $"Uma festa a cada {colony.Rules.Trust.DaysBetweenFeasts} dias."
                : Texts.Describe(problem) ?? "Uma tarde de folga para todos na roda, com mesa farta.";
        }

        RefreshChores(colony);
        _rows[Goal.Cleaning].Row.Visible = colony.AreChoresKnown;
        _rows[Goal.Animals].Row.Visible = colony.IsLivestockKnown;
        _rows[Goal.Fields].Row.Visible = colony.IsFieldKnown;
        foreach (var (goal, row) in _rows)
        {
            var target = colony.TargetOf(goal);
            row.Stock.Text = goal switch
            {
                Goal.Animals => colony.Buildings.Where(b => b.IsComplete && colony.AnimalsIn(b).Any()).ToList() is { Count: > 0 } pens
                    ? $"{pens.Count(colony.IsTended)} de {pens.Count} tratados"
                    : "nenhum no cercado",
                Goal.Fields => Texts.FieldInBrief(colony),
                Goal.Cleaning => colony.Litter.Count switch { 0 => "tudo limpo", 1 => "1 monte", var piles => $"{piles} montes" },
                Goal.Works => colony.CraftJobs.Count + colony.Buildings.Count(b => !b.IsComplete || colony.NeedsRepair(b)) is > 0 and var open
                    ? $"{open} em andamento"
                    : "nada a fazer",
                Goal.Hides when target == 0 => "todos vestidos",
                _ => $"{colony.ProgressOf(goal)} de {target}",
            };
            ShowWorkers(row.Workers, colony, goal);
            row.Level.Show(colony.Priorities[goal]);
        }
    }

    private static Texture2D IconOf(Goal goal) => goal switch
    {
        Goal.Water => Sprites.Icon(ResourceKind.Water),
        Goal.Food => Sprites.Icon(ResourceKind.Food),
        Goal.Wood => Sprites.Icon(ResourceKind.Wood),
        Goal.Stone => Sprites.Icon(ResourceKind.Stone),
        Goal.Hides => Sprites.Icon(ResourceKind.Hide),
        Goal.Animals => Sprites.Icon("animals"),
        Goal.Fields => Sprites.Icon("field"),
        Goal.Cleaning => Sprites.Icon("broom"),
        _ => Sprites.Icon("hammer"),
    };
}
