namespace NovosHorizontes.Domain.Rules;

/// <summary>O que passa de uma geração para a outra: a promessa, a história do barco e o nome da família.</summary>
public sealed record HeritageRule
{
    /// <summary>Confiança de quando o herdeiro mantém a promessa, e a mais para quem ela toca de perto.</summary>
    public required int KeptTrust { get; init; }

    public required int KeptTrustOfTouched { get; init; }

    /// <summary>O que perdem as pessoas tocadas quando a palavra encolhe. Para as outras, nada muda.</summary>
    public required int AdaptedTrustOfTouched { get; init; }

    public required int AbandonedTrust { get; init; }

    public required int AbandonedTrustOfTouched { get; init; }

    /// <summary>Quanto sobra da perda de quem age como pensa, e do ganho de quem age contra o que pensa.</summary>
    public required int SincerePercent { get; init; }

    /// <summary>Com menos dias de comida do que isto, a porta adaptada pode se fechar sem quebrar a palavra.</summary>
    public required int DoorFoodDays { get; init; }

    /// <summary>De cada cem árvores de pé no dia em que a promessa foi adaptada, quantas precisam ficar.</summary>
    public required int TreesKeptPercent { get; init; }

    /// <summary>Idade em que a primeira criança pergunta de onde a família veio.</summary>
    public required int AsksFrom { get; init; }

    /// <summary>Idade em que alguém desconfia da versão bonita e vai olhar os objetos.</summary>
    public required int UncoversFrom { get; init; }

    /// <summary>Dias sem voltar ao assunto depois de um "ainda não".</summary>
    public required int DaysAfterNo { get; init; }

    public required int TruthTrust { get; init; }

    /// <summary>Confiança de quem carregava a verdade e não precisa mais escondê-la.</summary>
    public required int TruthTrustOfWitness { get; init; }

    public required int PrettyTrust { get; init; }

    /// <summary>Confiança dos pais, que queriam poupar as crianças.</summary>
    public required int PrettyTrustOfParents { get; init; }

    public required int UncoveredTrust { get; init; }

    public required int UncoveredTrustOfDeceived { get; init; }

    /// <summary>Quantos fatos fazem uma família ser conhecida por um valor.</summary>
    public required int KnownFor { get; init; }

    public void Validate()
    {
        int[] trusts =
        [
            KeptTrust, KeptTrustOfTouched, AdaptedTrustOfTouched, AbandonedTrust, AbandonedTrustOfTouched, TruthTrust, TruthTrustOfWitness,
            PrettyTrust, PrettyTrustOfParents, UncoveredTrust, UncoveredTrustOfDeceived,
        ];
        if (trusts.Any(t => t < 0) || SincerePercent is < 0 or > 100 || TreesKeptPercent is < 1 or > 100 || DoorFoodDays < 0
            || AsksFrom < 1 || UncoversFrom <= AsksFrom || DaysAfterNo < 1 || KnownFor < 1)
        {
            throw new ArgumentException("Regras da herança fora dos limites.");
        }
    }
}
