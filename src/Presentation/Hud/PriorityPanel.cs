using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma linha por meta do assentamento: estoque, meta, quem está nela e a prioridade.</summary>
public partial class PriorityPanel : VBoxContainer
{
    private readonly Dictionary<Goal, (Label Stock, Label Workers, Dictionary<PriorityLevel, Button> Levels)> _rows = [];

    /// <summary>A linha dos animais, que só aparece quando eles entram na partida.</summary>
    private readonly List<Control> _animalRow = [];
    private readonly List<Control> _fieldRow = [];

    private readonly HBoxContainer _community = new();
    private readonly Label _trust = new();
    private readonly Label _trades = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button _feast = GameHud.CreateButton("");

    public PriorityPanel()
    {
        var help = new Label
        {
            Text = "Estoque e meta do grupo. A prioridade muda a meta de estoque e a vontade de trabalhar nela.",
        };
        help.AddThemeFontSizeOverride("font_size", 12);
        help.Modulate = new Color(1, 1, 1, 0.75f);
        AddChild(help);
        var grid = new GridContainer { Columns = 5 };
        grid.AddThemeConstantOverride("h_separation", 12);
        foreach (var goal in Enum.GetValues<Goal>())
        {
            grid.AddChild(new TextureRect
            {
                Texture = IconOf(goal),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(20, 20),
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            });
            grid.AddChild(new Label { Text = Texts.Name(goal), CustomMinimumSize = new Vector2(62, 0) });
            var stock = new Label { CustomMinimumSize = new Vector2(98, 0) };
            grid.AddChild(stock);
            var workers = new Label
            {
                CustomMinimumSize = new Vector2(150, 0),
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            workers.Modulate = new Color(1, 1, 1, 0.75f);
            grid.AddChild(workers);
            var buttons = new HBoxContainer();
            var levels = new Dictionary<PriorityLevel, Button>();
            foreach (var level in Enum.GetValues<PriorityLevel>())
            {
                var button = GameHud.CreateButton(Texts.Name(level), toggle: true);
                button.Name = $"{goal}{level}";
                button.Pressed += () => PriorityChosen?.Invoke(goal, level);
                levels[level] = button;
                buttons.AddChild(button);
            }

            grid.AddChild(buttons);
            _rows[goal] = (stock, workers, levels);
            if (goal is Goal.Animals or Goal.Fields)
            {
                (goal == Goal.Animals ? _animalRow : _fieldRow).AddRange(grid.GetChildren().OfType<Control>().TakeLast(grid.Columns));
            }
        }

        AddChild(grid);
        _trades.AddThemeFontSizeOverride("font_size", 12);
        _trades.AddThemeColorOverride("font_color", new Color("d9bd78"));
        AddChild(_trades);
        _community.AddThemeConstantOverride("separation", 14);
        _trust.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _trust.AddThemeFontSizeOverride("font_size", 12);
        _community.AddChild(_trust);
        _feast.Name = "Feast";
        _feast.Pressed += () => FeastChosen?.Invoke();
        _community.AddChild(_feast);
        AddChild(_community);
    }

    public event Action<Goal, PriorityLevel>? PriorityChosen;

    public event Action? FeastChosen;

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

        foreach (var control in _animalRow)
        {
            control.Visible = colony.IsLivestockKnown;
        }

        foreach (var control in _fieldRow)
        {
            control.Visible = colony.IsFieldKnown;
        }

        foreach (var (goal, row) in _rows)
        {
            var target = colony.TargetOf(goal);
            row.Stock.Text = goal switch
            {
                Goal.Animals => colony.Buildings.Where(b => b.IsComplete && colony.AnimalsIn(b).Any()).ToList() is { Count: > 0 } pens
                    ? $"{pens.Count(colony.IsTended)} de {pens.Count} tratados"
                    : "nenhum no cercado",
                Goal.Fields => Texts.FieldInBrief(colony),
                Goal.Works => colony.CraftJobs.Count + colony.Buildings.Count(b => !b.IsComplete || colony.NeedsRepair(b)) is > 0 and var open
                    ? $"{open} em andamento"
                    : "nada a fazer",
                Goal.Hides when target == 0 => "todos vestidos",
                _ => $"{colony.ProgressOf(goal)} de {target}",
            };
            var names = colony.People.Where(p => p.IsAlive && p.Choice?.Goal == goal).Select(p => p.Name).ToList();
            row.Workers.Text = names.Count > 0 ? string.Join(", ", names) : "ninguém agora";
            foreach (var (level, button) in row.Levels)
            {
                button.SetPressedNoSignal(colony.Priorities[goal] == level);
            }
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
        _ => Sprites.Icon("hammer"),
    };
}
