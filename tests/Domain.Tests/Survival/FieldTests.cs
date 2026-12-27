using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A primeira lavoura: da terra à colheita, uma vez por ano.</summary>
public class FieldTests
{
    private const int Spring = 25;
    private const int Autumn = 31;
    private const int Winter = 34;

    private static readonly GridPosition Corner = new(23, 19);

    /// <summary>Capim longe do acampamento.</summary>
    private static readonly GridPosition Meadow = TestGame.Map.Positions().Where(c => TestGame.Map.GetTerrain(c) == TerrainType.Grass).MaxBy(c => c.DistanceTo(Corner));

    [Fact]
    public void Only_a_lean_winter_makes_someone_propose_the_field()
    {
        Assert.False(AfterWinter(lowest: 90).IsFieldKnown);

        var colony = AfterWinter(lowest: 25);
        Assert.True(colony.IsFieldKnown);
        colony.RunUntil(() => colony.Proposal is not null, GameTime.MinutesPerDay);
        Assert.Equal((BuildingKind.Field, ProposalReason.LeanWinter), (colony.Proposal!.Building, colony.Proposal.Reason));

        colony.Answer(ProposalAnswer.Accept);
        colony.RunUntil(() => colony.Field?.Crop!.Stage == CropStage.Growing, 3 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.FirstSowing);

        static Colony AfterWinter(int lowest)
        {
            var colony = WithField(null, day: Spring - 1, hour: 23, s => s with { IsFieldKnown = false, WinterFoodLow = lowest });
            colony.RunUntilTime(Spring, 7);
            return colony;
        }
    }

    [Fact]
    public void The_lowest_point_of_the_winter_is_remembered()
    {
        var colony = WithField(null, day: Winter - 1, hour: 23, s => s with { WinterFoodLow = 3 });
        colony.RunUntilTime(Winter, 2);
        var full = colony.WinterFoodLow!.Value;
        Assert.True(full > 3);
        colony.RunUntilTime(Winter + 2, 20);
        Assert.InRange(colony.WinterFoodLow.Value, 0, full - 1);
    }

    [Fact]
    public void The_group_tills_sows_tends_and_harvests_within_the_year()
    {
        var colony = WithField(new CropSnapshot(CropStage.Fallow), change: s => WithStock(s, ResourceKind.Food, 40));
        colony.RunUntil(() => Crop(colony).Stage == CropStage.Growing, 3 * GameTime.MinutesPerDay);
        Assert.Equal(Season.Spring, colony.Season);
        var water = colony.WaterFor(colony.Field!);
        Assert.Equal(colony.Rules.Fields.WaterPerDay, water);

        colony.RunUntilTime(Autumn, 7);
        Assert.Equal(CropStage.Ripe, Crop(colony).Stage);
        Assert.InRange(Crop(colony).Yield, colony.Rules.Fields.Harvest * 90 / 100, colony.Rules.Fields.Harvest);

        colony.RunUntil(() => Crop(colony).Stage == CropStage.Fallow, 3 * GameTime.MinutesPerDay);
        Assert.Equal(Crop(colony).Yield, Crop(colony).Harvested);
        colony.RunUntil(() => colony.RecentFoods.Contains(FoodSource.Crop), 600);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.FirstHarvest);
        Assert.Equal(FarmWait.Spring, colony.WhyNoFarming(colony.Field!));
    }

    [Theory]
    [InlineData(0, CropCause.Drought)]
    [InlineData(100, CropCause.Weeds)]
    public void A_neglected_field_gives_little_and_says_why(int rainPercent, CropCause cause)
    {
        var colony = WithField(Sown, change: Stop, rules: r => Rain(r, rainPercent));
        colony.RunUntilTime(Autumn, 7);

        var crop = Crop(colony);
        Assert.InRange(crop.Food, 1, colony.Rules.Fields.Harvest / 2);
        Assert.Contains(crop.Notes, n => n.Cause == cause && n.Change < 0);
        // Só o dia de semear conta como cuidado.
        Assert.Single(crop.Notes, n => n.Cause == CropCause.Care);
        Assert.Single(colony.Events, e => e.Kind == EventKind.CropHurt && e.Crop == cause);
    }

    [Fact]
    public void Two_days_of_rain_and_too_many_rabbits_weaken_even_a_tended_field_but_by_half()
    {
        var tended = Losses(stop: false);
        var neglected = Losses(stop: true);
        Assert.Contains(tended, n => n.Cause == CropCause.Flood);
        Assert.Contains(tended, n => n.Cause == CropCause.Rabbits);
        Assert.True(tended.Sum(n => n.Change) > neglected.Sum(n => n.Change));
        Assert.DoesNotContain(Losses(stop: false, rabbits: 2), n => n.Cause == CropCause.Rabbits);

        static List<CropNote> Losses(bool stop, int rabbits = 8)
        {
            var colony = WithField(
                Sown, change: s => (stop ? Stop(s) : s) with
                {
                    // Sem arma ninguém caça, e os coelhos continuam muitos.
                    Tools = [.. s.Tools!.Where(t => t.Kind is not (ToolKind.Knife or ToolKind.Spear))],
                    Animals = [.. Enumerable.Range(1, rabbits).Select(i => new AnimalSnapshot(i, AnimalKind.Rabbit, Meadow, Meadow))],
                },
                rules: r => Rain(r, 100));
            colony.RunUntilTime(Spring + 3, 7);
            return [.. Crop(colony).Notes.Where(n => n.Cause is CropCause.Flood or CropCause.Rabbits)];
        }
    }

    [Fact]
    public void What_is_left_standing_dies_in_the_winter_and_the_next_year_starts_over()
    {
        var colony = WithField(new CropSnapshot(CropStage.Ripe, SownDay: Spring, Vigor: 100, Food: 45, Yield: 45), day: Autumn + 2, change: Stop);
        Assert.Contains(colony.GetAlerts(), a => a is { Kind: AlertKind.FieldWaiting, Farm: FarmTask.Harvest, Cause: ShortageCause.Stopped });
        colony.RunUntil(() => Crop(colony).Stage == CropStage.Fallow, 4 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.CropLost);

        colony.SetPriority(Goal.Fields, PriorityLevel.Normal);
        colony.RunUntil(() => Crop(colony).Stage == CropStage.Growing, 5 * GameTime.MinutesPerDay);
        Assert.Equal(Season.Spring, colony.Season);
    }

    [Fact]
    public void After_the_first_day_of_summer_it_is_too_late_to_sow()
    {
        var late = WithField(new CropSnapshot(CropStage.Tilled), day: Spring + 4);
        Assert.False(late.CanStillSow);
        Assert.Equal(CommandResult.WaitsForSpring, late.FarmWithFounder(late.Field!.Id));
        late.RunUntilTime(Spring + 5, 7);
        Assert.Equal(CropStage.Fallow, Crop(late).Stage);
        Assert.True(WithField(new CropSnapshot(CropStage.Tilled), day: Spring + 3).CanStillSow);
    }

    [Fact]
    public void Watering_needs_water_and_a_full_store_holds_the_harvest()
    {
        var dry = WithField(Sown, day: Spring + 1, change: s => WithStock(s, ResourceKind.Water, 2), rules: r => Rain(r, 0));
        Assert.Equal(FarmWait.Water, dry.WhyNoFarming(dry.Field!));
        Assert.Equal(CommandResult.NotEnoughWater, dry.FarmWithFounder(dry.Field!.Id));

        var full = WithField(new CropSnapshot(CropStage.Ripe, SownDay: Spring, Food: 45, Yield: 45), day: Autumn, change: s => WithStock(s, ResourceKind.Food, 999));
        Assert.Equal(CommandResult.NoRoom, full.FarmWithFounder(full.Field!.Id));
        Assert.Contains(full.GetAlerts(), a => a is { Kind: AlertKind.FieldWaiting, Cause: ShortageCause.NoSource });
    }

    [Fact]
    public void The_founder_can_work_the_whole_field_when_told_to()
    {
        var colony = WithField(new CropSnapshot(CropStage.Fallow), change: Stop);
        Assert.Equal(CommandResult.Ok, colony.UseBuildingWithFounder(colony.Field!.Id));
        colony.RunUntil(() => colony.CellsDone(colony.Field) > 0, GameTime.MinutesPerDay);
        Assert.Equal(colony.Field, colony.BuildingAt(colony.Founder.Position));
        colony.RunUntil(() => Crop(colony).Stage == CropStage.Tilled, 2 * GameTime.MinutesPerDay);
        Assert.Equal(CommandResult.InvalidTarget, colony.FarmWithFounder(1));
    }

    [Fact]
    public void Each_worker_takes_a_square_of_their_own()
    {
        var colony = WithField(new CropSnapshot(CropStage.Fallow));
        var most = 0;
        for (var i = 0; i < GameTime.MinutesPerDay + 700; i++)
        {
            colony.Tick();
            var cells = colony.FarmersOf(colony.Field!).Select(p => colony.FarmCellOf(p, colony.Field!)).ToList();
            most = Math.Max(most, cells.Count);
            Assert.True(cells.Count <= colony.Rules.Fields.Workers);
            if (colony.CellsDone(colony.Field!) + cells.Count <= 4)
            {
                Assert.Equal(cells.Count, cells.Distinct().Count());
            }
        }

        Assert.True(most > 1);
    }

    [Fact]
    public void The_field_survives_saving_in_the_middle_of_the_work()
    {
        var colony = WithField(new CropSnapshot(CropStage.Fallow));
        colony.RunMinutes(GameTime.MinutesPerDay + 700);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));
        colony.RunMinutes(5 * GameTime.MinutesPerDay);
        loaded.RunMinutes(5 * GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    private static CropSnapshot Sown => new(CropStage.Growing, SownDay: Spring, Vigor: TestGame.Rules.Fields.StartVigor);

    private static Crop Crop(Colony colony) => colony.Field!.Crop!;

    private static ColonySnapshot Stop(ColonySnapshot s) =>
        s with { Priorities = new Dictionary<Goal, PriorityLevel>(s.Priorities) { [Goal.Fields] = PriorityLevel.Stopped } };

    private static ColonySnapshot WithStock(ColonySnapshot s, ResourceKind resource, int amount) =>
        s with { Stock = new Dictionary<ResourceKind, int>(s.Stock) { [resource] = amount } };

    private static GameRules Rain(GameRules rules, int percent) =>
        rules with { Seasons = rules.Seasons.ToDictionary(s => s.Key, s => s.Value with { RainPercent = percent }) };

    /// <summary>Assentamento no terceiro ano, com fartura e, se pedido, o canteiro pronto.</summary>
    private static Colony WithField(
        CropSnapshot? crop, int day = Spring, int hour = 8, Func<ColonySnapshot, ColonySnapshot>? change = null, Func<GameRules, GameRules>? rules = null)
    {
        var colony = SettlementTests.StartSettlement(SettlementTests.Plenty.ToDictionary(s => s.Key, _ => 100));
        var s = colony.ToSnapshot() with { Minute = ((day - 1L) * GameTime.MinutesPerDay) + (hour * 60), IsFieldKnown = true, Animals = [] };
        if (crop is not null)
        {
            s = s with
            {
                Buildings = [.. s.Buildings, new BuildingSnapshot(99, BuildingKind.Field, Corner, 9999, true, TendedDay: crop.SownDay, Crop: crop)],
                NextBuildingId = 100,
            };
        }

        return Colony.FromSnapshot(rules?.Invoke(colony.Rules) ?? Rain(colony.Rules, 0), colony.Map, change?.Invoke(s) ?? s, TestGame.Scenario);
    }
}
