using System;
using System.Collections.Generic;
using Godot;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// O que um som de perigo diz, escrito na tela: uma placa no lugar do som ou, se ele vem de fora da vista, na beirada, com
/// uma seta para aquele lado. Assim quem joga sem ouvir recebe o mesmo aviso.
/// </summary>
public partial class SoundCues : Control
{
    private const double ShowSeconds = 7;
    private const double FadeSeconds = 0.4;
    private const int BaseFontSize = 14;

    /// <summary>Beirada ocupada pelos painéis e, em cima, pelos avisos.</summary>
    private static readonly Vector4 BaseMargin = new(285, 190, 265, 150);

    private readonly List<(string Text, Vector2 Place, double Since)> _cues = [];
    private double _clock;

    public float TextScale { get; set; } = 1f;

    /// <summary>Lugar de um ponto do mundo na tela; nulo atrás da câmera.</summary>
    public Func<Vector2, Vector2?> Locate { get; set; } = _ => null;

    /// <summary>Direção na tela até um ponto do mundo, mesmo atrás da câmera.</summary>
    public Func<Vector2, Vector2> Toward { get; set; } = _ => Vector2.Right;

    /// <summary>Onde fica a placa mais nova, para os testes.</summary>
    public Vector2 Shown => _cues.Count > 0 ? PlaceOf(_cues[^1].Place).At : default;

    public string ShownText => _cues.Count > 0 ? _cues[^1].Text : "";

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Point(string text, Vector2 place)
    {
        _cues.RemoveAll(c => c.Text == text);
        _cues.Add((text, place, _clock));
    }

    public void Clear() => _cues.Clear();

    /// <param name="delta">Tempo real, zero em pausa: a placa espera quem parou para ler.</param>
    public void Refresh(double delta)
    {
        _clock += delta;
        _cues.RemoveAll(c => _clock - c.Since > ShowSeconds);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        var fontSize = Mathf.RoundToInt(BaseFontSize * TextScale);
        var taken = new List<Rect2>();
        foreach (var (text, place, since) in _cues)
        {
            var age = _clock - since;
            var shown = (float)Mathf.Clamp(Math.Min(age, ShowSeconds - age) / FadeSeconds, 0, 1);
            var (at, way) = PlaceOf(place);
            var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize) + (new Vector2(20, 12) * TextScale);
            var box = new Rect2(at - (size / 2f), size);
            box.Position = new Vector2(Mathf.Clamp(box.Position.X, OpenArea.Position.X, Mathf.Max(OpenArea.Position.X, OpenArea.End.X - size.X)), box.Position.Y);
            foreach (var other in taken)
            {
                if (other.Intersects(box))
                {
                    box.Position = new Vector2(box.Position.X, other.End.Y + (6 * TextScale));
                }
            }

            taken.Add(box);
            var color = Signals.Critical with { A = shown };
            var style = new StyleBoxFlat { BgColor = new Color(0.075f, 0.068f, 0.058f, 0.92f * shown), BorderColor = color };
            style.SetBorderWidthAll(2);
            style.SetCornerRadiusAll(3);
            DrawStyleBox(style, box);
            DrawString(font, box.Position + new Vector2(10 * TextScale, (6 * TextScale) + font.GetAscent(fontSize)), text,
                HorizontalAlignment.Left, -1, fontSize, new Color(0.96f, 0.93f, 0.86f, shown));

            // A seta sai da placa para o lado do som e pulsa devagar.
            var half = (size / 2f) + new Vector2(7, 7);
            var reach = Mathf.Min(half.X / Mathf.Max(Mathf.Abs(way.X), 0.001f), half.Y / Mathf.Max(Mathf.Abs(way.Y), 0.001f));
            var root = box.GetCenter() + (way * (reach + (3f * Mathf.Abs(Mathf.Sin((float)_clock * 3f)))));
            var across = new Vector2(-way.Y, way.X) * 9f * TextScale;
            var tip = way * 24f * TextScale;
            DrawColoredPolygon([root + across, root + tip, root + (tip * 0.28f)], color);
            DrawColoredPolygon([root - across, root + tip, root + (tip * 0.28f)], color);
        }
    }

    /// <summary>O pedaço da tela sem painéis.</summary>
    private Rect2 OpenArea => new Rect2(Vector2.Zero, Size).GrowIndividual(
        -BaseMargin.X * TextScale, -BaseMargin.Y * TextScale, -BaseMargin.Z * TextScale, -BaseMargin.W * TextScale);

    /// <summary>O centro da placa e para que lado a seta aponta.</summary>
    private (Vector2 At, Vector2 Way) PlaceOf(Vector2 place)
    {
        var area = OpenArea;
        if (Locate(place) is { } seen && area.HasPoint(seen))
        {
            // Acima do lugar, apontando para ele.
            return (seen - new Vector2(0, 46 * TextScale), Vector2.Down);
        }

        var center = area.GetCenter();
        var way = Locate(place) is { } off ? (off - center).Normalized() : Toward(place);
        var room = area.Size / 2f;
        var reach = Mathf.Min(room.X / Mathf.Max(Mathf.Abs(way.X), 0.001f), room.Y / Mathf.Max(Mathf.Abs(way.Y), 0.001f));
        return (center + (way * reach), way);
    }
}
