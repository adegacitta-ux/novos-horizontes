using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Cada negócio aberto: de quem é, quem trabalha nele, as contas e o motivo do que ele faz. No seu, o jogador decide.</summary>
public partial class BusinessPanel : VBoxContainer
{
    private const int ShownClosed = 3;

    private readonly VBoxContainer _open = new();
    private readonly Label _empty = StockPanel.Small("");
    private readonly Label _closed = StockPanel.Small("");
    private string _shown = "";

    public BusinessPanel()
    {
        AddThemeConstantOverride("separation", 10);
        _open.AddThemeConstantOverride("separation", 12);
        AddChild(_empty);
        AddChild(_open);
        _closed.AddThemeColorOverride("font_color", new Color("a49c8b"));
        AddChild(_closed);
    }

    /// <summary>O novo pagamento por carga no negócio da casa de quem lidera.</summary>
    public event Action<int>? WageChosen;

    public event Action<ResourceKind>? GoodChosen;

    public void Refresh(Colony colony)
    {
        var open = colony.Businesses.Where(b => !b.IsClosed).ToList();
        var shown = string.Join("|", open.Select(b =>
            $"{Texts.Name(b, colony)}{Texts.Crew(b, colony)}{Texts.Accounts(b)}{Texts.Reason(b, colony)}{b.Wage}")) + $":{colony.Businesses.Count}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        StockPanel.Clear(_open);
        _empty.Visible = open.Count == 0;
        _empty.Text = "Nenhum negócio aberto. Uma casa abre o seu quando sabe bem o ofício e junta "
            + $"{Texts.Coins(colony.Rules.Businesses.OpenCoins)}. Você pode construir a sua oficina.";
        foreach (var business in open)
        {
            _open.AddChild(CreateRow(business, colony));
        }

        var closed = colony.Businesses.Where(b => b.IsClosed).Reverse().Take(ShownClosed).ToList();
        _closed.Visible = closed.Count > 0;
        _closed.Text = "Já fecharam:\n" + string.Join("\n", closed.Select(b => Texts.ClosedNote(b, colony)));
    }

    private HBoxContainer CreateRow(Business business, Colony colony)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        row.AddChild(new TextureRect
        {
            Texture = Sprites.Icon(business.Good),
            CustomMinimumSize = new Vector2(30, 30),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 1);
        words.AddChild(new Label { Text = Texts.Name(business, colony) });
        words.AddChild(Line(Texts.Crew(business, colony)));
        words.AddChild(Line(Texts.Accounts(business)));
        var reason = Line(Texts.Reason(business, colony));
        reason.AddThemeColorOverride("font_color", new Color("d9bd78"));
        words.AddChild(reason);
        row.AddChild(words);
        if (business == colony.FounderBusiness)
        {
            row.AddChild(CreateControls(business, colony));
        }

        return row;
    }

    private VBoxContainer CreateControls(Business business, Colony colony)
    {
        var rule = colony.Rules.Businesses;
        var controls = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        var pay = new HBoxContainer();
        pay.AddChild(StepButton("WageDown", "-", business.Wage - 1, business.Wage > rule.MinWage));
        pay.AddChild(new Label { Text = $"{Texts.Coins(business.Wage)} por carga", CustomMinimumSize = new Vector2(130, 0), HorizontalAlignment = HorizontalAlignment.Center });
        pay.AddChild(StepButton("WageUp", "+", business.Wage + 1, business.Wage < rule.MaxWage));
        controls.AddChild(pay);
        var goods = new HBoxContainer();
        foreach (var good in colony.Goods)
        {
            var button = GameHud.CreateButton(Texts.Name(good), toggle: true);
            button.Name = $"Make{good}";
            GameHud.SetIcon(button, Sprites.Icon(good), 17);
            button.SetPressedNoSignal(good == business.Good);
            button.Pressed += () => GoodChosen?.Invoke(good);
            goods.AddChild(button);
        }

        controls.AddChild(goods);
        return controls;
    }

    private Button StepButton(string name, string sign, int wage, bool isAllowed)
    {
        var button = GameHud.CreateButton(sign);
        (button.Name, button.Disabled, button.CustomMinimumSize) = (name, !isAllowed, new Vector2(30, 0));
        button.Pressed += () => WageChosen?.Invoke(wage);
        return button;
    }

    private static Label Line(string text)
    {
        var line = StockPanel.Small(text);
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return line;
    }
}
