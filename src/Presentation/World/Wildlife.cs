using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Como um bicho de enfeite aparece neste quadro.</summary>
/// <param name="At">Lugar em células.</param>
/// <param name="Height">Altura acima do chão ou da água, em metros.</param>
/// <param name="Way">Para onde ele olha, em células.</param>
/// <param name="Presence">De 0, fora de vista, a 1.</param>
/// <param name="Open">Nas borboletas, quanto as asas estão abertas.</param>
public readonly record struct Creature(CreatureKind Kind, string Model, Vector2 At, float Height, Vector2 Way, float Presence, float Open = 1f)
{
    /// <summary>Tamanho em relação ao desenho: só um pouco maior que o de verdade.</summary>
    public float Size => Kind switch { CreatureKind.Butterfly => 1f, CreatureKind.Fish => 0.5f, _ => 0.6f };
}

/// <summary>
/// Move os bichos de enfeite. O passeio sai só do relógio, sem guardar nada; o susto com quem chega perto é a única memória. Só
/// calcula os que estão à vista.
/// </summary>
public sealed class Wildlife
{
    /// <summary>A que distância, em células, alguém os assusta, e por quantos segundos ficam fora.</summary>
    private const float ScareReach = 1.7f;
    private const float CalmAfter = 7f;

    private static readonly string[] Butterflies = ["butterfly_a", "butterfly_b", "butterfly_c"];

    /// <summary>Lugar de cada um no bando, para ninguém ficar em cima de ninguém.</summary>
    private static readonly Vector2[] FlockSpots = [new(0, 0), new(-0.34f, 0.26f), new(0.3f, 0.34f), new(0.36f, -0.3f), new(-0.3f, -0.34f)];

    private readonly Dictionary<(CreatureKind Kind, int Seed, int Mate), Fear> _fears = [];
    private readonly List<Creature> _shown = [];
    private readonly List<Vector2> _people = [];

    private struct Fear
    {
        /// <summary>De 0, tranquilo, a 1, já longe.</summary>
        public float Away;
        public float CalmAt;
    }

    public IReadOnlyList<Creature> Shown => _shown;

    public void Clear()
    {
        _shown.Clear();
        _fears.Clear();
    }

    /// <param name="knownAt">Quanto aquele ponto da ilha já aparece: na parte coberta não se vê bicho nenhum.</param>
    public void Refresh(Landscape landscape, Colony colony, IEnumerable<Person> people, Func<Vector2, bool> isSeen, Func<Vector2, float> knownAt, float time, float delta)
    {
        _shown.Clear();
        _people.Clear();
        foreach (var person in people)
        {
            _people.Add(new Vector2(person.Position.X, person.Position.Y));
        }

        foreach (var dweller in landscape.Dwellers)
        {
            var key = (dweller.Kind, dweller.Seed, dweller.Mate);
            if (!isSeen(new Vector2(dweller.Home.X, dweller.Home.Y)))
            {
                // Fora da tela o susto é esquecido, e o bicho já está lá quando a câmera volta.
                _fears.Remove(key);
                continue;
            }

            var isOut = IsOut(dweller.Kind, colony);
            if (!_fears.TryGetValue(key, out var fear))
            {
                fear.Away = isOut ? 0f : 1f;
            }

            if (Show(dweller, time, 0f) is { } calm)
            {
                if (CanScare(dweller.Kind) && IsNearSomeone(calm.At))
                {
                    fear.CalmAt = time + CalmAfter;
                }

                var target = isOut && time >= fear.CalmAt ? 0f : 1f;
                fear.Away = Mathf.MoveToward(fear.Away, target, delta / (target > 0f ? 1.5f : 2.6f));
                _fears[key] = fear;
                // Patos não desaparecem quando se assustam: continuam visíveis enquanto nadam para longe.
                if ((fear.Away < 1f || dweller.Kind == CreatureKind.Duck) && Show(dweller, time, fear.Away) is { } creature && knownAt(creature.At) is > 0f and var known)
                {
                    _shown.Add(creature with { Presence = creature.Presence * known });
                }
            }
        }
    }

    /// <summary>Se esta é a hora, a estação e o tempo de cada um.</summary>
    private static bool IsOut(CreatureKind kind, Colony colony)
    {
        var isCold = colony.Season == Season.Winter;
        var isFair = !colony.IsNight && !colony.IsRaining;
        return kind switch
        {
            CreatureKind.Wader or CreatureKind.Songbird => isFair,
            CreatureKind.Butterfly => isFair && colony.Season is Season.Spring or Season.Summer,
            CreatureKind.Duck => !colony.IsNight,
            CreatureKind.Crab or CreatureKind.Frog => !isCold,
            _ => true,
        };
    }

    private static bool CanScare(CreatureKind kind) => kind is CreatureKind.Crab or CreatureKind.Wader or CreatureKind.Songbird or CreatureKind.Duck or CreatureKind.Frog;

    private Vector2 AwayFromPeople(Vector2 at)
    {
        var nearest = Vector2.Zero;
        var distance = float.MaxValue;
        foreach (var person in _people)
        {
            var offset = at - person;
            var squared = offset.LengthSquared();
            if (squared < distance)
            {
                nearest = offset;
                distance = squared;
            }
        }

        return nearest.LengthSquared() > 0.0001f ? nearest.Normalized() : Vector2.Right;
    }

    private bool IsNearSomeone(Vector2 at)
    {
        foreach (var person in _people)
        {
            if (person.DistanceSquaredTo(at) < ScareReach * ScareReach)
            {
                return true;
            }
        }

        return false;
    }

    private static Creature? Show(Dweller dweller, float time, float away) => dweller.Kind switch
    {
        CreatureKind.Crab => Crab(dweller, time, away),
        CreatureKind.Wader => Wader(dweller, time, away),
        CreatureKind.Songbird => Songbird(dweller, time, away),
        CreatureKind.Butterfly => Butterfly(dweller, time, away),
        CreatureKind.Duck => Duck(dweller, time, away),
        CreatureKind.Frog => Frog(dweller, time, away),
        _ => Fish(dweller, time),
    };

    /// <summary>Um trecho do passeio: vai de uma parada à seguinte e fica nela até o próximo.</summary>
    /// <param name="Part">Quanto do caminho já andou, de 0 a 1.</param>
    /// <param name="Idle">Segundos parado, ou zero andando.</param>
    private readonly record struct Stroll(Vector2 At, Vector2 Way, float Length, float Part, float Idle, int Turn)
    {
        public bool IsMoving => Part < 1f && Length > 0.01f;
    }

    private static Stroll StrollOf(Dweller dweller, float time, float period, float speed, float spread)
    {
        var clock = time + (dweller.Seed % 997 * 0.37f);
        var turn = Mathf.FloorToInt(clock / period);
        var spent = clock - (turn * period);
        var (from, to, before) = (Stop(turn), Stop(turn + 1), Stop(turn - 1));
        var length = from.DistanceTo(to);

        // O mais longo dos passeios ainda acaba antes do trecho seguinte.
        var lasts = Mathf.Clamp(length / speed, 0.2f, period * 0.9f);
        var part = Mathf.Min(1f, spent / lasts);
        var way = length > 0.01f ? (to - from) / length : (from - before).LengthSquared() > 0.0001f ? (from - before).Normalized() : Vector2.Right;
        return new Stroll(from.Lerp(to, part), way, length, part, Mathf.Max(0f, spent - lasts), turn);

        Vector2 Stop(int index)
        {
            var cell = dweller.Range[Sprites.Vary(dweller.Seed, index, 270, dweller.Range.Count)];
            return new Vector2(cell.X, cell.Y) + (new Vector2(
                Sprites.Vary(dweller.Seed, index, 271, 101) - 50, Sprites.Vary(dweller.Seed, index, 272, 101) - 50) / 50f * spread);
        }
    }

    /// <summary>Corre de lado, para de repente e, com gente perto, some no buraco.</summary>
    private static Creature Crab(Dweller dweller, float time, float away)
    {
        var stroll = StrollOf(dweller, time, 5.5f, 1.1f, 0.3f);
        var legs = stroll.IsMoving && Mathf.PosMod(time * 9f, 1f) > 0.5f ? 1 : 0;
        return new Creature(CreatureKind.Crab, $"crab_{legs}", stroll.At, 0f, stroll.Way, 1f - away);
    }

    /// <summary>O bando anda junto pela beira do mar e bica a areia nas paradas.</summary>
    private static Creature Wader(Dweller dweller, float time, float away)
    {
        var own = time - (dweller.Mate * 0.5f);
        var stroll = StrollOf(dweller, own, 9f, 0.55f, 0.1f);
        var at = stroll.At + FlockSpots[dweller.Mate % FlockSpots.Length];
        if (away > 0f)
        {
            return Fly(dweller, "wader", at, time, away, 1f);
        }

        var isPecking = Mathf.PosMod((stroll.Idle * 0.8f) + (dweller.Mate * 0.3f), 1f) < 0.4f;
        var pose = stroll.IsMoving ? Mathf.PosMod(own * 3.4f, 1f) > 0.5f ? "step" : "stand" : isPecking ? "peck" : "stand";
        return new Creature(CreatureKind.Wader, $"wader_{pose}", at, 0f, stroll.Way, 1f);
    }

    /// <summary>Cisca no chão da mata e voa baixo até outra parada.</summary>
    private static Creature Songbird(Dweller dweller, float time, float away)
    {
        var stroll = StrollOf(dweller, time, 7.5f, 2.6f, 0.32f);
        if (away > 0f)
        {
            return Fly(dweller, "songbird", stroll.At, time, away, 0.8f);
        }

        if (stroll.IsMoving)
        {
            var rise = Mathf.Sin(stroll.Part * Mathf.Pi) * Mathf.Min(1.5f, 0.25f + (stroll.Length * 0.35f));
            return new Creature(CreatureKind.Songbird, $"songbird_fly_{Beat(time, 10f)}", stroll.At, rise, stroll.Way, 1f);
        }

        var isPecking = Mathf.PosMod(stroll.Idle * 0.9f, 1f) < 0.35f && Sprites.Vary(dweller.Seed, (int)stroll.Idle, 273, 3) > 0;
        return new Creature(CreatureKind.Songbird, isPecking ? "songbird_peck" : "songbird_stand", stroll.At, 0f, stroll.Way, 1f);
    }

    /// <summary>Levanta voo para longe; é o mesmo caminho, ao contrário, quando volta.</summary>
    private static Creature Fly(Dweller dweller, string name, Vector2 from, float time, float away, float size)
    {
        var way = Vector2.Right.Rotated(Sprites.Vary(dweller.Seed, 0, 274, 628) / 100f);
        var gone = away * away;
        return new Creature(
            dweller.Kind, $"{name}_fly_{Beat(time + (dweller.Mate * 0.07f), 7f)}", from + (way * gone * 6f), Mathf.Min(1f, away * 3f) * (0.4f + (gone * 5f)) * size, way,
            1f - Mathf.SmoothStep(0.65f, 1f, away));
    }

    private static int Beat(float time, float rate) => Mathf.PosMod(time * rate, 1f) < 0.5f ? 0 : 1;

    private static Creature Butterfly(Dweller dweller, float time, float away)
    {
        var own = time + (dweller.Seed % 211);
        var at = new Vector2(dweller.Home.X, dweller.Home.Y) + new Vector2(
            (Mathf.Sin(own * 0.43f) * 0.7f) + (Mathf.Sin(own * 1.1f) * 0.2f), (Mathf.Cos(own * 0.37f) * 0.7f) + (Mathf.Cos(own * 1.3f) * 0.2f));
        var way = new Vector2(Mathf.Cos(own * 0.43f) * 0.3f, -Mathf.Sin(own * 0.37f) * 0.26f);
        return new Creature(
            CreatureKind.Butterfly, Butterflies[dweller.Seed % Butterflies.Length], at, 0.75f + (0.25f * Mathf.Sin(own * 0.9f)) + (0.08f * Mathf.Sin(own * 4.3f)),
            way.LengthSquared() > 0.0001f ? way.Normalized() : Vector2.Right, 1f - away, 0.3f + (0.7f * Mathf.Abs(Mathf.Sin(own * 11f))));
    }

    private static Creature Duck(Dweller dweller, float time, float away)
    {
        var stroll = StrollOf(dweller, time - (dweller.Mate * 0.9f), 13f, 0.22f, 0.05f);
        var isDabbling = !stroll.IsMoving && Sprites.Vary(dweller.Seed + dweller.Mate, (int)(time / 2.6f), 275, 10) < 4;
        var bob = Mathf.Sin((time * 1.6f) + (dweller.Mate * 2f)) * 0.012f;
        var at = stroll.At + (FlockSpots[dweller.Mate % FlockSpots.Length] * 1.15f);
        var fleeWay = AwayFromPeople(at);
        // Afastam-se nadando, sem sumir nem abandonar a água. O movimento é gradual e o bando mantém alguma distância.
        if (away > 0.01f)
        {
            at += fleeWay * (away * 2.2f);
        }

        return new Creature(CreatureKind.Duck, isDabbling && away < 0.15f ? "duck_dabble" : "duck_swim", at, bob, away > 0.05f ? fleeWay : stroll.Way, 1f);
    }

    /// <summary>Quase sempre sentada; muda de lugar aos pulos e, com gente perto, pula na água.</summary>
    private static Creature Frog(Dweller dweller, float time, float away)
    {
        var stroll = StrollOf(dweller, time, 11f, 0.9f, 0.12f);

        // Senta-se na beira, do lado da água.
        var at = stroll.At + ((dweller.Escape - new Vector2(dweller.Home.X, dweller.Home.Y)) * 0.28f);
        if (away > 0f)
        {
            var leap = Mathf.Min(1f, away * 2.2f);
            return new Creature(
                CreatureKind.Frog, "frog_leap", at.Lerp(dweller.Escape, leap * 0.8f), Mathf.Sin(leap * Mathf.Pi) * 0.4f, (dweller.Escape - at).Normalized(), leap < 1f ? 1f : 0f);
        }

        var hop = Mathf.Sin(stroll.Part * Mathf.Pi * Mathf.Max(1, Mathf.RoundToInt(stroll.Length / 0.45f)));
        return stroll.IsMoving
            ? new Creature(CreatureKind.Frog, "frog_leap", at, Mathf.Abs(hop) * 0.22f, stroll.Way, 1f)
            : new Creature(CreatureKind.Frog, "frog_sit", at, 0f, stroll.Way, 1f);
    }

    /// <summary>Vulto que nada em roda logo abaixo da água.</summary>
    private static Creature Fish(Dweller dweller, float time)
    {
        var turn = (time * (0.32f + (dweller.Seed % 5 * 0.03f)) * (dweller.Mate % 2 == 0 ? 1f : -1f)) + (dweller.Mate * 2.4f);
        var wide = 0.2f + (dweller.Seed % 7 * 0.025f);
        var way = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn) * 0.8f) * (dweller.Mate % 2 == 0 ? 1f : -1f);
        return new Creature(
            CreatureKind.Fish, "fish", new Vector2(dweller.Home.X, dweller.Home.Y) + (new Vector2(Mathf.Cos(turn), Mathf.Sin(turn) * 0.8f) * wide), -0.08f, way.Normalized(), 1f);
    }
}
