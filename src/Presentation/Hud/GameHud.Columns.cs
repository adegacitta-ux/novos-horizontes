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
    private PanelContainer _peopleFrame = null!;
    private Control _panelColumn = null!;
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

    /// <summary>A lista também recolhe enquanto um painel largo, com o texto grande, passaria por cima dela.</summary>
    private void RefreshPeopleColumn(Colony colony)
    {
        var isCovered = Frames.FirstOrDefault(f => f.Visible) is { } open
            && open.GlobalPosition.X / _scale < _peopleFrame.Position.X + _people.GetCombinedMinimumSize().X + 28;
        _peopleScroll.Visible = _isPeopleOpen && !isCovered;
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
