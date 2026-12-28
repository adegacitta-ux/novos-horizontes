using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Quanto há nas casas e na caixa comum, o preço e o movimento de cada mercadoria da banca, e quem tem moedas.</summary>
public partial class CoinsPanel : VBoxContainer
{
    private const int GoodWidth = (StorageParts.Width - 8) / 2;
    private const int GoodRoom = GoodWidth - 16;

    private readonly VBoxContainer _totals = new();
    private readonly Label _chest = StorageParts.Line();
    private readonly HBoxContainer _market = new();
    private readonly Dictionary<ResourceKind, (Label Price, Label Note, Label Moves, PriceChart Chart)> _goods = [];
    private readonly VBoxContainer _houses = new();
    private readonly VBoxContainer _sharing = new();
    private readonly Label _share = StorageParts.Line(color: HudStyle.Text);
    private readonly Button _shareOwn = GameHud.CreateButton("Dividir as da minha casa");
    private readonly Button _shareChest = GameHud.CreateButton("Dividir as da caixa");
    private string _shown = "";

    public CoinsPanel()
    {
        Name = "CoinsPanel";
        AddThemeConstantOverride("separation", 7);
        AddChild(_totals);
        AddChild(_chest);
        _sharing.AddChild(_share);
        var buttons = new HBoxContainer();
        (_shareOwn.Name, _shareChest.Name) = ("ShareOwn", "ShareChest");
        _shareOwn.Pressed += () => SharingChosen?.Invoke(false);
        _shareChest.Pressed += () => SharingChosen?.Invoke(true);
        buttons.AddChild(_shareOwn);
        buttons.AddChild(_shareChest);
        _sharing.AddChild(buttons);
        AddChild(_sharing);
        AddChild(StorageParts.Title("Na banca de trocas"));
        _market.AddThemeConstantOverride("separation", 8);
        AddChild(_market);
        AddChild(StorageParts.Title("Quem tem moedas"));
        _houses.AddThemeConstantOverride("separation", 4);
        AddChild(_houses);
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
        StorageParts.Clear(_totals);
        _totals.AddChild(StorageParts.Figures(
            (houses.Sum(h => h.Coins), "nas casas"), (colony.PurseOf(colony.Founder), "na sua casa"), (colony.Chest, "na caixa comum")));
        _chest.Text = Texts.ChestNote(colony);
        _sharing.Visible = colony.AreBusinessesKnown && colony.CostToShare > 0;
        _share.Text = Texts.ShareNote(colony);
        _shareOwn.Disabled = colony.PurseOf(colony.Founder) < colony.CostToShare;
        _shareChest.Disabled = colony.Chest < colony.CostToShare;
        _shareOwn.TooltipText = _shareChest.TooltipText = Texts.ShareTooltip(colony);
        ShowHouses(colony, houses);
        foreach (var (good, view) in _goods)
        {
            var today = colony.MarketDays.LastOrDefault(d => d.Good == good && d.Day == colony.Time.Day);
            view.Price.Text = $"{Texts.Name(good)}: {Texts.Coins(colony.PriceOf(good))}";
            view.Note.Text = Texts.PriceNote(colony, good);
            view.Moves.Text = $"À venda: {colony.OnSale(good)} de {colony.Rules.Market.Capacity}. Vendidas hoje: {today?.Sold ?? 0}.";
            view.Chart.Show(colony, good);
        }
    }

    /// <summary>Uma linha por casa com moedas, da que tem mais para a que tem menos; as de bolso vazio ficam em uma frase só.</summary>
    private void ShowHouses(Colony colony, IReadOnlyList<House> houses)
    {
        StorageParts.Clear(_houses);
        var most = houses.Max(h => h.Coins);
        foreach (var house in houses.Where(h => h.Coins > 0).OrderByDescending(h => h.Coins))
        {
            _houses.AddChild(StorageParts.BarLine(
                StorageParts.Face(colony, house.Head.Id), Texts.Name(house, colony), house.Coins, most, StorageParts.Width, StockPanel.InColor));
        }

        var empty = houses.Where(h => h.Coins == 0).Select(h => Texts.Name(h, colony)).ToList();
        if (empty.Count > 0)
        {
            var isAll = empty.Count == houses.Count;
            var note = StorageParts.Line(isAll ? "Todas as casas estão com o bolso vazio."
                : empty.Count == 1 ? $"Com o bolso vazio: {empty[0]}." : $"Outras {empty.Count} casas estão com o bolso vazio.");
            (note.TooltipText, note.MouseFilter) = (string.Join("\n", empty), MouseFilterEnum.Pass);
            _houses.AddChild(note);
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
            var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            card.AddThemeStyleboxOverride("panel", StorageParts.Plate());
            var words = new VBoxContainer();
            words.AddThemeConstantOverride("separation", 2);
            var header = new HBoxContainer();
            header.AddThemeConstantOverride("separation", 8);
            header.AddChild(Picture.Of(Picture.TextureOf(good), new Vector2(34, 34)));
            var price = new Label { TooltipText = "Preço de cada unidade", MouseFilter = MouseFilterEnum.Pass };
            HudStyle.Write(price, 16, HudStyle.Text, isBold: true);
            header.AddChild(price);
            words.AddChild(header);
            var (note, moves, chart) = (StorageParts.Line(width: GoodRoom), StorageParts.Line(width: GoodRoom), new PriceChart());
            words.AddChild(note);
            words.AddChild(moves);
            words.AddChild(chart);
            card.AddChild(words);
            _goods[good] = (price, note, moves, chart);
            _market.AddChild(card);
        }
    }
}

/// <summary>O preço de uma mercadoria, dia a dia, até o de hoje.</summary>
public partial class PriceChart : Control
{
    private const int LabelHeight = 16;
    private const int ScaleWidth = 16;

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

        var (font, ink) = (GetThemeDefaultFont(), HudStyle.Muted);
        foreach (var price in new[] { 0, _most / 2, _most })
        {
            var y = HeightOf(price);
            DrawLine(new Vector2(ScaleWidth, y), new Vector2(Size.X, y), new Color(ink, price == 0 ? 0.6f : 0.18f), 1f);
            DrawString(font, new Vector2(0, y + 4f), $"{price}", HorizontalAlignment.Left, -1, 12, ink);
        }

        var points = _days.Select(PointOf).ToArray();
        if (points.Length > 1)
        {
            DrawPolyline(points, StockPanel.InColor, 2f, true);
            DrawString(font, new Vector2(ScaleWidth, Size.Y - 1f), $"dia {_days[0].Day}", HorizontalAlignment.Left, -1, 13, ink);
        }

        DrawCircle(points[^1], 4f, StockPanel.InColor, true, -1f, true);
        DrawString(font, new Vector2(ScaleWidth, Size.Y - 1f), "hoje", HorizontalAlignment.Right, Size.X - ScaleWidth, 13, ink);
    }

    private float HeightOf(int price) => 6f + ((Size.Y - LabelHeight - 10f) * (1f - ((float)price / _most)));

    private Vector2 PointOf(MarketDay day)
    {
        var (first, last) = (_days[0].Day, _days[^1].Day);
        var (left, right) = (ScaleWidth + 6f, Size.X - 8f);
        return new Vector2(last == first ? right : Mathf.Lerp(left, right, (float)(day.Day - first) / (last - first)), HeightOf(day.Price));
    }
}
