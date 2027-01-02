using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Desenha rochas, fontes, construções e pessoas em um único Node. Não altera o domínio.</summary>
public partial class ColonyView : Node2D
{
    /// <summary>Folhas de pessoas, people_N.webp, e variações da barraca.</summary>
    /// <summary>Temperaturas, em décimos de °C, em que a respiração aparece e em que as pessoas se aquecem ao fogo de dia.</summary>
    private const int BreathBelow = 70;
    private const int ChillyBelow = 100;

    private const int PersonLooks = 14;

    /// <summary>Quem desembarcou primeiro recebe sempre o primeiro número.</summary>
    private const int FounderId = 1;
    private const int TentLooks = 6;

    /// <summary>Aproximação da câmera abaixo da qual os detalhes miúdos somem, e a partir da qual surgem os de perto.</summary>
    private const float FarZoom = 0.85f;
    private const float NearZoom = 1.9f;

    /// <summary>O tamanho da árvore jovem diante da adulta; vale também no 3D.</summary>
    public const float YoungSize = 0.58f;

    /// <summary>Quanto a árvore cresce em relação ao desenho, para passar bem da altura de uma pessoa.</summary>
    public const float TreeSize = 1.2f;

    /// <summary>Folga em volta da tela, para sombras compridas e desenhos altos não sumirem na borda.</summary>
    private const float ScreenMargin = 190f;

    /// <summary>Momentos do trabalho, o preparo e, no número seguinte, o acerto; ColonyView.People os parte em poses.</summary>
    private const int StandFrame = 0;
    private const int HammerFrame = 3;
    private const int AxeFrame = 5;
    private const int ReachFrame = 7;
    private const int FishFrame = 9;
    private const int SpearFrame = 11;

    /// <summary>Onde cada ajudante fica em volta de uma obra, para todos aparecerem trabalhando.</summary>
    private static readonly Vector2[] BuilderSpots = [new(-36, 12), new(36, 12), new(-14, 25), new(16, 25)];

    private static readonly Color Shade = new(0.06f, 0.13f, 0.11f, 0.3f);

    /// <summary>Mancha redonda que some nas bordas, para fumaça e contato com o chão.</summary>
    private static readonly GradientTexture2D SoftDot = new()
    {
        Width = 64,
        Height = 64,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1f, 0.5f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.35f, 0.7f, 1f],
            Colors = [Colors.White, new Color(1, 1, 1, 0.62f), new Color(1, 1, 1, 0.16f), new Color(1, 1, 1, 0)],
        },
    };

    private readonly Dictionary<int, Vector2> _facing = [];
    private readonly Dictionary<int, int> _lastWorkFrame = [];
    private readonly Dictionary<int, bool> _animalLooksLeft = [];
    private readonly Dictionary<int, Vector2> _offsets = [];
    private Colony? _colony;
    private Vector2 _boat;

    /// <summary>Onde o barco de passagem para, e de onde vem.</summary>
    private (Vector2 Mooring, Vector2 Sea) _passing;
    private IReadOnlyList<string> _cast = [];
    private readonly Dictionary<int, double> _seenSince = [];
    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;
    private List<(GridPosition Cell, Vector2 Position, string Sprite)> _rocks = [];
    private float _minuteFraction;
    private double _clock;
    private double _markerClock;
    private Vector2? _marker;
    /// <summary>Do centro da célula do fundo ao meio do cercado, que ocupa quatro.</summary>
    private static readonly Vector2 PenCenter = new(0, 16);

    /// <summary>Ao longo da cerca da frente, a partir da porteira, para quem constrói não se amontoar.</summary>
    private static readonly Vector2[] FenceSpots = [new(4, 0), new(-26, -16), new(26, 12), new(-50, -26)];

    /// <summary>Quanto a cerca da frente fica adiante da célula do fundo.</summary>
    private const float PenFrontDepth = 31.9f;

    private (BuildingKind Kind, GridPosition Cell, bool IsAllowed)? _ghost;

    /// <summary>Nome e lugar do som de cada golpe ou gesto de trabalho, junto com o desenho.</summary>
    public event Action<string, Vector2>? Sounded;

    /// <summary>Sombras projetadas, desenhadas abaixo de tudo; o grupo impede que uma escureça a outra.</summary>
    private float _snow;
    private readonly List<(Texture2D Texture, Rect2 Rect, Rect2? Region, Vector2 Ground, float Side)> _casters = [];
    private readonly List<(Vector2 Ground, float Reach, Color Color)> _contacts = [];
    private CanvasGroup _shadows = null!;
    private Node2D _shapes = null!;
    private float _night;
    private Vector2 _sunShadow;
    private float _zoom = 1f;
    private Rect2 _screen;

    public override void _Ready()
    {
        _shadows = GetNode<CanvasGroup>("../Shadows");
        _shapes = _shadows.GetNode<Node2D>("Shapes");
        _shapes.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _shapes.Draw += DrawShadows;
    }

    /// <summary>
    /// Ajusta as sombras: <paramref name="day"/> vai de 0, amanhecer, a 1, anoitecer; <paramref name="overcast"/>,
    /// de 0 a 1, as apaga na chuva.
    /// </summary>
    public void SetLight(float day, float night, float overcast)
    {
        _night = night;

        // O sol cruza o céu pelo lado esquerdo da tela, o mesmo da luz dos desenhos.
        var angle = Mathf.DegToRad(Mathf.Lerp(-22f, 44f, day));
        var length = 0.55f + (1.5f * Mathf.Pow(Mathf.Abs((2f * day) - 1f), 1.6f));
        _sunShadow = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * length;
        var strength = night < 0.5f ? 0.64f * (1f - (night * 2f)) * (1f - (overcast * 0.75f)) : 0.8f * ((night * 2f) - 1f);
        _shadows.SelfModulate = new Color(1, 1, 1, strength);
        _shapes.QueueRedraw();
    }

    /// <summary>
    /// Direção da largura da sombra. Com a luz de lado, ela gira para atravessar a sombra, senão o desenho
    /// inteiro viraria um risco.
    /// </summary>
    private static Vector2 ShadowBase(Vector2 cast)
    {
        var ground = (cast * new Vector2(1f, 2f)).Normalized();
        var across = new Vector2(-ground.Y, ground.X * 0.5f) * Mathf.Sign(ground.X);
        return Vector2.Right.Lerp(across, 1f - Mathf.SmoothStep(0.1f, 0.75f, Mathf.Abs(ground.Y)));
    }

    private void DrawShadows()
    {
        if (_colony is null)
        {
            return;
        }

        var fire = _toWorld(_colony.Camp);
        var flicker = 1f + (0.07f * Mathf.Sin((float)_clock * 9f)) + (0.05f * Mathf.Sin((float)_clock * 15.7f));

        // Juntas por desenho, as sombras chegam à placa de vídeo em poucos lotes; a ordem entre elas não aparece.
        _casters.Sort((a, b) => RuntimeHelpers.GetHashCode(a.Texture).CompareTo(RuntimeHelpers.GetHashCode(b.Texture)));
        _contacts.Clear();
        foreach (var (texture, rect, region, ground, side) in _casters)
        {
            var cast = _sunShadow;
            var color = new Color(0, 0, 0, 1);
            if (_night >= 0.5f)
            {
                // À noite só a fogueira projeta sombra, para fora e cada vez mais fraca.
                var away = (ground - fire) * new Vector2(1f, 2f);
                var distance = away.Length();
                if (distance is < 12f or > 330f || !_colony.IsFireLit)
                {
                    continue;
                }

                cast = away / distance * new Vector2(1f, 0.5f) * (0.75f + (distance / 260f)) * flicker;
                color.A = 1f - (distance / 330f);
            }

            var width = rect.Size.X;
            _shapes.DrawSetTransformMatrix(new Transform2D(ShadowBase(cast) * side, -cast, ground));
            if (region is { } source)
            {
                _shapes.DrawTextureRectRegion(texture, rect, source, color);
            }
            else
            {
                _shapes.DrawTextureRect(texture, rect, false, color);
            }

            if (IsClose)
            {
                _contacts.Add((ground, Mathf.Min(width * 0.3f, 22f), color with { A = color.A * 0.55f }));
            }
        }

        // Contato com o chão.
        foreach (var (ground, reach, color) in _contacts)
        {
            _shapes.DrawSetTransform(ground, 0f, new Vector2(1f, 0.45f));
            _shapes.DrawTextureRect(SoftDot, new Rect2(-reach, -reach, reach * 2f, reach * 2f), false, color);
        }

        _shapes.DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Falso com a câmera longe, quando os detalhes miúdos não se veriam.</summary>
    private bool IsClose => _zoom >= FarZoom;

    /// <summary>Cena de chegada em andamento; enquanto existe, ela decide onde as pessoas aparecem.</summary>
    public Arrival? Arrival { get; set; }

    /// <summary>Quanta terra há em um ponto do mundo, de 0 (água) a 1.</summary>
    public Func<Vector2, float> LandAt { get; set; } = _ => 1f;

    /// <summary>Quanto uma célula já aparece, de 0, ainda coberta, a 1.</summary>
    public Func<GridPosition, float> SeenAt { get; set; } = _ => 1f;

    /// <summary><paramref name="cast"/> traz os nomes do cenário na ordem das folhas de desenho.</summary>
    public void Show(Colony colony, ScenarioArrival route, IReadOnlyList<string> cast, IReadOnlyList<GridPosition> hills, Func<GridPosition, Vector2> toWorld)
    {
        _colony = colony;

        // O lugar de cada célula é perguntado muitas vezes por quadro; aqui se guarda a resposta.
        var (wide, places) = (colony.Map.Width, colony.Map.Positions().Select(toWorld).ToArray());
        _toWorld = cell => colony.Map.Contains(cell) ? places[(cell.Y * wide) + cell.X] : toWorld(cell);
        _boat = toWorld(route.Mooring);
        _passing = (toWorld(route.VisitorMooring), toWorld(route.Sea) + toWorld(route.VisitorMooring) - _boat);
        _cast = cast;
        _familyLooks.Clear();
        _seenSince.Clear();
        foreach (var person in colony.People)
        {
            // Quem já estava na partida aparece de uma vez, mesmo com ela aberta em pausa; só quem chega depois surge aos poucos.
            _seenSince[person.Id] = -1;
        }

        _facing.Clear();
        _offsets.Clear();
        _ways.Clear();
        _standingSpots.Clear();
        _shuffles.Clear();
        _shoreSpots.Clear();
        _animalLooksLeft.Clear();
        _lastWorkFrame.Clear();
        _soldBefore = colony.MarketDays.Sum(d => d.Sold);
        ForgetMotion();
        ForgetWolves();
        ForgetSounds();
        PlaceLandmarks(hills);
        ShowLandscape(colony, route);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _rocks =
        [
            .. colony.Map.Positions()
                .Where(p => colony.Map.GetTerrain(p) == TerrainType.Rock && colony.NodeAt(p) is null)
                .Select(p => (Cell: p, Roll: Sprites.Vary(p.X, p.Y, 1, 10)))
                .Where(r => r.Roll < 8)
                .Select(r => (
                    r.Cell,
                    toWorld(r.Cell) + Jitter(r.Cell, 8),
                    r.Roll < 4 ? "rock_large" : "rock_small")),
        ];
    }

    /// <summary>A roupa de pele sai do baú com o frio, no outono e no inverno; no calor cada um mostra a sua.</summary>
    /// <summary>Se o ar está frio a ponto de a respiração aparecer.</summary>
    public bool ShowsBreath => _colony!.Temperature < BreathBelow;

    public bool WearsCoat(Person person) => _colony!.Season is Season.Autumn or Season.Winter && _colony.HasCoat(person);

    /// <summary>
    /// Redesenha. <paramref name="minuteFraction"/> suaviza o movimento entre dois minutos, e
    /// <paramref name="delta"/> move as animações, zero em pausa.
    /// </summary>
    public void Refresh(float minuteFraction, double delta)
    {
        _minuteFraction = minuteFraction;
        _clock += delta;
        MoveToSpots(delta);
        RefreshLandscape(delta);
        if (delta > 0)
        {
            AdvanceStrides(delta);
            UpdateWolves(delta);
            SoundWork();
            SoundSales();
            SoundAnimals();
        }

        QueueRedraw();
    }

    /// <summary>Mostra como ficaria a construção escolhida; nulo esconde.</summary>
    public void SetGhost(BuildingKind? kind, GridPosition cell, bool isAllowed) =>
        _ghost = kind is { } value ? (value, cell, isAllowed) : null;

    /// <summary>Seta com a ponta no lugar que o passo atual sugere; nulo esconde.</summary>
    public void SetMarker(Vector2? tip, double delta)
    {
        _marker = tip;
        _markerClock += delta;
    }

    public Vector2 PositionOf(Person person)
    {
        if (Arrival is not null)
        {
            return Arrival.PersonAt(person.Id - 1).Position;
        }

        var from = _toWorld(person.Position);
        if (_colony is null || _colony.StepAt(person, _minuteFraction) is not { To: { } target } step)
        {
            return from;
        }

        return _toWorld(step.From).Lerp(_toWorld(target), step.Progress) + BendOf(person, step);
    }

    public Vector2 PositionOf(Animal animal)
    {
        var from = _toWorld(animal.Position);
        if (animal.StepTarget is not { } target)
        {
            return from;
        }

        return from.Lerp(_toWorld(target), Mathf.Clamp((animal.StepElapsed + _minuteFraction) / _colony!.StepMinutesOf(animal), 0f, 1f));
    }

    public override void _Draw()
    {
        if (_colony is null)
        {
            return;
        }

        _snow = (float)_colony.SnowCover / ClimateRule.FullSnow;

        // Só se desenha o que aparece na tela, e o detalhe acompanha a aproximação da câmera.
        var toScreen = GetCanvasTransform();
        _zoom = toScreen.Scale.X;
        _screen = (toScreen.AffineInverse() * GetViewportRect()).Grow(ScreenMargin);

        // De trás para a frente, pela altura na tela.
        _casters.Clear();
        _drawn.Clear();
        DrawPaws();
        DrawFootprints();
        DrawSelection();
        var items = new List<(float Depth, Action Draw)>();
        foreach (var (cell, position, sprite) in _rocks.Where(r => _screen.HasPoint(r.Position) && SeenAt(r.Cell) > 0f))
        {
            items.Add((position.Y, Veiled(cell, () => DrawSprite(sprite, position))));
        }

        AddLandmarks(items);
        AddLitter(items);

        foreach (var node in _colony.Nodes.Where(n => n.Kind is not (NodeKind.FreshWater or NodeKind.Wreck) && SeenAt(n.Position) > 0f))
        {
            var at = _toWorld(node.Position) + Jitter(node.Position, node.Kind switch
            {
                NodeKind.Tree => 9,
                NodeKind.Boulder => 5,
                _ => 0,
            });
            if (_screen.HasPoint(at))
            {
                items.Add((at.Y, Veiled(node.Position, DrawAs(new Pick(node.Position, new Thing(ThingKind.Node, node.Id)), () => DrawNode(node, at)))));
            }
        }

        foreach (var building in _colony.Buildings)
        {
            var at = _toWorld(building.Position);
            if (building.Kind == BuildingKind.Field)
            {
                AddField(building, at, items);
                continue;
            }

            if (PenSpriteOf(building.Kind) is { } pen)
            {
                AddPen(building, pen, at, items);
                continue;
            }

            items.Add((at.Y, DrawAs(PickOf(building), () => DrawBuilding(building, at))));
            if (building is { Kind: BuildingKind.Tent, IsComplete: true })
            {
                AddComforts(building, at, items);
                AddTradeSign(building, at, items);
            }

            if (building == _colony.Market)
            {
                AddGoodsOnSale(at, items);
            }

            if (building is { Kind: BuildingKind.Workshop, IsComplete: true })
            {
                AddWorkshop(building, at, items);
            }

            if (building is { Kind: BuildingKind.Benches, IsComplete: true })
            {
                AddBenches(building.Position, items);
                if (_colony.IsFeasting)
                {
                    // A mesa posta, enquanto a festa dura.
                    items.Add((at.Y + 1f, () =>
                    {
                        DrawSprite("meat", at + new Vector2(-8, -13), 0.8f);
                        DrawSprite("basket", at + new Vector2(9, -14), 0.75f);
                        DrawSprite("fish_basket", at + new Vector2(1, -8), 0.7f);
                    }
                    ));
                }
            }
        }

        if (Arrival is null)
        {
            var camp = _toWorld(_colony.Camp);
            items.Add((camp.Y, DrawAs(CampPick, () => DrawFireplace(camp))));
            if (_colony.Mission != MissionStage.Landing && _colony.CraftPosition == _colony.Camp)
            {
                items.Add((camp.Y + 40f, () => DrawCraft(camp)));
            }

            AddStoredGoods(items);
            AddRack(items);
            AddSeatLogs(items);
        }

        var boat = Arrival?.Boat ?? _boat + (_colony.Wreck is null ? Swell(0f) : Vector2.Zero);
        if (BoatModel is { } model)
        {
            items.Add((boat.Y - 20f, DrawAs(BoatPick(0), () => DrawSprite(model, boat))));
        }

        if (_colony.Wreck is not null)
        {
            // As pedras do choque ficam na frente do casco.
            items.Add((_boat.Y - 19f, () => DrawSprite("reef", _boat)));
        }

        if (_colony.Vow is { } vow)
        {
            var post = _toWorld(vow.Place);
            items.Add((post.Y, DrawAs(VowPick(vow), () => DrawSprite("vow", post))));
        }

        if (StreetSign is { } sign)
        {
            items.Add((sign.Y, DrawAs(StreetPick, () => DrawSprite("street_sign", sign, 1.3f))));
        }

        foreach (var (relic, name) in Relics.Where(r => SeenAt(r.Relic.Place) > 0f))
        {
            var at = _toWorld(relic.Place);
            items.Add((at.Y, Veiled(relic.Place, DrawAs(RelicPick(relic), () => DrawSprite(name, at)))));
        }

        if (PassingBoat is { } passing)
        {
            items.Add((passing.Y - 20f, DrawAs(BoatPick(1), () => DrawSprite("boat", passing))));
        }

        foreach (var animal in _colony.Animals.Where(a => PresenceOf(a) > 0f))
        {
            var at = PositionOf(animal);
            if (_colony.Buildings.FirstOrDefault(b => b.Id == animal.PenId) is { } pen)
            {
                // De noite os bichos dormem na casinha, que fica na célula do fundo.
                if (_colony.IsNight || (animal.Position == pen.Position && animal.StepTarget is null))
                {
                    continue;
                }

                at += new Vector2((animal.Id % 3 * 7) - 7, (animal.Id % 2 * 5) - 9);
                items.Add((Math.Min(at.Y, _toWorld(pen.Position).Y + PenFrontDepth - 1f), () => DrawAnimal(animal, at)));
                continue;
            }

            items.Add((at.Y, () => DrawAnimal(animal, at)));
        }

        AddGame(items);
        AddLandscape(items);
        foreach (var person in Present.Where(p => !IsInside(p)))
        {
            var at = PositionOf(person) + (Arrival is null ? _offsets.GetValueOrDefault(person.Id) : Vector2.Zero);
            items.Add((at.Y + 1f, () => DrawPerson(person, at)));
        }

        foreach (var (_, draw) in items.OrderBy(i => i.Depth))
        {
            draw();
        }

        ShowFounderThrough();
        if (Arrival is null && _colony.IsFireLit)
        {
            DrawSmoke(_toWorld(_colony.Camp));
            if (_zoom >= NearZoom && _colony.IsNight)
            {
                DrawSparks(_toWorld(_colony.Camp));
            }
        }

        if (IsClose && !_colony.IsNight && !_colony.IsRaining)
        {
            DrawGulls();
        }

        // Por cima do que foi desenhado, para a copa não esconder a resposta ao clique.
        if (OrderMark is var (place, reach, color))
        {
            DrawRing(place, reach, color);
        }

        if (_marker is { } marker && Arrival is null)
        {
            var tip = marker + new Vector2(0, -(Mathf.Abs(Mathf.Sin((float)_markerClock * 3f)) * 10f));
            DrawColoredPolygon(
                [tip, tip + new Vector2(-11, -15), tip + new Vector2(-4, -15), tip + new Vector2(-4, -28), tip + new Vector2(4, -28), tip + new Vector2(4, -15), tip + new Vector2(11, -15)],
                new Color("d9b25a"));
        }

        DrawCampGhost();
        if (_ghost is { } ghost)
        {
            var tint = ghost.IsAllowed ? new Color(0.75f, 1f, 0.75f, 0.65f) : new Color(1f, 0.45f, 0.4f, 0.55f);
            if (ghost.Kind == BuildingKind.Field)
            {
                DrawFieldGhost(ghost.Cell, tint);
            }
            else if (PenSpriteOf(ghost.Kind) is { } pen)
            {
                DrawSprite($"{pen}_back", _toWorld(ghost.Cell) + PenCenter, 1f, tint);
                DrawSprite($"{pen}_front", _toWorld(ghost.Cell) + PenCenter, 1f, tint);
            }
            else
            {
                DrawSprite(SpriteFor(ghost.Kind, _colony.Founder.Id), _toWorld(ghost.Cell), 1f, tint);
                foreach (var side in ghost.Kind == BuildingKind.Benches ? Colony.BenchSides : [])
                {
                    DrawSprite(side.X == 0 ? "bench_a" : "bench_b", _toWorld(new GridPosition(ghost.Cell.X + side.X, ghost.Cell.Y + side.Y)), 1f, tint);
                }
            }
        }
    }

    private static Vector2 Jitter(GridPosition cell, int amount) => amount == 0
        ? Vector2.Zero
        : new Vector2(
            Sprites.Vary(cell.X, cell.Y, 2, (2 * amount) + 1) - amount,
            (Sprites.Vary(cell.X, cell.Y, 3, (2 * amount) + 1) - amount) / 2f);

    private void SoundWork()
    {
        foreach (var person in _colony!.People)
        {
            if (WorkTargetOf(person) is not { } target)
            {
                _lastWorkFrame.Remove(person.Id);
                continue;
            }

            var frame = WorkFrameOf(person);
            var isNew = _lastWorkFrame.TryGetValue(person.Id, out var last) && last != frame;
            _lastWorkFrame[person.Id] = frame;
            var isTending = person.Order!.Kind is OrderKind.Tend or OrderKind.Capture || WorkshopOf(person) is not null && person.Cargo?.Resource == ResourceKind.Food;
            var heard = FarmTaskOf(person) is { } farming ? FarmSoundOf(farming, frame)
                : person.Order.Kind == OrderKind.Write ? frame == ReachFrame ? "write" : null
                : person.Order.Kind == OrderKind.Track ? null
                : IsSweeping(person) ? frame == ReachFrame ? "rustle" : null
                : isTending || IsScraping(person) is not null || _colony.HuntStageOf(person) == HuntStage.Dressing ? frame == ReachFrame ? "rustle" : null
                : SoundOf(frame, _colony.NodeAt(target)?.Kind);
            if (isNew && heard is { } sound)
            {
                Sounded?.Invoke(sound, PositionOf(person));
            }
        }
    }

    /// <summary>Som do quadro em que o golpe acerta; nulo nos quadros de preparo.</summary>
    private static string? SoundOf(int frame, NodeKind? target) => (frame, target) switch
    {
        (HammerFrame + 1, NodeKind.Boulder) => "stone",
        (HammerFrame + 1, _) => "hammer",
        (AxeFrame + 1, _) => "chop",
        (SpearFrame + 1, _) => "strike",
        (FishFrame + 1, _) => "splash",
        (ReachFrame, NodeKind.FreshWater) => "water",
        (ReachFrame, NodeKind.FishSpot) => "splash",
        (ReachFrame, null) => "strike",
        (ReachFrame, _) => "rustle",
        _ => null,
    };

    /// <summary>Leva cada pessoa, sem saltos, ao lugar que ela ocupa em volta do que está fazendo.</summary>
    private void MoveToSpots(double delta)
    {
        foreach (var id in _standingSpots.Keys.Where(id => Present.All(p => p.Id != id)).ToList())
        {
            _standingSpots.Remove(id);
        }

        var things = ThingsOnTheGround().Select(t => t.Grow(BodyRoom)).ToList();
        foreach (var person in Present)
        {
            _seenSince.TryAdd(person.Id, _clock);
            FollowWay(person);
            ApproachSpot(person, FreeSpotOf(person), delta);
            StayOutside(person, things, (float)delta);
        }
    }

    /// <summary>Sem lugar nos troncos, o chão em volta: no 2D, quem se senta sempre mostra o rosto.</summary>
    private static readonly Vector2[] StorySpots =
        [new(-48, -8), new(34, -16), new(4, -36), new(-30, -20), new(50, 4), new(-58, 12), new(26, -34), new(-16, -44)];

    /// <summary>Deslocamento a partir do centro da célula em que a pessoa está.</summary>
    private Vector2 SpotOf(Person person)
    {
        Vector2[] around = [new(34, 14), new(-32, 16), new(-26, -18), new(30, -18)];
        var index = (person.Id - 1) % around.Length;
        if (GestureShownBy(person) is { } gesture)
        {
            return GestureSpotOf(person, gesture);
        }

        if (IsOnBench(person))
        {
            return BenchSpotOf(person);
        }

        if (_colony!.IsByTheFire(person))
        {
            return _toWorld(_colony.Camp) - _toWorld(person.Position)
                + (LogSeatOf(person) is { } seat ? seat + new Vector2(0, Is3D ? 0 : -5) : StorySpots[(person.Id - 1) % StorySpots.Length]);
        }

        if (StallOf(person) is { } stall)
        {
            return CounterSpotOf(person, stall);
        }

        if (WorkshopOf(person) is { } workshop)
        {
            return WorkblockSpotOf(person, workshop);
        }

        if (BoardOf(person) is { } board)
        {
            return BoardSpotOf(person, board);
        }

        if (PlaceOfWork(person) is not { } target)
        {
            if (_colony!.BuildingAt(person.Position) is { Kind: BuildingKind.Storehouse, IsComplete: true })
            {
                // Quem espera no armazém fica diante dele, e não sobre o telhado.
                return new Vector2(-36 + (index * 24), 36 - (index % 2 * 5));
            }

            return person.Position == _colony.Camp && person.StepTarget is null ? around[index]
                : Lanes[person.Id % Lanes.Length];
        }

        var fromTarget = _toWorld(target) - _toWorld(person.Position);
        if (person.Order!.Kind == OrderKind.Farm)
        {
            return fromTarget + FarmerSpot;
        }

        if (_colony!.BuildingAt(target) is { } site && PenSpriteOf(site.Kind) is not null)
        {
            // Diante da porteira, do lado de fora.
            var gate = _toWorld(new GridPosition(target.X, target.Y + 1)) - _toWorld(person.Position);
            return gate + (person.Order!.Kind is OrderKind.Build or OrderKind.Repair
                ? FenceSpots[index]
                : new Vector2((index * 9) - 14, (index % 2 * 6) - 6));
        }

        if (person.Order!.Kind == OrderKind.Pastime)
        {
            return fromTarget + PastimeSpotOf(person, index);
        }

        if (person.Order.Kind == OrderKind.Clean)
        {
            return SweeperSpot(person, target);
        }

        if (person.Order.Kind == OrderKind.LightFire)
        {
            return fromTarget + new Vector2(index % 2 == 0 ? 23 : -14, index % 2 == 0 ? 7 : -17);
        }

        if (person.Order.Kind is OrderKind.Build or OrderKind.Craft or OrderKind.Repair)
        {
            // O lado de sempre; se ele cai em outra construção, o próximo livre.
            return fromTarget + OpenSpot(target, BuilderSpots.Skip(index).Concat(BuilderSpots.Take(index)));
        }

        if (person.Order.Kind is OrderKind.Hunt or OrderKind.Capture)
        {
            // Junto do bicho caído, a pessoa se ajoelha ao alcance das mãos.
            var reach = _colony!.Carcasses.FirstOrDefault(c => c.Id == person.Order.TargetId)?.Kind switch { AnimalKind.Rabbit => 21, not null => 31, _ => 34 };
            return fromTarget + new Vector2(fromTarget.X > 0 ? -reach : reach, 5);
        }

        return _colony!.NodeAt(target)?.Kind switch
        {
            // Na margem, com a água à frente.
            NodeKind.FreshWater or NodeKind.FishSpot => ShoreSpotOf(person, target, 0f) ?? (fromTarget * 0.3f),
            NodeKind.Boulder => fromTarget + new Vector2(fromTarget.X > 0 ? -34 : 34, 9),
            _ => fromTarget + new Vector2(fromTarget.X > 0 ? -22 : 22, 7),
        };
    }

    /// <summary>A obra ou a fonte em que a pessoa já está trabalhando; nulo se ela anda ou descansa.</summary>
    private GridPosition? WorkTargetOf(Person person) =>
        person.IsTakingBreak || person.Refreshing is not null || person.Gesture is not null || (person.StoringMinutes > 0 && WorkshopOf(person) is null)
            || _colony!.IsWaitingForMaterial(person) || _shuffles.ContainsKey(person.Id)
            ? null
            : PlaceOfWork(person);

    /// <summary>O mesmo lugar, também enquanto a pessoa se ajeita nele ou faz uma pausa.</summary>
    private GridPosition? PlaceOfWork(Person person)
    {
        if (Arrival is not null || !person.IsAlive || person.StepTarget is not null
            || person.Order is not { } order)
        {
            return null;
        }

        if (WorkshopOf(person) is { } workshop)
        {
            return workshop.Position;
        }

        if (BoardOf(person) is { } board)
        {
            return board.Position;
        }

        var target = order.Kind switch
        {
            OrderKind.Build when person.Cargo is { Use: CargoUse.ForSite } || Colony.IsPickingUp(person) => null,
            OrderKind.Build or OrderKind.Repair => WorkCellOf(order.TargetId),
            OrderKind.LightFire when person.Cargo is null => _colony!.Camp,
            OrderKind.Farm => FarmCellOf(person),
            OrderKind.Clean when person.Cargo is null => order.Cell,
            OrderKind.Tend or OrderKind.Slaughter when person.Cargo is null => WorkCellOf(order.TargetId),
            OrderKind.Gather => _colony!.Nodes.FirstOrDefault(n => n.Id == order.TargetId)?.Position,
            OrderKind.Craft => _colony!.CraftPosition,
            OrderKind.Pastime => PastimePlaceOf(person),
            OrderKind.Hunt or OrderKind.Capture when person.Cargo is null => _colony!.Animals.FirstOrDefault(
                a => a.Id == order.TargetId && a is { StepTarget: null, FleeTarget: null, LeaderId: null })?.Position
                ?? _colony.Carcasses.FirstOrDefault(c => c.Id == order.TargetId)?.Position,
            OrderKind.Track => TrackAhead(person),
            _ => null,
        };
        return target is { } cell && person.Position.DistanceTo(cell) <= 1 ? cell : null;
    }

    /// <summary>A célula de uma construção em que se trabalha; no cercado, a que fica atrás da porteira.</summary>
    private GridPosition? WorkCellOf(int? buildingId) =>
        _colony!.Buildings.FirstOrDefault(b => b.Id == buildingId) is not { } building ? null
        : PenSpriteOf(building.Kind) is null ? building.Position
        : _colony.GateOf(building) is var gate ? new GridPosition(gate.X, gate.Y - 1) : null;

    /// <summary>Nome dos desenhos de um cercado; nulo para as construções de uma célula.</summary>
    private static string? PenSpriteOf(BuildingKind kind) => kind switch
    {
        BuildingKind.HenHouse => "hen_house",
        BuildingKind.PigPen => "pig_pen",
        BuildingKind.Field => FieldSprite,
        _ => null,
    };

    /// <summary>O fundo do cercado fica atrás dos bichos, e a cerca da frente, diante deles.</summary>
    private void AddPen(Building pen, string sprite, Vector2 at, List<(float Depth, Action Draw)> items)
    {
        var center = at + PenCenter;
        if (pen.IsComplete)
        {
            items.Add((at.Y + 4f, DrawAs(PickOf(pen), () => DrawSprite($"{sprite}_back", center, 1f, WearOf(pen)))));
            items.Add((at.Y + PenFrontDepth, DrawAs(PickOf(pen), () =>
            {
                DrawSprite($"{sprite}_front", center, 1f, WearOf(pen));
                DrawRepairSign(pen, center - new Vector2(0, 62));
            }
            )));
            return;
        }

        var progress = (float)pen.WorkDone / _colony!.Rules.Buildings[pen.Kind].WorkMinutes;
        items.Add((at.Y + 8f, DrawAs(PickOf(pen), () =>
        {
            DrawSprite($"{sprite}_work_{(progress < 0.5f ? 0 : 1)}", center);
            DrawWorkBadge(center + new Vector2(-27, -68), center + new Vector2(-16, -70), progress);
        }
        )));
    }

    /// <summary>A madeira escurece conforme se gasta.</summary>
    private Color WearOf(Building building) =>
        new Color(0.62f, 0.58f, 0.54f).Lerp(Colors.White, Mathf.Clamp(building.Condition / (float)_colony!.Rules.Upkeep.RepairBelow, 0f, 1f));

    private void DrawRepairSign(Building building, Vector2 at)
    {
        if (_colony!.IsLeaking(building))
        {
            DrawSprite("icon_hammer", at, 0.8f);
        }
    }

    private string SpriteFor(BuildingKind kind, int? ownerId) => kind == BuildingKind.Tent
        ? $"tent_{(ownerId is { } id && _colony!.FindPerson(id) is { } owner ? TentLookOf(owner) : 0)}"
        : kind.ToString().ToLowerInvariant();

    /// <summary>Os moradores e quem está de passagem.</summary>
    private IEnumerable<Person> Present => _colony!.People.Concat(_colony.Visitors);

    /// <summary>Folha de desenho da pessoa: a do seu lugar no cenário, para o rosto combinar com o nome.</summary>
    private int LookOf(Person person)
    {
        if (person.ParentIds.Count > 0)
        {
            return FamilyLookOf(person);
        }

        // O fundador pode ter qualquer nome; quem o sucede continua com o próprio rosto.
        if (person.Id == FounderId)
        {
            return person.Look ?? 0;
        }

        for (var i = 1; i < _cast.Count; i++)
        {
            if (_cast[i] == person.Name)
            {
                return YieldTo(_colony!.FindPerson(FounderId)?.Look, i % PersonLooks);
            }
        }

        // As aparências alternam homem e mulher.
        var look = (person.Id - 1) % PersonLooks;
        look = look % 2 == 1 == person.IsWoman ? look : (look + 1) % PersonLooks;

        // Duas aparências só existem em gente grande: quem chegou criança fica com outra, e não troca de rosto ao crescer.
        return look is 7 or 10 && (person.AdopterIds.Count > 0 || _colony!.StageOf(person) < Domain.Succession.LifeStage.Adult) ? look + 2 : look;
    }

    /// <summary>Quem viria com a aparência que o jogador escolheu recebe outra, para não haver dois iguais desde o começo.</summary>
    private static int YieldTo(int? taken, int look) => look != taken ? look : look switch
    {
        5 or 9 => 11,
        11 => 9,
        _ => 0,
    };

    /// <summary>Cor da barraca, que acompanha o dono; a de quem fundou o lugar é sempre a mesma.</summary>
    public int TentLookOf(Person owner) => (owner.Id == FounderId ? 0 : LookOf(owner)) % TentLooks;

    /// <summary>Minutos que o barco navega depois do fim da partida, quando o relógio já parou.</summary>
    public float SailedMinutes { get; set; }

    /// <summary>Lugar do barco de passagem; nulo quando não há nenhum. Ele desacelera ao chegar e acelera ao partir.</summary>
    public Vector2? PassingBoat
    {
        get
        {
            if (Arrival is not null || _colony?.Boat is not { } boat)
            {
                return null;
            }

            var now = _colony.Time.TotalMinutes + _minuteFraction + SailedMinutes;
            if (_colony.IsOver && boat.LeftAt + _colony.Rules.Visits.SailMinutes <= now)
            {
                return null;
            }

            var away = Mathf.Clamp((boat.LeftAt is { } left ? now - left : boat.LandsAt - now) / _colony.Rules.Visits.SailMinutes, 0f, 1f);
            var swell = new Vector2(0, Mathf.Sin((float)_clock * 1.7f) * 1.2f);
            return _passing.Mooring.Lerp(_passing.Sea, away * away) + swell;
        }
    }

    private bool IsInside(Person person) => _colony!.IsAboard(person) || IsInsideTent(person);

    private bool IsInsideTent(Person person) =>
        Arrival is null && _colony!.IsInTent(person);

    /// <summary>Quem dá o último passo para dentro da própria barraca some aos poucos; quem desembarca surge aos poucos.</summary>
    private float OpacityOf(Person person) =>
        Arrival is null && person is { StepTarget: { } step, Order.Kind: OrderKind.Rest }
        && _colony!.TentOf(person)?.Position == step
            ? 1f - _colony.StepProgress(person, _minuteFraction)
            : (float)Mathf.Clamp((_clock - _seenSince.GetValueOrDefault(person.Id, -1)) / 0.8, 0, 1);

    /// <summary>Um banco em cada lado da mesa, onde o chão está livre.</summary>
    private void AddBenches(GridPosition table, List<(float Depth, Action Draw)> items)
    {
        foreach (var side in Colony.BenchSides.Where(s => _colony!.HasBench(table, s)))
        {
            var at = _toWorld(new GridPosition(table.X + side.X, table.Y + side.Y));
            var seat = new GridPosition(table.X + side.X, table.Y + side.Y);
            items.Add((at.Y - 14f, DrawAs(PickOf(_colony!.BuildingAt(table)!) with { Cell = seat }, () => DrawSprite(side.X == 0 ? "bench_a" : "bench_b", at))));
        }
    }

    /// <summary>Lugar no banco: quem está no canto da mesa se senta ao lado de quem está no meio.</summary>
    private Vector2 BenchSpotOf(Person person)
    {
        var table = _colony!.LeisurePosition;
        var (dx, dy) = (person.Position.X - table.X, person.Position.Y - table.Y);
        const float Side = 0.32f;
        var (x, y) = (dx, dy) switch
        {
            (0, -1) => (-Side, -1f),
            (1, -1) => (Side, -1f),
            (1, 0) => (1f, -Side),
            (1, 1) => (1f, Side),
            (0, 1) => (Side, 1f),
            (-1, 1) => (-Side, 1f),
            (-1, 0) => (-1f, Side),
            (-1, -1) => (-1f, -Side),
            _ => ((float)dx, (float)dy),
        };
        var side = _toWorld(new GridPosition(table.X + 1, table.Y)) - _toWorld(table);
        var down = _toWorld(new GridPosition(table.X, table.Y + 1)) - _toWorld(table);
        return (side * (x - dx)) + (down * (y - dy)) + new Vector2(0, Is3D ? 0 : -6);
    }

    private bool IsOnBench(Person person) =>
        IsSitting(person) && _colony!.IsBenchSeat(person.Position);

    /// <summary>Quem lidera só se senta nos bancos ou quando já largou o dia com os outros: à espera do jogador, fica de pé.</summary>
    private bool IsSitting(Person person) => Arrival is null && (person.IsFounder
        ? _colony!.IsFounderOnBench || (_colony.IsFounderHelping && (_colony.IsEvening || _colony.IsUpLate(person)) && _colony.IsAtLeisure(person))
        : _colony!.IsAtLeisure(person)) && !_colony!.IsAtWedding(person) && !IsOnWatch(person);

    /// <summary>Senta para descansar, para comer, na roda e, sem barraca, para dormir.</summary>
    private bool IsSeated(Person person) =>
        person.IsTakingBreak || person.Refreshing is { Need: NeedKind.Food } || IsSitting(person) || IsDozing(person) || IsSittingByTheSea(person);

    /// <summary>Quem passa a noite ao relento cochila sentado.</summary>
    private bool IsDozing(Person person) => Arrival is null && _colony!.IsNight && person is { IsAlive: true, StepTarget: null, Refreshing: null, Gesture: null }
        && !IsOnWatch(person) && !_colony.IsUpLate(person) && !_colony.IsAtWedding(person) && (person.Order?.Kind == OrderKind.Rest || (person.Order is null && !person.IsFounder));

    private void AddStoredGoods(List<(float Depth, Action Draw)> items)
    {
        var warehouses = _colony!.Buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }).ToList();
        foreach (var warehouse in warehouses)
        {
            AddGoods(items, _toWorld(warehouse.Position), isWarehouse: true);
        }

        if (warehouses.Count == 0)
        {
            AddGoods(items, _toWorld(_colony.Camp), isWarehouse: false);
        }
    }

    /// <summary>Lugar de cada recurso guardado, em volta do armazém ou, antes dele, da fogueira.</summary>
    private static (ResourceKind Resource, string Sprite, Vector2 Corner)[] GoodsCorners(bool isWarehouse) =>
    [
        (ResourceKind.Water, "barrel", isWarehouse ? new Vector2(-34, 9) : new Vector2(-56, 13)),
        (ResourceKind.Food, "basket", isWarehouse ? new Vector2(-6, 23) : new Vector2(-38, 25)),
        (ResourceKind.Wood, "logs", isWarehouse ? new Vector2(36, 10) : new Vector2(56, 13)),
        (ResourceKind.Stone, "stones", isWarehouse ? new Vector2(18, 24) : new Vector2(38, 25)),
        (ResourceKind.Hide, "hides", isWarehouse ? new Vector2(-30, 26) : new Vector2(0, 32)),
    ];

    /// <summary>Onde há volumes no chão, para ninguém ficar em cima deles.</summary>
    private IEnumerable<Vector2> GoodsPlaces()
    {
        var warehouses = _colony!.Buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }).ToList();
        var centers = warehouses.Count > 0 ? warehouses.Select(w => _toWorld(w.Position)) : [_toWorld(_colony.Camp)];
        return centers.SelectMany(c => GoodsCorners(warehouses.Count > 0).Select(g => c + g.Corner + new Vector2(0, 5)));
    }

    /// <summary>Até quatro volumes de cada recurso, conforme o estoque enche.</summary>
    private void AddGoods(List<(float Depth, Action Draw)> items, Vector2 center, bool isWarehouse)
    {
        foreach (var (sprite, at) in PilesAt(center, isWarehouse))
        {
            items.Add((at.Y, DrawAs(OwnerOfGoods(center), () => DrawSprite(sprite, at))));
        }
    }

    private IEnumerable<(string Name, Vector2 At)> PilesAt(Vector2 center, bool isWarehouse)
    {
        foreach (var (resource, sprite, corner) in GoodsCorners(isWarehouse))
        {
            var amount = _colony!.Stock[resource];
            var full = resource == ResourceKind.Hide ? 12 : _colony.StorageCapacity;
            var piles = amount == 0 ? 0 : Math.Clamp(Mathf.CeilToInt(4f * amount / full), 1, 4);
            for (var i = 0; i < piles; i++)
            {
                yield return (sprite, center + corner + new Vector2((i % 2 * 13) - 6, (i / 2 * 8) + (i % 2 * 4)));
            }
        }
    }

    /// <summary>Folhas da planta hoje; a neve entra depois, por cima. Pinheiros não mudam.</summary>
    private string WithLeaves(string sprite, GridPosition cell) => (sprite, Foliage.StageOf(_colony!, cell)) switch
    {
        ("oak", "_winter") => "oak_bare",
        ("oak", "_autumn") => "oak_autumn",
        ("bush", "_winter" or "_autumn") => "bush_autumn",
        _ => sprite,
    };

    private void DrawNode(ResourceNode node, Vector2 at)
    {
        if (node.Kind == NodeKind.BerryBush)
        {
            DrawSprite(WithLeaves("bush", node.Position), at, 1f, Colors.White, WindAt(at));
            for (var i = 0; i < node.Amount && IsClose; i++)
            {
                DrawSprite("berry", at + new Vector2(
                    Sprites.Vary(node.Id, i, 5, 29) - 14, -4 - Sprites.Vary(node.Id, i, 6, 14)));
            }

            DrawInsects(node, at);

            return;
        }

        if (node.Kind == NodeKind.FishSpot)
        {
            DrawShoal(node, at);
            return;
        }

        if (node.Kind == NodeKind.Boulder)
        {
            // A rocha diminui conforme a pedra é retirada, até sobrar cascalho.
            var left = (float)node.Amount / _colony!.Rules.Nodes[node.Kind].Capacity;
            DrawSprite(left > 0.5f ? "rock_large" : left > 0 ? "rock_small" : "pebbles", at, left > 0.5f ? 0.9f : 1f);
            return;
        }

        if (node.Stage == TreeStage.Stump)
        {
            DrawSprite("stump", at);
            return;
        }

        if (node.Stage == TreeStage.Seedling)
        {
            // A muda plantada fica ao lado do toco; a que nasce sozinha, em chão limpo.
            if (node.IsPlanted)
            {
                DrawSprite("stump", at);
            }

            DrawSprite("sapling", at + (node.IsPlanted ? new Vector2(11, 5) : Vector2.Zero), 1f, Colors.White, WindAt(at));
            return;
        }

        // A árvore encolhe conforme a madeira é retirada; a jovem ainda é bem menor.
        var fullness = (float)node.Amount / _colony!.CapacityOf(node);
        var growth = node.Stage == TreeStage.Young ? YoungSize : Mathf.Lerp(0.7f, 1f, fullness);
        var variation = 0.9f + (Sprites.Vary(node.Position.X, node.Position.Y, 4, 21) / 100f);
        var kind = Sprites.Vary(node.Position.X, node.Position.Y, 7, 10) switch
        {
            < 4 => "pine_a",
            < 7 => "pine_b",
            _ => "oak",
        };
        var leaves = WithLeaves(kind, node.Position);
        DrawSprite(leaves, at, TreeSize * variation * growth, Colors.White, WindAt(at));
        if (leaves == "oak_autumn" && _zoom >= NearZoom)
        {
            DrawFallingLeaves(at, node.Id);
        }
    }

    private void DrawAnimal(Animal animal, Vector2 at)
    {
        var isMoving = animal.StepTarget is not null;
        if (animal.StepTarget is { } target)
        {
            var heading = _toWorld(target).X - _toWorld(animal.Position).X;
            if (heading != 0)
            {
                _animalLooksLeft[animal.Id] = heading < 0;
            }
        }

        else if (IsWatching(animal))
        {
            _animalLooksLeft[animal.Id] = _toWorld(_colony!.Camp).X < at.X;
        }

        var side = _animalLooksLeft.GetValueOrDefault(animal.Id, animal.Id % 2 == 0) ? -1f : 1f;
        var stride = Mathf.Abs(Mathf.Sin((float)(_clock * 9) + animal.Id));
        var frame = isMoving && stride > 0.5f ? 1 : 0;
        var hop = isMoving ? stride * (animal.Kind == AnimalKind.Rabbit ? 4f : 1.2f) : 0f;
        if (animal.Kind == AnimalKind.Hen && !isMoving)
        {
            // Parada, a galinha cisca de tempos em tempos.
            var pecking = Mathf.PosMod((_clock * 0.35) + (animal.Id * 0.41), 1.0);
            frame = pecking < 0.35 && Mathf.PosMod(_clock * 3, 1.0) < 0.6 ? 1 : 0;
        }

        var name = animal.Kind == AnimalKind.Hen && animal.Id % 3 == 0 ? "hen_pale" : animal.Kind.ToString().ToLowerInvariant();
        var size = SizeOf(animal.Kind) * (_colony!.IsYoung(animal) ? 0.6f : 1f);

        // Parado, o bicho respira.
        var breath = isMoving ? 1f : 1f + (0.025f * Mathf.Sin((float)(_clock * 2.4) + animal.Id));
        var sprite = Sprites.Get($"{name}_{frame}");
        var pen = _colony.Buildings.FirstOrDefault(b => b.Id == animal.PenId);
        _drawn.Add((pen is null ? new Pick(animal.Position, new Thing(ThingKind.Animal, animal.Id)) : PickOf(pen), null, sprite.At(at, size * 0.8f)));
        if (_colony.People.FirstOrDefault(p => p.Id == animal.LeaderId) is { } leader)
        {
            // A corda de quem o leva para o cercado.
            var hand = PositionOf(leader) + _offsets.GetValueOrDefault(leader.Id) - new Vector2(0, 20);
            var neck = at + new Vector2(side * 8f * size, -12f);
            DrawPolyline([hand, hand.Lerp(neck, 0.5f) + new Vector2(0, 5), neck], new Color("8a7350"), 1.1f, true);
        }

        DrawSetTransform(at - new Vector2(0, hop), 0f, new Vector2(side, breath));
        if (PresenceOf(animal) > 0.6f)
        {
            _casters.Add((sprite.Texture, sprite.At(Vector2.Zero, size), null, at, side));
        }

        var isNightWolf = animal.Kind == AnimalKind.Wolf && _colony.IsNight;

        // Mais claro à noite, para o vulto do lobo se destacar da mata.
        DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero, size), false, (isNightWolf ? new Color(1.7f, 1.7f, 1.7f) : Colors.White) with { A = PresenceOf(animal) });
        if (isNightWolf)
        {
            // Os olhos brilham no escuro.
            DrawCircle(new Vector2(21f, -20f) * size, 0.9f, new Color(4f, 3.2f, 0.8f, PresenceOf(animal)));
        }

        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Sombras de peixes nadando em roda e, de vez em quando, um que salta.</summary>
    private void DrawShoal(ResourceNode node, Vector2 at)
    {
        for (var i = 0; i < (node.IsThin ? 1 : 2); i++)
        {
            var spread = (float)Mathf.PosMod((_clock * 0.3) + (i * 0.5) + (node.Id * 0.3), 1.0);
            DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
            DrawArc(Vector2.Zero, 6f + (spread * 20f), 0, Mathf.Tau, 28, new Color(1, 1, 1, 0.45f * (1f - spread) * _veil), 1.6f, true);
        }

        DrawSetTransform(Vector2.Zero);
        if (!IsClose)
        {
            return;
        }

        var count = FishSeenIn(node, _colony!);
        for (var i = 0; i < count; i++)
        {
            var angle = (float)(_clock * 0.7) + (i * Mathf.Tau / count) + node.Id;
            var fish = at + new Vector2(Mathf.Cos(angle) * 17f, Mathf.Sin(angle) * 8f);
            var ahead = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle) * 0.5f);
            var side = new Vector2(-ahead.Y, ahead.X);
            DrawColoredPolygon(
                [fish + (ahead * 6f), fish + (side * 2.2f), fish - (ahead * 5f), fish - (side * 2.2f)],
                new Color(0.04f, 0.2f, 0.3f, 0.6f * _veil));
        }

        var jump = (float)Mathf.PosMod((_clock * 0.22) + (node.Id * 0.37), 1.0) * 5f;
        if (count > 0 && jump < 1f)
        {
            DrawSprite("fish", at + new Vector2(12f - (jump * 24f), -Mathf.Sin(jump * Mathf.Pi) * 20f), 0.75f, Colors.White, 0.7f - (jump * 1.4f));
        }
    }

    /// <summary>Quantos peixes se veem no ponto, de nenhum a oito, conforme o que resta do cardume.</summary>
    internal static int FishSeenIn(ResourceNode shoal, Colony colony) =>
        Mathf.CeilToInt(8f * shoal.Amount / colony.Rules.Nodes[shoal.Kind].Capacity);

    /// <summary>Linha e boia da vara, ou a rede aberta sobre o cardume.</summary>
    private void DrawFishing(Person person, Vector2 at, Vector2 water, float side, bool isBack, Vector2 hand)
    {
        if (_colony!.ToolOf(person)?.Kind == ToolKind.Net)
        {
            var open = 0.75f + (0.25f * Mathf.Sin((float)(_clock * 1.6) + person.Id));
            water += (water - at).Normalized() * 9f;
            DrawSetTransform(water, 0f, new Vector2(open, open * 0.5f));
            var thread = new Color(0.8f, 0.78f, 0.68f, 0.6f);
            for (var i = 1; i <= 3; i++)
            {
                DrawArc(Vector2.Zero, i * 7f, 0, Mathf.Tau, 24, thread, 0.7f, true);
            }

            for (var i = 0; i < 8; i++)
            {
                DrawLine(Vector2.Zero, Vector2.FromAngle(i * Mathf.Pi / 4f) * 21f, thread, 0.6f, true);
            }

            DrawSetTransform(Vector2.Zero);
            var pulled = at + (hand * new Vector2(side, 1f));
            DrawPolyline([pulled, pulled.Lerp(water, 0.5f) + new Vector2(0, 4f), water], thread, 0.7f, true);
            return;
        }

        var isPulling = IsPulling(person);

        // Ponta da vara nos quadros de pesca de people.png, de frente e de costas.
        var reach = (isBack, isPulling) switch
        {
            (false, false) => new Vector2(16f, -34f),
            (false, true) => new Vector2(8.5f, -48f),
            (true, false) => new Vector2(21.5f, -58f),
            (true, true) => new Vector2(13.5f, -58f),
        };
        var tip = at + (reach * new Vector2(side, 1f));
        var floater = water + new Vector2(0, (isPulling ? -9f : 0f) + (Mathf.Sin((float)(_clock * 3)) * 1.2f));
        var middle = tip.Lerp(floater, 0.5f) + new Vector2(0, isPulling ? 0f : 9f);
        DrawPolyline([tip, middle, floater], new Color(0.9f, 0.9f, 0.86f, 0.55f), 0.5f, true);
        DrawCircle(floater, 2f, new Color("d9d5c8"));
        DrawCircle(floater - new Vector2(0, 1f), 1.5f, new Color("a8452f"));
        if (isPulling)
        {
            DrawSprite("fish", floater + new Vector2(0, 6), 0.7f, Colors.White, 1.2f);
        }
    }

    /// <summary>A cada poucos segundos quem pesca puxa a vara.</summary>
    private bool IsPulling(Person person) => Mathf.PosMod((_clock * 0.3) + (person.Id * 0.37), 1.0) > 0.8;

    private void DrawBuilding(Building building, Vector2 at)
    {
        if (building is { Kind: BuildingKind.Tent, IsComplete: true })
        {
            DrawHome(building, at);
            return;
        }

        if (building.IsComplete)
        {
            DrawSprite(building.Kind == BuildingKind.Board ? BoardLook : SpriteFor(building.Kind, building.OwnerId), at, 1f, WearOf(building));
            DrawRepairSign(building, at - new Vector2(0, building.Kind == BuildingKind.Storehouse ? 90 : 52));
            if (_colony!.IsTorchLit(building))
            {
                DrawSprite($"flame_{((int)(_clock * 7) + building.Id) % 3}", at + new Vector2(0, -37), 0.5f);
            }

            if (building.Kind == BuildingKind.Workbench)
            {
                DrawCraft(at);
            }

            return;
        }

        if (building.Kind == BuildingKind.Torch)
        {
            DrawSprite("torch_work", at);
            DrawWorkBadge(at + new Vector2(-27, -58), at + new Vector2(-16, -60), (float)building.WorkDone / _colony!.Rules.Buildings[building.Kind].WorkMinutes);
            return;
        }

        // A obra sobe por etapas: chão e esteios, paredes, caibros e telhado; na barraca, varas e lona.
        var progress = (float)building.WorkDone / _colony!.Rules.Buildings[building.Kind].WorkMinutes;
        var (name, stages, top) = building.Kind switch
        {
            BuildingKind.Tent => ("tent_work", 3, 58f),
            BuildingKind.Workbench => ("workbench_work", 2, 48f),
            BuildingKind.Benches => ("benches_work", 2, 42f),
            BuildingKind.Market => ("market_work", 2, 62f),
            BuildingKind.Workshop => ("workshop_work", 3, 70f),
            BuildingKind.Board => ("board_work", 2, 66f),
            BuildingKind.Bank => ("bank_work", 3, 74f),
            _ => ("storehouse_work", 6, 98f),
        };
        var (cleared, raised, hasPile) = SiteOf(building);
        if (raised is { } share)
        {
            DrawSprite($"{name}_{Math.Min((int)(share * stages), stages - 1)}", at);
        }
        else
        {
            DrawSprite("tent_ground", at, 1f, new Color(1, 1, 1, Mathf.Lerp(0.35f, 1f, cleared)));
        }

        if (hasPile)
        {
            DrawSprite("logs", at + new Vector2(top > 90f ? 46f : 34f, -4f), 0.8f);
        }

        DrawWorkBadge(at + new Vector2(-27, 2 - top), at + new Vector2(-16, -top), progress);
    }

    /// <summary>Ferramenta que está sendo feita ou consertada, com o quanto falta.</summary>
    private void DrawCraft(Vector2 at)
    {
        if (_colony!.IsOver || OnTheBench is not { } job)
        {
            return;
        }

        var icon = Sprites.Icon(job.Kind);
        DrawTextureRect(icon, new Rect2(at + new Vector2(-30, -62), new Vector2(20, 20)), false);
        DrawBar(at + new Vector2(-8, -54), 34f, job.Progress, new Color("f2d15c"));
    }

    private void DrawPerson(Person person, Vector2 at)
    {
        if (!person.IsAlive)
        {
            DrawAs(new Pick(person.Position, new Thing(ThingKind.Person, person.Id)), () => DrawSprite("grave", at))();
            return;
        }

        // O corpo responde por uma caixa um pouco mais larga, para dar para acertar quem anda.
        var height = HeadHeightOf(person);
        _drawn.Add((new Pick(person.Position, new Thing(ThingKind.Person, person.Id)), null, new Rect2(at.X - 9f, at.Y - height, 18f, height + 3f)));

        var figure = FigureOf(person, at);
        var (work, facing, pose, isSitting) = (figure.Work, figure.Facing, figure.Pose, figure.IsSitting);
        var isAtShore = IsAtShore(work);
        var isStill = !figure.IsMoving;
        var isBack = !isSitting && facing.Y < -0.1f && (work is null || isAtShore || facing.Y < -16f);
        if (person.IsFounder && Arrival is null && _seeThrough is null)
        {
            DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
            DrawArc(Vector2.Zero, 13f, 0, Mathf.Tau, 32, new Color(0.85f, 0.74f, 0.45f, 0.7f), 1.3f, true);
        }

        if (person.IsVisitor && IsClose)
        {
            // Um traço claro no chão distingue quem está de passagem.
            DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
            DrawArc(Vector2.Zero, 12f, 0, Mathf.Tau, 28, new Color(0.62f, 0.74f, 0.8f, 0.55f), 1.1f, true);
        }

        var looksLeft = facing.X < 0;
        var (group, scale) = SheetOf(person);
        var tall = TallnessOf(person);

        // Nem todo gesto tem o desenho da barriga: quem espera um filho não caça.
        group = Sprites.HasPersonFrame(group, pose) ? group : "people";
        var frame = Sprites.PersonFrame(group, pose, WearsCoat(person), isBack);
        var grip = IsSweeping(person) && SweepGripOf(pose, isBack) is { } hands ? hands : frame.Grip;

        // Quem está parado respira.
        var side = looksLeft ? -1f : 1f;
        var breath = isStill ? 1f + (0.018f * Mathf.Sin((float)(_clock * 2.2) + person.Id)) : 1f;
        var tint = new Color(1, 1, 1, OpacityOf(person) * (_seeThrough ?? 1f));
        var sheet = Sprites.Get($"{group}_{LookOf(person)}").Texture;
        var held = figure.Held;
        DrawBeside(person, at, side, isBack, work is not null, held, grip * scale);
        DrawSetTransform(at, 0f, new Vector2(side * scale, breath * scale));

        // Nos braços de quem está de costas, a carga fica atrás do corpo.
        var isHidden = isBack && pose.StartsWith("carry", StringComparison.Ordinal);
        if (held is not null && isHidden)
        {
            DrawHeld(held, grip, isBack, at, side, scale, tint);
        }

        if (_seeThrough is null)
        {
            _casters.Add((sheet, new Rect2(frame.At.Position * scale, frame.At.Size * scale), frame.Region, at, side));
        }

        DrawTextureRectRegion(sheet, frame.At, frame.Region, tint);
        if (held is not null && !isHidden)
        {
            DrawHeld(held, grip, isBack, at, side, scale, tint);
        }

        if (person.Wound is { } wound && Arrival is null && !isSitting && (pose is "stand" or "look" || pose.StartsWith("walk", StringComparison.Ordinal) || pose.StartsWith("carry", StringComparison.Ordinal)))
        {
            DrawWound(wound, held is null);
        }

        DrawSetTransform(Vector2.Zero);
        if (held == "torch")
        {
            DrawTorchFlame(at, grip * scale, side, isBack);
        }

        if (IsClose && work is not null && WorkFrameOf(person) is HammerFrame + 1 or AxeFrame + 1)
        {
            DrawChips(at + new Vector2(facing.X < 0 ? -21 : 21, -17) * scale, StrokeOf(person));
        }

        if (work is { } spot && _colony!.NodeAt(spot)?.Kind == NodeKind.FishSpot)
        {
            DrawFishing(person, at, _toWorld(spot), side, isBack, frame.Grip * scale);
        }

        if (_zoom >= NearZoom && ShowsBreath)
        {
            DrawBreath(at + new Vector2(facing.X < 0 ? -5 : 5, (isSitting ? -22 : -41) * tall), facing.X < 0 ? -1f : 1f, person.Id);
        }

        if (IsClose && person.Energy < _colony!.Rules.Energy.TiredBelow && Arrival is null)
        {
            DrawSweat(at + new Vector2(0, (isSitting ? -32 : -45) * tall), person.Id);
        }

        if (IsClose && Arrival is null)
        {
            DrawMood(person, at + new Vector2(0, ((isSitting ? -28 : -46) * tall) - 10));
        }

        if (person.Health < GameRules.Full * 6 / 10)
        {
            DrawBar(at + new Vector2(-10, (-46 * tall) - 10), 20f, (float)person.Health / GameRules.Full, new Color("e5533d"));
        }
    }

    /// <summary>Para onde a pessoa anda; nulo quando ela está parada.</summary>
    private Vector2? DirectionOf(Person person) => Arrival is not null
        ? Arrival.PersonAt(person.Id - 1).Direction
        : _colony!.StepAt(person, _minuteFraction) is { To: { } target } step ? _toWorld(target) - _toWorld(step.From)
        : _shuffles.TryGetValue(person.Id, out var way) ? way : null;

    private int WorkFrameOf(Person person)
    {
        if (BoardOf(person) is not null)
        {
            // Cada traço do carvão é um gesto; quem lê fica parado.
            return person.Order!.Kind == OrderKind.Write && StrokeOf(person) < 0.62f ? ReachFrame : StandFrame;
        }

        if (person.Order!.Kind == OrderKind.Pastime)
        {
            return PastimeFrameOf(person);
        }

        if (FarmTaskOf(person) is { } farming)
        {
            var isDown = StrokeOf(person) < (farming is FarmTask.Till or FarmTask.Weed ? 0.55f : 0.65f);
            return farming is FarmTask.Till or FarmTask.Weed ? isDown ? HammerFrame : HammerFrame + 1 : isDown ? ReachFrame : StandFrame;
        }

        if (WorkshopOf(person) is not null)
        {
            // Lenha se racha com o machado da oficina; a comida se limpa e se separa com as mãos.
            return person.Cargo?.Resource == ResourceKind.Wood ? StrokeOf(person) < 0.55f ? AxeFrame : AxeFrame + 1
                : StrokeOf(person) < 0.7f ? ReachFrame : StandFrame;
        }

        var held = _colony!.ToolOf(person)?.Kind;
        if (held == ToolKind.FishingRod)
        {
            return IsPulling(person) ? FishFrame + 1 : FishFrame;
        }

        if (person.Order!.Kind == OrderKind.Hunt)
        {
            return HuntFrameOf(person);
        }

        if (IsScraping(person) is not null || person.Order.Kind == OrderKind.Track)
        {
            return StrokeOf(person) < 0.55f ? ReachFrame : StandFrame;
        }

        if (person.Order.Kind is OrderKind.Tend or OrderKind.Capture or OrderKind.Slaughter or OrderKind.LightFire or OrderKind.Clean)
        {
            return StrokeOf(person) < 0.6f ? ReachFrame : StandFrame;
        }

        // Sem machado, a madeira é juntada com as mãos.
        var tool = person.Order!.Kind is OrderKind.Build or OrderKind.Craft or OrderKind.Repair
            || _colony.Nodes.FirstOrDefault(n => n.Id == person.Order.TargetId)?.Kind is NodeKind.Boulder or NodeKind.Wreck
                ? HammerFrame
                : held == ToolKind.Axe ? AxeFrame : ReachFrame;
        return tool == ReachFrame
            ? StrokeOf(person) < 0.7f ? ReachFrame : StandFrame
            : StrokeOf(person) < 0.55f ? tool : tool + 1;
    }

    /// <summary>Andamento do golpe, de 0 a 1; cada pessoa bate no seu ritmo.</summary>
    private float StrokeOf(Person person) => BeatOf(person).Stroke;

    /// <summary>Encher o balde e colher com as mãos são gestos mais lentos que os golpes.</summary>
    private double StrokesPerSecond(Person person) => person.Order switch
    {
        { Kind: OrderKind.Tend or OrderKind.LightFire } => 0.8,
        { Kind: OrderKind.Write or OrderKind.Clean } => 0.7,
        { Kind: OrderKind.Hunt } => 1.1,
        { Kind: OrderKind.Track } => 0.35,
        { Kind: OrderKind.Craft } when IsScraping(person) is { } isScraping => isScraping ? 1.2 : 0.7,
        { Kind: OrderKind.Farm } => FarmTaskOf(person) switch { FarmTask.Till or FarmTask.Weed => 1.1, FarmTask.Water => 0.45, _ => 0.8 },
        { Kind: OrderKind.Gather } => GatheredBy(person) switch { NodeKind.FreshWater => 0.45, NodeKind.BerryBush => 0.8, _ => 1.3 },
        _ => 1.35,
    };

    private void DrawSmoke(Vector2 fire)
    {
        for (var i = 0; i < 6; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * 0.16) + (i / 6.0), 1.0);
            var drift = new Vector2((rise * 16f) + (Mathf.Sin((rise * 7f) + i) * 3f), -26f - (rise * 62f));
            var size = 7f + (rise * 20f);
            DrawTextureRect(SoftDot, new Rect2(fire + drift - (Vector2.One * size), Vector2.One * size * 2f), false, new Color(0.62f, 0.61f, 0.58f, 0.34f * (1f - rise)));
        }
    }

    /// <summary>Fagulhas que sobem da fogueira à noite, vistas de perto.</summary>
    private void DrawSparks(Vector2 fire)
    {
        for (var i = 0; i < 9; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * (0.35 + (i * 0.03))) + (i * 0.37), 1.0);
            var at = fire + new Vector2((Mathf.Sin((rise * 6f) + (i * 2.1f)) * (3f + (rise * 7f))) + (rise * 6f), -12f - (rise * 46f));
            DrawCircle(at, 0.7f * (1.2f - rise), new Color(1.9f, 0.6f, 0.15f, 1f - rise));
        }
    }

    /// <summary>Vapor da respiração no frio, em sopros espaçados.</summary>
    private void DrawBreath(Vector2 mouth, float side, int personId)
    {
        var puff = (float)Mathf.PosMod((_clock * 0.4) + (personId * 0.29), 1.0) * 2f;
        if (puff >= 1f)
        {
            return;
        }

        var size = 1.5f + (puff * 4.5f);
        DrawTextureRect(
            SoftDot, new Rect2(mouth + new Vector2(side * puff * 9f, -puff * 3f) - (Vector2.One * size), Vector2.One * size * 2f), false,
            new Color(0.93f, 0.95f, 1f, 0.5f * (1f - puff)));
    }

    /// <summary>Folhas que se soltam dos carvalhos no outono.</summary>
    private void DrawFallingLeaves(Vector2 tree, int treeId)
    {
        for (var i = 0; i < 3; i++)
        {
            var fall = (float)Mathf.PosMod((_clock * 0.13) + (i * 0.33) + (treeId * 0.17), 1.0);
            var at = tree + new Vector2(
                Sprites.Vary(treeId, i, 8, 41) - 20 + (Mathf.Sin((fall * 11f) + i) * 5f), Mathf.Lerp(-38f, 5f, fall));
            DrawSetTransform(at, Mathf.Sin((fall * 14f) + i), Vector2.One);
            DrawRect(new Rect2(-1.2f, -0.6f, 2.4f, 1.2f), new Color(0.6f, 0.4f, 0.2f, Mathf.Min(1f, (1f - fall) * 5f)));
            DrawSetTransform(Vector2.Zero);
        }
    }

    /// <summary>Gaivotas em voo largo em volta da ilha, cada uma com sua sombra.</summary>
    private void DrawGulls()
    {
        var center = _toWorld(_colony!.Camp);
        for (var i = 0; i < 5; i++)
        {
            var angle = (float)(_clock * (0.10 + (i * 0.012))) + (i * 1.7f);
            var ground = center + new Vector2(Mathf.Cos(angle) * (420 + (i * 85)), Mathf.Sin(angle) * (190 + (i * 40)));
            var heading = -Mathf.Sign(Mathf.Sin(angle));
            var flap = Mathf.Sin((float)(_clock * 7) + (i * 2)) * (Mathf.Sin((float)_clock + i) > -0.2f ? 5f : 1f);
            var body = ground - new Vector2(0, 110);
            DrawCircle(ground, 3f, Shade);
            foreach (var side in new[] { -1f, 1f })
            {
                Vector2[] wing = [body, body + new Vector2(side * 3.6f, -1.6f - (flap * 0.6f)), body + new Vector2(side * 8f, -flap * 0.3f)];
                DrawPolyline(wing, new Color("c9c9c2"), 1.3f, true);
                DrawLine(wing[1].Lerp(wing[2], 0.6f), wing[2], new Color("4a4a48"), 1.2f, true);
            }

            DrawLine(body + new Vector2(heading * -2.6f, 0.6f), body + new Vector2(heading * 2.8f, 0), new Color("d6d5cd"), 1.8f, true);
        }
    }

    /// <summary>O pano no braço e, no ferimento grave, um galho de apoio. No espaço da folha, com a pessoa de pé, virada para a direita.</summary>
    private void DrawWound(Wound wound, bool hasFreeHand)
    {
        DrawLine(new Vector2(4.6f, -25.2f), new Vector2(7f, -24.4f), new Color("e4dcc8"), 2.2f, true);
        if (wound.IsGrave && hasFreeHand)
        {
            DrawLine(new Vector2(5.4f, -18f), new Vector2(7.6f, 0), new Color("6b4c30"), 1.4f, true);
        }
    }

    /// <summary>Gotas de suor que saltam da testa de quem está cansado.</summary>
    private void DrawSweat(Vector2 forehead, int personId)
    {
        for (var i = 0; i < 4; i++)
        {
            var fall = (float)Mathf.PosMod((_clock * 0.9) + (i * 0.25) + (personId * 0.13), 1.0);
            var side = i % 2 == 0 ? -1f : 1f;
            var at = forehead + new Vector2(side * (7f + (fall * 7f)), (fall * fall * 20f) - (fall * 7f));
            var color = new Color(0.62f, 0.88f, 1f, 1f - (fall * fall));
            DrawCircle(at, 1.2f, color);
            DrawColoredPolygon([at + new Vector2(-1f, -0.5f), at + new Vector2(0, -3f), at + new Vector2(1f, -0.5f)], color);
        }
    }

    /// <summary>Quem está no limite do estresse ganha uma nuvem escura, que avisa de folga ou partida; por isso, só quem tem humor nas regras.</summary>
    private void DrawMood(Person person, Vector2 above)
    {
        if (_colony!.HasMood(person) && _colony.MoodOf(person) == MoodLevel.Stressed)
        {
            var cloud = above + new Vector2(0, -2f + Mathf.Sin((float)_clock * 1.6f));
            var gray = new Color(0.2f, 0.19f, 0.2f, 0.85f);
            DrawCircle(cloud + new Vector2(-5f, 0), 3.4f, gray);
            DrawCircle(cloud + new Vector2(0, -2f), 4.6f, gray);
            DrawCircle(cloud + new Vector2(5.5f, 0), 3.2f, gray);
            DrawPolyline(
                [cloud + new Vector2(1f, 1f), cloud + new Vector2(-1.5f, 5f), cloud + new Vector2(1f, 5f), cloud + new Vector2(-1f, 9f)],
                new Color("d9b25a"), 1.1f, true);
        }
    }

    private void DrawChips(Vector2 at, float stroke)
    {
        var flight = (stroke - 0.55f) / 0.45f;
        for (var i = 0; i < 4; i++)
        {
            var spread = new Vector2((i - 1.5f) * 9f, -9f - (i % 2 * 5f)) * flight;
            DrawCircle(at + spread + new Vector2(0, 16f * flight * flight), 1.5f * (1f - (flight * 0.6f)), new Color("e8c48a"));
        }
    }

    /// <summary>Martelo e quanto falta da obra. No fim da partida ninguém mais vai terminá-la.</summary>
    private void DrawWorkBadge(Vector2 hammer, Vector2 bar, float progress)
    {
        if (_colony is { IsOver: false })
        {
            DrawSprite("icon_hammer", hammer, 0.7f);
            DrawBar(bar, 36f, progress, new Color("f2d15c"));
        }
    }

    private void DrawBar(Vector2 at, float width, float fraction, Color color)
    {
        DrawRect(new Rect2(at - Vector2.One, new Vector2(width + 2, 6)), Shade);
        DrawRect(new Rect2(at, new Vector2(width * Mathf.Clamp(fraction, 0f, 1f), 4)), color);
    }

    private void DrawSprite(string name, Vector2 ground, float scale = 1f) => DrawSprite(name, ground, scale, Colors.White);

    private void DrawSprite(string name, Vector2 ground, float scale, Color color, float rotation = 0f)
    {
        var sprite = Sprites.Get(name);
        color.A *= _veil;
        DrawSetTransform(ground, rotation);
        var snowy = _snow > 0f ? Sprites.Snowy(name) : null;
        if (snowy is null || _snow < 1f)
        {
            DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero, scale), false, color);
        }

        if (snowy is not null)
        {
            // A neve se junta sobre o desenho aos poucos.
            DrawTextureRect(snowy.Texture, snowy.At(Vector2.Zero, scale), false, color with { A = color.A * _snow });
        }

        DrawSetTransform(Vector2.Zero);
        if (_drawing is { } pick && !name.StartsWith("icon", StringComparison.Ordinal))
        {
            _drawn.Add((pick, sprite.Texture, sprite.At(ground, scale)));
        }

        if (color.A >= 1f && !name.StartsWith("icon", StringComparison.Ordinal) && !name.StartsWith("fire", StringComparison.Ordinal)
            && name is not ("berry" or "boat" or "boat_adrift" or "fish" or "fallen_log") && !name.StartsWith("wreck", StringComparison.Ordinal)

            // Baixa e larga, a lavoura daria uma sombra longe das estacas.
            && !name.StartsWith("field", StringComparison.Ordinal))
        {
            _casters.Add((sprite.Texture, sprite.At(Vector2.Zero, scale), null, ground, 1f));
        }
    }
}
