using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que um morador diz quando propõe a próxima obra.</summary>
public static partial class Texts
{
    public static string ProposalNotice(Proposal proposal, Colony colony) =>
        $"{NameOf(colony, proposal.PersonId)} tem uma ideia: {(proposal.Reason == ProposalReason.MoreMouths ? "mais canteiros" : LowerFirst(Name(proposal.Building)))}";

    /// <summary>A fala de quem propõe, o custo e o que acontece com um sim.</summary>
    public static string Describe(Proposal proposal, Colony colony)
    {
        var rule = colony.Rules.Buildings[proposal.Building];
        var (wood, stone) = (rule.WoodCost - colony.Stock[ResourceKind.Wood], rule.StoneCost - colony.Stock[ResourceKind.Stone]);
        var missing = Cost(wood, stone);
        return $"{NameOf(colony, proposal.PersonId)} veio falar com você.\n\n\"{Plea(proposal, colony)}\"\n\n{(HeirPlea(proposal, colony) is { } why ? $"{why}\n\n" : "")}" +
            $"{Name(proposal.Building)}: {Cost(rule.WoodCost, rule.StoneCost)}{(proposal.Reason == ProposalReason.MoreMouths && colony.FieldsInProposal > 1 ? " por canteiro" : "")}. " +
            (missing == "" ? "O grupo já tem o material." : $"Ainda falta juntar {missing}.") +
            (proposal.Reason == ProposalReason.MoreMouths
                ? colony.FieldsInProposal > 1
                    ? "\nCom o seu sim, o grupo abre os canteiros um atrás do outro, junto dos que já existem, enquanto ainda der para semear."
                    : "\nCom o seu sim, o grupo abre o canteiro junto dos que já existem."
                : "\nCom o seu sim, o grupo cuida de tudo: junta o material, escolhe o lugar e termina a obra.");
    }

    private static string Plea(Proposal proposal, Colony colony) => proposal.Reason switch
    {
        ProposalReason.DarkPen => "Os bichos passam a noite no escuro, e lobo não precisa de mais do que isso. Uma tocha ao lado do cercado resolve.",
        ProposalReason.FullStore => $"Quase não temos onde pôr {LowerFirst(Name(colony.FullestResource ?? ResourceKind.Food))}. O que passar do que cabe, a gente deixa de guardar.",
        ProposalReason.LeanWinter => PleaForField(colony),
        ProposalReason.MoreMouths => PleaForMoreFields(colony),
        ProposalReason.NoStore => "Está tudo amontoado perto do fogo. Um armazém guardaria muito mais.",
        ProposalReason.NoWorkbench => "Sem uma bancada, não dá para fazer ferramenta que preste.",
        ProposalReason.NoCircle => "No fim do dia, cada um se encosta onde dá. Com uma mesa e uns bancos, a gente descansaria melhor e conversaria mais.",
        ProposalReason.NoPen when proposal.Building == BuildingKind.PigPen =>
            "Dá para trazer porcos da mata em vez de correr atrás deles toda vez. Só falta onde pôr.",
        ProposalReason.NoPen => "Tem galinha solta na mata. Com um galinheiro, teríamos ovos sem depender da estação.",
        ProposalReason.NoMarket => "Cada casa já tem o seu ofício, e a troca é feita de porta em porta. Uma banca juntaria tudo em um lugar só.",
        ProposalReason.NoBoard => "Já somos muitos para a notícia correr de boca em boca. Com um mural, todos saberiam o que acontece.",
        _ => "Tem barraca que passa a noite toda no escuro. Mais uma tocha, e se dorme melhor.",
    };

    /// <summary>De quem foi a ideia, para a Crônica; nulo quando não veio de um morador.</summary>
    private static string? IdeaOf(int? personId, Colony colony) => personId is { } id ? $"Foi ideia de {NameOf(colony, id)}." : null;
}
