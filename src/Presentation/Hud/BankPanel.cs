using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As contas do banco: o cofre, quem guardou, quem deve e o motivo de cada resposta. O jogador guarda, tira e pede como os outros.</summary>
public partial class BankPanel : VBoxContainer
{
    private const int ShownLoans = 5;
    private const int ShownAnswers = 4;

    private readonly Label _title = StorageParts.Title("");
    private readonly Label _state = StorageParts.Line(color: MenuStyle.Gold);
    private readonly VBoxContainer _totals = new();
    private readonly VBoxContainer _savers = CreateList();
    private readonly VBoxContainer _loans = CreateList();
    private readonly VBoxContainer _answers = CreateList();
    private readonly Label _own = StorageParts.Line(color: HudStyle.Text);
    private readonly Label _chest = StorageParts.Line(color: HudStyle.Text);
    private readonly Button _deposit = Create("BankDeposit");
    private readonly Button _withdraw = Create("BankWithdraw");
    private readonly Button _borrow = Create("BankBorrow");
    private readonly Button _chestIn = Create("ChestIn");
    private readonly Button _chestOut = Create("ChestOut");
    private string _shown = "";

    public BankPanel()
    {
        Name = "BankPanel";
        AddThemeConstantOverride("separation", 6);
        AddChild(_title);
        AddChild(_totals);
        AddChild(_state);
        AddChild(StorageParts.Title("A sua casa e a caixa comum"));
        AddChild(_own);
        AddChild(Row(_deposit, _withdraw, _borrow));
        AddChild(_chest);
        AddChild(Row(_chestIn, _chestOut));
        foreach (var (name, list) in new[] { ("Últimas respostas", _answers), ("Empréstimos", _loans), ("Quem guardou", _savers) })
        {
            AddChild(StorageParts.Title(name));
            AddChild(list);
        }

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
        StorageParts.Clear(_totals);
        _totals.AddChild(StorageParts.Figures(
            (bank.Vault, "no cofre"), (bank.Lent, "emprestadas"), (bank.Saved, "dos outros"), (Math.Max(0, bank.Own), "de quem abriu")));
        Fill(_savers, "ninguém ainda", bank.Deposits.OrderByDescending(d => d.Amount).Select(d => (Control)StorageParts.BarLine(
            StorageParts.Face(colony, d.PersonId, d.PersonId is null ? "coins" : "people"), Texts.SaverName(colony, d), d.Amount,
            bank.Deposits.Max(o => o.Amount), StorageParts.Width, StockPanel.InColor)));
        Fill(_loans, "nenhum ainda", bank.Loans.OrderBy(l => l.State != LoanState.Open).ThenByDescending(l => l.Id).Take(ShownLoans)
            .Select(l => StorageParts.FaceLine(StorageParts.Face(colony, l.BorrowerId), Texts.LoanNote(colony, l))));
        Fill(_answers, "ninguém pediu ainda", bank.Answers.Reverse().Take(ShownAnswers)
            .Select(a => StorageParts.FaceLine(StorageParts.Face(colony, a.PersonId), Texts.AnswerNote(colony, a))));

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

    private static void Fill(VBoxContainer list, string empty, IEnumerable<Control> rows)
    {
        StorageParts.Clear(list);
        foreach (var row in rows.DefaultIfEmpty(StorageParts.Line(empty)))
        {
            list.AddChild(row);
        }
    }

    private static VBoxContainer CreateList()
    {
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 4);
        return list;
    }

    private static HFlowContainer Row(params Button[] buttons)
    {
        var row = new HFlowContainer();
        foreach (var button in buttons)
        {
            row.AddChild(button);
        }

        return row;
    }
}
