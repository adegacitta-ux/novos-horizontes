using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Postura de um instante, em relação à altura da pessoa: X à frente, Y à direita e Z para cima. Duas posturas se misturam,
/// e o corpo passa de uma à outra sem saltos.
/// </summary>
public struct Pose3D
{
    public float Lean;
    public float Crouch;
    public float Look;
    public float Nod;
    public float Sit;
    public Vector3 RightHand;
    public Vector3 LeftHand;
    public Vector3 RightFoot;
    public Vector3 LeftFoot;

    /// <summary>Para onde aponta o que está na mão direita.</summary>
    public Vector3 Aim;

    public static Pose3D Mix(in Pose3D a, in Pose3D b, float t) => new()
    {
        Lean = Mathf.Lerp(a.Lean, b.Lean, t),
        Crouch = Mathf.Lerp(a.Crouch, b.Crouch, t),
        Look = Mathf.Lerp(a.Look, b.Look, t),
        Nod = Mathf.Lerp(a.Nod, b.Nod, t),
        Sit = Mathf.Lerp(a.Sit, b.Sit, t),
        RightHand = a.RightHand.Lerp(b.RightHand, t),
        LeftHand = a.LeftHand.Lerp(b.LeftHand, t),
        RightFoot = a.RightFoot.Lerp(b.RightFoot, t),
        LeftFoot = a.LeftFoot.Lerp(b.LeftFoot, t),
        Aim = a.Aim.Lerp(b.Aim, t),
    };
}

/// <summary>As posturas de data/world3d/poses.json, as mesmas de tools/art/render_people.py, e o andar, que é calculado.</summary>
public static class PoseBook
{
    private const string Path = "res://data/world3d/poses.json";

    private sealed record Entry(
        float Lean, float Crouch, float Look, float Nod, float[][] Hands, float[][] Feet, bool Sit = false, string? Tool = null, float[]? Aim = null, string? Load = null);

    private static readonly Dictionary<string, (Pose3D Pose, string? Tool)> Poses = Load();

    public static IEnumerable<string> Names => Poses.Keys;

    public static Pose3D Get(string name) => Poses[name].Pose;

    /// <summary>Ferramenta que a postura já traz na mão.</summary>
    public static string? ToolOf(string name) => Poses[name].Tool;

    /// <summary>
    /// Passo inteiro, de 0 a 1: um pé apoiado vai para trás enquanto o outro passa pelo ar. <paramref name="reach"/> alonga a passada
    /// de quem tem pressa. O pé apoiado recua na velocidade em que o corpo avança, e por isso não escorrega.
    /// </summary>
    public static Pose3D Step(float phase, string grip, float reach)
    {
        var swing = Mathf.Cos(Mathf.Tau * phase) * Mathf.Min(reach, 1.35f);
        var hurry = Mathf.Max(0f, reach - 1f);
        var pose = new Pose3D
        {
            RightFoot = Foot(phase, 1f, reach),
            LeftFoot = Foot(phase + 0.5f, -1f, reach),
            RightHand = new Vector3(0.02f - (0.15f * swing), 0.15f, 0.49f + (0.03f * Mathf.Abs(swing)) + (hurry * 0.12f)),
            LeftHand = new Vector3(0.02f + (0.15f * swing), -0.15f, 0.49f + (0.03f * Mathf.Abs(swing)) + (hurry * 0.12f)),
            Lean = 0.035f + (hurry * 0.09f),
            Crouch = 0.012f + (0.012f * Mathf.Cos(2f * Mathf.Tau * phase)) + (hurry * 0.03f),
            Aim = new Vector3(1, 0, -0.3f),
        };
        switch (grip)
        {
            case "run":
                // Corrida de criança: braços soltos, joelho alto.
                (pose.RightHand, pose.LeftHand) = (new(0.04f - (0.2f * swing), 0.17f, 0.62f), new(0.04f + (0.2f * swing), -0.17f, 0.62f));
                (pose.RightFoot.Z, pose.LeftFoot.Z, pose.Lean) = (pose.RightFoot.Z * 1.6f, pose.LeftFoot.Z * 1.6f, 0.09f);
                break;
            case "carry":
                (pose.RightHand, pose.LeftHand, pose.Lean) = (new(0.23f, 0.1f, 0.53f), new(0.23f, -0.1f, 0.53f), -0.02f);
                break;
            case "haul":
                (pose.RightHand, pose.Lean) = (new(0.03f - (0.03f * swing), 0.165f, 0.465f), 0.02f);
                break;
            case "shoulder":
                (pose.RightHand, pose.Lean) = (new(0.17f, 0.125f, 0.93f), 0.03f);
                break;
        }

        return pose;
    }

    /// <summary>Quanto o corpo avança em um passo inteiro, em relação à altura.</summary>
    public const float StrideLength = 0.76f;

    private static Vector3 Foot(float phase, float side, float reach)
    {
        var t = Mathf.PosMod(phase, 1f);
        if (t < 0.5f)
        {
            return new Vector3((0.19f - (0.76f * t)) * reach, side * 0.055f, 0);
        }

        var swing = (t - 0.5f) * 2f;
        return new Vector3(
            (-0.19f + (0.38f * Mathf.SmoothStep(0f, 1f, swing))) * reach, side * 0.055f, 0.075f * Mathf.Pow(Mathf.Sin(Mathf.Pi * swing), 1.2f) * reach);
    }

    private static Dictionary<string, (Pose3D, string?)> Load()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var poses = new Dictionary<string, (Pose3D, string?)>();
        foreach (var (name, entry) in JsonSerializer.Deserialize<Dictionary<string, Entry>>(FileAccess.GetFileAsString(Path), options)!)
        {
            poses[name] = (new Pose3D
            {
                Lean = entry.Lean,
                Crouch = entry.Crouch,
                Look = entry.Look,
                Nod = entry.Nod,
                Sit = entry.Sit ? 1f : 0f,
                RightHand = At(entry.Hands[0]),
                LeftHand = At(entry.Hands[1]),
                RightFoot = At(entry.Feet[0]),
                LeftFoot = At(entry.Feet[1]),
                Aim = entry.Aim is { } aim ? At(aim).Normalized() : new Vector3(1, 0, -0.3f).Normalized(),
            }, entry.Tool);
        }

        return poses;

        static Vector3 At(float[] point) => new(point[0], point[1], point[2]);
    }
}
