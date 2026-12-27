namespace NovosHorizontes.Domain.Survival;

/// <summary>O que mais pesa em alguém, ou mais alivia, e desde quando.</summary>
/// <param name="Cause">Nulo quando nada em especial explica o humor.</param>
public sealed record Feeling(MoodLevel Level, MoodCause? Cause, int? PersonId, long Since);

/// <summary>O que não pode ficar escondido atrás do clima geral de uma casa, do mais grave ao menos.</summary>
public enum HouseTrouble
{
    Hunger,
    Thirst,
    Cold,
    Leaving,
    Hurt,
    Grief,
}

/// <summary>Como está uma casa: quem a puxa para baixo, por quê e desde quando.</summary>
/// <param name="Level">Nulo quando não se vê o humor de ninguém da casa: antes de ele entrar na partida, por exemplo.</param>
/// <param name="Person">A pessoa em quem o clima aparece: a que está pior.</param>
/// <param name="Trouble">Uma falta que aparece antes do clima, com quem sofre em <paramref name="Person"/>.</param>
public sealed record HouseClimate(House House, MoodLevel? Level, Person Person, Feeling? Feeling, HouseTrouble? Trouble);
