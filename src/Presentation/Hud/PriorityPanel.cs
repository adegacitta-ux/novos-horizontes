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
            if (goal == Goal.Animals)
            {
                _animalRow.AddRange(grid.GetChildren().OfType<Control>().TakeLast(grid.Columns));
            }
        }

        AddChild(grid);
    }

    public event Action<Goal, PriorityLevel>? PriorityChosen;

    public void Refresh(Colony colony)
    {
        foreach (var control in _animalRow)
        {
            control.Visible = colony.IsLivestockKnown;
        }

        foreach (var (goal, row) in _rows)
        {
            var target = colony.TargetOf(goal);
            row.Stock.Text = goal switch
            {
                Goal.Animals => colony.Buildings.Where(b => b.IsComplete && colony.AnimalsIn(b).Any()).ToList() is { Count: > 0 } pens
                    ? $"{pens.Count(colony.IsTended)} de {pens.Count} tratados"
                    : "nenhum no cercado",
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
        _ => Sprites.Icon("hammer"),
    };
}
