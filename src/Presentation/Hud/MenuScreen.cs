using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Infrastructure;
using NovosHorizontes.Presentation.Title;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Menu inicial, menu de pausa e as páginas de salvar, carregar e opções. Só mostra e avisa; quem age é a cena.</summary>
public partial class MenuScreen : ColorRect
{
    private const int ButtonWidth = 300;

    /// <summary>Folga entre a coluna e a borda da tela.</summary>
    private const float Margin = 22f;

    private static readonly Color PauseVeil = new(0.02f, 0.03f, 0.04f, 0.62f);

    private const double EnterSeconds = 0.18;

    private static readonly StringName ReadyMeta = "menu_ready";

    private readonly VBoxContainer _page = new() { CustomMinimumSize = new Vector2(470, 0) };
    private readonly TitleMenu _title = new();
    private readonly VBoxContainer _column = new() { Name = "Column" };
    private readonly Label _version = new() { Name = "Version" };
    private PanelContainer _panel = null!;
    private readonly SoundPanel _sound = new("Menu");
    private readonly Stack<Action> _history = new();
    private Action _current = () => { };
    private bool _isEntering;

    /// <summary>A ação que espera uma tecla nova, e o que aconteceu com a última troca.</summary>
    private string? _waiting;
    private string? _keyNote;
    private float _titleHeight;
    private (float Music, float Effects, bool IsMuted) _volumes;

    public MenuScreen()
    {
        Name = "Menu";
        Color = PauseVeil;
        Visible = false;
        _page.AddThemeConstantOverride("separation", 8);
        _sound.Changed += (music, effects, isMuted) => SoundChanged?.Invoke(music, effects, isMuted);
    }

    /// <summary>Se é o menu inicial, sem partida em andamento.</summary>
    public bool IsTitle { get; private set; }

    public Func<IReadOnlyList<SaveInfo>> Saves { get; set; } = () => [];

    /// <summary>As partidas que chegaram ao fim.</summary>
    public Func<IReadOnlyList<SaveInfo>> Families { get; set; } = () => [];

    public Func<SaveInfo, string> DescribeFamily { get; set; } = save => save.Name;

    /// <summary>Se a partida aberta já terminou: não há o que salvar nem o que perder.</summary>
    public Func<bool> IsStoryOver { get; set; } = () => false;

    public Func<SaveInfo, string> DescribeSave { get; set; } = save => save.Name;

    /// <summary>O resumo de uma partida que abre; nulo se ela está danificada ou é de outro cenário.</summary>
    public Func<SaveInfo, SaveSummary?> Summarize { get; set; } = _ => null;

    public DisplaySettings? Display { get; set; }

    public KeyBindings? Keys { get; set; }

    /// <summary>Outro item ficou escolhido, pelo mouse ou pelo teclado.</summary>
    public event Action? ItemSelected;

    public event Action? Resumed;

    /// <summary>Nome do fundador; vazio usa o do cenário.</summary>
    public event Action<FounderChoice>? NewGameChosen;

    public event Action<string>? SaveChosen;

    public event Action<string>? LoadChosen;

    /// <summary>O jogador quer rever uma família que já passou.</summary>
    public event Action<string>? FamilyChosen;

    public event Action? TitleChosen;

    public event Action? QuitChosen;

    public event Action<bool>? FullscreenChosen;

    public event Action<bool>? EdgePanChosen;

    public event Action<bool>? LessMotionChosen;

    public event Action<bool>? UnfocusedPauseChosen;

    /// <summary>O jogador trocou uma tecla ou voltou às do jogo.</summary>
    public event Action? KeysChanged;

    /// <summary>O jogador quer ver de novo as dicas dos controles.</summary>
    public event Action? HintsRestarted;

    public event Action<int>? TextSizeChosen;

    public event Action<int>? WorldChosen;

    public event Action<float, float, bool>? SoundChanged;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _title.Selected += Select;
        AddChild(_column);
        GetTree().NodeAdded += Prepare;
        _column.AddThemeConstantOverride("separation", 20);
        _column.AddChild(_title);
        _panel = new PanelContainer();
        _panel.AddThemeStyleboxOverride("panel", MenuStyle.Plate(0.9f, MenuStyle.OldGold with { A = 0.6f }));
        _panel.AddChild(_page);
        _column.AddChild(_panel);
        _column.MinimumSizeChanged += PlaceColumn;
        Resized += PlaceColumn;

        _version.Text = $"Versão {ProjectSettings.GetSetting("application/config/version").AsString()}";
        _version.AddThemeFontSizeOverride("font_size", 13);
        _version.AddThemeColorOverride("font_color", MenuStyle.Parchment with { A = 0.6f });
        AddChild(_version);
        _version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, (int)Margin);
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Prepare;

    /// <summary>Na abertura o menu fica à esquerda, sobre o mar; na pausa, no meio e sobre a partida escurecida.</summary>
    private void Arrange()
    {
        Color = IsTitle ? Colors.Transparent : PauseVeil;
        _title.Visible = IsTitle;
        _version.Visible = IsTitle;
        PlaceColumn();
    }

    /// <summary>Encolhe a coluna quando a janela é baixa ou estreita, para nenhum item sair da tela.</summary>
    private void PlaceColumn()
    {
        var size = _column.GetCombinedMinimumSize();
        if (size.X <= 0 || size.Y <= 0)
        {
            return;
        }

        // Na abertura o logotipo não muda de lugar entre uma página e outra, salvo se ela for mais alta que o menu.
        if (IsTitle && !_panel.Visible)
        {
            _titleHeight = size.Y;
        }

        var height = IsTitle ? Mathf.Max(size.Y, _titleHeight) : size.Y;
        var scale = Mathf.Min(1f, Mathf.Min((Size.X - (2 * Margin)) / size.X, (Size.Y - (2 * Margin)) / height));
        _column.Size = size;
        _column.Scale = Vector2.One * scale;
        var left = IsTitle ? Mathf.Max(Margin, Size.X * 0.065f) : (Size.X - (size.X * scale)) * 0.5f;
        _column.Position = new Vector2(Mathf.Min(left, Size.X - (size.X * scale) - Margin), (Size.Y - (height * scale)) * 0.5f).Round();
    }

    /// <summary>O painel de som não está na página quando ela fecha, e precisa sair junto com o menu.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && IsInstanceValid(_sound) && _sound.GetParent() is null)
        {
            _sound.Free();
        }

        base.Dispose(disposing);
    }

    public void ShowSound(float music, float effects, bool isMuted)
    {
        _volumes = (music, effects, isMuted);
        _sound.Show(music, effects, isMuted);
    }

    public void OpenTitle() => Open(isTitle: true, ShowTitle);

    public void OpenPause() => Open(isTitle: false, ShowPause);

    public void OpenSave() => Open(isTitle: false, ShowSave);

    public void OpenNewGame() => Open(isTitle: false, ShowNewGame);

    public void OpenLoad() => Open(isTitle: false, ShowLoad);

    public void Close()
    {
        Visible = false;
        _history.Clear();
        Clear();
    }

    /// <summary>Volta uma página ou, na primeira, à partida.</summary>
    public void GoBack()
    {
        if (_history.TryPop(out var previous))
        {
            _current = previous;
            previous();
        }
        else if (!IsTitle)
        {
            Close();
            Resumed?.Invoke();
        }
    }

    /// <summary>Pergunta antes de um passo que perde alguma coisa.</summary>
    public void Confirm(string question, string yes, Action action) => Go(() =>
    {
        Start(null);
        AddText(question);
        AddButton(yes, action);
        AddBack("Cancelar");
    });

    private void Open(bool isTitle, Action page)
    {
        IsTitle = isTitle;
        _title.Forget();
        Arrange();
        _history.Clear();
        _current = page;
        Visible = true;
        page();
    }

    private void Go(Action page)
    {
        _history.Push(_current);
        _current = page;
        page();
    }

    private void ShowTitle()
    {
        Clear();
        _panel.Visible = false;
        _title.ShowItems(true);
        var saves = Saves();
        var last = saves.Select(save => (save.Name, Summary: Summarize(save))).FirstOrDefault(s => s.Summary is not null);
        void Resume() => LoadChosen?.Invoke(last.Name);

        // A mais nova é de outra versão: continuar de uma mais antiga só com o jogador sabendo.
        var isNewestElsewhere = last.Summary is not null && saves[0].State == SaveState.OtherVersion;
        _title.Fill(last.Summary, () =>
        {
            if (isNewestElsewhere)
            {
                Confirm(
                    $"A sua partida mais recente, de {saves[0].SavedAt:dd/MM HH:mm}, está inteira, mas foi feita em outra versão do jogo" +
                    $"{(saves[0].GameVersion is { } version ? $", a {version}," : "")} e só abre nela.\n\n" +
                    $"Continuar de um salvamento mais antigo, do dia {last.Summary!.Day}?",
                    "Continuar mesmo assim", Resume);
            }
            else
            {
                Resume();
            }
        },
        [
            ("Nova Partida", true, () => Go(ShowNewGame)),
            ("Carregar Partida", saves.Count > 0, () => Go(ShowLoad)),
            .. Families().Count > 0 ? [(Texts.FamiliesTitle, true, () => Go(ShowFamilies))] : Array.Empty<(string, bool, Action)>(),
            ("Opções", true, () => Go(ShowOptions)),
            ("Controles", true, () => Go(ShowControls)),
            ("Sair", true, () => QuitChosen?.Invoke()),
        ]);
        Enter(_title, _title.FocusItem);
    }

    private void ShowNewGame()
    {
        Start("Nova partida");
        AddText("Você funda este lugar. Quem é você?");
        var picker = new FounderPicker();
        picker.Chosen += choice => NewGameChosen?.Invoke(choice);
        _page.AddChild(picker);
        picker.FocusName();
        AddButton("Embarcar", picker.Embark, primary: true);
        AddBack();
    }

    private void ShowPause()
    {
        Start("Jogo em pausa");
        var isOver = IsStoryOver();
        AddButton(isOver ? "Voltar à última página" : "Voltar ao jogo", GoBack);
        if (!isOver)
        {
            AddButton("Salvar partida", () => Go(ShowSave));
        }

        AddButton("Carregar partida", () => Go(ShowLoad));
        AddButton("Opções", () => Go(ShowOptions));
        AddButton("Controles", () => Go(ShowControls));
        AddButton("Menu inicial", () => TitleChosen?.Invoke());
        AddButton("Sair do jogo", () => QuitChosen?.Invoke());
        if (!isOver)
        {
            AddText("Ao sair, a partida é salva sozinha.", 12);
        }
    }

    private void ShowSave()
    {
        Start("Salvar partida");
        var saves = Saves().ToDictionary(s => s.Name);
        foreach (var (slot, index) in SaveStore.Slots.Select((slot, index) => (slot, index)))
        {
            var isUsed = saves.TryGetValue(slot, out var save);
            var button = AddWideButton($"{index + 1}. {(isUsed ? DescribeSave(save!) : "Espaço vazio")}", () =>
            {
                if (isUsed)
                {
                    Confirm(
                        $"O espaço {index + 1} já guarda uma partida:\n{DescribeSave(save!)}\n\nGravar por cima dela?",
                        "Gravar por cima", () => SaveChosen?.Invoke(slot));
                }
                else
                {
                    SaveChosen?.Invoke(slot);
                }
            });
            button.Disabled = save?.State == SaveState.OtherVersion;
        }

        AddBack();
    }

    private void ShowLoad()
    {
        Start("Carregar partida");
        var saves = Saves();
        if (saves.Count == 0)
        {
            AddText("Ainda não há partida salva.");
        }

        AddList(saves, "Load", DescribeSave, ChooseLoad);
        AddBack();
    }

    private void ShowFamilies()
    {
        Start(Texts.FamiliesTitle);
        AddText("Cada uma deixou uma vila e uma crônica. Escolha uma para rever.");
        AddList(Families(), "Family", DescribeFamily, family => FamilyChosen?.Invoke(family.Name));
        AddBack();
    }

    /// <summary>Uma linha por arquivo; os que esta versão não abre aparecem sem poder ser escolhidos.</summary>
    private void AddList(IReadOnlyList<SaveInfo> saves, string prefix, Func<SaveInfo, string> describe, Action<SaveInfo> choose)
    {
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var save in saves)
        {
            var button = GameHud.CreateButton(describe(save));
            button.Name = $"{prefix}_{save.Name}";
            button.Alignment = HorizontalAlignment.Left;
            button.Disabled = save.Game is null;
            button.Pressed += () => choose(save);
            list.AddChild(button);
        }

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, Mathf.Min(300, saves.Count * 40)),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(list);
        _page.AddChild(scroll);
    }

    private void ChooseLoad(SaveInfo save)
    {
        if (IsTitle || IsStoryOver())
        {
            LoadChosen?.Invoke(save.Name);
            return;
        }

        Confirm(
            $"Trocar a partida atual por esta?\n{DescribeSave(save)}\n\nA partida atual é salva sozinha antes da troca.",
            "Carregar", () => LoadChosen?.Invoke(save.Name));
    }

    private void ShowOptions()
    {
        Start("Opções");
        if (Display is { } display)
        {
            var fullscreen = GameHud.CreateButton(display.IsFullscreen ? $"Tela cheia: sim ({KeyBindings.NameOf("display_fullscreen")})" : $"Tela cheia: não ({KeyBindings.NameOf("display_fullscreen")})", toggle: true);
            fullscreen.Name = "Fullscreen";
            fullscreen.SetPressedNoSignal(display.IsFullscreen);
            fullscreen.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            fullscreen.CustomMinimumSize = new Vector2(ButtonWidth, 34);
            fullscreen.Pressed += () =>
            {
                FullscreenChosen?.Invoke(!display.IsFullscreen);
                RefreshOptions();
            };
            _page.AddChild(fullscreen);

            var edge = GameHud.CreateButton(display.HasEdgePan ? "Câmera anda na borda da tela: sim" : "Câmera anda na borda da tela: não", toggle: true);
            edge.Name = "EdgePan";
            edge.SetPressedNoSignal(display.HasEdgePan);
            edge.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            edge.CustomMinimumSize = new Vector2(ButtonWidth, 34);
            edge.Pressed += () =>
            {
                EdgePanChosen?.Invoke(!display.HasEdgePan);
                RefreshOptions();
            };
            _page.AddChild(edge);

            var away = GameHud.CreateButton(display.PausesUnfocused ? "Pausar ao trocar de janela: sim" : "Pausar ao trocar de janela: não", toggle: true);
            away.Name = "UnfocusedPause";
            away.SetPressedNoSignal(display.PausesUnfocused);
            away.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            away.CustomMinimumSize = new Vector2(ButtonWidth, 34);
            away.Pressed += () =>
            {
                UnfocusedPauseChosen?.Invoke(!display.PausesUnfocused);
                RefreshOptions();
            };
            _page.AddChild(away);

            var calm = GameHud.CreateButton(display.HasLessMotion ? "Reduzir movimento: sim" : "Reduzir movimento: não", toggle: true);
            calm.Name = "LessMotion";
            calm.TooltipText = "Painéis, avisos e câmera vão direto ao lugar, sem deslizar nem piscar. O mundo continua vivo.";
            calm.SetPressedNoSignal(display.HasLessMotion);
            calm.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            calm.CustomMinimumSize = new Vector2(ButtonWidth, 34);
            calm.Pressed += () =>
            {
                LessMotionChosen?.Invoke(!display.HasLessMotion);
                RefreshOptions();
            };
            _page.AddChild(calm);

            AddText("Tamanho do texto e dos painéis");
            var sizes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            string[] names = ["Normal", "Grande", "Muito grande", "Enorme"];
            for (var i = 0; i < names.Length; i++)
            {
                var size = i;
                var button = GameHud.CreateButton(names[i], toggle: true);
                button.Name = $"TextSize{i}";
                button.SetPressedNoSignal(display.TextSize == i);
                button.Pressed += () =>
                {
                    TextSizeChosen?.Invoke(size);
                    RefreshOptions();
                };
                sizes.AddChild(button);
            }

            _page.AddChild(sizes);

            AddText("Mundo (o 3D está em teste)");
            var worlds = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            for (var i = 0; i < DisplaySettings.WorldNames.Length; i++)
            {
                var world = i;
                var button = GameHud.CreateButton(DisplaySettings.WorldNames[i], toggle: true);
                button.Name = $"World{i}";
                button.SetPressedNoSignal(display.World == i);
                button.Pressed += () =>
                {
                    WorldChosen?.Invoke(world);
                    RefreshOptions();
                };
                worlds.AddChild(button);
            }

            _page.AddChild(worlds);
        }

        _sound.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _sound.Show(_volumes.Music, _volumes.Effects, _volumes.IsMuted);
        _page.AddChild(_sound);
        AddBack();
    }

    /// <summary>Refaz a página depois que o botão apertado termina o próprio sinal.</summary>
    public void RefreshOptions() => Rebuild(ShowOptions);

    private void Rebuild(Action page) => Callable.From(() =>
    {
        if (Visible && _current == page)
        {
            // O foco continua no botão que o jogador apertou.
            var focused = GetViewport().GuiGetFocusOwner()?.Name;
            page();
            _panel.Modulate = Colors.White;
            _isEntering = true;
            (_page.FindChild(focused ?? "", true, false) as Control)?.GrabFocus();
            _isEntering = false;
        }
    }).CallDeferred();

    private void ShowControls()
    {
        Start("Controles");
        Button? keysBack = null;
        AddText(Texts.MouseControls, 13, HorizontalAlignment.Left);
        if (Keys is { } keys)
        {
            AddText(_waiting is not null ? "Aperte a nova tecla, ou Esc para desistir." : _keyNote ?? "Teclas: escolha uma para trocar.", 14);
            var list = new GridContainer { Columns = 6 };
            list.AddThemeConstantOverride("h_separation", 10);
            list.AddThemeConstantOverride("v_separation", 3);

            // Três colunas, lidas de cima para baixo.
            var rows = (KeyBindings.Actions.Length + 2) / 3;
            foreach (var index in Enumerable.Range(0, rows * 3).OrderBy(i => i % rows).ThenBy(i => i))
            {
                if (index >= KeyBindings.Actions.Length)
                {
                    list.AddChild(new Control());
                    list.AddChild(new Control());
                    continue;
                }

                var (action, name) = KeyBindings.Actions[index];
                var label = new Label { Text = name };
                label.AddThemeFontSizeOverride("font_size", 13);
                list.AddChild(label);
                var button = GameHud.CreateButton(_waiting == action ? "..." : KeyBindings.NameOf(action), toggle: true);
                button.Name = $"Key_{action}";
                button.CustomMinimumSize = new Vector2(130, 0);
                button.SetPressedNoSignal(_waiting == action);
                button.Pressed += () =>
                {
                    (_waiting, _keyNote) = (action, null);
                    Rebuild(ShowControls);
                };
                list.AddChild(button);
            }

            _page.AddChild(list);
            if (keys.IsChanged)
            {
                keysBack = AddButton("Voltar às teclas do jogo", () =>
                {
                    keys.Reset();
                    (_waiting, _keyNote) = (null, "As teclas do jogo voltaram.");
                    KeysChanged?.Invoke();
                    Rebuild(ShowControls);
                });
            }
        }

        var hints = AddButton("Mostrar as dicas de novo", () =>
        {
            HintsRestarted?.Invoke();
            (_waiting, _keyNote) = (null, Texts.HintsRestarted);
            Rebuild(ShowControls);
        });
        if (keysBack is not null)
        {
            // Lado a lado, para a página caber em uma janela pequena.
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", 10);
            foreach (var button in new[] { keysBack, hints })
            {
                _page.RemoveChild(button);
                row.AddChild(button);
            }

            _page.AddChild(row);
        }

        AddBack();
    }

    /// <summary>Enquanto uma ação espera a tecla nova, a próxima tecla é dela, e não do menu.</summary>
    public override void _Input(InputEvent @event)
    {
        if (_waiting is not { } action || !Visible || @event is not InputEventKey { Pressed: true, Echo: false } pressed)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        _waiting = null;
        if (pressed.PhysicalKeycode != Key.Escape)
        {
            _keyNote = Keys!.Change(action, pressed.PhysicalKeycode);
            KeysChanged?.Invoke();
        }

        Rebuild(ShowControls);
    }

    /// <summary>Um item ganhou o foco. O primeiro de cada página ganha sozinho, e não soa.</summary>
    private void Select()
    {
        if (!_isEntering)
        {
            ItemSelected?.Invoke();
        }
    }

    /// <summary>Mostra a página com uma entrada curta e leva o foco a ela, depois que tudo está no lugar.</summary>
    private void Enter(Control page, Action focus)
    {
        Motion.Appear(page, EnterSeconds);
        Callable.From(() =>
        {
            if (Visible)
            {
                _isEntering = true;
                focus();
                _isEntering = false;
            }
        }).CallDeferred();
    }

    private void FocusFirst()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && _page.IsAncestorOf(owner))
        {
            return;
        }

        _page.FindChildren("*", nameof(BaseButton), true, false).OfType<BaseButton>().FirstOrDefault(b => !b.Disabled)?.GrabFocus();
    }

    /// <summary>Os botões do menu respondem ao teclado; os dos painéis da partida, não, porque Espaço pausa.</summary>
    private void Prepare(Node node)
    {
        if (node is BaseButton button && _page.IsAncestorOf(button) && !button.HasMeta(ReadyMeta))
        {
            button.SetMeta(ReadyMeta, true);
            button.AddThemeFontSizeOverride("font_size", 15);
            button.CustomMinimumSize = button.CustomMinimumSize.Max(new Vector2(0, 32));
            MenuStyle.MakeSelectable(button, Select);
        }
        else if (node is Slider slider && _page.IsAncestorOf(slider))
        {
            slider.FocusMode = FocusModeEnum.All;
        }
    }

    private void Start(string? title)
    {
        Clear();
        _panel.Visible = true;
        _title.ShowItems(false);
        Enter(_panel, FocusFirst);
        if (title is null)
        {
            return;
        }

        var label = new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        label.AddThemeFontSizeOverride("font_size", 22);
        label.AddThemeColorOverride("font_color", MenuStyle.Gold);
        _page.AddChild(label);
        _page.AddChild(MenuStyle.Rule(300));
    }

    private void Clear()
    {
        if (_current != ShowControls)
        {
            (_waiting, _keyNote) = (null, null);
        }

        foreach (var child in _page.GetChildren())
        {
            _page.RemoveChild(child);
            if (child != _sound)
            {
                child.QueueFree();
            }
        }
    }

    private void AddText(string text, int size = 15, HorizontalAlignment alignment = HorizontalAlignment.Center)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = alignment,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(440, 0),
        };
        label.AddThemeFontSizeOverride("font_size", size);
        _page.AddChild(label);
    }

    private Button AddButton(string text, Action action, bool primary = false)
    {
        var button = GameHud.CreateButton(text);
        if (primary)
        {
            var plate = MenuStyle.Plate(0.98f, MenuStyle.Gold, margin: 10);
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            {
                button.AddThemeStyleboxOverride(state, plate);
            }
            button.AddThemeColorOverride("font_color", MenuStyle.Gold);
            button.AddThemeColorOverride("font_hover_color", new Color("fff0c5"));
            button.AddThemeColorOverride("font_pressed_color", new Color("fff0c5"));
            button.AddThemeFontSizeOverride("font_size", 18);
        }
        button.CustomMinimumSize = new Vector2(ButtonWidth, 36);
        button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        button.Pressed += action;
        _page.AddChild(button);
        return button;
    }

    private Button AddWideButton(string text, Action action)
    {
        var button = GameHud.CreateButton(text);
        button.Alignment = HorizontalAlignment.Left;
        button.CustomMinimumSize = new Vector2(0, 36);
        button.Pressed += action;
        _page.AddChild(button);
        return button;
    }

    private void AddBack(string text = "Voltar") => AddButton(text, GoBack);
}
