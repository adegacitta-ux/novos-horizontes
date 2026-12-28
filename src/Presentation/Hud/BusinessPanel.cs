using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Cada negócio aberto: de quem é, quem trabalha nele, as contas e o motivo do que ele faz. No seu, o jogador decide.</summary>
public partial class BusinessPanel : VBoxContainer
{
    private const int ShownClosed = 3;

    private const int PictureWidth = 92;
    private const int Room = StorageParts.Width - PictureWidth - 26;

    private static readonly Vector2 FaceSize = new(38, 40);

    private readonly VBoxContainer _open = new();
    private readonly Label _empty = StorageParts.Line();
    private readonly Label _closedTitle = StorageParts.Title("Já fecharam");
    private readonly VBoxContainer _closed = new();
    private string _shown = "";

    public BusinessPanel()
    {
        Name = "BusinessPanel";
        AddThemeConstantOverride("separation", 8);
        _open.AddThemeConstantOverride("separation", 8);
        AddChild(_empty);
        AddChild(_open);
        AddChild(_closedTitle);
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
        StorageParts.Clear(_open);
        _empty.Visible = open.Count == 0;
        _empty.Text = "Nenhum negócio aberto. Uma casa abre o seu quando sabe bem o ofício e junta "
            + $"{Texts.Coins(colony.Rules.Businesses.OpenCoins)}. Você pode construir a sua oficina.";
        foreach (var business in open)
        {
            _open.AddChild(CreateRow(business, colony));
        }

        var closed = colony.Businesses.Where(b => b.IsClosed).Reverse().Take(ShownClosed).ToList();
        _closedTitle.Visible = _closed.Visible = closed.Count > 0;
        StorageParts.Clear(_closed);
        foreach (var business in closed)
        {
            _closed.AddChild(StorageParts.FaceLine(StorageParts.Face(colony, business.FounderId, "hammer"), Texts.ClosedNote(business, colony)));
        }
    }

    /// <summary>A oficina, o rosto de quem manda e de quem trabalha, as contas e o motivo.</summary>
    private PanelContainer CreateRow(Business business, Colony colony)
    {
        var card = new PanelContainer { Name = $"Business{business.Id}" };
        card.AddThemeStyleboxOverride("panel", StorageParts.Plate());
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var picture = Picture.Of(BuildingKind.Workshop, new Vector2(PictureWidth, PictureWidth));
        picture.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        row.AddChild(picture);
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 4);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        header.AddChild(Picture.Of(Picture.TextureOf(business.Good), new Vector2(26, 26)));
        header.AddChild(StorageParts.Title(Texts.Name(business, colony)));
        words.AddChild(header);
        var crew = new HFlowContainer();
        foreach (var id in business.Employees.Select(e => e.PersonId).Prepend(business.OwnerId))
        {
            crew.AddChild(StorageParts.Face(colony, id, side: (int)FaceSize.X));
        }

        words.AddChild(crew);
        words.AddChild(StorageParts.Line(Texts.Crew(business, colony), HudStyle.Text, Room));
        words.AddChild(CreateAccounts(business));
        words.AddChild(StorageParts.Line(Texts.Reason(business, colony), MenuStyle.Gold, Room));
        if (business == colony.FounderBusiness)
        {
            words.AddChild(CreateControls(business, colony));
        }

        row.AddChild(words);
        card.AddChild(row);
        return card;
    }

    private static VBoxContainer CreateAccounts(Business business)
    {
        var accounts = new VBoxContainer();
        accounts.AddThemeConstantOverride("separation", 2);
        var days = business.Days;
        accounts.AddChild(days.Count == 0
            ? StorageParts.Figures((business.Coins, "em caixa"))
            : StorageParts.Figures(
                (business.Coins, "em caixa"), (days.Sum(d => d.Income), "de vendas"), (days.Sum(d => d.Wages), "pagas"), (days.Sum(d => d.Loads), "cargas")));
        if (days.Count > 0)
        {
            accounts.AddChild(StorageParts.Line($"Vendas, pagamentos e cargas desde o dia {days[0].Day}.", width: Room));
        }

        return accounts;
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
}
