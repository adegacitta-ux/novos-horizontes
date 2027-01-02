using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;
using NovosHorizontes.Presentation.Audio;
using NovosHorizontes.Presentation.Hud;
using NovosHorizontes.Presentation.Survival;
using NovosHorizontes.Presentation.Title;
using NovosHorizontes.Presentation.World;
using NovosHorizontes.Presentation.World3D;

namespace NovosHorizontes.Presentation;

/// <summary>Cena de entrada: avança a simulação e liga o jogador, o mundo e a interface.</summary>
public partial class Main : Node
{
    /// <summary>Limite por quadro, para uma travada não virar um salto no tempo.</summary>
    private const int MaxMinutesPerFrame = 20;

    /// <summary>Parte do dia em que o barco chega: de manhã, com o sol já alto.</summary>
    private const float ArrivalHour = 0.25f;

    /// <summary>A cena do barco chegando, de <see cref="Arrival"/>. Fica guardada: os quatro quadros já mostram o navio perdido e o grupo em terra.</summary>
    private static readonly bool ShowsBoatArrival = false;


    private static readonly Color DayLight = new(1f, 0.98f, 0.94f);
    private static readonly Color RainLight = new(0.62f, 0.67f, 0.74f);
    private static readonly Color LowSunLight = new(1f, 0.80f, 0.60f);
    private static readonly Color NightLight = new(0.17f, 0.21f, 0.36f);
    private static readonly Color CursorNormal = new(1f, 0.95f, 0.7f);
    private static readonly Color CursorAllowed = new(0.5f, 1f, 0.55f);
    private static readonly Color CursorDenied = new(1f, 0.4f, 0.35f);

    private GameData _data = null!;
    private Colony _colony = null!;
    private WorldView _world = null!;
    private ColonyView _view = null!;
    private CameraController _camera = null!;

    /// <summary>O mundo em 3D; só existe depois que o jogador o escolhe.</summary>
    private Stage3D? _stage;
    private WorldMap? _island;
    private CanvasModulate _light = null!;
    private Campfire _campfire = null!;
    private readonly List<Campfire> _torches = [];
    private Weather _weather = null!;
    private GameHud _hud = null!;
    private TitleScreen _title = null!;

    /// <summary>A história contada antes da chegada; os desenhos dela só ficam na memória enquanto ela passa.</summary>
    private OpeningStory? _story;
    private Speech _speech = null!;
    private Soundscape _sound = null!;
    private AudioSettings _audio = null!;
    private DisplaySettings _display = null!;
    private KeyBindings _keys = null!;
    private Arrival? _arrival;
    private double _pendingMinutes;

    /// <summary>O giro da câmera do 3D no quadro anterior.</summary>
    private float? _turnSeen;

    /// <summary>Minuto da última proposta de obra já avisada.</summary>
    private long _announcedProposal = -1;
    private int _speed;
    private int _speedBeforePause = 1;

    /// <summary>O lugar da velocidade mais rápida em <see cref="Speeds"/>.</summary>
    private const int Fastest = 3;

    /// <summary>Minutos calmos, depois de um susto, até a noite voltar a correr.</summary>
    private const int CalmMinutes = 60;

    /// <summary>Se foi o sono do fundador que acelerou o tempo.</summary>
    private bool _isSleepFast;
    private bool _wasAsleep;

    /// <summary>A velocidade de antes do sono, que volta quando o fundador levanta.</summary>
    private int _speedAwake = 1;

    /// <summary>O minuto a partir do qual a noite pode voltar a correr, e quantos estavam em perigo na última conferida.</summary>
    private long _calmFrom;
    private int _endangered;
    private BuildingKind? _placing;
    private bool _isChoosingCamp;
    private (GridPosition Cell, (int Sights, int Reveal) Known, string Text, bool IsAllowed)? _judgedCamp;
    private bool _demolishing;

    /// <summary>Velocidade a retomar quando o menu fechar.</summary>
    private int _speedBeforeMenu;

    /// <summary>Se há partida em andamento; no menu inicial, a ilha é só o fundo.</summary>
    private bool _isPlaying;
    private readonly SoundCues _cues = new() { Name = "SoundCues" };
    private readonly CameraPan _pan = new() { Name = "CameraPan" };

    /// <summary>Quanto o mouse precisa andar com o botão apertado para ser arraste, e não clique.</summary>
    private const float DragFrom = 6f;

    /// <summary>De perto o bastante para ver o fogo e as barracas, no 2D e no 3D.</summary>
    private const float ColdNightZoom = 2.1f;
    private const float ColdNightDistance = 15f;
    private float _coldNightHeight;
    private (bool Is3D, float Zoom)? _beforeColdNight;

    /// <summary>Quanto o mouse já andou desde que o jogador apertou o botão de arrastar sobre o mundo; nulo sem botão.</summary>
    private float? _dragged;
    private bool _isWorldVisible;

    /// <summary>Segundos entre o fim da partida e cada parte da despedida.</summary>
    private const double FireOutAfter = 3.5;
    private const double PageAfter = 7;
    private const double FarewellSeconds = 14;

    /// <summary>Até onde a câmera se afasta, no 2D e, em metros, no 3D.</summary>
    private const float EndingZoom = 0.85f;
    private const float EndingDistance = 46f;

    private double _sinceEnd;
    private bool _isEndingOpen;

    /// <summary>Espaço em que o jogador salvou ou de onde carregou esta partida.</summary>
    private string? _slot;

    /// <summary>O cenário das partidas novas, em <c>data/scenarios</c>. As gravadas voltam para o delas.</summary>
    [Export]
    public string NewGameScenario { get; set; } = "wide_island";

    /// <summary>Minutos de jogo por segundo real em cada velocidade; a primeira é a pausa.</summary>
    [Export]
    public float[] Speeds { get; set; } = [0f, 2f, 6f, 60f];

    public override void _Ready()
    {
        _world = GetNode<WorldView>("World");
        _view = GetNode<ColonyView>("Colony");
        Portrait.LookOf = _view.LookFor;
        HouseRow.HomeOf = _view.HomePictureOf;
        _camera = GetNode<CameraController>("Camera");
        _light = GetNode<CanvasModulate>("Light");
        _campfire = GetNode<Campfire>("Campfire");
        _weather = GetNode<Weather>("Sky/Weather");
        _hud = GetNode<GameHud>("UI/Hud");
        _title = GetNode<TitleScreen>("UI/Title");
        _speech = GetNode<Speech>("UI/Speech");

        var preferences = new Preferences();
        _audio = new AudioSettings(preferences);
        _display = new DisplaySettings(preferences, GetWindow());
        _keys = new KeyBindings(preferences);
        _hud.Hints = new Hints(preferences);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--mundo=", StringComparison.Ordinal)) is { } asked && int.TryParse(asked[8..], out var chosen))
        {
            _display.TryWorld(Math.Clamp(chosen, 0, DisplaySettings.WorldNames.Length - 1));
        }

        SetTextScale();
        _hud.RefreshKeys();
        _hud.SetColumns(preferences.Read("tela", "lista_aberta", false).AsBool(), preferences.Read("tela", "objetivo_aberto", false).AsBool());
        _hud.ColumnsChanged += (isPeopleOpen, isReportsOpen) => preferences.Write("tela", ("lista_aberta", isPeopleOpen), ("objetivo_aberto", isReportsOpen));
        _sound = GetNode<Soundscape>("Sound");
        _view.Sounded += (name, at) => _sound.PlayAt(name, at);
        _speech.Murmured += _sound.PlayAt;
        _cues.Locate = _view.OnScreen;
        _cues.Toward = place => (_sound.Hear(place) - _camera.Position).Normalized();
        _sound.Hear = HeardAt;
        _sound.Pointed += _cues.Point;
        _view.Alarmed += _cues.Point;
        _speech.AddSibling(_cues);
        _hud.Clicked += _sound.PlayClick;
        _hud.SoundChanged += ChangeSound;
        _hud.ShowSound(_audio.Music, _audio.Effects, _audio.IsMuted);

        _data = new GameData(NewGameScenario);
        _world.HoverChanged += _ => RefreshCell();
        _world.Finder = _view.ThingAt;
        _world.IsPickable = IsPickable;
        _view.SeenAt = _world.Veil.SeenAt;
        AddChild(_pan);

        _hud.SpeedChosen += ChooseSpeed;
        _hud.BuildChosen += kind => SelectTool(_placing == kind ? null : kind, demolish: false);
        _hud.ToolDropped += () => SelectTool(null, demolish: false);
        _hud.FounderChosen += ReturnToFounder;
        _hud.CampChosen += () => SelectCampTool(!_isChoosingCamp);
        _hud.FireChosen += () => Report(_colony.LightFireWithFounder());
        _hud.CraftChosen += kind => Report(_colony.Craft(kind));
        _hud.DemolishChosen += () => SelectTool(null, !_demolishing);
        _hud.PriorityChosen += (goal, level) => Report(_colony.SetPriority(goal, level));
        _hud.AssignmentChosen += (id, assignment) => Report(_colony.Assign(id, assignment));
        _hud.WageChosen += wage => Report(_colony.SetWage(wage));
        _hud.GoodChosen += good => Report(_colony.SetGood(good));
        _hud.SharingChosen += fromChest => Report(_colony.ShareWithAll(fromChest));
        _hud.BankErrandChosen += errand => Report(_colony.BankWithFounder(errand));
        _hud.ChestMoved += toBank => Report(_colony.MoveChest(toBank));
        _hud.SavingChosen += kind => Report(_colony.SaveFor(kind));
        _hud.ShareChosen += share => Report(_colony.ShareChores(share));
        _hud.WatchChosen += keeps => Report(_colony.KeepWatch(keeps));
        _hud.FeastChosen += () => Report(_colony.HoldFeast());
        _hud.CommandChosen += (thing, command) => Command(thing, command);
        _hud.StayChosen += () => Report(_colony.StayWithFounder());
        _hud.HelpChosen += () => Report(_colony.HelpWithFounder());
        _hud.FollowToggled += id => Report(_colony.ToggleFollow(id));
        _hud.FindChosen += id =>
        {
            if (_colony.FindPerson(id) is { } person)
            {
                ShowPlace(_view.PositionOf(person));
            }
        };
        _hud.PlaceChosen += place => ShowPlace(_world.ToWorld(place));
        _hud.MarriageChosen += AskMarriage;
        _hud.ProposalChosen += AskProposal;
        _hud.HeirChosen += id => Report(_colony.NameHeir(id));
        _hud.MenuChosen += () => OpenMenu(_hud.Menu.OpenPause);
        ConnectMenu(_hud.Menu);

        // Fechar a janela também salva antes.
        GetTree().AutoAcceptQuit = false;
        ShowTitle();
    }

    /// <summary>
    /// O coletor de memória solta imagens e texturas em outra linha de execução. Se ainda estiver nisso quando o Godot
    /// encerra, o jogo cai ao fechar; por isso, espera-se por ele aqui.
    /// </summary>
    public override void _ExitTree()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Quit();
        }
        else if (what == NotificationApplicationFocusOut && _isPlaying && _arrival is null && _speed > 0 && !_hud.IsBlocking && _display.PausesUnfocused)
        {
            // Quem foi atender alguém encontra a partida como deixou. O aviso de pausa diz como continuar.
            SetSpeed(0);
        }
    }

    public override void _Process(double delta)
    {
        if (_arrival is not null)
        {
            if (_story is not null)
            {
                AdvanceStory(_story, delta);
            }
            else
            {
                AdvanceArrival(_arrival, delta);
            }

            return;
        }

        if (_title.Visible)
        {
            // Só o mar se ouve, sob a música.
            _sound.Refresh(0f, 0f, 0f, false, _camera.Position, isArriving: true, delta);
            return;
        }

        AdvanceTime(delta);

        AskSuccession();
        AskDilemma();
        AskVow();
        AskVowTurn();
        AskTale();
        AskColdNight();
        FrameColdNight();
        _world.IsCursorEnabled = !_hud.IsDialogOpen;

        // No fim da partida o relógio para, mas a fumaça, o mar e o vento seguem.
        var flow = _speed == 0 && !_colony.IsOver ? 0 : delta;
        if (_colony.IsOver)
        {
            AdvanceEnding(delta);
        }

        _world.AdvanceVeil(delta);
        _view.Refresh((float)_pendingMinutes, flow);
        _speech.Refresh(_speed == 0 ? 0 : delta);
        _cues.Refresh(_speed == 0 ? 0 : delta);
        _world.ShowTrails(_colony);
        _world.ShowPlants(_view.Landscape);
        PanCamera(delta);
        Follow(_view.PositionOf(_colony.Founder), delta);
        var night = NightAt(_colony.Time);
        _weather.Refresh(_colony, _world, flow);
        var hour = _colony.Time.Hour + (_colony.Time.Minute / 60f);
        var day = Mathf.Clamp(Mathf.InverseLerp(_colony.Rules.NightEndHour, _colony.Rules.NightStartHour, hour), 0f, 1f);
        _view.SetLight(day, night, _weather.Strength);

        // Sol baixo, de manhã cedo e no fim da tarde, deixa a luz dourada.
        var lowSun = Mathf.Pow(Mathf.Abs((2f * day) - 1f), 3f) * 0.75f;
        _light.Color = DayLight.Lerp(LowSunLight, lowSun).Lerp(RainLight, _weather.Strength).Lerp(NightLight, night);
        _campfire.Position = _world.ToWorld(_colony.Camp) + new Vector2(0, -8);
        _campfire.Refresh(_colony.IsFireLit ? night * (_colony.IsFireHigh ? 1.45f : 1f) : _colony.IsFireBuilt ? night * 0.12f : 0f, _weather.Snow, delta);
        RefreshTorches(night, delta);
        var marker = _isPlaying ? MarkerFor(Guide.Next(_colony)) : null;
        _view.AdvanceOrder(delta);
        _view.SetMarker(marker is { } tip ? tip.Ground - new Vector2(0, tip.Height) : null, delta);
        RefreshCell();
        if (Is3D)
        {
            _stage!.Refresh(day, night, _weather.Strength, _weather.Autumn, _weather.Snow, _weather.IsSnow, marker, flow);

            // Só o jogador gira a câmera, com as teclas, os botões ou o mouse.
            if (_turnSeen is { } seen && !Mathf.IsEqualApprox(seen, _stage.Camera.Turn))
            {
                _hud.Hints.Learn(HintKind.Turn);
            }

            _turnSeen = _stage.Camera.Turn;
        }

        if (_colony.IsOver)
        {
            _hud.RefreshEnding(delta);
        }
        else
        {
            _hud.Refresh(_colony, _speed, _placing, _demolishing, _isChoosingCamp, delta);
        }

        _view.Selected = _hud.Selected;
        _sound.Refresh(night, _weather.Strength, _weather.Snow, _weather.IsSnow, _camera.Position, isArriving: false, delta);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("sound_mute"))
        {
            ChangeSound(_audio.Music, _audio.Effects, !_audio.IsMuted);
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("display_fullscreen"))
        {
            _display.SetFullscreen(!_display.IsFullscreen);
            _hud.Menu.RefreshOptions();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_hud.Menu.Visible)
        {
            if (@event.IsActionPressed("tool_cancel"))
            {
                _hud.Menu.GoBack();
            }

            return;
        }

        if (_hud.IsDialogOpen)
        {
            if (@event.IsActionPressed("tool_cancel"))
            {
                if (!_hud.LeaveKeyboard())
                {
                    OpenMenu(_hud.Menu.OpenPause);
                }
            }
            else if (@event.IsActionPressed("time_pause") || @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
            {
                _hud.ContinueDialog();
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (_isPlaying && _colony.IsOver)
        {
            if (@event.IsActionPressed("tool_cancel") && !_hud.Ending.GoBack() && !_hud.LeaveKeyboard())
            {
                OpenMenu(_hud.Menu.OpenPause);
            }
            else if (!_isEndingOpen && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } or InputEventKey { Pressed: true, Echo: false })
            {
                // Quem já viu ou tem pressa vai direto à página.
                _sinceEnd = Math.Max(_sinceEnd, PageAfter);
            }

            return;
        }

        if (_arrival is not null)
        {
            if (_story is not null)
            {
                AnswerStory(_story, @event);
            }
            else if (@event is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false })
            {
                FinishArrival();
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (Drag(@event))
        {
            return;
        }

        if (@event.IsActionPressed("camera_zoom_in") || @event.IsActionPressed("camera_zoom_out"))
        {
            // Quem aproxima é a câmera; aqui só se anota que o jogador já sabe.
            _hud.Hints.Learn(HintKind.Zoom);
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } button)
        {
            if (_world.PickAtScreen(button.Position) is { } pick)
            {
                Click(pick);
            }
        }
        else if (@event.IsActionPressed("tool_cancel"))
        {
            // Uma coisa por vez: larga a ferramenta, fecha o painel, tira o destaque e, sem nada disso, abre o menu.
            if (IsUsingTool)
            {
                SelectTool(null, demolish: false);
            }
            else if (!_hud.ClosePanel() && !_hud.ClearSelection() && !_hud.LeaveKeyboard())
            {
                OpenMenu(_hud.Menu.OpenPause);
            }
        }
        else if (@event.IsActionPressed("camera_home"))
        {
            ReturnToFounder();
        }
        else if (@event.IsActionPressed("camera_camp"))
        {
            ShowPlace(_world.ToWorld(_colony.Camp));
        }
        else if (@event.IsActionPressed("columns_toggle"))
        {
            _hud.ToggleColumns();
        }
        else if (@event.IsActionPressed("time_pause"))
        {
            SetSpeed(_speed == 0 ? _speedBeforePause : 0);
            _hud.Hints.Learn(HintKind.Time);
        }
        else if (@event.IsActionPressed("time_normal"))
        {
            ChooseSpeed(1);
        }
        else if (@event.IsActionPressed("time_fast"))
        {
            ChooseSpeed(2);
        }
        else if (@event.IsActionPressed("time_fastest"))
        {
            ChooseSpeed(3);
        }
        else if (@event.IsActionPressed("game_save"))
        {
            QuickSave();
        }
        else if (@event.IsActionPressed("game_load"))
        {
            OpenMenu(_hud.Menu.OpenLoad);
        }
    }

    private void ConnectMenu(MenuScreen menu)
    {
        menu.Saves = () => _data.Saves;
        menu.DescribeSave = _data.Describe;
        menu.Summarize = _data.Summarize;
        menu.ItemSelected += _sound.PlaySelect;
        menu.Display = _display;
        menu.Resumed += () =>
        {
            SetSpeed(_speedBeforeMenu);
        };
        menu.NewGameChosen += StartNewGame;
        menu.SaveChosen += slot =>
        {
            if (Save(slot))
            {
                menu.Close();
                SetSpeed(_speedBeforeMenu);
            }
        };
        menu.LoadChosen += LoadFromMenu;
        menu.Families = () => _data.Families;
        menu.DescribeFamily = _data.DescribeFamily;
        menu.FamilyChosen += name => Load(name, out _);
        menu.IsStoryOver = () => _isPlaying && _colony.IsOver;
        _hud.Ending.NewFamilyChosen += () => OpenMenu(menu.OpenNewGame);
        _hud.Ending.LoadChosen += () => OpenMenu(menu.OpenLoad);
        _hud.Ending.TitleChosen += ShowTitle;
        _hud.Ending.PlaceChosen += place => ShowPlace(_world.ToWorld(place));
        menu.TitleChosen += () => LeaveGame(ShowTitle, "Voltar ao menu inicial");
        menu.QuitChosen += Quit;
        menu.FullscreenChosen += _display.SetFullscreen;
        menu.EdgePanChosen += _display.SetEdgePan;
        menu.LessMotionChosen += _display.SetLessMotion;
        menu.UnfocusedPauseChosen += _display.SetPausesUnfocused;
        menu.Keys = _keys;
        menu.KeysChanged += _hud.RefreshKeys;
        menu.HintsRestarted += _hud.Hints.Restart;
        menu.TextSizeChosen += size =>
        {
            _display.SetTextSize(size);
            SetTextScale();
        };
        menu.WorldChosen += world =>
        {
            _display.SetWorld(world);
            ApplyWorld();
        };
    }

    private void SetTextScale()
    {
        _hud.SetScale(_display.Scale);
        _speech.TextScale = _display.Scale;
        _cues.TextScale = _display.Scale;
    }

    /// <summary>Tela de abertura. Uma partida nova fica parada por trás, sem ser desenhada.</summary>
    private void ShowTitle()
    {
        Show(_data.NewGame());
        _isPlaying = false;
        SetWorldVisible(false);
        _title.Open();
        _hud.SetTitleMode(true);
        _hud.Menu.OpenTitle();
        _sound.PlayTitle();
    }

    private void SetWorldVisible(bool isVisible)
    {
        _speech.Visible = isVisible;
        _isWorldVisible = isVisible;
        ApplyWorld();
    }

    /// <summary>Desenha a ilha desta partida, se ainda não é a que está na tela.</summary>
    private void ShowIsland(Colony colony)
    {
        if (_data.MapOf(colony) is var map && map != _island)
        {
            _island = map;
            _world.Render(map, _data.HillsOf(colony));
            _camera.Frame(_world.Bounds);
            _stage?.TearDown();
            _stage = null;
            GD.Print($"Mapa carregado: {map.Width}x{map.Height}");
        }

        _world.ShowVeil(colony);
    }

    /// <summary>Se quem aparece é o mundo em 3D.</summary>
    private bool Is3D => _isWorldVisible && _display.World > 0;

    /// <summary>Mostra o mundo do jeito que o jogador escolheu. O 3D só é montado na primeira vez.</summary>
    private void ApplyWorld()
    {
        if (Is3D && _stage is null)
        {
            _stage = new Stage3D { Name = "Stage" };
            AddChild(_stage);
            _stage.Build(_island!, _world, _view, GetNode("UI"));
            _stage.Show(_colony);
            _stage.JumpTo(_camera.Position);
        }

        GetViewport().Disable3D = !Is3D;
        _weather.IsFlat = !Is3D;
        _stage?.SetOn(Is3D);
        if (Is3D)
        {
            _stage!.SetQuality(_display.World - 1);
        }

        foreach (var flat in new CanvasItem[] { _world, _view, GetNode<CanvasItem>("Shadows"), _light })
        {
            flat.Visible = _isWorldVisible && !Is3D;
        }

        _camera.SetProcessUnhandledInput(!Is3D);
        _hud.ShowTurning(Is3D);
    }

    /// <summary>Com as teclas, ou com o mouse encostado na borda da tela, a câmera passeia, também em pausa.</summary>
    private void PanCamera(double delta)
    {
        if (_isPlaying && !_hud.Menu.Visible && _pan.Read(_display.HasEdgePan, _hud.AreArrowsBusy, delta) is var way && way != Vector2.Zero)
        {
            PanBy(way);

            // A borda da tela também leva a câmera, mas às vezes sem querer.
            if (Input.GetVector("camera_left", "camera_right", "camera_up", "camera_down") != Vector2.Zero)
            {
                _hud.Hints.Learn(HintKind.Pan);
            }
        }
    }

    /// <summary>Anda com a câmera um tanto, em pontos da tela; ela fica ali até o jogador pedir para voltar ao fundador.</summary>
    private void PanBy(Vector2 pixels)
    {
        if (Is3D)
        {
            _stage!.Camera.Pan(pixels);
        }
        else
        {
            _camera.Pan(pixels);
        }
    }

    /// <summary>
    /// O botão direito arrasta a câmera e, se o mouse não sair do lugar, larga a ferramenta. No 2D, que não gira, o do meio
    /// também arrasta. Verdadeiro se o evento era disso.
    /// </summary>
    private bool Drag(InputEvent @event)
    {
        var isRight = @event.IsAction("camera_drag");
        if (@event is InputEventMouseButton { Pressed: true } && (isRight || (!Is3D && @event.IsAction("camera_orbit"))))
        {
            _dragged = 0f;
            return true;
        }

        if (@event is InputEventMouseButton && isRight && _dragged is { } moved)
        {
            _dragged = null;
            if (moved < DragFrom)
            {
                SelectTool(null, demolish: false);
            }

            return true;
        }

        if (@event is not InputEventMouseMotion motion || _dragged is not { } soFar
            || !(Input.IsActionPressed("camera_drag") || (!Is3D && Input.IsActionPressed("camera_orbit"))))
        {
            return false;
        }

        _dragged = soFar + motion.Relative.Length();
        if (_dragged >= DragFrom)
        {
            PanBy(-motion.Relative);
            _hud.Hints.Learn(HintKind.Pan);
        }

        return true;
    }

    /// <summary>
    /// Onde um lugar fica para quem ouve. Os lados do som seguem o plano do 2D; com a câmera do 3D girada, o mapa gira em
    /// volta de quem ouve, para o som vir do lado em que a coisa aparece.
    /// </summary>
    private Vector2 HeardAt(Vector2 place)
    {
        if (!Is3D)
        {
            return place;
        }

        var ground = (place - _camera.Position) * new Vector2(1f, 2f);
        return _camera.Position + (ground.Rotated(Mathf.DegToRad(_stage!.Camera.Turn - 45f)) * new Vector2(1f, 0.5f));
    }

    /// <summary>Acompanha um lugar. A câmera do 2D vai junto com a do 3D, porque é dela que se ouve.</summary>
    private void Follow(Vector2 place, double delta)
    {
        if (Is3D)
        {
            _stage!.Follow(place, delta);
            _camera.JumpTo(_stage.Listener);
        }
        else
        {
            _camera.Follow(place, delta);
        }
    }

    private void OpenMenu(Action page)
    {
        if (!_isPlaying || _hud.Menu.Visible)
        {
            return;
        }

        _speedBeforeMenu = _speed;
        SetSpeed(0);
        page();
    }

    private void LoadFromMenu(string name)
    {
        void Open()
        {
            if (!Load(name, out var isBackup))
            {
                return;
            }

            _hud.ShowToast($"Partida carregada em pausa. Pressione {KeyBindings.NameOf("time_pause")} para continuar.");
            if (isBackup && !_colony.IsOver)
            {
                _hud.ShowDialog(Texts.BackupOpened(_colony), ("Entendi", () => { }));
            }
        }

        LeaveGame(Open, "Carregar");
    }

    private void Quit() => LeaveGame(() => GetTree().Quit(), "Sair do jogo");

    /// <summary>Salva a partida atual e segue; se não conseguir salvar, pergunta antes de perder o progresso.</summary>
    private void LeaveGame(Action leave, string action)
    {
        if (!_isPlaying || _colony.IsOver || AutoSave())
        {
            leave();
            return;
        }

        OpenMenu(_hud.Menu.OpenPause);
        _hud.Menu.Confirm(
            "Não foi possível salvar a partida. Se continuar, você perde o que fez desde o último salvamento.",
            $"{action} sem salvar", leave);
    }

    private void StartNewGame(FounderChoice founder)
    {
        Show(_data.NewGame(founder));
        _slot = null;
        _arrival = new Arrival(_data.MapOf(_colony), _data.ArrivalOf(_colony), _colony.People.Select(p => p.Position), _world.ToWorld);
        _view.Arrival = _arrival;
        _world.IsCursorEnabled = false;
        _light.Color = DayLight;
        _campfire.Refresh(0f, 0f, 0);
        JumpTo(_arrival.Boat);
        _hud.StartArrival();
        _hud.Narration.SkipRequested -= SkipOpening;
        _hud.Narration.SkipRequested += SkipOpening;

        // A história vem antes, com a ilha já pronta por trás, sem ser desenhada.
        SetWorldVisible(false);
        _story = new OpeningStory();
        _story.Sounded += _sound.PlayStory;
        _title.AddSibling(_story);
        _story.Open(Texts.OpeningFrames(_colony));
        _sound.StartStory();
    }

    private void AdvanceStory(OpeningStory story, double delta)
    {
        story.Advance(delta);
        if (!story.IsTelling)
        {
            StartLanding();
            if (!ShowsBoatArrival)
            {
                FinishArrival();
            }

            return;
        }

        _hud.Narration.Tell(story.Text, story.Elapsed, story.Level, story.IsDark, Texts.SkipScene);
        _sound.RefreshStory(story.Mood, delta);
    }

    /// <summary>Um clique, Espaço ou Enter passa para a cena seguinte; Esc pula a história e a chegada.</summary>
    private void AnswerStory(OpeningStory story, InputEvent @event)
    {
        if (@event.IsActionPressed("tool_cancel"))
        {
            StartLanding();
            FinishArrival();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            or InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Space or Key.Enter or Key.KpEnter })
        {
            story.Next();
            GetViewport().SetInputAsHandled();
        }
    }

    private void CloseStory()
    {
        _story?.QueueFree();
        _story = null;
    }

    /// <summary>Da última cena para a ilha, no mundo que o jogador escolheu.</summary>
    private void StartLanding()
    {
        CloseStory();
        SetWorldVisible(true);
        JumpTo(ShowsBoatArrival ? _arrival!.Boat : _world.ToWorld(_colony.Founder.Position));
        _sound.PlayArrival();
    }

    private void AdvanceArrival(Arrival arrival, double delta)
    {
        var wasSailing = arrival.IsSailing;
        arrival.Advance(delta);
        if (wasSailing && !arrival.IsSailing)
        {
            _sound.PlayCrash();
        }

        _world.AdvanceVeil(delta, arrival.Boat);
        _view.Refresh(0f, delta);
        Follow(arrival.CameraFocus, delta);
        if (Is3D)
        {
            _stage!.Refresh(ArrivalHour, 0f, 0f, 0f, 0f, false, null, delta);
        }

        _hud.Narration.Tell(Texts.Opening(_colony)[^1], arrival.Elapsed, 1f, isCentered: false, Texts.SkipArrival);
        _sound.Refresh(0f, 0f, 0f, false, _camera.Position, isArriving: true, delta);
        if (arrival.IsFinished(_colony.People.Count))
        {
            FinishArrival();
        }
    }

    private void SkipOpening()
    {
        if (_arrival is null)
        {
            return;
        }

        StartLanding();
        FinishArrival();
    }

    private void FinishArrival()
    {
        _arrival = null;
        _view.Arrival = null;
        _world.IsCursorEnabled = true;
        _hud.FinishArrival();
        _hud.ShowDialog(Texts.IntroFor(_colony), ("Começar", () => SetSpeed(1)));
    }

    private void Show(Colony colony)
    {
        _arrival = null;
        _view.Arrival = null;
        _world.IsCursorEnabled = true;
        _hud.Menu.Close();
        _hud.FinishArrival();
        _title.Close();
        CloseStory();
        _colony = colony;
        _announcedProposal = -1;
        ShowIsland(colony);
        SetWorldVisible(true);
        _isPlaying = true;
        _pendingMinutes = 0;
        SetSpeed(0);
        _speedBeforePause = 1;
        (_isSleepFast, _wasAsleep) = (false, colony.IsFounderAsleep);
        SelectTool(null, demolish: false);
        _view.LandAt = _world.LandAt;
        _view.Show(colony, _data.ArrivalOf(colony), _data.CastOf(colony), _data.HillsOf(colony), _world.ToWorld);
        _speech.Show(colony, _view);
        _world.ShowTrails(colony);
        _weather.Show(colony, _world);
        _sound.Show(colony, _world.ToWorld);
        _cues.Clear();
        _hud.Show(colony);
        _stage?.Show(colony);
        JumpTo(_world.ToWorld(colony.Founder.Position));
        _view.SailedMinutes = 0;
        if (colony.IsOver)
        {
            StartEnding(FarewellSeconds);
        }
    }

    private void JumpTo(Vector2 place)
    {
        _camera.JumpTo(place);
        _stage?.JumpTo(place);
    }

    /// <summary>Volta a acompanhar o fundador, aos poucos.</summary>
    private void Recenter()
    {
        _camera.Recenter();
        _stage?.Camera.Recenter();
    }

    /// <summary>O jogador pediu a câmera de volta ao fundador.</summary>
    private void ReturnToFounder()
    {
        Recenter();
        _hud.Hints.Learn(HintKind.Home);
    }

    /// <summary>Desliza até um lugar que o jogador pediu para ver e fica nele até ele pedir para voltar ao fundador.</summary>
    private void ShowPlace(Vector2 place)
    {
        _camera.ShowPlace(place);
        _stage?.ShowPlace(place);
    }

    private void AdvanceTime(double delta)
    {
        if (_colony.IsOver || !_isPlaying || _hud.Menu.Visible)
        {
            return;
        }

        _pendingMinutes += delta * Speeds[_speed];
        for (var i = 0; i < MaxMinutesPerFrame && _pendingMinutes >= 1; i++)
        {
            _pendingMinutes--;
            var (wasSettlement, hadVisitors) = (_colony.IsSettlement, _colony.Visitors.Count > 0);
            var wasLivestockKnown = _colony.IsLivestockKnown;
            var (wasTrustKnown, wasRooted) = (_colony.IsTrustKnown, _colony.IsRooted);
            var lastEvent = _colony.Events.LastOrDefault();
            _colony.Tick();
            var isWorthSeeing = FollowSleep(lastEvent);
            if (_colony.PendingSuccession is not null)
            {
                break;
            }

            // Antes dos avisos, para a manhã de uma novidade também ficar salva.
            if (_colony.Time is { Minute: 0 } && _colony.Time.Hour == _colony.Rules.NightEndHour)
            {
                AutoSave();
            }

            AnnounceNews(lastEvent);
            AnnounceProposal();
            if (PresentFarewell(lastEvent))
            {
                break;
            }

            // A dez vezes, o que resta deste quadro passaria por cima do que acabou de acontecer.
            if (isWorthSeeing)
            {
                _pendingMinutes = 0;
            }

            if (_colony.IsSettlement && !wasSettlement)
            {
                Announce("O acampamento virou um assentamento", Texts.SettlementIntro(_colony), "Ver prioridades", _hud.OpenPriorities);
            }

            if (_colony.IsLivestockKnown && !wasLivestockKnown)
            {
                Announce(
                    "Há galinhas soltas na mata", Texts.LivestockIntro(_colony.Rules.Livestock[AnimalKind.Hen]), "Marcar o galinheiro",
                    () => SelectTool(BuildingKind.HenHouse, demolish: false));
            }

            if (_colony.IsTrustKnown && !wasTrustKnown)
            {
                Announce("As pessoas já sabem se confiam em você", Texts.TrustIntro(_colony), "Abrir a crônica", _hud.OpenChronicle);
            }

            if (_colony.IsRooted && !wasRooted)
            {
                Announce("A vila criou raízes", Texts.RootedText(_colony), "Ver a crônica", _hud.OpenChronicle);
            }

            if (!hadVisitors && _colony.IsFirstVisit)
            {
                var visitor = _colony.Visitors[0];
                Announce("Os primeiros visitantes desembarcaram", Texts.VisitIntro(_colony), $"Ver {visitor.Name}", () => _hud.OpenPerson(visitor.Id));
            }

            if (_colony.Time is { Minute: 0 } && _colony.Time.Hour == _colony.Rules.NightEndHour && _colony.Time.Day > 1
                && (_colony.Time.Day - 1) % _colony.Rules.DaysPerYear == 0)
            {
                var year = Story.WholeYears(_colony);
                _hud.ShowNotice(Texts.YearNotice(year), "Abrir", () => _hud.OpenYear(year));
            }
        }

        _pendingMinutes = Math.Min(_pendingMinutes, 1);
        if (_colony.IsOver)
        {
            EndStory();
        }
    }

    /// <summary>Para o tempo e conta uma novidade grande, com um atalho para o lugar em que ela aparece.</summary>
    private void Present(string text, string shortcut, Action open)
    {
        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        _hud.ShowDialog(
            text,
            (shortcut, () =>
            {
                open();
                SetSpeed(speed);
            }
        ),
            ("Continuar", () => SetSpeed(speed)));
    }

    /// <summary>Para o tempo e mostra o dilema que espera uma escolha.</summary>
    private void AskDilemma()
    {
        if (_colony.PendingDilemma is not { } dilemma || _hud.IsBlocking || _colony.IsOver)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        _hud.ShowDialog(
            Texts.Describe(dilemma, _colony) + (Texts.VowAtStake(dilemma, _colony) is { } stake ? $"\n\n{stake}" : ""),
            [.. Colony.ChoicesOf(dilemma)
                .Where(c => _colony.CanDecide(c) == CommandResult.Ok)
                .Select(c => (Texts.Name(c), (Action)(() =>
                {
                    Report(_colony.Decide(c));
                    SetSpeed(speed);
                })))]);
    }

    /// <summary>Com a ordem dada, quem lidera vai junto.</summary>
    private void BreakWreck()
    {
        var result = _colony.BreakWreck();
        Report(result == CommandResult.Ok ? _colony.GatherWithFounder(_colony.Wreck!.Id) : result);
    }

    /// <summary>Junto do fogo, a vila escolhe o que promete a quem vem depois.</summary>
    private void AskVow()
    {
        if (!_colony.IsVowDue || _colony.PendingDilemma is not null || _hud.IsBlocking || _colony.IsOver)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        _hud.ShowDialog(
            Texts.VowQuestion(_colony),
            [.. _colony.VowOptions.Select(v => (Texts.Name(v), Choose(v))), ("Ainda não", Choose(null))]);

        Action Choose(VowKind? vow) => () =>
        {
            Report(_colony.MakeVow(vow));
            SetSpeed(speed);
        };
    }

    /// <summary>Junto do fogo, quem herdou diz o que faz com a promessa que recebeu.</summary>
    private void AskVowTurn()
    {
        if (_colony.IsVowTurnDue)
        {
            AskByTheFire(() => Texts.VowTurnQuestion(_colony), [.. _colony.VowTurnOptions.Select(t => (Texts.Name(t), (Func<CommandResult>)(() => _colony.AnswerVow(t))))]);
        }
    }

    /// <summary>Uma criança pergunta de onde a família veio, e todos param para ouvir a resposta.</summary>
    private void AskTale()
    {
        if (_colony is { IsTaleDue: true, ChildWhoAsks: not null })
        {
            AskByTheFire(
                () => Texts.TaleQuestion(_colony),
                [
                    (Texts.Name(TaleKind.Truth), () => _colony.TellTale(TaleKind.Truth)),
                    (Texts.Name(TaleKind.Pretty), () => _colony.TellTale(TaleKind.Pretty)),
                    ("Ainda não", () => _colony.TellTale(null)),
                ]);
        }
    }

    /// <summary>Para o tempo e faz uma pergunta da noite, se nada mais espera resposta.</summary>
    private void AskByTheFire(Func<string> question, IReadOnlyList<(string Text, Func<CommandResult> Answer)> answers)
    {
        if (_colony.PendingDilemma is not null || _hud.IsBlocking || _colony.IsOver)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        _hud.ShowDialog(question(), [.. answers.Select(a => (a.Text, (Action)(() =>
        {
            Report(a.Answer());
            SetSpeed(speed);
        })))]);
    }

    /// <summary>Na noite mais fria a câmera chega perto do fogo, e a vila mostra o que tem. Só há escolha se faltar algo.</summary>
    private void AskColdNight()
    {
        if (!_colony.IsColdNightDue || _colony.ColdNight is not { } night || _colony.PendingDilemma is not null || _hud.IsBlocking || _colony.IsOver)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        SelectTool(null, demolish: false);

        // Abrir de novo a partida com a pergunta na tela não pode trocar a aproximação que o jogador tinha.
        if (_beforeColdNight is not { } known || known.Is3D != Is3D)
        {
            _beforeColdNight = (Is3D, Is3D ? _stage!.Camera.Distance : _camera.Zoom.X);
        }

        ZoomTo(Is3D ? ColdNightDistance : ColdNightZoom);
        var options = _colony.ColdNightOptions;
        _hud.ShowColdNight(_colony, night, _view.LookFor,
            options.Count == 0 ? [("Continuar", Choose(ColdNightChoice.AsWeAre))] : [.. options.Select(o => (Texts.Name(o, _colony), Choose(o)))]);

        Action Choose(ColdNightChoice choice) => () =>
        {
            Report(_colony.FaceColdNight(choice));
            Recenter();
            SetSpeed(speed);
        };
    }

    /// <summary>O fogo fica no meio do que sobra acima do painel, com qualquer tamanho de texto.</summary>
    private void FrameColdNight()
    {
        if (_hud.ColdNightHeight != _coldNightHeight)
        {
            _coldNightHeight = _hud.ColdNightHeight;
            if (_coldNightHeight > 0f)
            {
                var below = _coldNightHeight / 2f;
                ShowPlace(_world.ToWorld(_colony.Camp) + new Vector2(0, Is3D ? below * 0.33f : below / ColdNightZoom));
            }
            else if (_beforeColdNight is { } before)
            {
                _beforeColdNight = null;
                if (before.Is3D == Is3D)
                {
                    ZoomTo(before.Zoom);
                }
            }
        }
    }

    private void ZoomTo(float zoom)
    {
        if (Is3D)
        {
            _stage!.Camera.ZoomTo(zoom);
        }
        else
        {
            _camera.ZoomTo(zoom);
        }
    }

    /// <summary>O fim de quem lidera está perto: é a hora de decidir quem continua. Falso se não foi agora.</summary>
    private bool PresentFarewell(GameEvent? lastEvent)
    {
        var leader = _colony.Founder;
        if (!EventsSince(lastEvent).Any(e => e.Kind == EventKind.FarewellNear && e.PersonId == leader.Id))
        {
            return false;
        }

        var heir = _colony.Heir ?? _colony.People.FirstOrDefault(p => _colony.CanNameHeir(p.Id) == CommandResult.Ok);
        Present(Texts.FarewellText(_colony), heir is null ? "Abrir a crônica" : $"Ver {heir.Name}", () =>
        {
            if (heir is null)
            {
                _hud.OpenChronicle();
            }
            else
            {
                _hud.OpenPerson(heir.Id);
            }
        });
        return true;
    }

    private IEnumerable<GameEvent> EventsSince(GameEvent? last) => _colony.Events.Reverse().TakeWhile(e => !ReferenceEquals(e, last)).Reverse();

    /// <summary>Um aviso discreto para cada novidade deste minuto. O tempo segue, e o jogador lê quando quiser.</summary>
    private void AnnounceNews(GameEvent? lastEvent)
    {
        foreach (var news in EventsSince(lastEvent))
        {
            var person = news.PersonId is { } id ? _colony.FindPerson(id) : null;
            switch (news.Kind)
            {
                case EventKind.FirstNightOver when _colony.FirstNight is { } night:
                    Announce("A primeira noite passou", Texts.FirstMorning(_colony, night), "Ver a crônica", _hud.OpenChronicle);
                    break;
                case EventKind.StoryTold when person is not null:
                    Announce($"{person.Name} contou de onde veio", Texts.StoryText(_colony, person), $"Ver {person.Name}", () => _hud.OpenPerson(person.Id));
                    break;
                case EventKind.Discovered when _colony.Known(news.Discovery!.Value) is { } found:
                    Announce(
                        Texts.DiscoveryNotice(found, _colony), Texts.DiscoveryText(found, _colony), found.IsTold ? "Ver a crônica" : "Ver o lugar",
                        () =>
                        {
                            if (found.IsTold)
                            {
                                _hud.OpenChronicle();
                            }
                            else
                            {
                                ShowPlace(_world.ToWorld(found.Place));
                            }
                        });
                    break;
                case EventKind.TaleUncovered when _colony.Tale is { } tale && person is not null:
                    Announce(Texts.UncoveredNotice(tale, _colony), Texts.UncoveredText(tale, _colony), $"Ver {person.Name}", () => _hud.OpenPerson(person.Id));
                    break;
                case EventKind.ColdNightOver when _colony.ColdNight is { } night && (Texts.ColdNightCost(_colony, night) is not null || night.Choice is not null):
                    Announce("A noite mais fria passou", Texts.ColdNightMorning(_colony, night), "Ver a crônica", _hud.OpenChronicle);
                    break;
                case EventKind.FirstWeekOver:
                    Announce("A primeira semana passou", Texts.FirstWeekSummary(_colony), "Ver a crônica", _hud.OpenChronicle);
                    break;
                case EventKind.FamilyLearned:
                    var friend = _colony.People.FirstOrDefault(p => _colony.CanMarry(p.Id) == CommandResult.Ok) ?? _colony.Founder;
                    Announce(
                        "Já se pode pensar em família", Texts.FamilyIntro(_colony), friend.IsFounder ? "Ver as minhas amizades" : $"Ver {friend.Name}",
                        () => _hud.OpenPerson(friend.Id));
                    break;
                case EventKind.WeddingNear when _colony.FindPerson(news.OtherId!.Value) is { } spouse && person is not null:
                    _hud.ShowNotice(Texts.WeddingNotice(person, spouse), "Ir ver", () => ShowPlace(_world.ToWorld(_colony.Camp)), () => _colony.CurrentWedding is not null);
                    break;
                case EventKind.BoatSighted:
                    // A chegada acontece com ou sem o jogador olhando: ver é escolha dele.
                    _hud.ShowNotice(
                        Texts.BoatNotice(_colony), "Ir ver", () => ShowPlace(_world.ToWorld(_colony.Shore)),
                        () => _colony.Boat is { LeftAt: null } boat && (_colony.Time.TotalMinutes < boat.LandsAt || _colony.Greeting is { HasMet: false }));
                    break;
                case EventKind.StreetNamed when _colony.Street is { } street:
                    _hud.ShowNotice(Texts.StreetNotice(_colony), "Ver o lugar", () => ShowPlace(_world.ToWorld(street.Place)));
                    break;
                case EventKind.ChildExpected when person is not null && (person.IsFounder || news.OtherId == _colony.Founder.Id):
                    Announce("Vem uma criança para a sua família", Texts.ExpectingText(_colony, person), $"Ver {person.Name}", () => _hud.OpenPerson(person.Id));
                    break;
                case EventKind.ChildBorn when person is not null && person.ParentIds.Contains(_colony.Founder.Id):
                    Announce($"Nasceu {person.Name}, da sua família", Texts.BirthText(_colony, person), $"Ver {person.Name}", () => _hud.OpenPerson(person.Id));
                    break;
                case EventKind.TradeStarted when person is not null && _colony.Chronicle.Count(e => e.Kind == ChronicleKind.TradeStarted) == 1:
                    Announce($"{person.Name} escolheu um ofício", Texts.TradesIntro(_colony, news), $"Ver {person.Name}", () => _hud.OpenPerson(person.Id));
                    break;
                case EventKind.LedgerLearned:
                    Announce("O estoque passou a ser anotado", Texts.LedgerIntro, "Ver o estoque", () => _hud.OpenStock(ResourceKind.Food));
                    break;
                case EventKind.MarketOpened:
                    Announce("A banca de trocas abriu", Texts.MarketIntro(_colony, news.Amount), "Ver as moedas", _hud.OpenCoins);
                    break;
                case EventKind.BusinessesLearned:
                    Announce("As casas já podem abrir negócios", Texts.BusinessIntro(_colony), "Ver os negócios", _hud.OpenBusinesses);
                    break;
                case EventKind.EditionPublished when news.Amount == 1:
                    Announce("Saiu a primeira folha do jornal", Texts.NewspaperIntro(_colony), "Ler a folha", _hud.OpenNewspaper);
                    break;
                case EventKind.BankOpened when _colony.Chronicle.Count(e => e.Kind == ChronicleKind.BankOpened) == 1:
                    Announce("Abriu o primeiro banco", Texts.BankIntro(_colony), "Ver o banco", _hud.OpenBank);
                    break;
            }
        }
    }

    /// <summary>Deixa um aviso no alto da tela; abri-lo é que para o tempo e conta a novidade inteira.</summary>
    private void Announce(string title, string text, string shortcut, Action open) =>
        _hud.ShowNotice(title, "Ler", () => Present(text, shortcut, open));

    /// <summary>Um morador propôs uma obra. O aviso some sozinho quando a conversa acaba de outro jeito.</summary>
    private void AnnounceProposal()
    {
        if (_colony.Proposal is { State: ProposalState.Asked } asked && asked.Minute != _announcedProposal)
        {
            _announcedProposal = asked.Minute;
            _hud.ShowNotice(Texts.ProposalNotice(asked, _colony), "Ouvir", AskProposal, () => _colony.Proposal == asked);
        }
    }

    private void AskProposal()
    {
        if (_colony.Proposal is not { State: ProposalState.Asked } asked || _hud.IsBlocking)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        _hud.ShowDialog(
            Texts.Describe(asked, _colony),
            ("Concordar", () => Reply(ProposalAnswer.Accept)),
            ("Quero escolher o lugar", () =>
            {
                Reply(ProposalAnswer.ChoosePlace);
                if (_colony.AreSavingsReady)
                {
                    SelectTool(asked.Building, demolish: false);
                }
            }
        ),
            ("Agora não", () => Reply(ProposalAnswer.NotNow)));

        void Reply(ProposalAnswer answer)
        {
            Report(_colony.Answer(answer));
            SetSpeed(speed);
        }
    }

    private void AskMarriage(int personId)
    {
        if (_colony.CanMarry(personId) is not CommandResult.Ok and var problem)
        {
            Report(problem);
            return;
        }

        var speed = _speed;
        SetSpeed(0);
        _hud.ShowDialog(
            Texts.MarriageQuestion(_colony, _colony.FindPerson(personId)!),
            ("Casar", () =>
            {
                Report(_colony.Marry(personId));
                SetSpeed(speed);
            }
        ),
            ("Agora não", () => SetSpeed(speed)));
    }

    /// <summary>Quem liderava morreu, ou o herdeiro cresceu: o jogador vê quem pode continuar e escolhe.</summary>
    private void AskSuccession()
    {
        if (_colony.PendingSuccession is not { } plan || _hud.IsBlocking)
        {
            return;
        }

        var speed = _speed == 0 ? _speedBeforePause : _speed;
        SetSpeed(0);
        SelectTool(null, demolish: false);
        _hud.ShowChoice(
            Texts.Describe(plan, _colony),
            _colony,
            [.. plan.Candidates.Take(Texts.MaxCandidates).Select(c => (Texts.SuccessorButton(plan, c, _colony), _colony.FindPerson(c.PersonId), (Action)(() =>
            {
                Report(_colony.ChooseSuccessor(c.PersonId));
                Recenter();
                SetSpeed(speed);
            })))]);
    }

    /// <summary>Uma luz menor que a da fogueira em cada tocha acesa.</summary>
    private void RefreshTorches(float night, double delta)
    {
        // A tocha na mão do vigia ilumina como as outras.
        var lit = _colony.Buildings.Where(_colony.IsTorchLit).Select(b => b.Position).ToList();
        if (_colony.Watcher is { } watcher)
        {
            lit.Add(watcher.Position);
        }

        while (_torches.Count < lit.Count)
        {
            var light = new Campfire { Reach = 0.5f, Strength = 0.32f };
            AddChild(light);
            _torches.Add(light);
        }

        for (var i = 0; i < _torches.Count; i++)
        {
            if (i < lit.Count)
            {
                _torches[i].Position = _world.ToWorld(lit[i]) + new Vector2(0, -8);
            }

            _torches[i].Refresh(i < lit.Count ? night : 0f, _weather.Snow, delta);
        }
    }

    private bool IsUsingTool => _placing is not null || _demolishing || _isChoosingCamp;

    /// <summary>Quem escolhe um lugar aponta para o chão; quem demole, para construções; sem ferramenta, para tudo.</summary>
    private bool IsPickable(Thing thing) => !IsUsingTool || (_demolishing && thing.Kind == ThingKind.Building);

    private void Click(Pick pick)
    {
        var cell = pick.Cell;
        if (_isChoosingCamp)
        {
            var result = _colony.ChooseCamp(cell);
            Report(result);
            if (result == CommandResult.Ok)
            {
                SelectTool(null, demolish: false);
            }
        }
        else if (_placing is { } kind)
        {
            var result = _colony.Place(kind, cell);
            Report(result);
            if (result == CommandResult.Ok)
            {
                // O fundador já vai trabalhar na obra que acabou de marcar.
                Obey(_colony.UseBuildingWithFounder(_colony.BuildingAt(cell)!.Id), cell);
                SelectTool(null, demolish: false);
                _hud.Hints.Learn(HintKind.Build);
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
        else if ((pick.Thing ?? ThingOn(cell)) is { } thing)
        {
            ClickThing(thing, cell);
        }
        else
        {
            // No chão livre, o clique fecha o painel que estiver aberto e já manda andar.
            _hud.ClearSelection();
            Obey(_colony.MoveFounder(cell), cell);
        }
    }

    /// <summary>O que ocupa a célula, para o clique que acerta o chão dela e não o desenho.</summary>
    private Thing? ThingOn(GridPosition cell) =>
        !_colony.IsRevealed(cell) ? null
        : _colony.AnimalAt(cell) is { } animal ? new Thing(ThingKind.Animal, animal.Id)
        : cell == _colony.Camp && _colony.Mission != MissionStage.Landing ? new Thing(ThingKind.Camp)
        : _colony.Discoveries.FirstOrDefault(d => d.HasObject && d.Place == cell && d.Place != _colony.Wreck?.Position) is { } found ? new Thing(ThingKind.Discovery, (int)found.Kind)
        : _colony.BuildingAt(cell) is { } building ? new Thing(ThingKind.Building, building.Id)
        : _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Benches && _colony.IsCircleAt(cell)) is { } circle ? new Thing(ThingKind.Building, circle.Id)
        : _colony.NodeAt(cell) is { } node ? new Thing(ThingKind.Node, node.Id)
        : _colony.WolfTracks is not null && _colony.WolfTrail.Contains(cell) ? new Thing(ThingKind.WolfTrail) : null;

    /// <summary>
    /// Pessoas e construções prontas abrem o painel, sem ordem. Lugares de trabalho dão a ordem ao fundador; obras, a
    /// fogueira, a roda, os cardumes, a árvore jovem, a mata gasta ou em descanso e a barraca dele fazem as duas coisas. O que não tem trabalho a oferecer mostra o que se sabe.
    /// </summary>
    private void ClickThing(Thing thing, GridPosition cell)
    {
        switch (thing.Kind)
        {
            case ThingKind.Animal when _colony.Animals.FirstOrDefault(a => a.Id == thing.Id) is { Kind: not AnimalKind.Wolf } animal:
                _hud.ClearSelection();
                CatchWithFounder(animal, isSure: false);
                return;
            case ThingKind.Animal when _colony.Carcasses.FirstOrDefault(c => c.Id == thing.Id) is { } carcass:
                _hud.ClearSelection();
                Obey(_colony.HuntWithFounder(carcass.Id), carcass.Position);
                return;
            case ThingKind.WolfTrail when _colony.WolfTracks is not null && !_colony.IsNight:
                // Ler as pegadas é uma ordem, e o painel conta o que já se sabe delas.
                Obey(_colony.FollowTracksWithFounder(), cell);
                break;
            case ThingKind.Node when _colony.Nodes.FirstOrDefault(n => n.Id == thing.Id) is { } node && !_colony.IsEmpty(node) && (node.Kind != NodeKind.Wreck || _colony.WreckRecord.IsBreaking):
                _hud.ClearSelection();
                if (Obey(_colony.GatherWithFounder(node.Id), node.Position))
                {
                    _hud.Hints.Learn(HintKind.Work);
                }

                if (node.Kind is NodeKind.FishSpot or NodeKind.Wreck || _colony.ForestOf(node) is { IsFallow: true } or { Severity: not ForestSeverity.Normal } || node.Stage == TreeStage.Young)
                {
                    // O cardume muda com a pesca, e a mata, com o corte: quem manda trabalhar ali também vê como está.
                    break;
                }

                return;
            case ThingKind.Camp when _colony.Mission == MissionStage.Landing:
                _hud.ClearSelection();
                Obey(_colony.MoveFounder(cell), cell);
                return;
            case ThingKind.Camp when _colony.Founder.Cargo is not null:
                Obey(_colony.DepositWithFounder(), cell);
                break;
            case ThingKind.Camp when _colony.CraftJobs.Count > 0 && _colony.CraftPosition == _colony.Camp:
                Obey(_colony.CraftWithFounder(), cell);
                break;
            case ThingKind.Camp when !_colony.IsFireBuilt:
                Obey(_colony.LightFireWithFounder(), cell);
                break;
            case ThingKind.Building when _colony.Buildings.FirstOrDefault(b => b.Id == thing.Id) is { } building:
                if (building is { Kind: BuildingKind.Benches, IsComplete: true })
                {
                    Obey(_colony.MoveFounder(cell), cell);
                }
                else if (!building.IsComplete || _colony.TentOf(_colony.Founder) == building)
                {
                    Obey(_colony.UseBuildingWithFounder(building.Id), building.Position);
                }

                break;
        }

        _hud.Open(thing);
    }

    /// <summary>
    /// Responde a um clique no mundo: um sinal no chão e um som na hora, mesmo em pausa, e o motivo quando a ordem não
    /// pode ser cumprida ou quando falta fôlego para começar.
    /// </summary>
    /// <returns>Se a ordem foi aceita.</returns>
    private bool Obey(CommandResult result, GridPosition place)
    {
        var isAccepted = result == CommandResult.Ok;
        _view.ShowOrder(place, isAccepted);
        Report(result);
        if (!isAccepted)
        {
            return false;
        }

        _hud.Hints.Learn(HintKind.Walk);
        _sound.PlayClick();
        if (_colony.IsFounderWinded)
        {
            _hud.ShowToast(Texts.Winded(_colony.Founder));
        }

        return true;
    }

    /// <summary>Um botão do painel aberto.</summary>
    private void Command(Thing thing, SheetCommand command)
    {
        switch (command)
        {
            case SheetCommand.BreakWreck when _colony.Vow is { Kind: VowKind.Wreck, State: VowState.Standing, IsAdapted: false }:
                var speed = _speed;
                SetSpeed(0);
                _hud.ShowDialog(Texts.WreckVowWarning(), ("Deixar o casco", () => SetSpeed(speed)), ("Desmontar", BreakVowed));

                void BreakVowed()
                {
                    BreakWreck();
                    SetSpeed(speed);
                }

                return;
            case SheetCommand.BreakWreck:
                BreakWreck();
                return;
            case SheetCommand.SpareWreck:
                Report(_colony.SpareWreck());
                return;
            case SheetCommand.ReadDiscovery when _colony.Known(ReadIn(thing)) is { } known:
                Present(Texts.DiscoveryText(known, _colony), "Ver a crônica", _hud.OpenChronicle);
                return;
            case SheetCommand.GoThere when thing.Kind == ThingKind.Discovery || (thing.Kind == ThingKind.Node && _colony.Known(DiscoveryKind.OldName) is null):
                Obey(_colony.LookWithFounder(ReadIn(thing)), _colony.Discoveries.FirstOrDefault(d => d.Kind == ReadIn(thing))?.Place ?? _colony.Wreck!.Position);
                _hud.ClearSelection();
                break;
            case SheetCommand.ShowStock:
                _hud.OpenStock(ResourceKind.Food);
                break;
            case SheetCommand.ShowCoins:
                _hud.OpenCoins();
                break;
            case SheetCommand.ShowBusinesses:
                _hud.OpenBusinesses();
                break;
            case SheetCommand.ShowBank:
                _hud.OpenBank();
                break;
            case SheetCommand.ReadNews:
                Report(_colony.UseBuildingWithFounder(thing.Id));
                _hud.OpenNewspaper();
                break;
            default:
                Report(command switch
                {
                    SheetCommand.Use => _colony.UseBuildingWithFounder(thing.Id),
                    SheetCommand.RaiseHome => _colony.RaiseHome(thing.Id),
                    SheetCommand.Tend => _colony.TendWithFounder(thing.Id),
                    SheetCommand.Farm => _colony.FarmWithFounder(thing.Id),
                    SheetCommand.Store => _colony.DepositWithFounder(),
                    SheetCommand.FollowTracks => _colony.FollowTracksWithFounder(),
                    SheetCommand.LightFire => _colony.LightFireWithFounder(),
                    SheetCommand.Craft => _colony.CraftWithFounder(),
                    SheetCommand.Mend => _colony.MendWithFounder(),
                    SheetCommand.BankDeposit => _colony.BankWithFounder(BankErrand.Deposit),
                    SheetCommand.BankWithdraw => _colony.BankWithFounder(BankErrand.Withdraw),
                    SheetCommand.BankBorrow => _colony.BankWithFounder(BankErrand.Borrow),
                    SheetCommand.ToggleForestFallow => ToggleForestFallow(thing),
                    _ => _colony.MoveFounder(thing.Kind == ThingKind.Camp ? _colony.Camp : _colony.Buildings.First(b => b.Id == thing.Id).Position),
                });
                break;
        }
    }

    /// <summary>No casco, a descoberta é o nome por baixo da tinta.</summary>
    private static DiscoveryKind ReadIn(Thing thing) => thing.Kind == ThingKind.Discovery ? (DiscoveryKind)thing.Id : DiscoveryKind.OldName;

    /// <summary>Alterna o pousio da mata da árvore escolhida.</summary>
    private CommandResult ToggleForestFallow(Thing thing) =>
        _colony.Nodes.FirstOrDefault(n => n.Id == thing.Id) is { } node
        && _colony.ForestOf(node) is { } forest
            ? _colony.SetForestFallow(forest.Anchor, !forest.IsFallow)
            : CommandResult.InvalidTarget;

    /// <summary>Caça ou pega um bicho. Quando restam poucos da espécie, para o tempo e pergunta antes.</summary>
    private void CatchWithFounder(Animal animal, bool isSure)
    {
        var isHunt = _colony.PenFor(animal.Kind) is null;
        var result = isHunt ? _colony.HuntWithFounder(animal.Id, isSure) : _colony.CaptureWithFounder(animal.Id, isSure);
        if (result != CommandResult.EndangersSpecies)
        {
            Obey(result, animal.Position);
            return;
        }

        var wasPaused = _speed == 0;
        var speed = _speed;
        SetSpeed(0);
        void Resume()
        {
            if (!wasPaused)
            {
                SetSpeed(speed);
            }
        }

        _hud.ShowDialog(
            Texts.LastOfSpecies(_colony, animal.Kind, isHunt),
            (isHunt ? "Caçar mesmo assim" : "Pegar mesmo assim", () =>
            {
                CatchWithFounder(animal, isSure: true);
                Resume();
            }
        ),
            ("Deixar viver", Resume));
    }

    private void SelectTool(BuildingKind? placing, bool demolish)
    {
        _placing = placing;
        _demolishing = demolish;
        _isChoosingCamp = false;
        if (IsUsingTool)
        {
            // Com uma ferramenta na mão, o mapa é dela.
            _hud.CloseThing();
        }
    }

    private void SelectCampTool(bool isChoosing)
    {
        SelectTool(null, demolish: false);
        _isChoosingCamp = isChoosing;
        if (isChoosing)
        {
            _hud.CloseThing();
        }
    }

    /// <summary>O que se diria deste lugar; só se calcula de novo quando a célula ou o que se conhece muda.</summary>
    private (string Text, bool IsAllowed) JudgeCamp(GridPosition cell)
    {
        if (_judgedCamp is not { } judged || judged.Cell != cell || judged.Known != (_colony.Sights.Count, _colony.RevealVersion))
        {
            var problem = Texts.Describe(_colony.CanCamp(cell));
            judged = (cell, (_colony.Sights.Count, _colony.RevealVersion), problem ?? Texts.Describe(_colony.SurveyFrom(cell), _colony), problem is null);
            _judgedCamp = judged;
        }

        return (judged.Text, judged.IsAllowed);
    }

    /// <summary>A velocidade que o jogador escolhe vale mais que a do sono, até a próxima noite.</summary>
    private void ChooseSpeed(int speed)
    {
        _isSleepFast = _isSleepFast && speed == 0;
        SetSpeed(speed);
        _hud.Hints.Learn(HintKind.Time);
    }

    /// <summary>
    /// Quando o fundador adormece, a noite passa depressa. Um perigo ou uma novidade grande traz o tempo ao normal, no
    /// minuto em que acontece, e a pressa só volta depois de uma hora calma e sem lobo perto de quem está na rua. Ao levantar, volta a
    /// velocidade de antes. Quem já jogava na mais rápida, ou escolhe outra durante a noite, fica com a sua.
    /// </summary>
    /// <returns>Se algo acabou de acontecer e este minuto merece ser visto.</returns>
    private bool FollowSleep(GameEvent? lastEvent)
    {
        var isAsleep = _colony.IsFounderAsleep;
        if (isAsleep && !_wasAsleep)
        {
            (_isSleepFast, _speedAwake, _calmFrom, _endangered) = (_speed is 1 or 2, _speed, 0, CountEndangered());
        }
        else if (!isAsleep && _isSleepFast)
        {
            _isSleepFast = false;
            SetSpeed(_speedAwake);
        }

        _wasAsleep = isAsleep;
        if (!_isSleepFast)
        {
            return false;
        }

        var isUrgent = EventsSince(lastEvent).Any(e => Notices.WakesTime(e.Kind));
        if (_colony.Time.Minute % 10 == 0)
        {
            var endangered = CountEndangered();
            isUrgent |= endangered > _endangered;
            _endangered = endangered;
        }

        if (isUrgent)
        {
            _calmFrom = _colony.Time.TotalMinutes + CalmMinutes;
        }

        var isCalm = _colony.Time.TotalMinutes >= _calmFrom && !_colony.IsWolfNearSomeone;
        var wasFastest = _speed == Fastest;
        SetSpeed(isCalm ? Fastest : 1);
        return wasFastest && !isCalm;
    }

    private int CountEndangered() => _colony.GetAlerts().Count(a => a.Kind == AlertKind.PersonInDanger);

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
        var pick = _world.PickUnderMouse();
        SetGhost(null, default, false);
        _view.SetCampGhost(null, false);
        if (pick is not { Cell: var position } pointed)
        {
            _hud.ShowCell("");
            return;
        }

        if (_isChoosingCamp)
        {
            var (text, isAllowed) = JudgeCamp(position);
            _view.SetCampGhost(position, isAllowed);
            SetCursorColor(isAllowed ? CursorAllowed : CursorDenied);
            _hud.ShowCell(text);
        }
        else if (_placing is { } kind)
        {
            var problem = Texts.Describe(_colony.CanPlace(kind, position));
            SetGhost(kind, position, problem is null);
            SetCursorColor(problem is null ? CursorAllowed : CursorDenied);
            _hud.ShowCell(problem ?? $"Clique para construir: {Texts.Name(kind).ToLowerInvariant()}");
        }
        else if (_demolishing)
        {
            var hasTarget = _colony.BuildingAt(position) is not null;
            SetCursorColor(hasTarget ? CursorAllowed : CursorDenied);
            _hud.ShowCell("Clique em uma construção para demolir");
        }
        else
        {
            SetCursorColor(CursorNormal);
            _hud.ShowCell(Texts.Hover(_colony, pointed));
        }
    }

    private void SetGhost(BuildingKind? kind, GridPosition cell, bool isAllowed)
    {
        _view.SetGhost(kind, cell, isAllowed);
        _stage?.SetGhost(kind, cell, isAllowed);
    }

    private void SetCursorColor(Color color)
    {
        _world.SetCursorColor(color);
        _stage?.SetCursorColor(color);
    }

    /// <summary>Lugar do mundo onde clicar para cumprir o passo, e a altura, em pixels, do que deve ser clicado.</summary>
    private (Vector2 Ground, float Height)? MarkerFor(Objective? objective) => objective?.Kind switch
    {
        ObjectiveKind.LookAround => _colony.Sights.Contains(Sight.Water) ? PointToward(NodeKind.Tree, NearestNode(NodeKind.Tree), 66) : PointToward(NodeKind.FreshWater, NearestLakeCenter(), 4),
        ObjectiveKind.ChooseCamp => _data.SuggestedCampOf(_colony) is var camp && _colony.IsRevealed(camp) ? Above(camp, 34) : Above(EdgeToward(camp), 4),
        ObjectiveKind.Unload => Above(_colony.Camp, 44),
        ObjectiveKind.LightFire => Above(_colony.Camp, 44),
        ObjectiveKind.SpendFirstNight when _colony.IsNight && _colony.Founder.Order?.Kind != OrderKind.Rest => Above(_colony.TentOf(_colony.Founder)?.Position, 68),
        ObjectiveKind.GetWater => Above(NearestLakeCenter(), 4),
        ObjectiveKind.GetFood or ObjectiveKind.StoreFoodForWinter => Above(NearestNode(NodeKind.BerryBush), 30),
        ObjectiveKind.WoodForTent or ObjectiveKind.WoodForFire or ObjectiveKind.WoodForWarehouse or ObjectiveKind.WoodForWorkbench or ObjectiveKind.WoodForBucket or ObjectiveKind.GetFirewood
            or ObjectiveKind.StoreWoodForWinter or ObjectiveKind.WoodForBenches or ObjectiveKind.WoodForHenHouse or ObjectiveKind.WoodForPigPen
            or ObjectiveKind.WoodForTorch or ObjectiveKind.WoodForMarket or ObjectiveKind.WoodForField or ObjectiveKind.WoodForBoard =>
             Above(NearestNode(NodeKind.Tree), 66),
        ObjectiveKind.FinishTent or ObjectiveKind.WarmUp => Above(_colony.TentOf(_colony.Founder)?.Position, 68),
        ObjectiveKind.FinishWarehouse => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Storehouse)?.Position, 108),
        ObjectiveKind.GetStone or ObjectiveKind.StoneForWorkbench => Above(NearestNode(NodeKind.Boulder), 56),
        ObjectiveKind.FinishWorkbench => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Workbench)?.Position, 58),
        ObjectiveKind.FinishBenches => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Benches)?.Position, 58),
        ObjectiveKind.FinishMarket => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Market)?.Position, 72),
        ObjectiveKind.FinishBoard => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Board)?.Position, 72),
        ObjectiveKind.FinishHenHouse => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.HenHouse)?.Position, 46),
        ObjectiveKind.FinishPigPen => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.PigPen)?.Position, 46),
        ObjectiveKind.FinishField => Above(
            _colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Field)?.Position, 46),
        ObjectiveKind.FinishTorch => Above(
            _colony.Buildings.FirstOrDefault(b => b is { Kind: BuildingKind.Torch, IsComplete: false })?.Position, 62),
        ObjectiveKind.FinishCraft => Above(_colony.CraftPosition, 58),
        ObjectiveKind.GoHunting => _colony.Animals
            .Where(a => a.Kind != AnimalKind.Wolf && _colony.IsPlentiful(a.Kind) && _colony.IsRevealed(a.Position))
            .MinBy(a => a.Position.DistanceTo(_colony.Founder.Position)) is { } prey
                ? (_view.PositionOf(prey), 34)
                : null,
        ObjectiveKind.GoFishing => Above(NearestNode(NodeKind.FishSpot), 20),
        _ => null,
    };

    private (Vector2 Ground, float Height)? Above(GridPosition? cell, float height) =>
        cell is { } position ? (_world.ToWorld(position), height) : null;

    /// <summary>
    /// A fonte mais perto já vista ou, antes disso, a beira da neblina no lado em que ela está: a seta mostra para onde andar,
    /// sem contar o que há lá.
    /// </summary>
    private (Vector2 Ground, float Height)? PointToward(NodeKind kind, GridPosition? seen, float height) =>
        seen is not null ? Above(seen, height)
        : _colony.Nodes.Where(n => n.Kind == kind).MinBy(n => n.Position.DistanceTo(_colony.Founder.Position)) is { } hidden
            ? Above(EdgeToward(hidden.Position), 4) : null;

    /// <summary>O último ponto já visto na linha reta até um lugar.</summary>
    private GridPosition EdgeToward(GridPosition place)
    {
        var from = _colony.Founder.Position;
        var steps = Math.Max(1, from.DistanceTo(place));
        var edge = from;
        for (var i = 1; i <= steps; i++)
        {
            var next = new GridPosition(
                Mathf.RoundToInt(Mathf.Lerp(from.X, place.X, (float)i / steps)), Mathf.RoundToInt(Mathf.Lerp(from.Y, place.Y, (float)i / steps)));
            if (!_colony.IsRevealed(next))
            {
                break;
            }

            edge = next;
        }

        return edge;
    }

    private GridPosition? NearestLakeCenter()
    {
        if (NearestNode(NodeKind.FreshWater) is not { } shore)
        {
            return null;
        }

        var lake = _colony.Nodes
            .Where(n => n.Kind == NodeKind.FreshWater && n.Position.DistanceTo(shore) <= 3 && _colony.IsRevealed(n.Position))
            .Select(n => n.Position)
            .ToList();
        return new GridPosition(
            Mathf.RoundToInt(lake.Average(p => p.X)), Mathf.RoundToInt(lake.Average(p => p.Y)));
    }

    private GridPosition? NearestNode(NodeKind kind) => _colony.Nodes
        .Where(n => n.Kind == kind && !_colony.IsEmpty(n) && _colony.IsRevealed(n.Position))
        .MinBy(n => n.Position.DistanceTo(_colony.Founder.Position))?.Position;

    private void Report(CommandResult result)
    {
        if (Texts.Describe(result) is { } problem)
        {
            _hud.ShowToast(problem);
        }
    }

    /// <summary>Grava no espaço desta partida ou no primeiro vazio; sem espaço vazio, deixa o jogador escolher.</summary>
    private void QuickSave()
    {
        var used = _data.Saves.Select(s => s.Name).ToHashSet();
        if ((_slot ?? SaveStore.Slots.FirstOrDefault(slot => !used.Contains(slot))) is { } slot)
        {
            Save(slot);
        }
        else
        {
            OpenMenu(_hud.Menu.OpenSave);
        }
    }

    private bool Save(string slot)
    {
        if (_colony.IsOver)
        {
            _hud.ShowToast("Esta história terminou e já está guardada.");
            return false;
        }

        if (!TrySave(() => _data.Save(_colony, slot)))
        {
            return false;
        }

        _slot = slot;
        _hud.ShowToast($"Partida salva no espaço {SaveStore.Slots.ToList().IndexOf(slot) + 1}.");
        return true;
    }

    private bool AutoSave() => _colony.IsOver || TrySave(() => _data.AutoSave(_colony));

    private bool TrySave(Action save)
    {
        try
        {
            save();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(error.Message);
            _hud.ShowToast("Não foi possível salvar a partida. Veja se há espaço no disco.");
            return false;
        }
        catch (OtherVersionException error)
        {
            GD.PushWarning(error.Message);
            _hud.ShowToast("Esse espaço guarda uma partida de outra versão do jogo. Escolha outro.");
            return false;
        }
    }

    private bool Load(string name, out bool isBackup)
    {
        isBackup = false;
        try
        {
            Show(_data.Load(name, out isBackup));
            _slot = SaveStore.Slots.Contains(name) ? name : null;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            GD.PushWarning(error.Message);
            _hud.ShowToast(error is OtherVersionException
                ? "Essa partida está inteira, mas foi feita em outra versão do jogo. Abra-a na versão em que foi salva."
                : "Não foi possível abrir essa partida.");
            return false;
        }
    }

    private void ChangeSound(float music, float effects, bool isMuted)
    {
        _audio.Change(music, effects, isMuted);
        _hud.ShowSound(_audio.Music, _audio.Effects, _audio.IsMuted);
    }

    /// <summary>
    /// Não resta quem cuide do lugar. A câmera se afasta, o fogo se apaga e, por último, abre a última página. A história
    /// fica guardada antes de qualquer outra coisa.
    /// </summary>
    private void EndStory()
    {
        TrySave(() => _data.KeepFamily(_colony));
        StartEnding(0);
    }

    /// <param name="since">Segundos desde o fim; quem revê uma família já a encontra depois de tudo.</param>
    private void StartEnding(double since)
    {
        SetSpeed(0);
        SelectTool(null, demolish: false);
        _world.IsCursorEnabled = false;
        _cues.Clear();
        _hud.StartEnding();
        var camp = _world.ToWorld(_colony.Camp);
        _camera.PullBack(camp, EndingZoom);
        _stage?.PullBack(camp, EndingDistance);
        _sinceEnd = since;
        _isEndingOpen = false;
        AdvanceEnding(0);
    }

    private void AdvanceEnding(double delta)
    {
        // Com o menu aberto, a despedida espera.
        if (!_isPlaying || _hud.Menu.Visible)
        {
            return;
        }

        _sinceEnd += delta;
        _view.SailedMinutes = (float)(Math.Min(_sinceEnd / FarewellSeconds, 1) * _colony.Rules.Visits.SailMinutes);
        if (_sinceEnd >= FireOutAfter)
        {
            _colony.LetFireDie();
        }

        if (_sinceEnd >= PageAfter && !_isEndingOpen)
        {
            _isEndingOpen = true;
            _hud.Ending.Open(_colony);
        }
    }

    /// <summary>De 0, dia claro, a 1, noite fechada.</summary>
    private float NightAt(GameTime time)
    {
        // Uma hora de transição. O dia clareia antes de o grupo levantar: quando o trabalho começa, já há sol baixo e sombras longas.
        var hour = time.Hour + (time.Minute / 60f);
        return hour < 12
            ? 1f - Mathf.Clamp(hour - _colony.Rules.NightEndHour + 1f, 0f, 1f)
            : Mathf.Clamp(hour - _colony.Rules.NightStartHour + 0.5f, 0f, 1f);
    }
}
