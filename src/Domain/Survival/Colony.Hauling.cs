namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O material das obras vai nas mãos, do estoque até o lugar: o que já foi pago espera na pilha até alguém buscar.
/// O chão se prepara antes; daí em diante a obra só sobe até onde o material entregue permite.
/// </summary>
public sealed partial class Colony
{
    private int LoadFor(Building site)
    {
        var rule = Rules.Buildings[site.Kind];
        return Math.Clamp((int)Math.Ceiling((double)(rule.WoodCost + rule.StoneCost) / Rules.Hauling.Trips), 1, Rules.CarryCapacity);
    }

    private static int ToCarry(Building site) => site.WoodToCarry + site.StoneToCarry;

    /// <summary>Material que ainda não chegou à obra: na pilha ou nas mãos de alguém.</summary>
    public int MissingAt(Building site) =>
        ToCarry(site) + _people.Sum(p => p.Cargo is { Use: CargoUse.ForSite } cargo && cargo.SiteId == site.Id ? cargo.Amount : 0);

    /// <summary>Até onde a obra pode ir com o que já está nela.</summary>
    public int WorkAllowedAt(Building site)
    {
        var rule = Rules.Buildings[site.Kind];
        var total = rule.WoodCost + rule.StoneCost;
        var ground = GroundWorkOf(site);
        return total == 0 ? rule.WorkMinutes
            : ground + (int)((long)(rule.WorkMinutes - ground) * Math.Max(0, total - MissingAt(site)) / total);
    }

    /// <summary>Trabalho de preparar o chão, no começo de cada obra.</summary>
    public int GroundWorkOf(Building site) => Rules.Buildings[site.Kind].WorkMinutes * Rules.Hauling.GroundPercent / 100;

    /// <summary>
    /// Cuida do material antes do trabalho: entrega o que traz e busca o que falta. Nulo quando a pessoa pode trabalhar;
    /// senão, se a ordem continua.
    /// </summary>
    private bool? Haul(Person person, Building site)
    {
        if (person.Cargo is { Use: CargoUse.ForSite } own)
        {
            return own.SiteId == site.Id ? Deliver(person, site) != Travel.Blocked : Deposit(person) != Travel.Blocked;
        }

        if (ToCarry(site) == 0)
        {
            return null;
        }

        // Um prepara o chão enquanto os outros carregam.
        if (site.WorkDone < GroundWorkOf(site)
            && !_people.Exists(p => p != person && p.Order is { Kind: OrderKind.Build } order && order.TargetId == site.Id
                && p.Cargo is null && p.StepTarget is null && !p.IsTakingBreak && p.Position.DistanceTo(WorkPlaceOf(site)) <= 1))
        {
            return null;
        }

        if (person.Cargo is not null)
        {
            var delivery = Deposit(person);
            if (delivery == Travel.Arrived && person.Cargo is { Use: CargoUse.Group } full && _stock[full.Resource] >= StorageCapacity)
            {
                // Sem lugar para guardar, larga: a obra precisa das mãos.
                person.Cargo = null;
            }

            return delivery != Travel.Blocked;
        }

        var travel = TravelTo(person, StorageNear(person.Position), 1);
        if (travel == Travel.Arrived && IsHandling(person))
        {
            return true;
        }

        if (travel == Travel.Arrived)
        {
            var isWood = site.WoodToCarry > 0;
            var amount = Math.Min(LoadFor(site), isWood ? site.WoodToCarry : site.StoneToCarry);
            person.Cargo = new Cargo(isWood ? ResourceKind.Wood : ResourceKind.Stone, amount, Use: CargoUse.ForSite, SiteId: site.Id);
            (site.WoodToCarry, site.StoneToCarry) = isWood ? (site.WoodToCarry - amount, site.StoneToCarry) : (site.WoodToCarry, site.StoneToCarry - amount);
        }

        return travel != Travel.Blocked;
    }

    private Travel Deliver(Person person, Building site)
    {
        var travel = TravelTo(person, WorkPlaceOf(site), 1);
        if (travel == Travel.Arrived && IsHandling(person))
        {
            return Travel.OnTheWay;
        }

        if (travel == Travel.Arrived)
        {
            person.Cargo = null;
        }

        return travel;
    }

    /// <summary>Pegar ou pousar o material leva um instante.</summary>
    private bool IsHandling(Person person)
    {
        person.StoringMinutes = person.StoringMinutes < Rules.StoreMinutes ? person.StoringMinutes + 1 : 0;
        return person.StoringMinutes > 0;
    }

    /// <summary>Se a pessoa está abaixada diante da pilha, pegando material para a obra.</summary>
    public static bool IsPickingUp(Person person) => person is { StoringMinutes: > 0, Cargo: null, Order.Kind: OrderKind.Build };

    /// <summary>Se a pessoa está na obra sem ter o que fazer até o resto do material chegar.</summary>
    public bool IsWaitingForMaterial(Person person) =>
        person is { StepTarget: null, Cargo: null, Order: { Kind: OrderKind.Build } order }
        && _buildings.Find(b => b.Id == order.TargetId) is { IsComplete: false } site
        && site.WorkDone >= WorkAllowedAt(site);

    /// <summary>Devolve à pilha o material de obra que a pessoa carregava, para outro levar.</summary>
    private void HandBack(Person person)
    {
        if (person.Cargo is { Use: CargoUse.ForSite } cargo && _buildings.Find(b => b.Id == cargo.SiteId) is { } site)
        {
            site.WoodToCarry += cargo.Resource == ResourceKind.Wood ? cargo.Amount : 0;
            site.StoneToCarry += cargo.Resource == ResourceKind.Stone ? cargo.Amount : 0;
        }

        if (person.Cargo is { Use: CargoUse.ForSite })
        {
            person.Cargo = null;
        }
    }
}
