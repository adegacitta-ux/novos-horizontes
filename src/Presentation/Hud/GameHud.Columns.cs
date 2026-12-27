using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As duas colunas dos lados, que recolhem para dar lugar ao mundo. Ver docs/UI_UX.md, seção 16.</summary>
public partial class GameHud
{
    private readonly Button _peopleHeader = CreateHeader("PeopleHeader");
    private readonly Button _reportsHeader = CreateHeader("ReportsHeader");

    /// <summary>Tudo da coluna da direita que some quando ela recolhe, menos o objetivo e o que é urgente.</summary>
    private readonly List<Control> _reportsDetails = [];
    private readonly Label _situation = new() { Text = "Situação" };
    private readonly HBoxContainer _peopleTabs = new() { Name = "PeopleTabs", Visible = false };
    private readonly Button _peopleTab = CreateButton("Pessoas", toggle: true);
    private readonly Button _housesTab = CreateButton("Casas", toggle: true);
    private readonly VBoxContainer _houses = new() { Name = "Houses", Visible = false };
    private bool _isByHouse;

    /// <summary>Com tanta gente, uma linha por pessoa já não cabe na tela, e a lista passa a abrir por casas.</summary>
    private const int VillageFrom = 14;
    private bool _hasChosenList;
    private readonly HashSet<int> _openHouses = [];
    private PanelContainer _peopleFrame = null!;
    private Control _panelColumn = null!;

    /// <summary>De quantos em quantos minutos do jogo a lista de casas se atualiza.</summary>
    private const int RefreshMinutes = 10;
    private (Colony? Colony, long Moment) _housesShown;
    private bool _isPeopleOpen = true;
    private bool _isReportsOpen = true;

    /// <summary>Se a lista de moradores e a coluna da direita estão abertas, a cada escolha do jogador.</summary>
    public event Action<bool, bool>? ColumnsChanged;

    /// <summary>Volta ao que o jogador deixou aberto da última vez.</summary>
    public void SetColumns(bool isPeopleOpen, bool isReportsOpen) => (_isPeopleOpen, _isReportsOpen) = (isPeopleOpen, isReportsOpen);

    /// <summary>Recolhe as duas colunas ou, com as duas recolhidas, abre as duas.</summary>
    public void ToggleColumns()
    {
        var isOpening = !_isPeopleOpen && !_isReportsOpen;
        ChooseColumns(isOpening, isOpening);
    }

    private static Button CreateHeader(string name)
    {
        var header = CreateButton("");
        header.Name = name;
        header.Alignment = HorizontalAlignment.Left;
        return header;
    }

    private void ChooseColumns(bool isPeopleOpen, bool isReportsOpen)
    {
        SetColumns(isPeopleOpen, isReportsOpen);
        ColumnsChanged?.Invoke(isPeopleOpen, isReportsOpen);
    }

    /// <summary>Os painéis que abrem embaixo, à direita, um por vez.</summary>
    private PanelContainer[] Frames =>
        [_toolFrame, _priorityFrame, _stockFrame, _chronicleFrame, _newspaperFrame, _knowledgeFrame, _personFrame, _circleFrame, _thingFrame];

    /// <summary>Se o painel aberto embaixo, com o texto grande, chega até este aviso.</summary>
    private bool IsUnderPanel(Control notice) =>
        Frames.FirstOrDefault(f => f.Visible) is { } open && open.GetGlobalRect().Intersects(notice.GetGlobalRect());

    /// <summary>A mesma coluna mostra uma linha por pessoa ou uma por casa. A escolha só aparece quando o humor já existe.</summary>
    private void AddPeopleTabs(VBoxContainer column)
    {
        _peopleTab.Name = "PeopleTab";
        _housesTab.Name = "HousesTab";
        _peopleTab.TooltipText = "Uma linha por pessoa, com o que ela faz agora";
        _housesTab.TooltipText = "Uma linha por casa: como está, por quê e desde quando. As que precisam de você vêm primeiro";
        _peopleTab.Pressed += () => (_isByHouse, _hasChosenList) = (false, true);
        _housesTab.Pressed += () => (_isByHouse, _hasChosenList) = (true, true);
        _peopleTabs.AddChild(_peopleTab);
        _peopleTabs.AddChild(_housesTab);
        column.AddChild(_peopleTabs);
    }

    private VBoxContainer PeopleList => _isByHouse ? _houses : _people;

    /// <summary>O clima muda de hora em hora; as linhas só são refeitas quando a ordem das casas muda.</summary>
    private void RefreshHouses(Colony colony)
    {
        _isByHouse = colony.IsMoodKnown && (_isByHouse || (!_hasChosenList && colony.People.Count(p => p.IsAlive) >= VillageFrom));
        _people.Visible = !_isByHouse;
        _houses.Visible = _isByHouse;
        _peopleTab.SetPressedNoSignal(!_isByHouse);
        _housesTab.SetPressedNoSignal(_isByHouse);
        var shown = _isByHouse ? (colony, colony.Time.TotalMinutes / RefreshMinutes) : default;
        if (!_isByHouse || shown == _housesShown)
        {
            _housesShown = shown;
            return;
        }

        _housesShown = shown;
        var climates = colony.HouseClimates;
        var rows = _houses.GetChildren().OfType<HouseRow>().ToList();
        if (!rows.Select(r => r.HeadId).SequenceEqual(climates.Select(c => c.House.Head.Id)))
        {
            foreach (var row in rows)
            {
                _houses.RemoveChild(row);
                row.QueueFree();
            }

            rows = [.. climates.Select(c => new HouseRow(c.House.Head.Id))];
            foreach (var row in rows)
            {
                row.Chosen += TogglePerson;
                row.Toggled += ToggleHouse;
                _houses.AddChild(row);
            }
        }

        foreach (var (row, climate) in rows.Zip(climates))
        {
            row.Refresh(colony, climate, _openHouses.Contains(row.HeadId));
        }
    }

    private void ToggleHouse(int headId)
    {
        if (!_openHouses.Remove(headId))
        {
            _openHouses.Add(headId);
        }

        _housesShown = default;
    }

    /// <summary>A lista também recolhe enquanto um painel largo, com o texto grande, passaria por cima dela.</summary>
    private void RefreshPeopleColumn(Colony colony)
    {
        var isCovered = Frames.FirstOrDefault(f => f.Visible) is { } open
            && open.GlobalPosition.X / _scale < _peopleFrame.Position.X + PeopleList.GetCombinedMinimumSize().X + 28;
        _peopleScroll.Visible = _isPeopleOpen && !isCovered;
        _peopleTabs.Visible = _peopleScroll.Visible && colony.IsMoodKnown;
        RefreshHouses(colony);
        _peopleHeader.Text = $"{Arrow(_peopleScroll.Visible)} Moradores: {colony.People.Count(p => p.IsAlive)}";
        _peopleHeader.TooltipText = (_isPeopleOpen ? "Recolher a lista" : "Abrir a lista") + $". {KeyBindings.NameOf("columns_toggle")} recolhe ou abre as duas colunas";
        _peopleFrame.ResetSize();
    }

    /// <summary>Recolhida, a coluna ainda diz o objetivo, que é o que ensina o jogo, e o que é urgente.</summary>
    private void RefreshReportsColumn(Colony colony)
    {
        _reportsHeader.Text = $"{Arrow(_isReportsOpen)} Andamento";
        _reportsHeader.TooltipText = (_isReportsOpen ? "Recolher: fica só o objetivo e o que é urgente" : "Abrir situação e acontecimentos") + $". {KeyBindings.NameOf("columns_toggle")} recolhe ou abre as duas colunas";
        foreach (var detail in _reportsDetails)
        {
            detail.Visible = _isReportsOpen;
        }

        if (_isReportsOpen)
        {
            _alerts.Visible = true;
            return;
        }

        _mission.Visible = false;
        _week.Visible = false;
        var urgent = colony.GetAlerts().Where(a => a.IsCritical).ToList();
        _alerts.Visible = urgent.Count > 0;
        _alerts.Text = string.Join("\n", urgent.Select(a => "! " + Texts.Describe(a, colony)));
    }

    private static string Arrow(bool isOpen) => isOpen ? "▾" : "▸";

    /// <summary>
    /// Com uma decisão aberta, o texto de trás não disputa a leitura: os painéis somem e voltam como estavam. A barra de
    /// cima fica, porque a escolha pode depender da data e do estoque.
    /// </summary>
    private void HideBehindDialog(bool isHidden)
    {
        var color = new Color(1, 1, 1, isHidden ? 0 : 1);
        _peopleFrame.Modulate = color;
        _reportsFrame.Modulate = color;
        _panelColumn.Modulate = color;
        _soundFrame.Modulate = color;
    }
}
