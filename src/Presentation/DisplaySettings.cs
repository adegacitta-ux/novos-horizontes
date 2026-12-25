using System;
using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>Tela cheia e tamanho do texto e dos painéis.</summary>
public sealed class DisplaySettings
{
    private const string Section = "tela";

    /// <summary>Quem nunca escolheu vê o mundo no 3D médio.</summary>
    private const int DefaultWorld = 2;

    private readonly Preferences _preferences;
    private readonly Window _window;

    public DisplaySettings(Preferences preferences, Window window)
    {
        _preferences = preferences;
        _window = window;
        TextSize = Math.Clamp(preferences.Read(Section, "texto", 0).AsInt32(), 0, Scales.Length - 1);
        World = Math.Clamp(preferences.Read(Section, "mundo", DefaultWorld).AsInt32(), 0, WorldNames.Length - 1);
        if (preferences.Read(Section, "cheia", false).AsBool())
        {
            IsFullscreen = true;
        }
    }

    /// <summary>Quanto os painéis crescem em cada tamanho de texto.</summary>
    public static float[] Scales { get; } = [1f, 1.15f, 1.3f];

    /// <summary>Posição em <see cref="Scales"/>.</summary>
    public int TextSize { get; private set; }

    /// <summary>Jeitos de ver o mundo: o 3D em três qualidades e o 2D, para computadores mais simples.</summary>
    public static string[] WorldNames { get; } = ["2D", "3D leve", "3D médio", "3D máximo"];

    /// <summary>Posição em <see cref="WorldNames"/>.</summary>
    public int World { get; private set; }

    public float Scale => Scales[TextSize];

    public bool IsFullscreen
    {
        get => _window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        private set => _window.Mode = value ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
    }

    public void SetFullscreen(bool isFullscreen)
    {
        IsFullscreen = isFullscreen;
        _preferences.Write(Section, ("cheia", isFullscreen));
    }

    public void SetWorld(int world)
    {
        World = world;
        _preferences.Write(Section, ("mundo", world));
    }

    /// <summary>Vale só até o jogo fechar; usado pelos testes.</summary>
    public void TryWorld(int world) => World = world;

    public void SetTextSize(int size)
    {
        TextSize = size;
        _preferences.Write(Section, ("texto", size));
    }
}
