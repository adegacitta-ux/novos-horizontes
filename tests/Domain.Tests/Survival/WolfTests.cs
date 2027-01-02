using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>De onde os lobos vêm, os sinais que deixam antes e como a matilha anda.</summary>
public class WolfTests
{
    private static readonly int FirstDay = TestGame.Rules.Wolves.FirstDay;

    /// <summary>Sem frio, para o grupo parado atravessar as semanas do teste.</summary>
    private static readonly GameRules Mild = TestGame.Rules with
    {
        Needs = TestGame.Rules.Needs.ToDictionary(n => n.Key, n => n.Key == NeedKind.Shelter ? n.Value with { StartDay = 90 } : n.Value),
    };

    [Fact]
    public void Campfire_consumes_wood_before_wolves_are_announced()
    {
        var colony = StartWithFire();
        var wood = colony.Stock[ResourceKind.Wood];

        // O tick que chega ao anoitecer já alimenta a fogueira com a primeira lenha.
        GoTo(colony, 1, TestGame.Rules.NightStartHour);

        Assert.Equal(wood - 1, colony.Stock[ResourceKind.Wood]);
        Assert.True(colony.FireFuel > 0);
        Assert.True(colony.IsFireLit);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.WolvesAnnounced);
    }

    [Fact]
    public void Tracks_appear_the_day_before_the_first_visit()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay - 1, 11);
        Assert.Null(colony.WolfTracks);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.WolfTracksFound);

        GoTo(colony, FirstDay - 1, 12);
        colony.Tick();
        Assert.Equal(TrackAge.Old, colony.WolfTracks);
        var found = Assert.Single(colony.Events, e => e.Kind == EventKind.WolfTracksFound);
        Assert.Equal("Ana", colony.FindPerson(found.PersonId!.Value)!.Name);
        Assert.Equal(0, colony.CountOf(AnimalKind.Wolf));
    }

    [Fact]
    public void Fresh_tracks_always_mean_wolves_that_night()
    {
        var colony = StartWithFire();
        var (visits, quiet) = (0, 0);
        for (var day = FirstDay; day < FirstDay + 24; day++)
        {
            GoTo(colony, day, 10);
            var isFresh = colony.WolfTracks == TrackAge.Fresh;
            GoTo(colony, day, 21);
            Assert.Equal(isFresh, colony.Events.Any(e => e.Kind == EventKind.WolvesCame && new GameTime(e.Minute).Day == day));
            _ = isFresh ? visits++ : quiet++;
            GoTo(colony, day + 1, 10);
            Assert.True(!isFresh || colony.WolfTracks is not null);
        }

        Assert.True(visits > 3 && quiet > 3);
    }

    [Fact]
    public void The_pack_walks_in_from_afar_and_walks_back()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay, 19);
        colony.RunUntil(() => colony.CountOf(AnimalKind.Wolf) > 0, 200);
        var den = colony.WolfTrail[0];
        Assert.All(Pack(colony), w => Assert.True(w.Position.DistanceTo(den) <= 1 && w.Home == den));
        Assert.True(colony.WolfTrail.Count >= 8, "A toca fica longe do acampamento.");
        Assert.Contains(Neighbors(den), p => colony.Map.GetTerrain(p) is TerrainType.Rock or TerrainType.Forest);

        var last = Pack(colony).ToDictionary(w => w.Id, w => w.Position);
        var reached = false;
        while (colony.CountOf(AnimalKind.Wolf) > 0)
        {
            colony.Tick();
            var pack = Pack(colony).ToList();
            foreach (var gone in last.Keys.Except(pack.Select(w => w.Id)).ToList())
            {
                Assert.True(last[gone].DistanceTo(den) <= 1, "Só somem ao entrar na toca.");
                last.Remove(gone);
            }

            foreach (var wolf in pack)
            {
                Assert.True(wolf.Position.DistanceTo(last[wolf.Id]) <= 1, "Ninguém salta de um lugar para outro.");
                Assert.True(!colony.IsFireLit || !colony.IsNight || wolf.Position.DistanceTo(colony.Camp) > colony.Rules.Wolves.FireRadius);
                Assert.Null(colony.BuildingAt(wolf.Position));
                last[wolf.Id] = wolf.Position;
            }

            if (pack.Count == 2 && pack.All(w => !w.IsLeaving))
            {
                Assert.InRange(pack[0].Position.DistanceTo(pack[1].Position), 1, 4);
                reached |= pack[0].Position.DistanceTo(colony.Camp) <= colony.Rules.Wolves.FireRadius + 1;
                Assert.False(reached && colony.Time is { Hour: 20, Minute: < 20 }, "A chegada leva tempo.");
            }

            Assert.True(colony.Time.Day < FirstDay + 1 || colony.Time.Hour < 12);
        }

        Assert.True(reached);
    }

    [Fact]
    public void At_dawn_the_whole_pack_stops_hunting_and_returns_to_its_den()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay, 19);
        colony.RunUntil(() => colony.CountOf(AnimalKind.Wolf) > 0, 200);
        GoTo(colony, FirstDay + 1, colony.Rules.NightEndHour);
        colony.Tick();

        Assert.NotEmpty(Pack(colony));
        Assert.All(Pack(colony), wolf => Assert.True(wolf.IsLeaving));
        Assert.All(Pack(colony), wolf => Assert.False(wolf.IsStalking));

        var dawn = colony.Time.TotalMinutes;
        GoTo(colony, FirstDay + 1, colony.Rules.NightStartHour);
        Assert.DoesNotContain(colony.Events, e =>
            e.Kind == EventKind.WolfBite && e.Minute >= dawn);
        Assert.All(Pack(colony), wolf => Assert.True(wolf.IsLeaving));
    }

    [Fact]
    public void They_use_the_same_path_every_night_and_it_depends_on_the_camp()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay, 10);
        var trail = colony.WolfTrail;
        GoTo(colony, FirstDay + 9, 10);
        Assert.Equal(trail, colony.WolfTrail);

        var north = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario with { Camp = new(14, 9) });
        Assert.True(north.WolfTrail[0].Y > colony.Camp.Y, "Com o acampamento no norte, eles vêm do sul.");
    }

    [Fact]
    public void The_way_in_survives_saving()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay, 20);
        colony.RunMinutes(17);
        Assert.Contains(Pack(colony), w => w.IsStalking);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void Following_the_tracks_leads_to_the_den_and_teaches_when_they_come()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay - 1, 10);
        Assert.Null(colony.WolfTrailPlace);
        Assert.Equal(CommandResult.NotAvailableYet, colony.FollowTracksWithFounder());

        var (walks, right, dens, warnings) = (0, 0, 0, 0);
        for (var day = FirstDay; day < FirstDay + 24; day++)
        {
            GoTo(colony, day, 9);
            warnings += colony.Events.Count(e => e.Kind == EventKind.WolvesForeseen && new GameTime(e.Minute).Day == day);
            var trail = colony.WolfTrailPlace!;
            if (colony.GradeOf(colony.Founder, trail) != PlaceGrade.Known)
            {
                Assert.Null(colony.DoWolvesComeTomorrow);
                if (colony.WolfTracks is not null)
                {
                    walks++;
                    Assert.Equal(CommandResult.Ok, colony.FollowTracksWithFounder());
                    colony.RunUntil(() => colony.Founder.Order is null, 600);
                    Assert.Equal(colony.WolfTrail[0], colony.Founder.Position);
                    Assert.True(colony.IsWolfDenFound);
                    dens += colony.Events.Count(e => e.Kind == EventKind.WolfDenFound && new GameTime(e.Minute).Day == day);
                    Assert.NotEqual(PlaceGrade.Never, colony.GradeOf(colony.Founder, trail));
                }

                continue;
            }

            // Quem conhece bem a trilha diz na véspera, e acerta.
            var foreseen = colony.DoWolvesComeTomorrow;
            GoTo(colony, day + 1, 7);
            Assert.Equal(foreseen, colony.WolfTracks == TrackAge.Fresh);
            right++;
        }

        Assert.InRange(walks, 2, 6);
        Assert.True(right > 5);
        Assert.Equal(1, dens);
        Assert.InRange(warnings, 1, 4);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.PlaceKnown && e.Place == colony.WolfTrailPlace!.Position);

        var json = SaveFile.Serialize(colony.ToSnapshot());
        Assert.Equal(json, SaveFile.Serialize(Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario).ToSnapshot()));
    }

    [Fact]
    public void Nobody_reads_tracks_at_night()
    {
        var colony = StartWithFire();
        GoTo(colony, FirstDay, 21);
        Assert.NotNull(colony.WolfTracks);
        Assert.Equal(CommandResult.NotAvailableYet, colony.FollowTracksWithFounder());
    }

    private static IEnumerable<Animal> Pack(Colony colony) => colony.Animals.Where(a => a.Kind == AnimalKind.Wolf);

    private static IEnumerable<GridPosition> Neighbors(GridPosition cell) =>
        from x in Enumerable.Range(-1, 3) from y in Enumerable.Range(-1, 3) select new GridPosition(cell.X + x, cell.Y + y);

    /// <summary>Avança até a hora pedida; se o grupo precisar de uma decisão no caminho, qualquer uma serve.</summary>
    private static void GoTo(Colony colony, int day, int hour)
    {
        for (var i = 0; colony.Time.Day != day || colony.Time.Hour != hour; i++)
        {
            Assert.True(i < 30 * GameTime.MinutesPerDay, $"Parou no dia {colony.Time.Day}.");
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(Colony.ChoicesOf(dilemma)[0]);
            }

            colony.Tick();
        }
    }

    private static Colony StartWithFire() => Colony.Start(Mild, TestGame.Map, TestGame.Scenario with
    {
        Stock = new Dictionary<ResourceKind, int>
        {
            [ResourceKind.Water] = 3000,
            [ResourceKind.Food] = 3000,
            [ResourceKind.Wood] = 900,
        },
    });
}
