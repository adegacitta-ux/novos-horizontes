using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Um cartão por ferramenta: desenho, custo, quantas o grupo tem e quanto resta de cada uma. O clique fabrica.</summary>
public partial class ToolPanel : VBoxContainer
{
    private readonly Label _status = new();
    private const int CardWidth = 146;

    private readonly Dictionary<ToolKind, (PictureCard Card, WearBars Wear, Label Problem)> _cards = [];

    public ToolPanel()
    {
        HudStyle.Write(_status, 15, HudStyle.Muted);
        AddChild(_status);
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var kind in Enum.GetValues<ToolKind>())
        {
            var card = new PictureCard(Picture.Of(kind, new Vector2(56, 56)), CardWidth, extra: 26) { Text = Texts.Name(kind) };
            var wear = new WearBars();
            card.AddChild(wear);
            wear.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (wear.OffsetTop, wear.OffsetBottom) = (-8, -4);
            var problem = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            HudStyle.Write(problem, 13, HudStyle.Muted);
            card.AddChild(problem);
            problem.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (problem.OffsetTop, problem.OffsetBottom, problem.OffsetLeft, problem.OffsetRight) = (-28, -10, 4, -4);
            card.Pressed += () => CraftChosen?.Invoke(kind);
            _cards[kind] = (card, wear, problem);
            grid.AddChild(card);
        }

        AddChild(grid);
    }

    /// <summary>Se a linha de cima conta o que está sendo feito; o painel da bancada já conta.</summary>
    public bool ShowsQueue { get; init; } = true;

    public event Action<ToolKind>? CraftChosen;

    public void Refresh(Colony colony)
    {
        _status.Text = colony.CraftJobs.Count == 0 || !ShowsQueue
            ? "Clique em uma ferramenta para fabricar. A barra diz quanto resta de cada uma."
            : "Fabricando: " + string.Join(", ", colony.CraftJobs.Select(
                j => $"{Texts.Name(j.Kind).ToLowerInvariant()} {100 * j.WorkDone / colony.Rules.Tools[j.Kind].WorkMinutes}%"));
        foreach (var (kind, (card, wear, note)) in _cards)
        {
            var rule = colony.Rules.Tools[kind];
            var result = colony.CanCraft(kind);
            var problem = Texts.Describe(result);
            var owned = colony.Tools.Where(t => t.Kind == kind).ToList();

            // A ferramenta do barco já chega gasta, por isso a conta é sobre uma nova.
            var state = owned.Count == 0
                ? "O grupo não tem"
                : $"Tem {owned.Count}, resta {string.Join(" e ", owned.Select(t => $"{Math.Max(1, 100 * t.UsesLeft / rule.Uses)}%{Holder(colony, t)}"))}";
            if (rule.IsClothing)
            {
                state = $"Vestidos: {owned.Count} de {colony.People.Count(p => p.IsAlive)}";
                state += owned.Count(colony.NeedsMending) is > 0 and var worn ? $". {(worn == 1 ? "1 pede" : $"{worn} pedem")} remendo" : "";
            }

            card.Visible = !NeedsHunting(kind) || colony.IsHuntingKnown;
            card.Tag = owned.Count > 0 ? $"{owned.Count}" : "";
            card.TooltipText = $"{Texts.Use(kind)}\n{state}" + (problem is null ? "" : $"\n{problem}");
            card.ShowCost([.. new[]
            {
                ("wood", rule.WoodCost, colony.Stock[ResourceKind.Wood] < rule.WoodCost), ("stone", rule.StoneCost, colony.Stock[ResourceKind.Stone] < rule.StoneCost),
                ("hide", rule.HideCost, colony.Stock[ResourceKind.Hide] < rule.HideCost),
            }.Where(c => c.Item2 > 0)]);
            card.SetReady(problem is null);
            var why = Texts.ShortProblem(result);
            note.Text = why != "" || rule.IsClothing ? why : Holders(colony, owned);

            // A roupa só se gasta na vila grande; antes disso não há o que mostrar.
            wear.Show(rule.IsClothing && !colony.AreClothesWearing ? [] : [.. owned.Select(t => Math.Clamp((float)t.UsesLeft / rule.Uses, 0.05f, 1f))]);
        }
    }

    /// <summary>Com quem a ferramenta está; vazio se ela está livre, no suporte.</summary>
    private static string Holder(Colony colony, Tool tool) => HolderName(colony, tool) is { } name ? $" ({name})" : "";

    private static string? HolderName(Colony colony, Tool tool) =>
        !tool.IsOnRack && colony.People.FirstOrDefault(p => p.Id == tool.HolderId) is { } holder ? holder.IsFounder ? "você" : holder.Name : null;

    /// <summary>Com quem estão, no espaço de um cartão: dois nomes e quantos mais.</summary>
    private static string Holders(Colony colony, IReadOnlyList<Tool> owned)
    {
        var names = owned.Select(t => HolderName(colony, t)).OfType<string>().ToList();
        return names.Count == 0 ? "" : $"com {string.Join(names.Count == 2 ? " e " : ", ", names.Take(2))}{(names.Count > 2 ? $" +{names.Count - 2}" : "")}";
    }

    /// <summary>Cartões que só aparecem quando o grupo aprende a caçar.</summary>
    private static bool NeedsHunting(ToolKind kind) => kind is ToolKind.Knife or ToolKind.Spear or ToolKind.Coat;

    /// <summary>Faz pulsar o cartão que o passo atual pede.</summary>
    public void Highlight(ToolKind? next, Color glow)
    {
        foreach (var (kind, (card, _, _)) in _cards)
        {
            card.Modulate = kind == next ? glow : Colors.White;
        }
    }
}

/// <summary>Uma barra curta por ferramenta: cheia quando nova, e com outra cor quando está no fim.</summary>
internal sealed partial class WearBars : Control
{
    private const float Low = 0.25f;
    private const int Most = 6;
    private float[] _left = [];

    public WearBars() => MouseFilter = MouseFilterEnum.Ignore;

    public void Show(float[] left)
    {
        if (!left.SequenceEqual(_left))
        {
            _left = left;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        // As mais gastas primeiro: são as que pedem outra.
        var shown = _left.Order().Take(Most).ToList();
        var width = Math.Min(24f, (Size.X - 16) / Most);
        var start = (Size.X - (width * shown.Count)) / 2;
        for (var i = 0; i < shown.Count; i++)
        {
            var bar = new Rect2(start + (i * width) + 1, 0, width - 3, Size.Y);
            DrawRect(bar, new Color(1, 1, 1, 0.16f));
            DrawRect(bar with { Size = new Vector2(bar.Size.X * shown[i], bar.Size.Y) }, shown[i] < Low ? Signals.Low : Signals.Good);
        }
    }
}
