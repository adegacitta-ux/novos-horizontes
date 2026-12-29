using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class FirstWeekTests
{
    private static readonly GridPosition Bench = new(22, 19);

    [Fact]
    public void On_the_second_morning_the_group_must_choose_what_to_do_with_the_provisions()
    {
        var colony = OnDay(2);
        colony.RunUntil(() => colony.PendingDilemma is not null, 300);
        Assert.Equal(DilemmaKind.Provisions, colony.PendingDilemma);
        Assert.Equal(TestGame.Rules.FirstWeek.ProvisionsHour, colony.Time.Hour);
        Assert.Contains(Guide.WeekTasks(colony), t => t is { Goal: WeekGoal.Provisions, IsDone: false });

        colony.Decide(DilemmaChoice.SaveProvisions);
        Assert.Contains(Guide.WeekTasks(colony), t => t is { Goal: WeekGoal.Provisions, IsDone: true });
        colony.RunUntilTime(3, 12);
        Assert.Null(colony.PendingDilemma);
        Assert.Single(colony.Decisions);
    }

    [Fact]
    public void With_almost_no_food_there_is_nothing_to_choose()
    {
        var colony = OnDay(2, s => s with { Stock = Stocked(food: 3) });
        colony.StayWithFounder();
        colony.RunUntilTime(2, 14);
        Assert.Null(colony.PendingDilemma);
        Assert.Empty(colony.Decisions);
    }

    [Fact]
    public void Eating_well_costs_food_now_and_makes_work_less_tiring_for_three_days()
    {
        var colony = Decided(DilemmaChoice.ShareProvisions, out var before);
        Assert.Equal(before - colony.People.Count, colony.Stock[ResourceKind.Food]);
        Assert.All(colony.People, p => Assert.Equal(GameRules.Full, p.GetNeed(NeedKind.Food).Value));

        var sparing = Decided(DilemmaChoice.SaveProvisions, out _);
        Assert.True(WorkUntilBreak(colony) > WorkUntilBreak(sparing));

        colony.RunUntilTime(4, 23);
        Assert.True(colony.IsWellFed);
        colony.RunUntilTime(5, 1);
        Assert.False(colony.IsWellFed);
    }

    [Fact]
    public void Sparing_the_provisions_makes_the_food_last_longer()
    {
        var full = Decided(DilemmaChoice.ShareProvisions, out _);
        var sparing = Decided(DilemmaChoice.SaveProvisions, out _);
        full.RunUntilTime(5, 1);
        sparing.RunUntilTime(5, 1);
        Assert.True(Eaten(sparing) + full.People.Count <= Eaten(full));
        Assert.All(sparing.People, p => Assert.True(p.IsAlive));

        static int Eaten(Colony colony) => 40 - colony.Stock[ResourceKind.Food];
    }

    [Fact]
    public void Sparing_cuts_hunger_to_the_promised_share_and_not_below_it()
    {
        var normal = OnDay(2);
        normal.RunUntilTime(2, 10);
        var sparing = Decided(DilemmaChoice.SaveProvisions, out _);
        sparing.RunUntilTime(2, 10);
        var (usual, less) = (HungerInAnHour(normal), HungerInAnHour(sparing));
        Assert.Equal(usual * TestGame.Rules.FirstWeek.SparingHungerPercent / 100, less);

        // Salvar no meio não muda a conta, e o efeito acaba junto com os três dias.
        sparing.RunUntilTime(3, 12);
        var reloaded = Reload(sparing, s => s);
        sparing.RunUntilTime(5, 1);
        reloaded.RunUntilTime(5, 1);
        Assert.Equal(SaveFile.Serialize(sparing.ToSnapshot()), SaveFile.Serialize(reloaded.ToSnapshot()));
        Assert.False(reloaded.IsSparing);
        Assert.Equal(usual, HungerInAnHour(reloaded));

        static int HungerInAnHour(Colony colony)
        {
            var full = Reload(colony, s => s with
            {
                People = [.. s.People.Select(p => p with { Needs = p.Needs.ToDictionary(n => n.Key, _ => new Need(GameRules.Full, 0)) })],
            });
            var before = full.People[1].GetNeed(NeedKind.Food).Value;
            for (var minute = 0; minute < 60; minute++)
            {
                full.Tick();
            }

            return before - full.People[1].GetNeed(NeedKind.Food).Value;
        }
    }

    [Fact]
    public void The_question_counts_what_was_gathered_and_the_meal_takes_exactly_its_price()
    {
        // Os 12 do barco mais uma moita inteira: 22 na pergunta é estoque de verdade.
        var boat = TestGame.Scenario.Stock[ResourceKind.Food];
        var bush = TestGame.Rules.Nodes[NodeKind.BerryBush].Capacity;
        var colony = OnDay(2, s => s with { Stock = Stocked(boat + bush) });
        colony.RunUntil(() => colony.PendingDilemma is not null, 300);
        Assert.Equal(22, colony.Stock[ResourceKind.Food]);
        var price = colony.ProvisionsMeal;

        var sparing = Reload(colony, s => s);
        Assert.Equal(DilemmaKind.Provisions, sparing.PendingDilemma);
        sparing.Decide(DilemmaChoice.SaveProvisions);
        Assert.Equal(22, sparing.Stock[ResourceKind.Food]);
        colony.Decide(DilemmaChoice.ShareProvisions);
        Assert.Equal(22 - price, colony.Stock[ResourceKind.Food]);
        Assert.Equal(price, colony.FlowsOf(ResourceKind.Food, 1).Single(f => f.Flow == StockFlow.Shared).Amount);
    }

    [Fact]
    public void At_dusk_everyone_leaves_the_work_and_listens_to_one_story_a_day()
    {
        var colony = OnDay(3);
        foreach (var person in colony.People.Skip(1))
        {
            colony.Assign(person.Id, Assignment.Wood);
        }

        var clara = colony.People.Single(p => p.Name == "Clara");
        Assert.Null(colony.PastOf(clara));
        Assert.Null(colony.WishOf(clara));
        Assert.Equal(clara, colony.NextTeller);
        colony.RunUntil(() => colony.IsStoryKnown(clara), 1200);
        Assert.Equal((3, TestGame.Rules.FirstWeek.StoryHour), (colony.Time.Day, colony.Time.Hour));
        Assert.All(colony.People.Skip(1), p => Assert.True(colony.IsByTheFire(p)));
        Assert.NotNull(colony.PastOf(clara));
        Assert.Equal(WishKind.Workbench, colony.WishOf(clara)?.Kind);
        Assert.Null(colony.NextTeller);

        // Ninguém fica preso na conversa.
        colony.RunUntilTime(4, 8);
        Assert.Contains(colony.People.Skip(1), p => p.Order is not null);
        var ana = colony.People.Single(p => p.Name == "Ana");
        Assert.Equal(ana, colony.NextTeller);
        colony.RunUntil(() => colony.IsStoryKnown(ana), 1200);
        Assert.Equal(WishKind.FoodStock, colony.WishOf(ana)?.Kind);
        var anaProgress = colony.ProgressOf(colony.WishOf(ana)!);
        Assert.Equal(40, anaProgress.Target);
        Assert.InRange(anaProgress.Progress, 0, anaProgress.Target);
        Assert.Contains(Guide.WeekTasks(colony), t => t is { Goal: WeekGoal.Wish, PersonId: var id } && id == ana.Id && !t.IsDone);

        // A história de Bento vem depois, e seu desejo é cuidado com o frio, não mais uma obra.
        colony.RunUntilTime(5, 8);
        var bento = colony.People.Single(p => p.Name == "Bento");
        Assert.Equal(bento, colony.NextTeller);
        colony.RunUntil(() => colony.IsStoryKnown(bento), 1200);
        Assert.Equal(WishKind.Coats, colony.WishOf(bento)?.Kind);
        Assert.Equal((0, colony.People.Count(p => p.IsAlive)), colony.ProgressOf(colony.WishOf(bento)!));
        Assert.Contains(Guide.WeekTasks(colony), t => t is { Goal: WeekGoal.Wish, PersonId: var id } && id == bento.Id && !t.IsDone);

        colony.RunUntilTime(6, 6);
        Assert.Equal(3, colony.Chronicle.Count(e => e.Kind == ChronicleKind.StoryTold));
    }

    [Fact]
    public void Granting_a_wish_is_remembered_and_the_person_works_harder()
    {
        var colony = OnDay(3);
        var clara = colony.People.Single(p => p.Name == "Clara");
        colony.RunUntil(() => colony.IsStoryKnown(clara), 1200);
        Assert.Contains(Guide.WeekTasks(colony), t => t.Goal == WeekGoal.Wish && t.PersonId == clara.Id && !t.IsDone);
        var reloaded = Reload(colony, s => s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(90, BuildingKind.Workbench, Bench, 150, true)],
        });
        clara = reloaded.People.Single(p => p.Name == "Clara");
        Assert.True(reloaded.IsStoryKnown(clara));
        reloaded.RunUntilTime(4, 7);
        Assert.True(reloaded.IsWishGranted(clara));
        Assert.Contains(Guide.WeekTasks(reloaded), t => t.Goal == WeekGoal.Wish && t.PersonId == clara.Id && t.IsDone);
        Assert.Contains(reloaded.MemoriesOf(clara), m => m.Entry.Kind == ChronicleKind.WishGranted && m.IsLasting);
        Assert.Single(reloaded.Chronicle, e => e.Kind == ChronicleKind.WishGranted);
    }

    [Fact]
    public void Food_stock_wish_is_granted_on_the_first_minute_the_target_is_reached()
    {
        // Primeiro deixa Ana contar a história em uma partida normal; reduzir o estoque antes disso
        // pode alterar a simulação e impedir que a condição de história aconteça.
        var colony = OnDay(4);
        var ana = colony.People.Single(p => p.Name == "Ana");
        colony.RunUntil(() => colony.IsStoryKnown(ana), 1200);

        // O estoque cai para 39 e depois chega a 40 entre duas viradas de hora.
        colony = Reload(colony, s => s with { Stock = Stocked(39) });
        ana = colony.People.Single(p => p.Name == "Ana");
        Assert.False(colony.IsWishGranted(ana));
        colony = Reload(colony, s => s with { Stock = Stocked(40) });
        ana = colony.People.Single(p => p.Name == "Ana");
        Assert.False(colony.IsWishGranted(ana));
        colony.RunMinutes(1);

        Assert.True(colony.IsWishGranted(ana));
        Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.WishGranted && e.PersonId == ana.Id);
    }

    [Fact]
    public void Unfinished_goals_stay_on_the_list_and_the_week_ends_with_a_summary()
    {
        var colony = OnDay(5);
        var late = Guide.WeekTasks(colony).Where(t => t.IsLate).Select(t => t.Goal).ToList();
        Assert.Contains(WeekGoal.Storehouse, late);
        Assert.DoesNotContain(WeekGoal.Water, late);
        colony.RunUntilTime(8, 7);
        Assert.Single(colony.Events, e => e.Kind == EventKind.FirstWeekOver);
        Assert.Empty(Guide.WeekTasks(colony));
        Assert.False(colony.IsStoryTime);
    }

    [Fact]
    public void Games_that_began_without_the_first_mission_do_not_change()
    {
        var colony = TestGame.Start();
        colony.RunUntilTime(3, 19);
        Assert.False(colony.IsFirstWeek);
        Assert.Null(colony.PendingDilemma);
        Assert.False(colony.IsStoryTime);
        Assert.Empty(Guide.WeekTasks(colony));
    }

    private static Dictionary<ResourceKind, int> Stocked(int food = 40) => new()
    {
        [ResourceKind.Water] = 40,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = 10,
    };

    /// <summary>Partida já depois da primeira noite, às 7h do dia pedido, com estoque de sobra.</summary>
    private static Colony OnDay(int day, Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var fresh = TestGame.Start();
        return Reload(fresh, s =>
        {
            var ready = s with
            {
                Minute = ((day - 1) * GameTime.MinutesPerDay) + (7 * 60),
                Mission = MissionStage.Over,
                FirstNight = new FirstNight([], [.. fresh.People.Select(p => p.Id)], true, 12, 12),
                Stock = Stocked(),
            };
            return change is null ? ready : change(ready);
        });
    }

    private static Colony Decided(DilemmaChoice choice, out int foodBefore)
    {
        var colony = OnDay(2);
        colony.RunUntil(() => colony.PendingDilemma is not null, 300);
        foodBefore = colony.Stock[ResourceKind.Food];
        Assert.Equal(CommandResult.Ok, colony.Decide(choice));
        return colony;
    }

    private static int WorkUntilBreak(Colony colony)
    {
        // Sem a folga do fim da tarde, que daria fôlego de volta aos dois.
        var rules = colony.Rules with { Evening = colony.Rules.Evening with { FirstDay = 99 } };
        var other = Colony.FromSnapshot(rules, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
        other.Assign(2, Assignment.Wood);
        var minutes = 0;
        other.RunUntil(() => minutes++ >= 0 && other.People[1].IsTakingBreak, 2000);
        return minutes;
    }

    private static Colony Reload(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(change(colony.ToSnapshot()))), TestGame.Scenario);
}
