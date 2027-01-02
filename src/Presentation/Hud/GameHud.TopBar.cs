using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A faixa do alto: o dia e o céu, o que o grupo tem e o tempo. Só desenhos e números; os nomes ficam nas explicações.</summary>
public partial class GameHud
{
    /// <summary>Abaixo desta largura, com o texto muito grande, a faixa fica só com o essencial.</summary>
    private const float NarrowBar = 900f;

    /// <summary>Com menos dias de estoque que isto, o recurso chama a atenção.</summary>
    internal const int ShortDays = 12;
    private static readonly string[] SpeedNames = ["Pausa", "Normal", "Rápido", "Muito rápido"];

    private readonly HBoxContainer _topBar = new();
    private readonly SeasonDial _dial = new();
    private readonly Label _day = new() { Name = "Day", MouseFilter = MouseFilterEnum.Stop };
    private readonly Label _clock = new() { Name = "Clock", MouseFilter = MouseFilterEnum.Stop };
    private readonly VBoxContainer _date = new();
    private readonly SkyGlyph _sky = new();
    private readonly Label _temperature = new() { Name = "Temperature", MouseFilter = MouseFilterEnum.Stop };
    private readonly HBoxContainer _stock = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Dictionary<ResourceKind, StockItem> _stockItems = [];
    private readonly List<Button> _speedButtons = [];

    private sealed record StockItem(HBoxContainer Item, Label Amount, Label Days, ColorRect Track, ColorRect Level);

    private void AddTopBar()
    {
        HudStyle.Write(_day, 18, HudStyle.Text, isBold: true);
        HudStyle.Write(_clock, 13, HudStyle.Muted);
        HudStyle.Write(_temperature, 16, HudStyle.Text, isBold: true);
        _date.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _date.AddThemeConstantOverride("separation", -5);
        _date.AddChild(_day);
        _date.AddChild(_clock);
        var speeds = new HBoxContainer();
        speeds.AddThemeConstantOverride("separation", 1);
        for (var i = 0; i < SpeedNames.Length; i++)
        {
            var speed = i;
            var button = new ShapeButton(Shape.Pause + i, isToggle: true) { Name = $"Speed_{i}" };
            button.Pressed += () => SpeedChosen?.Invoke(speed);
            _speedButtons.Add(button);
            speeds.AddChild(button);
        }

        _stock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (var resource in Enum.GetValues<ResourceKind>())
        {
            _stock.AddChild(CreateStockItem(resource));
        }

        _menuButton.Pressed += () => MenuChosen?.Invoke();
        _soundButton.Name = "Sound";
        _soundButton.TooltipText = "Volume da música e dos sons";
        _soundButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HudStyle.MakeQuiet(_soundButton);
        foreach (var part in new Control[] { _dial, _date, _sky, _temperature, _stock, speeds, _soundButton, _menuButton })
        {
            _topBar.AddChild(part);
        }

        var band = AddPanel(_topBar, LayoutPreset.TopWide);
        band.AddThemeStyleboxOverride("panel", HudStyle.TopBand());
        _panels.Add(band);
    }

    private HBoxContainer CreateStockItem(ResourceKind resource)
    {
        var item = new HBoxContainer { Name = $"Stock_{resource}" };
        item.AddThemeConstantOverride("separation", 5);
        item.AddChild(new TextureRect
        {
            Texture = Sprites.Icon(resource),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(24, 24),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        var amount = new Label();
        HudStyle.Write(amount, 16, HudStyle.Text, isBold: true);
        var days = new Label { Visible = false };
        HudStyle.Write(days, 13, HudStyle.Warning);
        var track = new ColorRect { Color = new Color(0, 0, 0, 0.55f), CustomMinimumSize = new Vector2(44, 3), MouseFilter = MouseFilterEnum.Ignore };
        var level = new ColorRect { Color = new Color("cdbb92"), MouseFilter = MouseFilterEnum.Ignore };
        track.AddChild(level);
        var words = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        words.AddThemeConstantOverride("separation", -4);
        words.AddChild(amount);
        words.AddChild(days);
        words.AddChild(track);
        item.AddChild(words);
        item.GuiInput += click =>
        {
            if (_accounts.Visible && click is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                OpenStock(resource);
            }
        };
        _stockItems[resource] = new StockItem(item, amount, days, track, level);
        return item;
    }

    private void FitTopBar()
    {
        var isNarrow = Size.X < NarrowBar;
        _dial.Visible = !isNarrow;
        _topBar.AddThemeConstantOverride("separation", isNarrow ? 5 : 10);
        _stock.AddThemeConstantOverride("separation", isNarrow ? 7 : 20);
    }

    private void RefreshTopBar(Colony colony, int speed)
    {
        var rules = colony.Rules;
        var day = colony.Time.Day;
        _day.Text = $"Dia {day}, ano {rules.YearOf(day)}";
        _clock.Text = $"{Texts.MonthAndSeason(rules, day)} · {colony.Time.Hour:00}:{colony.Time.Minute / 10 * 10:00}";
        _day.TooltipText = _clock.TooltipText = _dial.TooltipText = $"{Texts.Date(rules, day)}\n{Texts.CalendarHint(rules)}";
        _dial.Show(((day - 1) % rules.DaysPerYear + (colony.Time.Hour / 24f)) / rules.DaysPerYear);
        _sky.Show(colony);
        _temperature.Text = Texts.Temperature(colony);
        _temperature.TooltipText = Texts.TemperatureHint(colony);
        foreach (var (resource, item) in _stockItems)
        {
            item.Item.Visible = IsResourceShown(colony, resource);
            if (item.Item.Visible)
            {
                RefreshStockItem(colony, resource, item);
            }
        }

        for (var i = 0; i < _speedButtons.Count; i++)
        {
            _speedButtons[i].TooltipText = $"{SpeedNames[i]} ({KeyBindings.FirstNameOf(SpeedActions[i])})";
            if (_speedButtons[i].ButtonPressed != (i == speed))
            {
                _speedButtons[i].SetPressedNoSignal(i == speed);
                _speedButtons[i].QueueRedraw();
            }
        }
    }

    private static readonly string[] SpeedActions = ["time_pause", "time_normal", "time_fast", "time_fastest"];

    /// <summary>Água ou comida que falta ou acaba logo. O zero da chegada não conta: ainda não há onde guardar.</summary>
    internal static bool IsRunningShort(Colony colony, ResourceKind resource) =>
        (colony.Stock[resource] == 0 && colony.Mission != MissionStage.Landing && resource is ResourceKind.Water or ResourceKind.Food)
        || DaysLeft(colony, resource) <= ShortDays;

    private static int? DaysLeft(Colony colony, ResourceKind resource) =>
        colony.IsLedgerKnown && resource is ResourceKind.Water or ResourceKind.Food ? colony.DaysUntilEmpty(resource) : null;

    /// <summary>Tudo bem é só número e nível; o que está acabando ganha cor, sinal e prazo.</summary>
    private static void RefreshStockItem(Colony colony, ResourceKind resource, StockItem item)
    {
        var amount = colony.Stock[resource];
        var days = DaysLeft(colony, resource);
        var isShort = IsRunningShort(colony, resource);
        item.Amount.Text = isShort ? $"! {amount}" : $"{amount}";
        item.Amount.AddThemeColorOverride("font_color", isShort ? HudStyle.Warning : HudStyle.Text);
        item.Days.Visible = isShort && days is not null;
        item.Days.Text = days switch { 0 => "acaba hoje", 1 => "1 dia", _ => $"{days} dias" };

        // As peles são poucas; o nível delas não diz nada.
        item.Track.Visible = !item.Days.Visible && resource != ResourceKind.Hide;
        item.Level.Size = new Vector2(44 * Math.Clamp((float)amount / Math.Max(1, colony.StorageCapacity), 0, 1), 3);
        item.Item.TooltipText = $"{Texts.Name(resource)}: {amount} de {colony.StorageCapacity}"
            + (item.Days.Visible ? $". Nesse ritmo, {(days == 0 ? "acaba hoje" : $"dura {item.Days.Text}")}" : "")
            + (colony.IsLedgerKnown ? ". Clique para ver de onde veio e para onde foi" : "");
        item.Item.MouseDefaultCursorShape = colony.IsLedgerKnown ? CursorShape.PointingHand : CursorShape.Arrow;
    }
}
