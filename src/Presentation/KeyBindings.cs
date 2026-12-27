using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>As teclas de cada ação, que o jogador pode trocar. Os botões do mouse e as teclas Esc e Enter não mudam.</summary>
public sealed class KeyBindings
{
    private const string Section = "teclas";

    /// <summary>Esc fecha e volta, e Enter confirma, em qualquer página: sem elas não haveria como desfazer uma troca.</summary>
    private static readonly Key[] Reserved = [Key.Escape, Key.Enter, Key.KpEnter];

    private readonly Preferences _preferences;

    public KeyBindings(Preferences preferences)
    {
        _preferences = preferences;
        foreach (var (action, _) in Actions)
        {
            Assign(action, preferences.Read(Section, action, 0).AsInt64() is var key && key != 0 ? (Key)key : null);
        }
    }

    /// <summary>O que se pode trocar, na ordem em que aparece na página Controles.</summary>
    public static (string Action, string Name)[] Actions { get; } =
    [
        ("camera_up", "Câmera para cima"),
        ("camera_down", "Câmera para baixo"),
        ("camera_left", "Câmera à esquerda"),
        ("camera_right", "Câmera à direita"),
        ("camera_home", "Voltar ao fundador"),
        ("camera_camp", "Ver o acampamento"),
        ("camera_zoom_in", "Aproximar"),
        ("camera_zoom_out", "Afastar"),
        ("camera_turn_left", "Girar para um lado (3D)"),
        ("camera_turn_right", "Girar para o outro (3D)"),
        ("time_pause", "Pausar"),
        ("time_normal", "Velocidade normal"),
        ("time_fast", "Velocidade rápida"),
        ("time_fastest", "Muito rápida"),
        ("columns_toggle", "Recolher as colunas"),
        ("sound_mute", "Silenciar"),
        ("game_save", "Salvar"),
        ("game_load", "Carregar"),
        ("display_fullscreen", "Tela cheia"),
    ];

    /// <summary>Se o jogador trocou alguma tecla.</summary>
    public bool IsChanged => Actions.Any(a => _preferences.Read(Section, a.Action, 0).AsInt64() != 0);

    /// <summary>Dá uma tecla a uma ação, no lugar das que ela tinha; devolve o motivo quando não pode.</summary>
    public string? Change(string action, Key key)
    {
        if (Reserved.Contains(key))
        {
            return $"{NameOf(key)} não pode ser trocada. Escolha outra tecla.";
        }

        if (Actions.FirstOrDefault(a => a.Action != action && KeysOf(a.Action).Contains(key)) is { Action: not null } other)
        {
            return $"{NameOf(key)} já serve para: {other.Name}. Escolha outra tecla.";
        }

        Assign(action, key);
        _preferences.Write(Section, (action, (long)key));
        return null;
    }

    /// <summary>Volta às teclas do jogo.</summary>
    public void Reset()
    {
        foreach (var (action, _) in Actions)
        {
            Assign(action, null);
        }

        _preferences.Write(Section, [.. Actions.Select(a => (a.Action, (Variant)0))]);
    }

    /// <summary>As teclas de uma ação, por extenso, como "Espaço" ou "W ou Seta para cima".</summary>
    public static string NameOf(string action) => string.Join(" ou ", KeysOf(action).Select(NameOf));

    /// <summary>Só a primeira tecla de uma ação, para caber no desenho de uma tecla.</summary>
    public static string FirstNameOf(string action) => KeysOf(action).Select(NameOf).First();

    /// <summary>As quatro teclas que movem a câmera, no menor texto que as diz.</summary>
    public static string NameOfMoves()
    {
        Key[][] keys = [.. new[] { "camera_up", "camera_left", "camera_down", "camera_right" }.Select(a => KeysOf(a).ToArray())];
        var first = keys.Select(k => NameOf(k[0])).ToList();
        var main = first.All(n => n.Length == 1) ? string.Concat(first) : string.Join(", ", first);
        return keys.All(k => k.Length > 1) ? $"{main} ou setas" : main;
    }

    private static IEnumerable<Key> KeysOf(string action) => InputMap.ActionGetEvents(action).OfType<InputEventKey>().Select(e => e.PhysicalKeycode);

    /// <summary>Troca só as teclas; a roda e os botões do mouse continuam. Sem tecla, valem as do projeto.</summary>
    private static void Assign(string action, Key? key)
    {
        foreach (var old in InputMap.ActionGetEvents(action).OfType<InputEventKey>())
        {
            InputMap.ActionEraseEvent(action, old);
        }

        var standard = ProjectSettings.GetSetting($"input/{action}").AsGodotDictionary()["events"].AsGodotArray<InputEvent>();
        IEnumerable<InputEvent> keys = key is { } chosen ? [new InputEventKey { PhysicalKeycode = chosen, Device = -1 }] : standard.OfType<InputEventKey>();
        foreach (var next in keys)
        {
            InputMap.ActionAddEvent(action, next);
        }
    }

    /// <summary>O nome da tecla no teclado do jogador, que pode ter outra letra no mesmo lugar.</summary>
    private static string NameOf(Key physical) => physical switch
    {
        Key.Space => "Espaço",
        Key.Up => "Seta para cima",
        Key.Down => "Seta para baixo",
        Key.Left => "Seta esquerda",
        Key.Right => "Seta direita",
        Key.KpAdd => "+ numérico",
        Key.KpSubtract => "- numérico",
        Key.Shift => "Shift",
        Key.Backspace => "Apagar",
        Key.Pageup => "Page Up",
        Key.Pagedown => "Page Down",
        Key.Escape => "Esc",
        Key.Enter or Key.KpEnter => "Enter",
        >= Key.Kp0 and <= Key.Kp9 => $"{physical - Key.Kp0} numérico",
        _ => Printed(physical),
    };

    private static string Printed(Key physical)
    {
        // Sem janela não há teclado de quem perguntar.
        if (DisplayServer.GetName() == "headless")
        {
            return OS.GetKeycodeString(physical);
        }

        var printed = DisplayServer.KeyboardGetLabelFromPhysical(physical);
        var text = printed is > Key.Space and < Key.Special ? char.ConvertFromUtf32((int)printed).ToUpperInvariant() : OS.GetKeycodeString(physical);
        return text.Length == 0 ? OS.GetKeycodeString(physical) : text;
    }
}
