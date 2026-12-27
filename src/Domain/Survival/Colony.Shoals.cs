using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Para onde vai um cardume, comparado com a véspera.</summary>
public enum ShoalTrend
{
    Steady,
    Falling,
    Rising,
}

/// <summary>Cardumes: o que se pesca sai deles, e a volta depende de quantos peixes sobraram.</summary>
public sealed partial class Colony
{
    /// <summary>Diferença de peixes, para um lado ou para o outro, que já conta como tendência.</summary>
    private const int NotableChange = 2;

    /// <summary>
    /// Se o grupo, por conta própria, tira algo da fonte. Um cardume ralo fica em paz até se recuperar, a não ser que a
    /// comida esteja acabando; o jogador ainda pode mandar o fundador pescar nele. Uma mata em pousio descansa sempre.
    /// </summary>
    private bool WouldGather(ResourceNode node) => IsRevealed(node.Position) && !IsEmpty(node) && CanGatherAutomatically(node) && (node.Kind != NodeKind.Wreck || WreckRecord.IsBreaking) && (!node.IsThin || IsShort(Goal.Food));

    public ShoalTrend TrendOf(ResourceNode node) => (node.Amount - node.AmountBefore) switch
    {
        <= -NotableChange => ShoalTrend.Falling,
        >= NotableChange => ShoalTrend.Rising,
        _ => ShoalTrend.Steady,
    };

    /// <summary>Quanto rende pescar no ponto agora; com pouco peixe, espera-se mais por cada um.</summary>
    public int CatchPercentOf(ResourceNode node)
    {
        var enough = Rules.Nodes[node.Kind].Capacity * Rules.Shoals.FullCatchAbove;
        return node.Kind != NodeKind.FishSpot || node.Amount * 100 >= enough ? 100
            : Rules.Shoals.LeastCatchPercent + ((100 - Rules.Shoals.LeastCatchPercent) * node.Amount * 100 / enough);
    }

    private int MinutesPerUnitAt(ResourceNode node, Person person) =>
        Rules.Nodes[node.Kind].MinutesPerUnit * 100 / CatchPercentOf(node) * 100 / PlaceWorkPercent(person, node);

    /// <summary>
    /// Peixes nascem de peixes: com poucos, nascem poucos; com o lugar cheio, falta espaço e comida. O melhor ritmo fica no
    /// meio, e por isso uma pesca moderada se mantém, e uma pesada demora a ser reposta.
    /// </summary>
    private int ShoalGrowthPercent(ResourceNode node)
    {
        var capacity = Rules.Nodes[node.Kind].Capacity;
        return Math.Max(
            Rules.Shoals.LeastRegrowPercent,
            Rules.Shoals.BestRegrowPercent * 4 * node.Amount * (capacity - node.Amount) / (capacity * capacity));
    }

    private void RegrowShoal(ResourceNode shoal)
    {
        var rule = Rules.Nodes[shoal.Kind];
        if (Time.TotalMinutes % GameTime.MinutesPerDay == 0)
        {
            (shoal.AmountBefore, shoal.AmountAtMidnight) = (shoal.AmountAtMidnight, shoal.Amount);
        }

        if (shoal.Amount >= rule.Capacity)
        {
            shoal.RegrowProgress = 0;
        }
        else if (Time.TotalMinutes % 100 < SeasonRule.FishGrowthPercent
            && (shoal.RegrowProgress += ShoalGrowthPercent(shoal)) >= rule.RegrowMinutes * 100)
        {
            shoal.RegrowProgress = 0;
            shoal.Amount++;
        }

        var share = shoal.Amount * 100;
        if (!shoal.IsThin && share <= rule.Capacity * Rules.Shoals.ThinBelow)
        {
            shoal.IsThin = true;

            // Uma notícia por estação basta; o estado de cada cardume fica no painel dele.
            var recently = Time.TotalMinutes - (Rules.DaysPerSeason * GameTime.MinutesPerDay);
            if (!_events.Exists(e => e.Kind == EventKind.ShoalThinned && e.Minute > recently))
            {
                Report(new GameEvent(EventKind.ShoalThinned, Time.TotalMinutes, Node: shoal.Kind, NodeId: shoal.Id));
            }
        }
        else if (shoal.IsThin && share >= rule.Capacity * Rules.Shoals.RecoveredAt)
        {
            shoal.IsThin = false;
        }
    }

    /// <summary>Um aviso só, do cardume ralo em que alguém ainda pesca; a quantidade são quantos estão assim.</summary>
    private IEnumerable<Alert> ShoalWarnings()
    {
        var thin = _nodes.Where(n => n.IsThin && _people.Exists(p => p.IsAlive && p.Order is { Kind: OrderKind.Gather } order && order.TargetId == n.Id)).ToList();
        return thin.MinBy(n => n.Amount) is { } worst ? [new Alert(AlertKind.ShoalThin, Amount: thin.Count, NodeId: worst.Id)] : [];
    }

    /// <summary>O cardume que rende mais, contando a caminhada; assim, um ponto ralo dá lugar a outro mais cheio.</summary>
    private ResourceNode? BestShoal(Person person, IEnumerable<ResourceNode> shoals) =>
        shoals.OrderBy(n => MinutesAt(person, n, 1)).FirstOrDefault(n => Nearest(person, [n], s => s.Position) is not null);

    private double MinutesAt(Person person, ResourceNode node, int power) =>
        ((double)MinutesPerUnitAt(node, person) / power) + ((double)WalkTo(person, node) * Rules.MinutesPerStraightStep / Rules.CarryCapacity);

    /// <summary>Células até a fonte e dela até o depósito.</summary>
    private int WalkTo(Person person, ResourceNode node) =>
        node.Position.DistanceTo(person.Position) + node.Position.DistanceTo(StorageNear(node.Position));
}
