using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Os cinco grupos da barra de baixo. Cada painel do jogo mora em um deles. Ver docs/UI_UX.md, seção 19.</summary>
public partial class GameHud
{
    private enum DockGroup
    {
        Build,
        People,
        Work,
        Storage,
        Story,
    }

    private readonly Dictionary<DockGroup, DockButton> _dock = new()
    {
        [DockGroup.Build] = new DockButton("Construir", "hammer", "Escolher uma obra, ou demolir"),
        [DockGroup.People] = new DockButton("Moradores", "people", "Quem mora aqui, o que cada um faz e como está cada casa"),
        [DockGroup.Work] = new DockButton("Trabalho", "axe", "O que o grupo faz primeiro, e as ferramentas"),
        [DockGroup.Storage] = new DockButton("Armazém", "stock", "O que entra e sai do estoque, moedas, negócios e banco"),
        [DockGroup.Story] = new DockButton("História", "chronicle", "A Crônica, o jornal e o caderno com o que o jogo já explicou"),
    };

    /// <summary>As páginas de cada grupo, na linha logo acima dele. Uma página só não precisa de linha.</summary>
    private readonly Dictionary<DockGroup, HBoxContainer> _pages = [];
    private readonly Dictionary<DockGroup, Button> _lastPage = [];
    private const float DrawerTop = 56;

    /// <summary>A parte da altura que o Armazém pode tomar: ele é o mais largo, e o mundo continua à vista em cima.</summary>
    private const float MostStorage = 0.72f;

    private readonly PanelContainer _tray = CreatePanel(0.9f);
    private readonly VBoxContainer _trayRows = new();
    private readonly HBoxContainer _buildHeader = new() { Name = "BuildHeader" };
    private readonly Label _buildTitle = new() { Text = "Construir" };
    private readonly Label _buildNote = new() { Name = "BuildNote" };
    private BuildingKind? _pointedBuild;
    private readonly PanelContainer _cellPanel = new() { Name = "CellPanel", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly PanelContainer _cameraFrame = new() { Name = "CameraFrame" };
    private Button? _shownStorage;
    private bool _isBuildOpen;

    /// <summary>Na chegada a bandeja de obras vem aberta sozinha, até o grupo passar a primeira noite.</summary>
    private bool _isBuildTaught;

    private Dictionary<DockGroup, Button[]> Pages => new()
    {
        [DockGroup.Work] = [_priorities, _tools],
        [DockGroup.Storage] = [_accounts, _coinsPage, _businessPage, _bankPage],
        [DockGroup.Story] = [_chronicle, _newspaper, _knowledge],
    };

    private bool IsTabOpen => Tabs.Any(t => t.Visible && t.ButtonPressed);

    private PanelContainer CreateDock()
    {
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        _tray.Name = "Tray";
        _tray.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var rows = _trayRows;
        _buildTitle.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        _buildTitle.AddThemeFontSizeOverride("font_size", 18);
        _buildTitle.AddThemeColorOverride("font_color", MenuStyle.Gold);
        HudStyle.Write(_buildNote, 15, HudStyle.Muted);
        _buildNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _buildNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _buildNote.VerticalAlignment = VerticalAlignment.Bottom;
        _buildNote.CustomMinimumSize = new Vector2(BuildNoteWidth, 0);
        _buildHeader.AddThemeConstantOverride("separation", 16);
        _buildHeader.AddChild(_buildTitle);
        _buildHeader.AddChild(_buildNote);
        _buildBar.AddThemeConstantOverride("h_separation", 6);
        _buildBar.AddThemeConstantOverride("v_separation", 6);
        rows.AddChild(_buildHeader);
        rows.AddChild(_buildBar);
        foreach (var (group, pages) in Pages)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            foreach (var page in pages)
            {
                row.AddChild(page);
                page.Toggled += isOpen =>
                {
                    if (isOpen)
                    {
                        _lastPage[group] = page;
                        _isBuildOpen &= _isBuildTaught;
                    }
                };
            }

            _pages[group] = row;
            rows.AddChild(row);
        }

        _tray.AddChild(rows);
        box.AddChild(_tray);
        var medals = new HBoxContainer { Name = "Dock", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        medals.AddThemeConstantOverride("separation", 8);
        foreach (var (group, button) in _dock)
        {
            button.Pressed += () => ToggleGroup(group);
            medals.AddChild(button);
        }

        box.AddChild(medals);

        // Sem fundo e sem barrar o mouse: entre os medalhões, o clique chega ao mundo.
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        panel.AddChild(box);
        return panel;
    }

    /// <summary>Embaixo, de um lado o que está sob o mouse, do outro a câmera.</summary>
    private void AddCorners()
    {
        _cellPanel.AddThemeStyleboxOverride("panel", HudStyle.Pill(0.8f));
        HudStyle.Write(_cell, 15, HudStyle.Text);
        _cellPanel.AddChild(_cell);
        AddChild(_cellPanel);
        _cellPanel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        _cellPanel.GrowVertical = GrowDirection.Begin;
        (_cellPanel.OffsetLeft, _cellPanel.OffsetBottom) = (10, -10);

        _cameraFrame.AddThemeStyleboxOverride("panel", HudStyle.Pill(0.6f));
        var margins = (StyleBoxFlat)_cameraFrame.GetThemeStylebox("panel");
        margins.SetContentMarginAll(2);
        _cameraButtons.AddThemeConstantOverride("separation", 0);
        _cameraFrame.AddChild(_cameraButtons);
        AddChild(_cameraFrame);
        _cameraFrame.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        (_cameraFrame.GrowHorizontal, _cameraFrame.GrowVertical) = (GrowDirection.Begin, GrowDirection.Begin);
        (_cameraFrame.OffsetRight, _cameraFrame.OffsetBottom) = (-10, -10);
        _panels.Add(_cameraFrame);
    }

    private void ResetDock(Colony colony)
    {
        _lastPage.Clear();
        _isBuildTaught = colony.Mission is MissionStage.Landing or MissionStage.Camping;
        _isBuildOpen = _isBuildTaught;
    }

    /// <summary>Um clique abre o grupo na última página usada; outro fecha.</summary>
    private void ToggleGroup(DockGroup group)
    {
        if (group == DockGroup.Build)
        {
            _isBuildOpen = IsTabOpen || !_isBuildOpen;
            CloseTabs();
        }
        else if (group == DockGroup.People)
        {
            // Com a ficha de alguém aberta, o clique fecha a gaveta inteira.
            ChooseColumns(IsTabOpen || (!_isPeopleOpen && !_personFrame.Visible), _isReportsOpen);
            if (_personFrame.Visible)
            {
                CloseThing();
            }

            _isBuildOpen &= _isBuildTaught;
            CloseTabs();
        }
        else if (Pages[group].FirstOrDefault(p => p.Visible && p.ButtonPressed) is { } open)
        {
            open.ButtonPressed = false;
        }
        else
        {
            var pages = Pages[group].Where(p => p.Visible).ToList();
            var page = _lastPage.TryGetValue(group, out var last) && last.Visible ? last : pages.FirstOrDefault();
            if (page is not null)
            {
                page.ButtonPressed = true;
            }
        }
    }

    /// <summary>Fecha a bandeja que o jogador abriu; a da chegada não conta, porque se abre sozinha.</summary>
    private bool CloseBuildTray()
    {
        if (!_isBuildOpen || _isBuildTaught)
        {
            return false;
        }

        _isBuildOpen = false;
        return true;
    }

    private void RefreshDock(Colony colony)
    {
        if (_isBuildTaught && colony.Mission is not (MissionStage.Landing or MissionStage.Camping))
        {
            (_isBuildTaught, _isBuildOpen) = (false, false);
        }

        // Quem está escolhendo o lugar de uma obra precisa ver como desistir.
        var isTray = !IsTabOpen && (_isBuildOpen || _drop.Visible);
        var hasBuild = _buildBar.GetChildren().OfType<Control>().Any(c => c.Visible);
        var hasConstruction = _buildButtons.Values.Any(b => b.Visible);
        var buildDock = _dock[DockGroup.Build];
        buildDock.Text = hasConstruction ? "Construir" : "Ações";
        buildDock.TooltipText = hasConstruction
            ? "Escolher uma obra, ou demolir"
            : "Escolher o lugar do acampamento, acender a fogueira, demolir ou largar a ação em andamento";
        _buildBar.Visible = isTray && hasBuild;
        var openGroup = Pages.Where(g => g.Value.Any(p => p.Visible && p.ButtonPressed)).Select(g => (DockGroup?)g.Key).FirstOrDefault();
        foreach (var (group, row) in _pages)
        {
            row.Visible = group == openGroup && Pages[group].Count(p => p.Visible) > 1;
        }

        if (new[] { _toolFrame, _priorityFrame }.FirstOrDefault(d => d.Visible) is { } drawer)
        {
            drawer.TakePages(_pages[DockGroup.Work]);
        }

        if (_stockFrame.Visible)
        {
            _stockFrame.TakePages(_pages[DockGroup.Storage]);
        }

        if (_storyFrame.Visible && _pages[DockGroup.Story] is var pages && pages.GetParent() != _storyPages)
        {
            pages.Reparent(_storyPages, keepGlobalTransform: false);
        }

        RefreshBuildNote(colony);
        _tray.Visible = _buildBar.Visible || _pages.Values.Any(r => r.Visible && r.GetParent() == _trayRows);
        foreach (var (group, button) in _dock)
        {
            button.Visible = group switch
            {
                DockGroup.Build => hasBuild,
                DockGroup.People => true,
                _ => Pages[group].Any(p => p.Visible),
            };
            var isOpen = group switch
            {
                DockGroup.Build => _buildBar.Visible,
                DockGroup.People => _peopleFrame.Visible || _personFrame.Visible,
                _ => group == openGroup,
            };
            button.Refresh(isOpen, hasNews: group == DockGroup.Story && colony.Editions.Count > _editionSeen);
        }

        // O texto do que está sob o mouse cabe entre a borda e os medalhões.
        var room = ((Size.X - _dock.Values.Where(b => b.Visible).Sum(b => b.Size.X + 8)) / 2) - 50;
        var wanted = _cell.GetThemeFont("font").GetStringSize(_cell.Text, HorizontalAlignment.Left, -1, _cell.GetThemeFontSize("font_size")).X + 4;
        _cell.CustomMinimumSize = new Vector2(Mathf.Min(wanted, room), 0);
        _cellPanel.ResetSize();
        _cameraFrame.ResetSize();
    }

    /// <summary>A gaveta do Armazém, com uma das quatro páginas.</summary>
    private void RefreshStorage(Colony colony)
    {
        _accounts.Visible = colony.IsLedgerKnown;
        _coinsPage.Visible = _accounts.Visible && colony.AreCoinsKnown;
        _businessPage.Visible = _accounts.Visible && (colony.AreBusinessesKnown || colony.Businesses.Count > 0);
        _bankPage.Visible = _accounts.Visible && colony.Bank is not null;

        // A página aberta pode deixar de existir, como a do banco que fecha; o estoque fica no lugar.
        if (Pages[DockGroup.Storage].Any(p => p.ButtonPressed && !p.Visible))
        {
            _accounts.ButtonPressed = _accounts.Visible;
        }

        var wasShown = _shownStorage;
        _shownStorage = Pages[DockGroup.Storage].FirstOrDefault(p => p.Visible && p.ButtonPressed);
        _stockFrame.Visible = _shownStorage is not null;
        if (!_stockFrame.Visible)
        {
            return;
        }

        (_stockPanel.Visible, _coinsPanel.Visible) = (_shownStorage == _accounts, _shownStorage == _coinsPage);
        (_businessPanel.Visible, _bankPanel.Visible) = (_shownStorage == _businessPage, _shownStorage == _bankPage);
        if (_stockPanel.Visible)
        {
            _stockPanel.Refresh(colony);
        }
        else if (_coinsPanel.Visible)
        {
            _coinsPanel.Refresh(colony);
        }
        else if (_businessPanel.Visible)
        {
            _businessPanel.Refresh(colony);
        }
        else
        {
            _bankPanel.Refresh(colony);
        }

        if (wasShown != _shownStorage)
        {
            _stockFrame.ScrollToTop();
        }

        _stockFrame.Fit(Mathf.Min(DrawerRoom, Size.Y * MostStorage), fills: _coinsPage.Visible);
    }

    /// <summary>Para que serve a obra apontada ou escolhida, e o que falta para ela.</summary>
    private void RefreshBuildNote(Colony colony)
    {
        // Na chegada só há um botão, que já diz tudo.
        _buildHeader.Visible = _buildBar.Visible && _buildButtons.Values.Any(b => b.Visible);
        if (!_buildHeader.Visible)
        {
            return;
        }

        var placing = _buildButtons.Where(b => b.Value.Visible && b.Value.ButtonPressed).Select(b => (BuildingKind?)b.Key).FirstOrDefault();
        var kind = _pointedBuild is { } pointed && _buildButtons[pointed].Visible ? pointed : placing;
        _buildNote.Text = _demolish.ButtonPressed ? "Clique no que quer tirar do lugar."
            : _fire.Visible && _fire.IsHovered() ? _fire.TooltipText.Replace("\n", " ", StringComparison.Ordinal)
            : kind is null ? "Escolha a obra e depois o lugar dela, no chão." + Finished(colony)
            : _buildButtons[kind.Value].TooltipText.Replace("\n", " ", StringComparison.Ordinal);
    }

    /// <summary>As obras que já não aparecem porque a vila tem todas as que precisa.</summary>
    private static string Finished(Colony colony)
    {
        var done = Enum.GetValues<BuildingKind>().Where(k => colony.IsAvailable(k) && colony.HasReachedLimit(k)).Select(k => Texts.Name(k).ToLowerInvariant()).ToList();
        return done.Count == 0 ? "" : $" A vila já tem: {string.Join(", ", done)}.";
    }

    /// <summary>Entre a faixa do alto e os medalhões.</summary>
    private float DrawerRoom => (_buildFrame.GlobalPosition.Y / _scale) - DrawerTop;

    /// <summary>Quando o próximo passo pede um botão guardado em um grupo fechado, é o grupo que pulsa.</summary>
    private void PointDock(Color glow)
    {
        foreach (var (group, button) in _dock)
        {
            IEnumerable<Button> inside = group == DockGroup.Build
                ? _buildButtons.Values.Append(_camp).Append(_fire)
                : Pages.GetValueOrDefault(group, []);
            button.Modulate = inside.Any(b => b.Visible && !b.IsVisibleInTree() && b.Modulate != Colors.White) ? glow : Colors.White;
        }
    }
}
