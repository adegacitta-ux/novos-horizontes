using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Painéis do jogo. Mostra o estado e avisa quando o jogador pede algo.</summary>
public partial class GameHud : Control
{
    private const int VisibleEvents = 6;
    private const double ToastSeconds = 9;

    private readonly Label _clock = new() { Name = "Clock" };
    private readonly Label _stock = new();
    private readonly Label _alerts = new();
    private readonly Label _events = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _toast = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _cell = new() { Name = "CellInfo", HorizontalAlignment = HorizontalAlignment.Center };
    private readonly VBoxContainer _people = new();
    private readonly HBoxContainer _buildBar = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly List<Button> _speedButtons = [];
    private readonly Dictionary<BuildingKind, Button> _buildButtons = [];
    private readonly Label _dialogText = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(560, 0),
    };
    private readonly HBoxContainer _dialogButtons = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Button _demolish = CreateButton("Demolir", toggle: true);
    private PanelContainer _toastPanel = null!;
    private Control _dialog = null!;
    private GameEvent? _lastEvent;
    private double _toastLeft;

    public event Action<int>? SpeedChosen;

    public event Action<BuildingKind>? BuildChosen;

    public event Action? DemolishChosen;

    public event Action<int, Assignment>? AssignmentChosen;

    public event Action? SaveChosen;

    public event Action? LoadChosen;

    public bool IsDialogOpen => _dialog.Visible;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddTopBar();
        AddSidePanels();
        AddBottomBar();
        AddToast();
        AddDialog();
    }

    /// <summary>Prepara os painéis para outra partida.</summary>
    public void Show(Colony colony)
    {
        foreach (var child in _people.GetChildren())
        {
            _people.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var person in colony.People)
        {
            var row = new PersonRow(person);
            row.AssignmentChosen += (id, assignment) => AssignmentChosen?.Invoke(id, assignment);
            _people.AddChild(row);
        }

        _lastEvent = colony.Events.LastOrDefault();
        _toastLeft = 0;
        CloseDialog();
    }

    public void Refresh(Colony colony, int speed, BuildingKind? placing, bool demolishing, double delta)
    {
        _clock.Text = $"Dia {colony.Time.Day}   {colony.Time.Hour:00}:{colony.Time.Minute / 10 * 10:00}" +
            $"   {(colony.IsNight ? "Noite" : "Dia claro")}";
        _stock.Text = string.Join("     ", colony.Stock
            .Where(s => IsResourceShown(colony, s.Key))
            .Select(s => $"{Texts.Name(s.Key)} {s.Value}/{colony.StorageCapacity}"));
        for (var i = 0; i < _speedButtons.Count; i++)
        {
            _speedButtons[i].SetPressedNoSignal(i == speed);
        }

        foreach (var row in _people.GetChildren().OfType<PersonRow>())
        {
            row.Refresh(colony);
        }

        RefreshBuildBar(colony, placing, demolishing);
        RefreshReports(colony);

        _toastLeft -= delta;
        _toastPanel.Visible = _toastLeft > 0 && !IsDialogOpen;
    }

    public void ShowCell(string text) => _cell.Text = text;

    public void ShowToast(string text)
    {
        _toast.Text = text;
        _toastLeft = ToastSeconds;
    }

    /// <summary>Abre uma mensagem central com botões; ela fecha quando um deles é usado.</summary>
    public void ShowDialog(string text, params (string Text, Action Action)[] buttons)
    {
        CloseDialog();
        _dialogText.Text = text;
        foreach (var (label, action) in buttons)
        {
            var button = CreateButton(label);
            button.Pressed += () =>
            {
                CloseDialog();
                action();
            };
            _dialogButtons.AddChild(button);
        }

        _dialog.Visible = true;
    }

    private static bool IsResourceShown(Colony colony, ResourceKind resource) => resource switch
    {
        ResourceKind.Food => colony.IsNeedKnown(NeedKind.Food),
        ResourceKind.Wood => colony.IsAvailable(Assignment.Wood) || colony.Stock[resource] > 0,
        _ => true,
    };

    private void CloseDialog()
    {
        _dialog.Visible = false;
        foreach (var child in _dialogButtons.GetChildren())
        {
            _dialogButtons.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void RefreshBuildBar(Colony colony, BuildingKind? placing, bool demolishing)
    {
        foreach (var (kind, button) in _buildButtons)
        {
            var cost = colony.Rules.Buildings[kind].WoodCost;
            button.Visible = colony.IsAvailable(kind);
            button.Text = $"{Texts.Name(kind)} ({cost} madeira)";
            button.Disabled = colony.Stock[ResourceKind.Wood] < cost && placing != kind;
            button.SetPressedNoSignal(placing == kind);
        }

        _demolish.Visible = colony.Buildings.Count > 0;
        _demolish.SetPressedNoSignal(demolishing);
        _buildBar.Visible = _buildButtons.Values.Any(b => b.Visible);
    }

    private void RefreshReports(Colony colony)
    {
        var alerts = colony.GetAlerts();
        _alerts.Text = alerts.Count == 0
            ? "Tudo sob controle"
            : string.Join("\n", alerts.Select(a => (a.IsCritical ? "! " : "• ") + Texts.Describe(a, colony)));
        _alerts.Modulate = alerts.Any(a => a.IsCritical)
            ? new Color("ff8a75")
            : alerts.Count > 0 ? new Color("ffd98a") : new Color("a8e0a8");
        _events.Text = string.Join("\n", colony.Events
            .Where(e => e.Kind != EventKind.NodeDepleted || e.PersonId == colony.Founder.Id)
            .TakeLast(VisibleEvents)
            .Reverse()
            .Select(e => $"Dia {new GameTime(e.Minute).Day}: {Texts.Describe(e, colony)}"));

        var latest = colony.Events.LastOrDefault();
        if (latest is not null && !ReferenceEquals(latest, _lastEvent))
        {
            _lastEvent = latest;
            if (latest.Kind != EventKind.NodeDepleted)
            {
                ShowToast(Texts.Describe(latest, colony));
            }
        }
    }

    private void AddTopBar()
    {
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 18);
        bar.AddChild(_clock);
        var speeds = new HBoxContainer();
        string[] names = ["Pausa", "Normal", "Rápido", "Muito rápido"];
        for (var i = 0; i < names.Length; i++)
        {
            var speed = i;
            var button = CreateButton(names[i], toggle: true);
            button.Pressed += () => SpeedChosen?.Invoke(speed);
            _speedButtons.Add(button);
            speeds.AddChild(button);
        }

        bar.AddChild(speeds);
        _stock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _stock.HorizontalAlignment = HorizontalAlignment.Center;
        bar.AddChild(_stock);
        var save = CreateButton("Salvar");
        save.Pressed += () => SaveChosen?.Invoke();
        bar.AddChild(save);
        var load = CreateButton("Carregar");
        load.Pressed += () => LoadChosen?.Invoke();
        bar.AddChild(load);
        AddPanel(bar, LayoutPreset.TopWide);
    }

    private void AddSidePanels()
    {
        var group = AddPanel(_people, LayoutPreset.TopLeft);
        group.Position = new Vector2(12, 64);

        var reports = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0) };
        reports.AddChild(new Label { Text = "Situação" });
        reports.AddChild(_alerts);
        reports.AddChild(new HSeparator());
        reports.AddChild(new Label { Text = "Acontecimentos" });
        _events.CustomMinimumSize = new Vector2(290, 0);
        _events.AddThemeFontSizeOverride("font_size", 13);
        _alerts.AddThemeFontSizeOverride("font_size", 14);
        reports.AddChild(_events);
        var panel = AddPanel(reports, LayoutPreset.TopRight);
        panel.GrowHorizontal = GrowDirection.Begin;
        panel.OffsetTop = 64;
        panel.OffsetRight = -12;
    }

    private void AddBottomBar()
    {
        var box = new VBoxContainer();
        foreach (var kind in Enum.GetValues<BuildingKind>())
        {
            var button = CreateButton("", toggle: true);
            button.Pressed += () => BuildChosen?.Invoke(kind);
            _buildButtons[kind] = button;
            _buildBar.AddChild(button);
        }

        _demolish.Pressed += () => DemolishChosen?.Invoke();
        _buildBar.AddChild(_demolish);
        box.AddChild(_buildBar);
        box.AddChild(_cell);
        var help = new Label { Text = Texts.Help, HorizontalAlignment = HorizontalAlignment.Center };
        help.AddThemeFontSizeOverride("font_size", 12);
        help.Modulate = new Color(1, 1, 1, 0.7f);
        box.AddChild(help);
        var panel = AddPanel(box, LayoutPreset.CenterBottom);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Begin;
        panel.OffsetBottom = -10;
    }

    private void AddToast()
    {
        _toast.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _toast.CustomMinimumSize = new Vector2(420, 0);
        _toastPanel = AddPanel(_toast, LayoutPreset.CenterTop);
        _toastPanel.GrowHorizontal = GrowDirection.Both;
        _toastPanel.OffsetTop = 72;
        _toastPanel.MouseFilter = MouseFilterEnum.Ignore;
        _toastPanel.Visible = false;
    }

    private void AddDialog()
    {
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = CreatePanel();
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 18);
        box.AddChild(_dialogText);
        box.AddChild(_dialogButtons);
        panel.AddChild(box);
        center.AddChild(panel);
        _dialog = shade;
        _dialog.Visible = false;
    }

    private PanelContainer AddPanel(Control content, LayoutPreset preset)
    {
        var panel = CreatePanel();
        panel.AddChild(content);
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(preset);
        return panel;
    }

    private static PanelContainer CreatePanel()
    {
        var style = new StyleBoxFlat { BgColor = new Color(0.09f, 0.12f, 0.15f, 0.88f) };
        style.SetCornerRadiusAll(6);
        style.SetContentMarginAll(10);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    /// <summary>Sem foco, para o Espaço pausar o jogo em vez de repetir o último botão.</summary>
    private static Button CreateButton(string text, bool toggle = false)
    {
        var button = new Button { Text = text, ToggleMode = toggle, FocusMode = FocusModeEnum.None };
        button.AddThemeStyleboxOverride("normal", CreateButtonStyle(new Color("2c3a45")));
        button.AddThemeStyleboxOverride("hover", CreateButtonStyle(new Color("3b4d5b")));
        button.AddThemeStyleboxOverride("pressed", CreateButtonStyle(new Color("2f7d6b")));
        button.AddThemeStyleboxOverride("hover_pressed", CreateButtonStyle(new Color("38937e")));
        button.AddThemeStyleboxOverride("disabled", CreateButtonStyle(new Color("1d262d")));
        return button;
    }

    private static StyleBoxFlat CreateButtonStyle(Color color)
    {
        var style = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
        };
        style.SetCornerRadiusAll(4);
        return style;
    }
}
