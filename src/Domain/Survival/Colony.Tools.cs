using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Ferramentas do grupo: fabricar, pegar, gastar e quebrar.</summary>
public sealed partial class Colony
{
    private const int MaxCraftJobs = 3;

    /// <summary>Abaixo desta parte dos usos, a ferramenta avisa que vai quebrar.</summary>
    private const int WornPercent = 15;

    /// <summary>Minutos de obra que gastam um uso do martelo.</summary>
    private const int BuildMinutesPerUse = 10;

    private readonly List<Tool> _tools = [];
    private readonly List<CraftJob> _craftJobs = [];
    private int _nextToolId = 1;

    public IReadOnlyList<Tool> Tools => _tools;

    /// <summary>Fabricações em andamento, da mais antiga à mais nova.</summary>
    public IReadOnlyList<CraftJob> CraftJobs => _craftJobs;

    /// <summary>Se o grupo já sabe fabricar ferramentas.</summary>
    public bool IsCraftingKnown => Time.TotalMinutes >= CraftingStartMinute;

    public bool HasWorkbench => _buildings.Exists(b => b is { Kind: BuildingKind.Workbench, IsComplete: true });

    /// <summary>Onde o grupo fabrica: a bancada ou, antes dela, o acampamento.</summary>
    public GridPosition CraftPosition =>
        _buildings.Find(b => b is { Kind: BuildingKind.Workbench, IsComplete: true })?.Position ?? Camp;

    private long CraftingStartMinute => ((Rules.CraftingDay - 1L) * GameTime.MinutesPerDay) + (Rules.CraftingHour * 60);

    /// <summary>A ferramenta que a pessoa tem na mão, se houver.</summary>
    public Tool? ToolOf(Person person) =>
        _tools.Find(t => t.HolderId == person.Id && !t.IsOnRack && !Rules.Tools[t.Kind].IsClothing);

    public CommandResult CanCraft(ToolKind kind)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        var rule = Rules.Tools[kind];
        if (!IsCraftingKnown)
        {
            return CommandResult.NotAvailableYet;
        }

        if (rule.NeedsWorkbench && !HasWorkbench)
        {
            return CommandResult.NeedsWorkbench;
        }

        if (_craftJobs.Count >= MaxCraftJobs)
        {
            return CommandResult.QueueFull;
        }

        if (rule.IsClothing)
        {
            if (!IsHuntingKnown)
            {
                return CommandResult.NotAvailableYet;
            }

            if (_craftJobs.Count(j => j.Kind == kind) >= _people.Count(p => p.IsAlive && !HasCoat(p)))
            {
                return CommandResult.EnoughAlready;
            }
        }

        return CheckMaterials(rule.WoodCost, rule.StoneCost, rule.HideCost);
    }

    /// <summary>Paga o material e põe a ferramenta na fila. O fundador já começa a trabalhar nela.</summary>
    public CommandResult Craft(ToolKind kind)
    {
        var result = CanCraft(kind);
        if (result == CommandResult.Ok)
        {
            StartCraft(kind);
            CraftWithFounder();
        }

        return result;
    }

    private void StartCraft(ToolKind kind)
    {
        TakeFromStock(ResourceKind.Wood, Rules.Tools[kind].WoodCost, StockFlow.Tools);
        TakeFromStock(ResourceKind.Stone, Rules.Tools[kind].StoneCost, StockFlow.Tools);
        TakeFromStock(ResourceKind.Hide, Rules.Tools[kind].HideCost, StockFlow.Tools);
        _craftJobs.Add(new CraftJob(_nextToolId++, kind, 0));
    }

    /// <summary>Leva o fundador para a fabricação mais antiga.</summary>
    public CommandResult CraftWithFounder() => _craftJobs.Count == 0
        ? CommandResult.NothingToDo
        : GiveFounderOrder(
            new Order(OrderKind.Craft, TargetId: _craftJobs[0].Id), CraftPosition,
            p => p.DistanceTo(CraftPosition) <= 1);

    private CommandResult CheckMaterials(int wood, int stone, int hides) =>
        _stock[ResourceKind.Wood] < wood ? CommandResult.NotEnoughWood
        : _stock[ResourceKind.Stone] < stone ? CommandResult.NotEnoughStone
        : _stock[ResourceKind.Hide] < hides ? CommandResult.NotEnoughHide
        : CommandResult.Ok;

    private void AnnounceCrafting()
    {
        if (Time.TotalMinutes == CraftingStartMinute)
        {
            Report(new GameEvent(EventKind.CraftingLearned, Time.TotalMinutes));
        }
    }

    private bool Craft(Person person, Order order)
    {
        if (_craftJobs.Find(j => j.Id == order.TargetId) is not { } job)
        {
            return _tools.Find(t => t.Id == order.TargetId) is { } worn && Mend(person, worn);
        }

        var travel = TravelTo(person, CraftPosition, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var rule = Rules.Tools[job.Kind];
        if (!TryWork(person, rule.Effort))
        {
            return true;
        }

        job.WorkDone = Math.Min(job.WorkDone + WorkIn(person, SkillKind.Handcraft, 1), rule.WorkMinutes);
        if (job.WorkDone < rule.WorkMinutes)
        {
            return true;
        }

        _craftJobs.Remove(job);
        _tools.Add(new Tool(job.Id, job.Kind, rule.Uses));
        DressPeople();
        Report(new GameEvent(EventKind.ToolCrafted, Time.TotalMinutes, person.Id, Tool: job.Kind));

        // O fundador segue para a próxima da fila; os outros voltam a escolher o que fazer.
        if (person.IsFounder && _craftJobs.Count > 0)
        {
            person.SetOrder(new Order(OrderKind.Craft, TargetId: _craftJobs[0].Id));
            return true;
        }

        return false;
    }

    private bool HasFreeTool(Person person, NodeKind node) => _tools.Exists(
        t => (t.HolderId is null || t.HolderId == person.Id) && Rules.Tools[t.Kind].Node == node);

    private void Wear(Tool? tool, Person person)
    {
        if (tool is not null && (tool.UsesLeft -= WearOf(person)) <= 0)
        {
            _tools.Remove(tool);
            Report(new GameEvent(EventKind.ToolBroke, Time.TotalMinutes, person.Id, Tool: tool.Kind));
            Resent(person, new Grievance(GrievanceKind.BrokenTool, Time.TotalMinutes, person.Id, tool.Kind));
        }
    }
}
