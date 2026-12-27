using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A banca: o que está à venda aparece nela, e quem vende ou compra fica diante do balcão.</summary>
public partial class ColonyView
{
    /// <summary>Quantas unidades à venda cada cesto ou pilha de toras representa.</summary>
    private const int GoodsPerPile = 5;

    /// <summary>Altura do balcão, na medida da célula.</summary>
    private const float CounterHeight = 0.42f;

    /// <summary>Lugares ao longo do balcão, na medida da célula: X para o lado da frente, Y ao comprido dele, Z para cima.</summary>
    private static readonly Vector3[] CounterPlaces = [new(0.2f, -0.13f, CounterHeight), new(0.2f, 0.09f, CounterHeight), new(0.2f, 0.31f, CounterHeight)];

    /// <summary>Toras no chão, junto da ponta aberta da banca, uma pilha sobre a outra.</summary>
    private static readonly Vector3[] LogPlaces = [new(-0.12f, -0.52f, 0f), new(-0.12f, -0.52f, 0.17f), new(-0.12f, -0.52f, 0.34f)];

    /// <summary>Diante do balcão, com espaço para duas pessoas lado a lado; depois, uma fila atrás delas.</summary>
    private static readonly Vector2[] CounterSpots = [Flat(0.86f, -0.42f), Flat(0.86f, 0.42f), Flat(1.55f, -0.5f), Flat(1.55f, 0.35f)];
    private static readonly Vector2[] OtherCounterSpots = [CounterSpots[1], CounterSpots[0], CounterSpots[3], CounterSpots[2]];

    private readonly Dictionary<int, long> _countedAt = [];
    private int _soldBefore;

    /// <summary>O que está à venda e onde: X e Y no chão, a partir do centro da banca, e Z para cima, na medida da célula.</summary>
    public IEnumerable<(string Name, Vector3 At, bool IsOnCounter)> GoodsOnSale
    {
        get
        {
            var baskets = _colony!.ForSale.Where(l => l.Good == ResourceKind.Food)
                .SelectMany(l => Enumerable.Repeat(BasketOf(l.Source), PilesOf(l.Amount)));
            return baskets.Zip(CounterPlaces, (name, at) => (name, at, true))
                .Concat(LogPlaces.Take(PilesOf(_colony.OnSale(ResourceKind.Wood))).Select(at => ("logs", at, false)));
        }
    }

    private static int PilesOf(int amount) => (amount + GoodsPerPile - 1) / GoodsPerPile;

    private static string BasketOf(FoodSource? source) => source switch
    {
        FoodSource.Eggs => "eggs",
        FoodSource.Meat => "meat",
        FoodSource.Fish => "fish_basket",
        FoodSource.Crop => "corn",
        _ => "basket",
    };

    /// <summary>Ponto do chão em pixels do jogo, a partir do centro da célula.</summary>
    private static Vector2 Flat(float x, float y) => new((32f * x) + (32f * y), (16f * x) - (16f * y));

    private void AddGoodsOnSale(Vector2 at, List<(float Depth, Action Draw)> items)
    {
        foreach (var (name, place, isOnCounter) in GoodsOnSale)
        {
            // No balcão, os da ponta direita ficam mais ao fundo; todos depois da própria banca.
            var ground = at + (Flat(place.X, place.Y) * 1.12f);
            items.Add((
                isOnCounter ? at.Y + 1f - place.Y : ground.Y + place.Z,
                () => DrawSprite(name, ground - new Vector2(0, 39f * place.Z * (isOnCounter ? 1.62f : 1f)), isOnCounter ? 0.62f : 0.72f)));
        }
    }

    /// <summary>A banca em que a pessoa vende, compra ou come o que acabou de comprar; nulo se não está nela.</summary>
    private Building? StallOf(Person person)
    {
        if (Arrival is null && person is { IsAlive: true, StepTarget: null, Order.Kind: OrderKind.Bank } && _colony!.BankHouse is { } bank)
        {
            return person.Position == Colony.CounterOf(bank) ? bank : null;
        }

        if (Arrival is not null || person is not { IsAlive: true, StepTarget: null } || _colony!.Market is not { } stall
            || person.Position != Colony.CounterOf(stall))
        {
            return null;
        }

        var isBuying = person.Order is { Kind: OrderKind.Shop };
        var isSelling = person is { Cargo.Use: CargoUse.ForSale, Order: null or { Kind: OrderKind.Deposit or OrderKind.Gather } };
        var isEating = person.Refreshing is { Need: NeedKind.Food } && person.MealDay == _colony.Time.Day;
        return isBuying || isSelling || isEating ? stall : null;
    }

    private Vector2 CounterSpotOf(Person person, Building stall) =>
        _toWorld(stall.Position) - _toWorld(person.Position) + OpenSpot(stall.Position, person.Id % 2 == 0 ? CounterSpots : OtherCounterSpots);

    /// <summary>Quem vende abaixa o cesto sobre o balcão, ou as toras até o chão; quem compra escolhe com as mãos.</summary>
    private string CounterPoseOf(Person person)
    {
        if (person.Order?.Kind == OrderKind.Bank)
        {
            // Estende a mão com o saquinho, ou para receber as moedas, e espera a conta.
            return HasPouch(person) ? "haul_stand" : BiteOf(person) == 1 ? "reach_1" : "reach_2";
        }

        var isDone = person.StoringMinutes > _colony!.Rules.Market.ServeMinutes / 2;
        return person.Cargo switch
        {
            null => BiteOf(person) == 1 ? "reach_1" : "reach_2",
            { Resource: ResourceKind.Wood } => isDone ? "dip_0" : "dip_1",
            _ => isDone ? "dip_1" : "carry_stand",
        };
    }

    /// <summary>
    /// Leva o saquinho quem vai guardar, até a metade da conta no balcão; quem tira, ou pede e ouve um sim,
    /// só o tem na outra metade, com as moedas dentro.
    /// </summary>
    private bool HasPouch(Person person)
    {
        var isCounted = person.StoringMinutes > _colony!.Rules.Bank.ServeMinutes / 2;
        return person.Order?.Errand switch
        {
            BankErrand.Deposit => !isCounted,
            BankErrand.Withdraw => isCounted && _colony.Bank is { Vault: > 0 },
            _ => isCounted && _colony.Bank is not null && _colony.LoanWantedBy(person) is > 0 and var wanted
                && _colony.Consider(person, wanted).Kind == LoanAnswerKind.Granted,
        };
    }

    /// <summary>As moedas tilintam quando alguém paga e no balcão do banco.</summary>
    private void SoundSales()
    {
        foreach (var person in _colony!.People.Where(p => p.Order?.Kind == OrderKind.Bank && p.StoringMinutes == (_colony.Rules.Bank.ServeMinutes / 2) + 1 && StallOf(p) is not null))
        {
            if (_countedAt.GetValueOrDefault(person.Id) != _colony.Time.TotalMinutes)
            {
                _countedAt[person.Id] = _colony.Time.TotalMinutes;
                Sounded?.Invoke("coins", _toWorld(_colony.BankHouse!.Position));
            }
        }

        var sold = _colony!.MarketDays.Sum(d => d.Sold);
        if (sold > _soldBefore && _colony.Market is { } stall)
        {
            Sounded?.Invoke("coins", _toWorld(stall.Position));
        }

        _soldBefore = sold;
    }
}
