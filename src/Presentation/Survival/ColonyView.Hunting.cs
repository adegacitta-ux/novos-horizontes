using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A caça passo a passo, a roupa que nasce da pele, a lança diante do lobo e a leitura das pegadas, para os dois mundos.</summary>
public partial class ColonyView
{
    /// <summary>A que distância do corpo, no plano, fica a pele que se raspa.</summary>
    private const float HideReach = 21f;

    /// <summary>Espaço que a pele esticada pede em volta.</summary>
    private const float HideRoom = 30f;

    /// <summary>Quadros do passo de quem anda abaixado.</summary>
    private const int CreepFrames = 4;

    /// <summary>Os bichos abatidos: onde estão, o desenho e se o focinho aponta para a esquerda.</summary>
    public IEnumerable<(Carcass Carcass, Vector2 At, string Name, bool LooksLeft)> Game => _colony!.Carcasses.Select(c =>
        (c, _toWorld(c.Position), $"{c.Kind.ToString().ToLowerInvariant()}_{(IsOpen(c) ? "dressed" : "down")}", _animalLooksLeft.GetValueOrDefault(c.Id, c.Id % 2 == 0)));

    /// <summary>A pele esticada diante de cada pessoa que a raspa.</summary>
    public IEnumerable<Vector2> StretchedHides => Figures.Where(f => f.Pose.StartsWith("scrape", StringComparison.Ordinal))
        .Select(f => f.At + (f.Facing.Normalized() * HideReach));

    /// <summary>A toca, depois que alguém chegou até ela.</summary>
    public GridPosition? DenInSight => _colony is { IsWolfDenFound: true, WolfTrail: [var den, ..] } ? den : null;

    /// <summary>Na segunda metade do trabalho, a carne já está separada em cima da pele.</summary>
    private bool IsOpen(Carcass carcass) => _colony!.People.Any(
        p => p.Order is { Kind: OrderKind.Hunt } order && order.TargetId == carcass.Id
            && _colony.HuntStageOf(p) == HuntStage.Dressing && _colony.HuntPercentOf(p) >= 50);

    private bool IsStalking(Person person) => _colony!.HuntStageOf(person) == HuntStage.Stalking;

    private bool HasSpear(Person person) => _colony!.ToolOf(person)?.Kind == ToolKind.Spear;

    private string CreepPoseOf(Person person) =>
        $"{(HasSpear(person) ? "stalk" : "creep")}_{(int)(_strides.GetValueOrDefault(person.Id).Strides * CreepFrames) % CreepFrames}";

    /// <summary>Cada passo da caça dura o que o domínio diz: um golpe só, e não uma repetição.</summary>
    private string HuntPoseOf(Person person, HuntStage stage)
    {
        var done = _colony!.HuntPercentOf(person);
        var hasSpear = HasSpear(person);
        return stage switch
        {
            HuntStage.Aiming => done < 45 ? hasSpear ? "stalk_0" : "creep_0" : hasSpear ? "spear_0" : "knife_0",
            HuntStage.Striking => hasSpear ? done < 25 ? "spear_0" : done < 45 ? "spear_1" : "spear_2" : done < 40 ? "knife_0" : "knife_1",
            HuntStage.Dressing => StrokeOf(person) < 0.55f ? "dress_0" : "dress_1",
            HuntStage.Missed => "wipe",
            _ => "stand",
        };
    }

    private int HuntFrameOf(Person person) => _colony!.HuntStageOf(person) switch
    {
        HuntStage.Striking when _colony.HuntPercentOf(person) >= 45 => HasSpear(person) ? SpearFrame + 1 : ReachFrame,
        HuntStage.Dressing when StrokeOf(person) < 0.55f => ReachFrame,
        _ => StandFrame,
    };

    /// <summary>A roupa sendo feita: primeiro se raspa a pele e depois se costura; o remendo é só costura. Nulo para as outras peças.</summary>
    private bool? IsScraping(Person person) => _colony!.ToolBeingMendedBy(person) is { Kind: ToolKind.Coat } ? false
        : person.Order is { Kind: OrderKind.Craft } order && _colony.CraftJobs.FirstOrDefault(j => j.Id == order.TargetId) is { Kind: ToolKind.Coat } job
            ? job.WorkDone * 2 < _colony.Rules.Tools[job.Kind].WorkMinutes : null;

    /// <summary>Para que lado se estica a pele: o do trabalho ou o mais próximo em que ela não cai em cima do que está no chão.</summary>
    private Vector2 WayOfHide(Vector2 at, Vector2 facing)
    {
        var goods = Goods.Select(g => g.At).ToList();
        foreach (var turn in (ReadOnlySpan<float>)[0f, 0.7f, -0.7f, 1.4f, -1.4f, 2.1f, -2.1f, 2.8f])
        {
            var way = facing.Rotated(turn).Normalized() * HideReach;
            if (CanStandAt(at + way) && !goods.Any(g => g.DistanceTo(at + way) < HideRoom))
            {
                return way;
            }
        }

        return facing;
    }

    private string TailorPoseOf(Person person, bool isScraping) =>
        isScraping ? StrokeOf(person) < 0.55f ? "scrape_0" : "scrape_1" : StrokeOf(person) < 0.6f ? "sew_0" : "sew_1";

    /// <summary>De onde veio o lobo que a pessoa mantém longe com a lança; nulo se não há luta. Se ele já sumiu, ela segue de olho no mesmo lado.</summary>
    private Vector2? FendingFrom(Person person) => !_colony!.IsFendingWolf(person) ? null
        : _colony.Animals.Where(a => a.Kind == AnimalKind.Wolf).MinBy(a => a.Position.DistanceTo(person.Position)) is { } wolf ? PositionOf(wolf)
        : PositionOf(person) + _facing.GetValueOrDefault(person.Id, Vector2.Down);

    /// <summary>A estocada se repete enquanto o lobo ainda está perto.</summary>
    private string FendingPose => Mathf.PosMod(_clock * 1.4, 1.0) switch { < 0.4 => "spear_0", < 0.5 => "spear_1", _ => "spear_2" };

    /// <summary>Se a pessoa está parada na trilha dos lobos, lendo o chão.</summary>
    private bool IsReadingTracks(Person person) => person is { StepTarget: null, Order: { Kind: OrderKind.Track, TargetId: { } stop } }
        && stop < _colony!.WolfTrail.Count && person.Position == _colony.WolfTrail[stop];

    /// <summary>Para onde olha quem lê as pegadas: o próximo trecho da trilha, do lado da toca.</summary>
    private GridPosition? TrackAhead(Person person) =>
        IsReadingTracks(person) ? _colony!.WolfTrail[Math.Max(0, person.Order!.TargetId!.Value - 1)] : null;

    private void AddGame(List<(float Depth, Action Draw)> items)
    {
        foreach (var (carcass, at, name, looksLeft) in Game)
        {
            items.Add((at.Y - 1f, () =>
            {
                var sprite = Sprites.Get(name);
                var size = SizeOf(carcass.Kind);
                _drawn.Add((GamePick(carcass), null, sprite.At(at, size)));
                DrawSetTransform(at, 0f, new Vector2(looksLeft ? -size : size, size));
                DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero), false, Colors.White);
                DrawSetTransform(Vector2.Zero);
            }
            ));
        }

        foreach (var at in StretchedHides)
        {
            items.Add((at.Y - 2f, () => DrawSprite("stretched_hide", at, 0.8f)));
        }

        if (DenInSight is { } den)
        {
            var mouth = _toWorld(den);
            items.Add((mouth.Y - 6f, DrawAs(TrailPick(den), () => DrawSprite("wolf_den", mouth))));
        }
    }

    public static Pick GamePick(Carcass carcass) => new(carcass.Position, new Thing(ThingKind.Animal, carcass.Id));

    public static Pick TrailPick(GridPosition cell) => new(cell, new Thing(ThingKind.WolfTrail));
}
