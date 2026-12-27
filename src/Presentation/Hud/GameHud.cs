using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Painéis do jogo. Mostra o estado e avisa quando o jogador pede algo.</summary>
public partial class GameHud : Control
{
    private const int VisibleEvents = 4;

    /// <summary>Com a lista da semana aberta, sobra menos espaço embaixo.</summary>
    private const int WeekEvents = 2;
    private const double ToastSeconds = 9;
    private const int IconSize = 17;
    private const string ClickMeta = "avisa_clique";

    private readonly Label _temperature = new() { Name = "Temperature", MouseFilter = MouseFilterEnum.Stop, CustomMinimumSize = new Vector2(62, 0) };
    private readonly Label _clock = new() { Name = "Clock", MouseFilter = MouseFilterEnum.Stop };
    private readonly HBoxContainer _topBar = new();
    private readonly HBoxContainer _stock = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Dictionary<ResourceKind, (Control Item, Label Amount)> _stockItems = [];
    private readonly Label _objective = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _howTo = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _guide = new();
    private readonly Button _hear = CreateButton("Ouvir");
    private readonly Label _alerts = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(230, 0),
    };
    private readonly RichTextLabel _events = new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
    private readonly Label _toast = new() { Name = "Toast", HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _cell = new() { Name = "CellInfo", HorizontalAlignment = HorizontalAlignment.Center };
    private readonly VBoxContainer _people = new();
    private readonly ScrollContainer _peopleScroll = new()
    {
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
    };

    private readonly ScrollContainer _reportsScroll = new()
    {
        Name = "Reports",
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
    };

    private PanelContainer _reportsFrame = null!;

    /// <summary>Largura máxima da barra de baixo; o que passa dela vai para a segunda linha.</summary>
    private const float BuildBarWidth = 1000f;
    private const float MinReportsHeight = 70f;

    /// <summary>Largura, sem a escala do texto, em que a barra de cima cabe com os limites do estoque.</summary>
    private const float WideBar = 1200f;

    /// <summary>Abaixo desta largura, com o texto muito grande, os botões de velocidade mostram só o número.</summary>
    private const float NarrowBar = 1000f;
    private const float MessageWidth = 420f;
    private static readonly string[] SpeedNames = ["Pausa", "Normal", "Rápido", "Muito rápido"];
    private static readonly string[] ShortSpeedNames = ["Pausa", "1x", "3x", "10x"];

    private readonly HFlowContainer _buildBar = new() { Alignment = FlowContainer.AlignmentMode.Center };
    private readonly List<Button> _speedButtons = [];
    private readonly Dictionary<BuildingKind, Button> _buildButtons = [];
    private readonly Label _dialogText = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(560, 0),
    };
    private const ulong DialogGuardMsec = 700;
    private const float PauseTop = 128;
    private const float ToastTop = 72;
    private ulong _dialogOpenedAt;
    private readonly PanelContainer _pausePanel = CreatePanel(0.9f);
    private readonly Label _pauseText = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        HorizontalAlignment = HorizontalAlignment.Center,
        CustomMinimumSize = new Vector2(MessageWidth, 0),
    };

    private readonly HBoxContainer _dialogButtons = new() { Name = "Answers", Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Button _tools = CreateButton("Ferramentas", toggle: true);
    private readonly ToolPanel _toolPanel = new();
    private PanelContainer _toolFrame = null!;
    private readonly Button _priorities = CreateButton("Prioridades", toggle: true);
    private readonly PriorityPanel _priorityPanel = new();
    private PanelContainer _priorityFrame = null!;
    private readonly Button _accounts = CreateButton("Estoque", toggle: true);
    private readonly StockPanel _stockPanel = new();
    private PanelContainer _stockFrame = null!;
    private readonly Button _chronicle = CreateButton("Crônica", toggle: true);
    private readonly ChroniclePanel _chroniclePanel = new();
    private PanelContainer _chronicleFrame = null!;
    private readonly Button _newspaper = CreateButton("Jornal", toggle: true);
    private readonly NewspaperPanel _newspaperPanel = new();
    private PanelContainer _newspaperFrame = null!;

    /// <summary>A última folha que o jogador abriu; as mais novas aparecem no botão.</summary>
    private int _editionSeen;
    private readonly Button _knowledge = CreateButton("Conhecimento", toggle: true);
    private readonly KnowledgePanel _knowledgePanel = new();
    private PanelContainer _knowledgeFrame = null!;
    private readonly PersonPanel _personPanel = new();
    private PanelContainer _personFrame = null!;
    private readonly ThingPanel _thingPanel = new();
    private PanelContainer _thingFrame = null!;
    private readonly CirclePanel _circlePanel = new();
    private PanelContainer _circleFrame = null!;
    private bool _isThingShown;
    private readonly Button _menuButton = CreateButton("Menu");
    private readonly Button _soundButton = CreateButton("", toggle: true);
    private readonly SoundPanel _soundPanel = new();
    private PanelContainer _soundFrame = null!;
    private readonly Button _camp = CreateButton("Escolher o lugar do acampamento", toggle: true);
    private readonly Button _fire = CreateButton("");
    private readonly VBoxContainer _mission = new();
    private readonly Dictionary<MissionGoal, Label> _missionGoals = [];
    private readonly Label _weekTitle = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _weekTasks = new();
    private readonly VBoxContainer _week = new();
    private string _weekShown = "";
    private readonly Button _drop = CreateButton("Largar");
    private readonly HBoxContainer _cameraButtons = new() { Name = "CameraButtons" };
    private readonly List<Button> _turnButtons = [];
    private readonly Button _demolish = CreateButton("Demolir", toggle: true);
    private PanelContainer _toastPanel = null!;
    private Control _dialog = null!;
    private PanelContainer _buildFrame = null!;
    private readonly List<Control> _panels = [];
    private readonly NarrationPanel _narration = new();
    private readonly Label _help = new() { Name = "HelpLine", HorizontalAlignment = HorizontalAlignment.Center };
    private float _scale = 1f;
    private GameEvent? _lastEvent;
    private double _toastLeft;
    private int _nextRow;
    private double _pulse;

    public event Action<int>? SpeedChosen;

    public event Action<BuildingKind>? BuildChosen;
    public event Action? CampChosen;
    public event Action? FireChosen;

    public event Action<ToolKind>? CraftChosen;

    public event Action? DemolishChosen;

    /// <summary>O jogador desistiu da obra, da demolição ou do lugar que estava escolhendo.</summary>
    public event Action? ToolDropped;

    /// <summary>A câmera volta a acompanhar o fundador.</summary>
    public event Action? FounderChosen;

    public event Action<int, Assignment>? AssignmentChosen;

    public event Action<Goal, PriorityLevel>? PriorityChosen;

    public event Action? FeastChosen;

    /// <summary>O jogador escolheu a obra para a qual guardar material, ou desistiu dela.</summary>
    public event Action<BuildingKind?>? SavingChosen;

    public event Action<int>? WageChosen;

    public event Action<ResourceKind>? GoodChosen;

    /// <summary>Dividir moedas com as outras casas; verdadeiro quando saem da caixa comum.</summary>
    public event Action<bool>? SharingChosen;

    /// <summary>O que o fundador vai fazer no balcão do banco.</summary>
    public event Action<BankErrand>? BankErrandChosen;

    /// <summary>Verdadeiro quando moedas da caixa comum vão para o banco.</summary>
    public event Action<bool>? ChestMoved;

    /// <summary>Um botão do painel de uma construção ou de um objeto.</summary>
    public event Action<Thing, SheetCommand>? CommandChosen;

    public event Action? StayChosen;

    public event Action? HelpChosen;

    public event Action<int>? FollowToggled;

    /// <summary>O jogador quer ver no mapa onde a pessoa está.</summary>
    public event Action<int>? FindChosen;

    /// <summary>O jogador quer ver um lugar do mapa.</summary>
    public event Action<GridPosition>? PlaceChosen;

    public event Action? MenuChosen;

    /// <summary>Volume da música, volume dos sons e se está tudo silenciado.</summary>
    public event Action<float, float, bool>? SoundChanged;

    /// <summary>O jogador quer se casar com a pessoa.</summary>
    public event Action<int>? MarriageChosen;

    /// <summary>O jogador quer ouvir quem propôs uma obra.</summary>
    public event Action? ProposalChosen;

    /// <summary>O jogador anuncia quem vai continuar a gestão.</summary>
    public event Action<int>? HeirChosen;

    /// <summary>Qualquer botão apertado.</summary>
    public event Action? Clicked;

    public bool IsDialogOpen => _dialog.Visible || _coldShade.Visible;

    public MenuScreen Menu { get; } = new();

    /// <summary>A última página, quando a partida termina.</summary>
    public EndingPage Ending { get; } = new();

    /// <summary>O que o jogador escolheu, no mapa ou na lista. Continua escolhido depois de fechar o painel.</summary>
    public Thing? Selected { get; private set; }

    /// <summary>Se o menu ou uma mensagem espera uma resposta.</summary>
    public bool IsBlocking => IsDialogOpen || Menu.Visible;

    /// <summary>Esconde os painéis e abre espaço para a legenda da chegada.</summary>
    public void StartArrival() => SetArrivalMode(true);

    public void FinishArrival() => SetArrivalMode(false);

    /// <summary>A partida terminou: some tudo o que servia para jogar, e fica a vila.</summary>
    public void StartEnding()
    {
        CloseDialog();
        ClosePanel();
        ClearSelection();
        _toastLeft = 0;
        SetTitleMode(true);
    }

    /// <summary>No fim, dos avisos só restam os que falam de arquivos.</summary>
    public void RefreshEnding(double delta)
    {
        _toastLeft -= delta;
        _toastPanel.Visible = _toastLeft > 0;
    }

    /// <summary>A voz que conta a história, por cima das cenas e da chegada.</summary>
    public NarrationPanel Narration => _narration;

    public override void _Ready()
    {
        Theme = new Theme { DefaultFontSize = 13 };

        // O fundo padrão das explicações é transparente e se mistura ao que está embaixo.
        Theme.SetStylebox("panel", "TooltipPanel", new StyleBoxFlat
        {
            BgColor = new Color("1d1b17"),
            BorderColor = new Color("6b6250"),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            ContentMarginLeft = 9,
            ContentMarginTop = 6,
            ContentMarginRight = 9,
            ContentMarginBottom = 6,
        });
        SetAnchorsPreset(LayoutPreset.TopLeft);
        MouseFilter = MouseFilterEnum.Ignore;
        AddTopBar();
        AddSidePanels();
        AddBottomBar();
        AddHints();
        AddSoundPanel();
        AddNotices();
        AddToast();
        AddChild(_narration);
        AddColdNight();
        AddDialog();
        AddChild(Ending);
        AddChild(Menu);

        // As falhas ao salvar e abrir aparecem também com o menu aberto.
        MoveChild(_toastPanel, -1);
        Menu.SoundChanged += (music, effects, isMuted) => SoundChanged?.Invoke(music, effects, isMuted);
        GetViewport().SizeChanged += FitToWindow;
        FitToWindow();

        // Botões criados depois, como os das mensagens, também avisam.
        GetTree().NodeAdded += ListenToButton;
        foreach (var button in FindChildren("*", nameof(BaseButton), true, false))
        {
            ListenToButton(button);
        }
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= ListenToButton;
        GetViewport().SizeChanged -= FitToWindow;
    }

    /// <summary>Aumenta texto e painéis juntos, sem mexer no mapa.</summary>
    public void SetScale(float scale)
    {
        _scale = scale;
        FitToWindow();
    }

    /// <summary>Escreve de novo o que cita uma tecla, quando o jogador troca alguma.</summary>
    public void RefreshKeys()
    {
        _help.Text = Texts.Help;
        _pauseText.Text = $"Jogo pausado. Aperte {KeyBindings.NameOf("time_pause")} ou clique em {_speedButtons[1].Text} para continuar.";
        _knowledgePanel.Reset();
    }

    /// <summary>Os botões de girar só servem ao mundo em 3D.</summary>
    public void ShowTurning(bool canTurn)
    {
        foreach (var button in _turnButtons)
        {
            button.Visible = canTurn;
        }
    }

    private void FitToWindow()
    {
        Scale = Vector2.One * _scale;
        Size = GetViewport().GetVisibleRect().Size / _scale;
        Position = Vector2.Zero;
        foreach (var row in new[] { _topBar, _stock })
        {
            row.AddThemeConstantOverride("separation", Size.X < NarrowBar ? 5 : 10);
        }

        var names = Size.X < NarrowBar ? ShortSpeedNames : SpeedNames;
        for (var i = 0; i < names.Length; i++)
        {
            _speedButtons[i].Text = names[i];
        }

        Ending.Fit();
        RefreshKeys();
    }

    /// <summary>Os avisos do alto quebram a linha para caber entre as duas colunas, sem cobrir o que está nelas.</summary>
    private void FitMessages()
    {
        var left = _peopleFrame.GetRect().End.X;
        var right = _reportsFrame.Visible ? _reportsFrame.Position.X : Size.X;
        var width = Mathf.Clamp(2 * Math.Min((Size.X / 2) - left, right - (Size.X / 2)) - 32, 200, MessageWidth);
        if (Mathf.IsEqualApprox(_toast.CustomMinimumSize.X, width))
        {
            return;
        }

        _toast.CustomMinimumSize = new Vector2(width, 0);
        _pauseText.CustomMinimumSize = new Vector2(width, 0);
        _toastPanel.ResetSize();
        _pausePanel.ResetSize();
    }

    /// <summary>No menu inicial, só o mundo aparece atrás do menu.</summary>
    public void SetTitleMode(bool isTitle)
    {
        HideHints();
        foreach (var panel in _panels)
        {
            panel.Visible = !isTitle;
        }

        _toolFrame.Visible &= !isTitle;
        _priorityFrame.Visible &= !isTitle;
        _stockFrame.Visible &= !isTitle;
        _chronicleFrame.Visible &= !isTitle;
        _newspaperFrame.Visible &= !isTitle;
        _knowledgeFrame.Visible &= !isTitle;
        _personFrame.Visible &= !isTitle;
        _circleFrame.Visible &= !isTitle;
        _thingFrame.Visible &= !isTitle;
    }

    /// <summary>Mostra os volumes atuais no painel e no botão de som.</summary>
    public void ShowSound(float music, float effects, bool isMuted)
    {
        _soundPanel.Show(music, effects, isMuted);
        Menu.ShowSound(music, effects, isMuted);
        SetIcon(_soundButton, isMuted ? "mute" : "sound");
    }

    /// <summary>Prepara os painéis para outra partida.</summary>
    public void Show(Colony colony)
    {
        ShowPeople(colony);
        CloseTabs();
        _chroniclePanel.Reset();
        _knowledgePanel.Reset();
        ResetStory();
        EndHint();
        ClearSelection();
        _editionSeen = colony.Editions.Count;

        // No primeiro dia, a coluna que ensina o jogo vem aberta.
        _isReportsOpen |= colony.Time.Day == 1;
        _soundButton.ButtonPressed = false;
        _lastEvent = colony.Events.LastOrDefault();
        _toastLeft = 0;
        Ending.Close();
        CloseDialog();
    }

    /// <summary>Mostra uma pessoa de perto; a mesma de novo fecha.</summary>
    public void TogglePerson(int personId)
    {
        var person = new Thing(ThingKind.Person, personId);
        if (_isThingShown && Selected == person)
        {
            _isThingShown = false;
        }
        else
        {
            Open(person);
        }
    }

    /// <summary>Mostra uma pessoa de perto, mesmo que ela já esteja à mostra.</summary>
    public void OpenPerson(int personId) => Open(new Thing(ThingKind.Person, personId));

    /// <summary>Escolhe uma coisa do mundo e abre o painel dela, no lugar do que estiver aberto.</summary>
    public void Open(Thing thing)
    {
        CloseTabs();
        Selected = thing;
        _isThingShown = true;
    }

    /// <summary>Fecha o painel da coisa escolhida, que continua em destaque; falso se ele já estava fechado.</summary>
    public bool CloseThing()
    {
        var wasShown = _isThingShown;
        _isThingShown = false;
        return wasShown;
    }

    /// <summary>Tira o destaque; falso se nada estava escolhido.</summary>
    public bool ClearSelection()
    {
        var hadAny = Selected is not null;
        Selected = null;
        _isThingShown = false;
        return hadAny;
    }

    /// <summary>Fecha o painel que estiver aberto, seja qual for; falso se não havia nenhum.</summary>
    public bool ClosePanel()
    {
        var hadTab = Tabs.Any(t => t.Visible && t.ButtonPressed);
        CloseTabs();
        return CloseThing() || hadTab;
    }

    private Button[] Tabs => [_priorities, _accounts, _chronicle, _newspaper, _knowledge, _tools];

    private void CloseTabs()
    {
        foreach (var tab in Tabs)
        {
            tab.ButtonPressed = false;
        }
    }

    public void OpenChronicle() => _chronicle.ButtonPressed = true;

    /// <summary>Abre a Crônica na página de um ano.</summary>
    public void OpenYear(int year)
    {
        _chroniclePanel.OpenYear(year);
        OpenChronicle();
    }

    /// <summary>Abre as contas de um recurso.</summary>
    public void OpenStock(ResourceKind resource)
    {
        _stockPanel.Select(resource);
        _accounts.ButtonPressed = true;
    }

    /// <summary>Abre as moedas das casas e os preços da banca.</summary>
    public void OpenCoins()
    {
        _stockPanel.SelectCoins();
        _accounts.ButtonPressed = true;
    }

    /// <summary>Abre os negócios e as contas de cada um.</summary>
    public void OpenBusinesses()
    {
        _stockPanel.SelectBusinesses();
        _accounts.ButtonPressed = true;
    }

    /// <summary>Abre as contas do banco.</summary>
    public void OpenBank()
    {
        _stockPanel.SelectBank();
        _accounts.ButtonPressed = true;
    }

    /// <summary>Abre a folha mais nova do jornal.</summary>
    public void OpenNewspaper() => _newspaper.ButtonPressed = true;

    public void OpenPriorities() => _priorities.ButtonPressed = true;

    /// <summary>Quem está aqui. Quem morreu fica na lista por um dia, e depois na crônica.</summary>
    private static IEnumerable<Person> Listed(Colony colony) => colony.People
        .Where(p => p.DiedAt is not { } at || colony.Time.TotalMinutes - at < GameTime.MinutesPerDay)
        .OrderBy(p => p.IsFounder ? 0 : p.IsAlive ? 1 : 2)
        .Concat(colony.Visitors);

    private void ShowPeople(Colony colony)
    {
        foreach (var child in _people.GetChildren())
        {
            _people.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var person in Listed(colony))
        {
            var row = new PersonRow(person);
            row.AssignmentChosen += (id, assignment) => AssignmentChosen?.Invoke(id, assignment);
            row.Chosen += TogglePerson;
            _people.AddChild(row);
            row.Refresh(colony);
        }
    }

    public void Refresh(Colony colony, int speed, BuildingKind? placing, bool demolishing, bool isChoosingCamp, double delta)
    {
        _clock.Text = $"{Texts.Date(colony.Rules, colony.Time.Day)}   {colony.Time.Hour:00}:{colony.Time.Minute / 10 * 10:00}" +
            $"   {Texts.Sky(colony)}";
        _clock.TooltipText = Texts.CalendarHint(colony.Rules);
        _temperature.Text = Texts.Temperature(colony);
        _temperature.TooltipText = Texts.TemperatureHint(colony);
        var hasRoom = Size.X >= WideBar;
        foreach (var (resource, item) in _stockItems)
        {
            item.Item.Visible = IsResourceShown(colony, resource);
            item.Item.TooltipText = $"{Texts.Name(resource)}: {colony.Stock[resource]} de {colony.StorageCapacity}" + (colony.IsLedgerKnown ? ". Clique para ver de onde veio e para onde foi" : "");
            item.Item.MouseDefaultCursorShape = colony.IsLedgerKnown ? CursorShape.PointingHand : CursorShape.Arrow;
            // As peles são poucas; sem o limite, a barra cabe na tela. Com letra grande, nenhum mostra.
            item.Amount.Text = resource == ResourceKind.Hide || !hasRoom
                ? $"{colony.Stock[resource]}"
                : $"{colony.Stock[resource]}/{colony.StorageCapacity}";
        }

        for (var i = 0; i < _speedButtons.Count; i++)
        {
            _speedButtons[i].SetPressedNoSignal(i == speed);
        }

        if (!_people.GetChildren().OfType<PersonRow>().Select(r => r.PersonId).SequenceEqual(Listed(colony).Select(p => p.Id)))
        {
            ShowPeople(colony);
        }

        RefreshPeopleColumn(colony);

        // O painel cresce com o grupo até o limite da tela ou, se os dois se cruzam, até a barra de construção; depois disso, rola.
        var wanted = PeopleList.GetCombinedMinimumSize();
        var top = _peopleScroll.GlobalPosition / _scale;
        var isOverBar = _buildFrame.GlobalPosition.X / _scale < top.X + wanted.X + 24;
        var available = (isOverBar ? _buildFrame.GlobalPosition.Y / _scale : Size.Y) - top.Y - (isOverBar ? 16 : 24);
        var isScrolling = wanted.Y > available;
        _peopleScroll.CustomMinimumSize = new Vector2(wanted.X + (isScrolling ? 14 : 0), Mathf.Min(wanted.Y, available));

        // Uma linha por quadro: cada uma se atualiza várias vezes por segundo, e o custo não cresce com o grupo.
        if (_people.GetChildCount() > 0)
        {
            _nextRow = (_nextRow + 1) % _people.GetChildCount();
            (_people.GetChild(_nextRow) as PersonRow)?.Refresh(colony);
        }

        RefreshBuildBar(colony, placing, demolishing, isChoosingCamp);
        RefreshReports(colony);
        RefreshAim(colony, delta);
        RefreshGuide(Guide.Next(colony), colony, delta);
        RefreshReportsColumn(colony);
        FitReports();
        FitMessages();
        RefreshHints(colony, delta);

        // Um aviso novo espera a decisão que está aberta e o painel que chega até ele.
        var isToastWaiting = IsDialogOpen || IsUnderPanel(_toastPanel);
        _toastLeft -= isToastWaiting ? 0 : delta;
        RefreshNotices();
        _toastPanel.Position = new Vector2(_toastPanel.Position.X, _noticePanel.Visible ? Math.Max(ToastTop, _noticePanel.GetRect().End.Y + 6) : ToastTop);
        _toastPanel.Visible = _toastLeft > 0 && !isToastWaiting;

        // Parado sem querer, o jogo parece travado: o aviso fica até o tempo voltar a correr.
        // Um aviso de várias linhas empurra o da pausa para baixo.
        var lowest = _toastPanel.Visible ? _toastPanel : _noticePanel;
        var pauseTop = lowest.Visible ? Math.Max(PauseTop, lowest.GetRect().End.Y + 6) : PauseTop;
        _pausePanel.Position = new Vector2(_pausePanel.Position.X, pauseTop);
        _pausePanel.Visible = speed == 0 && !IsBlocking && !colony.IsOver && !IsUnderPanel(_pausePanel);
        _pausePanel.Modulate = new Color(1, 1, 1, 0.8f + (0.2f * Mathf.Sin((float)_pulse * 3f)));
    }

    public void ShowCell(string text) => _cell.Text = text;

    public void ShowToast(string text, NoticeFamily family = NoticeFamily.None)
    {
        _toast.Text = Notices.SignOf(family) + text;

        // A borda e o sinal dizem o mesmo que o som: algo a resolver ou perigo agora.
        var style = (StyleBoxFlat)_toastPanel.GetThemeStylebox("panel");
        style.BorderColor = Notices.ColorOf(family);
        style.SetBorderWidthAll(family >= NoticeFamily.Problem ? 2 : 0);
        _toastLeft = ToastSeconds;
    }

    /// <summary>
    /// Espaço e Enter fecham um aviso que só pede para continuar. Uma pergunta de verdade precisa do clique, e um aviso que
    /// acabou de abrir espera um instante, para não sumir com a tecla que o jogador já apertava.
    /// </summary>
    public void ContinueDialog()
    {
        if (Time.GetTicksMsec() - _dialogOpenedAt > DialogGuardMsec
            && (_coldShade.Visible ? _coldNight.Answers : _dialogButtons.GetChildren().OfType<Button>()).LastOrDefault() is { Text: "Continuar" or "Começar" } button)
        {
            button.EmitSignal(BaseButton.SignalName.Pressed);
        }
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

        _dialogOpenedAt = Time.GetTicksMsec();
        _dialog.Visible = true;
        HideBehindDialog(true);
    }

    internal static bool IsResourceShown(Colony colony, ResourceKind resource) => resource switch
    {
        ResourceKind.Food => colony.IsNeedKnown(NeedKind.Food),
        ResourceKind.Wood => colony.IsAvailable(Assignment.Wood) || colony.Stock[resource] > 0,
        ResourceKind.Hide => colony.IsHuntingKnown,
        ResourceKind.Stone => colony.IsAvailable(Assignment.Stone) || colony.Stock[resource] > 0,
        _ => true,
    };

    private void CloseDialog()
    {
        _coldShade.Visible = false;
        _dialog.Visible = false;
        HideBehindDialog(false);
        foreach (var child in _dialogButtons.GetChildren())
        {
            _dialogButtons.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void RefreshBuildBar(Colony colony, BuildingKind? placing, bool demolishing, bool isChoosingCamp)
    {
        foreach (var (kind, button) in _buildButtons)
        {
            var rule = colony.Rules.Buildings[kind];
            var missing = Texts.Cost(
                rule.WoodCost - colony.Stock[ResourceKind.Wood], rule.StoneCost - colony.Stock[ResourceKind.Stone]);
            button.Visible = colony.IsAvailable(kind) && !colony.HasReachedLimit(kind);
            var name = kind switch
            {
                BuildingKind.Tent => "Sua barraca",
                BuildingKind.Storehouse when colony.Buildings.Any(b => b.Kind == kind) => "Mais um armazém",
                BuildingKind.Storehouse => "Armazém central",
                BuildingKind.Workshop => "Sua oficina",
                _ => Texts.Name(kind),
            };
            var coins = kind == BuildingKind.Workshop ? colony.Rules.Businesses.OpenCoins : 0;
            var isPoor = coins > 0 && colony.PurseOf(colony.Founder) < coins;
            missing = !isPoor ? missing : missing == "" ? "moedas" : $"{missing} e moedas";
            button.Text = $"{name} ({Texts.Cost(rule.WoodCost, rule.StoneCost)}{(coins > 0 ? $" e {Texts.Coins(coins)}" : "")}{(colony.SavingFor == kind ? "; guardando" : "")}{(missing != "" ? $"; faltam {missing}" : "")})";
            button.Disabled = missing != "" && placing != kind;
            button.SetPressedNoSignal(placing == kind);
        }

        _camp.Visible = colony.Mission == MissionStage.Landing;
        _camp.SetPressedNoSignal(isChoosingCamp);
        _fire.Visible = !colony.IsFireBuilt && colony.Mission != MissionStage.Landing;
        var shortOfWood = colony.IsFireLaid ? 0 : Math.Max(0, colony.Rules.FirstMission.FireWood - colony.Stock[ResourceKind.Wood]);
        _fire.Text = $"Acender a fogueira ({Texts.Cost(colony.Rules.FirstMission.FireWood, 0)}{(shortOfWood > 0 ? $"; faltam {Texts.Cost(shortOfWood, 0)}" : "")})";
        _fire.Disabled = shortOfWood > 0;
        _demolish.Visible = colony.Buildings.Count > 0;
        _demolish.SetPressedNoSignal(demolishing);
        _tools.Visible = colony.IsCraftingKnown;
        _toolFrame.Visible = _tools.Visible && _tools.ButtonPressed;
        if (_toolFrame.Visible)
        {
            _toolPanel.Refresh(colony);
        }

        _priorities.Visible = colony.IsSettlement;
        _priorityFrame.Visible = _priorities.Visible && _priorities.ButtonPressed;
        if (_priorityFrame.Visible)
        {
            _priorityPanel.Refresh(colony);
        }

        _accounts.Visible = colony.IsLedgerKnown;
        _stockFrame.Visible = _accounts.Visible && _accounts.ButtonPressed;
        if (_stockFrame.Visible)
        {
            _stockPanel.Refresh(colony);
        }

        // O livro abre depois da primeira noite, quando já há o que contar.
        _chronicle.Visible = colony.Mission is MissionStage.None or MissionStage.Over;
        _chronicleFrame.Visible = _chronicle.Visible && _chronicle.ButtonPressed;
        if (_chronicleFrame.Visible)
        {
            _chroniclePanel.Refresh(colony);
        }

        _newspaper.Visible = colony.Editions.Count > 0;
        _newspaper.Text = colony.Editions.Count > _editionSeen ? "Jornal (folha nova)" : "Jornal";
        _newspaperFrame.Visible = _newspaper.Visible && _newspaper.ButtonPressed;
        if (_newspaperFrame.Visible)
        {
            _editionSeen = colony.Editions.Count;
            _newspaperPanel.Refresh(colony);

            // Abaixo da barra de cima e acima da de baixo, com as margens do papel.
            _newspaperPanel.Fit((_buildFrame.GlobalPosition.Y / _scale) - 80);
        }

        _knowledgeFrame.Visible = _knowledge.ButtonPressed;
        if (_knowledgeFrame.Visible)
        {
            _knowledgePanel.Refresh(colony);
        }

        _drop.Visible = placing is not null || demolishing || isChoosingCamp;
        RefreshThing(colony);

        var buttons = _buildBar.GetChildren().OfType<Control>().Where(c => c.Visible).ToList();
        _buildBar.CustomMinimumSize = new Vector2(
            Math.Min(Math.Min(BuildBarWidth, Size.X - 48), buttons.Sum(b => b.GetCombinedMinimumSize().X + _buildBar.GetThemeConstant("h_separation"))), 0);
    }

    /// <summary>A coluna da direita cede lugar ao painel aberto embaixo dela: encolhe e rola, ou some se não sobra espaço.</summary>
    private void FitReports()
    {
        var open = Frames.FirstOrDefault(f => f.Visible);
        var wanted = _reportsScroll.GetChild<Control>(0).GetCombinedMinimumSize();
        var top = _reportsScroll.GlobalPosition.Y / _scale;
        // As margens do quadro e um respiro até o painel de baixo.
        var floor = open?.GlobalPosition.Y / _scale ?? Size.Y;
        if (_buildFrame.GetGlobalRect().End.X > _reportsFrame.GlobalPosition.X)
        {
            floor = Math.Min(floor, _buildFrame.GlobalPosition.Y / _scale);
        }

        var available = floor - top - 24;
        var isScrolling = wanted.Y > available;
        // A barra de baixo some no menu inicial e na chegada, e a coluna some junto.
        _reportsFrame.Visible = _buildFrame.Visible && available >= MinReportsHeight;
        _reportsScroll.CustomMinimumSize = new Vector2(wanted.X + (isScrolling ? 14 : 0), Mathf.Min(wanted.Y, available));
        _reportsFrame.ResetSize();
    }

    /// <summary>Um só painel para o que está escolhido: o da pessoa, o da roda ou o das construções e objetos.</summary>
    private void RefreshThing(Colony colony)
    {
        var person = Selected is { Kind: ThingKind.Person } chosen
            ? colony.People.Concat(colony.Visitors).FirstOrDefault(p => p.Id == chosen.Id && p.IsAlive) : null;
        var isCircle = Selected is { Kind: ThingKind.Building } place
            && colony.Buildings.Any(b => b.Id == place.Id && b is { Kind: BuildingKind.Benches, IsComplete: true });
        var sheet = person is null && !isCircle && Selected is { } thing ? Texts.Describe(thing, colony) : null;
        if (person is null && !isCircle && sheet is null)
        {
            // O que foi demolido, caçado ou partiu leva o painel e o destaque com ele.
            if (Selected is not null && _isThingShown)
            {
                ShowToast("O que você estava vendo não está mais aqui.");
            }

            ClearSelection();
        }

        _personFrame.Visible = _isThingShown && person is not null;
        if (_personFrame.Visible)
        {
            _personPanel.Refresh(colony, person!);

            // Entre a barra de cima e a de baixo, com as margens do papel.
            _personPanel.Fit(new Vector2(Size.X - 44, (_buildFrame.GlobalPosition.Y / _scale) - 64));
        }

        _circleFrame.Visible = _isThingShown && isCircle;
        if (_circleFrame.Visible)
        {
            _circlePanel.Refresh(colony);
        }

        _thingFrame.Visible = _isThingShown && sheet is not null;
        if (_thingFrame.Visible)
        {
            _thingPanel.Refresh(colony, sheet!);
        }
    }

    private void RefreshGuide(Objective? objective, Colony colony, double delta)
    {
        _guide.Visible = objective is not null;
        _hear.Visible = objective?.Kind == ObjectiveKind.AnswerProposal;
        if (_hear.Visible && colony.Proposal is { } proposal)
        {
            _hear.Text = $"Ouvir {Texts.NameOf(colony, proposal.PersonId)}";
        }

        if (objective is not null)
        {
            var (title, howTo) = Texts.Describe(objective, colony.IsSettlement);

            // Uma conquista longa já está na meta, logo acima: aqui fica só como chegar a ela.
            _objective.Visible = objective.Kind != ObjectiveKind.ReachMilestone;
            (_objective.Text, _howTo.Text) = (Texts.ForLeader(title, colony), Texts.ForLeader(howTo, colony));
        }

        // O botão que o passo pede pulsa, para ser fácil de achar.
        _pulse += delta;
        var glow = 1f + (0.45f * Mathf.Abs(Mathf.Sin((float)_pulse * 3f)));
        foreach (var (kind, button) in _buildButtons)
        {
            var isNext = (kind, objective?.Kind) is
                (BuildingKind.Tent, ObjectiveKind.PlaceTent) or (BuildingKind.Storehouse, ObjectiveKind.PlaceWarehouse)
                or (BuildingKind.Workbench, ObjectiveKind.PlaceWorkbench) or (BuildingKind.Benches, ObjectiveKind.PlaceBenches)
                or (BuildingKind.HenHouse, ObjectiveKind.PlaceHenHouse) or (BuildingKind.PigPen, ObjectiveKind.PlacePigPen)
                or (BuildingKind.Torch, ObjectiveKind.PlaceTorch) or (BuildingKind.Market, ObjectiveKind.PlaceMarket)
                or (BuildingKind.Board, ObjectiveKind.PlaceBoard) or (BuildingKind.Field, ObjectiveKind.PlaceField)
                || (objective?.Kind == ObjectiveKind.PlaceProposed && objective.Building == kind);
            button.Modulate = isNext ? new Color(glow, glow, glow) : Colors.White;
        }

        _camp.Modulate = objective?.Kind == ObjectiveKind.ChooseCamp && !_camp.ButtonPressed ? new Color(glow, glow, glow) : Colors.White;
        _fire.Modulate = objective?.Kind == ObjectiveKind.LightFire && !colony.IsFireLaid ? new Color(glow, glow, glow) : Colors.White;
        RefreshMission(colony);
        RefreshWeek(colony);
        _priorities.Modulate = objective?.Kind == ObjectiveKind.SetPriorities && !_priorities.ButtonPressed ? new Color(glow, glow, glow) : Colors.White;
        ToolKind? nextTool = objective?.Kind switch
        {
            ObjectiveKind.CraftAxe => ToolKind.Axe,
            ObjectiveKind.CraftBucket => ToolKind.Bucket,
            ObjectiveKind.CraftRod => ToolKind.FishingRod,
            ObjectiveKind.CraftSpear => ToolKind.Spear,
            ObjectiveKind.CraftCoat => ToolKind.Coat,
            _ => null,
        };
        _tools.Modulate = nextTool is not null && !_tools.ButtonPressed ? new Color(glow, glow, glow) : Colors.White;
        _toolPanel.Highlight(nextTool, new Color(glow, glow, glow));
    }

    private void RefreshMission(Colony colony)
    {
        IReadOnlyList<(MissionGoal Goal, int Progress, int Target)> goals = colony.Mission == MissionStage.Over ? [] : Guide.MissionGoals(colony);
        _mission.Visible = goals.Count > 0;
        foreach (var (goal, progress, target) in goals)
        {
            var label = _missionGoals[goal];
            var isDone = progress >= target;
            label.Text = $"{(isDone ? "✓" : "•")} {Texts.Describe(goal)}{(target > 1 && !isDone ? $": {progress} de {target}" : "")}";
            label.Modulate = isDone ? new Color("8fae6b") : Colors.White;
        }
    }

    /// <summary>Os objetivos de hoje e o que ficou de antes, com a lista refeita só quando algo muda.</summary>
    private void RefreshWeek(Colony colony)
    {
        var tasks = Guide.WeekTasks(colony);
        _week.Visible = tasks.Count > 0;
        var shown = string.Join("\n", tasks.Select(t => Texts.Describe(t, colony)));
        if (tasks.Count == 0 || shown == _weekShown)
        {
            return;
        }

        _weekShown = shown;
        _weekTitle.Text = Texts.WeekTitle(colony.Time.Day);
        foreach (var child in _weekTasks.GetChildren())
        {
            _weekTasks.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var task in tasks)
        {
            var label = new Label
            {
                Text = Texts.Describe(task, colony),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(230, 0),
                Modulate = task.IsDone ? new Color("8fae6b") : task.IsLate ? new Color("cfae6c") : Colors.White,
            };
            label.AddThemeFontSizeOverride("font_size", 12);
            _weekTasks.AddChild(label);
        }
    }

    private void RefreshReports(Colony colony)
    {
        var alerts = colony.GetAlerts();
        _alerts.Text = alerts.Count == 0
            ? "Tudo sob controle"
            : string.Join("\n", alerts.Select(a => (a.IsCritical ? "! " : "• ") + Texts.Describe(a, colony)));
        _alerts.Modulate = alerts.Any(a => a.IsCritical)
            ? new Color("d9735c")
            : alerts.Count > 0 ? new Color("cfae6c") : new Color("9aa884");
        _events.Text = string.Join("\n", colony.Events
            .Where(e => e.Kind != EventKind.NodeDepleted || e.PersonId == colony.Founder.Id)
            .Reverse()
            .Select(e => (Text: $"Dia {new GameTime(e.Minute).Day}: {Texts.Describe(e, colony)}".Replace("[", "[lb]"),
                IsFollowed: colony.Followed.Any(id => id == e.PersonId || id == e.OtherId)))

            // Fatos repetidos no mesmo dia contam uma vez, para não esconder as novidades.
            .Distinct()
            .Take(_week.Visible ? WeekEvents : VisibleEvents)

            // O que envolve quem o jogador acompanha aparece em destaque.
            .Select(e => e.IsFollowed ? $"[color=#ecc873]{e.Text}[/color]" : e.Text));

        (var wasAnnounced, _isAnnounced) = (_isAnnounced, false);
        var latest = colony.Events.LastOrDefault();
        if (latest is not null && !ReferenceEquals(latest, _lastEvent))
        {
            // De vários fatos no mesmo instante, aparece o mais grave; entre iguais, o mais novo.
            var fresh = colony.Events.Reverse().TakeWhile(e => !ReferenceEquals(e, _lastEvent)).Where(e => e.Kind != EventKind.NodeDepleted).ToList();
            _lastEvent = latest;

            // O que ganhou um aviso com botão não precisa de outro dizendo o mesmo, a não ser que haja perigo.
            var shown = fresh.MaxBy(Notices.Of);
            if (shown is not null && (!wasAnnounced || Notices.Of(shown) == NoticeFamily.Danger))
            {
                ShowToast(Texts.Describe(shown, colony), Notices.Of(shown));
            }
        }
    }

    private void AddTopBar()
    {
        var bar = _topBar;
        bar.AddThemeConstantOverride("separation", 10);
        bar.AddChild(_clock);
        bar.AddChild(_temperature);
        var speeds = new HBoxContainer();
        for (var i = 0; i < SpeedNames.Length; i++)
        {
            var speed = i;
            var button = CreateButton(SpeedNames[i], toggle: true);
            button.TooltipText = SpeedNames[i];
            button.Pressed += () => SpeedChosen?.Invoke(speed);
            _speedButtons.Add(button);
            speeds.AddChild(button);
        }

        bar.AddChild(speeds);
        _stock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _stock.AddThemeConstantOverride("separation", 10);
        foreach (var resource in Enum.GetValues<ResourceKind>())
        {
            var item = new HBoxContainer { TooltipText = Texts.Name(resource) };
            item.AddChild(new TextureRect
            {
                Texture = Sprites.Icon(resource),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            });
            item.GuiInput += click =>
            {
                if (_accounts.Visible && click is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    OpenStock(resource);
                }
            };
            var amount = new Label();
            item.AddChild(amount);
            _stock.AddChild(item);
            _stockItems[resource] = (item, amount);
        }

        bar.AddChild(_stock);
        var menu = _menuButton;
        menu.TooltipText = "Salvar, carregar, opções e sair (Esc)";
        menu.Pressed += () => MenuChosen?.Invoke();
        bar.AddChild(menu);
        _soundButton.Name = "Sound";
        _soundButton.TooltipText = "Volume da música e dos sons";
        bar.AddChild(_soundButton);
        _panels.Add(AddPanel(bar, LayoutPreset.TopWide));
    }

    private void AddSidePanels()
    {
        var lists = new VBoxContainer();
        lists.AddThemeConstantOverride("separation", 0);
        lists.AddChild(_people);
        lists.AddChild(_houses);
        _peopleScroll.AddChild(lists);
        var list = new VBoxContainer();
        list.AddChild(_peopleHeader);
        AddPeopleTabs(list);
        list.AddChild(_peopleScroll);
        _peopleHeader.Pressed += () => ChooseColumns(!_isPeopleOpen, _isReportsOpen);
        _reportsHeader.Pressed += () => ChooseColumns(_isPeopleOpen, !_isReportsOpen);
        var group = AddPanel(list, LayoutPreset.TopLeft);
        _peopleFrame = group;
        group.Position = new Vector2(10, 46);
        _panels.Add(group);

        var reports = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        var next = new Label { Text = "Próximo passo" };
        next.AddThemeFontSizeOverride("font_size", 11);
        next.Modulate = new Color(1, 1, 1, 0.7f);
        _guide.AddChild(next);
        _reportsDetails.Add(next);
        _objective.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _objective.CustomMinimumSize = new Vector2(230, 0);
        _guide.AddChild(_objective);
        _howTo.AddThemeFontSizeOverride("font_size", 12);
        _howTo.CustomMinimumSize = new Vector2(230, 0);
        _guide.AddChild(_howTo);
        _reportsDetails.Add(_howTo);
        _hear.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _hear.Pressed += () => ProposalChosen?.Invoke();
        _guide.AddChild(_hear);
        _guide.AddChild(CreateDetailLine());
        reports.AddChild(CreateAim());
        foreach (var goal in Enum.GetValues<MissionGoal>())
        {
            var label = new Label();
            label.AddThemeFontSizeOverride("font_size", 12);
            _missionGoals[goal] = label;
            _mission.AddChild(label);
        }

        _mission.AddChild(new HSeparator());
        reports.AddChild(_mission);
        _weekTitle.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _weekTitle.CustomMinimumSize = new Vector2(230, 0);
        _week.AddChild(_weekTitle);
        _week.AddChild(_weekTasks);
        _week.AddChild(new HSeparator());
        reports.AddChild(_week);
        reports.AddChild(_guide);
        reports.AddChild(_situation);
        reports.AddChild(_alerts);
        reports.AddChild(CreateDetailLine());
        var eventsTitle = new Label { Text = "Acontecimentos" };
        reports.AddChild(eventsTitle);
        _reportsDetails.AddRange([_situation, eventsTitle, _events]);
        _events.CustomMinimumSize = new Vector2(230, 0);
        _events.AddThemeFontSizeOverride("normal_font_size", 11);
        _events.MouseFilter = MouseFilterEnum.Ignore;
        _alerts.AddThemeFontSizeOverride("font_size", 12);
        reports.AddChild(_events);
        _reportsScroll.AddChild(reports);
        var side = new VBoxContainer();
        side.AddChild(_reportsHeader);
        side.AddChild(_reportsScroll);
        var panel = AddPanel(side, LayoutPreset.TopRight);
        panel.GrowHorizontal = GrowDirection.Begin;
        panel.OffsetTop = 46;
        panel.OffsetRight = -12;
        _reportsFrame = panel;
        _panels.Add(panel);

        HSeparator CreateDetailLine()
        {
            var line = new HSeparator();
            _reportsDetails.Add(line);
            return line;
        }
    }

    private void AddBottomBar()
    {
        var box = new VBoxContainer();
        SetIcon(_camp, "camp");
        _camp.Pressed += () => CampChosen?.Invoke();
        _buildBar.AddChild(_camp);
        SetIcon(_fire, "fire");
        _fire.Pressed += () => FireChosen?.Invoke();
        foreach (var kind in Enum.GetValues<BuildingKind>())
        {
            var button = CreateButton("", toggle: true);
            SetIcon(button, "hammer");
            button.Pressed += () => BuildChosen?.Invoke(kind);
            _buildButtons[kind] = button;
            _buildBar.AddChild(button);
        }

        _buildBar.AddChild(_fire);
        SetIcon(_priorities, "priorities");
        _buildBar.AddChild(_priorities);
        _priorityPanel.PriorityChosen += (goal, level) => PriorityChosen?.Invoke(goal, level);

        _priorityPanel.FeastChosen += () => FeastChosen?.Invoke();
        SetIcon(_accounts, "stock");
        _buildBar.AddChild(_accounts);
        _stockPanel.Businesses.WageChosen += wage => WageChosen?.Invoke(wage);
        _stockPanel.Businesses.GoodChosen += good => GoodChosen?.Invoke(good);
        _stockPanel.Coins.SharingChosen += fromChest => SharingChosen?.Invoke(fromChest);
        _stockPanel.Bank.ErrandChosen += errand => BankErrandChosen?.Invoke(errand);
        _stockPanel.Bank.ChestMoved += toBank => ChestMoved?.Invoke(toBank);
        _stockPanel.SavingChosen += kind => SavingChosen?.Invoke(kind);
        SetIcon(_chronicle, "chronicle");
        _chroniclePanel.PersonChosen += FollowStory;
        _chroniclePanel.PlaceChosen += place => PlaceChosen?.Invoke(place);
        _buildBar.AddChild(_chronicle);

        SetIcon(_newspaper, "newspaper");
        _buildBar.AddChild(_newspaper);
        _newspaper.Toggled += _ => _newspaperPanel.Reset();
        _newspaperPanel.Closed += () => _newspaper.ButtonPressed = false;
        _newspaperPanel.NewsChosen += FollowNews;

        // Os painéis ocupam o mesmo lugar: abrir um fecha os outros.
        foreach (var tab in Tabs)
        {
            tab.Toggled += isOpen =>
            {
                foreach (var other in Tabs.Where(t => isOpen && t != tab))
                {
                    other.ButtonPressed = false;
                }

                _isThingShown &= !isOpen;
            };
        }

        _circlePanel.Closed += () => CloseThing();
        _personPanel.Closed += () => CloseThing();
        _thingPanel.Closed += () => CloseThing();
        _thingPanel.CraftChosen += kind => CraftChosen?.Invoke(kind);
        _thingPanel.CommandChosen += command =>
        {
            if (Selected is { } thing)
            {
                CommandChosen?.Invoke(thing, command);
            }
        };
        _personPanel.StayChosen += () => StayChosen?.Invoke();
        _personPanel.HelpChosen += () => HelpChosen?.Invoke();
        _personPanel.FollowToggled += id => FollowToggled?.Invoke(id);
        _personPanel.FindChosen += id => FindChosen?.Invoke(id);
        _personPanel.MarriageChosen += id => MarriageChosen?.Invoke(id);
        _personPanel.HeirChosen += id => HeirChosen?.Invoke(id);
        SetIcon(_knowledge, "knowledge");
        _knowledge.TooltipText = "O que o jogo já explicou, para reler quando quiser";
        _buildBar.AddChild(_knowledge);
        SetIcon(_tools, "axe");
        _buildBar.AddChild(_tools);
        _toolPanel.CraftChosen += kind => CraftChosen?.Invoke(kind);
        SetIcon(_demolish, "demolish");
        _demolish.Pressed += () => DemolishChosen?.Invoke();
        _buildBar.AddChild(_demolish);
        _drop.Name = "Drop";
        _drop.TooltipText = "Desistir da obra, da demolição ou do lugar que você está escolhendo (Esc)";
        _drop.Pressed += () => ToolDropped?.Invoke();
        _buildBar.AddChild(_drop);
        box.AddChild(_buildBar);
        box.AddChild(_cell);
        _help.AddThemeFontSizeOverride("font_size", 11);
        _help.Modulate = new Color(1, 1, 1, 0.7f);
        AddCameraButtons();
        var foot = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        foot.AddThemeConstantOverride("separation", 12);
        foot.AddChild(_cameraButtons);
        foot.AddChild(_help);
        box.AddChild(foot);
        var panel = CreatePanel();
        panel.AddChild(box);
        panel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _buildFrame = panel;

        // A coluna encosta o painel embaixo e o deixa encolher quando os botões somem.
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(column);
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        column.OffsetBottom = -10;
        _panelColumn = column;

        // Os painéis abrem à direita, para não cobrir a lista de moradores.
        (column.OffsetLeft, column.OffsetRight) = (12, -12);
        _toolFrame = CreatePanel();
        _toolFrame.AddChild(_toolPanel);
        _toolFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _toolFrame.Visible = false;
        column.AddChild(_toolFrame);
        _priorityFrame = CreatePanel();
        _priorityFrame.AddChild(_priorityPanel);
        _priorityFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _priorityFrame.Visible = false;
        column.AddChild(_priorityFrame);
        _stockFrame = CreatePanel();
        _stockFrame.AddChild(_stockPanel);
        _stockFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _stockFrame.Visible = false;
        column.AddChild(_stockFrame);
        _chronicleFrame = CreatePanel();
        _chronicleFrame.AddChild(_chroniclePanel);
        _chronicleFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _chronicleFrame.Visible = false;
        column.AddChild(_chronicleFrame);
        _newspaperFrame = CreatePanel();
        _newspaperFrame.AddThemeStyleboxOverride("panel", NewspaperPanel.Paper());
        _newspaperFrame.AddChild(_newspaperPanel);
        _newspaperFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _newspaperFrame.Visible = false;
        column.AddChild(_newspaperFrame);
        _knowledgeFrame = CreatePanel();
        _knowledgeFrame.AddChild(_knowledgePanel);
        _knowledgeFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _knowledgeFrame.Visible = false;
        column.AddChild(_knowledgeFrame);
        _personFrame = CreatePanel();
        _personFrame.AddChild(_personPanel);
        _personFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _personFrame.Visible = false;
        column.AddChild(_personFrame);
        _circleFrame = CreatePanel();
        _circleFrame.AddChild(_circlePanel);
        _circleFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _circleFrame.Visible = false;
        column.AddChild(_circleFrame);
        _thingFrame = CreatePanel();
        _thingFrame.AddChild(_thingPanel);
        _thingFrame.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _thingFrame.Visible = false;
        column.AddChild(_thingFrame);

        // Quase opacos: com o texto grande, passam por cima dos painéis dos lados.
        // A folha do jornal fica de fora: é papel claro, com tinta escura.
        foreach (var frame in new[] { _toolFrame, _priorityFrame, _stockFrame, _chronicleFrame, _knowledgeFrame, _personFrame, _circleFrame, _thingFrame })
        {
            ((StyleBoxFlat)frame.GetThemeStylebox("panel")).BgColor = new Color(0.075f, 0.068f, 0.058f, 0.95f);
        }
        column.AddChild(panel);
        _panels.Add(panel);
    }

    /// <summary>A câmera sem teclado e sem roda, para quem joga com uma mão só.</summary>
    private void AddCameraButtons()
    {
        _turnButtons.Add(Hold("turn_left", "Girar a câmera para um lado", "camera_turn_left"));
        _turnButtons.Add(Hold("turn_right", "Girar a câmera para o outro lado", "camera_turn_right"));
        Add("zoom_in", "Aproximar").Pressed += () => Send("camera_zoom_in");
        Add("zoom_out", "Afastar").Pressed += () => Send("camera_zoom_out");
        Add("founder", "Acompanhar o fundador de novo").Pressed += () => FounderChosen?.Invoke();

        Button Add(string icon, string hint)
        {
            var button = CreateButton("");
            button.Name = $"Camera_{icon}";
            SetIcon(button, icon);
            button.TooltipText = hint;
            _cameraButtons.AddChild(button);
            return button;
        }

        Button Hold(string icon, string hint, string action)
        {
            var button = Add(icon, hint);
            button.ButtonDown += () => Input.ActionPress(action);
            button.ButtonUp += () => Input.ActionRelease(action);
            return button;
        }

        static void Send(string action) => Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
    }

    /// <summary>Da notícia para o que ela conta: o negócio, as moedas ou a pessoa, na ficha e no mapa.</summary>
    private void FollowNews(NewsItem item)
    {
        if (item.BusinessId is not null)
        {
            OpenBusinesses();
        }
        else if (item.AboutBank)
        {
            OpenBank();
        }
        else if (item.AboutCoins)
        {
            OpenCoins();
        }
        else if (item.PersonId is { } id)
        {
            FindChosen?.Invoke(id);
            OpenPerson(id);
        }
        else if (item.Place is { } place)
        {
            PlaceChosen?.Invoke(place);
        }
    }

    private void AddSoundPanel()
    {
        _soundPanel.Changed += (music, effects, isMuted) => SoundChanged?.Invoke(music, effects, isMuted);
        _soundFrame = AddPanel(_soundPanel, LayoutPreset.TopRight);

        // Opaco, porque abre por cima do painel de acontecimentos.
        ((StyleBoxFlat)_soundFrame.GetThemeStylebox("panel")).BgColor = new Color(0.09f, 0.12f, 0.15f);
        _soundFrame.GrowHorizontal = GrowDirection.Begin;
        _soundFrame.OffsetTop = 58;
        _soundFrame.OffsetRight = -12;
        _soundFrame.Visible = false;
        _soundButton.Toggled += isOpen => _soundFrame.Visible = isOpen;
    }

    private void ListenToButton(Node node)
    {
        // Um botão que sai da tela e volta, como o de silenciar no menu, já está ligado.
        if (node is BaseButton button && IsAncestorOf(button) && !button.HasMeta(ClickMeta))
        {
            button.SetMeta(ClickMeta, true);
            button.Pressed += () => Clicked?.Invoke();
        }
    }

    private void AddToast()
    {
        _toast.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _toast.CustomMinimumSize = new Vector2(MessageWidth, 0);
        _toastPanel = AddPanel(_toast, LayoutPreset.CenterTop);
        _toastPanel.GrowHorizontal = GrowDirection.Both;
        _toastPanel.OffsetTop = ToastTop;
        _toastPanel.MouseFilter = MouseFilterEnum.Ignore;
        _toastPanel.Visible = false;
        _pauseText.AddThemeColorOverride("font_color", new Color("ecc873"));
        _pausePanel.AddChild(_pauseText);
        AddChild(_pausePanel);
        _pausePanel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _pausePanel.GrowHorizontal = GrowDirection.Both;
        _pausePanel.OffsetTop = PauseTop;
        _pausePanel.MouseFilter = MouseFilterEnum.Ignore;
        _pausePanel.Visible = false;
    }

    private void SetArrivalMode(bool isArriving)
    {
        HideHints();
        foreach (var panel in _panels)
        {
            panel.Visible = !isArriving;
        }

        _narration.Visible = isArriving;
    }

    private void AddDialog()
    {
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // Quase opaco, porque pode ficar por cima de outro painel.
        var panel = CreatePanel(0.96f);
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

    internal static PanelContainer CreatePanel(float opacity = 0.74f)
    {
        var style = new StyleBoxFlat { BgColor = new Color(0.075f, 0.068f, 0.058f, opacity) };
        style.SetCornerRadiusAll(2);
        style.SetContentMarginAll(7);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    /// <summary>Sem foco, para o Espaço pausar o jogo em vez de repetir o último botão.</summary>
    internal static Button CreateButton(string text, bool toggle = false)
    {
        var button = new Button { Text = text, ToggleMode = toggle, FocusMode = FocusModeEnum.None };
        button.AddThemeStyleboxOverride("normal", CreateButtonStyle(new Color("2b2721")));
        button.AddThemeStyleboxOverride("hover", CreateButtonStyle(new Color("403a30")));
        button.AddThemeStyleboxOverride("pressed", CreateButtonStyle(new Color("6b5630")));
        button.AddThemeStyleboxOverride("hover_pressed", CreateButtonStyle(new Color("7b6438")));
        button.AddThemeStyleboxOverride("disabled", CreateButtonStyle(new Color("1d1a16")));
        return button;
    }

    private static void SetIcon(Button button, string icon) => SetIcon(button, Sprites.Icon(icon), IconSize);

    internal static void SetIcon(Button button, Texture2D icon, int size)
    {
        button.Icon = icon;
        button.AddThemeConstantOverride("icon_max_width", size);
        button.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    private static StyleBoxFlat CreateButtonStyle(Color color)
    {
        var style = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 2,
            ContentMarginBottom = 2,
        };
        style.SetCornerRadiusAll(2);
        return style;
    }
}
