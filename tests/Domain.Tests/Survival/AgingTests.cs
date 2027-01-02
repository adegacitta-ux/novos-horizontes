using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Um ano de idade por estação, e a mesma idade de antes para quem abre uma partida antiga.</summary>
public class AgingTests
{
    private const int Today = 40;
    private const int OldYear = 12;

    private static int Year => TestGame.Rules.Succession.DaysPerYearOfLife;

    private static int Seed => At(Today).ToSnapshot().Seed;

    [Fact]
    public void A_year_of_life_is_a_season_of_the_calendar()
    {
        Assert.Equal(3, Year);
        Assert.Equal(TestGame.Rules.DaysPerSeason, Year);

        var colony = At(Today);
        var before = Ages(colony);
        Pass(colony, Year);
        Assert.Equal(before.Select(a => a + 1), Ages(colony));
    }

    [Fact]
    public void Each_one_has_a_birthday_of_their_own()
    {
        var colony = At(Today, s => s with { People = [.. s.People.Select((p, i) => p with { BirthDay = Today - (30 * Year) - (i * 2) })] });
        var birthdays = colony.People.ToDictionary(p => p.Id, _ => new List<int>());
        for (var i = 0; i < 3 * Year; i++)
        {
            var before = Ages(colony);
            Pass(colony, 1);
            foreach (var (person, age) in colony.People.Zip(before).Where(p => colony.AgeOf(p.First) != p.Second))
            {
                Assert.Equal(age + 1, colony.AgeOf(person));
                birthdays[person.Id].Add(colony.Time.Day);
            }
        }

        Assert.All(birthdays.Values, days => Assert.Equal([days[0], days[0] + Year, days[0] + (2 * Year)], days));
        // Em uma estação de três dias, quatro pessoas repartem os três.
        Assert.Equal(Year, birthdays.Values.Select(d => d[0]).Distinct().Count());
    }

    [Fact]
    public void Someone_born_here_crosses_every_stage_on_the_right_day()
    {
        var life = new LifeCourse(TestGame.Rules.Succession, seed: 5);
        const int Born = 37;
        Assert.Equal(LifeStage.Child, life.StageOf(life.AgeOn(Born + (12 * Year) - 1, Born)));
        Assert.Equal(LifeStage.Youth, life.StageOf(life.AgeOn(Born + (12 * Year), Born)));
        Assert.Equal(LifeStage.Youth, life.StageOf(life.AgeOn(Born + (18 * Year) - 1, Born)));
        Assert.Equal(LifeStage.Adult, life.StageOf(life.AgeOn(Born + (18 * Year), Born)));
        Assert.Equal(LifeStage.Elder, life.StageOf(life.AgeOn(Born + (60 * Year), Born)));
        Assert.InRange(life.NaturalDeathDay(9, Born), Born + (62 * Year), Born + (74 * Year));
    }

    /// <summary>Pausar é não avançar, e acelerar é avançar mais minutos de uma vez: a idade só depende dos minutos.</summary>
    [Fact]
    public void Pausing_speeding_up_and_reloading_do_not_change_anyones_age()
    {
        var (steady, broken) = (At(Today), At(Today));
        Pass(steady, 2 * Year);
        for (var day = 0; day < 2 * Year; day++)
        {
            Pass(broken, 1);
            var ages = Ages(broken);
            broken = Open(SaveFile.Serialize(broken.ToSnapshot()));
            Assert.Equal(ages, Ages(broken));
        }

        Assert.Equal(steady.Time.Day, broken.Time.Day);
        Assert.Equal(Ages(steady), Ages(broken));
    }

    [Fact]
    public void An_old_save_opens_with_the_same_ages_stages_and_birth_dates()
    {
        // De colo, criança, jovem na véspera de crescer, adulto e idoso, cada um em outro ponto do ano.
        int[] born = [Today - (33 * OldYear) - 1, Today - 2, Today - (18 * OldYear) + 1, Today - (60 * OldYear)];
        var old = OldSave(s => s with
        {
            People = [.. s.People.Select((p, i) => p with { BirthDay = born[i], ParentIds = i == 1 ? [1] : [] })],
            Visitors = [s.People[1] with { Id = 20, Name = "Rui", BirthDay = -100, IsVisitor = true, ParentIds = [] }],
            Departed =
            [
                s.People[1] with { Id = 21, Name = "Lia", BirthDay = -61, DepartedAt = 20 * GameTime.MinutesPerDay, ParentIds = [] },
                s.People[1] with { Id = 22, Name = "Noé", BirthDay = -170, DiedAt = 19 * GameTime.MinutesPerDay, ParentIds = [] },
            ],
        });
        var colony = Open(old);

        Assert.Equal([33, 0, 17, 60], Ages(colony));
        Assert.Equal([LifeStage.Adult, LifeStage.Child, LifeStage.Youth, LifeStage.Elder], colony.People.Select(colony.StageOf));
        Assert.Equal(born, colony.People.Select(p => p.BirthDay));
        Assert.Equal((Today + 100) / OldYear, colony.AgeOf(colony.Visitors.Single(v => v.Id == 20)));
        Assert.Equal((Today + 61) / OldYear, colony.AgeOf(colony.FindPerson(21)!));
        Assert.Equal((20 + 170) / OldYear, colony.AgeOf(colony.FindPerson(22)!));

        // A parte do ano já vivida também vale: onze dias de doze viram dois de três, e o aniversário chega amanhã.
        Pass(colony, 1);
        Assert.Equal([33, 0, 18, 60], Ages(colony));
        Pass(colony, 2);
        Assert.Equal([34, 1, 18, 61], Ages(colony));
    }

    [Fact]
    public void A_save_from_before_the_first_change_already_counted_seasons()
    {
        var old = OldSave(s => s with { People = [.. s.People.Select(p => p with { BirthDay = Today - (20 * Year) - 1 })] }, version: 2);
        Assert.All(Ages(Open(old)), age => Assert.Equal(20, age));
    }

    [Fact]
    public void Opening_an_old_save_again_does_not_convert_it_twice()
    {
        var colony = Open(OldSave(s => s));
        var ages = Ages(colony);
        Assert.Equal(Ages(At(Today)), ages);
        for (var i = 0; i < 3; i++)
        {
            colony = Open(SaveFile.Serialize(colony.ToSnapshot()));
            Assert.Equal(ages, Ages(colony));
        }
    }

    /// <summary>Para toda idade e todo dia do ano antigo: mesma idade, morte na mesma idade e nunca ao abrir.</summary>
    [Fact]
    public void Nobody_changes_age_skips_a_year_or_dies_on_opening_whatever_the_birth_date()
    {
        var before = new LifeCourse(TestGame.Rules.Succession with { DaysPerYearOfLife = OldYear }, Seed);
        for (var lived = 0; lived < 74 * OldYear; lived++)
        {
            var birth = Today - lived;
            var game = SaveFile.Parse(OldSave(s => s with { People = [.. s.People.Select(p => p with { BirthDay = birth })] }));
            var after = new LifeCourse(TestGame.Rules.Succession, Seed);
            foreach (var person in game.People)
            {
                var from = person.AgeFromDay!.Value;
                Assert.Equal(before.AgeOn(Today, birth), after.AgeOn(Today, from));
                Assert.InRange(after.AgeOn(Today + Year, from) - after.AgeOn(Today, from), 1, 1);
                var (oldLeft, newLeft) = (before.NaturalDeathDay(person.Id, birth) - Today, after.NaturalDeathDay(person.Id, from) - Today);
                Assert.Equal(oldLeft > 0, newLeft > 0);
                Assert.Equal(before.AgeOn(Today + oldLeft, birth), after.AgeOn(Today + newLeft, from));
            }
        }
    }

    [Fact]
    public void An_elder_from_an_old_save_is_announced_and_dies_once()
    {
        var before = new LifeCourse(TestGame.Rules.Succession with { DaysPerYearOfLife = OldYear }, Seed);
        const int Elder = 2;
        var colony = Open(OldSave(s => s with
        {
            People = [.. s.People.Select(p => p.Id == Elder ? p with { BirthDay = Today + OldYear - before.NaturalDeathDay(Elder, 0) } : p)],
        }));
        var age = colony.AgeOf(colony.FindPerson(Elder)!);

        Assert.Equal(Year, colony.DaysLeftOf(colony.FindPerson(Elder)!));
        var notices = new HashSet<GameEvent>();
        for (var day = 0; day < Year - 1; day++)
        {
            Pass(colony, 1);
            notices.UnionWith(colony.Events.Where(e => e.Kind == EventKind.FarewellNear && e.PersonId == Elder));
        }

        Assert.True(colony.FindPerson(Elder)!.IsAlive);
        Assert.Single(notices);
        Pass(colony, 1);
        Assert.False(colony.FindPerson(Elder)!.IsAlive);
        Assert.InRange(colony.AgeOf(colony.FindPerson(Elder)!) - age, 0, 1);
    }

    private static Colony At(int day, Func<ColonySnapshot, ColonySnapshot>? change = null) => CommunityTests.Start(day, change ?? (s => s));

    /// <summary>O mesmo arquivo que a versão anterior gravaria: sem a contagem separada e com o número antigo.</summary>
    private static string OldSave(Func<ColonySnapshot, ColonySnapshot> change, int version = 22)
    {
        var colony = At(Today);
        var today = colony.ToSnapshot();
        var snapshot = change(today with
        {
            People = [.. today.People.Zip(Ages(colony), (p, age) => p with { BirthDay = Today - (age * OldYear) })],
        });
        Assert.All(snapshot.People, p => Assert.Null(p.AgeFromDay));
        return SaveFile.Serialize(snapshot).Replace($"\"version\":{SaveFile.CurrentVersion}", $"\"version\":{version}");
    }

    private static Colony Open(string save) => Colony.FromSnapshot(At(Today).Rules, TestGame.Map, SaveFile.Parse(save), TestGame.Scenario);

    private static List<int> Ages(Colony colony) => [.. colony.People.Select(colony.AgeOf)];

    private static void Pass(Colony colony, int days)
    {
        for (var i = 0; i < days * GameTime.MinutesPerDay; i++)
        {
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(Colony.ChoicesOf(dilemma)[0]);
            }

            colony.Tick();
        }
    }
}
