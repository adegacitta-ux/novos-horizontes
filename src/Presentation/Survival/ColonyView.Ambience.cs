using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Movimento do ambiente que não muda a partida: vento, balanço da água, borboletas e vaga-lumes.</summary>
public partial class ColonyView
{
    /// <summary>Inclinação de uma planta, em radianos: um balanço leve e, de tempos em tempos, uma rajada que atravessa a ilha.</summary>
    private float WindAt(Vector2 at)
    {
        var time = (float)_clock;
        var breeze = Mathf.Sin((time * 1.3f) + (at.X * 0.021f) + (at.Y * 0.013f)) * 0.011f;
        var gust = Mathf.Max(0f, Mathf.Sin((time * 0.55f) - (at.X * 0.0045f) + (at.Y * 0.002f)));
        gust *= gust * gust;
        var shiver = 1f + (0.35f * Mathf.Sin((time * 5.3f) + (at.X * 0.11f)));
        return (breeze + (gust * 0.034f * shiver)) * (_colony!.IsRaining ? 1.7f : 1f);
    }

    /// <summary>Balanço de um barco parado.</summary>
    private Vector2 Swell(float phase) => new(
        Mathf.Sin(((float)_clock * 0.8f) + phase) * 0.8f, Mathf.Sin(((float)_clock * 1.7f) + phase) * 1.3f);

    /// <summary>De dia, na primavera e no verão, borboletas rondam alguns arbustos; à noite, vaga-lumes.</summary>
    private void DrawInsects(ResourceNode bush, Vector2 at)
    {
        if (!IsClose || _colony!.IsRaining || _colony.Season is not (Season.Spring or Season.Summer))
        {
            return;
        }

        var count = Sprites.Vary(bush.Id, 1, 51, 3);
        for (var i = 0; i < count; i++)
        {
            var time = (float)_clock + (Sprites.Vary(bush.Id, i, 52, 100) * 0.7f);
            var place = at + new Vector2(
                (Mathf.Sin(time * 0.43f) * 30f) + (Mathf.Sin(time * 1.1f) * 9f),
                -20f + (Mathf.Cos(time * 0.37f) * 14f) + (Mathf.Sin(time * 2.3f) * 4f));
            if (_colony.IsNight)
            {
                var glow = Mathf.Max(0f, Mathf.Sin(time * 1.9f));
                DrawTextureRect(SoftDot, new Rect2(place - new Vector2(4f, 4f), new Vector2(8f, 8f)), false, new Color(2.6f, 3f, 0.7f, 0.5f * glow));
                DrawTextureRect(SoftDot, new Rect2(place - new Vector2(1.3f, 1.3f), new Vector2(2.6f, 2.6f)), false, new Color(5f, 5f, 2f, glow));
                continue;
            }

            var open = 0.35f + (0.65f * Mathf.Abs(Mathf.Sin(time * 11f)));
            var color = Sprites.Vary(bush.Id, i, 53, 3) switch
            {
                0 => new Color("b9b096"),
                1 => new Color("a5763a"),
                _ => new Color("7c8c97"),
            };
            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                DrawColoredPolygon(
                    [place, place + new Vector2(side * 2f * open, -1.7f), place + new Vector2(side * 1.5f * open, 1f)], color);
            }
        }
    }
}
