using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A galeria de moradores e a ficha de cada um, na mesma gaveta. Ver docs/UI_UX.md, seção 19.</summary>
public partial class GameHud
{
    private enum PeopleFilter
    {
        All,
        NeedsYou,
        AtWork,
        Free,
        Young,
    }

    /// <summary>Com mais gente do que isto, as linhas largas dão lugar aos cartões, e aparecem os filtros.</summary>
    private const int WideUpTo = 6;
    private const int CardColumns = 3;
    private const int CardGap = 8;

    /// <summary>De quantos em quantos quadros os filtros são refeitos.</summary>
    private const int FilterFrames = 15;

    private readonly GridContainer _people = new() { Name = "PeopleGrid" };
    private readonly VBoxContainer _peopleTools = new() { Name = "PeopleTools" };
    private readonly Dictionary<PeopleFilter, Button> _filters = [];
    private readonly LineEdit _search = new()
    {
        Name = "PeopleSearch",
        PlaceholderText = "Procurar pelo nome",
        ClearButtonEnabled = true,
        MaxLength = 20,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };
    private readonly Label _nobody = new() { Text = "Ninguém agora." };
    private PeopleFilter _filter;
    private int _filterWait;
    private int _nextRow;

    /// <summary>Quem está aqui. Quem morreu fica na lista por um dia, e depois na crônica.</summary>
    private static IEnumerable<Person> Listed(Colony colony) => colony.People
        .Where(p => p.DiedAt is not { } at || colony.Time.TotalMinutes - at < GameTime.MinutesPerDay)
        .OrderBy(p => p.IsFounder ? 0 : p.IsAlive ? 1 : 2)
        .Concat(colony.Visitors);

    /// <summary>Antes do assentamento, cada um tem uma tarefa para escolher, e a linha larga dá lugar a ela.</summary>
    private static bool IsWide(Colony colony) => !colony.IsSettlement || Listed(colony).Count() <= WideUpTo;

    private void AddPeopleTools(VBoxContainer column)
    {
        _people.AddThemeConstantOverride("h_separation", CardGap);
        _people.AddThemeConstantOverride("v_separation", 10);
        var buttons = new HFlowContainer();
        buttons.AddThemeConstantOverride("h_separation", 4);
        buttons.AddThemeConstantOverride("v_separation", 4);
        var group = new ButtonGroup();
        foreach (var filter in Enum.GetValues<PeopleFilter>())
        {
            var button = CreateButton("", toggle: true);
            button.Name = $"Filter_{filter}";
            button.ButtonGroup = group;
            HudStyle.Write(button, 14, HudStyle.Text);
            button.Pressed += () => (_filter, _filterWait) = (filter, 0);
            _filters[filter] = button;
            buttons.AddChild(button);
        }

        _filters[PeopleFilter.NeedsYou].TooltipText = "Saúde ou necessidade baixa, pedido, promessa, ideia ou humor no limite";
        HudStyle.Write(_search, 15, HudStyle.Text);
        _search.TextChanged += _ => _filterWait = 0;
        _search.TextSubmitted += _ => _search.ReleaseFocus();
        _search.GuiInput += input =>
        {
            if (input.IsActionPressed("tool_cancel"))
            {
                _search.Clear();
                _search.ReleaseFocus();
                _filterWait = 0;
                _search.AcceptEvent();
            }
        };
        HudStyle.Write(_nobody, 15, HudStyle.Muted);
        _peopleTools.AddChild(buttons);
        _peopleTools.AddChild(_search);
        _peopleTools.AddChild(_nobody);
        column.AddChild(_peopleTools);
    }

    private void ResetPeople(Colony colony)
    {
        _filter = PeopleFilter.All;
        _search.Clear();
        ShowPeople(colony);
    }

    private void ShowPeople(Colony colony)
    {
        foreach (var child in _people.GetChildren())
        {
            _people.RemoveChild(child);
            child.QueueFree();
        }

        var isWide = IsWide(colony);
        _people.Columns = isWide ? 1 : CardColumns;
        _people.CustomMinimumSize = new Vector2(isWide ? 0 : (CardColumns * PersonRow.CardWidth) + ((CardColumns - 1) * CardGap), 0);
        foreach (var person in Listed(colony))
        {
            var row = new PersonRow(person, isWide);
            row.AssignmentChosen += (id, assignment) => AssignmentChosen?.Invoke(id, assignment);
            row.Chosen += TogglePerson;
            _people.AddChild(row);
            row.Refresh(colony);
        }

        _filterWait = 0;
    }

    /// <summary>Uma linha por quadro: cada uma se atualiza várias vezes por segundo, e o custo não cresce com o grupo.</summary>
    private void RefreshPeople(Colony colony)
    {
        var rows = _people.GetChildren().OfType<PersonRow>().ToList();
        if (!rows.Select(r => r.PersonId).SequenceEqual(Listed(colony).Select(p => p.Id)) || _people.Columns == 1 != IsWide(colony))
        {
            ShowPeople(colony);
            rows = [.. _people.GetChildren().OfType<PersonRow>()];
        }

        if (rows.Count > 0)
        {
            _nextRow = (_nextRow + 1) % rows.Count;
            rows[_nextRow].Refresh(colony);
        }

        _peopleTools.Visible = _people.Columns > 1 && !_isByHouse;
        if (!_peopleFrame.Visible && _search.HasFocus())
        {
            _search.ReleaseFocus();
        }

        if (_peopleFrame.Visible && --_filterWait <= 0)
        {
            _filterWait = FilterFrames;
            FilterPeople(colony, rows);
        }
    }

    private void FilterPeople(Colony colony, List<PersonRow> rows)
    {
        // Sem a barra de filtros à vista, ninguém fica escondido.
        var filter = _peopleTools.Visible ? _filter : PeopleFilter.All;
        var name = _peopleTools.Visible ? _search.Text.Trim() : "";
        var people = rows.Select(r => colony.FindPerson(r.PersonId)!).ToList();
        foreach (var (kind, button) in _filters)
        {
            // Quem visita ou acabou de morrer também está na lista, e o número de Todos não bateria com o do título.
            button.Text = kind == PeopleFilter.All ? NameOf(kind) : $"{NameOf(kind)} {people.Count(p => Fits(colony, p, kind))}";
            button.SetPressedNoSignal(kind == _filter);
        }

        foreach (var (row, person) in rows.Zip(people))
        {
            row.Visible = Fits(colony, person, filter) && Texts.Matches(person.Name, name);
        }

        _nobody.Visible = rows.All(r => !r.Visible);
    }

    private static string NameOf(PeopleFilter filter) => filter switch
    {
        PeopleFilter.NeedsYou => "Precisam de você",
        PeopleFilter.AtWork => "No trabalho",
        PeopleFilter.Free => "De folga",
        PeopleFilter.Young => "Crianças e jovens",
        _ => "Todos",
    };

    private static bool Fits(Colony colony, Person person, PeopleFilter filter) => filter switch
    {
        PeopleFilter.NeedsYou => Texts.NeedOf(colony, person) is not null,
        PeopleFilter.AtWork => Texts.IsAtWork(person),
        PeopleFilter.Free => person is { IsAlive: true, IsVisitor: false } && !Texts.IsAtWork(person),
        PeopleFilter.Young => person.IsAlive && colony.StageOf(person) < LifeStage.Adult,
        _ => true,
    };

    /// <summary>A gaveta cresce até a caixa do que está sob o mouse ou, se as duas se cruzam, até a barra de baixo; depois disso, rola.</summary>
    private float DrawerFloor(float right) =>
        (_buildFrame.GlobalPosition.X / _scale < right ? _buildFrame.GlobalPosition.Y : _cellPanel.GlobalPosition.Y) / _scale;

    private void FitPeople()
    {
        var wanted = PeopleList.GetCombinedMinimumSize();
        var top = _peopleScroll.GlobalPosition / _scale;
        var available = Math.Max(80, DrawerFloor(top.X + wanted.X + 24) - top.Y - 16);
        var isScrolling = wanted.Y > available;

        _peopleScroll.CustomMinimumSize = new Vector2(wanted.X + (isScrolling ? 14 : 0), Mathf.Min(wanted.Y, available));
    }

    /// <summary>A ficha ocupa o lugar da galeria, e a seta leva de volta a ela.</summary>
    private void BackToPeople()
    {
        CloseThing();
        ChooseColumns(true, _isReportsOpen);
    }
}
