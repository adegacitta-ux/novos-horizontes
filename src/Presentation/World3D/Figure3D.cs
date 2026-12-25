using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Uma pessoa: o corpo com ossos, a roupa de pele e o que ela tem nas mãos. Recebe a postura pelo nome e dobra joelhos e cotovelos
/// para as mãos e os pés chegarem aonde a postura manda.
/// </summary>
public partial class Figure3D : Node3D
{
    /// <summary>Altura de quem os modelos medem, e as medidas do corpo em relação a ela, iguais às de tools/art3d/people.py.</summary>
    public const float Height = 1.75f;
    private const float Hip = 0.49f;
    private const float Thigh = 0.225f;
    private const float Shin = 0.22f;
    private const float Arm = 0.165f;

    /// <summary>Passos inteiros por segundo de quem anda e de quem corre no tempo acelerado.</summary>
    private const float CalmPace = 1.05f;
    private const float FastestPace = 2.5f;

    private static readonly string[] BoneNames =
    [
        "hips", "chest", "head", "arm_r", "arm_l", "forearm_r", "forearm_l", "hand_r", "hand_l", "thigh_r", "thigh_l", "shin_r", "shin_l", "foot_r", "foot_l",
    ];

    private readonly int[] _bones = new int[BoneNames.Length];
    private readonly MeshInstance3D _load = new() { Visible = false };
    private readonly MeshInstance3D _tool = new() { Visible = false };
    private readonly MeshInstance3D _cane = new() { Visible = false };
    private Skeleton3D _skeleton = null!;
    private MeshInstance3D? _coat;
    private bool _isWoman;
    private float _size = 1f;
    private LifeStage _stage = LifeStage.Adult;
    private MeshInstance3D[] _parts = [];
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
        var figure = new Figure3D();
        var body = Models3D.Scene($"person_{look}").Instantiate<Node3D>();
        figure.AddChild(body);
        figure._skeleton = body.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
        figure._parts = [.. body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()];
        foreach (var part in figure._parts)
        {
            Models3D.Paint(part.Mesh);
            part.MaterialOverride = Models3D.Body;
        }

        for (var i = 0; i < BoneNames.Length; i++)
        {
            figure._bones[i] = figure._skeleton.FindBone(BoneNames[i]);
        }

        // O ombro do modelo diz a largura da pessoa.
        figure._shoulder = Mathf.Abs(figure._skeleton.GetBoneRest(figure._bones[3]).Origin.X) / Height;
        figure._isWoman = look % 2 == 1;
        figure._phase = look * 0.37f;
        figure.AddChild(figure._load);
        figure.AddChild(figure._tool);
        figure.AddChild(figure._cane);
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
        var paint = Models3D.Body;
        if (stage is LifeStage.Child or LifeStage.Elder)
        {
            paint = Models3D.OwnWorn();
            paint.SetShaderParameter("stage", stage == LifeStage.Child ? 1 : 2);
        }

        foreach (var part in _parts)
        {
            part.MaterialOverride = paint;
        }
    }

    public void SetCoat(bool hasCoat)
    {
        if (hasCoat && _coat is null)
        {
            var scene = Models3D.Scene(_isWoman ? "coat_woman" : "coat_man").Instantiate();
            var source = scene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().First();
            Models3D.Paint(source.Mesh);
            _coat = new MeshInstance3D { Mesh = source.Mesh, Skin = source.Skin, MaterialOverride = Models3D.Body };
            _skeleton.AddChild(_coat);
            _coat.Skeleton = _coat.GetPathTo(_skeleton);
            scene.Free();
        }

        if (_coat is not null)
        {
            _coat.Visible = hasCoat;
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
        _yaw = isNew ? yaw : Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-11f * step));
        var moved = isNew ? 0f : new Vector2(place.X - _last.X, place.Z - _last.Z).Length();
        _last = place;
        _breath += delta;

        var target = WalkGripOf(pose) is { } grip ? Walk(grip, moved, step) : PoseBook.Get(pose);
        _pose = isNew ? target : Pose3D.Mix(_pose, target, 1f - Mathf.Exp(-(WalkGripOf(pose) is null ? 13f : 20f) * step));
        _hasPose = true;
        if (_stage == LifeStage.Elder)
        {
            LeanOnCane(pose);
        }

        Transform = new Transform3D(new Basis(Vector3.Up, _yaw).Scaled(Vector3.One * _size), place + new Vector3(0, seat * _pose.Sit, 0));
        Bend(seat * _pose.Sit / (Height * _size));
        ShowThings(pose, held);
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
        var reach = Mathf.Clamp(speed / (stride * CalmPace), 0.8f, 1.5f);
        _phase += Mathf.Min(moved / (stride * reach), FastestPace * delta);
        return PoseBook.Step(_phase, grip == "walk" ? "" : grip, reach);
    }

    /// <summary>Do corpo, em relação à altura, para o espaço do modelo, em metros.</summary>
    private static Vector3 InModel(Vector3 point) => new Vector3(-point.Y, point.Z, point.X) * Height;

    private static Vector3 WayInModel(Vector3 way) => new(-way.Y, way.Z, way.X);

    private void Bend(float seat)
    {
        var breath = Mathf.Sin((float)_breath * 1.9f) * 0.004f;
        var lean = _pose.Lean + (_stage == LifeStage.Elder ? 0.055f : 0f);
        var hip = new Vector3((-lean * 0.35f) - (0.04f * _pose.Sit), 0, Hip - _pose.Crouch);
        var up = new Vector3(lean * 1.6f, 0, 1f).Normalized();
        var ahead = new Vector3(up.Z, 0, -up.X);
        Vector3 Spine(float front, float side, float height) => hip + (up * (height - Hip)) + (ahead * front) + new Vector3(0, side, 0);

        var trunk = new Basis(Vector3.Right, WayInModel(up), WayInModel(ahead));

        // Os ombros acompanham os braços, ao contrário do quadril.
        var twist = Mathf.Clamp((_pose.RightHand.X - _pose.LeftHand.X) * 0.35f, -0.25f, 0.25f) * (1f - _pose.Sit);
        var chest = trunk * new Basis(Vector3.Up, twist);
        SetBone(0, hip, trunk * new Basis(Vector3.Up, -twist * 0.5f));
        SetBone(1, Spine(breath, 0, 0.6f), chest);
        // A cabeça cresce menos que o corpo.
        _skeleton.SetBonePoseScale(_bones[2], Vector3.One * Mathf.Lerp(1.42f, 1f, Mathf.Clamp((_size - 0.45f) / 0.5f, 0f, 1f)));
        SetBone(2, Spine(0, 0, 0.875f), trunk * new Basis(Vector3.Up, -_pose.Look) * new Basis(Vector3.Right, _pose.Nod));

        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? 1f : -1f;
            var hand = i == 0 ? _pose.RightHand : _pose.LeftHand;
            var turn = -twist * side * _shoulder;
            var shoulder = Spine(turn, side * _shoulder, 0.79f);
            var (elbow, wrist, back) = Joint(shoulder, hand, Arm, Arm, new Vector3(-0.7f, side * 0.6f, -0.6f));
            var forearm = Limb(elbow, wrist, -back);
            SetBone(3 + i, shoulder, Limb(shoulder, elbow, -back));
            SetBone(5 + i, elbow, forearm);
            var palm = i == 0 && _toolName is not null ? Aimed(forearm, WayInModel(_pose.Aim).Normalized()) : forearm;
            SetBone(7 + i, wrist, palm);
            if (i == 0)
            {
                // Entre os dedos fechados e a palma.
                var hold = InModel(wrist) + (palm * new Vector3(0.018f * side, -0.085f, 0.0f));
                _tool.Transform = new Transform3D(palm, hold);
                Hand = GlobalTransform * hold;
            }

            var foot = (i == 0 ? _pose.RightFoot : _pose.LeftFoot) - new Vector3(0, 0, seat);
            var start = hip + new Vector3(0, side * 0.05f, 0);
            var (knee, ankle, front) = Joint(start, foot + new Vector3(-0.01f, 0, 0.05f), Thigh, Shin, new Vector3(1f, side * 0.12f, 0.15f));
            SetBone(9 + i, start, Limb(start, knee, front));
            SetBone(11 + i, knee, Limb(knee, ankle, front));

            // No ar, a ponta do pé cai atrás e levanta à frente.
            var pitch = foot.Z + seat > 0.004f ? Mathf.Clamp(-foot.X * 2.4f, -0.35f, 0.75f) * Mathf.Min(1f, (foot.Z + seat) * 26f) : 0f;
            SetBone(13 + i, ankle, new Basis(Vector3.Right, pitch));
        }
    }

    private void SetBone(int index, Vector3 place, Basis turn)
    {
        _skeleton.SetBonePosePosition(_bones[index], InModel(place));
        _skeleton.SetBonePoseRotation(_bones[index], turn.Orthonormalized().GetRotationQuaternion());
    }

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

    /// <summary>Vira a mão para a ferramenta apontar para <paramref name="aim"/>, até onde um pulso vira.</summary>
    private static Basis Aimed(Basis forearm, Vector3 aim)
    {
        const float Limit = 1.15f;
        var angle = forearm.Z.AngleTo(aim);
        var axis = forearm.Z.Cross(aim);
        return angle < 0.01f || axis.LengthSquared() < 1e-6f ? forearm : new Basis(axis.Normalized(), Mathf.Min(angle, Limit)) * forearm;
    }

    private void ShowThings(string pose, string? held)
    {
        // O que se empunha gira com a mão; o que se carrega fica de pé.
        var isWielded = held is "axe" or "hammer" or "spear" or "rod";
        var tool = isWielded ? held : WalkGripOf(pose) is null ? PoseBook.ToolOf(pose) : null;
        if (isWielded)
        {
            _pose.Aim = held switch { "spear" => new(0.18f, 0, 1), "rod" => new(0.5f, 0, 1), _ => new(1, 0, -0.35f) };
        }

        Put(_tool, ref _toolName, tool);
        Put(_load, ref _loadName, isWielded ? null : held);
        if (_loadName is null)
        {
            return;
        }

        var place = held switch
        {
            "logs" => new Vector3(_pose.Lean * 0.45f, _shoulder, 0.885f - _pose.Crouch),
            "bucket_full" or "bucket_empty" or "waterskin" => _pose.RightHand + new Vector3(0, 0.005f, -0.045f),
            _ => (((_pose.RightHand + _pose.LeftHand) / 2f) + new Vector3(0.045f, 0, -0.01f)) with { Y = 0 },
        };
        _load.Position = InModel(place);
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
