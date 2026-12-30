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

    private readonly Button _male;
    private readonly Button _female;

    private int _look = 0;
    private Address _address = Address.Masculine;

    public FounderPicker()
    {
        AddThemeConstantOverride("separation", 10);
        AddChild(_name);
        _name.TextSubmitted += _ => Embark();
        _name.GuiInput += OnNameGuiInput;

        var gender = new HBoxContainer { Alignment = AlignmentMode.Center };
        var group = new ButtonGroup();
        _male = GameHud.CreateButton("Masculino", toggle: true);
        _male.Name = "FounderMale";
        _male.FocusMode = FocusModeEnum.All;
        _male.ButtonGroup = group;
        _male.SetPressedNoSignal(true);
        _male.Pressed += () => { _look = 0; _address = Address.Masculine; };
        _female = GameHud.CreateButton("Feminino", toggle: true);
        _female.Name = "FounderFemale";
        _female.FocusMode = FocusModeEnum.All;
        _female.ButtonGroup = group;
        _female.Pressed += () => { _look = 5; _address = Address.Feminine; };
        gender.AddChild(_male);
        gender.AddChild(_female);
        AddChild(gender);
    }

    public event Action<FounderChoice>? Chosen;

    public void FocusName() => _name.GrabFocus();

    /// <summary>
    /// Quem só tem teclado desce na ordem de leitura: nome, Masculino, Feminino, Embarcar.
    /// O LineEdit usa setas para mover o cursor, então a seta para baixo é encaminhada ao primeiro gênero.
    /// </summary>
    private void OnNameGuiInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Down)
        {
            _male.GrabFocus();
            _name.AcceptEvent();
        }
    }

    public void WireFocus(Button embark)
    {
        _name.FocusNeighborBottom = _name.GetPathTo(_male);
        _male.FocusNeighborTop = _male.GetPathTo(_name);
        _male.FocusNeighborRight = _male.GetPathTo(_female);
        _male.FocusNeighborBottom = _male.GetPathTo(_female);
        _female.FocusNeighborTop = _female.GetPathTo(_male);
        _female.FocusNeighborLeft = _female.GetPathTo(_male);
        _female.FocusNeighborBottom = _female.GetPathTo(embark);
        embark.FocusNeighborTop = embark.GetPathTo(_female);
    }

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
