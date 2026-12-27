using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Como se entra em casa e em que ponto do passo cada pessoa aparece.</summary>
public class WalkingTests
{
    [Fact]
    public void People_enter_and_leave_home_by_the_door()
    {
        var colony = Village();

        // Quem já estava a caminho quando a partida foi gravada acaba aquele caminho.
        colony.RunMinutes(60);
        var (entered, left) = (0, 0);
        for (var minute = 0; minute < 2 * GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            foreach (var person in colony.People.Where(p => p.IsAlive))
            {
                if (colony.TentOf(person) is not { } home || colony.DoorstepOf(home) is not { } door || person.StepTarget is not { } next)
                {
                    continue;
                }

                if (next == home.Position)
                {
                    Assert.True(door == person.Position, $"{person.Name} entrou em {home.Position} por {person.Position} com {person.Order} no minuto {minute}.");
                    entered++;
                }
                else if (person.Position == home.Position)
                {
                    Assert.True(door == next, $"{person.Name} saiu de {home.Position} por {next} com {person.Order} no minuto {minute}.");
                    left++;
                }
            }
        }

        Assert.True(entered > 0 && left > 0, $"Entraram {entered} vezes e saíram {left}.");
    }

    [Fact]
    public void On_a_trail_the_next_step_starts_as_soon_as_the_last_one_ends()
    {
        var colony = Village();
        var carried = 0;
        for (var minute = 0; minute < GameTime.MinutesPerDay; minute++)
        {
            var shown = colony.People.Where(p => p.IsAlive).ToDictionary(p => p.Id, p => (p.Position, Step: colony.StepAt(p, 1f)));
            colony.Tick();
            foreach (var person in colony.People.Where(p => p.IsAlive && shown.ContainsKey(p.Id)))
            {
                var (was, before) = shown[person.Id];
                var now = colony.StepAt(person, 0f);

                // Quem já aparecia na célula seguinte continua dali quando o minuto vira, a não ser que mude de rumo.
                if (before.From != was && now.From == before.From && now.To == before.To)
                {
                    Assert.Equal(before.Progress, now.Progress, 3);
                    carried++;
                }
            }
        }

        Assert.True(carried > 0);
    }

    [Fact]
    public void Steering_stops_at_a_building_and_at_the_fire()
    {
        var saved = Village().ToSnapshot();
        var store = saved.Buildings.First(b => b.Kind == BuildingKind.Storehouse).Position;
        foreach (var (place, way) in ((GridPosition, int)[])[(new(store.X, store.Y + 2), -1), (new(saved.Camp.X, saved.Camp.Y + 2), -1)])
        {
            var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, saved with
            {
                People = [.. saved.People.Select(p => p.IsFounder ? p with { Position = place, StepTarget = null, Path = [], Order = null } : p)],
            }, TestGame.Landing);
            colony.SteerFounder(0, way);
            colony.RunMinutes(40);
            Assert.Equal(new GridPosition(place.X, place.Y - 1), colony.Founder.Position);
        }
    }

    private static Colony Village() => Colony.FromSnapshot(
        TestGame.Rules, TestGame.Map,
        SaveFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "OldSaves", "0.41-dia-41.json"))), TestGame.Landing);
}
