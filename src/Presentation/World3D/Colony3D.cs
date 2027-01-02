using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.Survival;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Mata, construções, estoque, bichos e pessoas em 3D. O que cada pessoa faz e onde ela fica vem de <see cref="ColonyView"/>;
/// aqui só se escolhe a forma. Não altera o domínio.
/// </summary>
public partial class Colony3D : Node3D
{
    /// <summary>Metros por pixel de altura do plano do jogo.</summary>
    public const float PixelHeight = Ground3D.Cell / 39.2f;

    /// <summary>Folga do clique, em metros, a mesma ideia do 2D.</summary>
    private const float ClickSlack = 0.3f;

    /// <summary>Quanto o banco da roda levanta quem se senta nele.</summary>
    private const float BenchSeat = 0.3f;

    /// <summary>O mesmo para os troncos em volta da fogueira, mais baixos.</summary>
    private const float LogSeat = 0.24f;

    /// <summary>Pedra e lona são mais claras que o resto: aqui voltam ao tom certo.</summary>
    private static readonly Color Stone = new(0.82f, 0.79f, 0.74f);
    private static readonly Color Canvas = new(0.74f, 0.71f, 0.66f);

    /// <summary>Ponta da cumeeira sobre a entrada da barraca, a partir do meio dela.</summary>
    private static readonly Vector3 RidgeEnd = new(1.14f, 1.87f, 0);

    /// <summary>Começo do nome dos desenhos pintados nas placas; o resto é o ícone.</summary>
    private const string PaintedSign = "sign_";

    private static readonly Color[] LeafTones = [new("8a5a26"), new("a8742c"), new("6e3f1e")];

    /// <summary>Vulto de peixe de enfeite na lagoa.</summary>
    private static readonly Color Shadowy = new(0.3f, 0.5f, 0.52f);

    private static readonly Color Gold = new("d9b25a");

    private readonly PropBatch _props = new();
    private readonly PropBatch _air = new() { MeshOf = AirMesh, CastsShadow = false };
    private readonly Dictionary<int, Figure3D> _people = [];
    private readonly Dictionary<int, Beast> _beasts = [];

    /// <summary>Tochas de poste acesas agora; a luz seguinte é a da tocha do vigia.</summary>
    private int _litTorches;

    private readonly List<OmniLight3D> _lights = [];
    private readonly ImmediateMesh _threads = new();
    private readonly MeshInstance3D _ghost = new() { Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D[] _ghostBenches =
        [.. Colony.BenchSides.Select(_ => new MeshInstance3D { Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off })];
    private readonly StandardMaterial3D _ghostPaint = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    private readonly List<(Vector3 At, Sign3D Sign)> _signs = [];
    private readonly List<(GridPosition Cell, string Model)> _rocks = [];
    private Colony _colony = null!;
    private ColonyView _view = null!;
    private Ground3D _ground = null!;
    private float _night;
    private bool _castsFireShadow;

    /// <summary>Cada bicho, com o material que move só as patas dele.</summary>
    private sealed class Beast(MeshInstance3D node, ShaderMaterial paint, string model)
    {
        public MeshInstance3D Node { get; } = node;

        public ShaderMaterial Paint { get; } = paint;

        public string Model { get; } = model;

        public Vector3 Last { get; set; }

        public float Yaw { get; set; }

        public float Phase { get; set; }
    }

    /// <summary>Barras e avisos deste quadro, para quem desenha a tela por cima.</summary>
    public IReadOnlyList<(Vector3 At, Sign3D Sign)> Signs => _colony.IsOver ? [] : _signs;

    public override void _Ready()
    {
        AddChild(_props);
        AddChild(_air);
        AddChild(_ghost);
        AddChild(new MeshInstance3D
        {
            Mesh = _threads,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
        });
        _ghost.MaterialOverride = _ghostPaint;
        foreach (var bench in _ghostBenches)
        {
            bench.MaterialOverride = _ghostPaint;
            AddChild(bench);
        }

    }

    public void SetQuality(int quality)
    {
        _castsFireShadow = quality > 1;
        foreach (var light in _lights)
        {
            light.ShadowEnabled = _castsFireShadow;
        }
    }

    public void Show(Colony colony, ColonyView view, Ground3D ground)
    {
        (_colony, _view, _ground) = (colony, view, ground);
        foreach (var node in _people.Values.Cast<Node>().Concat(_beasts.Values.Select(b => b.Node)))
        {
            node.QueueFree();
        }

        _people.Clear();
        _beasts.Clear();
        _rocks.Clear();
        _rocks.AddRange(colony.Map.Positions()
            .Where(p => colony.Map.GetTerrain(p) == TerrainType.Rock && colony.NodeAt(p) is null)
            .Select(p => (Cell: p, Roll: Sprites.Vary(p.X, p.Y, 1, 10)))
            .Where(r => r.Roll < 7)
            .Select(r => (r.Cell, r.Roll < 4 ? "rock_large" : "rock_small")));
    }

    public void Refresh(float night, double delta)
    {
        _night = night;
        _signs.Clear();
        _threads.ClearSurfaces();
        PutNature();
        PutBuildings();
        PutCamp();
        PutBoats();
        PutBeasts((float)delta);
        PutCreatures();
        PutPeople(delta);
        PutFootprints();
        _props.Flush();
        _air.Flush();
    }

    /// <summary>Como ficaria a construção escolhida; nulo esconde.</summary>
    public void SetGhost(BuildingKind? kind, GridPosition cell, bool isAllowed)
    {
        _ghost.Visible = kind is not null;
        foreach (var (bench, side) in _ghostBenches.Zip(Colony.BenchSides))
        {
            bench.Visible = kind == BuildingKind.Benches;
            bench.Mesh = Models3D.Get("bench");
            bench.Transform = StandingBench(cell, side);
        }

        if (kind is { } value)
        {
            _ghost.Mesh = Models3D.Get(PenOf(value) is { } pen ? $"{pen}_back" : value == BuildingKind.Tent ? $"tent_{_view.TentLookOf(_colony.Founder)}" : value.ToString().ToLowerInvariant());
            _ghost.Transform = PropBatch.Standing(PenOf(value) is null ? _ground.At(cell) : PenCenter(cell), 0f);
            _ghostPaint.AlbedoColor = isAllowed ? new Color(0.55f, 0.95f, 0.6f, 0.5f) : new Color(1f, 0.35f, 0.3f, 0.5f);
        }
    }

    /// <summary>Seta sobre o lugar que o passo atual sugere.</summary>
    public void PutMarker(Vector3 tip) => _air.Put("marker", new Transform3D(Basis.Identity, tip + new Vector3(0, 0.12f + (0.28f * Mathf.Abs(Mathf.Sin((float)Time.GetTicksMsec() * 0.003f))), 0)), Gold);

    /// <summary>O que o raio toca antes do chão: pessoas, copas, paredes, pilhas e bichos também respondem ao clique.</summary>
    public (Pick Pick, float Far)? Hit(Vector3 from, Vector3 way, Predicate<Thing> isWanted) => Hit(from, way, isWanted, 0f);

    /// <summary>O mesmo com a folga, para o clique que passou perto.</summary>
    public (Pick Pick, float Far)? NearHit(Vector3 from, Vector3 way, Predicate<Thing> isWanted) =>
        Hit(from, way, t => ColonyView.HasSlack(t) && isWanted(t), ClickSlack);

    private (Pick Pick, float Far)? Hit(Vector3 from, Vector3 way, Predicate<Thing> isWanted, float slack)
    {
        (Pick Pick, float Far)? best = null;

        void Try(Pick pick, Vector3 foot, float radius, float height)
        {
            if (!isWanted(pick.Thing!.Value))
            {
                return;
            }

            // Distância do raio ao eixo de pé sobre o lugar.
            var flat = new Vector2(way.X, way.Z);
            var gap = new Vector2(foot.X - from.X, foot.Z - from.Z);
            if (flat.LengthSquared() < 1e-6f)
            {
                return;
            }

            var far = gap.Dot(flat) / flat.LengthSquared();
            var at = from + (way * far);
            if (far > 0f && new Vector2(at.X - foot.X, at.Z - foot.Z).Length() < radius + slack && at.Y > foot.Y - 0.1f && at.Y < foot.Y + height + slack && far < (best?.Far ?? float.MaxValue))
            {
                best = (pick, far);
            }
        }

        foreach (var (model, at, size, cell) in _view.LitterOnGround)
        {
            _props.Put(model, PropBatch.Standing(_ground.At(at), YawOf(cell), size));
        }

        foreach (var node in _colony.Nodes.Where(n => _view.SeenAt(n.Position) > 0f))
        {
            if (node.Kind == NodeKind.Tree && node.Amount > 0)
            {
                Try(PickOf(node), _ground.At(node.Position), 0.45f, node.Stage == TreeStage.Young ? 1.8f : 3.4f);
            }
            else if (node.Kind is NodeKind.BerryBush or NodeKind.Boulder)
            {
                Try(PickOf(node), _ground.At(node.Position), 0.7f, 0.9f);
            }
        }

        foreach (var building in _colony.Buildings.Where(b => PenOf(b.Kind) is null))
        {
            Try(ColonyView.PickOf(building), _ground.At(building.Position), building.Kind == BuildingKind.Torch ? 0.3f : 0.85f, building.Kind switch
            {
                BuildingKind.Storehouse => 3f,
                BuildingKind.Torch => 2.4f,
                BuildingKind.Tent => HeightOf(building) - 0.6f,
                BuildingKind.Market => 2.8f,
                BuildingKind.Workshop or BuildingKind.Bank => 3f,
                BuildingKind.Board => 3f,
                _ => 0.8f,
            });
        }

        foreach (var animal in _colony.Animals.Where(a => _beasts.ContainsKey(a.Id) && _view.PresenceOf(a) > 0f))
        {
            var pen = _colony.Buildings.FirstOrDefault(b => b.Id == animal.PenId);
            Try(pen is null ? new Pick(animal.Position, new Thing(ThingKind.Animal, animal.Id)) : ColonyView.PickOf(pen), _beasts[animal.Id].Node.Position, 0.5f, 0.9f);
        }

        if (_view.Arrival is not null)
        {
            return best;
        }

        Try(_view.CampPick, _ground.At(_colony.Camp), 0.6f, 0.8f);
        foreach (var (_, at) in _view.Goods)
        {
            Try(_view.OwnerOfGoods(at), _ground.At(at), 0.32f, 0.7f);
        }

        if (_view.Rack.Any())
        {
            Try(_view.RackPick, _ground.At(_view.Rack.First().At), 0.7f, 1.4f);
        }

        foreach (var figure in _view.Figures)
        {
            var person = figure.Person;
            Try(new Pick(person.Position, new Thing(ThingKind.Person, person.Id)), _ground.At(figure.At), 0.34f, person.IsAlive ? 1.8f * _view.BodyOf(person).Size : 0.8f);
        }

        if (_colony.Vow is { } vow)
        {
            Try(ColonyView.VowPick(vow), _ground.At(vow.Place), 0.4f, 1.1f);
        }

        if (_view.StreetSign is { } sign)
        {
            Try(_view.StreetPick, _ground.At(sign), 0.4f, 1.2f);
        }

        foreach (var (relic, _) in _view.Relics.Where(r => _view.SeenAt(r.Relic.Place) > 0f))
        {
            Try(ColonyView.RelicPick(relic), _ground.At(relic.Place), 0.5f, relic.Kind == DiscoveryKind.OldBoard ? 1.2f : 0.7f);
        }

        foreach (var (carcass, at, _, _) in _view.Game)
        {
            Try(ColonyView.GamePick(carcass), _ground.At(at), 0.5f, 0.5f);
        }

        if (_view.DenInSight is { } den)
        {
            Try(ColonyView.TrailPick(den), _ground.At(den), 0.8f, 0.9f);
        }

        for (var id = 0; id < 2; id++)
        {
            if ((id == 1 || _view.BoatModel is not null) && _view.BoatAt(id) is { } boat)
            {
                Try(_view.BoatPick(id), _ground.At(boat) with { Y = 0f }, 1.2f, 0.9f);
            }
        }

        return best;
    }

    private static Pick PickOf(ResourceNode node) => new(node.Position, new Thing(ThingKind.Node, node.Id));

    private static Mesh AirMesh(string name)
    {
        switch (name)
        {
            case "mote":
                return new QuadMesh { Size = Vector2.One, Material = new ShaderMaterial { Shader = Models3D.Shader("mote") } };
            case "flame":
                var fire = new ShaderMaterial { Shader = Models3D.Shader("flame") };
                fire.SetShaderParameter("noise", Models3D.Texture("noise"));
                return new QuadMesh { Size = Vector2.One, CenterOffset = new Vector3(0, 0.5f, 0), Material = fire };
            case "leaf":
                return new PrismMesh
                {
                    Size = new Vector3(0.10f, 0.006f, 0.16f),
                    Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f },
                };
            case "ring":
                return new TorusMesh { InnerRadius = 0.36f, OuterRadius = 0.40f, Rings = 40, RingSegments = 4, Material = Flat() };
            case "print":
                return new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 8, Rings = 4, Material = Flat() };
            case "marker":
                return new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0f, Height = 0.42f, RadialSegments = 14, Material = Flat() };
            case var sign when sign.StartsWith(PaintedSign, StringComparison.Ordinal):
                return new QuadMesh
                {
                    Size = Vector2.One * 0.26f,
                    Material = new StandardMaterial3D
                    {
                        AlbedoTexture = Sprites.Icon(sign[PaintedSign.Length..]),
                        AlbedoColor = new Color(0.9f, 0.85f, 0.76f),
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                        Roughness = 0.95f,
                    },
                };
            default:
                return Models3D.Get(name);
        }

        static StandardMaterial3D Flat() => new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
    }

    private void Mote(Vector3 at, float size, Color color) => _air.Put("mote", new Transform3D(Basis.FromScale(Vector3.One * size), at), color);

    /// <summary>A mata não fica em fila: cada planta se afasta um pouco do meio da célula.</summary>
    private Vector3 Scatter(GridPosition cell, float amount) => _ground.OnGround(
        (cell.X * Ground3D.Cell) + (((Sprites.Vary(cell.X, cell.Y, 2, 101) / 50f) - 1f) * amount),
        (cell.Y * Ground3D.Cell) + (((Sprites.Vary(cell.X, cell.Y, 3, 101) / 50f) - 1f) * amount));

    private static float YawOf(GridPosition cell) => Sprites.Vary(cell.X, cell.Y, 6, 360) * Mathf.Pi / 180f;

    private void PutNature()
    {
        foreach (var (cell, model) in _rocks.Where(r => _view.SeenAt(r.Cell) > 0f))
        {
            var size = 1.05f + (Sprites.Vary(cell.X, cell.Y, 9, 90) / 100f);
            _props.Put(model, PropBatch.Standing(Scatter(cell, 0.4f) - new Vector3(0, 0.25f, 0), YawOf(cell), size), Stone);
        }

        foreach (var mark in _view.Landmarks)
        {
            // Aqui as pedras têm altura de verdade: a de baixo entra um pouco no chão.
            var size = mark.Size * 1.25f;
            var foot = _ground.At(mark.At);
            var isWading = foot.Y < 0f;
            size *= isWading ? 1.5f : 1f;
            _props.Put(mark.Model, PropBatch.Standing(foot + new Vector3(0, (mark.Raise * PixelHeight) - (isWading ? 0f : size * 0.12f), 0), YawOf(mark.Cell) + (mark.Size * 40f), size), Stone);
        }

        foreach (var node in _colony.Nodes.Where(n => _view.SeenAt(n.Position) > 0f))
        {
            switch (node.Kind)
            {
                case NodeKind.Tree:
                    PutTree(node, Foliage.StageOf(_colony, node.Position));
                    break;
                case NodeKind.BerryBush:
                    PutBush(node, Foliage.StageOf(_colony, node.Position));
                    break;
                case NodeKind.Boulder:
                    var left = (float)node.Amount / _colony.Rules.Nodes[node.Kind].Capacity;
                    _props.Put(left > 0.5f ? "rock_large" : left > 0 ? "rock_small" : "pebbles", PropBatch.Standing(Scatter(node.Position, 0.15f), YawOf(node.Position), left > 0.5f ? 0.95f : 1.05f), Stone);
                    break;
                case NodeKind.FishSpot:
                    PutShoal(node);
                    break;
                default:
                    break;
            }
        }
    }

    private void PutTree(ResourceNode node, string season)
    {
        var at = Scatter(node.Position, 0.2f);
        var yaw = YawOf(node.Position);
        if (node.Stage == TreeStage.Stump)
        {
            _props.Put("stump", PropBatch.Standing(at, yaw, 1.1f));
            return;
        }

        if (node.Stage == TreeStage.Seedling)
        {
            // A muda plantada fica ao lado do toco; a que nasce sozinha, em chão limpo.
            if (node.IsPlanted)
            {
                _props.Put("stump", PropBatch.Standing(at, yaw, 1.1f));
            }

            _props.Put("sapling", PropBatch.Standing(at + (node.IsPlanted ? new Vector3(0.45f, 0, 0.1f) : Vector3.Zero), yaw, 1.5f));
            return;
        }

        var kind = Sprites.Vary(node.Position.X, node.Position.Y, 7, 10) switch { < 4 => "pine_a", < 7 => "pine_b", < 9 => $"oak_a{season}", _ => $"oak_b{season}" };

        // A árvore encolhe conforme a madeira é retirada; a jovem ainda é bem menor.
        var fullness = (float)node.Amount / _colony.CapacityOf(node);
        var growth = node.Stage == TreeStage.Young ? ColonyView.YoungSize : Mathf.Lerp(0.66f, 1f, fullness);
        var size = ColonyView.TreeSize * (0.82f + (Sprites.Vary(node.Position.X, node.Position.Y, 4, 36) / 100f)) * growth;
        var tone = 0.86f + (Sprites.Vary(node.Position.X, node.Position.Y, 8, 28) / 100f);
        // Cresce mais para cima que para os lados: a copa não toma a trilha nem esconde quem passa.
        var width = node.Stage == TreeStage.Young ? 0.7f : 0.88f;
        _props.Put(kind, PropBatch.Standing(at, yaw, size).ScaledLocal(new Vector3(width, 1f, width)), new Color(tone, tone, tone * 0.98f));
        if (_view.IsNearEnough && kind.EndsWith("_autumn", StringComparison.Ordinal))
        {
            PutFallingLeaves(node.Id, at, size);
        }
    }

    /// <summary>Folhas que se soltam dos carvalhos, vão com o vento e descansam um pouco no chão.</summary>
    private void PutFallingLeaves(int treeId, Vector3 tree, float size)
    {
        var time = (float)_view.Clock;
        for (var i = 0; i < 6; i++)
        {
            var fall = Mathf.PosMod((time * 0.075f) + (i * 0.171f) + (treeId * 0.17f), 1f);
            var turn = (i * 2.4f) + treeId;
            var way = Mathf.Min(1f, fall / 0.8f);
            var start = tree + (new Vector3(Mathf.Cos(turn) * 1.5f, 3.3f, Mathf.Sin(turn) * 1.5f) * size);
            var x = start.X + (way * 1.7f) + (Mathf.Sin((way * 9f) + i) * 0.3f);
            var z = start.Z + (way * 0.6f) + (Mathf.Cos((way * 7f) + i) * 0.3f);
            var floor = _ground.OnGround(x, z, 0.03f);
            var spin = way < 1f ? new Basis(new Vector3(0.6f, 0.5f, 0.6f).Normalized(), (time * 3.2f) + turn) : new Basis(Vector3.Up, turn);
            var fade = Mathf.Min(1f, Mathf.Min(fall * 12f, (1f - fall) * 12f));
            _air.Put("leaf", new Transform3D(spin.Scaled(Vector3.One * fade), new Vector3(x, Mathf.Lerp(start.Y, floor.Y, way), z)), LeafTones[i % LeafTones.Length]);
        }
    }

    private void PutBush(ResourceNode node, string season)
    {
        var at = _ground.At(node.Position);
        var yaw = YawOf(node.Position);
        _props.Put($"bush{season}", PropBatch.Standing(at, yaw));
        for (var i = 0; i < node.Amount && _view.IsNearEnough; i++)
        {
            // As frutas ficam por fora da folhagem, todas à vista.
            var around = Sprites.Vary(node.Id, i, 5, 360) * Mathf.Pi / 180f;
            var high = 0.2f + (Sprites.Vary(node.Id, i, 6, 100) * 0.004f);
            var wide = Mathf.Lerp(0.5f, 0.28f, Mathf.Clamp((high - 0.35f) / 0.45f, 0f, 1f));
            _props.Put("berry", PropBatch.Standing(at + new Vector3(Mathf.Cos(around) * wide, high, Mathf.Sin(around) * wide), around, 0.62f));
        }

        if (!_view.IsNearEnough || _colony.IsRaining || !_colony.IsNight || _colony.Season is not (Season.Spring or Season.Summer))
        {
            return;
        }

        for (var i = 0; i < Sprites.Vary(node.Id, 1, 51, 4); i++)
        {
            var time = (float)_view.Clock + (Sprites.Vary(node.Id, i, 52, 100) * 0.7f);
            var place = at + new Vector3(Mathf.Sin(time * 0.43f) * 1.3f, 0.9f + (Mathf.Sin(time * 0.9f) * 0.4f), Mathf.Cos(time * 0.37f) * 1.3f);
            Mote(place, 0.09f, new Color(1f, 1f, 0.45f, Mathf.Max(0f, Mathf.Sin(time * 1.9f))));
        }
    }

    /// <summary>Peixes logo abaixo da água, nadando em roda, e um que salta de vez em quando.</summary>
    private void PutShoal(ResourceNode node)
    {
        if (!_view.IsNearEnough)
        {
            return;
        }

        var center = _ground.At(node.Position) with { Y = 0f };
        var time = (float)_view.Clock;
        var count = ColonyView.FishSeenIn(node, _colony);
        for (var i = 0; i < count; i++)
        {
            var angle = (time * 0.7f) + (i * Mathf.Tau / count) + node.Id;
            var at = center + new Vector3(Mathf.Cos(angle) * 0.6f, -0.07f, Mathf.Sin(angle) * 0.6f);
            _props.Put("fish", PropBatch.Standing(at, -angle + (Mathf.Pi / 4f), 0.9f), new Color(0.5f, 0.6f, 0.65f));
        }

        var jump = Mathf.PosMod((time * 0.22f) + (node.Id * 0.37f), 1f) * 5f;
        if (count > 0 && jump < 1f)
        {
            var turn = new Basis(Vector3.Up, Mathf.Pi / 4f) * new Basis(Vector3.Right, (jump - 0.5f) * 1.8f);
            _props.Put("fish", new Transform3D(turn, center + new Vector3(0.4f - (jump * 0.8f), Mathf.Sin(jump * Mathf.Pi) * 0.6f, 0)));
        }
    }

    /// <summary>Clareia a terra revirada, que na luz do 3D ficaria quase preta.</summary>
    private static readonly Color TurnedEarth = new(1.3f, 1.55f, 1.8f);

    /// <summary>Tira o brilho das folhas, para o milho maduro ficar em tom de palha.</summary>
    private static readonly Color Straw = new(0.84f, 0.82f, 0.86f);

    private static string? PenOf(BuildingKind kind) => kind switch { BuildingKind.HenHouse => "hen_house", BuildingKind.PigPen => "pig_pen", BuildingKind.Field => "field", _ => null };

    /// <summary>O cercado ocupa quatro células; a dele é a do fundo.</summary>
    private Vector3 PenCenter(GridPosition cell) => _ground.OnGround((cell.X + 0.5f) * Ground3D.Cell, (cell.Y + 0.5f) * Ground3D.Cell);

    private Color WearOf(Building building)
    {
        var worn = Mathf.Lerp(0.78f, 1f, Mathf.Clamp(building.Condition / (float)_colony.Rules.Upkeep.RepairBelow, 0f, 1f));
        return new Color(worn, worn, worn);
    }

    private void PutBuildings()
    {
        var torches = 0;
        foreach (var building in _colony.Buildings)
        {
            var at = _ground.At(building.Position);
            var progress = (float)building.WorkDone / _colony.WorkRuleOf(building).WorkMinutes;
            if (PenOf(building.Kind) is { } pen)
            {
                at = PenCenter(building.Position);
                if (building.IsComplete)
                {
                    foreach (var (cell, soil, corn, tint) in _view.CellsOf(building))
                    {
                        _props.Put(soil, PropBatch.Standing(_ground.At(cell), 0f), TurnedEarth);
                        if (corn is not null)
                        {
                            _props.Put(corn, PropBatch.Standing(_ground.At(cell), 0f), tint * Straw);
                        }
                    }

                    foreach (var moth in _view.MothsOf(building))
                    {
                        Mote(_ground.At(building.Position) + new Vector3(moth.X, moth.Y, moth.Z) * Ground3D.Cell, 0.13f, ColonyView.MothColor with { A = 0.9f - (0.55f * _night) });
                    }

                    _props.Put($"{pen}_back", PropBatch.Standing(at, 0f), WearOf(building));
                    _props.Put($"{pen}_front", PropBatch.Standing(at, 0f), WearOf(building));
                }
                else
                {
                    _props.Put($"{pen}{(building.Kind == BuildingKind.Field ? "_work" : "")}_{(progress < 0.5f ? 0 : 1)}", PropBatch.Standing(at, 0f));
                }

                PutWorkSign(building, at + new Vector3(0, 1.6f, 0), progress);
                continue;
            }

            var (name, stages, height) = building.Kind switch
            {
                BuildingKind.Tent => ("tent", 3, HeightOf(building)),
                BuildingKind.Workbench => ("workbench", 2, 1.6f),
                BuildingKind.Benches => ("benches", 2, 1.4f),
                BuildingKind.Market => ("market", 2, 3.6f),
                BuildingKind.Workshop => ("workshop", 3, 3.8f),
                BuildingKind.Board => ("board", 2, 3.6f),
                BuildingKind.Bank => ("bank", 3, 4.2f),
                BuildingKind.Torch => ("torch", 1, 3.2f),
                _ => ("storehouse", 6, 4.1f),
            };
            PutWorkSign(building, at + new Vector3(0, height, 0), progress);
            if (!building.IsComplete)
            {
                var (cleared, raised, hasPile) = _view.SiteOf(building);
                _props.Put(
                    raised is not { } share ? "tent_ground" : stages == 1 ? "torch_work" : $"{name}_work_{Math.Min((int)(share * stages), stages - 1)}",
                    PropBatch.Standing(at, 0f, raised is null ? Mathf.Lerp(0.6f, 1f, cleared) : 1f));
                if (hasPile)
                {
                    _props.Put("logs", PropBatch.Standing(_ground.OnGround(at.X + 1.15f, at.Z - 0.2f), 0.6f, 0.85f));
                }

                continue;
            }

            if (building.Kind != BuildingKind.Tent)
            {
                _props.Put(building.Kind == BuildingKind.Board ? _view.BoardLook : name, PropBatch.Standing(at, 0f), WearOf(building));
            }

            switch (building.Kind)
            {
                case BuildingKind.Tent:
                    PutHome(building, at);
                    break;
                case BuildingKind.Market:
                    PutGoodsOnSale(at);
                    break;
                case BuildingKind.Workshop:
                    PutWorkshop(building, at);
                    break;
                case BuildingKind.Benches:
                    PutBenches(building.Position, at);
                    break;
                case BuildingKind.Torch when _colony.IsTorchLit(building):
                    var top = at + new Vector3(0, 2.42f, 0);
                    Flame(top, 0.5f, 0.85f, building.Id);
                    LightAt(1 + torches++, top + new Vector3(0, 0.3f, 0), 6.5f, 1.5f * _night, building.Id);
                    break;
                default:
                    break;
            }
        }

        _litTorches = torches;
        for (var i = 1 + torches; i < _lights.Count; i++)
        {
            _lights[i].Visible = false;
        }

        if (_view.OnTheBench is { } job)
        {
            _signs.Add((_ground.At(_colony.CraftPosition, 1.7f), new Sign3D(Sprites.Icon(job.Kind), job.Progress)));
        }

        PutCraftInProgress();
    }

    /// <summary>Deixa a ferramenta em fabricação visível sobre a bancada, além do indicador de progresso.</summary>
    private void PutCraftInProgress()
    {
        if (_colony.CraftJobs.Count == 0)
        {
            return;
        }

        var workbench = _colony.Buildings.FirstOrDefault(b => b is { Kind: BuildingKind.Workbench, IsComplete: true });
        if (workbench is null)
        {
            return;
        }

        var job = _colony.CraftJobs[0];
        var rule = _colony.Rules.Tools[job.Kind];
        var progress = Mathf.Clamp(job.WorkDone / (float)Math.Max(1, rule.WorkMinutes), 0f, 1f);
        var held = job.Kind switch
        {
            ToolKind.Axe => "held_axe",
            ToolKind.Hammer => "held_hammer",
            ToolKind.Bucket => "held_bucket_empty",
            ToolKind.Basket => "held_basket",
            ToolKind.FishingRod => "held_rod",
            ToolKind.Net => "held_fish_basket",
            ToolKind.Knife => "held_knife",
            ToolKind.Spear => "held_spear",
            _ => "held_stones",
        };
        var rack = job.Kind is ToolKind.Net or ToolKind.Coat ? held : "rack_" + job.Kind.ToString().ToLowerInvariant();
        var at = _ground.At(workbench.Position) + new Vector3(0.34f, 1.02f, 0.18f);

        // A matéria-prima, a peça em trabalho e a ferramenta pronta ficam visíveis em etapas.
        var stage = progress < 0.34f ? 0 : progress < 0.72f ? 1 : 2;
        var model = stage switch { 0 => "held_stones", 1 => held, _ => rack };
        var scale = stage == 0 ? 0.28f : stage == 1 ? 0.34f : 0.42f;
        _props.Put(model, PropBatch.Standing(at, -0.45f, scale));
    }

    private void PutWorkSign(Building building, Vector3 at, float progress)
    {
        if (building.IsUnderWork)
        {
            _signs.Add((at, new Sign3D(Sprites.Icon("hammer"), progress)));
        }
        else if (_colony.IsLeaking(building))
        {
            _signs.Add((at, new Sign3D(Sprites.Icon("hammer"), null)));
        }
    }

    private float HeightOf(Building home) => _view.DwellingOf(home) is { } house ? (ColonyView.ShapeOf(house.Form).Ridge * Ground3D.Cell) + 0.3f
        : (home.Rebuild ?? home.Stage) switch { HomeStage.House => 3.7f, HomeStage.Cabin => 3.3f, _ => 2.2f };

    /// <summary>Barraca, cabana ou casa. Na obra, as paredes sobem em volta do que já existe.</summary>
    private void PutHome(Building home, Vector3 at)
    {
        var wear = WearOf(home);
        if (_view.DwellingOf(home) is { } house)
        {
            // Os modelos são de cada forma; o telhado, a cor e o remendo se combinam por cópia.
            var spot = PropBatch.Standing(at, 0f);
            _props.Put($"dw_{house.Form}_walls", spot, wear);
            _props.Put($"dw_{house.Form}_{house.Roof}", spot, wear);
            _props.Put($"dw_{house.Form}_trim", spot, wear * PaintIn3D(house.Paint));
            if (house.IsPatched)
            {
                _props.Put($"dw_{house.Form}_patch", spot, wear);
            }
        }
        else
        {
            _props.Put(_view.HomeLook(home), PropBatch.Standing(at, 0f), home.Stage == HomeStage.Tent ? wear * Canvas : wear);
        }

        PutComforts(home, at);
        if (_view.HomeWorkLook(home) is { } work)
        {
            _props.Put(work, PropBatch.Standing(at, 0f));
            if (_view.SiteOf(home).HasPile)
            {
                _props.Put("logs", PropBatch.Standing(_ground.OnGround(at.X - 1.2f, at.Z + 0.3f), 0.6f, 0.85f));
            }
        }
        else
        {
            PutTradeSign(home, at);
        }

        if (_view.IsSleepingIn(home))
        {
            // Lanterna acesa lá dentro: sai pela abertura da barraca, ou pela janela da cabana e da casa.
            var light = _view.DwellingOf(home) is { } dwelling ? InCells(ColonyView.ShapeOf(dwelling.Form).Window) : home.Stage switch { HomeStage.Cabin => new Vector3(-0.1f, 1.18f, 1.0f), _ => new Vector3(0.62f, 0.45f, 0) };
            Mote(at + light, home.Stage == HomeStage.Tent ? 0.9f : 0.62f, new Color(1f, 0.62f, 0.25f, (0.12f + (0.5f * _night)) * _view.IndoorLight(home)));
        }

        if (_view.HasFirewoodPile(home))
        {
            var place = InCells(new(_view.FirewoodPlaceOf(home).X, _view.FirewoodPlaceOf(home).Y, 0f));
            _props.Put("logs", PropBatch.Standing(_ground.OnGround(at.X + place.X, at.Z + place.Z), 0f, 0.55f));
        }

        if (_view.HasChimneySmoke(home))
        {
            var tip = _view.DwellingOf(home) is { } dwelling ? InCells(ColonyView.ShapeOf(dwelling.Form).Chimney)
                : new Vector3(0, home.Stage == HomeStage.Cabin ? 3.1f : 2.1f, 0);
            var strength = home.Stage switch { HomeStage.House => 0.3f, HomeStage.Cabin => 0.2f, _ => 0.16f };
            for (var i = 0; i < 4; i++)
            {
                var rise = Mathf.PosMod(((float)_view.Clock * 0.13f) + (i / 4f) + (home.Id * 0.23f), 1f);
                Mote(at + tip + new Vector3(rise * 0.5f, rise * 1.6f, 0), 0.25f + (rise * 0.8f), new Color(0.7f, 0.7f, 0.68f, strength * (1f - rise)));
            }
        }
    }

    private static Vector3 InCells(Vector3 point) => new Vector3(point.X, point.Z, -point.Y) * Ground3D.Cell;

    /// <summary>A cor da pintura no espaço linear, mais viva que a média, como a dos modelos de barraca.</summary>
    private static Color PaintIn3D(Color paint)
    {
        var linear = paint.SrgbToLinear();
        return new Color(Mathf.Sqrt(linear.R), Mathf.Sqrt(linear.G), Mathf.Sqrt(linear.B));
    }

    /// <summary>A placa do ofício, pregada na ponta da cumeeira, por cima de quem entra.</summary>
    private void PutTradeSign(Building tent, Vector3 at)
    {
        if (_view.TradeAt(tent) is { } goal)
        {
            var hook = _view.DwellingOf(tent) is { } dwelling ? InCells(ColonyView.ShapeOf(dwelling.Form).Hook)
                : RidgeEnd + new Vector3(0, tent.Stage switch { HomeStage.Cabin => 0.95f, _ => 0f }, 0);
            _props.Put("trade_sign", PropBatch.Standing(at + hook, 0f));
            _air.Put($"{PaintedSign}{ColonyView.TradeIcon(goal)}", PropBatch.Standing(at + hook + new Vector3(0.02f, 0, 0), Mathf.Pi / 2f));
        }
    }

    private void PutComforts(Building tent, Vector3 at)
    {
        for (var i = 0; i < tent.Comfort; i++)
        {
            if (_view.PlaceOfComfort(tent, i) is not { } aside)
            {
                continue;
            }

            var name = i switch { 0 => "home_rug", 1 => "home_line", _ => _colony.SnowCover > ClimateRule.FullSnow / 2 ? "home_garden_winter" : "home_garden" };
            _props.Put(name, PropBatch.Standing(at + InCells(new(aside.X, aside.Y, 0f)), 0f));
        }

        if (tent.ComfortWork > 0 || tent.Wood > 0)
        {
            _props.Put("logs", PropBatch.Standing(_ground.OnGround(at.X + 1.05f, at.Z + (tent.Comfort == 1 ? 0.95f : -0.5f)), 0.6f, 0.6f));
        }
    }

    /// <summary>O que está à venda, no balcão e no chão. Em 3D a banca é mais alta e mais larga do que o desenho dela.</summary>
    private void PutGoodsOnSale(Vector3 at)
    {
        const float Wide = 1.12f * Ground3D.Cell;
        const float High = 1.62f * Ground3D.Cell;
        foreach (var (name, place, isOnCounter) in _view.GoodsOnSale)
        {
            _props.Put(name, PropBatch.Standing(
                at + new Vector3(place.X * Wide, place.Z * (isOnCounter ? High : Ground3D.Cell), -place.Y * Wide), place.Y * 3f, isOnCounter ? 0.66f : 0.8f));
        }
    }

    /// <summary>A placa, o que já está pronto e os cepos de quem trabalha, cada um com o que está sendo feito em cima.</summary>
    private void PutWorkshop(Building workshop, Vector3 at)
    {
        const float Wide = 1.12f * Ground3D.Cell;
        const float High = 1.55f * Ground3D.Cell;
        if (_view.GoodMadeAt(workshop) is not { } good)
        {
            return;
        }

        var hook = at + new Vector3(ColonyView.WorkshopHook.X * Wide, (ColonyView.WorkshopHook.Z * High) - 0.2f, -ColonyView.WorkshopHook.Y * Wide);
        _props.Put("trade_sign", PropBatch.Standing(hook, 0f));
        _air.Put($"{PaintedSign}{ColonyView.GoodIcon(good)}", PropBatch.Standing(hook + new Vector3(0.02f, 0, 0), Mathf.Pi / 2f));
        foreach (var (name, place) in _view.WaresIn(workshop))
        {
            _props.Put(name, PropBatch.Standing(at + new Vector3(place.X * Wide, place.Z * (name == "logs" ? Ground3D.Cell : High), -place.Y * Wide), place.Y * 3f, 0.72f));
        }

        foreach (var (cell, place, item) in _view.WorkblocksAt(workshop))
        {
            var block = _ground.At(cell) + new Vector3(place.X * Ground3D.Cell, 0, -place.Y * Ground3D.Cell);
            _props.Put("workblock", PropBatch.Standing(block, cell.X + cell.Y));
            if (item is not null)
            {
                _props.Put(item, PropBatch.Standing(block + new Vector3(0, ColonyView.WorkblockHeight * 1.25f * Ground3D.Cell, 0), 0.5f, item == "logs" ? 0.42f : 0.6f));
            }
        }
    }

    private Transform3D StandingBench(GridPosition table, GridPosition side) =>
        PropBatch.Standing(_ground.At(new GridPosition(table.X + side.X, table.Y + side.Y)), side.X == 0 ? 0f : Mathf.Pi / 2f);

    /// <summary>A mesa e um banco em cada lado livre, na altura de quem se senta.</summary>
    private void PutBenches(GridPosition table, Vector3 at)
    {
        foreach (var side in Colony.BenchSides.Where(s => _colony.HasBench(table, s)))
        {
            _props.Put("bench", StandingBench(table, side));
        }

        if (_colony.IsFeasting)
        {
            _props.Put("meat", PropBatch.Standing(at + new Vector3(-0.3f, 0.68f, 0.1f), 0.4f, 0.8f));
            _props.Put("basket", PropBatch.Standing(at + new Vector3(0.3f, 0.68f, -0.15f), 0f, 0.7f));
            _props.Put("fish_basket", PropBatch.Standing(at + new Vector3(0.05f, 0.68f, 0.28f), 1f, 0.65f));
        }
    }

    private void Flame(Vector3 at, float wide, float high, int seed) =>
        _air.Put("flame", new Transform3D(Basis.FromScale(new Vector3(wide, high, wide)), at), new Color(seed * 0.137f % 1f, 0, 0, 1));

    private void LightAt(int index, Vector3 at, float range, float energy, int seed)
    {
        while (_lights.Count <= index)
        {
            var made = new OmniLight3D { LightColor = new Color(1f, 0.56f, 0.24f), OmniAttenuation = 1.3f, ShadowEnabled = _castsFireShadow, ShadowBias = 0.06f };
            AddChild(made);
            _lights.Add(made);
        }

        var time = (float)_view.Clock + seed;
        var light = _lights[index];
        light.Visible = energy > 0.02f;
        light.Position = at;
        light.OmniRange = range;
        light.LightEnergy = energy * (1f + (Mathf.Sin(time * 9f) * 0.06f) + (Mathf.Sin(time * 15.7f) * 0.04f));
    }

    /// <summary>A estaca onde o acampamento ficaria, com a volta que ele ocupa marcada no chão.</summary>
    private void PutCampGhost(GridPosition cell, bool isAllowed)
    {
        const int Marks = 40;
        var at = _ground.At(cell);
        var color = isAllowed ? new Color(0.75f, 1f, 0.6f, 0.75f) : new Color(1f, 0.4f, 0.35f, 0.75f);
        _props.Put("camp_mark", PropBatch.Standing(at, 0f), color with { A = 1f });
        for (var i = 0; i < Marks; i++)
        {
            var way = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * i / Marks) * _colony.Rules.FirstMission.CampReach * Ground3D.Cell;
            Mote(_ground.OnGround(at.X + way.X, at.Z + way.Z, 0.12f), 0.28f, color);
        }
    }

    private void PutCamp()
    {
        var camp = _ground.At(_colony.Camp);
        if (_view.Arrival is not null)
        {
            LightAt(0, camp, 1f, 0f, 0);
            return;
        }

        if (_colony.Mission != MissionStage.Landing)
        {
            var progress = (float)_colony.FireWork / _colony.Rules.FirstMission.FireMinutes;
            _props.Put(_colony.IsFireBuilt || progress >= 0.55f ? "fire_ring" : _colony.IsFireLaid ? "fire_work" : "camp_mark", PropBatch.Standing(camp, 0f, _colony.IsFireLaid || _colony.IsFireBuilt ? 1.25f : 1f));
            if (!_colony.IsFireBuilt && _colony.IsFireLaid)
            {
                _signs.Add((camp + new Vector3(0, 1.3f, 0), new Sign3D(Sprites.Icon("fire"), progress)));
            }
        }

        if (_view.CampGhost is { } ghost)
        {
            PutCampGhost(ghost.Cell, ghost.IsAllowed);
        }

        foreach (var (name, at) in _view.Rack)
        {
            _props.Put(name, PropBatch.Standing(_ground.At(at), 0f));
        }

        foreach (var (_, at, turn) in _view.SeatLogs)
        {
            _props.Put("seat_log", PropBatch.Standing(_ground.At(at), Mathf.DegToRad(turn)));
        }

        foreach (var (name, at) in _view.Goods)
        {
            _props.Put(name, PropBatch.Standing(_ground.At(at), Sprites.Vary((int)at.X, (int)at.Y, 12, 100) * 0.012f, 1.05f));
        }

        if (!_colony.IsFireLit)
        {
            LightAt(0, camp, 1f, 0f, 0);
            return;
        }

        Flame(camp + new Vector3(0, 0.08f, 0), 0.85f, 1.15f, 1);
        Flame(camp + new Vector3(0.1f, 0.06f, 0.08f), 0.55f, 0.75f, 4);
        if (_colony.IsFireHigh)
        {
            Flame(camp + new Vector3(-0.06f, 0.2f, -0.05f), 1.1f, 1.75f, 2);
        }

        LightAt(0, camp + new Vector3(0, 0.95f, 0), _colony.IsFireHigh ? 17f : 13f, (0.25f + (3.1f * _night)) * (_colony.IsFireHigh ? 1.4f : 1f), 0);
        var time = (float)_view.Clock;
        for (var i = 0; i < 9; i++)
        {
            var rise = Mathf.PosMod((time * 0.13f) + (i / 9f), 1f);
            var drift = new Vector3((rise * 0.9f) + (Mathf.Sin((rise * 7f) + i) * 0.12f), 0.9f + (rise * 3.4f), rise * -0.35f);
            var gray = Mathf.Lerp(0.55f, 0.08f, _night);
            Mote(camp + drift, 0.45f + (rise * 1.5f), new Color(gray, gray, gray * 0.97f, 0.26f * (1f - rise) * Mathf.Min(1f, rise * 6f)));
        }

        for (var i = 0; i < 10 && _view.IsNearEnough; i++)
        {
            var rise = Mathf.PosMod((time * (0.35f + (i * 0.03f))) + (i * 0.37f), 1f);
            var place = new Vector3(Mathf.Sin((rise * 6f) + (i * 2.1f)) * (0.12f + (rise * 0.3f)), 0.5f + (rise * 1.9f), Mathf.Cos((rise * 5f) + (i * 1.3f)) * 0.2f);
            Mote(camp + place, 0.045f * (1.3f - rise), new Color(1f, 0.55f, 0.15f, (1f - rise) * (0.35f + (0.65f * _night))));
        }
    }

    private void PutBoats()
    {
        var (own, passing) = _view.Boats;
        if (_view.BoatModel is { } model)
        {
            PutBoat(model, own, BoatHeading, 0f);
        }

        if (_colony.Wreck is { } wreck)
        {
            var way = Ground3D.DirectionOf(BoatHeading);
            _props.Put("reef", new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), _ground.At(wreck.Position) with { Y = -0.02f }));
        }

        if (_colony.Vow is { } vow)
        {
            _props.Put("vow", PropBatch.Standing(_ground.At(vow.Place), 0f, 1.35f));
        }

        if (_view.StreetSign is { } sign)
        {
            _props.Put("street_sign", PropBatch.Standing(_ground.At(sign), 0f, 1.5f));
        }

        foreach (var (relic, name) in _view.Relics)
        {
            _props.Put(name, PropBatch.Standing(_ground.At(relic.Place), 0f, 1.2f));
        }

        foreach (var (carcass, at, name, looksLeft) in _view.Game)
        {
            _props.Put(name, PropBatch.Standing(_ground.At(at), looksLeft ? Mathf.Pi : 0f, ColonyView.SizeOf(carcass.Kind)));
        }

        foreach (var at in _view.StretchedHides)
        {
            _props.Put("stretched_hide", PropBatch.Standing(_ground.At(at), 0f));
        }

        if (_view.DenInSight is { } den)
        {
            _props.Put("wolf_den", PropBatch.Standing(_ground.At(den), 0f, 1.35f));
        }

        if (passing is { } other)
        {
            PutBoat("boat", other, _colony.Boat?.LeftAt is null ? _view.PassingHeading : -_view.PassingHeading, 2f);
        }
    }

    private Vector2 BoatHeading => _view.Arrival?.Heading ?? new Vector2(1, -0.5f);

    private void PutBoat(string model, Vector2 at, Vector2 heading, float phase)
    {
        var time = (float)Time.GetTicksMsec() * 0.001f;
        var way = Ground3D.DirectionOf(heading);
        if (model.StartsWith("wreck", StringComparison.Ordinal))
        {
            // Encalhado: não balança.
            _props.Put(model, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), _ground.At(at) with { Y = -0.02f }));
            return;
        }

        var turn = new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z))
            * new Basis(Vector3.Back, Mathf.Sin((time * 0.9f) + phase) * 0.035f) * new Basis(Vector3.Right, Mathf.Sin((time * 0.7f) + phase) * 0.02f);
        _props.Put(model, new Transform3D(turn, BoatPlace(at, time + phase)));
    }

    private Vector3 BoatPlace(Vector2 at, float time) => _ground.At(at) with { Y = -0.08f + (Mathf.Sin(time * 1.1f) * 0.035f) };

    /// <summary>Bichos de enfeite, com um só desenho por modelo.</summary>
    private void PutCreatures()
    {
        foreach (var creature in _view.Creatures)
        {
            var at = _ground.OnGround(creature.At.X * Ground3D.Cell, creature.At.Y * Ground3D.Cell);
            var turn = new Basis(Vector3.Up, Mathf.Atan2(creature.Way.X, creature.Way.Y));
            if (creature.Kind == CreatureKind.Fish)
            {
                if (at.Y < -0.2f)
                {
                    // Um vulto achatado, rente à superfície: mais fundo, a água o esconderia.
                    _props.Put(creature.Model, new Transform3D(turn * Basis.FromScale(new Vector3(creature.Size, creature.Size * 0.12f, creature.Size)), at with { Y = 0.012f }), Shadowy);
                }

                continue;
            }

            at.Y = Mathf.Max(at.Y, 0f) + creature.Height;
            var size = creature.Size * Mathf.Max(creature.Presence, 0.01f);
            _props.Put(creature.Model, new Transform3D(turn * Basis.FromScale(new Vector3(size * creature.Open, size, size)), at));
        }
    }

    private void PutBeasts(float delta)
    {
        foreach (var gone in _beasts.Keys.Where(id => _colony.Animals.All(a => a.Id != id)).ToList())
        {
            _beasts[gone].Node.QueueFree();
            _beasts.Remove(gone);
        }

        foreach (var animal in _colony.Animals)
        {
            var name = animal.Kind == AnimalKind.Hen && animal.Id % 3 == 0 ? "hen_pale" : animal.Kind.ToString().ToLowerInvariant();
            if (!_beasts.TryGetValue(animal.Id, out var beast) || beast.Model != name)
            {
                beast?.Node.QueueFree();
                var paint = Models3D.OwnWorn();
                paint.SetShaderParameter("hip", animal.Kind switch
                {
                    AnimalKind.Wolf => 0.56f,
                    AnimalKind.Boar => 0.36f,
                    AnimalKind.Rabbit => 0.09f,
                    AnimalKind.Hen => 0.14f,
                    _ => 0.3f,
                });
                var node = new MeshInstance3D { Mesh = Models3D.Get(name), MaterialOverride = paint };
                AddChild(node);
                _beasts[animal.Id] = beast = new Beast(node, paint, name) { Last = _ground.At(_view.PositionOf(animal)), Yaw = animal.Id };
            }

            PutBeast(animal, beast, delta);
        }
    }

    private void PutBeast(Animal animal, Beast beast, float delta)
    {
        var plane = _view.PositionOf(animal);
        var at = _ground.At(plane);
        if (_colony.Buildings.FirstOrDefault(b => b.Id == animal.PenId) is { } pen)
        {
            // De noite os bichos dormem na casinha, que fica na célula do fundo.
            beast.Node.Visible = !_colony.IsNight && !(animal.Position == pen.Position && animal.StepTarget is null);
            at = _ground.OnGround(at.X + ((animal.Id % 3 * 0.35f) - 0.35f), at.Z + ((animal.Id % 2 * 0.4f) - 0.1f));
        }
        else
        {
            beast.Node.Visible = _view.PresenceOf(animal) > 0f;
        }

        var moved = new Vector3(at.X - beast.Last.X, 0, at.Z - beast.Last.Z);
        beast.Last = at;
        var isMoving = animal.StepTarget is not null;
        if (moved.LengthSquared() > 1e-6f)
        {
            beast.Yaw = Mathf.LerpAngle(beast.Yaw, Mathf.Atan2(moved.X, moved.Z), 1f - Mathf.Exp(-9f * delta));
            beast.Phase += Mathf.Min(moved.Length() * (animal.Kind is AnimalKind.Hen or AnimalKind.Rabbit ? 9f : 4.6f), 20f * delta);
        }
        else if (_view.IsWatching(animal))
        {
            var camp = _ground.At(_colony.Camp) - at;
            beast.Yaw = Mathf.LerpAngle(beast.Yaw, Mathf.Atan2(camp.X, camp.Z), 1f - Mathf.Exp(-3f * delta));
        }

        var time = (float)_view.Clock;
        var hop = isMoving && animal.Kind == AnimalKind.Rabbit ? Mathf.Abs(Mathf.Sin(beast.Phase)) * 0.13f : 0f;
        var pitch = 0f;
        if (!isMoving && animal.Kind is not (AnimalKind.Wolf or AnimalKind.Rabbit))
        {
            // Parado, cisca ou fuça o chão de tempos em tempos.
            var searching = Mathf.PosMod((time * 0.22f) + (animal.Id * 0.41f), 1f) < 0.4f;
            pitch = searching ? animal.Kind == AnimalKind.Hen ? 0.35f + (0.3f * Mathf.Abs(Mathf.Sin(time * 5f))) : 0.1f + (0.04f * Mathf.Sin(time * 6f)) : 0f;
        }

        var size = ColonyView.SizeOf(animal.Kind) * (_colony.IsYoung(animal) ? 0.6f : 1f);
        var breath = 1f + (isMoving ? 0f : 0.012f * Mathf.Sin((time * 2.4f) + animal.Id));
        beast.Node.Transform = new Transform3D(
            (new Basis(Vector3.Up, beast.Yaw) * new Basis(Vector3.Right, pitch)).Scaled(new Vector3(size, size * breath, size)), at + new Vector3(0, hop, 0));
        beast.Paint.SetShaderParameter("fade", 1f - _view.PresenceOf(animal));
        beast.Paint.SetShaderParameter("stride", isMoving ? Mathf.Sin(beast.Phase) * 0.55f : 0f);
        if (!beast.Node.Visible)
        {
            return;
        }

        if (animal.Kind == AnimalKind.Wolf && _night > 0.5f && _view.PresenceOf(animal) > 0.6f)
        {
            // Os olhos brilham no escuro.
            foreach (var side in (ReadOnlySpan<float>)[-0.08f, 0.08f])
            {
                Mote(beast.Node.Transform * new Vector3(side, 0.94f, 0.83f), 0.05f, new Color(1f, 0.85f, 0.3f));
            }
        }

        if (animal.LeaderId is { } leader && _people.TryGetValue(leader, out var person))
        {
            Thread([person.Hand, person.Hand.Lerp(at + new Vector3(0, 0.45f, 0), 0.5f) - new Vector3(0, 0.12f, 0), at + new Vector3(0, 0.45f, 0)], new Color("8a7350"), 0.012f);
        }
    }

    private void PutPeople(double delta)
    {
        var figures = _view.Figures.ToList();
        foreach (var gone in _people.Keys.Where(id => figures.All(f => f.Person.Id != id || !f.Person.IsAlive)).ToList())
        {
            _people[gone].QueueFree();
            _people.Remove(gone);
        }

        foreach (var figure in figures)
        {
            var person = figure.Person;
            if (!person.IsAlive)
            {
                _props.Put("grave", PropBatch.Standing(_ground.At(figure.At), 0.4f));
                continue;
            }

            if (!_people.TryGetValue(person.Id, out var body))
            {
                body = Figure3D.Create(_view.LookFor(person));
                AddChild(body);
                _people[person.Id] = body;
            }

            var (size, stage) = _view.BodyOf(person);
            body.SetAge(size, stage);
            body.SetCoat(_view.WearsCoat(person));
            body.SetExpecting(_view.BellyOf(person));
            body.SetWound(person.Wound);
            var (place, facing) = (_ground.At(figure.At), Ground3D.DirectionOf(figure.Facing));
            if (_view.Arrival is { } arrival && arrival.LandingOf(person.Id - 1) < 1f)
            {
                (place, facing) = Landing(arrival, person.Id - 1);
            }

            body.Swing = _view.SwingOf(figure);
            body.SetManner(person.Id, _view.BearingOf(person));
            var isOnBench = figure.IsSitting && _view.IsBenchSeat(person);
            body.Show(place, facing, figure.Pose, figure.Held, isOnBench ? BenchSeat : figure.IsSitting && _view.IsOnLog(person) ? LogSeat : 0f, delta);
            if (figure.Beside is { } item)
            {
                var side = facing.Cross(Vector3.Up);
                _props.Put($"held_{item}", new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(facing.X, facing.Z)), _ground.OnGround(place.X + (side.X * 0.55f), place.Z + (side.Z * 0.55f), RestHeightOf(item))));
            }

            if (figure.Held == "torch")
            {
                PutHandTorch(body, person.Id);
            }

            if (_view.Arrival is null)
            {
                PutDetails(figure, body, place, facing);
            }
        }
    }

    /// <summary>Da mão ao fundo de cada objeto, para ele se apoiar no chão.</summary>
    private static float RestHeightOf(string item) => item switch
    {
        "logs" => 0.09f,
        "bucket_empty" or "bucket_full" => 0.48f,
        "waterskin" => 0.52f,
        "pouch" => 0.3f,
        "axe" or "hammer" or "spear" or "rod" or "hoe" or "broom" or "torch" => 0.05f,
        "meat" => 0.05f,
        _ => 0.21f,
    };

    /// <summary>A bordo, cada um no seu lugar do convés; depois, o pulo para a praia.</summary>
    private (Vector3 Place, Vector3 Facing) Landing(Arrival arrival, int index)
    {
        var ahead = Ground3D.DirectionOf(arrival.Heading);
        var side = ahead.Cross(Vector3.Up);
        var deck = BoatPlace(arrival.Boat, (float)Time.GetTicksMsec() * 0.001f) + (ahead * (1.15f - (index * 0.72f))) + (side * (index % 2 == 0 ? 0.22f : -0.22f)) + new Vector3(0, 0.14f, 0);
        var landing = arrival.LandingOf(index);
        if (landing <= 0f)
        {
            return (deck, ahead);
        }

        var shore = _ground.At(arrival.Shore);
        return (deck.Lerp(shore, landing) + new Vector3(0, Mathf.Sin(landing * Mathf.Pi) * 0.45f, 0), shore - deck);
    }

    /// <summary>A tocha na mão de quem vigia: a chama e a luz que anda com ela.</summary>
    private void PutHandTorch(Figure3D body, int seed)
    {
        var tip = body.TipOf(0.6f);
        Flame(tip, 0.3f, 0.5f, seed);
        LightAt(1 + _litTorches, tip + new Vector3(0, 0.2f, 0), 5.5f, 1.2f * _night, seed);
    }

    private void PutDetails(Figure figure, Figure3D body, Vector3 place, Vector3 facing)
    {
        var person = figure.Person;
        if (person.IsFounder || person.IsVisitor)
        {
            _air.Put("ring", new Transform3D(Basis.FromScale(new Vector3(1f, 0.15f, 1f)), place + new Vector3(0, 0.04f, 0)),
                person.IsFounder ? Gold with { A = 0.65f } : new Color(0.62f, 0.74f, 0.8f, 0.5f));
        }

        var head = place + new Vector3(0, (figure.IsSitting ? 1.1f : 1.72f) * _view.BodyOf(person).Size, 0);
        if (person.Health < Domain.Rules.GameRules.Full * 6 / 10)
        {
            _signs.Add((head + new Vector3(0, 0.45f, 0), new Sign3D(null, (float)person.Health / Domain.Rules.GameRules.Full, IsHealth: true)));
        }

        if (!_view.IsNearEnough)
        {
            return;
        }

        var time = (float)_view.Clock;
        if (_view.IsStriking(figure))
        {
            var flight = Mathf.Clamp((_view.StrokeFor(person) - 0.55f) / 0.45f, 0f, 1f);
            var hit = body.TipOf(0.45f);
            for (var i = 0; i < 6; i++)
            {
                var way = new Vector3(Mathf.Sin(i * 2.4f) * 0.5f, 0.35f + (i % 3 * 0.18f), Mathf.Cos(i * 2.4f) * 0.5f) - (facing * 0.25f);
                Mote(hit + (way * flight) - new Vector3(0, 0.9f * flight * flight, 0), 0.055f * (1f - (flight * 0.5f)), new Color(0.78f, 0.62f, 0.40f, 1f - (flight * flight)));
            }
        }

        if (person.Energy < _colony.Rules.Energy.TiredBelow)
        {
            for (var i = 0; i < 3; i++)
            {
                var fall = Mathf.PosMod((time * 0.8f) + (i / 3f) + (person.Id * 0.13f), 1f);
                var turn = (i * 2.1f) + person.Id;
                Mote(head + new Vector3(Mathf.Cos(turn) * (0.13f + (fall * 0.12f)), -0.05f + (fall * 0.12f) - (fall * fall * 0.5f), Mathf.Sin(turn) * (0.13f + (fall * 0.12f))),
                    0.04f, new Color(0.72f, 0.88f, 0.96f, 0.9f * (1f - (fall * fall))));
            }
        }

        if (_view.ShowsBreath)
        {
            var puff = Mathf.PosMod((time * 0.4f) + (person.Id * 0.29f), 1f) * 2f;
            if (puff < 1f)
            {
                Mote(head + (facing * (0.18f + (puff * 0.4f))) + new Vector3(0, -0.1f + (puff * 0.1f), 0), 0.08f + (puff * 0.25f), new Color(0.92f, 0.94f, 1f, 0.32f * (1f - puff)));
            }
        }

        if (_colony.HasMood(person) && _colony.MoodOf(person) == MoodLevel.Stressed)
        {
            for (var i = 0; i < 3; i++)
            {
                Mote(head + new Vector3((i - 1) * 0.12f, 0.42f + (i == 1 ? 0.06f : 0f) + (Mathf.Sin(time * 1.6f) * 0.03f), 0), 0.3f, new Color(0.10f, 0.09f, 0.10f, 0.75f));
            }
        }

        if (figure.Work is { } spot && _colony.NodeAt(spot)?.Kind == NodeKind.FishSpot)
        {
            PutFishing(person, body, _ground.At(spot) with { Y = 0.02f });
        }
    }

    /// <summary>Linha e boia da vara, ou a rede aberta sobre o cardume.</summary>
    private void PutFishing(Person person, Figure3D body, Vector3 water)
    {
        var time = (float)_view.Clock;
        var thread = new Color(0.86f, 0.85f, 0.78f, 0.75f);
        if (_colony.ToolOf(person)?.Kind == ToolKind.Net)
        {
            var open = 0.55f + (0.12f * Mathf.Sin((time * 1.6f) + person.Id));
            for (var ring = 1; ring <= 4; ring++)
            {
                Thread([.. Enumerable.Range(0, 21).Select(i => water + (new Vector3(Mathf.Cos(i * Mathf.Tau / 20f), 0, Mathf.Sin(i * Mathf.Tau / 20f)) * open * ring / 4f))], thread, 0.008f);
            }

            for (var i = 0; i < 10; i++)
            {
                Thread([water, water + (new Vector3(Mathf.Cos(i * Mathf.Tau / 10f), 0, Mathf.Sin(i * Mathf.Tau / 10f)) * open)], thread, 0.008f);
            }

            Thread([body.Hand, body.Hand.Lerp(water, 0.5f) - new Vector3(0, 0.15f, 0), water], thread, 0.012f);
            return;
        }

        if (_colony.ToolOf(person)?.Kind != ToolKind.FishingRod)
        {
            return;
        }

        var isPulling = _view.IsPullingLine(person);
        var tip = body.TipOf(0.78f * Figure3D.Height);
        var floater = water + new Vector3(0, isPulling ? 0.45f : Mathf.Sin(time * 3f) * 0.02f, 0);
        Thread([tip, tip.Lerp(floater, 0.5f) - new Vector3(0, isPulling ? 0f : 0.25f, 0), floater], thread, 0.01f);
        Mote(floater, 0.09f, new Color(0.70f, 0.20f, 0.12f));
        if (isPulling)
        {
            _props.Put("fish", new Transform3D(new Basis(Vector3.Right, 1.3f), floater - new Vector3(0, 0.25f, 0)));
        }
    }

    /// <summary>Fio: uma tira fina por trecho, visível dos lados.</summary>
    private void Thread(Vector3[] path, Color color, float wide)
    {
        _threads.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (var i = 1; i < path.Length; i++)
        {
            var way = (path[i] - path[i - 1]).Normalized();
            foreach (var across in (ReadOnlySpan<Vector3>)[Vector3.Up, Vector3.Right])
            {
                var side = way.Cross(across);
                side = side.LengthSquared() < 1e-6f ? Vector3.Back * wide : side.Normalized() * wide;
                foreach (var corner in (ReadOnlySpan<Vector3>)[path[i - 1] - side, path[i - 1] + side, path[i] + side, path[i - 1] - side, path[i] + side, path[i] - side])
                {
                    _threads.SurfaceSetColor(color);
                    _threads.SurfaceAddVertex(corner);
                }
            }
        }

        _threads.SurfaceEnd();
    }

    private void PutFootprints()
    {
        var paws = _view.IsPrintInSnow ? new Color(0.30f, 0.36f, 0.48f, 0.8f * _view.PawStrength) : new Color(0.12f, 0.08f, 0.05f, 0.85f * _view.PawStrength);
        foreach (var mark in _view.PawMarks.Where(m => _view.IsSeenAt(m.At)))
        {
            var (ahead, aside) = (_ground.At(mark.At + mark.Ahead) - _ground.At(mark.At), _ground.At(mark.At + mark.Aside) - _ground.At(mark.At));
            _air.Put("print", new Transform3D(new Basis(aside, new Vector3(0, 0.012f, 0), ahead), _ground.At(mark.At, 0.014f)), paws);
        }

        foreach (var (at, heading, left, isSnow) in _view.Footprints)
        {
            var way = Ground3D.DirectionOf(heading);
            var basis = new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)).ScaledLocal(new Vector3(0.11f, 0.012f, 0.27f));
            _air.Put("print", new Transform3D(basis, _ground.At(at, 0.012f)), isSnow ? new Color(0.36f, 0.42f, 0.54f, 0.55f * left) : new Color(0.26f, 0.20f, 0.13f, 0.4f * left));
        }
    }
}

/// <summary>Barra de andamento ou de saúde, com um desenho ao lado. Sem andamento, só o desenho.</summary>
public readonly record struct Sign3D(Texture2D? Icon, float? Progress, bool IsHealth = false);
