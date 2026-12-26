using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A meta da etapa, sempre à vista, e os avisos de novidade, que esperam o jogador sem parar o tempo.</summary>
public partial class GameHud
{
    /// <summary>Por quanto tempo a meta brilha quando o capítulo vira.</summary>
    private const double TurnSeconds = 8;
    private const float NoticeTop = 50;

    private readonly Label _chapterName = CreateAimLabel(11);
    private readonly Label _aimTitle = CreateAimLabel(14);
    private readonly Label _aimReason = CreateAimLabel(12);
    private readonly VBoxContainer _aim = new() { Name = "Aim" };
    private readonly List<(string Title, string Shortcut, Action Open, Func<bool>? IsCurrent)> _notices = [];
    private readonly Label _noticeText = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _noticeOpen = CreateButton("Ler");
    private readonly Button _noticeClose = CreateButton("×");
    private PanelContainer _noticePanel = null!;

    /// <summary>Quem está vivo e aqui agora, morador ou visitante.</summary>
    private readonly HashSet<int> _present = [];
    private int _chapterShown;
    private double _turnLeft;

    /// <summary>Se um aviso com botão chegou desde a última atualização.</summary>
    private bool _isAnnounced;
    private long _aimMinute = -1;
    private MissionStage _aimMission;

    /// <summary>Deixa um aviso no alto da tela até o jogador abri-lo ou dispensá-lo.</summary>
    /// <param name="isCurrent">Quando deixa de valer, o aviso sai sozinho.</param>
    public void ShowNotice(string title, string shortcut, Action open, Func<bool>? isCurrent = null)
    {
        _notices.Add((title, shortcut, open, isCurrent));
        _isAnnounced = true;
    }

    private static Label CreateAimLabel(int size)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(230, 0) };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private Control CreateAim()
    {
        _chapterName.Modulate = new Color(1, 1, 1, 0.7f);
        _aimTitle.AddThemeColorOverride("font_color", new Color("d9bd78"));
        _aim.AddChild(_chapterName);
        _aim.AddChild(_aimTitle);
        _aim.AddChild(_aimReason);
        _aim.AddChild(new HSeparator());

        // Recolhida, a coluna mostra a meta e o próximo passo, sem o motivo.
        _reportsDetails.Add(_aimReason);
        return _aim;
    }

    private void RefreshAim(Colony colony, double delta)
    {
        _turnLeft = Math.Max(0, _turnLeft - delta);
        var pulse = _turnLeft > 0 ? 1f + (0.35f * Mathf.Abs(Mathf.Sin((float)_turnLeft * 2.5f))) : 1f;
        _aim.Modulate = new Color(pulse, pulse, pulse);

        // Tudo aqui sai da partida, e com o mesmo minuto a meta é a mesma.
        if (_aimMinute == colony.Time.TotalMinutes && _aimMission == colony.Mission)
        {
            return;
        }

        (_aimMinute, _aimMission) = (colony.Time.TotalMinutes, colony.Mission);
        _present.Clear();
        _present.UnionWith(colony.People.Concat(colony.Visitors).Where(p => p.IsAlive).Select(p => p.Id));
        var aim = Story.AimOf(colony);
        _aim.Visible = aim is not null;
        if (aim is null)
        {
            return;
        }

        var chapter = Story.Chapters(colony)[^1];
        if (chapter.Number != _chapterShown)
        {
            // Ao abrir uma partida, o capítulo não acabou de virar.
            _turnLeft = _chapterShown == 0 ? 0 : TurnSeconds;
            _chapterShown = chapter.Number;
        }

        (_aimTitle.Text, _aimReason.Text) = Texts.Describe(aim, colony);
        _chapterName.Text = $"Capítulo {Texts.TitleOf(chapter, colony)}";
        _chapterName.TooltipText = Texts.Question(chapter.Kind);
    }

    private void ResetStory()
    {
        _notices.Clear();
        (_chapterShown, _turnLeft, _aimMinute) = (0, 0, -1);
    }

    private void AddNotices()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        _noticeText.AddThemeColorOverride("font_color", new Color("ecc873"));
        row.AddChild(_noticeText);
        row.AddChild(_noticeOpen);
        row.AddChild(_noticeClose);
        _noticeClose.TooltipText = "Dispensar o aviso. O que aconteceu continua na Crônica";
        _noticeOpen.Pressed += () =>
        {
            if (_notices.Count > 0)
            {
                var open = _notices[0].Open;
                _notices.RemoveAt(0);
                open();
            }
        };
        _noticeClose.Pressed += () => _notices.RemoveRange(0, Math.Min(1, _notices.Count));
        _noticePanel = AddPanel(row, LayoutPreset.CenterTop);
        _noticePanel.Name = "NewsNotice";
        _noticePanel.GrowHorizontal = GrowDirection.Both;
        _noticePanel.OffsetTop = NoticeTop;
        _noticePanel.Visible = false;
    }

    /// <summary>Um aviso por vez, do mais antigo ao mais novo, para a história ser lida em ordem.</summary>
    private void RefreshNotices()
    {
        _notices.RemoveAll(n => n.IsCurrent?.Invoke() == false);
        if (_notices.Count > 0)
        {
            var (title, shortcut, _, _) = _notices[0];
            _noticeText.Text = title + (_notices.Count > 1 ? $"  (e mais {_notices.Count - 1})" : "");
            _noticeOpen.Text = shortcut;
            _noticePanel.ResetSize();
        }

        _noticePanel.Visible = _notices.Count > 0 && !IsBlocking && _buildFrame.Visible && !IsUnderPanel(_noticePanel);
    }

    /// <summary>De um nome na Crônica para a pessoa. Quem morreu ou partiu só tem a história.</summary>
    private void FollowStory(int personId)
    {
        if (_present.Contains(personId))
        {
            FindChosen?.Invoke(personId);
            OpenPerson(personId);
        }
        else
        {
            _chroniclePanel.ShowPerson(personId);
        }
    }
}
