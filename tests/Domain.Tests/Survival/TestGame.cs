using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Partidas montadas com os dados reais do jogo.</summary>
internal static class TestGame
{
    public static GameRules Rules { get; } = GameJson.ParseRules(Read("rules", "survival.json"));

    /// <summary>O cenário como o jogador o recebe, com a primeira missão.</summary>
    public static Scenario Landing { get; } = GameJson.ParseScenario(Read("scenarios", "first_landing.json"));

    /// <summary>O mesmo cenário já com o acampamento de pé, para testar o que vem depois da missão.</summary>
    public static Scenario Scenario { get; } = Landing with
    {
        FirstMission = false,
        Stock = new Dictionary<ResourceKind, int>(Landing.Stock) { [ResourceKind.Water] = 12 },
    };

    /// <summary>Partida nova de verdade: o grupo na praia, com os pertences nas mãos.</summary>
    public static Colony Land(int seed = 0) => Colony.Start(Rules, Map, Landing, seed);

    /// <summary>Quem lidera vai na direção do lugar até vê-lo, e então marca ali o acampamento.</summary>
    public static CommandResult WalkAndCamp(this Colony colony, GridPosition cell)
    {
        colony.MoveFounder(cell);
        colony.RunUntil(() => colony.IsRevealed(cell), 240);
        return colony.ChooseCamp(cell);
    }

    /// <summary>O cenário das partidas novas, na ilha maior.</summary>
    public static Scenario Wide { get; } = GameJson.ParseScenario(Read("scenarios", "wide_island.json"), name => Read("scenarios", name + ".json"));

    public static WorldMap WideMap { get; } = WorldMapParser.Parse(Read("maps", Wide.Map + ".txt"));

    public static WorldMap Map { get; } = WorldMapParser.Parse(Read("maps", Scenario.Map + ".txt"));

    public static Colony Start(GameRules? rules = null) => Colony.Start(rules ?? Rules, Map, Scenario);

    /// <summary>Partida com madeira e construções liberadas desde o início.</summary>
    public static Colony StartWithWood(int wood = 40)
    {
        var rules = Rules with
        {
            Buildings = Rules.Buildings.ToDictionary(b => b.Key, b => b.Value with { AvailableDay = 1 }),
        };
        var stock = new Dictionary<ResourceKind, int>(Scenario.Stock) { [ResourceKind.Wood] = wood };
        return Colony.Start(rules, Map, Scenario with { Stock = stock });
    }

    public static void RunMinutes(this Colony colony, int minutes)
    {
        for (var i = 0; i < minutes; i++)
        {
            colony.Tick();
        }
    }

    public static void RunUntil(this Colony colony, Func<bool> condition, int limit = 5000)
    {
        for (var i = 0; !condition(); i++)
        {
            Assert.True(i < limit, "A condição não aconteceu a tempo.");
            colony.Tick();
        }
    }

    public static void RunUntilTime(this Colony colony, int day, int hour) =>
        colony.RunUntil(() => colony.Time.Day == day && colony.Time.Hour == hour, 30 * GameTime.MinutesPerDay);

    private static string Read(string folder, string file) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, folder, file));
}
