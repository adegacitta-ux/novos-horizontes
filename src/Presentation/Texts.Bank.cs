using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos do banco.</summary>
public static partial class Texts
{
    public static string BankIntro(Colony colony) =>
        $"{(colony.Bank is { } bank ? NameOf(colony, bank.OwnerId) : "Alguém")} abriu o primeiro banco da ilha, com moedas da própria casa no cofre.\n\n" +
        BankLesson(colony);

    private static string BankLesson(Colony colony)
    {
        var rule = colony.Rules.Bank;
        var owner = colony.Bank is { } bank ? NameOf(colony, bank.OwnerId) : "a casa dona do banco";
        return
            "Quem tem de sobra guarda ali. Quem quer abrir um negócio, ou precisa de caixa para pagar o serviço, pede emprestado e devolve um pouco por dia, " +
            $"com {rule.InterestPercent} moedas de juros para cada 100.\n\n" +
            $"Quem decide é {owner}: olha se a pessoa põe algo do próprio bolso, se vai ganhar o bastante para pagar e se já deixou de pagar antes. O motivo de cada resposta fica no painel.\n\n" +
            "Você não aprova empréstimos. Mas, se guardar ali moedas da caixa comum, o banco tem mais para emprestar. Cuidado: moeda emprestada só volta quando for paga.";
    }

    /// <summary>"Banco de Clara"; o da casa de quem lidera é "Banco da sua casa".</summary>
    public static string BankName(Colony colony, Bank bank) =>
        bank.OwnerId == colony.Founder.Id || colony.PartnerOf(colony.Founder)?.Id == bank.OwnerId ? "Banco da sua casa" : $"Banco de {NameOf(colony, bank.OwnerId)}";

    /// <summary>Se ele atende, por que não, e quanto ainda pode emprestar.</summary>
    public static string BankState(Colony colony, Bank bank) =>
        bank.End is { } end ? $"Fechando: {EndOf(end)}. Não empresta mais, e devolve o que guardou conforme recebe."
        : colony.BankHouse is null ? "A casa do banco está em obra."
        : (colony.IsBankOpen ? "" : $"Fechado agora: atende das {colony.Rules.Market.OpensHour}h às {colony.Rules.Market.ClosesHour}h. ")
            + (colony.CanLend > 0 ? $"Pode emprestar {Coins(colony.CanLend)} hoje." : "Não tem o que emprestar hoje.");

    /// <summary>A parte que nunca sai do cofre; vazio se ninguém guardou nada.</summary>
    public static string ReserveNote(Colony colony, Bank bank) =>
        bank is { End: null, Saved: > 0 } ? $" De cada 100 moedas guardadas, {colony.Rules.Bank.ReservePercent} ficam no cofre para quem vier buscar." : "";

    private static string EndOf(BankEnd end) => end switch
    {
        BankEnd.OwnerLeft => "quem cuidava foi embora",
        BankEnd.NoHeir => "quem cuidava morreu, e ninguém da família pôde assumir",
        _ => "perdeu mais do que tinha",
    };

    /// <summary>De quem são as moedas guardadas.</summary>
    public static string SaverName(Colony colony, Deposit deposit) =>
        deposit.PersonId is not { } id ? "Caixa comum" : id == colony.Founder.Id ? "Você" : NameOf(colony, id);

    /// <summary>Quanto foi pedido, quanto já voltou e como anda o pagamento.</summary>
    public static string LoanNote(Colony colony, Loan loan)
    {
        var who = loan.BorrowerId == colony.Founder.Id ? "Você" : NameOf(colony, loan.BorrowerId);
        return loan.State switch
        {
            LoanState.Paid => $"{who}: pediu {loan.Amount} no dia {loan.TakenDay} e pagou tudo.",
            LoanState.Lost => $"{who}: pediu {loan.Amount} no dia {loan.TakenDay} e deixou de pagar {loan.Left}.",
            _ => $"{who}: pediu {loan.Amount} no dia {loan.TakenDay}. Falta{(loan.Left == 1 ? "" : "m")} {loan.Left} de {loan.Amount + loan.Interest}, até {loan.Installment} por dia."
                + (loan.LateDays > 0 ? $" Atrasado há {(loan.LateDays == 1 ? "1 dia" : $"{loan.LateDays} dias")}: com {colony.Rules.Bank.LateDays}, perde o crédito." : ""),
        };
    }

    public static string AnswerNote(Colony colony, LoanAnswer answer) =>
        $"Dia {answer.Day}: {(answer.PersonId == colony.Founder.Id ? "você" : NameOf(colony, answer.PersonId))} pediu {answer.Amount}. {AnswerReason(answer)}";

    /// <summary>A resposta e as contas por trás dela.</summary>
    public static string AnswerReason(LoanAnswer answer) => answer.Kind switch
    {
        LoanAnswerKind.Granted => $"Sim: deve ganhar perto de {answer.Have} por dia, e a prestação é de {answer.Need}.",
        LoanAnswerKind.Rivalry => "Não: os dois não se dão.",
        LoanAnswerKind.BadRecord => "Não: já deixou de pagar antes.",
        LoanAnswerKind.AlreadyOwes => $"Não: ainda deve {answer.Have}.",
        LoanAnswerKind.LittleOfTheirOwn => $"Não: tem {(answer.Have == 0 ? "o bolso vazio" : $"só {Coins(answer.Have)}")}, e o banco pede ao menos {answer.Need} do próprio bolso.",
        LoanAnswerKind.CannotPay => (answer.Have == 0 ? "Não: o negócio não tem sobrado nada" : $"Não: o negócio deixa perto de {answer.Have} por dia") + $", e a prestação seria de {answer.Need}.",
        _ => $"Não: o cofre só pode emprestar {answer.Have} agora.",
    };

    /// <summary>O problema de cada ida de quem lidera ao balcão; nulo se dá para ir.</summary>
    public static string? BankProblem(Colony colony, BankErrand errand) =>
        colony.IsBankers(colony.Founder) ? "O banco é da sua casa."
        : !colony.IsBankOpen ? Describe(CommandResult.BankClosed)
        : errand switch
        {
            BankErrand.Deposit when colony.PurseOf(colony.Founder) == 0 => Describe(CommandResult.NotEnoughCoins),
            BankErrand.Withdraw when colony.SavingsOf(colony.Founder) == 0 => "A sua casa não tem nada guardado.",
            BankErrand.Borrow when colony.LoanOf(colony.Founder) is { } open => $"Você ainda deve {Coins(open.Left)}.",
            BankErrand.Borrow when colony.LoanWantedBy(colony.Founder) == 0 => colony.FounderBusiness is null
                ? "Você já tem o bastante para abrir um negócio." : "O caixa do seu negócio paga o serviço, ou a banca vende pouco.",
            _ => null,
        };

    public static string BankErrandName(Colony colony, BankErrand errand) => errand switch
    {
        BankErrand.Deposit => $"Guardar {CoinsMoved(colony, colony.PurseOf(colony.Founder))}",
        BankErrand.Withdraw => $"Tirar {CoinsMoved(colony, colony.SavingsOf(colony.Founder))}",
        _ => colony.LoanWantedBy(colony.Founder) is > 0 and var wanted ? $"Pedir {Coins(wanted)}" : "Pedir emprestado",
    };

    /// <summary>"5 moedas", o que se leva de cada vez; sem nenhuma, só "moedas".</summary>
    public static string CoinsMoved(Colony colony, int have) => have == 0 ? "moedas" : Coins(Math.Min(colony.Rules.Bank.Step, have));

    /// <summary>O que a sua casa tem no banco e o que ele responderia hoje a um pedido seu.</summary>
    public static string FounderBankNote(Colony colony)
    {
        var founder = colony.Founder;
        if (colony.IsBankers(founder))
        {
            return "O banco é da sua casa. Os empréstimos continuam seguindo as mesmas contas para todos.";
        }

        var note = $"A sua casa tem {Coins(colony.PurseOf(founder))} e {(colony.SavingsOf(founder) is > 0 and var saved ? $"{saved} no banco" : "nada no banco")}.";
        return BankProblem(colony, BankErrand.Borrow) is null
            ? $"{note} Se você pedisse {colony.LoanWantedBy(founder)} hoje: {LowerFirst(AnswerReason(colony.Consider(founder, colony.LoanWantedBy(founder))))}" : note;
    }

    public static string ChestBankNote(Colony colony) =>
        $"A caixa comum tem {Coins(colony.Chest)} e {(colony.ChestSavings > 0 ? $"{colony.ChestSavings} no banco" : "nada no banco")}. O que você guarda dela aumenta o que ele pode emprestar.";

    /// <summary>O saquinho de moedas: a caminho do banco ou no balcão.</summary>
    private static string Banking(Colony colony, Person person)
    {
        var isServed = person.StoringMinutes > 0;
        return person.Order!.Errand switch
        {
            BankErrand.Deposit => (isServed ? "Guardando moedas no banco" : "Levando moedas para guardar no banco") + (person.IsFounder ? "" : "\nMotivo: a casa tem de sobra"),
            BankErrand.Withdraw => (isServed ? "Tirando moedas do banco" : "Indo buscar moedas no banco") + (person.IsFounder ? "" : "\nMotivo: faltam moedas em casa"),
            _ => (isServed ? "Pedindo um empréstimo" : "Indo ao banco pedir um empréstimo")
                + (person.IsFounder ? "" : $"\nMotivo: {(colony.Businesses.Any(b => !b.IsClosed && colony.HouseOf(person).Members.Any(m => m.Id == b.OwnerId)) ? "o caixa do negócio não paga o serviço" : "quer abrir um negócio")}"),
        };
    }

    /// <summary>O que a pessoa tem com o banco, para a ficha dela; vazio se não tem nada.</summary>
    private static string BankNote(Colony colony, Person person)
    {
        var note = colony.Bank?.OwnerId == person.Id ? " Cuida do banco." : "";
        note += colony.SavingsOf(person) is > 0 and var saved ? $" Guarda {Coins(saved)} no banco." : "";
        return note + (colony.LoanOf(person) is { } loan ? $" Deve {Coins(loan.Left)} ao banco{(loan.LateDays > 0 ? ", com atraso" : "")}." : "");
    }

    private static string BankText(Colony colony) => colony.Bank is { } bank ? $"{BankName(colony, bank)}. {BankState(colony, bank)}" : "Banco fechado, à espera de quem o abra de novo";

    private static string AddBank(Colony colony, List<SheetLine> lines, List<SheetAction> actions)
    {
        if (colony.Bank is not { } bank)
        {
            return "Fechado, à espera de outra casa que o abra.";
        }

        var most = Math.Max(1, bank.Vault + bank.Lent);
        lines.Add(new SheetLine("Quem cuida", colony.FindPerson(bank.OwnerId) is { } owner ? Called(owner) : "ninguém"));
        lines.Add(new SheetLine("No cofre", Coins(bank.Vault), (float)bank.Vault / most));
        lines.Add(new SheetLine("Emprestado", Coins(bank.Lent), (float)bank.Lent / most));
        lines.Add(new SheetLine("Guardado pelos outros", Coins(bank.Saved)));
        if (!colony.IsBankers(colony.Founder))
        {
            foreach (var (command, errand) in new[]
                { (SheetCommand.BankDeposit, BankErrand.Deposit), (SheetCommand.BankWithdraw, BankErrand.Withdraw), (SheetCommand.BankBorrow, BankErrand.Borrow) })
            {
                // Guardar está sempre ali; o resto, quando faz sentido. O painel das contas mostra tudo e diz por quê.
                var problem = BankProblem(colony, errand);
                if (problem is null || errand == BankErrand.Deposit)
                {
                    actions.Add(new SheetAction(command, BankErrandName(colony, errand), problem));
                }
            }
        }

        actions.Add(new SheetAction(SheetCommand.ShowBank, "Ver as contas"));
        return BankState(colony, bank) + (bank.Answers.LastOrDefault() is { } answer ? $"\n{AnswerNote(colony, answer)}" : "");
    }

    private static string DescribeBank(Colony colony, GameEvent happened)
    {
        var who = happened.PersonId == colony.Founder.Id ? "Você" : NameOf(colony, happened.PersonId);
        var coins = Coins(happened.Amount);
        return happened.Kind switch
        {
            EventKind.BankPlanned => $"{who} juntou moedas e marcou o lugar de um banco.",
            EventKind.BankOpened => $"Abriu o banco de {NameOf(colony, happened.PersonId)}.",
            EventKind.CoinsSaved => $"{who} guardou {coins} no banco.",
            EventKind.CoinsWithdrawn => $"{who} tirou {coins} do banco.",
            EventKind.VaultRanShort => $"{who} foi buscar moedas no banco, e o cofre só tinha {coins}: o resto está emprestado.",
            EventKind.LoanGranted => $"O banco emprestou {coins} a {LowerYou(who)}.",
            EventKind.LoanRefused => colony.LastBank?.Answers.LastOrDefault(a => a.PersonId == happened.PersonId && a.Day == new GameTime(happened.Minute).Day) is { } answer
                ? $"{who} pediu {coins} ao banco. {AnswerReason(answer)}" : $"{who} pediu {coins} ao banco, e a resposta foi não.",
            EventKind.LoanLate => $"{who} não pagou a prestação de hoje. Ainda deve {coins} ao banco.",
            EventKind.LoanRepaid => $"{who} terminou de pagar o banco.",
            EventKind.LoanLost => $"{who} deixou de pagar {coins}. O banco perdeu essas moedas e não empresta mais a essa casa.",
            EventKind.BankInherited => $"{who} passou a cuidar do banco que era de {NameOf(colony, happened.OtherId)}.",
            EventKind.BankClosing => $"O banco vai fechar: {EndOf((BankEnd)happened.Amount)}. Até lá, devolve o que guardou.",
            _ => happened.Amount == 0 ? "O banco fechou e devolveu tudo o que guardava." : $"O banco fechou sem poder devolver {coins}.",
        };
    }

    private static string LowerYou(string who) => who == "Você" ? "você" : who;
}
