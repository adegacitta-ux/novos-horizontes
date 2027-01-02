using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class FirstMissionTests
{
    private static readonly GridPosition Clearing = new(20, 21);

    [Fact]
    public void The_group_lands_with_everything_in_their_hands_and_nothing_built()
    {
        var colony = TestGame.Land();
        Assert.Equal(MissionStage.Landing, colony.Mission);
        Assert.Equal(0, colony.Stock[ResourceKind.Water] + colony.Stock[ResourceKind.Food]);
        Assert.Equal(TestGame.Landing.Stock[ResourceKind.Water], Carried(colony, ResourceKind.Water));
        Assert.Equal(TestGame.Landing.Stock[ResourceKind.Food], Carried(colony, ResourceKind.Food));
        // A provisão já foi transferida para os pertences; isso não é consumo do estoque coletivo.
        Assert.Empty(colony.FlowsOf(ResourceKind.Water, TestGame.Rules.Ledger.KeepDays));
        Assert.Empty(colony.FlowsOf(ResourceKind.Food, TestGame.Rules.Ledger.KeepDays));
        Assert.Equal(colony.People.Count, colony.People.Select(p => p.Position).Distinct().Count());
        Assert.False(colony.IsFireLit);

        // Antes do lugar, nada mais começa.
        Assert.Equal(CommandResult.NotAvailableYet, colony.Assign(2, Assignment.Water));
        Assert.Equal(CommandResult.NotAvailableYet, colony.CanPlace(BuildingKind.Tent, new(18, 21)));
        Assert.Equal(CommandResult.ChooseCampFirst, colony.GatherWithFounder(colony.Nodes[0].Id));
        Assert.Equal(CommandResult.ChooseCampFirst, colony.CanLightFire());
    }

    [Fact]
    public void Walking_around_reveals_what_the_place_offers()
    {
        var colony = TestGame.Land();
        Assert.Equal(ObjectiveKind.LookAround, Guide.Next(colony)?.Kind);
        colony.MoveFounder(new(20, 23));
        colony.RunUntil(() => colony.Sights.Contains(Sight.Water) && colony.Sights.Contains(Sight.Trees), 240);
        Assert.Equal(ObjectiveKind.ChooseCamp, Guide.Next(colony)?.Kind);
        Assert.Single(colony.Events, e => e is { Kind: EventKind.SightFound, Sight: Sight.Water });

        var near = colony.SurveyFrom(Clearing);
        var far = colony.SurveyFrom(new(17, 30));
        Assert.True(near.Water < far.Water);
    }

    [Fact]
    public void The_camp_needs_dry_ground_with_room_and_is_chosen_only_once()
    {
        var colony = TestGame.Land();
        Assert.Equal(CommandResult.InvalidPlace, colony.CanCamp(new(17, 36)));
        Assert.Equal(CommandResult.InvalidPlace, colony.CanCamp(colony.Nodes.First(n => n.Kind == NodeKind.Tree && colony.IsRevealed(n.Position)).Position));
        Assert.Equal(CommandResult.NotExplored, colony.CanCamp(Clearing));
        Assert.Equal(CommandResult.NeedsCampRoom, colony.CanCamp(colony.Camp));
        Assert.Equal(CommandResult.Ok, colony.WalkAndCamp(new(27, 21)));
        Assert.Equal(new GridPosition(27, 21), colony.Camp);
        Assert.Equal(CommandResult.AlreadyBuilt, colony.ChooseCamp(Clearing));

        // Todos levam para lá o que tinham nas mãos.
        Assert.Equal(ObjectiveKind.Unload, Guide.Next(colony)?.Kind);
        colony.RunUntil(() => colony.StillUnloading == 0, 240);
        Assert.Equal(TestGame.Landing.Stock[ResourceKind.Water], colony.Stock[ResourceKind.Water]);
        Assert.Equal(TestGame.Landing.Stock[ResourceKind.Food], colony.Stock[ResourceKind.Food]);
    }

    [Fact]
    public void Without_a_choice_the_group_settles_by_itself_in_the_afternoon()
    {
        var colony = TestGame.Land();
        colony.RunUntilTime(1, 14);
        Assert.Equal(MissionStage.Landing, colony.Mission);
        colony.RunUntilTime(1, 16);
        Assert.Equal(MissionStage.Camping, colony.Mission);
        Assert.Equal(Clearing, colony.Camp);
    }

    [Fact]
    public void The_first_tent_is_carried_to_the_site_and_raised_by_the_group()
    {
        var colony = AtCamp();
        colony.RunUntil(() => Guide.Next(colony)?.Kind == ObjectiveKind.PlaceTent, 400);
        var before = colony.Stock[ResourceKind.Wood];
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Tent, new(17, 21)));
        var tent = colony.TentOf(colony.Founder)!;
        Assert.Equal(before - 5, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(5, colony.MissingAt(tent));

        var carriers = new HashSet<int>();
        var hasPreparedGround = false;
        colony.RunUntil(() =>
        {
            carriers.UnionWith(colony.People.Where(p => p.Cargo?.SiteId == tent.Id).Select(p => p.Id));
            hasPreparedGround |= tent.WorkDone > 0 && colony.MissingAt(tent) > 0;
            Assert.True(tent.WorkDone <= colony.WorkAllowedAt(tent));
            return tent.IsComplete;
        }, 400);
        Assert.True(carriers.Count >= 2);
        Assert.True(hasPreparedGround);
        Assert.Equal(1, colony.Time.Day);
        Assert.Equal(ObjectiveKind.LightFire, Guide.Next(colony)?.Kind);
    }

    [Fact]
    public void The_founder_alone_carries_prepares_and_builds()
    {
        var colony = AtCamp();
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] >= 5, 400);
        foreach (var person in colony.People.Skip(1))
        {
            colony.Assign(person.Id, Assignment.Water);
        }

        colony.Place(BuildingKind.Tent, new(17, 21));
        var tent = colony.TentOf(colony.Founder)!;
        colony.UseBuildingWithFounder(tent.Id);
        colony.RunUntil(() => tent.IsComplete, 400);
        Assert.Equal(0, colony.MissingAt(tent));
    }

    [Fact]
    public void Material_changes_hands_when_the_carrier_stops_and_comes_back_when_the_site_is_removed()
    {
        var colony = AtCamp();
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] >= 8, 600);
        var wood = colony.Stock[ResourceKind.Wood];
        colony.Place(BuildingKind.Tent, new(17, 21));
        var tent = colony.TentOf(colony.Founder)!;
        colony.UseBuildingWithFounder(tent.Id);
        colony.RunUntil(() => colony.Founder.Cargo?.SiteId == tent.Id, 200);
        var missing = colony.MissingAt(tent);
        Assert.Equal(CommandResult.Ok, colony.DepositWithFounder());
        Assert.Null(colony.Founder.Cargo);
        Assert.Equal(missing, colony.MissingAt(tent));

        colony.Demolish(tent.Id);
        Assert.DoesNotContain(colony.People, p => p.Cargo is { Use: CargoUse.ForSite });
        Assert.True(colony.Stock[ResourceKind.Wood] >= wood);
    }

    [Fact]
    public void The_founder_lights_the_fire_with_wood_from_the_stock()
    {
        var colony = AtCamp();
        Assert.Equal(CommandResult.NotEnoughWood, colony.LightFireWithFounder());
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] >= 3, 400);
        Assert.Equal(CommandResult.Ok, colony.LightFireWithFounder());
        colony.RunUntil(() => colony.IsFireBuilt, 200);
        Assert.True(colony.IsFireLit);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.FireLit && e.PersonId == colony.Founder.Id);
        Assert.Equal(CommandResult.AlreadyBuilt, colony.LightFireWithFounder());
    }

    [Fact]
    public void A_guided_first_day_ends_with_a_roof_a_fire_and_the_first_night()
    {
        var colony = AtCamp();
        FollowTheGuide(colony);
        Assert.Equal(MissionStage.Over, colony.Mission);
        var night = colony.FirstNight!;
        Assert.True(night.HadFire);
        Assert.Equal(colony.People.Count, night.Sheltered.Count + night.Outdoors.Count);
        Assert.True(night.Sheltered.Count >= 3, $"{night.Sheltered.Count} sob um teto");
        Assert.DoesNotContain(colony.Tools, t => t.Kind == ToolKind.Bucket);
        Assert.True(night.Water > 0);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.FirstNightOver);
    }

    [Fact]
    public void A_night_without_a_roof_is_felt_in_the_morning()
    {
        var careless = AtCamp();
        foreach (var person in careless.People.Skip(1))
        {
            careless.Assign(person.Id, Assignment.Water);
        }

        // Ninguém marca o lugar da barraca.
        careless.RunUntilTime(2, 6);
        var careful = AtCamp();
        FollowTheGuide(careful);
        careful.RunUntilTime(2, 6);
        Assert.Equal(careless.People.Count, careless.FirstNight!.Outdoors.Count);
        Assert.All(careful.People, p => Assert.Equal(GameRules.Full, p.Energy));
        Assert.Contains(careless.People, p => p.Energy < GameRules.Full * 85 / 100);
        Assert.All(careless.People, p => Assert.True(p.IsAlive));
    }

    [Fact]
    public void Water_and_food_reach_whoever_is_thirsty_on_the_beach()
    {
        var colony = Colony.Start(
            TestGame.Rules with { FirstMission = TestGame.Rules.FirstMission with { SettleHour = 23 } }, TestGame.Map, TestGame.Landing);
        colony.RunUntilTime(1, 22);
        Assert.True(Carried(colony, ResourceKind.Water) < TestGame.Landing.Stock[ResourceKind.Water]);
        Assert.All(colony.People, p => Assert.True(p.GetNeed(NeedKind.Water).Value > 5000));
    }

    [Fact]
    public void The_mission_survives_saving_at_every_step()
    {
        var colony = TestGame.Land();
        colony.MoveFounder(new(20, 23));
        for (var hour = 9; hour < 31; hour++)
        {
            colony.RunMinutes(60);
            if (hour == 10)
            {
                colony.ChooseCamp(Clearing);
            }

            if (colony.TentOf(colony.Founder) is null && colony.CanPlace(BuildingKind.Tent, new(17, 21)) == CommandResult.Ok)
            {
                colony.Place(BuildingKind.Tent, new(17, 21));
                colony.RunMinutes(12);
            }

            var json = SaveFile.Serialize(colony.ToSnapshot());
            var copy = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Landing);
            Assert.Equal(json, SaveFile.Serialize(copy.ToSnapshot()));
            colony.RunMinutes(5);
            copy.RunMinutes(5);
            Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));
        }

        Assert.Equal(MissionStage.Over, colony.Mission);
    }

    [Fact]
    public void Older_games_keep_their_camp_and_fire()
    {
        var colony = TestGame.Start();
        Assert.Equal(MissionStage.None, colony.Mission);
        Assert.True(colony.IsFireBuilt && colony.IsFireLit);
        Assert.Equal(CommandResult.AlreadyBuilt, colony.CanCamp(Clearing));
    }

    private static Colony AtCamp()
    {
        var colony = TestGame.Land();
        Assert.Equal(CommandResult.Ok, colony.WalkAndCamp(Clearing));
        return colony;
    }

    /// <summary>Faz só o que o quadro Próximo passo pede, até a manhã do segundo dia.</summary>
    private static void FollowTheGuide(Colony colony)
    {
        colony.RunUntil(() =>
        {
            switch (Guide.Next(colony)?.Kind)
            {
                case ObjectiveKind.WoodForTent or ObjectiveKind.WoodForFire when colony.Founder.Order is null:
                    var tree = colony.Nodes.Where(n => n.Kind == NodeKind.Tree && n.Amount > 0).MinBy(n => n.Position.DistanceTo(colony.Founder.Position))!;
                    colony.GatherWithFounder(tree.Id);
                    break;
                case ObjectiveKind.PlaceTent:
                    colony.Place(BuildingKind.Tent, new(17, 21));
                    break;
                case ObjectiveKind.FinishTent when colony.Founder.Order is not { Kind: OrderKind.Build }:
                    colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id);
                    break;
                case ObjectiveKind.LightFire when colony.Founder.Order is not { Kind: OrderKind.LightFire }:
                    colony.LightFireWithFounder();
                    break;
                case ObjectiveKind.GetWater:
                    colony.Assign(2, Assignment.Water);
                    break;
                case ObjectiveKind.GetFood:
                    colony.Assign(3, Assignment.Food);
                    break;
                case ObjectiveKind.SpendFirstNight when colony.Founder.Order is null && colony.IsNight:
                    colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id);
                    break;
            }

            return colony.Mission == MissionStage.Over;
        }, 2000);
    }

    private static int Carried(Colony colony, ResourceKind resource) =>
        colony.People.Sum(p => p.Cargo is { } cargo && cargo.Resource == resource ? cargo.Amount : 0);

    [Fact]
    public void Nobody_stays_bent_over_the_pile_after_the_material_is_gone()
    {
        var colony = TestGame.Land();
        var stuck = new Dictionary<int, int>();
        for (var minute = 0; minute < 14 * 60; minute++)
        {
            if (colony.TentOf(colony.Founder) is null)
            {
                var cell = new GridPosition(colony.Camp.X - 2, colony.Camp.Y);
                colony.Place(BuildingKind.Tent, cell);
            }

            colony.Tick();
            foreach (var person in colony.People)
            {
                stuck[person.Id] = Colony.IsPickingUp(person) ? stuck.GetValueOrDefault(person.Id) + 1 : 0;
                Assert.True(stuck[person.Id] <= colony.Rules.StoreMinutes, $"{person.Name} ficou {stuck[person.Id]} minutos abaixado");
            }
        }

        Assert.True(colony.TentOf(colony.Founder)!.IsComplete);
    }
}
