using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>O lugar da noite mais fria na tela: embaixo, sem escurecer a vila.</summary>
public partial class GameHud
{
    private readonly ColdNightPanel _coldNight = new() { Name = "ColdNight" };
    private readonly Control _coldShade = new() { Visible = false };
    private PanelContainer _coldFrame = null!;

    /// <summary>Quanto da tela o painel da noite mais fria ocupa, em pontos; zero com ele fechado.</summary>
    public float ColdNightHeight => _coldShade.Visible ? _coldFrame.Size.Y * _scale : 0f;

    /// <summary>Mostra a vila na noite mais fria; fecha quando uma resposta é dada.</summary>
    public void ShowColdNight(Colony colony, ColdNight night, Func<Person, int> lookOf, params (string Text, Action Action)[] answers)
    {
        CloseDialog();
        _coldNight.Open(colony, night, lookOf, answers.Select(a => (a.Text, (Action)(() =>
        {
            CloseDialog();
            a.Action();
        }))));
        _dialogOpenedAt = Time.GetTicksMsec();
        _coldShade.Visible = true;
        _coldFrame.ResetSize();
        HideBehindDialog(true);
    }

    private void AddColdNight()
    {
        _coldFrame = CreatePanel(0.9f);
        _coldFrame.AddChild(_coldNight);

        // Sem escurecer nada, segura os cliques: enquanto a vila espera, ninguém recebe ordem.
        AddChild(_coldShade);
        _coldShade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _coldShade.AddChild(_coldFrame);
        _coldFrame.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        _coldFrame.GrowHorizontal = GrowDirection.Both;
        _coldFrame.GrowVertical = GrowDirection.Begin;
        _coldFrame.OffsetBottom = -16;
    }
}
