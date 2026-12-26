using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Um cartão por ferramenta: desenho, custo, quantas o grupo tem e o botão para fabricar.</summary>
public partial class ToolPanel : VBoxContainer
{
    private readonly Label _status = new();
    private readonly Dictionary<ToolKind, Button> _cards = [];

    public ToolPanel()
    {
        _status.AddThemeFontSizeOverride("font_size", 14);
        AddChild(_status);
        var grid = new GridContainer { Columns = 3 };
        foreach (var kind in Enum.GetValues<ToolKind>())
        {
            var card = GameHud.CreateButton("");
            card.Alignment = HorizontalAlignment.Left;
            card.CustomMinimumSize = new Vector2(204, 0);
            card.AddThemeFontSizeOverride("font_size", 13);
            card.TooltipText = Texts.Use(kind);
            GameHud.SetIcon(card, Sprites.Icon(kind), 34);
            card.Pressed += () => CraftChosen?.Invoke(kind);
            _cards[kind] = card;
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
            ? "Clique em uma ferramenta para fabricar"
            : "Fabricando: " + string.Join(", ", colony.CraftJobs.Select(
                j => $"{Texts.Name(j.Kind).ToLowerInvariant()} {100 * j.WorkDone / colony.Rules.Tools[j.Kind].WorkMinutes}%"));
        foreach (var (kind, card) in _cards)
        {
            var rule = colony.Rules.Tools[kind];
            var problem = Texts.Describe(colony.CanCraft(kind));
            var owned = colony.Tools.Where(t => t.Kind == kind).ToList();

            // A ferramenta do barco já chega gasta, por isso a conta é sobre uma nova.
            var state = owned.Count == 0
                ? "O grupo não tem"
                : $"Tem {owned.Count}, resta {string.Join(" e ", owned.Select(t => $"{Math.Max(1, 100 * t.UsesLeft / rule.Uses)}%{Holder(colony, t)}"))}";
            if (rule.IsClothing)
            {
                state = $"Vestidos: {owned.Count} de {colony.People.Count(p => p.IsAlive)}";
            }

            card.Visible = !NeedsHunting(kind) || colony.IsHuntingKnown;
            card.Text = $"{Texts.Name(kind)}\n{Texts.Cost(rule.WoodCost, rule.StoneCost, rule.HideCost)}\n{state}" +
                (problem is null ? "" : $"\n{problem}");
            card.Disabled = problem is not null;
        }
    }

    /// <summary>Com quem a ferramenta está; vazio se ela está livre, no suporte.</summary>
    private static string Holder(Colony colony, Tool tool) =>
        !tool.IsOnRack && colony.People.FirstOrDefault(p => p.Id == tool.HolderId) is { } holder
            ? $" ({(holder.IsFounder ? "você" : holder.Name)})" : "";

    /// <summary>Cartões que só aparecem quando o grupo aprende a caçar.</summary>
    private static bool NeedsHunting(ToolKind kind) => kind is ToolKind.Knife or ToolKind.Spear or ToolKind.Coat;

    /// <summary>Faz pulsar o cartão que o passo atual pede.</summary>
    public void Highlight(ToolKind? next, Color glow)
    {
        foreach (var (kind, card) in _cards)
        {
            card.Modulate = kind == next ? glow : Colors.White;
        }
    }
}
