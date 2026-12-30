using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Escolha simples de gênero e nome para quem funda o lugar.</summary>
/// <param name="Name">Nome escolhido pelo jogador.</param>
/// <param name="Look">Folha de desenho compatível com o gênero escolhido.</param>
/// <param name="Address">Forma de tratamento usada na narrativa.</param>
public sealed record FounderChoice(string Name, int Look, Address Address);

/// <summary>Escolhe apenas gênero e nome; aparência detalhada e pronomes ficam fora da abertura.</summary>
public sealed partial class FounderPicker : VBoxContainer
{
    private readonly LineEdit _name = new()
    {
        Name = "FounderName",
        MaxLength = 20,
        PlaceholderText = "Nome do protagonista",
        Alignment = HorizontalAlignment.Center,
        CustomMinimumSize = new Vector2(300, 36),
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
    };

    private int _look = 0;
    private Address _address = Address.Masculine;

    public FounderPicker()
    {
        AddThemeConstantOverride("separation", 10);
        AddChild(_name);
        _name.TextSubmitted += _ => Embark();

        var gender = new HBoxContainer { Alignment = AlignmentMode.Center };
        var group = new ButtonGroup();
        var male = GameHud.CreateButton("Masculino", toggle: true);
        male.Name = "FounderMale";
        male.ButtonGroup = group;
        male.SetPressedNoSignal(true);
        male.Pressed += () => { _look = 0; _address = Address.Masculine; };
        var female = GameHud.CreateButton("Feminino", toggle: true);
        female.Name = "FounderFemale";
        female.ButtonGroup = group;
        female.Pressed += () => { _look = 5; _address = Address.Feminine; };
        gender.AddChild(male);
        gender.AddChild(female);
        AddChild(gender);
    }

    public event Action<FounderChoice>? Chosen;

    public void FocusName() => _name.GrabFocus();

    public void Embark()
    {
        var name = _name.Text.Trim();
        if (name.Length == 0)
        {
            _name.PlaceholderText = "Digite o nome do protagonista";
            _name.GrabFocus();
            return;
        }

        Chosen?.Invoke(new FounderChoice(name, _look, _address));
    }
}
