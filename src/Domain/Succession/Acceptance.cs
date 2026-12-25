using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Succession;

/// <summary>O que pesa na opinião de um morador sobre quem assumiu.</summary>
public enum AcceptanceCause
{
    LikesHeir,
    DislikesHeir,

    /// <summary>Gostava de quem liderava, e estende isso à família.</summary>
    LikedLeader,
    DislikedLeader,

    /// <summary>Quem assumiu é bom em alguma coisa.</summary>
    Capable,
    Inexperienced,

    /// <summary>O herdeiro foi anunciado antes, e o grupo teve tempo de se acostumar.</summary>
    Prepared,

    /// <summary>Quem liderava morreu antes da velhice.</summary>
    SuddenLoss,
    NotFamily,

    /// <summary>A própria pessoa podia ter sido escolhida e não foi.</summary>
    PassedOver,
}

public enum AcceptanceLevel
{
    Supports,
    Accepts,
    Doubts,
}

public sealed record AcceptanceFactor(AcceptanceCause Cause, int Amount);

/// <summary>A troca de liderança, igual para todos os moradores.</summary>
/// <param name="HeirBestSkill">Melhor aptidão de quem assume, somada à prática.</param>
public sealed record LeadershipChange(
    SuccessionKind Kind, int HeirAge, int HeirBestSkill, bool WasPrepared, bool WasSudden);

/// <summary>Um morador diante da troca, com o que sente pelos dois líderes.</summary>
public sealed record Witness(int AffinityToHeir, int AffinityToLeader, bool WasPassedOver = false);

/// <summary>Como cada morador recebe quem assume, com os motivos que a interface mostra.</summary>
public static class Acceptance
{
    private static bool IsFamily(SuccessionKind kind) => kind is SuccessionKind.ChildSucceeds or SuccessionKind.RelativeSucceeds or SuccessionKind.HeirComesOfAge;

    /// <summary>As causas, da que mais aproxima à que mais afasta.</summary>
    public static IReadOnlyList<AcceptanceFactor> FactorsOf(AcceptanceRule rule, LeadershipChange change, Witness witness)
    {
        var isFamily = IsFamily(change.Kind);
        var factors = new List<AcceptanceFactor>();
        AddIf(AcceptanceCause.LikesHeir, witness.AffinityToHeir >= rule.NoticesAffinity);
        AddIf(AcceptanceCause.DislikesHeir, witness.AffinityToHeir <= -rule.NoticesAffinity);
        AddIf(AcceptanceCause.LikedLeader, isFamily && witness.AffinityToLeader >= rule.NoticesAffinity);
        AddIf(AcceptanceCause.DislikedLeader, isFamily && witness.AffinityToLeader <= -rule.NoticesAffinity);
        AddIf(AcceptanceCause.Capable, change.HeirBestSkill >= rule.CapableFrom);
        AddIf(AcceptanceCause.Inexperienced, change.HeirAge < rule.InexperiencedBelow);
        AddIf(AcceptanceCause.Prepared, change.WasPrepared);
        AddIf(AcceptanceCause.SuddenLoss, change.WasSudden);
        AddIf(AcceptanceCause.NotFamily, !isFamily);
        AddIf(AcceptanceCause.PassedOver, witness.WasPassedOver);
        return [.. factors.OrderByDescending(f => f.Amount)];

        void AddIf(AcceptanceCause cause, bool isTrue)
        {
            if (isTrue && rule.Weights[cause] != 0)
            {
                factors.Add(new AcceptanceFactor(cause, rule.Weights[cause]));
            }
        }
    }

    public static AcceptanceLevel LevelOf(AcceptanceRule rule, IEnumerable<AcceptanceFactor> factors)
    {
        var total = factors.Sum(f => f.Amount);
        return total >= rule.SupportFrom ? AcceptanceLevel.Supports
            : total <= rule.DoubtBelow ? AcceptanceLevel.Doubts
            : AcceptanceLevel.Accepts;
    }

    /// <summary>
    /// Confiança inicial de um morador em quem assume, de 0 a 100. A família leva parte do nome que o líder anterior
    /// deixou, bom ou ruim; quem vem de fora começa do zero, e abaixo da família.
    /// </summary>
    public static int StartingTrust(AcceptanceRule rule, SuccessionKind kind, AcceptanceLevel level, int trustInFormerLeader)
    {
        var inherited = IsFamily(kind)
            ? (trustInFormerLeader - rule.BaseTrust) * rule.FamilyTrustPercent / 100
            : -rule.OutsiderTrustLoss;
        return Math.Clamp(rule.BaseTrust + inherited + rule.Trust[level], 0, 100);
    }
}
