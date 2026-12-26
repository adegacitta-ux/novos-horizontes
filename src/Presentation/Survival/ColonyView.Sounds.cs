using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A voz dos bichos de criação e os passos na neve.</summary>
public partial class ColonyView
{
    /// <summary>Distância, em células, em que os bichos percebem um lobo.</summary>
    private const int ScentDistance = 7;

    /// <summary>Segundos reais entre dois sinais do mesmo susto na tela.</summary>
    private const double AlarmSignSeconds = 12;

    private readonly Dictionary<AnimalKind, double> _nextVoice = [];
    private double _nextAlarmSign;

    /// <summary>Os bichos se agitaram com um lobo por perto: o que dizer na tela, e onde.</summary>
    public event Action<string, Vector2>? Alarmed;

    /// <summary>Se galinhas ou porcos sentiram um lobo.</summary>
    public bool AreAnimalsScared { get; private set; }

    /// <summary>Lugar de um ponto do chão na tela, nos dois mundos; nulo quando fica atrás da câmera do 3D.</summary>
    public Vector2? OnScreen(Vector2 ground) => Projection is { } project ? project(ground, 0f) : GetGlobalTransformWithCanvas() * ground;

    private void SoundAnimals()
    {
        AreAnimalsScared = false;
        foreach (var kind in (ReadOnlySpan<AnimalKind>)[AnimalKind.Hen, AnimalKind.Pig])
        {
            var kept = _colony!.Animals.Where(a => a.Kind == kind).ToList();
            var scared = kept.Where(a => _colony.Animals.Any(w => w.Kind == AnimalKind.Wolf && w.Position.DistanceTo(a.Position) <= ScentDistance)).ToList();
            AreAnimalsScared |= scared.Count > 0;

            // À noite dormem, e só o medo os acorda.
            var speaking = scared.Count > 0 ? scared : _colony.IsNight ? [] : kept;
            if (speaking.Count == 0 || _clock < _nextVoice.GetValueOrDefault(kind))
            {
                continue;
            }

            var animal = speaking[(int)(GD.Randi() % speaking.Count)];
            var name = kind == AnimalKind.Hen ? "cluck" : "grunt";
            Sounded?.Invoke(scared.Count > 0 ? $"{name}_alarm" : name, PositionOf(animal));

            // Quanto mais bichos, mais conversa, sem virar ruído.
            _nextVoice[kind] = _clock + (scared.Count > 0 ? GD.RandRange(1.2, 2.2) : GD.RandRange(5.0, 11.0) / Math.Min(speaking.Count, 3));
            if (scared.Count > 0 && _clock >= _nextAlarmSign)
            {
                _nextAlarmSign = _clock + AlarmSignSeconds;
                Alarmed?.Invoke(kind == AnimalKind.Hen ? "Galinhas assustadas" : "Porcos assustados", PositionOf(animal));
            }
        }
    }

    /// <summary>Um pé que pousa na neve; perto dele, no 2D, também fica a pegada.</summary>
    private void SoundStep(Vector2 at)
    {
        if (_colony!.SnowCover > ClimateRule.FullSnow / 3)
        {
            Sounded?.Invoke("snow", at);
        }
    }

    private void ForgetSounds()
    {
        _nextVoice.Clear();
        (_nextAlarmSign, AreAnimalsScared) = (0, false);
    }
}
