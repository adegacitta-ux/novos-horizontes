using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Audio;

/// <summary>Quanto se ouve do mar, da chuva e do vento em uma cena da história, de 0 a 1.</summary>
public readonly record struct StoryMood(float Sea, float Rain, float Wind);

/// <summary>
/// Sons do ambiente, das ações e música, a partir do estado da partida. A música entra em momentos marcantes e
/// depois dá lugar ao silêncio. Os arquivos vêm de tools/audio/generate_audio.py.
/// </summary>
public partial class Soundscape : Node
{
    private const int ActionVoices = 12;

    /// <summary>Intervalo mínimo entre dois sons iguais, para muita gente trabalhando não virar ruído.</summary>
    private const double RepeatSeconds = 0.12;

    private const float AmbienceFadePerSecond = 0.5f;
    private const float MusicFadePerSecond = 0.35f;

    /// <summary>Silêncio, em segundos reais, antes de uma manhã ou uma noite comum trazer música de novo.</summary>
    private const double QuietSeconds = 150;

    /// <summary>De quanto em quanto tempo real se confere a mata em volta e quem corre perigo.</summary>
    private const double WatchSeconds = 0.5;

    /// <summary>Quem oscila na beira do perigo não faz o tambor repetir sem parar.</summary>
    private const double DangerRestSeconds = 20;

    /// <summary>Até onde se ouve a mata, em células, e quantas árvores nesse espaço são uma mata cheia.</summary>
    private const int WoodReach = 9;
    private const float FullWood = 45f;

    /// <summary>Abaixo desta parte, a árvore já não abriga pássaros.</summary>
    private const int LeafyWood = 2;

    private static readonly string[] Ambience = ["sea", "rain", "wind", "crickets", "birds"];

    private readonly Dictionary<string, AudioStreamPlayer> _ambience = [];
    private readonly Dictionary<string, float> _levels = [];
    private readonly List<AudioStreamPlayer2D> _voices = [];
    private readonly Dictionary<string, double> _lastPlayed = [];
    private readonly Dictionary<string, AudioStream> _streams = [];
    private readonly AudioStreamPlayer2D _fire = new() { Name = "Fire", Bus = AudioSettings.EffectsBus, MaxDistance = 700 };
    private readonly AudioStreamPlayer _notice = new() { Name = "Notice", Bus = AudioSettings.EffectsBus };
    private readonly AudioStreamPlayer _click = new() { Name = "Click", Bus = AudioSettings.EffectsBus };
    private readonly AudioStreamPlayer _select = new() { Name = "Select", Bus = AudioSettings.EffectsBus, VolumeDb = -12, PitchScale = 0.7f };
    private readonly AudioStreamPlayer _music = new() { Name = "Music", Bus = AudioSettings.MusicBus };
    private readonly AudioStreamPlayer2D _call = new() { Name = "Call", Bus = AudioSettings.EffectsBus, MaxDistance = 100000, Attenuation = 0.01f };

    /// <summary>Os sons da história não têm lugar no mapa.</summary>
    private readonly AudioStreamPlayer[] _story = [.. Enumerable.Range(0, 4).Select(_ => new AudioStreamPlayer { Bus = AudioSettings.EffectsBus, VolumeDb = -4 })];
    private readonly HashSet<Alert> _dangers = [];
    private Vector2 _listener;
    private double _nextWatch;
    private double _nextDanger;
    private float _birds;
    private NoticeFamily _noticeFamily;
    private List<Vector2> _sea = [];
    private Colony? _colony;
    private GameEvent? _lastEvent;
    private string? _nextMusic;
    private float _musicLevel = 1f;
    private double _clock;
    private double _silentSince;
    private bool _wasNight;
    private bool _wasFireLit;
    private bool _wasAsking;

    private string SeasonMusic => _colony!.Season == Season.Winter ? "winter" : "day";

    public override void _Ready()
    {
        foreach (var name in Ambience)
        {
            var player = new AudioStreamPlayer { Name = name, Bus = AudioSettings.EffectsBus, Stream = Loop(name), VolumeDb = -80 };
            AddChild(player);
            _ambience[name] = player;
            _levels[name] = 0f;
        }

        for (var i = 0; i < ActionVoices; i++)
        {
            var voice = new AudioStreamPlayer2D { Bus = AudioSettings.EffectsBus, MaxDistance = 900 };
            AddChild(voice);
            _voices.Add(voice);
        }

        _fire.Stream = Loop("fire");
        AddChild(_fire);
        AddChild(_notice);
        AddChild(_call);
        _click.Stream = Stream("click");
        AddChild(_click);
        _select.Stream = _click.Stream;
        AddChild(_select);
        AddChild(_music);
        Array.ForEach(_story, v => AddChild(v));
        _music.Finished += () => _silentSince = _clock;
    }

    /// <summary>Prepara outra partida; a chegada de barco começa com música.</summary>
    public void Show(Colony colony, Func<GridPosition, Vector2> toWorld)
    {
        _colony = colony;
        _toWorld = toWorld;
        _lastEvent = colony.Events.LastOrDefault();
        (_wasNight, _wasFireLit, _wasAsking) = (colony.IsNight, colony.IsFireLit, colony.PendingDilemma is not null);
        _sea = [.. colony.Map.Positions()
            .Where(p => colony.Map.GetTerrain(p) == TerrainType.Water && colony.NodeAt(p)?.Kind != NodeKind.FreshWater)
            .Select(toWorld)];
        _fire.Stop();
        _call.Stop();
        _voices.ForEach(v => v.Stop());
        _notice.Stop();
        (_nextWatch, _nextDanger) = (0, 0);
        LastNotice = "";
        _dangers.Clear();
        _dangers.UnionWith(PeopleInDanger());
        StopMusic();
    }

    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;

    /// <summary>Onde um lugar do mapa fica para quem ouve: com a câmera do 3D girada, a esquerda da tela é outra.</summary>
    public Func<Vector2, Vector2> Hear { get; set; } = place => place;

    /// <summary>Um som de perigo tem lugar, e a tela mostra o mesmo: o que foi e onde.</summary>
    public event Action<string, Vector2>? Pointed;

    /// <summary>O último aviso que soou, para os testes.</summary>
    public string LastNotice { get; private set; } = "";

    /// <summary>Para que lado soou o último chamado: menor que zero à esquerda, maior à direita.</summary>
    public float CallSide => _call.Position.X - _listener.X;

    /// <summary>Quanto a mata em volta canta, de 0 a 1.</summary>
    public float Birdsong => _birds;

    public void PlayArrival()
    {
        Array.ForEach(_story, v => v.Stop());
        PlayMusic("day");
    }

    /// <summary>A história do barco: a música da abertura some, e fica o que cada cena faz ouvir.</summary>
    public void StartStory()
    {
        _fire.Stop();
        StopMusic();
    }

    /// <summary>Um som da história: a madeira que range, o trovão, a pena no papel.</summary>
    public void PlayStory(string name)
    {
        if (name == "music")
        {
            PlayMusic("winter");
        }
        else if (Array.Find(_story, v => !v.Playing) is { } voice)
        {
            voice.Stream = Stream(name);
            voice.PitchScale = (float)GD.RandRange(0.95, 1.05);
            voice.Play();
        }
    }

    /// <summary>O ambiente da cena da história, no lugar do ambiente da ilha.</summary>
    public void RefreshStory(StoryMood mood, double delta)
    {
        _clock += delta;
        Fade("sea", mood.Sea, delta);
        Fade("rain", mood.Rain, delta);
        Fade("wind", mood.Wind, delta);
        Fade("crickets", 0f, delta);
        Fade("birds", 0f, delta);
        AdvanceMusic(delta);
    }

    /// <summary>O casco abre nas pedras.</summary>
    public void PlayCrash() => Notify("break", NoticeFamily.Danger);

    public void PlayTitle() => PlayMusic("title");

    public void PlayClick() => _click.Play();

    /// <summary>O mesmo clique, mais grave e baixo, quando outro item do menu fica escolhido.</summary>
    public void PlaySelect() => _select.Play();

    /// <summary>Som de uma ação no mapa, como um golpe de machado; <paramref name="name"/> tem três variações.</summary>
    public void PlayAt(string name, Vector2 position, float pitch = 1f)
    {
        if (_clock - _lastPlayed.GetValueOrDefault(name, -1) < RepeatSeconds || _voices.FirstOrDefault(v => !v.Playing) is not { } voice)
        {
            return;
        }

        _lastPlayed[name] = _clock;
        voice.Stream = Stream($"{name}_{GD.Randi() % 3}");
        voice.Position = Hear(position);
        voice.PitchScale = pitch * (float)GD.RandRange(0.92, 1.08);
        voice.VolumeDb = -9;
        voice.Play();
    }

    /// <param name="night">De 0, dia claro, a 1, noite fechada.</param>
    /// <param name="rain">Força da chuva ou da neve, de 0 a 1.</param>
    /// <param name="snow">Neve no chão, de 0 a 1.</param>
    /// <param name="listener">Centro da câmera.</param>
    public void Refresh(float night, float rain, float snow, bool isSnowing, Vector2 listener, bool isArriving, double delta)
    {
        if (_colony is null)
        {
            return;
        }

        _clock += delta;
        _listener = listener;
        _fire.Position = Hear(_toWorld(_colony.Camp));
        if (_clock >= _nextWatch)
        {
            _nextWatch = _clock + WatchSeconds;
            _birds = BirdsAround(listener);
            if (!isArriving)
            {
                WatchPeople();
            }
        }

        var shore = _sea.Count == 0 ? 1000f : _sea.Min(p => p.DistanceTo(listener));

        // No frio os grilos se calam, mesmo sem neve.
        var warmth = Mathf.Clamp((_colony.Temperature - 80) / 60f, 0f, 1f);
        Fade("sea", 0.12f + (0.5f * (1f - Mathf.Clamp(shore / 600f, 0f, 1f))), delta);
        Fade("rain", isSnowing ? 0f : 0.7f * rain, delta);
        Fade("wind", (_colony.IsColdestNight ? 0.5f : 0f) + (0.45f * snow) + (rain * (isSnowing ? 0.35f : 0.15f)), delta);
        Fade("crickets", night * warmth * (1f - rain) * 0.6f, delta);
        Fade("birds", (1f - night) * (1f - snow) * (1f - rain) * 0.75f * _birds, delta);

        var isFireLit = _colony.IsFireLit && !isArriving;
        if (isFireLit != _fire.Playing)
        {
            _fire.VolumeDb = -8;
            _fire.Playing = isFireLit;
        }

        if (!isArriving)
        {
            FollowEvents();
            FollowTime();
        }

        AdvanceMusic(delta);
    }

    private static float ToDb(float level) => level < 0.001f ? -80f : Mathf.LinearToDb(level);

    private void Fade(string name, float target, double delta)
    {
        var level = _levels[name] = Mathf.MoveToward(_levels[name], target, AmbienceFadePerSecond * (float)delta);
        var player = _ambience[name];
        player.VolumeDb = ToDb(level);

        // O que não se ouve não gasta processamento.
        if (player.Playing != level > 0f)
        {
            player.Playing = level > 0f;
        }
    }

    private void FollowEvents()
    {
        var events = _colony!.Events;
        for (var i = events.Count - 1; i >= 0 && !ReferenceEquals(events[i], _lastEvent); i--)
        {
            React(events[i]);
        }

        _lastEvent = events.LastOrDefault();

        var isAsking = _colony.PendingDilemma is not null || _colony.PendingSuccession is not null || _colony.IsColdNightDue;
        if (isAsking && !_wasAsking)
        {
            // A escolha é feita em silêncio, só com o sino.
            StopMusic();
            if (_colony.PendingDilemma is not null)
            {
                Notify("dilemma", NoticeFamily.Danger);
            }
        }
        else if (!isAsking && _wasAsking && !_colony.IsOver)
        {
            // Decidido, a música volta com o peso da escolha.
            PlayMusic(SeasonMusic);
        }

        _wasAsking = isAsking;
        if (_wasFireLit && !_colony.IsFireLit)
        {
            Notify("fire_out", NoticeFamily.Danger);
        }

        _wasFireLit = _colony.IsFireLit;
    }

    private void React(GameEvent happened)
    {
        var place = happened.PersonId is { } id && _colony!.FindPerson(id) is { } person ? _toWorld(person.Position) : (Vector2?)null;
        switch (happened.Kind)
        {
            case EventKind.PersonDied:
                StopMusic();
                Notify("death", NoticeFamily.Danger);
                return;
            case EventKind.WolvesAnnounced or EventKind.WolvesCame when _colony!.WolfTrail.Count > 0:
                var isComing = happened.Kind == EventKind.WolvesCame;
                var den = _toWorld(_colony.WolfTrail[0]);
                Call("howl", den, isComing ? -4 : -13);
                LastNotice = "howl";
                Pointed?.Invoke(isComing ? "Uivo: os lobos vêm deste lado" : "Uivo ao longe", den);
                return;
            case EventKind.WolfBite or EventKind.HunterHurt when place is { } hurt:
                Growl(hurt, happened.Kind == EventKind.WolfBite ? "Ataque de lobo" : "Caçador ferido");
                break;
            case EventKind.WorkerHurt:
                Notify("crack", NoticeFamily.Danger);
                return;
            case EventKind.WolfStole:
                Growl(_toWorld(_colony!.StoragePosition), "Lobos na comida");
                break;
            case EventKind.WolfTookAnimal:
                var thief = _colony!.Animals.FirstOrDefault(a => a.Kind == AnimalKind.Wolf)?.Position ?? _colony.StoragePosition;
                Growl(_toWorld(thief), "Lobos no cercado");
                break;
            case EventKind.SeasonStarted:
                PlayMusic(SeasonMusic);
                return;
            case EventKind.ToolBroke:
                Notify("break", NoticeFamily.Problem);
                return;
            case EventKind.FireWentOut:
                // O chiado da fogueira que se apaga já avisa.
                return;
        }

        var family = Notices.Of(happened);
        if (family != NoticeFamily.None)
        {
            Notify(Notices.SoundOf(family), family);
        }
    }

    private void Growl(Vector2 place, string label)
    {
        Call("growl", place, -3);
        Pointed?.Invoke(label, place);
    }

    /// <summary>De 0,1, terreno limpo, a 1, mata cheia: o silêncio dos pássaros conta que a mata acabou.</summary>
    private float BirdsAround(Vector2 listener)
    {
        var cell = _toWorld(new GridPosition(1, 0)).DistanceTo(_toWorld(new GridPosition(0, 0)));
        var trees = _colony!.Nodes.Count(n => n.Kind == NodeKind.Tree && n.Amount >= LeafyWood
            && ((_toWorld(n.Position) - listener) * new Vector2(1f, 2f)).Length() < WoodReach * cell * 1.27f);
        return Mathf.Clamp(trees / FullWood, 0.1f, 1f);
    }

    private IEnumerable<Alert> PeopleInDanger() =>
        _colony!.GetAlerts().Where(a => a.Kind == AlertKind.PersonInDanger).Select(a => new Alert(a.Kind, a.PersonId, a.Need));

    /// <summary>Quem entra em perigo de vida soa uma vez; a coluna da direita diz quem é e o que fazer.</summary>
    private void WatchPeople()
    {
        var now = PeopleInDanger().ToHashSet();
        if (now.Any(a => !_dangers.Contains(a)) && _clock >= _nextDanger)
        {
            _nextDanger = _clock + DangerRestSeconds;
            Notify("danger", NoticeFamily.Danger);
        }

        _dangers.Clear();
        _dangers.UnionWith(now);
    }

    /// <summary>O uivo chega de longe, mas sempre se ouve, e do lado de onde veio.</summary>
    private void Call(string name, Vector2 from, float volume)
    {
        var way = (Hear(from) - _listener).Normalized();
        _call.Position = _listener + (way * GetViewport().GetVisibleRect().Size.X * 0.42f / GetViewport().CanvasTransform.Scale.X);
        _call.Stream = Stream(name);
        _call.VolumeDb = volume;
        _call.Play();
    }

    private void FollowTime()
    {
        var isNight = _colony!.IsNight;
        if (isNight != _wasNight && !_music.Playing && _nextMusic is null && _clock - _silentSince > QuietSeconds)
        {
            PlayMusic(isNight ? "night" : SeasonMusic);
        }

        _wasNight = isNight;
    }

    /// <summary>Um aviso só interrompe outro da mesma gravidade ou mais leve.</summary>
    private void Notify(string name, NoticeFamily family)
    {
        if (_notice.Playing && (family < _noticeFamily || family <= NoticeFamily.Achievement))
        {
            return;
        }

        _noticeFamily = family;
        LastNotice = name;
        _notice.Stream = Stream(name);
        _notice.VolumeDb = -5;
        _notice.Play();
    }

    private void PlayMusic(string name) => _nextMusic = $"music_{name}";

    private void StopMusic() => _nextMusic = "";

    /// <summary>Baixa a música atual antes de começar a próxima; nome vazio é silêncio.</summary>
    private void AdvanceMusic(double delta)
    {
        if (_nextMusic is null)
        {
            return;
        }

        if (_music.Playing)
        {
            _musicLevel = Mathf.MoveToward(_musicLevel, 0f, MusicFadePerSecond * (float)delta);
            _music.VolumeDb = ToDb(_musicLevel);
            if (_musicLevel > 0f)
            {
                return;
            }

            _music.Stop();
            _silentSince = _clock;
        }

        if (_nextMusic != "")
        {
            _music.Stream = Stream(_nextMusic);
            _musicLevel = 1f;
            _music.VolumeDb = 0;
            _music.Play();
        }

        _nextMusic = null;
    }

    private AudioStream Loop(string name)
    {
        var stream = (AudioStreamOggVorbis)Stream($"{name}_loop");
        stream.Loop = true;
        return stream;
    }

    private AudioStream Stream(string name)
    {
        if (!_streams.TryGetValue(name, out var stream))
        {
            stream = GD.Load<AudioStream>($"res://assets/audio/{name}.ogg");
            _streams[name] = stream;
        }

        return stream;
    }
}
