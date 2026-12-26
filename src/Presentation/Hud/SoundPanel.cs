using System;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Volumes da música e dos sons, e o botão de silenciar.</summary>
public partial class SoundPanel : VBoxContainer
{
    private readonly HSlider _music;
    private readonly HSlider _effects;
    private readonly Button _mute = GameHud.CreateButton("", toggle: true);

    /// <param name="prefix">Distingue os controles quando há mais de um painel.</param>
    public SoundPanel(string prefix = "")
    {
        _music = CreateSlider(prefix + "MusicVolume");
        _effects = CreateSlider(prefix + "EffectsVolume");
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddChild(new Label { Text = "Música" });
        grid.AddChild(_music);
        grid.AddChild(new Label { Text = "Sons" });
        grid.AddChild(_effects);
        AddChild(grid);
        AddChild(_mute);
        _music.ValueChanged += _ => Notify();
        _effects.ValueChanged += _ => Notify();
        _mute.Toggled += _ => Notify();
        VisibilityChanged += () => _mute.Text = $"Silenciar tudo ({KeyBindings.NameOf("sound_mute")})";
    }

    /// <summary>Volume da música, volume dos sons e se está tudo silenciado.</summary>
    public event Action<float, float, bool>? Changed;

    public void Show(float music, float effects, bool isMuted)
    {
        _music.SetValueNoSignal(music);
        _effects.SetValueNoSignal(effects);
        _mute.SetPressedNoSignal(isMuted);
    }

    private void Notify() => Changed?.Invoke((float)_music.Value, (float)_effects.Value, _mute.ButtonPressed);

    private static HSlider CreateSlider(string name) => new()
    {
        Name = name,
        MaxValue = 1,
        Step = 0.05,
        CustomMinimumSize = new Vector2(150, 24),
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        FocusMode = FocusModeEnum.None,
    };
}
