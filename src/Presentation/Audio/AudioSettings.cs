using Godot;

namespace NovosHorizontes.Presentation.Audio;

/// <summary>Volumes escolhidos pelo jogador, guardados fora da partida salva.</summary>
public sealed class AudioSettings
{
    public const string MusicBus = "Musica";
    public const string EffectsBus = "Efeitos";

    private const string Section = "som";

    private readonly Preferences _preferences;

    public AudioSettings(Preferences preferences)
    {
        _preferences = preferences;
        Music = ReadVolume("musica", 0.6f);
        Effects = ReadVolume("efeitos", 0.8f);
        IsMuted = preferences.Read(Section, "mudo", false).AsBool();
        AddBus(MusicBus);
        AddBus(EffectsBus);
        Apply();
    }

    /// <summary>Volume da música, de 0 a 1.</summary>
    public float Music { get; private set; }

    /// <summary>Volume do ambiente e das ações, de 0 a 1.</summary>
    public float Effects { get; private set; }

    public bool IsMuted { get; private set; }

    public void Change(float music, float effects, bool isMuted)
    {
        (Music, Effects, IsMuted) = (Mathf.Clamp(music, 0f, 1f), Mathf.Clamp(effects, 0f, 1f), isMuted);
        Apply();
        _preferences.Write(Section, ("musica", Music), ("efeitos", Effects), ("mudo", IsMuted));
    }

    private float ReadVolume(string key, float standard) => Mathf.Clamp(_preferences.Read(Section, key, standard).AsSingle(), 0f, 1f);

    private void Apply()
    {
        SetVolume(MusicBus, Music);
        SetVolume(EffectsBus, Effects);
        AudioServer.SetBusMute(0, IsMuted);
    }

    private static void SetVolume(string bus, float volume) =>
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(bus), Mathf.LinearToDb(Mathf.Max(volume, 0.0001f)));

    private static void AddBus(string name)
    {
        if (AudioServer.GetBusIndex(name) >= 0)
        {
            return;
        }

        AudioServer.AddBus();
        AudioServer.SetBusName(AudioServer.BusCount - 1, name);
    }
}
