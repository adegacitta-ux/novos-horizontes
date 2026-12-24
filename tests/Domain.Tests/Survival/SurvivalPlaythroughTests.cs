using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Partidas inteiras com os números reais do jogo.</summary>
public class SurvivalPlaythroughTests
{
    [Fact]
    public void A_reasonable_player_keeps_everyone_alive_for_twenty_days()
    {
        var colony = TestGame.Start();
        PlayUntilDay(colony, 21);

        Assert.All(colony.People, p => Assert.True(p.IsAlive, $"{p.Name} morreu: {p.DeathCause}"));
        Assert.All(colony.People, p => Assert.Equal(GameRules.Full, p.Health));
    }

    [Fact]
    public void Ignoring_shelter_eventually_kills_from_cold()
    {
        var colony = TestGame.Start();
        colony.Assign(2, Assignment.Water);
        colony.RunUntilTime(1, 12);
        colony.Assign(3, Assignment.Food);
        colony.Assign(4, Assignment.Food);
        colony.RunUntil(() => colony.IsOver, 30 * GameTime.MinutesPerDay);

        Assert.Equal(NeedKind.Shelter, colony.Founder.DeathCause);
        Assert.True(colony.Time.Day >= 6, $"Morreu cedo demais, no dia {colony.Time.Day}.");
    }

    [Fact]
    public void Every_source_can_be_reached_from_the_camp()
    {
        var colony = TestGame.Start();
        Assert.All(colony.Nodes, node => Assert.NotNull(
            Pathfinder.Find(colony.Map, colony.Camp, p => p.DistanceTo(node.Position) <= 1)));
    }

    [Theory]
    [InlineData(1, 17)]
    [InlineData(3, 10)]
    [InlineData(4, 23)]
    public void A_loaded_game_continues_exactly_like_the_original(int day, int hour)
    {
        var original = TestGame.Start();
        PlayUntilDay(original, day);
        original.RunUntil(() => original.Time.Hour == hour);
        original.RunMinutes(7);

        var json = SaveFile.Serialize(original.ToSnapshot());
        var loaded = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(json));
        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));

        original.RunMinutes(2 * GameTime.MinutesPerDay);
        loaded.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(original.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    /// <summary>Reage aos desafios conforme eles aparecem, sem usar o fundador para coletar.</summary>
    private static void PlayUntilDay(Colony colony, int day)
    {
        colony.Assign(2, Assignment.Water);
        while (colony.Time.Day < day && !colony.IsOver)
        {
            colony.Tick();
            if (colony.Time is { Day: 1, Hour: 12, Minute: 0 })
            {
                colony.Assign(3, Assignment.Food);
            }
            else if (colony.Time is { Day: 3, Hour: 6, Minute: 0 })
            {
                colony.Assign(4, Assignment.Wood);
            }

            var shelters = colony.Buildings.Count;
            if (shelters < 2
                && colony.Place(BuildingKind.Shelter, new(19 + (shelters * 2), 20)) == CommandResult.Ok)
            {
                colony.UseBuildingWithFounder(colony.Buildings[^1].Id);
            }
            else if (colony.Founder.Order is null && colony.Buildings.FirstOrDefault(b => !b.IsComplete) is { } site)
            {
                colony.UseBuildingWithFounder(site.Id);
            }
        }
    }
}
