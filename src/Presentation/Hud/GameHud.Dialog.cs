using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As janelas que param o tempo: o que aconteceu, a pergunta e as respostas. Ver docs/UI_UX.md, seção 19.9.</summary>
public partial class GameHud
{
    private const ulong DialogGuardMsec = 700;
    private const float DialogMargin = 22;
    private const int LongestTitle = 64;
    private const float FaceSide = 52;

    /// <summary>Larguras e letras, da mais confortável à que cabe com o texto no maior tamanho. Ver <see cref="FitDialog"/>.</summary>
    private static readonly (float Width, int Size)[] DialogSizes = [(560, 17), (660, 17), (760, 16), (800, 15), (800, 14)];

    private readonly VBoxContainer _dialogText = new() { Name = "DialogText" };
    private readonly ScrollContainer _dialogScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly HFlowContainer _dialogButtons = new() { Name = "Answers", Alignment = FlowContainer.AlignmentMode.Center };
    private PanelContainer _dialogFrame = null!;
    private ulong _dialogOpenedAt;
    private Control _dialog = null!;

    /// <summary>
    /// Espaço e Enter fecham um aviso que só pede para continuar. Uma pergunta de verdade precisa da escolha, e um aviso que
    /// acabou de abrir espera um instante, para não sumir com a tecla que o jogador já apertava.
    /// </summary>
    public void ContinueDialog()
    {
        if (Time.GetTicksMsec() - _dialogOpenedAt > DialogGuardMsec && IsOnlyToContinue)
        {
            LastAnswer!.EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private Button? LastAnswer => (_coldShade.Visible ? _coldNight.Answers : _dialogButtons.GetChildren().OfType<Button>()).LastOrDefault();

    private bool IsOnlyToContinue => LastAnswer is { Text: "Continuar" or "Começar" };

    /// <summary>Abre uma mensagem central com botões; ela fecha quando um deles é usado.</summary>
    public void ShowDialog(string text, params (string Text, Action Action)[] buttons) =>
        ShowChoice(text, null, [.. buttons.Select(b => (b.Text, (Person?)null, b.Action))]);

    /// <summary>Uma escolha entre pessoas: cada resposta traz o rosto de quem ela escolhe.</summary>
    public void ShowChoice(string text, Colony? colony, IReadOnlyList<(string Text, Person? Face, Action Action)> buttons)
    {
        CloseDialog();
        WriteDialog(text);
        foreach (var (label, person, action) in buttons)
        {
            var button = CreateAnswer(label);
            if (colony is not null && person is not null)
            {
                AddFace(button, colony, person);
            }

            button.Pressed += () =>
            {
                CloseDialog();
                action();
            };
            _dialogButtons.AddChild(button);
        }

        _dialogOpenedAt = Time.GetTicksMsec();
        _dialog.Visible = true;
        FitDialog();
        Motion.Enter(_dialogFrame, new Vector2(0, 18));
        HideBehindDialog(true);
    }

    /// <summary>Uma resposta, igual nas perguntas e na noite mais fria.</summary>
    internal static Button CreateAnswer(string text)
    {
        var button = CreateButton(text);
        HudStyle.Write(button, 16, HudStyle.Text, isBold: true);
        button.MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            var style = (StyleBoxFlat)button.GetThemeStylebox(state);
            style.SetBorderWidthAll(1);
            style.BorderColor = state == "normal" ? MenuStyle.OldGold with { A = 0.7f } : MenuStyle.Gold;
            (style.ContentMarginLeft, style.ContentMarginRight, style.ContentMarginTop, style.ContentMarginBottom) = (14, 14, 5, 5);
        }

        return button;
    }

    private static void AddFace(Button button, Colony colony, Person person)
    {
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            ((StyleBoxFlat)button.GetThemeStylebox(state)).ContentMarginLeft = FaceSide + 16;
        }

        button.CustomMinimumSize = new Vector2(0, FaceSide + 10);
        var face = new Portrait(FaceSide, FaceSide) { Name = $"Face{person.Id}" };
        face.Show(colony, person);
        button.AddChild(face);
        (face.Position, face.Size) = (new Vector2(5, 5), new Vector2(FaceSide, FaceSide));
    }

    private void CloseDialog()
    {
        _coldShade.Visible = false;
        _dialog.Visible = false;
        HideBehindDialog(false);
        StorageParts.Clear(_dialogButtons);
    }

    /// <summary>A primeira linha curta é o título, a pergunta do fim fica junto das respostas, e o resto é leitura.</summary>
    private void WriteDialog(string text)
    {
        StorageParts.Clear(_dialogText);
        var parts = text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            var isTitle = i == 0 && parts.Length > 1 && parts[0].Length <= LongestTitle && !parts[0].Contains('\n', StringComparison.Ordinal);
            var isQuestion = i > 0 && parts[i].Length <= LongestTitle && parts[i].EndsWith('?');
            var label = new Label { Text = parts[i], AutowrapMode = TextServer.AutowrapMode.WordSmart };
            if (isTitle)
            {
                label.Name = "Title";
                label.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
                label.AddThemeFontSizeOverride("font_size", 19);
                label.AddThemeColorOverride("font_color", MenuStyle.Gold);
            }
            else if (parts[i].StartsWith('"'))
            {
                // O que alguém disse, ou gravou na tábua, tem a letra dos livros.
                label.AddThemeFontOverride("font", BookParts.ItalicFont);
                label.AddThemeColorOverride("font_color", MenuStyle.Parchment);
            }
            else
            {
                HudStyle.Write(label, 17, isQuestion ? MenuStyle.Gold : HudStyle.Text, isQuestion);
            }

            label.HorizontalAlignment = isTitle || (isQuestion && i == parts.Length - 1) ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            _dialogText.AddChild(label);
            if (isTitle)
            {
                _dialogText.AddChild(MenuStyle.Rule(300));
            }
        }
    }

    /// <summary>
    /// Acha a maior letra com que a janela inteira cabe na tela. Se nem a menor couber, o texto rola e as respostas continuam à
    /// vista.
    /// </summary>
    private void FitDialog()
    {
        if (!_dialog.Visible)
        {
            return;
        }

        var labels = _dialogText.GetChildren().OfType<Label>().ToList();
        foreach (var (wanted, size) in DialogSizes)
        {
            var width = Mathf.Min(wanted, Size.X - (2 * (DialogMargin + 20)));
            var height = 0f;
            foreach (var label in labels)
            {
                if (label.Name != "Title")
                {
                    label.AddThemeFontSizeOverride("font_size", size);
                }

                label.CustomMinimumSize = new Vector2(width, 0);
                height += HeightOf(label, width);
            }

            height += _dialogText.GetThemeConstant("separation") * (_dialogText.GetChildCount() - 1);
            _dialogButtons.CustomMinimumSize = new Vector2(width, 0);
            var answers = RowsOf(width);
            var room = Size.Y - answers - (2 * DialogMargin) - 44;
            _dialogScroll.CustomMinimumSize = new Vector2(width, Mathf.Min(height, room));
            if (height <= room)
            {
                break;
            }
        }

        _dialogFrame.ResetSize();

        // A altura que o próprio texto diz só vale um quadro depois de a largura mudar.
        static float HeightOf(Label label, float width)
        {
            var (font, size) = (label.GetThemeFont("font"), label.GetThemeFontSize("font_size"));
            var lines = Mathf.Ceil((font.GetMultilineStringSize(label.Text, HorizontalAlignment.Left, width, size).Y / font.GetStringSize("A", HorizontalAlignment.Left, -1, size).Y) - 0.1f);
            return lines * (font.GetHeight(size) + label.GetThemeConstant("line_spacing"));
        }

        float RowsOf(float width)
        {
            var (rows, x, tall) = (1, 0f, 0f);
            foreach (var button in _dialogButtons.GetChildren().OfType<Control>())
            {
                var size = button.GetCombinedMinimumSize();
                tall = Mathf.Max(tall, size.Y);
                if (x > 0 && x + size.X > width)
                {
                    (rows, x) = (rows + 1, 0);
                }

                x += size.X + 10;
            }

            return (rows * (tall + 8)) - 8;
        }
    }

    private void AddDialog()
    {
        var shade = new ColorRect { Color = new Color(0.04f, 0.025f, 0.015f, 0.5f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // Quase opaco, porque pode ficar por cima de outro painel.
        _dialogFrame = new PanelContainer { Name = "Dialog" };
        _dialogFrame.AddThemeStyleboxOverride("panel", MenuStyle.Plate(0.97f, MenuStyle.OldGold, (int)DialogMargin));
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 16);
        _dialogText.AddThemeConstantOverride("separation", 9);
        _dialogButtons.AddThemeConstantOverride("h_separation", 10);
        _dialogButtons.AddThemeConstantOverride("v_separation", 8);
        _dialogScroll.AddChild(_dialogText);
        box.AddChild(_dialogScroll);
        box.AddChild(_dialogButtons);
        _dialogFrame.AddChild(box);
        center.AddChild(_dialogFrame);
        _dialog = shade;
        _dialog.Visible = false;
    }
}
