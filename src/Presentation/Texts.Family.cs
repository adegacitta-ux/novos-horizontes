using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos da família, da velhice e da troca de liderança.</summary>
public static partial class Texts
{
    public static string FamilyIntro(Colony colony)
    {
        var left = colony.Rules.Succession;
        return $"O tempo passa para todos: a cada ano do calendário, de {colony.Rules.DaysPerYear} dias, cada pessoa fica um ano mais velha. Você tem {colony.AgeOf(colony.Founder)} anos.\n\n" +
            "Um dia outra pessoa vai cuidar deste lugar. Se você formar uma família, pode ser um filho ou uma filha, com aptidões e " +
            "amizades próprias. Sem família, assume alguém do grupo, e a confiança recomeça baixa.\n\n" +
            $"Para casar, clique no rosto de alguém com quem você fez amizade. Um casal com barraca e comida guardada pode ter até " +
            $"{left.Births.MaxChildren} filhos, até os {left.Births.MaxParentAge} anos.";
    }

    public static string MarriageQuestion(Colony colony, Person person) =>
        $"Casar com {person.Name}, {colony.AgeOf(person)} anos?\n\n" +
        $"{(colony.TalentOf(person) is { } skill ? $"Destaca-se por {Talent(skill)}. " : "")}Os filhos herdam um pouco das aptidões de cada um. " +
        "O casamento é para a vida toda.";

    public static string BirthText(Colony colony, Person child)
    {
        var other = colony.ParentsOf(child).FirstOrDefault(p => !p.IsFounder);
        var talent = colony.TalentOf(child) is { } skill ? $"Dizem que vai se destacar por {Talent(skill)}.\n\n" : "\n";
        return $"Nasceu {child.Name}, de você{(other is null ? "" : $" e {other.Name}")}.\n{talent}" +
            $"Criança come metade e não trabalha. Aos {colony.Rules.Succession.YouthFrom} anos começa a ajudar, e aos " +
            $"{colony.Rules.Succession.AdultFrom} já pode assumir este lugar. Falta {LifeDays(colony, colony.Rules.Succession.AdultFrom)}.";
    }

    public static string FarewellText(Colony colony) =>
        $"Você tem {colony.AgeOf(colony.Founder)} anos, e o corpo avisa que o fim está perto: {DaysLeft(colony.DaysLeftOf(colony.Founder))}.{LastToKnow(colony, colony.Founder.Id)}\n\n" +
        (colony.Heir is { } heir ? $"{heir.Name} já sabe que vai continuar o que você começou."
            : colony.People.Any(p => colony.CanNameHeir(p.Id) == CommandResult.Ok)
                ? "Ninguém sabe ainda quem vai continuar. Anunciar agora ajuda o grupo a aceitar a troca."
                : "Não há ninguém da família para continuar. O grupo vai escolher quem mais respeita.");

    /// <summary>O que aconteceu, quem pode assumir e como o grupo receberia cada um.</summary>
    public static string Describe(SuccessionPlan plan, Colony colony)
    {
        var former = colony.Founder;
        var loss = former.DeathCause is { } cause ? $"{former.Name} morreu de {Name(cause).ToLowerInvariant()}, aos {colony.AgeOf(former)} anos."
            : $"{former.Name} morreu de velhice, aos {colony.AgeOf(former)} anos.";
        var led = colony.Time.Day - colony.Terms[^1].FromDay;
        var opening = plan.Kind == SuccessionKind.HeirComesOfAge
            ? $"{NameOf(colony, plan.Candidates[0].PersonId)} chegou à idade de assumir. {former.Name} cuidou deste lugar até aqui."
            : $"{loss} Cuidou deste lugar por {led} {(led == 1 ? "dia" : "dias")}.";
        var question = plan.Kind switch
        {
            SuccessionKind.ChildSucceeds when plan.IsPlayersChoice => "Quem da família continua?",
            SuccessionKind.ChildSucceeds => "A família continua.",
            SuccessionKind.Regency =>
                $"{NameOf(colony, plan.FutureHeirId)} ainda é menor. Até lá, outra pessoa cuida do lugar. A confiança recomeça baixa.",
            SuccessionKind.RelativeSucceeds => "Não há filhos adultos, mas a família é maior do que isso.",
            SuccessionKind.HeirComesOfAge => "Quem fica no comando daqui em diante?",
            _ => "Não há ninguém da família. O grupo se volta para quem mais respeita. A confiança recomeça baixa.",
        };
        return $"{opening}\n\n{question}\n\n" + string.Join("\n\n", plan.Candidates.Take(MaxCandidates).Select(c => Describe(c, colony)));
    }

    /// <summary>Quantos candidatos cabem em uma mensagem.</summary>
    public const int MaxCandidates = 4;

    private static string Describe(Successor candidate, Colony colony)
    {
        var person = colony.FindPerson(candidate.PersonId)!;
        var reception = colony.ReceptionOf(person.Id);
        var skill = colony.TalentOf(person) is { } talent ? $"Destaca-se por {Talent(talent)}." : "Faz um pouco de tudo.";
        List<string> views = [];
        Add(reception.Supporters, "apoia", "apoiam");
        Add(reception.Accepting, "aceita", "aceitam");
        Add(reception.Doubters, "desconfia", "desconfiam");
        return $"{person.Name}, {candidate.Age} anos{(colony.Heir == person ? ", com o nome já anunciado" : "")}. {skill}\n" +
            (views.Count == 0 ? "Não há mais ninguém para opinar." : $"No grupo, {string.Join(", ", views)}.");

        void Add(int count, string one, string many)
        {
            if (count > 0)
            {
                views.Add($"{count} {(count == 1 ? one : many)}");
            }
        }
    }

    public static string SuccessorButton(SuccessionPlan plan, Successor candidate, Colony colony) =>
        plan.IsPlayersChoice ? $"Escolher {NameOf(colony, candidate.PersonId)}" : $"Continuar com {NameOf(colony, candidate.PersonId)}";

    /// <summary>A idade em palavras; quem nasceu há pouco ainda não tem um ano.</summary>
    public static string Age(Colony colony, Person person) => colony.AgeOf(person) switch
    {
        0 => "recém-nascido",
        1 => "1 ano",
        var age => $"{age} anos",
    };

    /// <summary>A fase da vida e o que ela muda; vazio para um adulto.</summary>
    public static string LifeNote(Colony colony, Person person)
    {
        if (colony.IsFarewell(person))
        {
            return $"No fim da vida: {DaysLeft(colony.DaysLeftOf(person))}.";
        }

        var rule = colony.Rules.Succession;
        return colony.StageOf(person) switch
        {
            LifeStage.Child => $"Ainda é criança. Começa a ajudar aos {rule.YouthFrom} anos.",
            LifeStage.Youth => $"Ajuda no que pode e rende {rule.WorkPercent[LifeStage.Youth]}%. Será adulto aos {rule.AdultFrom} anos.",
            LifeStage.Elder => $"Tem o peso da idade: rende {rule.WorkPercent[LifeStage.Elder]}%.",
            _ => "",
        };
    }

    /// <summary>Pais, par, filhos e o que falta para o casal ter um filho.</summary>
    public static IReadOnlyList<string> Family(Colony colony, Person person)
    {
        var lines = new List<string>();
        if (colony.ParentsOf(person) is { Count: > 0 } parents)
        {
            lines.Add($"Pais: {string.Join(" e ", parents.Select(p => p.Name))}");
        }

        if (colony.ChildrenOf(person) is { Count: > 0 } children)
        {
            lines.Add("Filhos: " + string.Join(", ", children.Select(c =>
                c.IsAlive ? $"{c.Name} ({(c.DepartedAt is null ? $"{colony.AgeOf(c)}" : "partiu")})" : $"{c.Name} (morreu)")));
        }

        if (colony.Heir == person)
        {
            lines.Add(colony.IsRegency ? "Vai assumir quando crescer" : "Todos já sabem que vai suceder você");
        }

        if (colony.PartnerOf(person) is not null && colony.BirthObstacleOf(person) is { } obstacle && Describe(obstacle, colony) is { } next)
        {
            lines.Add(next);
        }

        return lines;
    }

    private static string? Describe(BirthObstacle obstacle, Colony colony) => obstacle switch
    {
        BirthObstacle.None => "Podem ter um filho a qualquer momento",
        BirthObstacle.TooSoon => "Ainda é cedo para outro filho",
        BirthObstacle.NoHome => "Para ter um filho, falta uma barraca pronta",
        BirthObstacle.LittleFood => "Para ter um filho, falta comida guardada",
        BirthObstacle.Crowded => $"Já moram {colony.Rules.Succession.Births.MaxPeople} pessoas aqui: por ora, sem filhos",
        _ => null,
    };

    /// <summary>O que a pessoa acha de quem lidera agora.</summary>
    public static string Describe(LeaderView view) => view.Level switch
    {
        AcceptanceLevel.Supports => "Apoia você no comando",
        AcceptanceLevel.Doubts => "Desconfia de você no comando",
        _ => "Aceita você no comando",
    } + view.Cause switch
    {
        AcceptanceCause.LikesHeir => ": gosta de você.",
        AcceptanceCause.DislikesHeir => ": vocês não se dão.",
        AcceptanceCause.LikedLeader => ": gostava de quem veio antes.",
        AcceptanceCause.DislikedLeader => ": não gostava de quem veio antes.",
        AcceptanceCause.Capable => ": respeita o que você sabe fazer.",
        AcceptanceCause.Inexperienced => ": acha que falta experiência.",
        AcceptanceCause.Prepared => ": teve tempo de se acostumar com a ideia.",
        AcceptanceCause.SuddenLoss => ": a perda foi repentina.",
        AcceptanceCause.NotFamily => ": você não é da família.",
        AcceptanceCause.PassedOver => ": esperava ser a pessoa escolhida.",
        _ => ".",
    };

    /// <summary>Quem governou e por quanto tempo, um por linha.</summary>
    public static IEnumerable<string> Leaders(Colony colony) => colony.Terms.Select(t =>
        $"{NameOf(colony, t.PersonId)}: dia {t.FromDay} ao {t.ToDay ?? colony.Time.Day}" + (t.How == SuccessionKind.Regency ? ", até o herdeiro crescer" : ""));

    /// <summary>O nome de quem não escolheu nenhum.</summary>
    public static string DefaultName(Address address) => address == Address.Feminine ? "Fundadora" : "Fundador";

    /// <summary>Ajusta "o fundador" a como o jogador quer ser tratado e, depois da primeira sucessão, ao nome de quem lidera.</summary>
    public static string ForLeader(string text, Colony colony)
    {
        if (colony.Terms.Count < 2 && colony.Founder.Address == Address.Masculine)
        {
            return text;
        }

        if (colony.Terms.Count < 2 && colony.Founder.Address == Address.Feminine)
        {
            return text.Replace("O fundador", "A fundadora").Replace("ao fundador", "à fundadora").Replace("do fundador", "da fundadora")
                .Replace("no fundador", "na fundadora").Replace("o fundador", "a fundadora");
        }

        var name = colony.Founder.Name;
        return text.Replace("O fundador", name).Replace("ao fundador", $"a {name}").Replace("do fundador", $"de {name}")
            .Replace("no fundador", $"em {name}").Replace("o fundador", name);
    }

    /// <summary>Quem liderava quando o fato aconteceu, para começar uma frase.</summary>
    private static string LeaderAt(Colony colony, long minute)
    {
        // Um líder pode assumir e agir no mesmo dia: vale o último que já tinha começado.
        var changes = colony.Chronicle.Where(e => e.Kind == ChronicleKind.LeaderChanged && e.Minute <= minute).ToList();
        if (changes.Count > 0)
        {
            return NameOf(colony, changes[^1].PersonId);
        }

        var first = colony.FindPerson(colony.Terms[0].PersonId)!;
        return first.Address switch { Address.Feminine => "A fundadora", Address.ByName => first.Name, _ => "O fundador" };
    }

    private static string DescribeChange(Colony colony, int? personId, int? formerId, SuccessionKind? kind)
    {
        var (who, former) = (NameOf(colony, personId), NameOf(colony, formerId));
        return kind switch
        {
            SuccessionKind.Regency => $"{who} cuida do lugar de {former} até o herdeiro crescer.",
            SuccessionKind.HeirComesOfAge => $"{who} cresceu e assumiu o que era seu por direito, depois de {former}.",
            SuccessionKind.GroupMemberSucceeds when personId == formerId => $"{who} ficou no comando de vez.",
            SuccessionKind.GroupMemberSucceeds => $"O grupo escolheu {who} para continuar depois de {former}.",
            _ => $"{who} assumiu depois de {former}.",
        };
    }

    private static bool IsPlaying(Colony colony, Person person) => colony.StageOf(person) == LifeStage.Child;

    private static string DaysLeft(int days) => days <= 1 ? "resta um dia" : $"restam {days} dias";

    private static string LifeDays(Colony colony, int years)
    {
        var days = years * colony.Rules.Succession.DaysPerYearOfLife;
        return $"{years} anos, ou {days} dias";
    }
}
