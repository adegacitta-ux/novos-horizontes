using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Quanto cada casa tem, e o preço e o movimento de cada mercadoria da banca.</summary>
public partial class CoinsPanel : HBoxContainer
{
    private const int BarWidth = 130;

    private readonly Label _title = new();
    private readonly GridContainer _houses = StockPanel.CreateList();
    private readonly Label _chest = StockPanel.Small("");
    private readonly VBoxContainer _side = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Dictionary<ResourceKind, (Label Title, Label Note, Label Moves, PriceChart Chart)> _goods = [];
    private readonly VBoxContainer _sharing = new();
    private readonly Label _share = StockPanel.Small("");
    private readonly Button _shareOwn = GameHud.CreateButton("Dividir as da minha casa");
    private readonly Button _shareChest = GameHud.CreateButton("Dividir as da caixa");
    private string _shown = "";

    public CoinsPanel()
    {
        AddThemeConstantOverride("separation", 26);
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(350, 0) };
        left.AddChild(_title);
        left.AddChild(_houses);
        _chest.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _chest.AddThemeColorOverride("font_color", new Color("d9bd78"));
        left.AddChild(_chest);
        _share.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _sharing.AddChild(_share);
        var buttons = new HBoxContainer();
        (_shareOwn.Name, _shareChest.Name) = ("ShareOwn", "ShareChest");
        _shareOwn.Pressed += () => SharingChosen?.Invoke(false);
        _shareChest.Pressed += () => SharingChosen?.Invoke(true);
        buttons.AddChild(_shareOwn);
        buttons.AddChild(_shareChest);
        _sharing.AddChild(buttons);
        left.AddChild(_sharing);
        AddChild(left);
        _side.AddThemeConstantOverride("separation", 10);
        AddChild(_side);
    }

    /// <summary>Verdadeiro quando as moedas saem da caixa comum.</summary>
    public event Action<bool>? SharingChosen;

    public void Refresh(Colony colony)
    {
        AddGoods(colony);
        var houses = colony.Houses;
        var shown = $"{colony.Time.Day}:{colony.Chest}:{string.Join(",", houses.Select(h => $"{h.Head.Id}-{h.Members.Count}-{h.Coins}"))}:"
            + $"{string.Join(",", colony.ForSale)}:{string.Join(",", colony.Goods.Select(colony.PriceOf))}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _title.Text = $"Moedas das casas: {houses.Sum(h => h.Coins)}";
        _chest.Text = Texts.ChestNote(colony);
        _sharing.Visible = colony.AreBusinessesKnown && colony.CostToShare > 0;
        _share.Text = Texts.ShareNote(colony);
        _shareOwn.Disabled = colony.PurseOf(colony.Founder) < colony.CostToShare;
        _shareChest.Disabled = colony.Chest < colony.CostToShare;
        _shareOwn.TooltipText = _shareChest.TooltipText = Texts.ShareTooltip(colony);
        StockPanel.Clear(_houses);
        var most = Math.Max(1, houses.Max(h => h.Coins));
        foreach (var house in houses)
        {
            var name = StockPanel.Small(Texts.Name(house, colony));
            name.CustomMinimumSize = new Vector2(180, 0);
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            StockPanel.AddBar(_houses, name, house.Coins, most, BarWidth, StockPanel.InColor);
        }

        foreach (var (good, view) in _goods)
        {
            var today = colony.MarketDays.LastOrDefault(d => d.Good == good && d.Day == colony.Time.Day);
            view.Title.Text = $"{Texts.Name(good)}: {Texts.Coins(colony.PriceOf(good))} a unidade";
            view.Note.Text = Texts.PriceNote(colony, good);
            view.Moves.Text = $"À venda: {colony.OnSale(good)} de {colony.Rules.Market.Capacity}. Vendidas hoje: {today?.Sold ?? 0}.";
            view.Chart.Show(colony, good);
        }
    }

    /// <summary>As mercadorias vêm das regras, que o painel só conhece com uma partida aberta.</summary>
    private void AddGoods(Colony colony)
    {
        if (_goods.Count > 0)
        {
            return;
        }

        foreach (var good in colony.Goods)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 14);
            var words = new VBoxContainer { CustomMinimumSize = new Vector2(225, 0) };
            var (title, note, moves, chart) = (new Label(), StockPanel.Small(""), StockPanel.Small(""), new PriceChart());
            note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            words.AddChild(title);
            words.AddChild(note);
            words.AddChild(moves);
            row.AddChild(words);
            row.AddChild(chart);
            _goods[good] = (title, note, moves, chart);
            _side.AddChild(row);
        }
    }
}

/// <summary>O preço de uma mercadoria, dia a dia, até o de hoje.</summary>
public partial class PriceChart : Control
{
    private const int LabelHeight = 14;
    private const int ScaleWidth = 12;

    private readonly List<MarketDay> _days = [];
    private int _most = 1;

    public PriceChart()
    {
        CustomMinimumSize = new Vector2(165, 84);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    public void Show(Colony colony, ResourceKind good)
    {
        _days.Clear();
        _days.AddRange(colony.MarketDays.Where(d => d.Good == good && d.Day < colony.Time.Day).OrderBy(d => d.Day));
        var today = colony.MarketDays.LastOrDefault(d => d.Good == good && d.Day == colony.Time.Day) ?? new MarketDay(colony.Time.Day, good, 0);
        _days.Add(today with { Price = colony.PriceOf(good) });
        _most = colony.Rules.Market.MaxPrice;
        QueueRedraw();
    }

    public override string _GetTooltip(Vector2 atPosition) => _days.Count == 0 ? "" : Texts.PriceTooltip(_days.MinBy(d => Math.Abs(PointOf(d).X - atPosition.X))!);

    public override void _Draw()
    {
        if (_days.Count == 0)
        {
            return;
        }

        var (font, ink) = (GetThemeDefaultFont(), new Color("a49c8b"));
        foreach (var price in new[] { 0, _most / 2, _most })
        {
            var y = HeightOf(price);
            DrawLine(new Vector2(ScaleWidth, y), new Vector2(Size.X, y), new Color(ink, price == 0 ? 0.6f : 0.18f), 1f);
            DrawString(font, new Vector2(0, y + 4f), $"{price}", HorizontalAlignment.Left, -1, 10, ink);
        }

        var points = _days.Select(PointOf).ToArray();
        if (points.Length > 1)
        {
            DrawPolyline(points, StockPanel.InColor, 2f, true);
            DrawString(font, new Vector2(ScaleWidth, Size.Y - 1f), $"dia {_days[0].Day}", HorizontalAlignment.Left, -1, 11, ink);
        }

        DrawCircle(points[^1], 4f, StockPanel.InColor, true, -1f, true);
        DrawString(font, new Vector2(ScaleWidth, Size.Y - 1f), "hoje", HorizontalAlignment.Right, Size.X - ScaleWidth, 11, ink);
    }

    private float HeightOf(int price) => 6f + ((Size.Y - LabelHeight - 10f) * (1f - ((float)price / _most)));

    private Vector2 PointOf(MarketDay day)
    {
        var (first, last) = (_days[0].Day, _days[^1].Day);
        var (left, right) = (ScaleWidth + 6f, Size.X - 8f);
        return new Vector2(last == first ? right : Mathf.Lerp(left, right, (float)(day.Day - first) / (last - first)), HeightOf(day.Price));
    }
}
