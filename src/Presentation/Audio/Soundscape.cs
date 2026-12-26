using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Audio;

/// <summary>
/// Sons do ambiente, das ações e música, a partir do estado da partida. A música entra em momentos marcantes e
/// depois dá lugar ao silêncio. Os arquivos vêm de tools/audio/generate_audio.py.
/// </summary>
public partial class Soundscape : Node
{
    private const int ActionVoices = 8;

    /// <summary>Intervalo mínimo entre dois sons iguais, para muita gente trabalhando não virar ruído.</summary>
    private const double RepeatSeconds = 0.12;

    private const float AmbienceFadePerSecond = 0.5f;
    private const float MusicFadePerSecond = 0.35f;

    /// <summary>Silêncio, em segundos reais, antes de uma manhã ou uma noite comum trazer música de novo.</summary>
    private const double QuietSeconds = 150;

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
        _click.Stream = Stream("click");
        AddChild(_click);
        _select.Stream = _click.Stream;
        AddChild(_select);
        AddChild(_music);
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
        _fire.Position = toWorld(colony.Camp);
        _fire.Stop();
        StopMusic();
    }

    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;

    public void PlayArrival() => PlayMusic("day");

    /// <summary>O casco abre nas pedras.</summary>
    public void PlayCrash() => Notify("break");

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
        voice.Position = position;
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
        var shore = _sea.Count == 0 ? 1000f : _sea.Min(p => p.DistanceTo(listener));

        // No frio os grilos se calam, mesmo sem neve.
        var warmth = Mathf.Clamp((_colony.Temperature - 80) / 60f, 0f, 1f);
        Fade("sea", 0.12f + (0.5f * (1f - Mathf.Clamp(shore / 600f, 0f, 1f))), delta);
        Fade("rain", isSnowing ? 0f : 0.7f * rain, delta);
        Fade("wind", (_colony.IsColdestNight ? 0.5f : 0f) + (0.45f * snow) + (rain * (isSnowing ? 0.35f : 0.15f)), delta);
        Fade("crickets", night * warmth * (1f - rain) * 0.6f, delta);
        Fade("birds", (1f - night) * (1f - snow) * (1f - rain) * 0.7f, delta);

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
                Notify("dilemma");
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
            Notify("fire_out");
        }

        _wasFireLit = _colony.IsFireLit;
    }

    private void React(GameEvent happened)
    {
        switch (happened.Kind)
        {
            case EventKind.PersonDied:
                StopMusic();
                Notify("death");
                break;
            case EventKind.WolvesCame:
                Notify("howl");
                break;
            case EventKind.WolfBite or EventKind.HunterHurt or EventKind.WolfStole or EventKind.WolfTookAnimal:
                Notify("growl");
                break;
            case EventKind.ToolBroke:
                Notify("break");
                break;
            case EventKind.CampChosen:
                _fire.Position = _toWorld(_colony!.Camp);
                Notify("success");
                break;
            case EventKind.FireLit or EventKind.BuildingCompleted or EventKind.ToolCrafted or EventKind.VisitorJoined or EventKind.LeavingGivenUp
                or EventKind.VowMade or EventKind.WreckGone or EventKind.PromiseKept or EventKind.FeastHeld or EventKind.MilestoneReached
                or EventKind.AnimalPenned or EventKind.AnimalBorn or EventKind.SkillLearned or EventKind.FirstPaving
                or EventKind.ChildBorn or EventKind.HeirNamed or EventKind.LeaderChanged
                or EventKind.TradeStarted or EventKind.TradeLearned or EventKind.TradeImproved or EventKind.SavingsReady
                or EventKind.MarketOpened or EventKind.FirstSale or EventKind.BusinessOpened or EventKind.BusinessInherited
                or EventKind.BankOpened or EventKind.BankInherited or EventKind.LoanGranted or EventKind.LoanRepaid
                or EventKind.BondFormed when happened.Bond != BondKind.Rivals:
                Notify("success");
                break;
            case EventKind.SeasonStarted:
                PlayMusic(SeasonMusic);
                break;
            case EventKind.SightFound or EventKind.FirstNightOver or EventKind.ChallengeAnnounced or EventKind.ChallengeStarted or EventKind.CraftingLearned
                or EventKind.HuntingLearned or EventKind.WolfTracksFound or EventKind.WolvesAnnounced or EventKind.WinterNear or EventKind.ColdNightNear or EventKind.ColdNightOver or EventKind.MoodLearned
                or EventKind.BoatSighted or EventKind.TrailFormed or EventKind.LeavingConsidered or EventKind.LeavingDecided or EventKind.ResidentLeft
                or EventKind.UpkeepLearned or EventKind.BuildingWorn or EventKind.HensSighted or EventKind.AnimalEscaped
                or EventKind.FamilyLearned or EventKind.ChildGrew or EventKind.FarewellNear or EventKind.TrustLearned or EventKind.FoodStolen or EventKind.VowBroken or EventKind.PromiseBroken or EventKind.TorchesOut
                or EventKind.BusinessesLearned or EventKind.FounderHelps or EventKind.BusinessClosed or EventKind.NewspaperLearned or EventKind.EditionPublished or EventKind.NewsLeaked
                or EventKind.LoanRefused or EventKind.LoanLate or EventKind.LoanLost or EventKind.VaultRanShort or EventKind.BankClosing or EventKind.BankClosed
                or EventKind.TradeLeft or EventKind.LedgerLearned or EventKind.SpeciesScarce or EventKind.ShoalThinned or EventKind.SpeciesDoomed:
                Notify("notice");
                break;
        }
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

    private void Notify(string name)
    {
        // Um aviso grave não é cortado por outro mais leve.
        if (_notice.Playing && name is "notice" or "success")
        {
            return;
        }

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
