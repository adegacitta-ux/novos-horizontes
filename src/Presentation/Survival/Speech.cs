using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Balões de fala sobre os moradores, poucos por vez, cada um com um murmúrio, um riso ou uma discussão. Só apresentação.</summary>
public partial class Speech : Control
{
    private const int MaxBalloons = 2;
    private const double ShowSeconds = 4.2;
    private const double FadeSeconds = 0.35;

    /// <summary>Silêncio entre uma fala e a próxima, e até a mesma pessoa ou a mesma frase voltar.</summary>
    private const double PauseSeconds = 3.5;
    private const double PersonRestSeconds = 25;
    private const double LineRestSeconds = 90;

    /// <summary>Beirada da tela ocupada pelos painéis, onde o balão ficaria escondido.</summary>
    private static readonly Vector2 PanelMargin = new(330, 100);

    private const int BaseFontSize = 14;
    private const int BaseNameSize = 13;
    private static readonly Vector2 BasePadding = new(9, 5);
    private static readonly Color Paper = new(0.90f, 0.86f, 0.76f, 0.95f);
    private static readonly Color Ink = new("2a241c");

    private readonly Random _random = new();
    private readonly List<(Person Person, string Text, double Since)> _balloons = [];
    private readonly Dictionary<int, double> _lastSpoke = [];
    private readonly Dictionary<string, double> _lastSaid = [];
    private ColonyView? _view;
    private Colony? _colony;
    private double _clock;
    private double _nextAt;

    /// <summary>Nome do som, lugar de quem fala e tom da voz.</summary>
    public event Action<string, Vector2, float>? Murmured;

    /// <summary>Quanto o jogador aumentou o texto; as falas e os nomes crescem com os painéis.</summary>
    public float TextScale { get; set; } = 1f;

    private int FontSize => Mathf.RoundToInt(BaseFontSize * TextScale);

    private int NameSize => Mathf.RoundToInt(BaseNameSize * TextScale);

    private Vector2 Padding => BasePadding * TextScale;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Show(Colony colony, ColonyView view)
    {
        (_colony, _view) = (colony, view);
        _balloons.Clear();
        _lastSpoke.Clear();
        _lastSaid.Clear();
        _nextAt = _clock + 2;
        QueueRedraw();
    }

    /// <param name="delta">Tempo real, zero em pausa.</param>
    public void Refresh(double delta)
    {
        if (_colony is null || _view is null)
        {
            return;
        }

        _clock += delta;
        _balloons.RemoveAll(b => _clock - b.Since > ShowSeconds || _view.HeadOf(b.Person) is null);
        if (delta > 0 && _clock >= _nextAt && _balloons.Count < MaxBalloons)
        {
            _nextAt = _clock + (Speak() ? PauseSeconds : 1);
        }

        QueueRedraw();
    }

    private bool Speak()
    {
        var area = GetRect().GrowIndividual(-PanelMargin.X, -PanelMargin.Y, -PanelMargin.X, -PanelMargin.Y);
        var candidates = _colony!.People.Concat(_colony.Visitors)
            .Where(p => !p.IsFounder && _balloons.All(b => b.Person != p) && _clock - _lastSpoke.GetValueOrDefault(p.Id, -1000) > PersonRestSeconds)
            .Where(p => _view!.HeadOnScreen(p) is { } head && area.HasPoint(head))
            .Select(p => (Person: p, Say: SpeechLines.For(_colony, p)))
            .Select(c => (c.Person, c.Say.IsUrgent, Lines: c.Say.Lines.Where(l => _clock - _lastSaid.GetValueOrDefault(l.Text, -1000) > LineRestSeconds).ToList()))
            .Where(c => c.Lines.Count > 0)
            .OrderByDescending(c => c.IsUrgent)
            .ThenBy(_ => _random.Next())
            .ToList();
        if (candidates.Count == 0)
        {
            return false;
        }

        var (person, _, lines) = candidates[0];
        var (text, tone) = lines[_random.Next(lines.Count)];
        _balloons.Add((person, text, _clock));
        _lastSpoke[person.Id] = _clock;
        _lastSaid[text] = _clock;
        var voice = tone switch { Tone.Laugh => "laugh", Tone.Argue => "argue", _ => "murmur" };
        Murmured?.Invoke($"{voice}_{(_view!.HasHighVoice(person) ? "high" : "low")}", _view.HeadOf(person)!.Value, _view.PitchOf(person));
        return true;
    }

    /// <summary>O nome de quem o jogador acompanha, logo acima da cabeça.</summary>
    private void DrawFollowedNames(Font font)
    {
        foreach (var person in _colony!.People.Where(_colony.IsFollowed))
        {
            // Quem fala já está em evidência, e o balão ocupa o mesmo lugar.
            if (_view!.HeadOnScreen(person) is not { } head || _balloons.Any(b => b.Person == person))
            {
                continue;
            }

            var size = font.GetStringSize(person.Name, HorizontalAlignment.Left, -1, NameSize);
            var at = head - new Vector2(size.X / 2f, 5f);
            DrawStringOutline(font, at, person.Name, HorizontalAlignment.Left, -1, NameSize, 4, new Color(0.08f, 0.07f, 0.05f, 0.85f));
            DrawString(font, at, person.Name, HorizontalAlignment.Left, -1, NameSize, new Color("ecc873"));
        }
    }

    public override void _Draw()
    {
        if (_view is null)
        {
            return;
        }

        var font = GetThemeDefaultFont();
        DrawFollowedNames(font);
        var taken = new List<Rect2>();
        foreach (var (person, text, since) in _balloons)
        {
            if (_view.HeadOnScreen(person) is not { } head)
            {
                continue;
            }

            var age = _clock - since;
            var shown = (float)Mathf.Clamp(Math.Min(age, ShowSeconds - age) / FadeSeconds, 0, 1);
            var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, FontSize) + (Padding * 2f);
            var tip = head - new Vector2(0, 4);
            var box = new Rect2(tip - new Vector2(size.X * 0.35f, size.Y + 9f), size);

            // Um balão não cobre o outro.
            foreach (var other in taken.Where(o => o.Intersects(box)))
            {
                box.Position = new Vector2(box.Position.X, other.Position.Y - size.Y - 4f);
            }

            taken.Add(box);
            var paper = Paper with { A = Paper.A * shown };
            DrawStyleBox(new StyleBoxFlat
            {
                BgColor = paper,
                CornerRadiusTopLeft = 5,
                CornerRadiusTopRight = 5,
                CornerRadiusBottomLeft = 5,
                CornerRadiusBottomRight = 5,
                ShadowColor = new Color(0, 0, 0, 0.3f * shown),
                ShadowSize = 3,
            }, box);
            DrawColoredPolygon([new Vector2(tip.X - 5, box.End.Y - 0.5f), new Vector2(tip.X + 5, box.End.Y - 0.5f), tip], paper);
            DrawString(font, box.Position + new Vector2(Padding.X, Padding.Y + font.GetAscent(FontSize)), text,
                HorizontalAlignment.Left, -1, FontSize, Ink with { A = shown });
        }
    }
}
