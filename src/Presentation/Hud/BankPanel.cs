using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As contas do banco: o cofre, quem guardou, quem deve e o motivo de cada resposta. O jogador guarda, tira e pede como os outros.</summary>
public partial class BankPanel : VBoxContainer
{
    private const int BarWidth = 110;
    private const int NameWidth = 155;
    private const int ShownLoans = 5;

    private static readonly Color Gold = new("d9bd78");

    private readonly Label _title = new();
    private readonly Label _state = Line();
    private readonly GridContainer _totals = StockPanel.CreateList();
    private readonly GridContainer _savers = StockPanel.CreateList();
    private readonly Label _loans = Line();
    private readonly Label _answers = Line();
    private readonly Label _own = Line();
    private readonly Label _chest = Line();
    private readonly Button _deposit = Create("BankDeposit");
    private readonly Button _withdraw = Create("BankWithdraw");
    private readonly Button _borrow = Create("BankBorrow");
    private readonly Button _chestIn = Create("ChestIn");
    private readonly Button _chestOut = Create("ChestOut");
    private string _shown = "";

    public BankPanel()
    {
        AddThemeConstantOverride("separation", 8);
        _state.AddThemeColorOverride("font_color", Gold);
        AddChild(_title);
        AddChild(_state);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 26);
        columns.AddChild(Column(310, false, new Label { Text = "As moedas" }, _totals, new Label { Text = "Quem guardou" }, _savers));
        columns.AddChild(Column(0, true, new Label { Text = "Empréstimos" }, _loans, new Label { Text = "Últimas respostas" }, _answers));
        AddChild(columns);
        AddChild(new HSeparator());
        AddChild(_own);
        AddChild(Row(_deposit, _withdraw, _borrow));
        AddChild(_chest);
        AddChild(Row(_chestIn, _chestOut));
        _deposit.Pressed += () => ErrandChosen?.Invoke(BankErrand.Deposit);
        _withdraw.Pressed += () => ErrandChosen?.Invoke(BankErrand.Withdraw);
        _borrow.Pressed += () => ErrandChosen?.Invoke(BankErrand.Borrow);
        _chestIn.Pressed += () => ChestMoved?.Invoke(true);
        _chestOut.Pressed += () => ChestMoved?.Invoke(false);
    }

    /// <summary>O que o fundador vai fazer no balcão.</summary>
    public event Action<BankErrand>? ErrandChosen;

    /// <summary>Verdadeiro quando as moedas da caixa comum vão para o banco.</summary>
    public event Action<bool>? ChestMoved;

    public void Refresh(Colony colony)
    {
        if (colony.Bank is not { } bank)
        {
            return;
        }

        var shown = $"{colony.Time.Day}:{colony.IsBankOpen}:{colony.BankHouse?.Id}:{bank.Vault}:{bank.OwnerId}:{bank.End}:{colony.Chest}:{colony.PurseOf(colony.Founder)}:{colony.LoanWantedBy(colony.Founder)}:"
            + $"{string.Join(",", bank.Deposits)}:{string.Join(",", bank.Loans)}:{string.Join(",", bank.Answers)}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _title.Text = Texts.BankName(colony, bank);
        _state.Text = Texts.BankState(colony, bank) + Texts.ReserveNote(colony, bank);
        StockPanel.Clear(_totals);
        var most = Math.Max(1, bank.Vault + bank.Lent);
        foreach (var (name, amount) in new[] { ("No cofre", bank.Vault), ("Emprestado", bank.Lent), ("Guardado pelos outros", bank.Saved), ("De quem abriu", Math.Max(0, bank.Own)) })
        {
            var label = StockPanel.Small(name);
            label.CustomMinimumSize = new Vector2(NameWidth, 0);
            StockPanel.AddBar(_totals, label, amount, most, BarWidth, StockPanel.InColor);
        }

        StockPanel.Clear(_savers);
        foreach (var deposit in bank.Deposits.OrderByDescending(d => d.Amount))
        {
            var name = StockPanel.Small(Texts.SaverName(colony, deposit));
            name.CustomMinimumSize = new Vector2(NameWidth, 0);
            StockPanel.AddBar(_savers, name, deposit.Amount, bank.Deposits.Max(d => d.Amount), BarWidth, StockPanel.InColor);
        }

        if (bank.Deposits.Count == 0)
        {
            _savers.AddChild(StockPanel.Small("ninguém ainda"));
        }

        var loans = bank.Loans.OrderBy(l => l.State != LoanState.Open).ThenByDescending(l => l.Id).Take(ShownLoans).ToList();
        _loans.Text = loans.Count == 0 ? "nenhum ainda" : string.Join("\n", loans.Select(l => Texts.LoanNote(colony, l)));
        _answers.Text = bank.Answers.Count == 0 ? "ninguém pediu ainda" : string.Join("\n", bank.Answers.Reverse().Take(4).Select(a => Texts.AnswerNote(colony, a)));

        _own.Text = Texts.FounderBankNote(colony);
        foreach (var (button, errand) in new[] { (_deposit, BankErrand.Deposit), (_withdraw, BankErrand.Withdraw), (_borrow, BankErrand.Borrow) })
        {
            var problem = Texts.BankProblem(colony, errand);
            button.Visible = !colony.IsBankers(colony.Founder);
            (button.Text, button.Disabled, button.TooltipText) = (Texts.BankErrandName(colony, errand), problem is not null, problem ?? "Você vai até o balcão.");
        }

        _chest.Text = Texts.ChestBankNote(colony);
        (_chestIn.Text, _chestIn.Disabled) = ($"Guardar {Texts.CoinsMoved(colony, colony.Chest)} da caixa comum", !colony.IsBankOpen || colony.Chest == 0);
        (_chestOut.Text, _chestOut.Disabled) = (
            $"Devolver {Texts.CoinsMoved(colony, colony.ChestSavings)} à caixa comum", !colony.IsBankOpen || colony.ChestSavings == 0 || bank.Vault == 0);
        _chestIn.TooltipText = _chestOut.TooltipText = colony.IsBankOpen ? "" : Texts.BankState(colony, bank);
    }

    private static Button Create(string name)
    {
        var button = GameHud.CreateButton("");
        button.Name = name;
        return button;
    }

    private static VBoxContainer Column(int width, bool expands, params Control[] children)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0), SizeFlagsHorizontal = expands ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin };
        foreach (var child in children)
        {
            column.AddChild(child);
        }

        return column;
    }

    private static HBoxContainer Row(params Button[] buttons)
    {
        var row = new HBoxContainer();
        foreach (var button in buttons)
        {
            row.AddChild(button);
        }

        return row;
    }

    private static Label Line()
    {
        var line = StockPanel.Small("");
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return line;
    }
}
