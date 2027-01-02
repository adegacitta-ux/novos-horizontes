using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O que as pessoas levam: madeira no ombro, balde e ferramenta pela mão, cesto nos braços. E as pausas para beber, comer e guardar.</summary>
public partial class ColonyView
{
    /// <summary>Da alça do balde ou do cantil até o fundo, em pixels do jogo.</summary>
    private const float VesselDrop = 10f;

    /// <summary>O que a pessoa coleta ou vai coletar; nulo se a ordem é outra.</summary>
    private NodeKind? GatheredBy(Person person) => person.Order is { Kind: OrderKind.Gather } order
        ? _colony!.Nodes.FirstOrDefault(n => n.Id == order.TargetId)?.Kind
        : null;

    /// <summary>Balde de quem tem um; os outros levam a água em um cantil.</summary>
    private string WaterVesselOf(Person person) =>
        _colony!.ToolOf(person)?.Kind != ToolKind.Bucket ? "waterskin"
        : person.Cargo is { Resource: ResourceKind.Water } ? "bucket_full" : "bucket_empty";

    /// <summary>Nome do que a pessoa leva ao andar: a carga ou o que vai usar quando chegar. Nulo de mãos vazias.</summary>
    private string? CarriedBy(Person person)
    {
        if (person.Cargo is { } cargo)
        {
            return cargo.Resource switch
            {
                // A água do barco vem em barris.
                ResourceKind.Water => cargo.Use == CargoUse.Belongings ? "barrel" : WaterVesselOf(person),
                ResourceKind.Food => BasketOf(cargo.Source),
                ResourceKind.Stone => "stones",
                _ => "logs",
            };
        }

        // Quem ainda vai buscar a ferramenta anda de mãos vazias.
        if (_colony!.ToolBeingFetchedBy(person) is not null)
        {
            return null;
        }

        if (IsOnWatch(person))
        {
            return "torch";
        }

        var tool = _colony.ToolOf(person)?.Kind;
        return person.Order?.Kind switch
        {
            OrderKind.Gather => GatheredBy(person) switch
            {
                NodeKind.FreshWater => WaterVesselOf(person),
                NodeKind.BerryBush => "basket_empty",
                NodeKind.Boulder or NodeKind.Wreck => "hammer",
                NodeKind.Tree when tool == ToolKind.Axe => "axe",
                NodeKind.FishSpot => tool == ToolKind.FishingRod ? "rod" : "basket_empty",
                _ => null,
            },
            OrderKind.Build when Colony.IsPickingUp(person) => "logs",
            OrderKind.Build or OrderKind.Repair => "hammer",
            OrderKind.Craft when IsScraping(person) is not null => null,
            OrderKind.Craft => _colony.ToolBeingMendedBy(person) is { IsOnRack: false } worn && person.StepTarget is not null ? HeldNameOf(worn.Kind) : "hammer",
            OrderKind.Hunt when tool == ToolKind.Spear && !IsStalking(person) => "spear",
            OrderKind.Tend => "basket_empty",
            OrderKind.Clean => "broom",
            OrderKind.Farm => FarmTaskOf(person) is { } farming ? FarmToolOf(farming) : null,
            OrderKind.Bank => HasPouch(person) ? "pouch" : null,
            OrderKind.Pastime => PastimeToolOf(person),
            OrderKind.Rest => IsTakingFirewoodHome(person) ? "logs" : null,

            // Quem mudou de trabalho leva de volta a ferramenta que estava usando.
            null or OrderKind.Move => tool is { } idle ? HeldNameOf(idle) : null,
            _ => null,
        };
    }

    /// <summary>Jeito de segurar cada coisa; é também o começo do nome das poses.</summary>
    private static string GripOf(string item) => item switch
    {
        "logs" => "shoulder",
        "bucket_full" or "bucket_empty" or "waterskin" or "pouch" or "axe" or "hammer" or "spear" or "rod" or "hoe" or "broom" or "torch" => "haul",
        _ => "carry",
    };

    /// <summary>Pose de quem para um instante ou espera com a carga; nulo para as poses comuns.</summary>
    private string? PausePoseOf(Person person, bool isSitting)
    {
        if (person.Refreshing is { } pause)
        {
            return $"{(isSitting ? "sit_" : "")}{(pause.Need == NeedKind.Water ? "drink" : "eat")}_{BiteOf(person)}";
        }

        // Na festa, a mesa está posta: quem senta come e bebe com os outros.
        if (isSitting && _colony!.IsFeasting && IsSitting(person))
        {
            return $"sit_{(Mathf.PosMod((_clock * 0.12) + (person.Id * 0.31), 1.0) < 0.6 ? "eat" : "drink")}_{BiteOf(person)}";
        }

        if (!isSitting && person.StoringMinutes > 0 && StallOf(person) is not null)
        {
            return CounterPoseOf(person);
        }

        if (isSitting || IsWaitingOnBeach(person) || CarriedBy(person) is not { } item)
        {
            return null;
        }

        // Ao guardar, abaixa a carga até o chão.
        return person.StoringMinutes > 0 ? person.StoringMinutes == 1 ? "dip_1" : "dip_0" : $"{GripOf(item)}_stand";
    }

    /// <summary>Na praia, quem espera a escolha do lugar pousa o que trouxe ao lado.</summary>
    private bool IsWaitingOnBeach(Person person) => Arrival is null && _colony!.Mission == MissionStage.Landing && person.StepTarget is null;

    /// <summary>Leva à boca (1), abaixa (0) e repete, sem compasso certo; às vezes para e mastiga.</summary>
    private int BiteOf(Person person) => BeatOf(person, 0.65) is { IsPause: false, Stroke: < 0.55f } ? 1 : 0;

    /// <summary>O que aparece preso à mão, ao ombro ou aos braços na pose escolhida.</summary>
    private string? HeldBy(Person person, bool isWorking, bool isStill, bool isSitting)
    {
        if (Arrival is not null)
        {
            return person.Cargo is null ? null : CarriedBy(person);
        }

        if (!person.IsAlive || (isStill && IsWaitingOnBeach(person)) || person.Refreshing is not null || (isStill && isSitting))
        {
            return null;
        }

        if (FendingFrom(person) is not null)
        {
            return null;
        }

        if (isStill && GestureShownBy(person) is { } gesture)
        {
            return HeldInGesture(person, gesture);
        }

        return !isWorking ? CarriedBy(person)
            : IsSweeping(person) ? BroomOf(person)
            : GatheredBy(person) switch
            {
                NodeKind.FreshWater => WaterVesselOf(person),
                NodeKind.Tree when _colony!.ToolOf(person)?.Kind == ToolKind.Axe => "axe",
                NodeKind.Boulder or NodeKind.Wreck => "hammer",
                _ => FarmTaskOf(person) == FarmTask.Water ? FarmToolOf(FarmTask.Water)
                    : person.Order?.Kind == OrderKind.Tend || IsAt(person, PastimeKind.Animals) ? "basket_empty"
                    : IsScraping(person) == false ? "hide" : null,
            };
    }

    /// <summary>Desenha a coisa na mão. O desenho já está virado para o lado da pessoa e no tamanho dela; a coisa tem sempre o mesmo.</summary>
    private void DrawHeld(string item, Vector2 grip, bool isBack, Vector2 at, float side, float scale, Color tint)
    {
        var sheet = Sprites.Get("held").Texture;
        var frame = Sprites.HeldFrame(item, isBack);
        var place = new Rect2(frame.At.Position + (grip * scale), frame.At.Size);
        _casters.Add((sheet, place, frame.Region, at, side));
        DrawTextureRectRegion(sheet, new Rect2(place.Position / scale, place.Size / scale), frame.Region, tint);
    }

    /// <summary>O que a pessoa apoiou no chão ao lado: a carga de quem descansa ou bebe, e o que ela junta enquanto trabalha.</summary>
    private void DrawBeside(Person person, Vector2 at, float side, bool isBack, bool isWorking, string? held, Vector2 grip)
    {
        if (Arrival is not null || person.StepTarget is not null || _shuffles.ContainsKey(person.Id))
        {
            return;
        }

        if (isWorking && GatheredBy(person) == NodeKind.FreshWater)
        {
            var bucket = at + (grip * new Vector2(side, 1f)) + new Vector2(0, VesselDrop);
            if (IsClose && StrokeOf(person) < 0.6f && LandAt(bucket) < 0.5f)
            {
                DrawRipple(bucket, StrokeOf(person));
            }

            return;
        }

        var item = RestingItemOf(person, isWorking);
        if (item is null || held is not null)
        {
            return;
        }

        var frame = Sprites.HeldFrame(item, isBack: false);
        var ground = at + new Vector2(side * -15f, 3f);
        if (_colony!.Mission != MissionStage.Landing && Gap(ground, _toWorld(_colony.Camp)) < 30f)
        {
            // Do outro lado, longe do fogo.
            ground = at + new Vector2(side * 15f, 3f);
        }

        if (person.Order?.Kind == OrderKind.LightFire)
        {
            // Diante de quem monta a fogueira: do outro lado fica a lenha.
            ground = at + new Vector2(side * 8f, 14f);
        }

        DrawSetTransform(ground, 0f, new Vector2(side, 1f));
        DrawTextureRectRegion(
            Sprites.Get("held").Texture, new Rect2(frame.At.Position - new Vector2(0, frame.Drop), frame.At.Size), frame.Region);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>O que está no chão ao lado de quem trabalha ou descansa; nulo se não há nada.</summary>
    private string? RestingItemOf(Person person, bool isWorking) => WorkshopOf(person) is not null ? null
        : isWorking && person.Cargo is null
            ? IsAt(person, PastimeKind.Pave) || (person.Order?.Kind == OrderKind.LightFire && !_colony!.IsFireBuilt) ? "stones"
                : FarmTaskOf(person) switch { FarmTask.Sow => "seeds", FarmTask.Harvest => _colony!.Buildings.FirstOrDefault(b => b.Id == person.Order!.TargetId) is { } field && _colony.CellsDone(field) > 0 ? "corn" : "basket_empty", _ => null } is { } basket ? basket
                : GatheredBy(person) is NodeKind.BerryBush or NodeKind.FishSpot || IsAt(person, PastimeKind.Plant) ? "basket_empty" : null
        : isWorking || person.Cargo is not null || person.Order is not null ? CarriedBy(person) : null;

    /// <summary>Ondas que se abrem onde o balde entra na água.</summary>
    private void DrawRipple(Vector2 at, float stroke)
    {
        DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
        for (var i = 0; i < 2; i++)
        {
            var open = Mathf.PosMod((stroke * 2.4f) + (i * 0.5f), 1f);
            DrawArc(Vector2.Zero, 6f + (open * 9f), 0, Mathf.Tau, 20, new Color(0.85f, 0.93f, 0.95f, 0.55f * (1f - open)), 1f, true);
        }

        DrawSetTransform(Vector2.Zero);
    }
}
