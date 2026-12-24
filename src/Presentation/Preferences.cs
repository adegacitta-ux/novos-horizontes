using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>Escolhas do jogador que valem para todas as partidas, em um só arquivo.</summary>
public sealed class Preferences
{
    private readonly string _path;
    private readonly ConfigFile _file = new();

    public Preferences(string path = "user://preferencias.cfg")
    {
        _path = path;

        // Sem arquivo, valem os padrões de cada escolha.
        _file.Load(path);
    }

    public Variant Read(string section, string key, Variant standard) => _file.GetValue(section, key, standard);

    public void Write(string section, params (string Key, Variant Value)[] values)
    {
        foreach (var (key, value) in values)
        {
            _file.SetValue(section, key, value);
        }

        if (_file.Save(_path) is not Error.Ok and var error)
        {
            GD.PushWarning($"Não foi possível guardar as preferências: {error}");
        }
    }
}
