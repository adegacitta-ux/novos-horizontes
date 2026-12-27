using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A oficina de um negócio: a placa, o que está pronto e o serviço no cepo de cada um. Vale para os dois mundos.</summary>
public partial class ColonyView
{
    /// <summary>Altura do tampo do cepo, na medida da célula.</summary>
    public const float WorkblockHeight = 0.3f;

    /// <summary>De onde pende a placa, na medida da célula: ponta da vara do canto da frente.</summary>
    public static readonly Vector3 WorkshopHook = new(0.48f, -0.42f, 0.9f);

    /// <summary>
    /// Em cada canto da frente, na ordem de <see cref="Colony.YardOf"/>: o cepo e o lugar da pessoa, a partir do centro da
    /// célula. Quem trabalha fica de lado ou de frente para quem olha, com o serviço à vista.
    /// </summary>
    private static readonly (Vector2 Block, Vector2 Person)[] YardPlaces =
        [(new(-0.12f, -0.14f), new(-0.12f, 0.36f)), (new(0.1f, 0.06f), new(-0.4f, 0.06f)), (new(-0.02f, -0.2f), new(-0.02f, 0.3f))];

    /// <summary>Toras prontas ao lado da oficina, e cestos em cima da bancada, na medida da célula.</summary>
    private static readonly Vector3[] ReadyLogs = [new(-0.18f, -0.56f, 0f), new(-0.18f, -0.56f, 0.17f)];
    private static readonly Vector3[] ReadyBaskets = [new(-0.24f, -0.12f, 0.42f), new(-0.24f, 0.12f, 0.42f)];

    /// <summary>O que o negócio desta oficina faz; nulo se ela está vazia.</summary>
    public ResourceKind? GoodMadeAt(Building workshop) => _colony!.BusinessIn(workshop)?.Good;

    /// <summary>O desenho pintado na placa.</summary>
    public static string GoodIcon(ResourceKind good) => TradeIcon(good == ResourceKind.Food ? Goal.Food : Goal.Wood);

    /// <summary>O que já saiu do cepo, de ontem para hoje: uma pilha por carga, sem passar do lugar que há.</summary>
    public IEnumerable<(string Name, Vector3 At)> WaresIn(Building workshop)
    {
        if (_colony!.BusinessIn(workshop) is not { } business)
        {
            return [];
        }

        var loads = business.Days.Where(d => d.Day >= _colony.Time.Day - 1).Sum(d => d.Loads);
        return business.Good == ResourceKind.Wood
            ? ReadyLogs.Take(loads).Select(at => ("logs", at))
            : ReadyBaskets.Take(loads).Select((at, i) => (i == 0 ? "basket" : "fish_basket", at));
    }

    /// <summary>Um cepo para cada pessoa do negócio, com o que ela está preparando em cima.</summary>
    public IEnumerable<(GridPosition Cell, Vector2 At, string? Item)> WorkblocksAt(Building workshop)
    {
        if (_colony!.BusinessIn(workshop) is not { } business)
        {
            yield break;
        }

        var yard = Colony.YardOf(workshop.Position);
        var workers = _colony.WorkersOf(business);
        for (var i = 0; i < Math.Min(workers.Count, yard.Count); i++)
        {
            var item = _colony.IsPreparing(workers[i]) ? workers[i].Cargo is { Resource: ResourceKind.Food, Source: var source } ? BasketOf(source) : "logs" : null;
            yield return (yard[i], YardPlaces[i].Block, item);
        }
    }

    private void AddWorkshop(Building workshop, Vector2 at, List<(float Depth, Action Draw)> items)
    {
        if (GoodMadeAt(workshop) is not { } good)
        {
            return;
        }

        var hook = at + (Flat(WorkshopHook.X, WorkshopHook.Y) * 1.12f) - new Vector2(0, 39f * 1.55f * WorkshopHook.Z);
        items.Add((at.Y + 1.5f, () => DrawSign(hook, GoodIcon(good))));
        foreach (var (name, place) in WaresIn(workshop))
        {
            var ground = at + (Flat(place.X, place.Y) * 1.12f);
            var lift = 39f * place.Z * (name == "logs" ? 1f : 1.55f);
            items.Add((name == "logs" ? ground.Y + place.Z : at.Y + 1f - place.Y, () => DrawSprite(name, ground - new Vector2(0, lift), 0.68f)));
        }

        foreach (var (cell, place, item) in WorkblocksAt(workshop))
        {
            var ground = _toWorld(cell) + Flat(place.X, place.Y);
            items.Add((ground.Y, () =>
            {
                DrawSprite("workblock", ground);
                if (item is not null)
                {
                    DrawSprite(item, ground - new Vector2(0, 39f * WorkblockHeight), item == "logs" ? 0.45f : 0.6f);
                }
            }
            ));
        }
    }

    /// <summary>A oficina em que a pessoa está preparando uma carga; nulo se não está nela.</summary>
    private Building? WorkshopOf(Person person) =>
        Arrival is null && person.Cargo is { BusinessId: { } id } && _colony!.IsPreparing(person) && _colony.FindBusiness(id) is { } business
            ? _colony.Buildings.FirstOrDefault(b => b.Id == business.WorkshopId) : null;

    private static (Vector2 Block, Vector2 Person) PlaceInYard(Person person, Building workshop) =>
        YardPlaces[Math.Max(0, Colony.YardOf(workshop.Position).ToList().IndexOf(person.Position))];

    private static Vector2 WorkblockSpotOf(Person person, Building workshop)
    {
        var (_, spot) = PlaceInYard(person, workshop);
        return Flat(spot.X, spot.Y);
    }

    private static Vector2 WorkblockOf(Person person, Building workshop)
    {
        var (block, _) = PlaceInYard(person, workshop);
        return Flat(block.X, block.Y);
    }
}
