using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Uma construção ou um objeto de perto. O mesmo painel serve a todos: quem diz o que mostrar é a ficha de cada um.</summary>
public partial class ThingPanel : VBoxContainer
{
    private const float TextWidth = 340f;
    private const float BarWidth = 84f;

    private static readonly Color Fine = new("8a9a6a");
    private static readonly Color Bad = new("d08a5c");

    private readonly Label _title = new() { Name = "Title", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _state = StockPanel.Small("");
    private readonly GridContainer _lines = new() { Name = "Lines", Columns = 4 };
    private readonly HFlowContainer _actions = new() { Name = "Actions" };
    private readonly ToolPanel _tools = new() { Name = "Tools", ShowsQueue = false };
    private string _shownLines = "";
    private string _shownActions = "";

    public ThingPanel()
    {
        Name = "Thing";
        AddThemeConstantOverride("separation", 6);
        var header = new HBoxContainer();
        _title.AddThemeFontSizeOverride("font_size", 15);
        header.AddChild(_title);
        var close = GameHud.CreateButton("Fechar");
        close.Pressed += () => Closed?.Invoke();
        header.AddChild(close);
        AddChild(header);
        _state.Name = "State";
        _state.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _state.CustomMinimumSize = new Vector2(TextWidth, 0);
        AddChild(_state);
        _lines.AddThemeConstantOverride("h_separation", 8);
        _lines.AddThemeConstantOverride("v_separation", 3);
        AddChild(_lines);
        _actions.CustomMinimumSize = new Vector2(TextWidth, 0);
        AddChild(_actions);
        _tools.CraftChosen += kind => CraftChosen?.Invoke(kind);
        AddChild(_tools);
    }

    public event Action? Closed;

    public event Action<SheetCommand>? CommandChosen;

    public event Action<ToolKind>? CraftChosen;

    public void Refresh(Colony colony, Sheet sheet)
    {
        _title.Text = sheet.Title;
        _state.Text = sheet.State;
        _state.Visible = sheet.State != "";

        // As listas só são refeitas quando algo que se vê mudou, para o botão não sumir debaixo do clique.
        var lines = string.Join("|", sheet.Lines);
        if (lines != _shownLines)
        {
            _shownLines = lines;
            StockPanel.Clear(_lines);
            foreach (var line in sheet.Lines)
            {
                AddLine(line);
            }
        }

        _lines.Visible = sheet.Lines.Count > 0;
        var actions = string.Join("|", sheet.Actions);
        if (actions != _shownActions)
        {
            _shownActions = actions;
            StockPanel.Clear(_actions);
            foreach (var action in sheet.Actions)
            {
                AddAction(action);
            }
        }

        _actions.Visible = sheet.Actions.Count > 0;
        _tools.Visible = sheet.HasTools;
        if (sheet.HasTools)
        {
            _tools.Refresh(colony);
        }
    }

    private void AddLine(SheetLine line)
    {
        _lines.AddChild(new TextureRect
        {
            Texture = line.Resource is { } resource ? Sprites.Icon(resource) : null,
            CustomMinimumSize = new Vector2(line.Resource is null ? 0 : 16, 16),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        _lines.AddChild(StockPanel.Small(line.Text));
        var bar = new Control { CustomMinimumSize = new Vector2(line.Fill is null ? 0 : BarWidth, 0) };
        if (line.Fill is { } fill)
        {
            foreach (var (part, color) in new[] { (1f, new Color("2b2721")), (Mathf.Clamp(fill, 0f, 1f), line.IsBad ? Bad : Fine) })
            {
                bar.AddChild(new ColorRect { Color = color, Position = new Vector2(0, 5), Size = new Vector2(BarWidth * part, 8), MouseFilter = MouseFilterEnum.Ignore });
            }
        }

        _lines.AddChild(bar);
        var value = StockPanel.Small(line.Value);
        if (line.IsBad)
        {
            value.AddThemeColorOverride("font_color", Bad);
        }

        _lines.AddChild(value);
    }

    private void AddAction(SheetAction action)
    {
        var button = GameHud.CreateButton(action.Problem is null ? action.Text : $"{action.Text}\n{action.Problem}");
        button.Name = action.Command.ToString();
        button.Disabled = action.Problem is not null;
        button.Pressed += () => CommandChosen?.Invoke(action.Command);
        _actions.AddChild(button);
    }
}
