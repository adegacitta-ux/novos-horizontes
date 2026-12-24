using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Desenha rochas, fontes, construções e pessoas em um único Node. Não altera o domínio.</summary>
public partial class ColonyView : Node2D
{
    private const int PeopleRows = 6;
    private const float PersonScale = 0.88f;

    /// <summary>Quadros de cada linha da folha de pessoas; os de costas vêm depois, na mesma ordem.</summary>
    private const int StandFrame = 0;
    private const int WalkFrame = 1;
    private const int HammerFrame = 3;
    private const int AxeFrame = 5;
    private const int ReachFrame = 7;
    private const int SitFrame = 8;
    private const int FishFrame = 9;
    private const int SpearFrame = 11;
    private const int FramesPerSide = 13;

    /// <summary>Onde cada ajudante fica em volta de uma obra, para todos aparecerem trabalhando.</summary>
    private static readonly Vector2[] BuilderSpots = [new(-36, 12), new(36, 12), new(-14, 25), new(16, 25)];

    private static readonly Color Shade = new(0.06f, 0.13f, 0.11f, 0.3f);

    private readonly Dictionary<int, Vector2> _facing = [];
    private readonly Dictionary<int, int> _lastWorkFrame = [];
    private readonly Dictionary<int, bool> _animalLooksLeft = [];
    private readonly Dictionary<int, Vector2> _offsets = [];
    private Colony? _colony;
    private Vector2 _boat;
    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;
    private List<(Vector2 Position, string Sprite)> _rocks = [];
    private float _minuteFraction;
    private double _clock;
    private double _markerClock;
    private Vector2? _marker;
    private (BuildingKind Kind, GridPosition Cell, bool IsAllowed)? _ghost;

    /// <summary>Nome e lugar do som de cada golpe ou gesto de trabalho, junto com o desenho.</summary>
    public event Action<string, Vector2>? Sounded;

    /// <summary>Cena de chegada em andamento; enquanto existe, ela decide onde as pessoas aparecem.</summary>
    public Arrival? Arrival { get; set; }

    public void Show(Colony colony, GridPosition boat, Func<GridPosition, Vector2> toWorld)
    {
        _colony = colony;
        _toWorld = toWorld;
        _boat = toWorld(boat);
        _facing.Clear();
        _offsets.Clear();
        _animalLooksLeft.Clear();
        _lastWorkFrame.Clear();
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _rocks =
        [
            .. colony.Map.Positions()
                .Where(p => colony.Map.GetTerrain(p) == TerrainType.Rock && colony.NodeAt(p) is null)
                .Select(p => (Cell: p, Roll: Sprites.Vary(p.X, p.Y, 1, 10)))
                .Where(r => r.Roll < 8)
                .Select(r => (
                    toWorld(r.Cell) + Jitter(r.Cell, 8),
                    r.Roll < 4 ? "rock_large" : "rock_small")),
        ];
    }

    /// <summary>
    /// Redesenha. <paramref name="minuteFraction"/> suaviza o movimento entre dois minutos, e
    /// <paramref name="delta"/> move as animações, zero em pausa.
    /// </summary>
    public void Refresh(float minuteFraction, double delta)
    {
        _minuteFraction = minuteFraction;
        _clock += delta;
        MoveToSpots(delta);
        if (delta > 0)
        {
            SoundWork();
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
        if (_colony is null || person.StepTarget is not { } target)
        {
            return from;
        }

        return from.Lerp(_toWorld(target), StepProgress(person, target));
    }

    public Vector2 PositionOf(Animal animal)
    {
        var from = _toWorld(animal.Position);
        if (animal.StepTarget is not { } target)
        {
            return from;
        }

        var minutes = animal.FleeTarget is null ? _colony!.Rules.Animals[animal.Kind].StepMinutes : 1;
        return from.Lerp(_toWorld(target), Mathf.Clamp((animal.StepElapsed + _minuteFraction) / minutes, 0f, 1f));
    }

    public override void _Draw()
    {
        if (_colony is null)
        {
            return;
        }

        // De trás para a frente, pela altura na tela.
        var items = new List<(float Depth, Action Draw)>();
        foreach (var (position, sprite) in _rocks)
        {
            items.Add((position.Y, () => DrawSprite(sprite, position)));
        }

        foreach (var node in _colony.Nodes.Where(n => n.Kind != NodeKind.FreshWater))
        {
            var at = _toWorld(node.Position) + Jitter(node.Position, node.Kind switch
            {
                NodeKind.Tree => 9,
                NodeKind.Boulder => 5,
                _ => 0,
            });
            items.Add((at.Y, () => DrawNode(node, at)));
        }

        foreach (var building in _colony.Buildings)
        {
            var at = _toWorld(building.Position);
            items.Add((at.Y, () => DrawBuilding(building, at)));
        }

        if (Arrival is null)
        {
            var camp = _toWorld(_colony.Camp);
            items.Add((camp.Y, () => DrawSprite(_colony.IsFireLit ? $"fire_{(int)(_clock * 7) % 3}" : "fire_out", camp)));
            if (_colony.CraftPosition == _colony.Camp)
            {
                items.Add((camp.Y + 40f, () => DrawCraft(camp)));
            }

            AddStoredGoods(items);
        }

        var boat = Arrival?.Boat ?? _boat;
        items.Add((boat.Y - 20f, () => DrawSprite("boat", boat)));
        foreach (var animal in _colony.Animals)
        {
            var at = PositionOf(animal);
            items.Add((at.Y, () => DrawAnimal(animal, at)));
        }

        foreach (var person in _colony.People.Where(p => !IsInsideTent(p)))
        {
            var at = PositionOf(person) + (Arrival is null ? _offsets.GetValueOrDefault(person.Id) : Vector2.Zero);
            items.Add((at.Y + 1f, () => DrawPerson(person, at)));
        }

        foreach (var (_, draw) in items.OrderBy(i => i.Depth))
        {
            draw();
        }

        if (Arrival is null && _colony.IsFireLit)
        {
            DrawSmoke(_toWorld(_colony.Camp));
        }

        if (!_colony.IsNight && !_colony.IsRaining)
        {
            DrawGulls();
        }

        if (_marker is { } marker && Arrival is null)
        {
            var tip = marker + new Vector2(0, -(Mathf.Abs(Mathf.Sin((float)_markerClock * 3f)) * 10f));
            DrawColoredPolygon(
                [tip, tip + new Vector2(-11, -15), tip + new Vector2(-4, -15), tip + new Vector2(-4, -28), tip + new Vector2(4, -28), tip + new Vector2(4, -15), tip + new Vector2(11, -15)],
                new Color("ffe27a"));
        }

        if (_ghost is { } ghost)
        {
            DrawSprite(SpriteFor(ghost.Kind, _colony.Founder.Id), _toWorld(ghost.Cell), 1f,
                ghost.IsAllowed ? new Color(0.75f, 1f, 0.75f, 0.65f) : new Color(1f, 0.45f, 0.4f, 0.55f));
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
            if (isNew && SoundOf(frame, _colony.NodeAt(target)?.Kind) is { } sound)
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
        var step = 1f - Mathf.Exp(-9f * (float)delta);
        foreach (var person in _colony!.People)
        {
            var spot = SpotOf(person);
            _offsets[person.Id] = _offsets.TryGetValue(person.Id, out var current) ? current.Lerp(spot, step) : spot;
        }
    }

    /// <summary>Deslocamento a partir do centro da célula em que a pessoa está.</summary>
    private Vector2 SpotOf(Person person)
    {
        Vector2[] around = [new(22, 9), new(-24, 7), new(-15, -11), new(18, -11)];
        var index = (person.Id - 1) % around.Length;
        if (WorkTargetOf(person) is not { } target)
        {
            return person.Position == _colony!.Camp && person.StepTarget is null ? around[index] : around[index] / 3f;
        }

        var fromTarget = _toWorld(target) - _toWorld(person.Position);
        if (person.Order!.Kind is OrderKind.Build or OrderKind.Craft)
        {
            return fromTarget + BuilderSpots[index];
        }

        if (person.Order.Kind == OrderKind.Hunt)
        {
            return fromTarget + new Vector2(fromTarget.X > 0 ? -34 : 34, 5);
        }

        return _colony!.NodeAt(target)?.Kind switch
        {
            NodeKind.FreshWater => fromTarget * 0.8f,

            // Quem pesca fica na areia, de frente para o mar.
            NodeKind.FishSpot => (fromTarget * 0.15f) + new Vector2(index % 2 == 0 ? -15 : 15, 0),
            NodeKind.Boulder => fromTarget + new Vector2(fromTarget.X > 0 ? -34 : 34, 9),
            _ => fromTarget + new Vector2(fromTarget.X > 0 ? -22 : 22, 7),
        };
    }

    /// <summary>A obra ou a fonte em que a pessoa já está trabalhando; nulo se ela anda ou descansa.</summary>
    private GridPosition? WorkTargetOf(Person person)
    {
        if (Arrival is not null || !person.IsAlive || person.StepTarget is not null || person.IsTakingBreak
            || person.Order is not { } order)
        {
            return null;
        }

        var target = order.Kind switch
        {
            OrderKind.Build => _colony!.Buildings.FirstOrDefault(b => b.Id == order.TargetId)?.Position,
            OrderKind.Gather => _colony!.Nodes.FirstOrDefault(n => n.Id == order.TargetId)?.Position,
            OrderKind.Craft => _colony!.CraftPosition,
            OrderKind.Hunt when person.Cargo is null =>
                _colony!.Animals.FirstOrDefault(a => a.Id == order.TargetId && a.StepTarget is null && a.FleeTarget is null)?.Position,
            _ => null,
        };
        return target is { } cell && person.Position.DistanceTo(cell) <= 1 ? cell : null;
    }

    private static string SpriteFor(BuildingKind kind, int? ownerId) =>
        kind == BuildingKind.Tent ? $"tent_{((ownerId ?? 1) - 1) % PeopleRows}" : kind.ToString().ToLowerInvariant();

    private float StepProgress(Person person, GridPosition target) => Mathf.Clamp(
        (person.StepElapsed + _minuteFraction) / _colony!.StepMinutes(person.Position, target), 0f, 1f);

    private bool IsInsideTent(Person person) =>
        Arrival is null && person.IsAlive && person.StepTarget is null && (person.Order is null || person.Order.Kind == OrderKind.Rest)
        && _colony!.TentOf(person) is { IsComplete: true } tent && tent.Position == person.Position;

    /// <summary>Quem dá o último passo para dentro da própria barraca some aos poucos.</summary>
    private float OpacityOf(Person person) =>
        Arrival is null && person is { StepTarget: { } step, Order.Kind: OrderKind.Rest }
        && _colony!.TentOf(person)?.Position == step
            ? 1f - StepProgress(person, step)
            : 1f;

    private void AddStoredGoods(List<(float Depth, Action Draw)> items)
    {
        // Até quatro volumes de cada recurso, conforme o estoque enche.
        var center = _toWorld(_colony!.StoragePosition);
        var isWarehouse = _colony.StoragePosition != _colony.Camp;
        foreach (var (resource, sprite, corner) in new[]
        {
            (ResourceKind.Water, "barrel", isWarehouse ? new Vector2(-34, 9) : new Vector2(-48, 2)),
            (ResourceKind.Food, "basket", isWarehouse ? new Vector2(-6, 23) : new Vector2(-40, 20)),
            (ResourceKind.Wood, "logs", isWarehouse ? new Vector2(36, 10) : new Vector2(46, 0)),
            (ResourceKind.Stone, "stones", isWarehouse ? new Vector2(18, 24) : new Vector2(38, 21)),
            (ResourceKind.Hide, "hides", isWarehouse ? new Vector2(-30, 26) : new Vector2(0, 32)),
        })
        {
            var amount = _colony.Stock[resource];
            var full = resource == ResourceKind.Hide ? 12 : _colony.StorageCapacity;
            var piles = amount == 0 ? 0 : Math.Clamp(Mathf.CeilToInt(4f * amount / full), 1, 4);
            for (var i = 0; i < piles; i++)
            {
                var at = center + corner + new Vector2((i % 2 * 13) - 6, (i / 2 * 8) + (i % 2 * 4));
                items.Add((at.Y, () => DrawSprite(sprite, at)));
            }
        }
    }

    /// <summary>Variação do desenho para a estação; pinheiros só mudam com a neve.</summary>
    private string ForSeason(string sprite) => (_colony!.Season, sprite.StartsWith("pine", StringComparison.Ordinal)) switch
    {
        (Season.Winter, _) => $"{sprite}_winter",
        (Season.Autumn, false) => $"{sprite}_autumn",
        _ => sprite,
    };

    private void DrawNode(ResourceNode node, Vector2 at)
    {
        if (node.Kind == NodeKind.BerryBush)
        {
            DrawSprite(ForSeason("bush"), at);
            for (var i = 0; i < node.Amount; i++)
            {
                DrawSprite("berry", at + new Vector2(
                    Sprites.Vary(node.Id, i, 5, 29) - 14, -4 - Sprites.Vary(node.Id, i, 6, 14)));
            }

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

        if (node.Amount == 0)
        {
            DrawSprite("stump", at);
            return;
        }

        // A árvore encolhe conforme a madeira é retirada.
        var fullness = (float)node.Amount / _colony!.Rules.Nodes[node.Kind].Capacity;
        var variation = 0.9f + (Sprites.Vary(node.Position.X, node.Position.Y, 4, 21) / 100f);
        var kind = Sprites.Vary(node.Position.X, node.Position.Y, 7, 10) switch
        {
            < 4 => "pine_a",
            < 7 => "pine_b",
            _ => "oak",
        };
        var sway = Mathf.Sin((float)(_clock * 1.1) + (at.X * 0.02f)) * 0.012f;
        DrawSprite(ForSeason(kind), at, variation * Mathf.Lerp(0.7f, 1f, fullness), Colors.White, sway);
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

        var side = _animalLooksLeft.GetValueOrDefault(animal.Id, animal.Id % 2 == 0) ? -1f : 1f;
        var stride = Mathf.Abs(Mathf.Sin((float)(_clock * 9) + animal.Id));
        var frame = isMoving && stride > 0.5f ? 1 : 0;
        var hop = isMoving ? stride * (animal.Kind == AnimalKind.Rabbit ? 6f : 1.5f) : 0f;

        // Parado, o bicho respira.
        var breath = isMoving ? 1f : 1f + (0.025f * Mathf.Sin((float)(_clock * 2.4) + animal.Id));
        var sprite = Sprites.Get($"{animal.Kind.ToString().ToLowerInvariant()}_{frame}");
        DrawSetTransform(at - new Vector2(0, hop), 0f, new Vector2(side, breath));
        var isNightWolf = animal.Kind == AnimalKind.Wolf && _colony!.IsNight;

        // Mais claro à noite, para o vulto do lobo se destacar da mata.
        DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero), false, isNightWolf ? new Color(1.7f, 1.7f, 1.7f) : Colors.White);
        if (isNightWolf)
        {
            // Os olhos brilham no escuro.
            DrawCircle(new Vector2(20.4f, -27), 2f, new Color(4f, 3.2f, 0.8f));
        }

        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Sombras de peixes nadando em roda e, de vez em quando, um que salta.</summary>
    private void DrawShoal(ResourceNode node, Vector2 at)
    {
        for (var i = 0; i < 2; i++)
        {
            var spread = (float)Mathf.PosMod((_clock * 0.3) + (i * 0.5) + (node.Id * 0.3), 1.0);
            DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
            DrawArc(Vector2.Zero, 6f + (spread * 20f), 0, Mathf.Tau, 28, new Color(1, 1, 1, 0.45f * (1f - spread)), 1.6f, true);
        }

        DrawSetTransform(Vector2.Zero);
        var count = Math.Min(5, (node.Amount + 1) / 2);
        for (var i = 0; i < count; i++)
        {
            var angle = (float)(_clock * 0.7) + (i * Mathf.Tau / count) + node.Id;
            var fish = at + new Vector2(Mathf.Cos(angle) * 17f, Mathf.Sin(angle) * 8f);
            var ahead = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle) * 0.5f);
            var side = new Vector2(-ahead.Y, ahead.X);
            DrawColoredPolygon(
                [fish + (ahead * 6f), fish + (side * 2.2f), fish - (ahead * 5f), fish - (side * 2.2f)],
                new Color(0.04f, 0.2f, 0.3f, 0.6f));
        }

        var jump = (float)Mathf.PosMod((_clock * 0.22) + (node.Id * 0.37), 1.0) * 5f;
        if (count > 0 && jump < 1f)
        {
            DrawSprite("icon_fish", at + new Vector2(12f - (jump * 24f), -Mathf.Sin(jump * Mathf.Pi) * 20f), 0.6f, Colors.White, 0.7f - (jump * 1.4f));
        }
    }

    /// <summary>Linha e boia da vara, ou a rede aberta sobre o cardume.</summary>
    private void DrawFishing(Person person, Vector2 at, Vector2 water, float side)
    {
        if (_colony!.ToolOf(person)?.Kind == ToolKind.Net)
        {
            var open = 0.75f + (0.25f * Mathf.Sin((float)(_clock * 1.6) + person.Id));
            DrawSetTransform(water, 0f, new Vector2(open, open * 0.5f));
            var thread = new Color(0.95f, 0.93f, 0.8f, 0.85f);
            for (var i = 1; i <= 3; i++)
            {
                DrawArc(Vector2.Zero, i * 7f, 0, Mathf.Tau, 24, thread, 1.2f, true);
            }

            for (var i = 0; i < 8; i++)
            {
                DrawLine(Vector2.Zero, Vector2.FromAngle(i * Mathf.Pi / 4f) * 21f, thread, 1f, true);
            }

            DrawSetTransform(Vector2.Zero);
            DrawLine(at + new Vector2(side * 10f, -15f), water, thread, 1.2f, true);
            return;
        }

        var isPulling = IsPulling(person);
        var tip = at + (new Vector2(side * (isPulling ? 16.5f : 28.8f), isPulling ? -49.7f : -38.4f) * PersonScale);
        var floater = water + new Vector2(0, (isPulling ? -9f : 0f) + (Mathf.Sin((float)(_clock * 3)) * 1.2f));
        var middle = tip.Lerp(floater, 0.5f) + new Vector2(0, isPulling ? 0f : 9f);
        DrawPolyline([tip, middle, floater], new Color(1, 1, 1, 0.8f), 1f, true);
        DrawCircle(floater, 2.6f, new Color("fbfbf7"));
        DrawCircle(floater - new Vector2(0, 1.2f), 2f, new Color("d8402f"));
        if (isPulling)
        {
            DrawSprite("icon_fish", floater + new Vector2(0, 6), 0.55f, Colors.White, 1.2f);
        }
    }

    /// <summary>A cada poucos segundos quem pesca puxa a vara.</summary>
    private bool IsPulling(Person person) => Mathf.PosMod((_clock * 0.3) + (person.Id * 0.37), 1.0) > 0.8;

    private void DrawBuilding(Building building, Vector2 at)
    {
        if (building.IsComplete)
        {
            DrawSprite(SpriteFor(building.Kind, building.OwnerId), at);
            if (_colony!.People.FirstOrDefault(p => p.Id == building.OwnerId) is { } owner && IsInsideTent(owner))
            {
                DrawOccupied(at);
            }

            if (building.Kind == BuildingKind.Workbench)
            {
                DrawCraft(at);
            }

            return;
        }

        // A obra sobe por etapas: chão e esteios, paredes, caibros e telhado; na barraca, varas e lona.
        var progress = (float)building.WorkDone / _colony!.Rules.Buildings[building.Kind].WorkMinutes;
        var (name, stages, top) = building.Kind switch
        {
            BuildingKind.Tent => ("tent_work", 3, 58f),
            BuildingKind.Workbench => ("workbench_work", 2, 48f),
            _ => ("storehouse_work", 6, 98f),
        };
        DrawSprite($"{name}_{Math.Min((int)(progress * stages), stages - 1)}", at);
        DrawSprite("icon_hammer", at + new Vector2(-27, 2 - top), 0.7f);
        DrawBar(at + new Vector2(-16, -top), 36f, progress, new Color("f2d15c"));
    }

    /// <summary>Ferramenta que está sendo feita, com o quanto falta.</summary>
    private void DrawCraft(Vector2 at)
    {
        if (_colony!.CraftJobs.Count == 0)
        {
            return;
        }

        var job = _colony.CraftJobs[0];
        var icon = Sprites.Icon(job.Kind);
        DrawTextureRect(icon, new Rect2(at + new Vector2(-30, -62), new Vector2(20, 20)), false);
        DrawBar(at + new Vector2(-8, -54), 34f, (float)job.WorkDone / _colony.Rules.Tools[job.Kind].WorkMinutes, new Color("f2d15c"));
    }

    /// <summary>Lanterna acesa dentro da barraca e, à noite, o sono de quem dorme nela.</summary>
    private void DrawOccupied(Vector2 at)
    {
        var flicker = 1f + (0.08f * Mathf.Sin((float)(_clock * 5) + at.X));
        DrawColoredPolygon(
            [at + new Vector2(-6, -29), at + new Vector2(6, 10), at + new Vector2(17, 4.5f)],
            new Color(2.3f * flicker, 1.15f * flicker, 0.3f, 0.85f));
        if (!_colony!.IsNight)
        {
            return;
        }

        for (var i = 0; i < 3; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * 0.35) + (i / 3.0), 1.0);
            var size = 3f + (rise * 4f);
            var corner = at + new Vector2(4 + (rise * 12f) + (Mathf.Sin(rise * 6f) * 2f), -40 - (rise * 26f));
            DrawPolyline(
                [corner, corner + new Vector2(size, 0), corner + new Vector2(0, size), corner + new Vector2(size, size)],
                new Color(3f, 3f, 3f, Mathf.Sin(rise * Mathf.Pi)), 1.6f, true);
        }
    }

    private void DrawPerson(Person person, Vector2 at)
    {
        if (!person.IsAlive)
        {
            DrawSprite("grave", at);
            return;
        }

        var work = WorkTargetOf(person);
        var direction = work is { } target ? _toWorld(target) - at : DirectionOf(person);
        if (direction is { } looking)
        {
            _facing[person.Id] = looking;
        }

        var facing = _facing.GetValueOrDefault(person.Id, Vector2.Down);
        var isBack = !person.IsTakingBreak && facing.Y < -0.1f && (work is null || facing.Y < -16f);
        if (person.IsFounder && Arrival is null)
        {
            DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
            DrawArc(Vector2.Zero, 13f, 0, Mathf.Tau, 32, new Color("ffe27a"), 2f, true);
        }

        var column = (work is not null ? WorkFrameOf(person) : person.IsTakingBreak ? SitFrame : StepFrameOf(direction)) + (isBack ? FramesPerSide : 0);
        DrawSetTransform(at, 0f, new Vector2(facing.X < 0 ? -PersonScale : PersonScale, PersonScale));
        if (direction is null && work is null)
        {
            // Quem está parado respira.
            var breath = 1f + (0.018f * Mathf.Sin((float)(_clock * 2.2) + person.Id));
            DrawSetTransform(at, 0f, new Vector2(facing.X < 0 ? -PersonScale : PersonScale, PersonScale * breath));
        }

        var region = new Rect2(
            new Vector2(column, ((person.Id - 1) % PeopleRows) + (_colony!.HasCoat(person) ? PeopleRows : 0)) * Sprites.PersonSize * Sprite.ImportScale,
            Sprites.PersonSize * Sprite.ImportScale);
        DrawTextureRectRegion(
            Sprites.Get("people").Texture, new Rect2(-Sprites.PersonAnchor, Sprites.PersonSize), region,
            new Color(1, 1, 1, OpacityOf(person)));
        DrawSetTransform(Vector2.Zero);
        if (work is not null && column % FramesPerSide is HammerFrame + 1 or AxeFrame + 1)
        {
            DrawChips(at + new Vector2(facing.X < 0 ? -21 : 21, -17), StrokeOf(person));
        }

        if (work is { } spot && _colony!.NodeAt(spot)?.Kind == NodeKind.FishSpot)
        {
            DrawFishing(person, at, _toWorld(spot), facing.X < 0 ? -1f : 1f);
        }

        if (person.Energy < _colony!.Rules.Energy.TiredBelow && Arrival is null)
        {
            DrawSweat(at + new Vector2(0, person.IsTakingBreak ? -32 : -45), person.Id);
        }

        if (person.Cargo is { } cargo && Arrival is null && work is null && !person.IsTakingBreak)
        {
            var sprite = cargo.Resource switch
            {
                ResourceKind.Water => "barrel",
                ResourceKind.Food when cargo.Hides > 0 => "meat",
                ResourceKind.Food => _colony!.ToolOf(person)?.Kind is ToolKind.FishingRod or ToolKind.Net ? "fish_basket" : "basket",
                ResourceKind.Stone => "stones",
                _ => "logs",
            };
            DrawSprite(sprite, at + new Vector2(facing.X < 0 ? -9 : 9, isBack ? -15 : -10), 0.62f);
        }

        if (person.Health < GameRules.Full)
        {
            DrawBar(at + new Vector2(-10, -56), 20f, (float)person.Health / GameRules.Full, new Color("e5533d"));
        }
    }

    /// <summary>Para onde a pessoa anda; nulo quando ela está parada.</summary>
    private Vector2? DirectionOf(Person person) => Arrival is not null
        ? Arrival.PersonAt(person.Id - 1).Direction
        : person.StepTarget is { } target ? _toWorld(target) - _toWorld(person.Position) : null;

    private int StepFrameOf(Vector2? direction) => direction is null
        ? StandFrame
        : ((int)(_clock * 8) % 4) switch
        {
            0 => WalkFrame,
            2 => WalkFrame + 1,
            _ => StandFrame,
        };

    private int WorkFrameOf(Person person)
    {
        var held = _colony!.ToolOf(person)?.Kind;
        if (held == ToolKind.FishingRod)
        {
            return IsPulling(person) ? FishFrame + 1 : FishFrame;
        }

        if (person.Order!.Kind == OrderKind.Hunt)
        {
            var isStriking = StrokeOf(person) >= 0.6f;
            return held == ToolKind.Spear ? SpearFrame + (isStriking ? 1 : 0) : isStriking ? ReachFrame : StandFrame;
        }

        // Sem machado, a madeira é juntada com as mãos.
        var tool = person.Order!.Kind is OrderKind.Build or OrderKind.Craft
            || _colony.Nodes.FirstOrDefault(n => n.Id == person.Order.TargetId)?.Kind == NodeKind.Boulder
                ? HammerFrame
                : held == ToolKind.Axe ? AxeFrame : ReachFrame;
        return tool == ReachFrame
            ? StrokeOf(person) < 0.7f ? ReachFrame : StandFrame
            : StrokeOf(person) < 0.55f ? tool : tool + 1;
    }

    /// <summary>Andamento do golpe, de 0 a 1; cada pessoa bate no seu ritmo.</summary>
    private float StrokeOf(Person person) => (float)Mathf.PosMod((_clock * 1.9) + (person.Id * 0.37), 1.0);

    private void DrawSmoke(Vector2 fire)
    {
        for (var i = 0; i < 6; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * 0.16) + (i / 6.0), 1.0);
            var drift = new Vector2((rise * 16f) + (Mathf.Sin((rise * 7f) + i) * 3f), -26f - (rise * 62f));
            DrawCircle(fire + drift, 2.5f + (rise * 6f), new Color(0.86f, 0.86f, 0.84f, 0.26f * (1f - rise)));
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
                Vector2[] wing = [body, body + new Vector2(side * 6f, -3f - flap), body + new Vector2(side * 13f, -flap * 0.4f)];
                DrawPolyline(wing, new Color("fbfbf7"), 2.6f, true);
                DrawLine(wing[1].Lerp(wing[2], 0.6f), wing[2], new Color("4a4f55"), 2.4f, true);
            }

            DrawLine(body + new Vector2(heading * -4f, 1), body + new Vector2(heading * 4f, 0), new Color("fbfbf7"), 3.4f, true);
            DrawCircle(body + new Vector2(heading * 5.5f, -0.4f), 1.2f, new Color("e8a33a"));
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
            DrawCircle(at, 1.9f, color);
            DrawColoredPolygon([at + new Vector2(-1.6f, -0.8f), at + new Vector2(0, -4.6f), at + new Vector2(1.6f, -0.8f)], color);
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

    private void DrawBar(Vector2 at, float width, float fraction, Color color)
    {
        DrawRect(new Rect2(at - Vector2.One, new Vector2(width + 2, 6)), Shade);
        DrawRect(new Rect2(at, new Vector2(width * Mathf.Clamp(fraction, 0f, 1f), 4)), color);
    }

    private void DrawSprite(string name, Vector2 ground, float scale = 1f) => DrawSprite(name, ground, scale, Colors.White);

    private void DrawSprite(string name, Vector2 ground, float scale, Color color, float rotation = 0f)
    {
        var sprite = Sprites.Get(name);
        DrawSetTransform(ground, rotation);
        DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero, scale), false, color);
        DrawSetTransform(Vector2.Zero);
    }
}
