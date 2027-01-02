using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Onde as ferramentas ficam e o conserto delas. Quem vai trabalhar passa ali, pega a sua e a devolve depois; a gasta
/// volta a servir na bancada, por menos do que custa fazer outra.
/// </summary>
public sealed partial class Colony
{
    /// <summary>A quantas células do lugar das ferramentas alguém já devolve a que não usa mais.</summary>
    private const int RackReach = 2;

    /// <summary>O suporte atrás da bancada ou, antes dela, junto da fogueira: onde o grupo faz as ferramentas.</summary>
    public GridPosition ToolPlace => CraftPosition;

    /// <summary>As ferramentas que estão mesmo no lugar delas, contando a de quem ainda vem buscar.</summary>
    public IEnumerable<Tool> ToolsOnRack => _tools.Where(t => !Rules.Tools[t.Kind].IsClothing && (t.HolderId is null || t.IsOnRack));

    /// <summary>A ferramenta que a pessoa está indo buscar; nulo se já a tem ou não precisa.</summary>
    public Tool? ToolBeingFetchedBy(Person person) => _tools.Find(t => t.HolderId == person.Id && t.IsOnRack);

    /// <summary>A ferramenta que a pessoa está consertando ou vai consertar.</summary>
    public Tool? ToolBeingMendedBy(Person person) =>
        person.Order is { Kind: OrderKind.Craft } order ? _tools.Find(t => t.Id == order.TargetId) : null;

    /// <summary>Se está gasta o bastante para valer o conserto.</summary>
    public bool NeedsMending(Tool tool) => Rules.Tools[tool.Kind] is var rule && (!rule.IsClothing || AreClothesWearing)
        && tool.UsesLeft * 100 < rule.Uses * Rules.Mending.BelowPercent;

    /// <summary>Material para deixar a ferramenta como nova.</summary>
    public (int Wood, int Stone) MendingCost(ToolKind kind) => Rules.Mending.CostOf(Rules.Tools[kind]);

    /// <summary>Peles do remendo; nenhuma para o que não é roupa.</summary>
    public int MendingHides(ToolKind kind) => Rules.Tools[kind].IsClothing ? Rules.Consumption.Clothes.MendHides : 0;

    public int MendingMinutes(ToolKind kind) => Math.Max(1, Rules.Tools[kind].WorkMinutes * Rules.Mending.WorkPercent / 100);

    /// <summary>A ferramenta que quem lidera consertaria agora: a mais gasta entre as livres e a dele; nulo se nenhuma precisa.</summary>
    public Tool? ToolWorthMending => ToolToMend(Founder);

    /// <summary>Se quem lidera pode consertar alguma ferramenta agora e, se não, por quê.</summary>
    public CommandResult CanMend() =>
        !HasWorkbench ? CommandResult.NeedsWorkbench
        : ToolToMend(Founder) is { } tool ? CanPayMending(tool) : CommandResult.NothingToDo;

    /// <summary>Leva quem lidera à bancada para consertar a ferramenta livre mais gasta.</summary>
    public CommandResult MendWithFounder()
    {
        var result = CanMend();
        return result != CommandResult.Ok ? result
            : GiveFounderOrder(new Order(OrderKind.Craft, TargetId: ToolToMend(Founder)!.Id), CraftPosition, p => p.DistanceTo(CraftPosition) <= 1);
    }

    private CommandResult CanPayMending(Tool tool)
    {
        var (wood, stone) = MendingCost(tool.Kind);
        return tool.MendWork > 0 ? CommandResult.Ok : CheckMaterials(wood, stone, MendingHides(tool.Kind));
    }

    /// <summary>A mais gasta entre as que estão com a pessoa ou livres.</summary>
    private Tool? ToolToMend(Person person) => _tools
        .Where(t => NeedsMending(t) && (IsAtHand(t) || t.HolderId == person.Id) && !_people.Exists(p => p != person && ToolBeingMendedBy(p) == t))
        .OrderBy(t => t.UsesLeft * 100 / Rules.Tools[t.Kind].Uses).ThenBy(t => t.Id)
        .FirstOrDefault();

    /// <summary>Se dá para levar à bancada agora: a ferramenta que ninguém usa, ou a roupa, que se remenda sem o dono precisar parar.</summary>
    private bool IsAtHand(Tool tool) => tool.HolderId is null || Rules.Tools[tool.Kind].IsClothing;

    /// <summary>O conserto que alguém pode começar agora por conta própria.</summary>
    private Order? FindMending(Person person) =>
        HasWorkbench && ToolToMend(person) is { } tool && CanPayMending(tool) == CommandResult.Ok
            ? new Order(OrderKind.Craft, TargetId: tool.Id) : null;

    /// <summary>Entre uma carga e outra, quem trabalha com uma ferramenta gasta para e a conserta, antes que ela quebre.</summary>
    private Order? PlanOwnMending(Person person) =>
        !person.IsFounder && person is { Cargo: null, GatherProgress: 0, Order.Kind: OrderKind.Gather } && ToolOf(person) is { } tool && NeedsMending(tool)
        && HasWorkbench && CanPayMending(tool) == CommandResult.Ok && _priorities[Goal.Works] != PriorityLevel.Stopped
            ? new Order(OrderKind.Craft, TargetId: tool.Id) : null;

    private bool Mend(Person person, Tool tool)
    {
        if (!HasWorkbench || (!IsAtHand(tool) && tool.HolderId != person.Id) || (tool.MendWork == 0 && !NeedsMending(tool)))
        {
            return false;
        }

        if (!Rules.Tools[tool.Kind].IsClothing)
        {
            (tool.HolderId, tool.IsOnRack) = (person.Id, tool.HolderId is null || tool.IsOnRack);
        }

        var travel = TravelTo(person, CraftPosition, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        tool.IsOnRack = false;
        if (tool.MendWork == 0)
        {
            if (CanPayMending(tool) != CommandResult.Ok)
            {
                return false;
            }

            var (wood, stone) = MendingCost(tool.Kind);
            TakeFromStock(ResourceKind.Wood, wood, StockFlow.Tools);
            TakeFromStock(ResourceKind.Stone, stone, StockFlow.Tools);
            TakeFromStock(ResourceKind.Hide, MendingHides(tool.Kind), StockFlow.Tools);
            tool.MendWork = 1;
        }

        if (!TryWork(person, Rules.Tools[tool.Kind].Effort))
        {
            return true;
        }

        tool.MendWork += WorkIn(person, SkillKind.Handcraft, 1);
        if (tool.MendWork <= MendingMinutes(tool.Kind))
        {
            return true;
        }

        (tool.MendWork, tool.UsesLeft) = (0, Rules.Tools[tool.Kind].Uses);
        return false;
    }

    /// <summary>
    /// Reserva a melhor ferramenta livre para o trabalho e vai buscá-la. Nulo quando já dá para seguir, com ela na mão ou
    /// sem nenhuma; senão, se a ordem continua.
    /// </summary>
    private bool? FetchTool(Person person, Func<ToolRule, bool> fits, bool canStart = true)
    {
        var tool = _tools.Find(t => t.HolderId == person.Id && fits(Rules.Tools[t.Kind]));
        if (tool is null && canStart)
        {
            tool = _tools
                .Where(t => t.HolderId is null && fits(Rules.Tools[t.Kind]))
                .OrderByDescending(t => Rules.Tools[t.Kind].Power).ThenBy(t => t.UsesLeft)
                .FirstOrDefault();
            if (tool is not null)
            {
                (tool.HolderId, tool.IsOnRack) = (person.Id, true);
            }
        }

        if (tool is not { IsOnRack: true })
        {
            return null;
        }

        var travel = TravelTo(person, ToolPlace, 1);
        if (travel == Travel.OnTheWay)
        {
            return true;
        }

        tool.IsOnRack = false;
        tool.HolderId = travel == Travel.Arrived ? person.Id : null;
        return null;
    }

    /// <summary>A ferramenta certa que a pessoa já tem na mão.</summary>
    private Tool? HeldTool(Person person, Func<ToolRule, bool> fits) =>
        _tools.Find(t => t.HolderId == person.Id && !t.IsOnRack && fits(Rules.Tools[t.Kind]));

    /// <summary>
    /// Quem mudou de trabalho continua com a ferramenta até passar pelo lugar dela. Ao amanhecer, nenhuma fica
    /// esquecida com quem não a usa.
    /// </summary>
    private void ReturnTools()
    {
        var isDawn = Time.Minute == 0 && Time.Hour == Rules.NightEndHour;
        var place = ToolPlace;
        foreach (var tool in _tools.Where(t => t.HolderId is not null && !Rules.Tools[t.Kind].IsClothing))
        {
            if (_people.Find(p => p.Id == tool.HolderId) is not { IsAlive: true } holder)
            {
                (tool.HolderId, tool.IsOnRack) = (null, false);
            }
            else if (!IsUsing(tool, holder.Order) && (tool.IsOnRack || isDawn || holder.Position.DistanceTo(place) <= RackReach))
            {
                (tool.HolderId, tool.IsOnRack) = (null, false);
            }
        }
    }

    private bool IsUsing(Tool tool, Order? order)
    {
        var rule = Rules.Tools[tool.Kind];
        return order is not null && order.Kind switch
        {
            OrderKind.Build or OrderKind.Repair => rule.ForBuilding,
            OrderKind.Gather => _nodes.Find(n => n.Id == order.TargetId) is { } node && node.Kind == rule.Node,
            OrderKind.Hunt => rule.Prey.Count > 0,
            OrderKind.Craft => order.TargetId == tool.Id,
            OrderKind.Pastime => order.Pastime == PastimeKind.Home && rule.ForBuilding,

            // Quem vai só entregar a carga continua com a ferramenta na mão.
            OrderKind.Deposit => true,
            _ => false,
        };
    }

    /// <summary>Antes de passar a outra coisa, leva de volta a ferramenta que não vai mais usar. Quem está com frio vai direto para casa.</summary>
    private Order? BringingToolBack(Person person, Order? next) =>
        IsOnOwn(person) && ToolOf(person) is { } tool && !IsUsing(tool, next) && !ShouldStayHome(person)
        && person.Position.DistanceTo(ToolPlace) > RackReach && WayBeside(person, ToolPlace) is { } way
            ? way : next;
}
