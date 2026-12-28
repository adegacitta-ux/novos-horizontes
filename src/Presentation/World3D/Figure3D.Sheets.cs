using System;
using System.Globalization;
using Godot;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Pessoas paradas em uma postura, para tools/art/render_sheets.py tirar delas os desenhos do mundo em 2D. O jogo não usa.
/// </summary>
public partial class Figure3D
{
    /// <summary>Uma pessoa para a folha de um grupo: people, elder, kid, child ou expecting.</summary>
    public static Figure3D ForSheet(int look, string group)
    {
        var figure = Create(look);
        var (size, stage) = group switch
        {
            "child" => (0.6f, LifeStage.Child),
            "kid" => (0.77f, LifeStage.Child),
            "elder" => (0.97f, LifeStage.Elder),
            _ => (1f, LifeStage.Adult),
        };
        figure.SetAge(size, stage);
        figure.SetExpecting(group == "expecting" ? 1f : 0f);
        return figure;
    }

    /// <summary>Um objeto do mundo, com os materiais do jogo, para a folha de desenhos dos painéis.</summary>
    public static MeshInstance3D PropForSheet(string name) => new() { Mesh = Models3D.Get(name) };

    /// <summary>
    /// Fica na postura, sem passar pelas anteriores. Nas de andar, o fim do nome é o instante do passo, em <paramref name="steps"/> partes.
    /// Devolve, no mundo, onde a pessoa segura o que leva: na mão, entre os braços e no ombro.
    /// </summary>
    public Vector3[] Freeze(Vector3 place, Vector3 facing, string pose, int steps, string load)
    {
        _yaw = Mathf.Atan2(facing.X, facing.Z);
        if (WalkGripOf(pose) is { } grip)
        {
            var phase = float.Parse(pose[(grip.Length + 1)..], CultureInfo.InvariantCulture) / steps;
            _pose = PoseBook.Step(phase, grip == "walk" ? "" : grip, 1f);
        }
        else
        {
            _pose = PoseBook.Get(pose);
        }

        if (_stage == LifeStage.Elder)
        {
            _pose.RightFoot.X *= 0.8f;
            _pose.LeftFoot.X *= 0.8f;
            LeanOnCane(pose);
        }

        Transform = new Transform3D(new Basis(Vector3.Up, _yaw).Scaled(Vector3.One * _size), place);
        ShowThings(pose, null);
        _curl[0] = _toolName is not null || load == "side" ? 1f : load == "arms" ? 0.55f : 0.3f;
        _curl[1] = _cane.Visible ? 1f : load == "arms" ? 0.55f : 0.3f;
        Bend(0f);
        TuckCoat();
        ShowThings(pose, null);
        return [Held("bucket_full"), Held("basket"), Held("logs")];

        Vector3 Held(string item) => Transform * InModel(HoldingPlaceOf(item));
    }
}
