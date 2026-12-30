using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Quem funda o lugar, como o jogador quis. Muda a aparência e o texto, nunca as regras.</summary>
/// <param name="Name">Vazio para o nome do cenário.</param>
/// <param name="Look">Folha de desenho da pessoa.</param>
public sealed record FounderChoice(string Name, int Look, Address Address);

/// <summary>Nome, aparência e pronome de quem funda o lugar, na tela de nova partida.</summary>
public sealed partial class FounderPicker : VBoxContainer
{
    /// <summary>Altura da figura no menu; o desenho é maior do que isto e só diminui.</summary>
    private const float FigureHeight = 118;

    /// <summary>Aparências de adulto que nenhum dos três companheiros de barco usa: três homens e três mulheres.</summary>
    private static readonly int[] Looks = [0, 6, 8, 5, 9, 11];

    /// <summary>Nas folhas de desenho, índice ímpar é corpo de mulher.</summary>
    private static bool IsWoman(int look) => look % 2 == 1;

    private static readonly (Address Address, string Text)[] Addresses =
        [(Address.Masculine, "O fundador"), (Address.Feminine, "A fundadora"), (Address.ByName, "Só pelo nome")];

    private readonly Dictionary<int, Button> _looks = [];
    private readonly Label _appearanceNote = new() { Text = "A aparência não altera os atributos.", HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Dictionary<Address, Button> _addresses = [];
    private readonly LineEdit _name = new()
    {
        Name = "FounderName",
        MaxLength = 14,
        Alignment = HorizontalAlignment.Center,
        CustomMinimumSize = new Vector2(300, 32),
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
    };

    private int _look;
    private Address _address;

    /// <summary>Se o jogador já disse como quer ser tratado; antes disso, o pronome acompanha a aparência.</summary>
    private bool _isAddressChosen;

    public FounderPicker()
    {
        AddThemeConstantOverride("separation", 8);
        AddChild(_name);
        _name.TextSubmitted += _ => Embark();

        var figures = new HBoxContainer { Alignment = AlignmentMode.Center };
        var group = new ButtonGroup();
        foreach (var look in Looks)
        {
            var button = CreateFigure(look);
            button.ButtonGroup = group;
            button.Pressed += () => ChooseLook(look);
            _looks[look] = button;
            figures.AddChild(button);
        }

        AddChild(figures);
        _appearanceNote.AddThemeFontSizeOverride("font_size", 12);
        _appearanceNote.AddThemeColorOverride("font_color", MenuStyle.Parchment with { A = 0.78f });
        AddChild(_appearanceNote);
        var question = new Label { Text = "Como o jogo fala de você", HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(1, 1, 1, 0.75f) };
        question.AddThemeFontSizeOverride("font_size", 13);
        AddChild(question);
        var words = new HBoxContainer { Alignment = AlignmentMode.Center };
        var wordGroup = new ButtonGroup();
        foreach (var (address, text) in Addresses)
        {
            var button = GameHud.CreateButton(text, toggle: true);
            button.Name = $"Address_{address}";
            button.ButtonGroup = wordGroup;
            button.Pressed += () =>
            {
                _isAddressChosen = true;
                ChooseAddress(address);
            };
            _addresses[address] = button;
            words.AddChild(button);
        }

        AddChild(words);
        ChooseLook(Looks[0]);
    }

    public event Action<FounderChoice>? Chosen;

    public void FocusName() => _name.GrabFocus();

    /// <summary>Confirma a escolha. Quem quer ser tratado pelo nome precisa ter um.</summary>
    public void Embark()
    {
        var name = _name.Text.Trim();
        if (name.Length == 0 && _address == Address.ByName)
        {
            _name.PlaceholderText = "Escreva um nome";
            _name.GrabFocus();
            return;
        }

        Chosen?.Invoke(new FounderChoice(name, _look, _address));
    }

    private void ChooseLook(int look)
    {
        _look = look;
        foreach (var (other, button) in _looks)
        {
            button.SetPressedNoSignal(other == look);
        }

        if (!_isAddressChosen)
        {
            ChooseAddress(IsWoman(look) ? Address.Feminine : Address.Masculine);
        }
    }

    private void ChooseAddress(Address address)
    {
        _address = address;
        foreach (var (other, button) in _addresses)
        {
            button.SetPressedNoSignal(other == address);
        }

        _name.PlaceholderText = Texts.DefaultName(address);
    }

    private static Button CreateFigure(int look)
    {
        var region = Sprites.PersonFrame("people", "stand", hasCoat: false, isBack: false).Region;
        var button = GameHud.CreateButton("", toggle: true);
        button.Name = $"Look_{look}";
        button.CustomMinimumSize = new Vector2(66, FigureHeight + 16);
        var figure = new TextureRect
        {
            Texture = new AtlasTexture { Atlas = Sprites.Get($"people_{look}").Texture, Region = region },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        button.AddChild(figure);
        figure.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
        return button;
    }
}
