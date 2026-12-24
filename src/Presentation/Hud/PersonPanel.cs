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

    /// <summary>Leva o peso das causas da visita à escala das do humor.</summary>
    private const int VisitWeight = 1000;

    private static readonly Color Worse = new("c0664d");
    private static readonly Color Better = new("8a9a6a");

    private readonly TextureRect _face = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(34, 34),
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
    };
    private readonly Label _title = new();
    private readonly Label _effect = new();
    private readonly VBoxContainer _causes = new();
    private readonly VBoxContainer _causesColumn;
    private readonly VBoxContainer _bonds = new();
    private readonly Label _skills = new();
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
        names.AddChild(Small(_effect));
        header.AddChild(names);
        var close = GameHud.CreateButton("Fechar");
        close.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        close.Pressed += () => Closed?.Invoke();
        header.AddChild(close);
        AddChild(header);
        AddChild(new HSeparator());
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 22);
        _causesColumn = Column("O que pesa no humor", _causes, 300);
        columns.AddChild(_causesColumn);
        columns.AddChild(Column("Relações", _bonds, 190));
        columns.AddChild(Column("Aptidões", Small(_skills), 210));
        AddChild(columns);
    }

    public event Action? Closed;

    public void Refresh(Colony colony, Person person)
    {
        _title.Text = $"{person.Name}, {colony.AgeOf(person)} anos";
        _face.Visible = colony.HasMood(person);
        _causesColumn.Visible = !person.IsFounder;
        ((Label)_causesColumn.GetChild(0)).Text = person.IsVisitor ? "O que acha do lugar" : "O que pesa no humor";
        var mood = colony.MoodOf(person);
        _face.Texture = Sprites.Icon(mood);
        _effect.Text = person.IsVisitor ? Texts.VisitorMind(colony, person)
            : person.IsFounder ? "O humor do fundador é o seu. As amizades dele contam."
            : colony.HasMood(person) ? Texts.Describe(mood, colony.Rules.Mood.WorkPercent[mood]) : "";
        _skills.Text = Texts.Skills(colony, person);

        // No humor, peso positivo piora; na visita, atrai. As barras mostram sempre o ruim em vermelho.
        List<(string Text, int Harm)> factors = person.IsVisitor
            ? [.. colony.VisitFactorsOf(person).Select(f => (Texts.Describe(f, colony), -f.Amount * VisitWeight))]
            : colony.HasMood(person)
                ? [.. colony.MoodFactorsOf(person).Where(f => Math.Abs(f.Amount) >= 100).Select(f => (Texts.Describe(f, colony), f.Amount))]
                : [];
        var bonds = colony.BondsOf(person);

        // Só refaz as listas quando algo que se vê mudou.
        var shown = $"{person.Id}:{string.Join(",", factors.Select(f => $"{f.Text}{f.Harm / 100}"))}:{string.Join(",", bonds)}";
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

        Clear(_bonds);
        foreach (var bond in bonds)
        {
            var other = colony.FindPerson(bond.Other(person.Id))!;
            var line = Small(new Label { Text = Texts.Describe(bond.Kind, other.Name) });
            line.AddThemeColorOverride("font_color", bond.Kind == BondKind.Rivals ? Worse : Better);
            _bonds.AddChild(line);
        }

        if (bonds.Count == 0)
        {
            _bonds.AddChild(Small(new Label { Text = "Ainda ninguém próximo.\nA convivência aproxima ou\nafasta as pessoas." }));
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
        var label = Small(new Label { Text = text });
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        var track = new Control { CustomMinimumSize = new Vector2(BarWidth, 6), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        track.AddChild(new ColorRect
        {
            Color = amount > 0 ? Worse : Better,
            Size = new Vector2(Mathf.Clamp(Math.Abs(amount) / 4000f, 0.05f, 1f) * BarWidth, 6),
        });
        row.AddChild(track);
        _causes.AddChild(row);
    }

    private static VBoxContainer Column(string title, Control content, float width)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 118) };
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
