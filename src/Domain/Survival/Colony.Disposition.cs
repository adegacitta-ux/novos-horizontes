using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A disposição de cada dia. Ninguém acorda igual todo dia: o sono, a comida, o frio, a saúde, a idade e o humor da véspera
/// decidem quanto a pessoa rende e quando ela para.
/// </summary>
public sealed partial class Colony
{
    private const int DispositionRoll = 8100;
    private const int SecondDispositionRoll = 8900;

    /// <summary>Quem acorda com uma disposição própria: quem trabalha, também o fundador, depois que o grupo se conhece.</summary>
    public bool HasDisposition(Person person) => person is { Disposition: not null, IsAlive: true, IsVisitor: false } && CanWork(person);

    public DispositionLevel DispositionLevelOf(Person person) =>
        !HasDisposition(person) ? DispositionLevel.Common
        : person.Disposition!.BreathPercent < Rules.Disposition.LowBelow ? DispositionLevel.Low
        : person.Disposition.BreathPercent >= Rules.Disposition.HighFrom ? DispositionLevel.High
        : DispositionLevel.Common;

    /// <summary>Se largou o serviço mais cedo por ter acordado mal, sem faltar nada ao grupo.</summary>
    public bool HasStoppedEarly(Person person)
    {
        if (IsNight || person.IsFounder || DispositionLevelOf(person) != DispositionLevel.Low)
        {
            return false;
        }

        var early = (100 - person.Disposition!.BreathPercent) * Rules.Disposition.StopMinutesPerPoint;
        return (Time.Hour * 60) + Time.Minute >= (Rules.Evening.StartHour * 60) - early && EveningShortage is null;
    }

    private int WorkDisposition(Person person) => HasDisposition(person) ? person.Disposition!.WorkPercent : 100;

    /// <summary>O esforço de um minuto de trabalho: quem acordou mal cansa mais.</summary>
    private int EffortToday(Person person, int effort) =>
        HasDisposition(person) ? Math.Max(1, ((effort * 100) + (person.Disposition!.BreathPercent / 2)) / person.Disposition.BreathPercent) : effort;

    /// <summary>O fôlego em que a pessoa para: quem acordou mal não vai até o limite.</summary>
    private int RestsBelow(Person person) => Rules.Energy.RestBelow
        + (HasDisposition(person) ? Math.Max(0, 100 - person.Disposition!.BreathPercent) * Rules.Disposition.RestPerPoint : 0);

    private void UpdateDisposition()
    {
        if (!IsMoodKnown)
        {
            return;
        }

        if (IsNight)
        {
            var isDusk = Time.Hour == Rules.NightStartHour && Time.Minute == 0;
            foreach (var person in _people.Where(p => p.IsAlive))
            {
                if (isDusk)
                {
                    person.SleptHundredths = 0;
                }

                if (person.SleptHundredths is not null && IsAsleep(person))
                {
                    person.SleptHundredths += IsHomeDark(person) ? Rules.Consumption.Hearths.DarkSleepPercent : 100;
                }
            }
        }
        else if (Time.Hour == Rules.NightEndHour && Time.Minute == 0)
        {
            foreach (var person in _people.Where(p => p is { IsAlive: true, IsVisitor: false } && CanWork(p)))
            {
                person.Disposition = WakeUp(person);
                person.Strain = 0;
            }
        }
    }

    /// <summary>Quem gela na noite mais fria treme em vez de dormir.</summary>
    private bool IsAsleep(Person person) => person.StepTarget is null && IsSheltered(person)
        && !(IsColdestNight && person.GetNeed(NeedKind.Shelter).Value == 0);

    private Disposition WakeUp(Person person)
    {
        var rule = Rules.Disposition;
        var factors = new List<DispositionFactor>();
        if (person.SleptHundredths / 100 is { } slept)
        {
            var isDark = IsHomeDark(person);
            Add(DispositionCause.SleptWell, !isDark && slept >= rule.SleptWellFrom);
            Add(DispositionCause.DarkHome, isDark);
            if (!isDark && slept < rule.SleptLittleBelow)
            {
                var steps = 1 + ((rule.SleptLittleBelow - slept) / rule.LostSleepStep);
                factors.Add(new DispositionFactor(DispositionCause.SleptLittle, Math.Min(steps, 3) * rule.Weights[DispositionCause.SleptLittle]));
            }
        }

        Add(DispositionCause.WokeHungry, IsNeedActive(NeedKind.Food) && person.GetNeed(NeedKind.Food).Value < rule.HungryBelow);
        Add(DispositionCause.WokeThirsty, IsNeedActive(NeedKind.Water) && person.GetNeed(NeedKind.Water).Value < rule.ThirstyBelow);
        Add(DispositionCause.GoodMeal, person.MealDay > 0 && Time.Day - person.MealDay <= 1);
        Add(DispositionCause.WokeCold, IsNeedActive(NeedKind.Shelter) && person.GetNeed(NeedKind.Shelter).Value < rule.ColdBelow);
        Add(DispositionCause.Unwell, person.Health < rule.UnwellBelow);
        Add(DispositionCause.OldAge, Life.StageOf(AgeOf(person)) == LifeStage.Elder);
        Add(DispositionCause.NearBirth, IsNearBirth(person));
        Add(DispositionCause.GoodMood, HasMood(person) && MoodOf(person) == MoodLevel.Content);
        if (HasMood(person) && MoodOf(person) is var mood and (MoodLevel.Tense or MoodLevel.Stressed))
        {
            factors.Add(new DispositionFactor(DispositionCause.BadMood, rule.Weights[DispositionCause.BadMood] * (mood == MoodLevel.Stressed ? 2 : 1)));
        }

        if (person.Strain >= rule.SoreFrom)
        {
            factors.Add(new DispositionFactor(DispositionCause.Sore, rule.Weights[DispositionCause.Sore] * (person.Strain >= rule.VerySoreFrom ? 2 : 1)));
        }

        // Dois sorteios somados: quase sempre um dia parecido com os outros, e os extremos são raros.
        var own = Roll(Time.Day, DispositionRoll + person.Id, rule.OwnVariation + 1) + Roll(Time.Day, SecondDispositionRoll + person.Id, rule.OwnVariation + 1) - rule.OwnVariation;
        if (Math.Abs(own) >= rule.NoticedFrom)
        {
            factors.Add(new DispositionFactor(own > 0 ? DispositionCause.GoodDay : DispositionCause.BadDay, own));
        }

        return new Disposition(Time.Day, Percent(factors.Where(f => !IsAlreadyInWork(f.Cause))), Percent(factors),
            [.. factors.OrderByDescending(f => Math.Abs(f.Amount))]);

        void Add(DispositionCause cause, bool isTrue)
        {
            if (isTrue)
            {
                factors.Add(new DispositionFactor(cause, rule.Weights[cause]));
            }
        }

        int Percent(IEnumerable<DispositionFactor> causes) => Math.Clamp(100 + causes.Sum(f => f.Amount), rule.MinPercent, rule.MaxPercent);
    }

    /// <summary>A idade, a gravidez e o humor já mudam o rendimento por conta própria: aqui só mudam o fôlego.</summary>
    private static bool IsAlreadyInWork(DispositionCause cause) =>
        cause is DispositionCause.OldAge or DispositionCause.NearBirth or DispositionCause.GoodMood or DispositionCause.BadMood;
}
