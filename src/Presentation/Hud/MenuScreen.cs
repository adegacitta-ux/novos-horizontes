using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Menu inicial, menu de pausa e as páginas de salvar, carregar e opções. Só mostra e avisa; quem age é a cena.</summary>
public partial class MenuScreen : ColorRect
{
    private const int ButtonWidth = 300;

    private const string TitleFont = "res://assets/fonts/cinzel_600.woff2";

    private static readonly Color Gold = new("e3d3a8");
    private static readonly Color PauseVeil = new(0.02f, 0.03f, 0.04f, 0.62f);

    private readonly VBoxContainer _page = new() { CustomMinimumSize = new Vector2(460, 0) };
    private readonly VBoxContainer _title = new();
    private readonly CenterContainer _center = new();
    private PanelContainer _panel = null!;
    private Font _titleFont = null!;
    private readonly SoundPanel _sound = new("Menu");
    private readonly Stack<Action> _history = new();
    private Action _current = () => { };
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

    public Func<SaveInfo, string> DescribeSave { get; set; } = save => save.Name;

    public DisplaySettings? Display { get; set; }

    public event Action? Resumed;

    /// <summary>Nome do fundador; vazio usa o do cenário.</summary>
    public event Action<string>? NewGameChosen;

    public event Action<string>? SaveChosen;

    public event Action<string>? LoadChosen;

    public event Action? TitleChosen;

    public event Action? QuitChosen;

    public event Action<bool>? FullscreenChosen;

    public event Action<bool>? EdgePanChosen;

    public event Action<int>? TextSizeChosen;

    public event Action<int>? WorldChosen;

    public event Action<float, float, bool>? SoundChanged;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _titleFont = GD.Load<Font>(TitleFont);
        BuildTitle();
        AddChild(_center);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 26);
        column.AddChild(_title);
        _panel = GameHud.CreatePanel();
        _panel.AddChild(_page);
        column.AddChild(_panel);
        _center.AddChild(column);
    }

    /// <summary>O nome do jogo em duas linhas, com um fio dourado embaixo.</summary>
    private void BuildTitle()
    {
        _title.AddThemeConstantOverride("separation", -8);
        foreach (var (text, size, spacing) in new[] { ("NOVOS", 40, 19), ("HORIZONTES", 62, 3) })
        {
            var label = new Label { Text = text };
            label.AddThemeFontOverride("font", new FontVariation { BaseFont = _titleFont, SpacingGlyph = spacing });
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", Gold);
            label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.55f));
            label.AddThemeConstantOverride("shadow_offset_x", 0);
            label.AddThemeConstantOverride("shadow_offset_y", 2);
            label.AddThemeConstantOverride("shadow_outline_size", 6);
            _title.AddChild(label);
        }

        _title.AddChild(new Control { CustomMinimumSize = new Vector2(0, 16) });
        _title.AddChild(new ColorRect { Color = Gold with { A = 0.55f }, CustomMinimumSize = new Vector2(0, 1) });
    }

    /// <summary>Na abertura o menu fica à esquerda, sobre o mar; na pausa, no meio e sobre a partida escurecida.</summary>
    private void Arrange()
    {
        Color = IsTitle ? Colors.Transparent : PauseVeil;
        _title.Visible = IsTitle;
        _center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (IsTitle)
        {
            _center.AnchorRight = 0.47f;
        }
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
        Start(null);

        // Sem moldura: os itens ficam direto sobre a cena.
        _panel.SelfModulate = Colors.Transparent;
        var saves = Saves();
        if (saves.FirstOrDefault(s => s.Game is not null) is { } last)
        {
            AddTitleItem("Continuar", () => LoadChosen?.Invoke(last.Name));
            var about = new Label { Text = $"   {DescribeSave(last)}", Modulate = new Color(1, 1, 1, 0.7f) };
            about.AddThemeFontSizeOverride("font_size", 12);
            _page.AddChild(about);
        }

        AddTitleItem("Nova partida", () => Go(ShowNewGame));
        if (saves.Count > 0)
        {
            AddTitleItem("Carregar partida", () => Go(ShowLoad));
        }

        AddTitleItem("Opções", () => Go(ShowOptions));
        AddTitleItem("Controles", () => Go(ShowControls));
        AddTitleItem("Sair", () => QuitChosen?.Invoke());
    }

    private void AddTitleItem(string text, Action action)
    {
        var button = new Button { Text = text, Flat = true, FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
        button.AddThemeFontOverride("font", _titleFont);
        button.AddThemeFontSizeOverride("font_size", 21);
        button.AddThemeColorOverride("font_color", new Color("d8d0bf"));
        button.AddThemeColorOverride("font_hover_color", new Color("ffd98a"));
        button.AddThemeColorOverride("font_pressed_color", Gold);
        button.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.35f));
        button.AddThemeConstantOverride("outline_size", 4);
        button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        button.MouseDefaultCursorShape = CursorShape.PointingHand;
        button.Pressed += action;
        _page.AddChild(button);
    }

    private void ShowNewGame()
    {
        Start("Nova partida");
        AddText("Você é o fundador deste lugar. Qual é o seu nome?");
        var name = new LineEdit
        {
            Name = "FounderName",
            PlaceholderText = "Fundador",
            MaxLength = 14,
            Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(ButtonWidth, 32),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        };
        name.TextSubmitted += text => NewGameChosen?.Invoke(text.Trim());
        _page.AddChild(name);
        name.GrabFocus();
        AddButton("Embarcar", () => NewGameChosen?.Invoke(name.Text.Trim()));
        AddBack();
    }

    private void ShowPause()
    {
        Start("Jogo em pausa");
        AddButton("Voltar ao jogo", GoBack);
        AddButton("Salvar partida", () => Go(ShowSave));
        AddButton("Carregar partida", () => Go(ShowLoad));
        AddButton("Opções", () => Go(ShowOptions));
        AddButton("Controles", () => Go(ShowControls));
        AddButton("Menu inicial", () => TitleChosen?.Invoke());
        AddButton("Sair do jogo", () => QuitChosen?.Invoke());
        AddText("Ao sair, a partida é salva sozinha.", 12);
    }

    private void ShowSave()
    {
        Start("Salvar partida");
        var saves = Saves().ToDictionary(s => s.Name);
        foreach (var (slot, index) in SaveStore.Slots.Select((slot, index) => (slot, index)))
        {
            var isUsed = saves.TryGetValue(slot, out var save);
            AddWideButton($"{index + 1}. {(isUsed ? DescribeSave(save!) : "Espaço vazio")}", () =>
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
        }

        AddBack();
    }

    private void ShowLoad()
    {
        Start("Carregar partida");
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var saves = Saves();
        foreach (var save in saves)
        {
            var button = GameHud.CreateButton(DescribeSave(save));
            button.Name = $"Load_{save.Name}";
            button.Alignment = HorizontalAlignment.Left;
            button.Disabled = save.Game is null;
            button.Pressed += () => ChooseLoad(save);
            list.AddChild(button);
        }

        if (saves.Count == 0)
        {
            AddText("Ainda não há partida salva.");
        }

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, Mathf.Min(300, saves.Count * 30)),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(list);
        _page.AddChild(scroll);
        AddBack();
    }

    private void ChooseLoad(SaveInfo save)
    {
        if (IsTitle)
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
            var fullscreen = GameHud.CreateButton(display.IsFullscreen ? "Tela cheia: sim (F11)" : "Tela cheia: não (F11)", toggle: true);
            fullscreen.Name = "Fullscreen";
            fullscreen.SetPressedNoSignal(display.IsFullscreen);
            fullscreen.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            fullscreen.CustomMinimumSize = new Vector2(ButtonWidth, 30);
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
            edge.CustomMinimumSize = new Vector2(ButtonWidth, 30);
            edge.Pressed += () =>
            {
                EdgePanChosen?.Invoke(!display.HasEdgePan);
                RefreshOptions();
            };
            _page.AddChild(edge);

            AddText("Tamanho do texto e dos painéis");
            var sizes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            string[] names = ["Normal", "Grande", "Muito grande"];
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
    public void RefreshOptions() => Callable.From(() =>
    {
        if (Visible && _current == ShowOptions)
        {
            ShowOptions();
        }
    }).CallDeferred();

    private void ShowControls()
    {
        Start("Controles");
        AddText(Texts.Controls, 13, HorizontalAlignment.Left);
        AddBack();
    }

    private void Start(string? title)
    {
        Clear();
        _panel.SelfModulate = Colors.White;
        if (title is null)
        {
            return;
        }

        var label = new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 18);
        label.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _page.AddChild(label);
    }

    private void Clear()
    {
        foreach (var child in _page.GetChildren())
        {
            _page.RemoveChild(child);
            if (child != _sound)
            {
                child.QueueFree();
            }
        }
    }

    private void AddText(string text, int size = 14, HorizontalAlignment alignment = HorizontalAlignment.Center)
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

    private void AddButton(string text, Action action)
    {
        var button = GameHud.CreateButton(text);
        button.CustomMinimumSize = new Vector2(ButtonWidth, 32);
        button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        button.Pressed += action;
        _page.AddChild(button);
    }

    private void AddWideButton(string text, Action action)
    {
        var button = GameHud.CreateButton(text);
        button.Alignment = HorizontalAlignment.Left;
        button.CustomMinimumSize = new Vector2(0, 30);
        button.Pressed += action;
        _page.AddChild(button);
    }

    private void AddBack(string text = "Voltar") => AddButton(text, GoBack);
}
