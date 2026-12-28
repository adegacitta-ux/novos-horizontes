using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As prateleiras do estoque e, do recurso escolhido, de onde veio, para onde foi, o ritmo e o que guardar para uma obra.</summary>
public partial class StockPanel : VBoxContainer
{
    internal static readonly Color InColor = new("3fae9f");
    internal static readonly Color OutColor = new("d97c49");

    private const int ColumnWidth = (StorageParts.Width - 20) / 2;

    private static readonly Vector2 FlowPicture = new(26, 26);

    private readonly Dictionary<ResourceKind, StockShelf> _shelves = [];
    private readonly Dictionary<int, Button> _periods = [];
    private readonly HBoxContainer _periodBar = new();
    private readonly Label _pace = StorageParts.Line();
    private readonly Label _inTitle = StorageParts.Title("");
    private readonly Label _outTitle = StorageParts.Title("");
    private readonly VBoxContainer _in = CreateFlows();
    private readonly VBoxContainer _out = CreateFlows();
    private readonly DailyChart _chart = new();
    private readonly HFlowContainer _works = new();
    private readonly Dictionary<BuildingKind, Button> _workButtons = [];
    private readonly Label _savings = StorageParts.Line(color: MenuStyle.Gold);
    private ResourceKind _resource = ResourceKind.Food;
    private int _days = 3;
    private string _shown = "";

    public StockPanel()
    {
        Name = "StockPanel";
        AddThemeConstantOverride("separation", 6);
        var shelves = new HBoxContainer();
        foreach (var resource in Enum.GetValues<ResourceKind>())
        {
            var shelf = new StockShelf(resource) { Name = $"Stock{resource}" };
            shelf.Pressed += () => Select(resource);
            _shelves[resource] = shelf;
            shelves.AddChild(shelf);
        }

        AddChild(shelves);
        AddChild(_pace);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 20);
        columns.AddChild(CreateColumn(_inTitle, _in));
        columns.AddChild(CreateColumn(_outTitle, _out));
        AddChild(columns);

        var header = new HBoxContainer();
        var title = StorageParts.Title("Dia a dia");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(StorageParts.Line("Contas de:", width: 0));
        header.GetChild<Label>(1).AutowrapMode = TextServer.AutowrapMode.Off;
        header.AddChild(_periodBar);
        AddChild(header);
        AddChild(_chart);
        _works.AddThemeConstantOverride("h_separation", 8);
        _works.AddChild(StorageParts.Title("Guardar para"));
        AddChild(_works);
        foreach (var kind in Enum.GetValues<BuildingKind>())
        {
            var button = GameHud.CreateButton(Texts.Name(kind), toggle: true);
            button.Name = $"Save{kind}";
            button.Pressed += () => SavingChosen?.Invoke(button.ButtonPressed ? kind : null);
            _workButtons[kind] = button;
            _works.AddChild(button);
        }

        AddChild(_savings);
    }

    /// <summary>A obra para a qual guardar; nulo deixa de guardar.</summary>
    public event Action<BuildingKind?>? SavingChosen;

    public void Select(ResourceKind resource)
    {
        _resource = resource;
        _shown = "";
    }

    public void Refresh(Colony colony)
    {
        foreach (var (resource, shelf) in _shelves)
        {
            shelf.Visible = GameHud.IsResourceShown(colony, resource);
            shelf.SetPressedNoSignal(resource == _resource);
            shelf.Refresh(colony.Stock[resource], colony.StorageCapacity, GameHud.IsRunningShort(colony, resource));
        }

        foreach (var (kind, button) in _workButtons)
        {
            button.Visible = colony.CanSaveFor(kind) == CommandResult.Ok;
            button.SetPressedNoSignal(colony.SavingFor == kind);
        }

        _works.Visible = _workButtons.Values.Any(b => b.Visible);
        _savings.Text = _works.Visible ? Texts.Savings(colony) : "Tudo o que dá para construir já está de pé.";
        AddPeriods(colony.Rules.Ledger.AverageDays, colony.Rules.Ledger.KeepDays);
        foreach (var (days, button) in _periods)
        {
            button.SetPressedNoSignal(days == _days);
        }

        // As listas só se refazem quando algum número muda.
        var flows = colony.FlowsOf(_resource, _days);
        var shown = $"{_resource}:{_days}:{colony.StorageCapacity}:{colony.Time.Day}:{colony.Stock[_resource]}:{string.Join(",", flows)}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _pace.Text = $"{Texts.Name(_resource)}: {colony.Stock[_resource]} de {colony.StorageCapacity}. {Texts.Pace(colony, _resource)}";
        _pace.AddThemeColorOverride("font_color", colony.DaysUntilEmpty(_resource) <= GameHud.ShortDays ? HudStyle.Warning : HudStyle.Text);
        var most = flows.Count > 0 ? flows[0].Amount : 1;
        Fill(_in, _inTitle, "Entrou", [.. flows.Where(f => Colony.IsIncome(f.Flow))], most, InColor);
        Fill(_out, _outTitle, "Saiu", [.. flows.Where(f => !Colony.IsIncome(f.Flow))], most, OutColor);
        _chart.Show(colony, _resource);
    }

    /// <summary>Os períodos vêm das regras, que o painel só conhece com uma partida aberta.</summary>
    private void AddPeriods(int few, int many)
    {
        if (_periods.Count > 0)
        {
            return;
        }

        foreach (var (days, text) in new[] { (1, "Hoje"), (few, $"{few} dias"), (many, $"{many} dias") })
        {
            var button = GameHud.CreateButton(text, toggle: true);
            button.Name = $"Period{days}";
            button.Pressed += () => (_days, _shown) = (days, "");
            _periods[days] = button;
            _periodBar.AddChild(button);
        }

        _days = few;
    }

    private void Fill(VBoxContainer list, Label title, string name, List<(StockFlow Flow, int Amount)> flows, int most, Color color)
    {
        title.Text = $"{name}: {flows.Sum(f => f.Amount)}";
        StorageParts.Clear(list);
        foreach (var (flow, amount) in flows)
        {
            list.AddChild(StorageParts.BarLine(Picture.Of(flow, _resource, FlowPicture), Texts.Name(flow, _resource), amount, most, ColumnWidth, color));
        }

        if (flows.Count == 0)
        {
            list.AddChild(StorageParts.Line("nada", width: ColumnWidth));
        }
    }

    private static VBoxContainer CreateFlows()
    {
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 2);
        return list;
    }

    private static VBoxContainer CreateColumn(Label title, VBoxContainer list)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(ColumnWidth, 0) };
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(title);
        column.AddChild(list);
        return column;
    }
}

/// <summary>Uma coluna por dia: o que entrou sobe da linha, e o que saiu desce.</summary>
public partial class DailyChart : Control
{
    private const int LabelHeight = 16;

    private readonly List<(int Day, StockBalance Balance, bool IsWhole)> _days = [];

    public DailyChart()
    {
        CustomMinimumSize = new Vector2(StorageParts.Width, 76);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    public void Show(Colony colony, ResourceKind resource)
    {
        _days.Clear();
        var keep = colony.Rules.Ledger.KeepDays;
        for (var day = Math.Max(1, colony.Time.Day - keep + 1); day <= colony.Time.Day; day++)
        {
            _days.Add((day, colony.BalanceOn(resource, day), colony.IsWholeDay(day)));
        }

        QueueRedraw();
    }

    public override string _GetTooltip(Vector2 atPosition) =>
        _days.Count > 0 && (int)(atPosition.X * _days.Count / Size.X) is var i && i >= 0 && i < _days.Count
            ? Texts.DayTooltip(_days[i].Day, _days[i].Balance, _days[i].IsWhole)
            : "";

    public override void _Draw()
    {
        if (_days.Count == 0)
        {
            return;
        }

        var (font, ink) = (GetThemeDefaultFont(), HudStyle.Muted);
        var most = Math.Max(1, _days.Max(d => Math.Max(d.Balance.In, d.Balance.Out)));
        var half = (Size.Y - LabelHeight) / 2f;
        var step = Size.X / _days.Count;
        var width = Math.Min(step - 3f, 22f);
        for (var i = 0; i < _days.Count; i++)
        {
            var (day, balance, isWhole) = _days[i];
            var left = (step * i) + ((step - width) / 2f);

            // O dia de hoje ainda não acabou: aparece mais claro.
            var strength = isWhole ? 1f : 0.55f;
            var (up, down) = ((half - 2f) * balance.In / most, (half - 2f) * balance.Out / most);
            DrawRect(new Rect2(left, half - 1f - up, width, up), new Color(StockPanel.InColor, strength));
            DrawRect(new Rect2(left, half + 1f, width, down), new Color(StockPanel.OutColor, strength));
        }

        DrawLine(new Vector2(0, half), new Vector2(Size.X, half), new Color(ink, 0.6f), 1f);
        DrawString(font, new Vector2(0, Size.Y - 1f), $"dia {_days[0].Day}", HorizontalAlignment.Left, -1, 13, ink);
        if (_days.Count > 2)
        {
            DrawString(font, new Vector2(0, Size.Y - 1f), "hoje", HorizontalAlignment.Right, Size.X, 13, ink);
        }
    }
}
