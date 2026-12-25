using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>De onde veio e para onde foi cada recurso, o ritmo dele e o que o grupo guarda para uma obra.</summary>
public partial class StockPanel : VBoxContainer
{
    internal static readonly Color InColor = new("1f9e8f");
    internal static readonly Color OutColor = new("d0703c");

    private const int BarWidth = 110;

    private enum View
    {
        Stock,
        Coins,
        Businesses,
        Bank,
    }

    private readonly Dictionary<ResourceKind, Button> _tabs = [];
    private readonly Dictionary<int, Button> _periods = [];
    private readonly Button _coins = GameHud.CreateButton("Moedas", toggle: true);
    private readonly Button _businesses = GameHud.CreateButton("Negócios", toggle: true);
    private readonly Button _bank = GameHud.CreateButton("Banco", toggle: true);
    private readonly VBoxContainer _ledger = new();
    private readonly HBoxContainer _periodBar = new();
    private readonly Label _pace = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _inTitle = new();
    private readonly Label _outTitle = new();
    private readonly GridContainer _in = CreateList();
    private readonly GridContainer _out = CreateList();
    private readonly DailyChart _chart = new();
    private readonly HBoxContainer _saving = new();
    private readonly HFlowContainer _works = new();
    private readonly Dictionary<BuildingKind, Button> _workButtons = [];
    private readonly Label _savings = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private ResourceKind _resource = ResourceKind.Food;
    private View _view;
    private int _days = 3;
    private string _shown = "";

    public StockPanel()
    {
        Name = "StockPanel";
        CustomMinimumSize = new Vector2(800, 0);
        var header = new HBoxContainer();
        foreach (var resource in Enum.GetValues<ResourceKind>())
        {
            var tab = GameHud.CreateButton(Texts.Name(resource), toggle: true);
            tab.Name = $"Stock{resource}";
            GameHud.SetIcon(tab, Sprites.Icon(resource), 17);
            tab.Pressed += () => Select(resource);
            _tabs[resource] = tab;
            header.AddChild(tab);
        }

        _coins.Name = "StockCoins";
        GameHud.SetIcon(_coins, Sprites.Icon("coins"), 17);
        _coins.Pressed += SelectCoins;
        header.AddChild(_coins);
        _businesses.Name = "StockBusinesses";
        GameHud.SetIcon(_businesses, Sprites.Icon("hammer"), 17);
        _businesses.Pressed += SelectBusinesses;
        header.AddChild(_businesses);
        _bank.Name = "StockBank";
        GameHud.SetIcon(_bank, Sprites.Icon("bank"), 17);
        _bank.Pressed += SelectBank;
        header.AddChild(_bank);
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        header.AddChild(_periodBar);
        AddChild(header);
        AddChild(Coins);
        AddChild(Businesses);
        AddChild(Bank);
        AddChild(_ledger);
        _ledger.AddChild(_pace);
        _ledger.AddChild(new HSeparator());

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 20);
        columns.AddChild(CreateColumn(_inTitle, _in, InColor));
        columns.AddChild(CreateColumn(_outTitle, _out, OutColor));
        var side = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        side.AddChild(new Label { Text = "Dia a dia" });
        side.AddChild(_chart);
        columns.AddChild(side);
        _ledger.AddChild(columns);

        _ledger.AddChild(new HSeparator());
        _saving.AddThemeConstantOverride("separation", 10);
        _saving.AddChild(new Label { Text = "Guardar para", SizeFlagsVertical = SizeFlags.ShrinkBegin });
        _works.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _saving.AddChild(_works);
        _ledger.AddChild(_saving);
        foreach (var kind in Enum.GetValues<BuildingKind>())
        {
            var button = GameHud.CreateButton(Texts.Name(kind), toggle: true);
            button.Name = $"Save{kind}";
            button.Pressed += () => SavingChosen?.Invoke(button.ButtonPressed ? kind : null);
            _workButtons[kind] = button;
            _works.AddChild(button);
        }

        _savings.AddThemeFontSizeOverride("font_size", 12);
        _savings.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _ledger.AddChild(_savings);
    }

    /// <summary>A obra para a qual guardar; nulo deixa de guardar.</summary>
    public event Action<BuildingKind?>? SavingChosen;

    public CoinsPanel Coins { get; } = new();

    public BusinessPanel Businesses { get; } = new();

    public BankPanel Bank { get; } = new();

    public void Select(ResourceKind resource)
    {
        _resource = resource;
        _view = View.Stock;
        _shown = "";
    }

    public void SelectCoins() => _view = View.Coins;

    public void SelectBusinesses() => _view = View.Businesses;

    public void SelectBank() => _view = View.Bank;

    public void Refresh(Colony colony)
    {
        _coins.Visible = colony.AreCoinsKnown;
        _businesses.Visible = colony.AreBusinessesKnown || colony.Businesses.Count > 0;
        _bank.Visible = colony.Bank is not null;
        if ((_view == View.Coins && !_coins.Visible) || (_view == View.Businesses && !_businesses.Visible) || (_view == View.Bank && !_bank.Visible))
        {
            _view = View.Stock;
        }

        foreach (var (resource, tab) in _tabs)
        {
            tab.Visible = GameHud.IsResourceShown(colony, resource);
            tab.SetPressedNoSignal(resource == _resource && _view == View.Stock);
        }

        foreach (var (button, panel, view) in new (Button, Control, View)[] { (_coins, Coins, View.Coins), (_businesses, Businesses, View.Businesses), (_bank, Bank, View.Bank) })
        {
            button.SetPressedNoSignal(_view == view);
            panel.Visible = _view == view;
        }

        _ledger.Visible = _periodBar.Visible = _view == View.Stock;
        switch (_view)
        {
            case View.Coins:
                Coins.Refresh(colony);
                return;
            case View.Businesses:
                Businesses.Refresh(colony);
                return;
            case View.Bank:
                Bank.Refresh(colony);
                return;
        }

        foreach (var (kind, button) in _workButtons)
        {
            button.Visible = colony.CanSaveFor(kind) == CommandResult.Ok;
            button.SetPressedNoSignal(colony.SavingFor == kind);
        }

        _saving.Visible = _workButtons.Values.Any(b => b.Visible);
        _savings.Text = _saving.Visible ? Texts.Savings(colony) : "Tudo o que dá para construir já está de pé.";
        AddPeriods(colony.Rules.Ledger.AverageDays, colony.Rules.Ledger.KeepDays);
        foreach (var (days, button) in _periods)
        {
            button.SetPressedNoSignal(days == _days);
        }

        // As listas só se refazem quando algum número muda.
        var flows = colony.FlowsOf(_resource, _days);
        var shown = $"{_resource}:{_days}:{colony.Time.Day}:{colony.Stock[_resource]}:{string.Join(",", flows)}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _pace.Text = Texts.Pace(colony, _resource);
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

    private void Fill(GridContainer list, Label title, string name, List<(StockFlow Flow, int Amount)> flows, int most, Color color)
    {
        title.Text = $"{name}: {flows.Sum(f => f.Amount)}";
        Clear(list);
        foreach (var (flow, amount) in flows)
        {
            AddBar(list, Small(Texts.Name(flow, _resource)), amount, most, BarWidth, color);
        }

        if (flows.Count == 0)
        {
            list.AddChild(Small("nada"));
        }
    }

    /// <summary>Uma linha da lista: o nome, a barra e o número.</summary>
    internal static void AddBar(GridContainer list, Label name, int amount, int most, int width, Color color)
    {
        list.AddChild(name);
        var bar = new Control { CustomMinimumSize = new Vector2(width, 0) };
        var fill = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        var style = new StyleBoxFlat { BgColor = color, CornerRadiusTopRight = 3, CornerRadiusBottomRight = 3 };
        fill.AddThemeStyleboxOverride("panel", style);
        bar.AddChild(fill);
        fill.Position = new Vector2(0, 4);
        fill.Size = new Vector2(Math.Max(2f, width * (float)amount / most), 9);
        list.AddChild(bar);
        var number = Small($"{amount}");
        number.HorizontalAlignment = HorizontalAlignment.Right;
        list.AddChild(number);
    }

    internal static void Clear(Container list)
    {
        foreach (var child in list.GetChildren())
        {
            list.RemoveChild(child);
            child.QueueFree();
        }
    }

    internal static Label Small(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new Color("ddd6c6"));
        return label;
    }

    internal static GridContainer CreateList()
    {
        var list = new GridContainer { Columns = 3 };
        list.AddThemeConstantOverride("h_separation", 8);
        list.AddThemeConstantOverride("v_separation", 0);
        return list;
    }

    private static VBoxContainer CreateColumn(Label title, GridContainer list, Color color)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(275, 150) };
        var head = new HBoxContainer();
        head.AddChild(new ColorRect { Color = color, CustomMinimumSize = new Vector2(9, 9), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        head.AddChild(title);
        column.AddChild(head);
        column.AddChild(list);
        return column;
    }
}

/// <summary>Uma coluna por dia: o que entrou sobe da linha, e o que saiu desce.</summary>
public partial class DailyChart : Control
{
    private const int LabelHeight = 14;

    private readonly List<(int Day, StockBalance Balance, bool IsWhole)> _days = [];

    public DailyChart()
    {
        CustomMinimumSize = new Vector2(190, 118);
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

        var (font, ink) = (GetThemeDefaultFont(), new Color("a49c8b"));
        var most = Math.Max(1, _days.Max(d => Math.Max(d.Balance.In, d.Balance.Out)));
        var half = (Size.Y - LabelHeight) / 2f;
        var step = Size.X / _days.Count;
        var width = Math.Min(step - 3f, 14f);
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
        DrawString(font, new Vector2(0, Size.Y - 1f), $"dia {_days[0].Day}", HorizontalAlignment.Left, -1, 11, ink);
        if (_days.Count > 2)
        {
            DrawString(font, new Vector2(0, Size.Y - 1f), "hoje", HorizontalAlignment.Right, Size.X, 11, ink);
        }
    }
}
