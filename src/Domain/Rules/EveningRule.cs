namespace NovosHorizontes.Domain.Rules;

/// <summary>O fim da tarde fora do trabalho e a hora em que cada um se recolhe.</summary>
public sealed record EveningRule
{
    /// <summary>Dia da primeira tarde reservada.</summary>
    public required int FirstDay { get; init; }

    /// <summary>Hora em que o grupo larga o trabalho para ficar junto até escurecer.</summary>
    public required int StartHour { get; init; }

    /// <summary>Hora da refeição em comum.</summary>
    public required int SupperHour { get; init; }

    /// <summary>Com água ou comida para menos décimos de dia do que isto, ninguém para mais cedo.</summary>
    public required int ShortTenths { get; init; }

    /// <summary>Minutos junto do fogo depois de escurecer, para quem está sem fôlego nenhum.</summary>
    public required int StayMinutes { get; init; }

    /// <summary>Minutos a mais para quem está com o fôlego cheio.</summary>
    public required int RestedMinutes { get; init; }

    /// <summary>Minutos a mais por amigo ou par que está ali, até <see cref="FriendsThatCount"/> pessoas.</summary>
    public required int FriendMinutes { get; init; }

    public required int FriendsThatCount { get; init; }

    /// <summary>Abaixo deste calor, de 0 a 10000, a pessoa se recolhe assim que escurece.</summary>
    public required int ChilledBelow { get; init; }

    /// <summary>Diferença sorteada a cada noite, em minutos, para ninguém repetir o horário.</summary>
    public required int SpreadMinutes { get; init; }

    /// <summary>Quanto dura cada gesto, em minutos: parar diante de um toco, olhar uma barraca e guardar as ferramentas.</summary>
    public required IReadOnlyDictionary<GestureKind, int> GestureMinutes { get; init; }

    /// <summary>Quantas barracas quem cuida do sono dos outros olha antes de dormir.</summary>
    public required int TentsToCheck { get; init; }

    public void Validate()
    {
        if (FirstDay < 1 || StartHour is < 12 or > 23 || SupperHour < StartHour || ShortTenths < 0 || StayMinutes < 0 || RestedMinutes < 0
            || FriendMinutes < 0 || FriendsThatCount < 0 || SpreadMinutes < 1 || TentsToCheck < 0
            || Enum.GetValues<GestureKind>().Any(k => GestureMinutes.GetValueOrDefault(k) < 1))
        {
            throw new ArgumentException("Regras do fim da tarde fora dos limites.");
        }
    }
}

/// <summary>O que alguém faz sem perceber, por causa do que viveu.</summary>
public enum GestureKind
{
    /// <summary>Para diante de um toco.</summary>
    Stumps,

    /// <summary>Passa pelas barracas dos outros antes de dormir.</summary>
    Tents,

    /// <summary>Guarda as ferramentas de todos no fim do dia.</summary>
    Tools,

    /// <summary>Para diante de algo que acabou de achar. Não é um hábito: acontece com qualquer um.</summary>
    Found,

    /// <summary>Cumprimenta quem acabou de descer do barco. Também não é um hábito.</summary>
    Greet,

    /// <summary>Para depois de um susto ou de um ferimento no trabalho. Também não é um hábito.</summary>
    Scare,
}
