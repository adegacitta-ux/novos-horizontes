using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Succession;

/// <summary>Parentesco com quem lidera hoje.</summary>
public enum Kinship
{
    Child,

    /// <summary>Outro descendente do fundador, como um irmão ou um sobrinho.</summary>
    Relative,
    Unrelated,
}

public enum SuccessionKind
{
    /// <summary>O jogador escolhe entre os filhos adultos.</summary>
    ChildSucceeds,

    /// <summary>Só há filhos menores: um adulto cuida da cidade até o mais velho crescer.</summary>
    Regency,

    /// <summary>Sem filhos, o jogador escolhe entre os outros parentes adultos.</summary>
    RelativeSucceeds,

    /// <summary>Sem família, assume quem o grupo mais respeita.</summary>
    GroupMemberSucceeds,

    /// <summary>O herdeiro de uma regência cresceu: o jogador escolhe entre ele e o regente.</summary>
    HeirComesOfAge,

    /// <summary>Não sobrou quem possa liderar: a partida termina.</summary>
    Nobody,
}

/// <summary>Um morador vivo, visto como sucessor. <paramref name="Respect"/> soma a afinidade dos outros por ele.</summary>
public sealed record Successor(int PersonId, int Age, Kinship Kinship, int Respect);

/// <summary>Quem pode assumir quando quem lidera morre.</summary>
/// <param name="Candidates">Do mais indicado ao menos indicado; o primeiro é a sugestão.</param>
/// <param name="FutureHeirId">Na regência, o filho que assume ao virar adulto.</param>
public sealed record SuccessionPlan(SuccessionKind Kind, IReadOnlyList<Successor> Candidates, int? FutureHeirId = null)
{
    /// <summary>Se a escolha é do jogador; sem família, quem escolhe é o grupo.</summary>
    public bool IsPlayersChoice =>
        Kind is SuccessionKind.ChildSucceeds or SuccessionKind.RelativeSucceeds or SuccessionKind.HeirComesOfAge && Candidates.Count > 1;

    /// <summary>Monta o plano com os moradores vivos, sem contar quem lidera hoje.</summary>
    /// <param name="namedHeirId">O herdeiro que o jogador já anunciou, se houver.</param>
    public static SuccessionPlan For(SuccessionRule rule, IReadOnlyCollection<Successor> residents, int? namedHeirId = null)
    {
        var adults = residents.Where(r => r.Age >= rule.AdultFrom).ToList();
        if (Among(adults, Kinship.Child) is { Count: > 0 } children)
        {
            return new(SuccessionKind.ChildSucceeds, children);
        }

        var relatives = Among(adults, Kinship.Relative);
        var unrelated = Among(adults, Kinship.Unrelated);
        var futureHeir = residents.Where(r => r.Kinship == Kinship.Child)
            .OrderByDescending(r => r.PersonId == namedHeirId).ThenByDescending(r => r.Age).ThenBy(r => r.PersonId)
            .FirstOrDefault();
        if (futureHeir is not null && adults.Count > 0)
        {
            return new(SuccessionKind.Regency, [.. (relatives.Count > 0 ? relatives : unrelated).Take(1)], futureHeir.PersonId);
        }

        if (relatives.Count > 0)
        {
            return new(SuccessionKind.RelativeSucceeds, relatives);
        }

        if (unrelated.Count > 0)
        {
            // O grupo só entrega a cidade a um idoso quando não há outro adulto.
            return new(SuccessionKind.GroupMemberSucceeds, [unrelated.Find(r => r.Age < rule.ElderFrom) ?? unrelated[0]]);
        }

        // Só restaram menores: o jovem mais velho faz o que pode.
        var oldest = residents.Where(r => r.Age >= rule.YouthFrom)
            .OrderByDescending(r => r.Age).ThenBy(r => r.PersonId).Take(1).ToList();
        return oldest switch
        {
            [] => new(SuccessionKind.Nobody, []),
            [{ Kinship: Kinship.Child }] => new(SuccessionKind.ChildSucceeds, oldest),
            [{ Kinship: Kinship.Relative }] => new(SuccessionKind.RelativeSucceeds, oldest),
            _ => new(SuccessionKind.GroupMemberSucceeds, oldest),
        };

        List<Successor> Among(IEnumerable<Successor> people, Kinship kinship) =>
        [
            .. people.Where(p => p.Kinship == kinship)
                .OrderByDescending(p => p.PersonId == namedHeirId).ThenByDescending(p => p.Respect)
                .ThenByDescending(p => p.Age).ThenBy(p => p.PersonId),
        ];
    }
}
