using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A história do assentamento, do mais novo ao mais antigo, e as metas longas.</summary>
public partial class ChroniclePanel : VBoxContainer
{
    private static readonly Color Gold = new("d9bd78");
    private static readonly Color Done = new("9fb27a");

    private readonly VBoxContainer _entries = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _goals = new();
    private readonly Label _goalsTitle = new();
    private readonly Button _onlyFollowed = GameHud.CreateButton("Só quem acompanho", toggle: true);
    private string _shown = "";

    public ChroniclePanel()
    {
        Name = "Chronicle";
        var header = new HBoxContainer();
        header.AddChild(new Label { Text = "Crônica", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        GameHud.SetIcon(_onlyFollowed, Sprites.Icon("follow"), 15);
        header.AddChild(_onlyFollowed);
        AddChild(header);
        AddChild(new HSeparator());
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 22);
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(470, 230),
        };
        scroll.AddChild(_entries);
        columns.AddChild(scroll);
        var side = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0) };
        _goalsTitle.AddThemeColorOverride("font_color", Gold);
        side.AddChild(_goalsTitle);
        side.AddChild(_goals);
        columns.AddChild(side);
        AddChild(columns);
    }

    public void Refresh(Colony colony)
    {
        var entries = colony.Chronicle
            .Where(e => !_onlyFollowed.ButtonPressed || colony.Followed.Any(e.Involves))
            .Reverse()
            .ToList();

        // Só refaz as listas quando há algo novo para mostrar.
        var shown = $"{colony.Chronicle.Count}:{entries.Count}:{string.Join(",", colony.Followed)}:{_onlyFollowed.ButtonPressed}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        Clear(_entries);
        int? day = null;
        foreach (var entry in entries)
        {
            var entryDay = new GameTime(entry.Minute).Day;
            if (entryDay != day)
            {
                day = entryDay;
                _entries.AddChild(Line($"Dia {entryDay}, {Texts.Name(colony.Rules.SeasonOf(entryDay)).ToLowerInvariant()}", Gold));
            }

            _entries.AddChild(Line(Texts.Describe(entry, colony), colony.Followed.Any(entry.Involves) ? new Color("ecd9a4") : Colors.White));
        }

        if (entries.Count == 0)
        {
            _entries.AddChild(Line(
                colony.Followed.Count == 0
                    ? "Você ainda não acompanha ninguém. Clique no rosto de um morador e em Acompanhar."
                    : "Nada marcante ainda com quem você acompanha.",
                Colors.White));
        }

        Clear(_goals);
        var goals = Enum.GetValues<MilestoneKind>();
        _goalsTitle.Text = $"Criar raízes: {goals.Count(colony.HasReached)} de {goals.Length}";
        foreach (var goal in goals)
        {
            var isDone = colony.HasReached(goal);
            var name = Texts.Name(goal);
            _goals.AddChild(Line($"{(isDone ? "Feito: " : "")}{(isDone ? name : char.ToUpperInvariant(name[0]) + name[1..])}", isDone ? Done : new Color("c9c2b0")));
        }
    }

    /// <summary>Volta a mostrar tudo ao trocar de partida.</summary>
    public void Reset()
    {
        _onlyFollowed.ButtonPressed = false;
        _shown = "";
    }

    private static Label Line(string text, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", color);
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
