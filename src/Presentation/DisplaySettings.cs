using System;
using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>Tela cheia e tamanho do texto e dos painéis.</summary>
public sealed class DisplaySettings
{
    private const string Section = "tela";

    /// <summary>Abaixo disto o texto ficaria pequeno demais para ler.</summary>
    private static readonly Vector2I SmallestWindow = new(960, 540);

    private readonly Preferences _preferences;
    private readonly Window _window;

    public DisplaySettings(Preferences preferences, Window window)
    {
        _preferences = preferences;
        _window = window;
        _window.MinSize = SmallestWindow;
        TextSize = Math.Clamp(preferences.Read(Section, "texto", 0).AsInt32(), 0, Scales.Length - 1);
        World = Math.Clamp(preferences.Read(Section, "mundo", 0).AsInt32(), 0, WorldNames.Length - 1);
        HasEdgePan = preferences.Read(Section, "borda", true).AsBool();
        SetMotion(preferences.Read(Section, "menos_movimento", false).AsBool());
        PausesUnfocused = preferences.Read(Section, "pausa_fora", true).AsBool();
        if (preferences.Read(Section, "cheia", false).AsBool())
        {
            IsFullscreen = true;
        }
    }

    /// <summary>Quanto os painéis crescem em cada tamanho de texto.</summary>
    public static float[] Scales { get; } = [1f, 1.15f, 1.3f, 1.5f];

    /// <summary>Posição em <see cref="Scales"/>.</summary>
    public int TextSize { get; private set; }

    /// <summary>Jeitos de ver o mundo: o 2D e, durante a passagem, o 3D em três qualidades.</summary>
    public static string[] WorldNames { get; } = ["2D", "3D leve", "3D médio", "3D máximo"];

    /// <summary>Posição em <see cref="WorldNames"/>.</summary>
    public int World { get; private set; }

    /// <summary>Se a câmera anda quando o mouse encosta na borda da tela.</summary>
    public bool HasEdgePan { get; private set; }

    /// <summary>Se o tempo para quando o jogador passa a outra janela.</summary>
    public bool PausesUnfocused { get; private set; }

    /// <summary>Se painéis, avisos e câmera vão direto ao lugar, sem deslizar nem piscar.</summary>
    public bool HasLessMotion { get; private set; }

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

    public void SetEdgePan(bool hasEdgePan)
    {
        HasEdgePan = hasEdgePan;
        _preferences.Write(Section, ("borda", hasEdgePan));
    }

    public void SetLessMotion(bool hasLessMotion)
    {
        SetMotion(hasLessMotion);
        _preferences.Write(Section, ("menos_movimento", hasLessMotion));
    }

    private void SetMotion(bool isReduced) => HasLessMotion = Motion.IsReduced = isReduced;

    public void SetPausesUnfocused(bool pausesUnfocused)
    {
        PausesUnfocused = pausesUnfocused;
        _preferences.Write(Section, ("pausa_fora", pausesUnfocused));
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
