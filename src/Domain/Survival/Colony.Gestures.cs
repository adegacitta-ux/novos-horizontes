using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Pequenas paradas que contam quem a pessoa é, uma vez por dia. O jogo não as explica: a história contada junto do fogo é
/// que dá sentido a elas.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Se o hábito ainda não apareceu hoje e pode aparecer agora.</summary>
    private bool MayShow(Person person, GestureKind kind) =>
        person.Habit == kind && person.GestureDay != Time.Day && !person.IsFounder && Mission is MissionStage.None or MissionStage.Over
        && CanWork(person) && !ShouldWarmUp(person);

    private void Pause(Person person, GestureKind kind, GridPosition cell) =>
        person.Gesture = new Gesture(kind, cell, Rules.Evening.GestureMinutes[kind]);

    /// <summary>Quem viu o pomar virar lenha para um instante diante do primeiro toco do caminho.</summary>
    private bool StopAtStump(Person person)
    {
        if (!MayShow(person, GestureKind.Stumps) || IsNight || IsRaining || person.Cargo is not null
            || _nodes.Find(n => n is { Kind: NodeKind.Tree, Amount: 0, IsPlanted: false } && n.Position.DistanceTo(person.Position) == 1) is not { } stump)
        {
            return false;
        }

        person.GestureDay = Time.Day;
        Pause(person, GestureKind.Stumps, stump.Position);
        return true;
    }

    /// <summary>
    /// Quem perdeu as ferramentas guarda as de todos antes de se sentar. Verdadeiro enquanto isso o ocupa;
    /// <paramref name="way"/> leva até o lugar.
    /// </summary>
    private bool TidyTools(Person person, out Order? way)
    {
        way = null;
        if (!MayShow(person, GestureKind.Tools) || !_tools.Exists(t => !Rules.Tools[t.Kind].IsClothing))
        {
            return false;
        }

        var place = _buildings.Find(b => b is { Kind: BuildingKind.Workbench, IsComplete: true })?.Position ?? StoragePosition;
        if (person.Position.DistanceTo(place) == 1)
        {
            person.GestureDay = Time.Day;
            Pause(person, GestureKind.Tools, place);
            return true;
        }

        if (WayBeside(person, place) is not { } order)
        {
            return false;
        }

        way = order;
        return true;
    }

    /// <summary>Quem perdeu alguém para o frio olha as barracas dos outros, à luz do fogo, antes de entrar na sua.</summary>
    private bool CheckTents(Person person, out Order? way)
    {
        way = null;
        if (!IsFireLit || IsRaining || Time.Hour < Rules.NightStartHour || IsChilled(person) || !MayShow(person, GestureKind.Tents))
        {
            return false;
        }

        var tents = _buildings
            .Where(b => b is { Kind: BuildingKind.Tent, IsComplete: true } && b.OwnerId != person.Id && IsProtected(b.Position)
                && _people.Exists(p => p.Id == b.OwnerId && p.IsAlive))
            .OrderBy(b => b.Position.DistanceTo(Camp)).ThenBy(b => b.Id)
            .Take(Rules.Evening.TentsToCheck).ToList();
        for (; person.TentsChecked < tents.Count; person.TentsChecked++)
        {
            var place = tents[person.TentsChecked].Position;
            if (person.Position.DistanceTo(place) == 1)
            {
                person.TentsChecked++;
                Pause(person, GestureKind.Tents, place);
                return true;
            }

            if (WayBeside(person, place) is { } order)
            {
                way = order;
                return true;
            }
        }

        (person.GestureDay, person.TentsChecked) = (Time.Day, 0);
        return false;
    }

    private Order? WayBeside(Person person, GridPosition place) =>
        FreeCellsAround(place, person).Where(c => CanReach(person, c)).Cast<GridPosition?>().FirstOrDefault() is { } cell
            ? new Order(OrderKind.Move, cell) : null;
}
