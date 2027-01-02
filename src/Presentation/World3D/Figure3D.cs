using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Presentation.Survival;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Uma pessoa: o corpo com ossos, a roupa de pele e o que ela tem nas mãos. Recebe a postura pelo nome e dobra joelhos e cotovelos
/// para as mãos e os pés chegarem aonde a postura manda.
/// </summary>
public partial class Figure3D : Node3D
{
    /// <summary>Altura de quem os modelos medem, e as medidas do corpo em relação a ela, iguais às de tools/art3d/people.py.</summary>
    public const float Height = 1.75f;
    private const float Hip = 0.515f;
    private const float Thigh = 0.24f;
    private const float Shin = 0.23f;
    private const float HipSide = 0.052f;

    /// <summary>Do pulso ao meio dos dedos fechados, em metros: para baixo e para o lado da palma.</summary>
    private const float GripReach = 0.112f;
    private const float GripDepth = 0.024f;
    private const float Arm = 0.165f;

    /// <summary>Passos inteiros por segundo de quem anda e de quem corre no tempo acelerado.</summary>
    private const float CalmPace = 1.05f;
    private const float FastestPace = 2.5f;

    private static readonly string[] BoneNames =
    [
        "hips", "chest", "head", "arm_r", "arm_l", "forearm_r", "forearm_l", "hand_r", "hand_l", "thigh_r", "thigh_l", "shin_r", "shin_l", "foot_r", "foot_l",
        "fingers_r", "fingers_l", "tips_r", "tips_l", "thumb_r", "thumb_l",
    ];

    private readonly int[] _bones = new int[BoneNames.Length];
    private readonly MeshInstance3D _load = new() { Visible = false };
    private readonly MeshInstance3D _tool = new() { Visible = false };
    private readonly MeshInstance3D _cane = new() { Visible = false };
    private readonly MeshInstance3D _bandage = new() { Name = "Bandage", Visible = false };
    private Skeleton3D _skeleton = null!;
    private bool _isLame;
    private Node3D? _coat;
    private float _tuck = -1f;
    private float _belly = -1f;
    private bool _isWoman;
    private float _size = 1f;
    private LifeStage _stage = LifeStage.Adult;
    private readonly List<MeshInstance3D> _parts = [];
    private readonly Vector3[] _fingers = new Vector3[6];
    private readonly float[] _curl = [0.3f, 0.3f];
    private int _look;

    /// <summary>De 0, andando, a 1, parado.</summary>
    private float _still = 1f;
    private float _shoulder;
    private Pose3D _pose;
    private bool _hasPose;
    private float _phase;
    private float _yaw;
    private Vector3 _last;
    private double _breath;
    private string? _loadName;
    private string? _toolName;

    /// <summary>Lugar da mão direita, no mundo.</summary>
    public Vector3 Hand { get; private set; }

    /// <summary>Ponta do que a mão aponta, a <paramref name="reach"/> metros dela.</summary>
    public Vector3 TipOf(float reach) => GlobalTransform * (_tool.Transform * new Vector3(0, 0, reach));

    public static Figure3D Create(int look)
    {
        var figure = new Figure3D { _look = look };
        var body = Models3D.Scene($"person_{look}").Instantiate<Node3D>();
        figure.AddChild(body);
        figure._skeleton = body.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
        figure._parts.AddRange(body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>());
        figure.Dress();

        for (var i = 0; i < BoneNames.Length; i++)
        {
            figure._bones[i] = figure._skeleton.FindBone(BoneNames[i]);
        }

        for (var i = 0; i < figure._fingers.Length; i++)
        {
            // Dedos e polegar, a partir do pulso.
            figure._fingers[i] = figure._skeleton.GetBoneRest(figure._bones[15 + i]).Origin - figure._skeleton.GetBoneRest(figure._bones[7 + (i % 2)]).Origin;
        }

        // O ombro do modelo diz a largura da pessoa.
        figure._shoulder = Mathf.Abs(figure._skeleton.GetBoneRest(figure._bones[3]).Origin.X) / Height;
        figure._isWoman = look % 2 == 1;
        figure._phase = look * 0.37f;
        figure.AddChild(figure._load);
        figure.AddChild(figure._tool);
        figure.AddChild(figure._cane);
        figure.AddChild(figure._bandage);
        return figure;
    }

    /// <summary>Tamanho e fase da vida: a criança tem a cabeça maior para o corpo; o idoso, cabelo branco, costas curvas e bengala.</summary>
    public void SetAge(float size, LifeStage stage)
    {
        _size = size;
        if (stage == _stage)
        {
            return;
        }

        _stage = stage;
        Dress();
    }

    /// <summary>Materiais e rosto da fase da vida: o modelo traz as formas de idoso e de criança.</summary>
    private void Dress()
    {
        var stage = _stage switch { LifeStage.Child => 1, LifeStage.Elder => 2, _ => 0 };
        foreach (var part in _parts)
        {
            for (var i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            {
                part.SetSurfaceOverrideMaterial(i, Models3D.OfBody(part.Mesh.SurfaceGetMaterial(i).ResourceName, _look, stage));
            }

            foreach (var (shape, isOn) in new[] { ("elder", stage == 2), ("child", stage == 1) })
            {
                if (part.FindBlendShapeByName(shape) is >= 0 and var index)
                {
                    part.SetBlendShapeValue(index, isOn ? 1f : 0f);
                }
            }
        }
    }

    /// <summary>A barriga da gravidez, de 0 a 1. Só os modelos de mulher têm a forma.</summary>
    public void SetExpecting(float progress)
    {
        var belly = Mathf.Snapped(progress, 0.02f);
        if (belly == _belly)
        {
            return;
        }

        _belly = belly;
        foreach (var part in _parts)
        {
            if (part.FindBlendShapeByName("expecting") is >= 0 and var index)
            {
                part.SetBlendShapeValue(index, belly);
            }
        }
    }

    /// <summary>O pano no braço de quem se machucou; o ferimento grave deixa a pessoa manca, com um apoio na mão.</summary>
    public void SetWound(Wound? wound)
    {
        _isLame = wound is { IsGrave: true };
        _bandage.Visible = wound is not null;
        if (_bandage.Visible)
        {
            _bandage.Mesh ??= Bandage;
        }
    }

    private static readonly CylinderMesh Bandage = new()
    {
        TopRadius = 0.058f,
        BottomRadius = 0.05f,
        Height = 0.12f,
        RadialSegments = 12,
        Rings = 1,
        Material = new StandardMaterial3D { AlbedoColor = new Color("d9d0bd"), Roughness = 0.95f },
    };

    public void SetCoat(bool hasCoat)
    {
        var isNew = _coat is null;
        if (hasCoat && _coat is null)
        {
            var scene = Models3D.Scene(_isWoman ? "coat_woman" : "coat_man").Instantiate();
            var source = scene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToList();
            _coat = new Node3D();
            _skeleton.AddChild(_coat);
            foreach (var part in source)
            {
                var copy = new MeshInstance3D { Mesh = part.Mesh, Skin = part.Skin };
                _coat.AddChild(copy);
                copy.Skeleton = copy.GetPathTo(_skeleton);
                _parts.Add(copy);
            }

            scene.Free();
            Dress();
        }

        // A roupa que acabou de vestir ainda não tem a forma da barriga.
        if (isNew && _coat is not null)
        {
            var belly = Mathf.Max(_belly, 0f);
            _belly = -1f;
            SetExpecting(belly);
        }

        if (_coat is not null && (isNew || _coat.Visible != hasCoat))
        {
            _coat.Visible = hasCoat;
            foreach (var part in _parts)
            {
                if (part.FindBlendShapeByName("tucked") is >= 0 and var index)
                {
                    part.SetBlendShapeValue(index, hasCoat ? 1f : 0f);
                }
            }
        }
    }

    /// <param name="place">Onde os pés pisam.</param>
    /// <param name="facing">Para onde a pessoa olha, no chão.</param>
    /// <param name="pose">Nome da postura; nas de andar vale só o jeito de segurar, e o passo vem da distância andada.</param>
    /// <param name="held">O que a pessoa leva.</param>
    /// <param name="seat">Altura do banco em que se senta.</param>
    public void Show(Vector3 place, Vector3 facing, string pose, string? held, float seat, double delta)
    {
        var step = (float)delta;
        var yaw = Mathf.Atan2(facing.X, facing.Z);
        var isNew = !_hasPose || place.DistanceSquaredTo(_last) > 25f;
        var turned = _yaw;
        _yaw = isNew ? yaw : Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-11f * step));
        turned = isNew ? 0f : Mathf.AngleDifference(turned, _yaw);
        var moved = isNew ? 0f : new Vector2(place.X - _last.X, place.Z - _last.Z).Length();
        _last = place;
        _breath += delta;

        var target = WalkGripOf(pose) is { } grip ? Walk(grip, moved, step) : PoseBook.Get(pose);
        Vary(ref target, WalkGripOf(pose) is not null);
        Work(ref target, pose);
        TurnFeet(ref target, pose, turned, step);
        _pose = isNew ? target : Pose3D.Mix(_pose, target, 1f - Mathf.Exp(-(WalkGripOf(pose) is null ? 13f : 20f) * step));
        _hasPose = true;
        _still = Mathf.MoveToward(_still, WalkGripOf(pose) is null ? 1f : 0f, step * 3f);
        if (_isLame && WalkGripOf(pose) is not null)
        {
            // Poupa o pé machucado: passo curto dele e o corpo cai para o outro lado.
            _pose.LeftFoot.X *= 0.55f;
            _pose.Sway += 0.022f;
        }

        if (_stage == LifeStage.Elder || _isLame)
        {
            LeanOnCane(pose);
        }
        else
        {
            _cane.Visible = false;
        }

        Transform = new Transform3D(new Basis(Vector3.Up, _yaw).Scaled(Vector3.One * _size), place + new Vector3(0, seat * _pose.Sit, 0));
        Bend(seat * _pose.Sit / (Height * _size));
        TuckCoat();
        ShowThings(pose, held);
        Grip(held, step);
    }

    /// <summary>O golpe de agora; nulo para quem não bate com uma ferramenta.</summary>
    public Swing? Swing { get; set; }

    /// <summary>O jeito de cada um, de -1 a 1: comprimento do passo, balanço dos braços, postura e ritmo de quem está parado.</summary>
    private readonly float[] _manner = new float[4];
    private int _mannerOf = -1;
    private BodyTone _tone = BodyTone.Of(Bearing.Calm);

    /// <summary>Quanto o quadril vai para a frente ou para trás, sobre uma perna ou outra.</summary>
    private float _shift;
    private float _pivot;
    private float _pivotStep;

    /// <summary>Cada pessoa anda do seu jeito, sempre o mesmo, e o humor e o cansaço mudam esse jeito aos poucos.</summary>
    public void SetManner(int person, Bearing bearing)
    {
        _tone = BodyTone.Mix(_tone, BodyTone.Of(bearing), 0.04f);
        if (person == _mannerOf)
        {
            return;
        }

        (_mannerOf, _tone) = (person, BodyTone.Of(bearing));
        for (var i = 0; i < _manner.Length; i++)
        {
            _manner[i] = (Mathf.PosMod((person * 0.61803f) + (i * 0.37f) + (person * i * 0.271f), 1f) * 2f) - 1f;
        }
    }

    /// <summary>O jeito de andar da pessoa. Nunca há dois passos iguais: o braço balança mais ou menos, e a carga se ajeita de vez em quando.</summary>
    private void AddManner(ref Pose3D pose, bool hasFreeHands)
    {
        pose.Lean += 0.016f * _manner[2];
        pose.Nod += 0.05f * _manner[2];
        pose.Sway *= 1f + (0.45f * _manner[1]);
        if (hasFreeHands)
        {
            var swing = (1f + (0.35f * _manner[1]) + (0.18f * Wander(0, 0.9f))) * _tone.Arms * (_stage == LifeStage.Child ? 1.25f : 1f);
            pose.RightHand.X = 0.02f + ((pose.RightHand.X - 0.02f) * swing);
            pose.LeftHand.X = 0.02f + ((pose.LeftHand.X - 0.02f) * swing);
            pose.RightHand.Z += _tone.Hands;
            pose.LeftHand.Z += _tone.Hands;
        }
        else
        {
            // Um tranco para cima, e a carga assenta de novo.
            var hitch = Mathf.Pow(Mathf.Max(0f, Wander(4, 0.5f)), 6f) * 0.045f;
            pose.RightHand.Z += hitch;
            pose.LeftHand.Z += hitch;
            pose.Lean -= hitch * 0.8f;
        }
    }

    /// <summary>
    /// O que muda de uma vez para a outra em qualquer gesto: as mãos não voltam ao mesmo ponto, e a cabeça se mexe um pouco.
    /// </summary>
    private void Vary(ref Pose3D pose, bool isWalking)
    {
        var share = isWalking ? 0.35f : 1f;
        pose.RightHand += new Vector3(Wander(0, 0.8f), Wander(1, 0.7f), Wander(2, 0.9f)) * 0.012f * share * (1f - pose.Sip);
        pose.LeftHand += new Vector3(Wander(3, 0.7f), Wander(4, 0.8f), Wander(5, 0.6f)) * 0.012f * share;
        pose.Look += 0.07f * Wander(6, 0.5f) * _tone.Glances;
        if (pose.Sit == 0f)
        {
            pose.Lean += _tone.Lean;
            pose.Crouch += Mathf.Max(0f, _tone.Lean) * 0.1f;
        }

        pose.Nod = Mathf.Min(pose.Nod + (_tone.Nod * (1f - pose.Sip)) + (0.025f * Wander(7, 0.6f)), Mathf.Max(pose.Nod, 0.6f));
        if (Swing is { IsPause: false } swing && !isWalking)
        {
            // Quem colhe, enche ou serve se abaixa ora mais, ora menos.
            pose.Lean += 0.03f * swing.Power;
            pose.RightHand.Y += 0.02f * swing.Side;
        }
    }

    /// <summary>Um número entre -1 e 1 que passeia sem se repetir; cada pessoa tem o seu.</summary>
    private float Wander(int kind, float pace)
    {
        var time = ((float)Mathf.PosMod(_breath, 4096.0) * pace) + (_manner[3] * 40f) + (kind * 17.3f);
        return (0.6f * Mathf.Sin(time * 1.31f)) + (0.4f * Mathf.Sin((time * 2.17f) + 1.7f));
    }

    private static bool IsStrikePose(string pose) => pose.StartsWith("hammer_", StringComparison.Ordinal) || pose.StartsWith("axe_", StringComparison.Ordinal)
        || pose.StartsWith("hoe_", StringComparison.Ordinal) || pose.StartsWith("pause_", StringComparison.Ordinal);

    /// <summary>
    /// O golpe no corpo todo: ao erguer, o peso vai para a perna de trás e o corpo cresce; ao bater, passa para a da frente e os joelhos cedem.
    /// </summary>
    private void Work(ref Pose3D target, string pose)
    {
        if (Swing is not { IsPause: false } swing || !IsStrikePose(pose))
        {
            _shift = Mathf.Lerp(_shift, 0f, 0.12f);
            return;
        }

        var raise = Mathf.SmoothStep(0f, 0.28f, swing.Stroke) * (1f - Mathf.SmoothStep(0.46f, 0.56f, swing.Stroke));
        var hit = Mathf.SmoothStep(0.46f, 0.60f, swing.Stroke) * (1f - Mathf.SmoothStep(0.72f, 1f, swing.Stroke));
        var wide = 1f + (0.35f * swing.Power);
        target.RightHand += new Vector3(-0.02f * raise, 0.022f * swing.Side * (raise + hit), 0.045f * raise * swing.Power);
        if (pose.StartsWith("hammer_", StringComparison.Ordinal))
        {
            // O braço livre faz contrapeso: sobe quando o martelo sobe e recua na batida.
            target.LeftHand += new Vector3((0.02f * raise) - (0.07f * hit), -0.03f * hit, (0.06f * raise) + (0.015f * hit)) * wide;
        }

        target.Lean += (0.045f * hit * wide) - (0.030f * raise * wide);
        target.Crouch += 0.024f * hit * wide;
        target.Sway = (0.010f * raise) - (0.012f * hit);
        target.Nod += 0.05f * raise;
        target.RightFoot += new Vector3(0, 0, 0.012f * hit);
        target.RightPitch += 0.22f * hit;
        _shift = Mathf.Lerp(_shift, ((0.032f * hit) - (0.026f * raise)) * wide, 0.35f);
    }

    /// <summary>Quem gira parado levanta um pé e depois o outro, em vez de rodar como um boneco em um pino.</summary>
    private void TurnFeet(ref Pose3D target, string pose, float turned, float step)
    {
        var speed = step > 0f && WalkGripOf(pose) is null && target.Sit == 0f ? Mathf.Abs(turned) / step : 0f;
        _pivot = Mathf.Lerp(_pivot, Mathf.Clamp(speed / 1.2f, 0f, 1f), 1f - Mathf.Exp(-(speed > 0.15f ? 14f : 5f) * step));
        _pivotStep = _pivot < 0.02f ? 0f : _pivotStep + (step * Mathf.Lerp(7f, 12f, _pivot));
        var lift = Mathf.Sin(_pivotStep) * 0.034f * _pivot;
        target.RightFoot.Z += Mathf.Max(lift, 0f);
        target.LeftFoot.Z += Mathf.Max(-lift, 0f);
        target.Sway -= lift * 0.35f;
    }

    /// <summary>Sentada ou agachada, a pessoa recolhe a barra do casaco.</summary>
    private void TuckCoat()
    {
        var tuck = Mathf.Snapped(Mathf.Max(_pose.Sit, Mathf.Clamp(_pose.Crouch * 5f, 0f, 1f)), 0.02f);
        if (_coat is not { Visible: true } || tuck == _tuck)
        {
            return;
        }

        _tuck = tuck;
        foreach (var part in _coat.GetChildren().OfType<MeshInstance3D>())
        {
            part.SetBlendShapeValue(0, tuck);
        }
    }

    /// <summary>Quanto cada mão se fecha: em volta de um cabo ou alça, por baixo de um cesto, ou solta.</summary>
    private void Grip(string? held, float step)
    {
        var isHandle = _toolName is not null || held is "bucket_full" or "bucket_empty" or "waterskin" or "pouch";
        var isBoth = _loadName is not null && !isHandle && held != "logs";
        var right = isHandle ? 1f : _loadName is not null ? 0.55f : _tone.Fist;
        var left = _cane.Visible ? 1f : isBoth ? 0.55f : _tone.Fist;
        var ease = 1f - Mathf.Exp(-12f * step);
        _curl[0] = Mathf.Lerp(_curl[0], right, ease);
        _curl[1] = Mathf.Lerp(_curl[1], left, ease);
    }

    /// <summary>Costas curvas, passo curto e a bengala na mão esquerda, se ela está livre e a pessoa, de pé.</summary>
    private void LeanOnCane(string pose)
    {
        var isWalking = WalkGripOf(pose) is not null;
        _cane.Visible = _pose.Sit < 0.1f && !pose.StartsWith("carry", StringComparison.Ordinal)
            && (isWalking || pose is "stand" or "look" or "nap" || pose.StartsWith("drink", StringComparison.Ordinal) || pose.StartsWith("eat", StringComparison.Ordinal));
        if (!_cane.Visible)
        {
            return;
        }

        // A bengala acompanha o pé direito.
        var foot = isWalking ? _pose.RightFoot : new Vector3(0.04f, 0, 0);
        var tip = new Vector3(foot.X + 0.1f, -0.17f, foot.Z * 0.6f);
        var hand = new Vector3((tip.X * 0.55f) + 0.06f, -0.16f, 0.5f + (tip.Z * 0.5f));
        _pose.LeftHand = hand;
        (_cane.Mesh, var up) = (Models3D.Get("cane"), InModel(hand - tip).Normalized());
        var side = up.Cross(Vector3.Back).Normalized();
        _cane.Transform = new Transform3D(new Basis(side, up, side.Cross(up)), InModel(tip));
    }

    /// <summary>Jeito de segurar das posturas de andar; nulo para as outras.</summary>
    private static string? WalkGripOf(string pose)
    {
        var cut = pose.LastIndexOf('_');
        return cut > 0 && char.IsDigit(pose[^1]) && pose[..cut] is "walk" or "run" or "carry" or "haul" or "shoulder" ? pose[..cut] : null;
    }

    private Pose3D Walk(string grip, float moved, float delta)
    {
        var stride = PoseBook.StrideLength * Height * _size;
        var speed = delta > 0f ? moved / delta : 0f;

        // Primeiro a passada se alonga; só depois as pernas aceleram.
        var reach = Mathf.Clamp(speed / (stride * CalmPace), 0.8f, 1.5f) * (1f + (0.08f * _manner[0])) * _tone.Stride;
        _phase += Mathf.Min(moved / (stride * reach), FastestPace * delta);
        var pose = PoseBook.Step(_phase, grip == "walk" ? "" : grip, reach);
        AddManner(ref pose, grip == "walk");
        return pose;
    }

    /// <summary>Do corpo, em relação à altura, para o espaço do modelo, em metros.</summary>
    private static Vector3 InModel(Vector3 point) => new Vector3(-point.Y, point.Z, point.X) * Height;

    private static Vector3 WayInModel(Vector3 way) => new(-way.Y, way.Z, way.X);

    private void Bend(float seat)
    {
        // Ninguém fica imóvel: respira, muda o peso de perna e olha em volta.
        var time = (float)_breath + (_manner[3] * 9f);
        var rest = _still * (1f - _pose.Sit);
        var breath = Mathf.Sin(time * 1.9f) * 0.004f;
        var lean = _pose.Lean + (_stage == LifeStage.Elder ? 0.055f : 0f);

        // Quem se abaixa ou se senta dobra também a bacia, e o quadril desce um pouco mais.
        var hip = new Vector3((-lean * 0.35f) + _shift - (0.04f * _pose.Sit), _pose.Sway + (rest * 0.007f * Mathf.Sin(time * 0.55f)), Hip - _pose.Crouch - (0.025f * Mathf.Clamp(_pose.Crouch * 12f, 0f, 1f)));
        var up = new Vector3(lean * 1.6f, 0, 1f).Normalized();
        var ahead = new Vector3(up.Z, 0, -up.X);
        Vector3 Spine(float front, float side, float height) => hip + (up * (height - Hip)) + (ahead * front) + new Vector3(0, side, 0);

        var trunk = new Basis(Vector3.Right, WayInModel(up), WayInModel(ahead));

        // Os ombros acompanham os braços, ao contrário do quadril.
        var twist = Mathf.Clamp((_pose.RightHand.X - _pose.LeftHand.X) * 0.35f, -0.25f, 0.25f) * (1f - _pose.Sit);
        var chest = trunk * new Basis(Vector3.Up, twist);

        // O lado do quadril sem apoio cai um pouco.
        SetBone(0, hip, trunk * new Basis(Vector3.Back, -_pose.Sway * 4f) * new Basis(Vector3.Up, -twist * 0.5f));
        SetBone(1, Spine(breath, 0, 0.6f), chest);
        // A cabeça cresce menos que o corpo.
        var headSize = Mathf.Lerp(1.42f, 1f, Mathf.Clamp(((_size / ColonyView.Stature) - 0.45f) / 0.5f, 0f, 1f));
        var glance = 0.2f * _still * Mathf.Sin(time * 0.31f) * Mathf.Sin((time * 0.83f) + 1f);
        var head = trunk * new Basis(Vector3.Up, glance - _pose.Look) * new Basis(Vector3.Right, _pose.Nod + (0.03f * _still * Mathf.Sin(time * 0.7f)));
        _skeleton.SetBonePoseScale(_bones[2], Vector3.One * headSize);
        SetBone(2, Spine(0, 0, 0.875f), head);
        var mouth = InModel(Spine(0, 0, 0.875f)) + (head * new Vector3(0, 0.016f, 0.099f) * Height * headSize);

        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? 1f : -1f;
            var hand = i == 0 ? _pose.RightHand : _pose.LeftHand;
            var turn = -twist * side * _shoulder;
            var shoulder = Spine(turn, side * _shoulder, 0.79f);
            var hint = new Vector3(-0.7f, side * 0.6f, -0.6f);
            var (elbow, wrist, back) = Joint(shoulder, hand, Arm, Arm, hint);
            var palm = Palm(i, elbow, wrist, back);

            // Para beber e comer, a mão se ajusta até a caneca ou a comida encostar na boca.
            for (var step = 0; step < 3 && i == 0 && _pose.Sip > 0.01f && _toolName is ("cup" or "food"); step++)
            {
                hand += FromModel(mouth - Lip(palm, HoldOf(palm, wrist, side))) * _pose.Sip;
                (elbow, wrist, back) = Joint(shoulder, hand, Arm, Arm, hint);
                palm = Palm(i, elbow, wrist, back);
            }

            SetBone(3 + i, shoulder, Limb(shoulder, elbow, -back));
            SetBone(5 + i, elbow, Limb(elbow, wrist, -back));
            SetBone(7 + i, wrist, palm);
            CurlFingers(i, wrist, palm);
            if (i == 1 && _bandage.Visible)
            {
                _bandage.Transform = new Transform3D(Limb(elbow, wrist, -back), InModel(elbow.Lerp(wrist, 0.55f)));
            }

            if (i == 0)
            {
                // Entre os dedos fechados e a palma.
                var hold = HoldOf(palm, wrist, side);
                _tool.Transform = new Transform3D(palm.Scaled(Vector3.One * ToolSize), hold);
                Hand = GlobalTransform * hold;
            }

            var foot = (i == 0 ? _pose.RightFoot : _pose.LeftFoot) - new Vector3(0, 0, seat);
            var start = hip + new Vector3(0, side * HipSide, 0);
            var (knee, ankle, front) = Joint(start, foot + new Vector3(-0.01f, 0, 0.05f), Thigh, Shin, new Vector3(1f, side * 0.12f, 0.15f));
            SetBone(9 + i, start, Limb(start, knee, front));
            SetBone(11 + i, knee, Limb(knee, ankle, front));

            var pitch = i == 0 ? _pose.RightPitch : _pose.LeftPitch;
            SetBone(13 + i, ankle, new Basis(Vector3.Right, pitch));
        }
    }

    /// <summary>Caneca e comida têm o tamanho da mão; os modelos vêm maiores, para aparecer no 2D.</summary>
    private float ToolSize => _toolName is "cup" or "food" ? 0.7f : 1f;

    private Basis Palm(int hand, Vector3 elbow, Vector3 wrist, Vector3 back)
    {
        var forearm = Limb(elbow, wrist, -back);
        return hand == 0 && _toolName is not null ? Aimed(forearm, WayInModel(_pose.Aim).Normalized()) : forearm;
    }

    private static Vector3 HoldOf(Basis palm, Vector3 wrist, float side) => InModel(wrist) + (palm * new Vector3(GripDepth * side, -GripReach, 0f));

    /// <summary>O ponto da caneca, a borda do lado do rosto, ou da comida que vai à boca.</summary>
    private Vector3 Lip(Basis palm, Vector3 hold)
    {
        var top = hold + (palm * new Vector3(0, 0, _toolName == "cup" ? 0.066f : 0.045f));
        var across = Vector3.Back - (palm.Z * palm.Z.Z);
        return _toolName == "cup" && across.LengthSquared() > 1e-4f ? top - (across.Normalized() * 0.05f) : top;
    }

    private static Vector3 FromModel(Vector3 point) => new Vector3(point.Z, -point.X, point.Y) / Height;

    /// <summary>Fecha os dedos em volta do que a mão segura; livres, ficam meio dobrados.</summary>
    private void CurlFingers(int hand, Vector3 wrist, Basis palm)
    {
        var inward = hand == 0 ? 1f : -1f;
        var bend = _curl[hand];
        var knuckles = palm * new Basis(Vector3.Back, inward * bend * 1.25f);
        var tips = knuckles * new Basis(Vector3.Back, inward * bend * 1.45f);
        var thumb = palm * new Basis(new Vector3(0.35f * inward, 0.35f, 1f).Normalized(), inward * bend * 0.55f);
        var at = InModel(wrist);
        var knuckle = at + (palm * _fingers[hand]);
        PutBone(15 + hand, knuckle, knuckles);
        PutBone(17 + hand, knuckle + (knuckles * (_fingers[2 + hand] - _fingers[hand])), tips);
        PutBone(19 + hand, at + (palm * _fingers[4 + hand]), thumb);
    }

    private void PutBone(int index, Vector3 inModel, Basis turn)
    {
        _skeleton.SetBonePosePosition(_bones[index], inModel);
        _skeleton.SetBonePoseRotation(_bones[index], turn.Orthonormalized().GetRotationQuaternion());
    }

    private void SetBone(int index, Vector3 place, Basis turn) => PutBone(index, InModel(place), turn);

    /// <summary>Joelho ou cotovelo entre dois pontos, dobrado para o lado indicado; devolve também esse lado.</summary>
    private static (Vector3 Middle, Vector3 End, Vector3 Side) Joint(Vector3 from, Vector3 to, float first, float second, Vector3 hint)
    {
        var line = to - from;
        var far = Mathf.Min(line.Length(), (first + second) * 0.999f);
        var along = line.Normalized();
        var x = ((first * first) - (second * second) + (far * far)) / (2f * far);
        var rise = Mathf.Sqrt(Mathf.Max(0f, (first * first) - (x * x)));
        var side = (hint - (along * hint.Dot(along))).Normalized();
        return (from + (along * x) + (side * rise), from + (along * far), side);
    }

    /// <summary>Osso que em repouso aponta para baixo, agora de um ponto a outro, com a frente para <paramref name="front"/>.</summary>
    private static Basis Limb(Vector3 from, Vector3 to, Vector3 front)
    {
        var y = -WayInModel(to - from).Normalized();
        var z = WayInModel(front);
        z = (z - (y * z.Dot(y))).Normalized();
        return new Basis(y.Cross(z), y, z);
    }

    /// <summary>Vira a mão para a ferramenta apontar para <paramref name="aim"/>, até onde um pulso vira; a lança se firma com as duas mãos e vira mais.</summary>
    private Basis Aimed(Basis forearm, Vector3 aim)
    {
        var limit = _toolName == "spear" ? 1.7f : 1.15f;
        var angle = forearm.Z.AngleTo(aim);
        var axis = forearm.Z.Cross(aim);
        return angle < 0.01f || axis.LengthSquared() < 1e-6f ? forearm : new Basis(axis.Normalized(), Mathf.Min(angle, limit)) * forearm;
    }

    /// <summary>Onde fica o que a pessoa leva, em relação à altura dela.</summary>
    private Vector3 HoldingPlaceOf(string item) => item switch
    {
        "logs" => new Vector3(_pose.Lean * 0.45f, _shoulder, 0.885f - _pose.Crouch),
        "bucket_full" or "bucket_empty" or "waterskin" or "pouch" => _pose.RightHand + new Vector3(0, -GripDepth / Height, -GripReach / Height),
        _ => (((_pose.RightHand + _pose.LeftHand) / 2f) + new Vector3(0.045f, 0, -0.01f)) with { Y = 0 },
    };

    private void ShowThings(string pose, string? held)
    {
        // O que se empunha gira com a mão; o que se carrega fica de pé.
        var isWielded = held is "axe" or "hammer" or "spear" or "rod" or "hoe" or "broom" or "torch";
        var tool = isWielded ? held : WalkGripOf(pose) is null ? PoseBook.ToolOf(pose) : null;
        if (isWielded)
        {
            _pose.Aim = held switch { "spear" => new(0.18f, 0, 1), "rod" => new(0.5f, 0, 1), "hoe" or "broom" or "torch" => new(0.35f, 0, 1), _ => new(1, 0, -0.35f) };
        }

        Put(_tool, ref _toolName, tool);
        Put(_load, ref _loadName, isWielded ? null : held);
        if (_loadName is null)
        {
            return;
        }

        _load.Position = InModel(HoldingPlaceOf(held!));
    }

    private static void Put(MeshInstance3D node, ref string? shown, string? name)
    {
        if (name == shown)
        {
            return;
        }

        shown = name;
        node.Visible = name is not null;
        if (name is not null)
        {
            node.Mesh = Models3D.Get($"held_{name}");
        }
    }
}
