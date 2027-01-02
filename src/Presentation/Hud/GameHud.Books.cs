using Godot;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>O grupo História: a Crônica, o jornal e o caderno, um por vez no meio da tela. Ver docs/UI_UX.md, seção 19.8.</summary>
public partial class GameHud
{
    private const float StoryTop = 46;
    private const float StorySide = 24;
    private const double StorySeconds = 0.18;

    /// <summary>O mundo escurece um pouco atrás do livro, mas continua à vista e em movimento.</summary>
    private readonly ColorRect _storyShade = new() { Name = "StoryShade", Color = new Color(0.05f, 0.03f, 0.02f, 0.38f), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly PanelContainer _storyFrame = new() { Name = "Story", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly HBoxContainer _storyPages = new();
    private readonly PanelContainer _storyHeader = new() { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private readonly MarginContainer _storyBody = new() { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
    private Button? _shownStory;

    private void AddStory()
    {
        AddChild(_storyShade);
        MoveChild(_storyShade, 0);
        _storyShade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _storyFrame.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 5);
        _storyHeader.AddThemeStyleboxOverride("panel", HudStyle.Pill(0.92f));
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 16);
        header.AddChild(_storyPages);
        var close = CreateButton("Fechar");
        close.Name = "CloseStory";
        close.Pressed += CloseTabs;
        header.AddChild(close);
        _storyHeader.AddChild(header);
        column.AddChild(_storyHeader);
        foreach (var page in new Control[] { _chroniclePanel, _newspaperPanel, _knowledgePanel })
        {
            page.Visible = false;
            _storyBody.AddChild(page);
        }

        column.AddChild(_storyBody);
        _storyFrame.AddChild(column);
        AddChild(_storyFrame);
    }

    private void RefreshStory(Colony colony)
    {
        // O livro abre depois da primeira noite, quando já há o que contar.
        _chronicle.Visible = colony.Mission is MissionStage.None or MissionStage.Over;
        _newspaper.Visible = colony.Editions.Count > 0;
        _newspaper.Text = colony.Editions.Count > _editionSeen ? "Jornal (folha nova)" : "Jornal";
        var open = _chronicle.Visible && _chronicle.ButtonPressed ? _chronicle
            : _newspaper.Visible && _newspaper.ButtonPressed ? _newspaper
            : _knowledge.ButtonPressed ? _knowledge : null;
        (_storyFrame.Visible, _storyShade.Visible) = (open is not null, open is not null);
        (_chroniclePanel.Visible, _newspaperPanel.Visible, _knowledgePanel.Visible) = (open == _chronicle, open == _newspaper, open == _knowledge);
        if (open != _shownStory && open is not null)
        {
            _storyBody.Modulate = Colors.Transparent;
            CreateTween().TweenProperty(_storyBody, "modulate", Colors.White, StorySeconds);
        }

        _shownStory = open;
        if (open is null)
        {
            return;
        }

        // Entre a faixa do alto e os medalhões.
        var room = new Vector2(Size.X - (2 * StorySide), (_buildFrame.GlobalPosition.Y / _scale) - StoryTop - _storyHeader.GetCombinedMinimumSize().Y - 14);
        if (open == _chronicle)
        {
            _chroniclePanel.Refresh(colony);
            _chroniclePanel.Fit(room);
        }
        else if (open == _newspaper)
        {
            _editionSeen = colony.Editions.Count;
            _newspaperPanel.Refresh(colony);
            _newspaperPanel.Fit(room);
        }
        else
        {
            _knowledgePanel.Refresh(colony);
            _knowledgePanel.Fit(room);
        }

        _storyFrame.ResetSize();
        _storyFrame.Position = new Vector2(Mathf.Floor((Size.X - _storyFrame.Size.X) / 2), StoryTop);
    }
}
