using System;
using System.IO;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.Hud;
using NovosHorizontes.Presentation.Survival;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation;

/// <summary>Cena de entrada: avança a simulação e liga o jogador, o mundo e a interface.</summary>
public partial class Main : Node
{
    /// <summary>Limite por quadro, para uma travada não virar um salto no tempo.</summary>
    private const int MaxMinutesPerFrame = 20;

    private static readonly Color DayLight = Colors.White;
    private static readonly Color NightLight = new(0.45f, 0.5f, 0.78f);
    private static readonly Color CursorNormal = new(1f, 0.95f, 0.7f);
    private static readonly Color CursorAllowed = new(0.5f, 1f, 0.55f);
    private static readonly Color CursorDenied = new(1f, 0.4f, 0.35f);

    private GameData _data = null!;
    private Colony _colony = null!;
    private WorldView _world = null!;
    private ColonyView _view = null!;
    private CameraController _camera = null!;
    private CanvasModulate _light = null!;
    private GameHud _hud = null!;
    private double _pendingMinutes;
    private int _speed;
    private int _speedBeforePause = 1;
    private BuildingKind? _placing;
    private bool _demolishing;

    [Export(PropertyHint.File, "*.json")]
    public string ScenarioPath { get; set; } = "res://data/scenarios/first_landing.json";

    /// <summary>Minutos de jogo por segundo real em cada velocidade; a primeira é a pausa.</summary>
    [Export]
    public float[] Speeds { get; set; } = [0f, 6f, 18f, 60f];

    public override void _Ready()
    {
        _world = GetNode<WorldView>("World");
        _view = GetNode<ColonyView>("Colony");
        _camera = GetNode<CameraController>("Camera");
        _light = GetNode<CanvasModulate>("Light");
        _hud = GetNode<GameHud>("UI/Hud");

        _data = new GameData(ScenarioPath);
        _world.Render(_data.Map);
        _world.HoveredCellChanged += _ => RefreshCell();
        _camera.Frame(_world.Bounds);
        GD.Print($"Mapa carregado: {_data.Map.Width}x{_data.Map.Height}");

        _hud.SpeedChosen += SetSpeed;
        _hud.BuildChosen += kind => SelectTool(_placing == kind ? null : kind, demolish: false);
        _hud.DemolishChosen += () => SelectTool(null, !_demolishing);
        _hud.AssignmentChosen += (id, assignment) => Report(_colony.Assign(id, assignment));
        _hud.SaveChosen += Save;
        _hud.LoadChosen += Load;

        StartNewGame();
    }

    public override void _Process(double delta)
    {
        SteerFounder();
        AdvanceTime(delta);

        _view.Refresh((float)_pendingMinutes);
        _camera.Follow(_view.PositionOf(_colony.Founder), delta);
        _light.Color = LightAt(_colony.Time);
        RefreshCell();
        _hud.Refresh(_colony, _speed, _placing, _demolishing, delta);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_hud.IsDialogOpen)
        {
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.Left && _world.CellAtScreen(button.Position) is { } cell)
            {
                Click(cell);
            }
            else if (button.ButtonIndex == MouseButton.Right)
            {
                SelectTool(null, demolish: false);
            }
        }
        else if (@event.IsActionPressed("tool_cancel"))
        {
            SelectTool(null, demolish: false);
        }
        else if (@event.IsActionPressed("time_pause"))
        {
            SetSpeed(_speed == 0 ? _speedBeforePause : 0);
        }
        else if (@event.IsActionPressed("time_normal"))
        {
            SetSpeed(1);
        }
        else if (@event.IsActionPressed("time_fast"))
        {
            SetSpeed(2);
        }
        else if (@event.IsActionPressed("time_fastest"))
        {
            SetSpeed(3);
        }
        else if (@event.IsActionPressed("game_save"))
        {
            Save();
        }
        else if (@event.IsActionPressed("game_load"))
        {
            Load();
        }
    }

    private void StartNewGame()
    {
        Show(_data.NewGame());
        (string, Action) start = ("Começar", () => SetSpeed(1));
        if (_data.HasSave)
        {
            _hud.ShowDialog(Texts.Intro, start, ("Continuar partida salva", Load));
        }
        else
        {
            _hud.ShowDialog(Texts.Intro, start);
        }
    }

    private void Show(Colony colony)
    {
        _colony = colony;
        _pendingMinutes = 0;
        SetSpeed(0);
        _speedBeforePause = 1;
        SelectTool(null, demolish: false);
        _view.Show(colony, _world.ToWorld);
        _hud.Show(colony);
        _camera.Recenter();
        if (colony.IsOver)
        {
            ShowGameOver();
        }
    }

    private void AdvanceTime(double delta)
    {
        if (_colony.IsOver)
        {
            return;
        }

        _pendingMinutes += delta * Speeds[_speed];
        for (var i = 0; i < MaxMinutesPerFrame && _pendingMinutes >= 1; i++)
        {
            _pendingMinutes--;
            _colony.Tick();
        }

        _pendingMinutes = Math.Min(_pendingMinutes, 1);
        if (_colony.IsOver)
        {
            ShowGameOver();
        }
    }

    private void SteerFounder()
    {
        if (_hud.IsDialogOpen)
        {
            _colony.SteerFounder(0, 0);
            return;
        }

        // Na projeção isométrica, "para cima" na tela é a diagonal (-1, -1) da grade.
        var right = Mathf.RoundToInt(Input.GetAxis("move_left", "move_right"));
        var down = Mathf.RoundToInt(Input.GetAxis("move_up", "move_down"));
        if (right != 0 || down != 0)
        {
            _camera.Recenter();
        }

        _colony.SteerFounder(right + down, down - right);
    }

    private void Click(GridPosition cell)
    {
        if (_placing is { } kind)
        {
            var result = _colony.Place(kind, cell);
            Report(result);
            if (result == CommandResult.Ok)
            {
                // O fundador já vai trabalhar na obra que acabou de marcar.
                Report(_colony.UseBuildingWithFounder(_colony.BuildingAt(cell)!.Id));
                SelectTool(null, demolish: false);
            }
        }
        else if (_demolishing)
        {
            if (_colony.BuildingAt(cell) is { } target)
            {
                Report(_colony.Demolish(target.Id));
                SelectTool(null, demolish: false);
            }
        }
        else if (_colony.BuildingAt(cell) is { } building)
        {
            Report(_colony.UseBuildingWithFounder(building.Id));
        }
        else if (_colony.NodeAt(cell) is { } node)
        {
            Report(_colony.GatherWithFounder(node.Id));
        }
        else
        {
            Report(cell == _colony.Camp && _colony.Founder.Cargo is not null
                ? _colony.DepositWithFounder()
                : _colony.MoveFounder(cell));
        }
    }

    private void SelectTool(BuildingKind? placing, bool demolish)
    {
        _placing = placing;
        _demolishing = demolish;
    }

    private void SetSpeed(int speed)
    {
        if (_speed != 0)
        {
            _speedBeforePause = _speed;
        }

        _speed = speed;
    }

    private void RefreshCell()
    {
        var cell = _world.CellUnderMouse();
        if (cell is not { } position)
        {
            _hud.ShowCell("");
            return;
        }

        if (_placing is { } kind)
        {
            var problem = Texts.Describe(_colony.CanPlace(kind, position));
            _world.SetCursorColor(problem is null ? CursorAllowed : CursorDenied);
            _hud.ShowCell(problem ?? $"Clique para construir: {Texts.Name(kind).ToLowerInvariant()}");
        }
        else if (_demolishing)
        {
            var hasTarget = _colony.BuildingAt(position) is not null;
            _world.SetCursorColor(hasTarget ? CursorAllowed : CursorDenied);
            _hud.ShowCell("Clique em uma construção para demolir");
        }
        else
        {
            _world.SetCursorColor(CursorNormal);
            _hud.ShowCell(Texts.DescribeCell(_colony, position));
        }
    }

    private void Report(CommandResult result)
    {
        if (Texts.Describe(result) is { } problem)
        {
            _hud.ShowToast(problem);
        }
    }

    private void Save()
    {
        if (_colony.IsOver)
        {
            _hud.ShowToast("A partida terminou; não há o que salvar.");
            return;
        }

        try
        {
            _data.Save(_colony);
            _hud.ShowToast("Partida salva.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(error.Message);
            _hud.ShowToast("Não foi possível salvar a partida.");
        }
    }

    private void Load()
    {
        if (!_data.HasSave)
        {
            _hud.ShowToast("Ainda não há partida salva.");
            return;
        }

        try
        {
            Show(_data.Load());
            _hud.ShowToast("Partida carregada em pausa. Pressione Espaço para continuar.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            GD.PushWarning(error.Message);
            _hud.ShowToast("Não foi possível carregar a partida salva.");
        }
    }

    private void ShowGameOver()
    {
        SetSpeed(0);
        var lastEvent = _colony.Events[^1];
        var text = $"Fim da partida no dia {_colony.Time.Day}.\n\n{Texts.Describe(lastEvent, _colony)}\n\n" +
            "Sem o fundador, o grupo se dispersou.";
        (string, Action) restart = ("Recomeçar", StartNewGame);
        if (_data.HasSave)
        {
            _hud.ShowDialog(text, restart, ("Carregar partida salva", Load));
        }
        else
        {
            _hud.ShowDialog(text, restart);
        }
    }

    private Color LightAt(GameTime time)
    {
        // Uma hora de transição ao anoitecer e ao amanhecer.
        var hour = time.Hour + (time.Minute / 60f);
        var night = hour < 12
            ? 1f - Mathf.Clamp(hour - _colony.Rules.NightEndHour + 0.5f, 0f, 1f)
            : Mathf.Clamp(hour - _colony.Rules.NightStartHour + 0.5f, 0f, 1f);
        return DayLight.Lerp(NightLight, night);
    }
}
