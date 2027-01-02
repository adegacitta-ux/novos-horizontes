using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Movimento das pessoas: escolhe a pose de cada instante a partir do que o domínio diz que elas fazem.</summary>
public partial class ColonyView
{
    /// <summary>Distância que um passo inteiro cobre, e o máximo de passos por segundo, para ninguém correr demais no tempo acelerado.</summary>
    private const float StridePixels = 50f;
    private const float MaxStridesPerSecond = 2.3f;

    /// <summary>Até onde duas pessoas paradas conversam.</summary>
    private const float ChatDistance = 64f;

    private const int MaxFootprints = 500;
    private const double FootprintSeconds = 22;

    /// <summary>Quadros de um passo inteiro nas folhas; vem de tools/art/render_sheets.py.</summary>
    private const int StepFrames = 12;

    private static readonly string[] Hammer = ["hammer_0", "hammer_1", "hammer_2", "hammer_3"];
    private static readonly string[] Axe = ["axe_0", "axe_1", "axe_2", "axe_3"];
    private static readonly string[] Reach = ["reach_0", "reach_1", "reach_2"];
    private static readonly string[] Rod = ["rod_0", "rod_1", "rod_2"];
    private static readonly string[] Talk = ["talk_0", "talk_1"];
    private static readonly string[] SitTalk = ["sit_talk_0", "sit_talk_1"];

    /// <summary>Último lugar visto e andamento do passo, em passos inteiros.</summary>
    private readonly Dictionary<int, (Vector2 At, float Strides)> _strides = [];
    private readonly Queue<(Vector2 At, Vector2 Heading, double Time, bool IsSnow)> _footprints = [];

    /// <summary>Pessoas paradas de pé neste quadro, que podem conversar com quem está ao lado.</summary>
    private readonly List<(int Id, Vector2 At)> _standing = [];

    /// <summary>Ponto logo acima da cabeça, para o balão de fala; nulo se a pessoa não aparece ou a câmera está longe.</summary>
    public Vector2? HeadOf(Person person) => !IsClose || Arrival is not null || !person.IsAlive || IsInside(person)
        ? null
        : PositionOf(person) + _offsets.GetValueOrDefault(person.Id) - new Vector2(0, HeadHeightOf(person));

    /// <summary>O mesmo ponto na tela.</summary>
    public Vector2? HeadOnScreen(Person person) => HeadOf(person) is not { } head ? null
        : Projection is { } project ? project(head + new Vector2(0, HeadHeightOf(person)), HeadHeightOf(person))
        : GetGlobalTransformWithCanvas() * head;

    private float HeadHeightOf(Person person) => (IsSeated(person) && !_shuffles.ContainsKey(person.Id) ? 31 : 46) * TallnessOf(person);

    /// <summary>Tom da voz conforme o desenho da pessoa: nas folhas ímpares e nas crianças ele é mais agudo.</summary>
    public bool HasHighVoice(Person person) => LookOf(person) % 2 == 1 || IsChild(person);

    private void ForgetMotion()
    {
        _strides.Clear();
        _bearings.Clear();
        _footprints.Clear();
        _standing.Clear();
    }

    /// <summary>Avança o passo pela distância andada, para os pés acompanharem o chão, e deixa pegadas.</summary>
    private void AdvanceStrides(double delta)
    {
        _standing.Clear();
        while (_footprints.TryPeek(out var oldest) && (_clock - oldest.Time > FootprintSeconds || _footprints.Count > MaxFootprints))
        {
            _footprints.Dequeue();
        }

        foreach (var person in Present)
        {
            var at = PositionOf(person) + (Arrival is null ? _offsets.GetValueOrDefault(person.Id) : Vector2.Zero);
            var (last, strides) = _strides.GetValueOrDefault(person.Id, (at, person.Id * 0.37f));
            var moved = at - last;
            var next = strides + Mathf.Min(moved.Length() / (StridePixels * TallnessOf(person)), MaxStridesPerSecond * (float)delta);
            _strides[person.Id] = (at, next);
            if (!person.IsAlive || IsInside(person))
            {
                continue;
            }

            if (DirectionOf(person) is null)
            {
                if (WorkTargetOf(person) is null && person.Refreshing is null && person.StoringMinutes == 0 && person.Gesture is null && !IsSeated(person))
                {
                    _standing.Add((person.Id, at));
                }
            }
            else if (Arrival is null && (int)(strides * 2f) != (int)(next * 2f))
            {
                SoundStep(at);
                if (!IsClose || GroundKeepsPrints(person.Position) is not { } isSnow)
                {
                    continue;
                }

                var heading = moved.Normalized();
                var side = (int)(next * 2f) % 2 == 0 ? 2.2f : -2.2f;
                _footprints.Enqueue((at + new Vector2(-heading.Y * side, heading.X * side * 0.5f), heading, _clock, isSnow));
            }
        }
    }

    /// <summary>Verdadeiro na neve, falso na areia e nulo onde o pé não marca.</summary>
    private bool? GroundKeepsPrints(GridPosition cell) => _colony!.SnowCover > ClimateRule.FullSnow / 3
        ? true
        : _colony.Map.GetTerrain(cell) == TerrainType.Sand ? false : null;

    private void DrawFootprints()
    {
        foreach (var (at, heading, time, isSnow) in _footprints)
        {
            if (!_screen.HasPoint(at))
            {
                continue;
            }

            var left = 1f - (float)((_clock - time) / FootprintSeconds);
            var color = isSnow ? new Color(0.24f, 0.29f, 0.38f, 0.75f * left) : new Color(0.27f, 0.21f, 0.14f, 0.5f * left);
            DrawSetTransform(at, heading.Angle(), new Vector2(1f, 0.62f));
            DrawTextureRect(SoftDot, new Rect2(-3.4f, -2.2f, 6.8f, 4.4f), false, color);
        }

        DrawSetTransform(Vector2.Zero);
    }

    /// <param name="work">Se a pessoa já está no lugar do trabalho.</param>
    /// <param name="isMoving">Se ela anda.</param>
    private string PoseOf(Person person, bool work, bool isMoving, bool isSitting)
    {
        if (Arrival is null && FendingFrom(person) is not null)
        {
            return FendingPose;
        }

        if (work)
        {
            return WorkPoseOf(person);
        }

        if (isMoving && Arrival is null && IsStalking(person))
        {
            return CreepPoseOf(person);
        }

        if (isMoving)
        {
            var frame = (int)(_strides.GetValueOrDefault(person.Id).Strides * StepFrames) % StepFrames;
            if (IsPlaying(person))
            {
                return $"run_{frame}";
            }

            return $"{((Arrival is null || person.Cargo is not null) && CarriedBy(person) is { } load ? GripOf(load) : "walk")}_{frame}";
        }

        if (!isSitting && WeddingPoseOf(person) is { } wedding)
        {
            return wedding;
        }

        if (GestureShownBy(person) is { } gesture)
        {
            return GesturePoseOf(person, gesture);
        }

        if ((Arrival is null || person.Cargo is not null) && PausePoseOf(person, isSitting) is { } pause)
        {
            return pause;
        }

        // De longe os gestos não se veriam, e quem se feriu de verdade não se espreguiça.
        if (!IsClose || person.Wound is { IsGrave: true })
        {
            return isSitting ? "sit" : "stand";
        }

        return isSitting ? SittingPoseOf(person) : StandingPoseOf(person);
    }

    /// <summary>Parte o golpe em quadros. O acerto cai no mesmo instante em que <see cref="WorkFrameOf"/> troca de quadro, junto com o som.</summary>
    private string WorkPoseOf(Person person)
    {
        if (BoardOf(person) is not null)
        {
            return BoardPoseOf(person);
        }

        if (person.Order?.Kind == OrderKind.Pastime && PastimePoseOf(person) is { } pastime)
        {
            return pastime;
        }

        if (_colony!.HuntStageOf(person) is { } hunting)
        {
            return HuntPoseOf(person, hunting);
        }

        if (IsScraping(person) is { } isScraping)
        {
            return TailorPoseOf(person, isScraping);
        }

        if (WorkPauseOf(person) is { } rest)
        {
            return rest;
        }

        var stroke = StrokeOf(person);
        if (person.Order?.Kind == OrderKind.Slaughter)
        {
            return stroke < 0.6f ? "dress_0" : "dress_1";
        }

        if (person.Order?.Kind == OrderKind.Track)
        {
            // Agacha, passa a mão na marca e olha adiante.
            return stroke switch { < 0.12f => "reach_1", < 0.6f => "reach_0", < 0.7f => "reach_1", _ => "look" };
        }

        if (GatheredBy(person) == NodeKind.FreshWater || (GatheredBy(person) == NodeKind.FishSpot && _colony.ToolOf(person)?.Kind == ToolKind.Net))
        {
            // Mergulha o balde, deixa encher e ergue; com a rede, abaixa e puxa.
            return stroke switch { < 0.6f => Is3D && IsOtherWay(person) ? "kneel_dip" : "dip_0", < 0.7f => "dip_1", < 0.9f => "haul_stand", _ => "dip_1" };
        }

        if (IsSweeping(person))
        {
            return SweepPoseOf(stroke);
        }

        if (FarmTaskOf(person) is { } farming)
        {
            return FarmPoseOf(farming, stroke);
        }

        if (person.Order?.Kind == OrderKind.Tend)
        {
            // Abaixa o cesto para servir a comida.
            return stroke < 0.55f ? "dip_0" : stroke < 0.65f ? "dip_1" : "carry_stand";
        }

        switch (WorkFrameOf(person))
        {
            case HammerFrame or HammerFrame + 1:
                return Hammer[SwingFrame(stroke)];
            case AxeFrame or AxeFrame + 1:
                return Axe[SwingFrame(stroke)];
            case FishFrame:
                return Rod[0];
            case FishFrame + 1:
                var pull = Mathf.PosMod((_clock * 0.3) + (person.Id * 0.37), 1.0);
                return Rod[pull is < 0.83 or > 0.97 ? 1 : 2];
            case ReachFrame:
                return Reach[stroke is > 0.08f and < 0.6f ? 0 : 1];
            default:
                return Reach[stroke < 0.94f ? 2 : 1];
        }
    }

    /// <summary>Levanta devagar, segura um instante e desce de uma vez.</summary>
    private static int SwingFrame(float stroke) => stroke switch
    {
        < 0.1f => 2,
        < 0.2f => 1,
        < 0.47f => 0,
        < 0.51f => 1,
        < 0.55f => 2,
        _ => 3,
    };

    private string SittingPoseOf(Person person)
    {
        if (IsDozing(person))
        {
            return "sit_sleep";
        }

        var roll = GestureRoll(person, 2.8);
        if (person.IsTakingBreak)
        {
            return roll switch { < 6 => "sit_tired", < 9 => "sit_wipe", _ => "sit" };
        }

        // O humor aparece no corpo: quem está mal se curva e fala menos, e quem está bem ri mais.
        var mood = _colony!.ShowsMood(person) ? _colony.MoodOf(person) : MoodLevel.Calm;
        if (mood == MoodLevel.Stressed)
        {
            return roll < 9 ? "sit_tired" : "sit";
        }

        if (IsSpeaking(person) && Present.Any(p => p != person && _colony!.IsAtLeisure(p)))
        {
            return SitTalk[(int)(_clock * 1.7) % 2];
        }

        return mood switch
        {
            MoodLevel.Tense => roll switch { < 4 => "sit_tired", < 8 => "sit_listen", _ => "sit" },
            MoodLevel.Content => roll switch { < 5 => "sit_listen", < 9 => "sit_laugh", _ => "sit" },
            _ => roll switch { < 5 => "sit_listen", < 7 => "sit_laugh", _ => "sit" },
        };
    }

    private string StandingPoseOf(Person person)
    {
        if (Arrival is null && ChatPartnerOf(person) is not null && IsSpeaking(person))
        {
            return Talk[(int)(_clock * 1.7) % 2];
        }

        if (IsChild(person) && GestureRoll(person, 0.9) < 3 && BearingOf(person) is Bearing.Calm or Bearing.Glad)
        {
            return "jump";
        }

        var isCold = _colony!.IsNight || _colony.IsRaining || _colony.Temperature < ChillyBelow;
        var roll = GestureRoll(person, 2.6);
        if (Arrival is null && isCold && _colony.IsFireLit && person.Position.DistanceTo(_colony.Camp) <= 1)
        {
            return roll < 9 ? "warm" : "stand";
        }

        if (_colony.ShowsMood(person) && _colony.MoodOf(person) == MoodLevel.Stressed)
        {
            return roll switch { < 5 => "hips", < 8 => "wipe", _ => "stand" };
        }

        if (ShowsBelly(person) && roll >= 6)
        {
            return "cradle";
        }

        return roll switch { 0 => "stretch", 1 when !isCold => "wipe", 2 or 3 => "hips", < 7 => "look", _ => "stand" };
    }

    /// <summary>Sorteio estável de 0 a 11, que muda a cada <paramref name="seconds"/>; cada pessoa troca em um instante diferente.</summary>
    private int GestureRoll(Person person, double seconds) =>
        Sprites.Vary(person.Id, (int)((_clock / seconds) + (person.Id * 0.37)), 41, 12);

    /// <summary>Cada um fala na sua vez.</summary>
    private bool IsSpeaking(Person person) => Mathf.PosMod((_clock * 0.16) + (person.Id * 0.29), 1.0) <= 0.3;

    /// <summary>Lugar da pessoa parada mais próxima, com quem esta conversa; nulo se não há ninguém por perto.</summary>
    private Vector2? ChatPartnerOf(Person person)
    {
        if (!IsClose)
        {
            return null;
        }

        var at = _strides.GetValueOrDefault(person.Id).At;
        Vector2? nearest = null;
        var limit = ChatDistance;
        foreach (var (id, other) in _standing)
        {
            var distance = at.DistanceTo(other);
            if (id != person.Id && distance < limit)
            {
                (nearest, limit) = (other, distance);
            }
        }

        return nearest;
    }
}
