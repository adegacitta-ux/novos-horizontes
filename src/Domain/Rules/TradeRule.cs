using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>Como nascem, crescem e acabam os ofícios das casas.</summary>
public sealed record TradeRule
{
    public required int StartDay { get; init; }

    /// <summary>Hora do dia em que as casas decidem.</summary>
    public required int Hour { get; init; }

    /// <summary>Dias entre um ofício novo e o seguinte, para o jogador acompanhar um por vez.</summary>
    public required int DaysBetween { get; init; }

    /// <summary>Horas de falta acumuladas que levam uma casa a se dedicar.</summary>
    public required int NeedFrom { get; init; }

    /// <summary>Quanto da falta acumulada se guarda de um dia para o outro.</summary>
    public required int NeedKeptPercent { get; init; }

    /// <summary>Peso da falta naquilo que o jogador pôs em prioridade alta.</summary>
    public required int HighPriorityPercent { get; init; }

    /// <summary>Minutos já trabalhados no assunto para alguém se arriscar nele.</summary>
    public required int PracticeFrom { get; init; }

    /// <summary>Há lugar para uma pessoa no mesmo ofício a cada tantos moradores.</summary>
    public required int PeoplePerTrade { get; init; }

    /// <summary>Parte dos moradores que pode ter ofício; os outros continuam fazendo de tudo.</summary>
    public required int MaxPeoplePercent { get; init; }

    /// <summary>Vontade de trabalhar no próprio ofício, e no que já tem quem cuide.</summary>
    public required int OwnWorkPercent { get; init; }

    public required int OthersWorkPercent { get; init; }

    /// <summary>Com menos minutos do que isto no dia, o ofício esteve parado; depois de <see cref="IdleDays"/> assim, acaba.</summary>
    public required int IdleBelow { get; init; }

    public required int IdleDays { get; init; }

    /// <summary>Minutos no ofício para mudar de nível.</summary>
    public required int SkilledFrom { get; init; }

    public required int MasterFrom { get; init; }

    public required IReadOnlyDictionary<TradeLevel, int> WorkPercent { get; init; }

    internal void Validate()
    {
        if (StartDay < 1 || DaysBetween < 1 || NeedFrom < 1 || PeoplePerTrade < 1 || IdleDays < 1 || SkilledFrom > MasterFrom
            || !Enum.GetValues<TradeLevel>().All(WorkPercent.ContainsKey))
        {
            throw new InvalidDataException("Regras de ofícios inválidas.");
        }
    }
}
