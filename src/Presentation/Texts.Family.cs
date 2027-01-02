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
        return $"O tempo passa para todos: a cada estação, ou {colony.Rules.Succession.DaysPerYearOfLife} dias, cada pessoa fica um ano mais velha. Você tem {colony.AgeOf(colony.Founder)} anos.\n\n" +
            "Um dia outra pessoa vai cuidar deste lugar. Se você formar uma família, pode ser um filho ou uma filha, com aptidões e " +
            "amizades próprias. Sem família, assume alguém do grupo, e a confiança recomeça baixa.\n\n" +
            "Para casar, clique no rosto de alguém com quem você fez amizade. O casamento é junto da fogueira, no fim da tarde, e a casa do casal começa a ser erguida depois dele.";
    }

    /// <summary>De onde vem uma criança e o que muda para quem a espera.</summary>
    public static string ChildrenLesson(Colony colony)
    {
        var births = colony.Rules.Succession.Births;
        return $"Um homem e uma mulher que formam um casal podem ter filhos enquanto ela tiver até {births.MaxMotherAge} anos, e ele, até {births.MaxFatherAge}, se tiverem barraca ou casa e se houver comida guardada. " +
            $"A gravidez dura {births.ExpectingDays} dias. Quem espera um filho não sai para caçar e, nos últimos {births.LightWorkDays} dias, deixa o trabalho pesado para os outros.\n\n" +
            "Qualquer casal pode adotar: uma criança da vila que perdeu os pais ou uma que chega de barco, sem família. Se for a sua família, você decide. " +
            $"Cada casal cria até {births.MaxChildren} filhos, e não há diferença entre eles: todos herdam e todos podem suceder os pais.";
    }

    /// <summary>De quem nasceu e, quando há, a razão do nome.</summary>
    private static string DescribeBirth(Person child, Colony colony) =>
        $"Nasceu {child.Name}, de {string.Join(" e ", colony.ParentsOf(child).Select(p => p.Name))}.{NameNote(child, colony)}";

    private static string NameNote(Person child, Colony colony) =>
        colony.FindPerson(child.NamesakeId ?? 0) is { } lost ? $" Leva o nome de {lost.Name}, que o inverno levou."
        : child.Name is "Nívea" or "Névio" ? " O nome lembra a neve do inverno em que nasceu."
        : colony.Chronicle.FirstOrDefault(e => e.Kind == ChronicleKind.Born)?.PersonId == child.Id ? " É a primeira criança a nascer na vila." : "";

    private static string DescribeAdoption(Person child, bool isFromSea, Colony colony) =>
        $"{string.Join(" e ", colony.GuardiansOf(child).Select(p => p.Name))} adotaram {child.Name}, " +
        (isFromSea ? "que chegou de barco, sem família." : "que tinha perdido os pais.");

    private static string DescribeAdoptionChoice(Person child, Colony colony)
    {
        var parents = colony.ParentsOf(child);
        var spouse = colony.PartnerOf(colony.Founder)?.Name;
        return $"{child.Name}, {Age(colony, child)}, " + (parents.Count == 0
                ? "veio no barco com a tripulação. Perdeu a família e não tem para onde ir."
                : $"perdeu os pais, {string.Join(" e ", parents.Select(p => p.Name))}. Hoje a vila cuida como pode.") + "\n\n" +
            $"Adotar: vai morar com você{(spouse is null ? "" : $" e {spouse}")}, como {(child.IsWoman ? "filha" : "filho")} da casa. É mais uma boca, que come metade até crescer, e um dia pode continuar o que você começou.\n" +
            $"Agora não: outro casal pode acolher. Se ninguém puder, {(parents.Count == 0 ? "a criança segue viagem no barco" : "a vila continua cuidando")}.\n\nO que você decide?";
    }

    private static string DescribeWedding(int? firstId, int? secondId, int guests, Colony colony) =>
        $"{NameOf(colony, firstId)} e {NameOf(colony, secondId)} se casaram" + guests switch
        {
            0 => ", sem festa. A casa dos dois começa quando houver material.",
            1 => " junto da fogueira, com uma pessoa de testemunha.",
            _ => $" junto da fogueira, e {guests} pessoas foram ver.",
        };

    public static string WeddingNotice(Person one, Person other) => one.IsFounder || other.IsFounder ? "O seu casamento é agora, junto da fogueira" : $"Casamento de {one.Name} e {other.Name}";

    /// <summary>O que a pessoa faz no casamento; nulo se não está em um.</summary>
    private static string? WeddingNote(Colony colony, Person person) =>
        colony.CurrentWedding is not { } wedding || !colony.IsAtWedding(person) ? null
        : wedding.Has(person.Id) ? wedding.VowsAt is null ? "Esperando para se casar" : "No próprio casamento"
        : $"No casamento de {NameOf(colony, wedding.FirstId)} e {NameOf(colony, wedding.SecondId)}";

    public static string ExpectingText(Colony colony, Person mother)
    {
        var births = colony.Rules.Succession.Births;
        return $"{(mother.IsFounder ? "Você espera" : $"{mother.Name} espera")} um filho seu{(mother.IsFounder && colony.PartnerOf(mother) is { } partner ? $" e de {partner.Name}" : "")}. Nasce em {colony.DaysToBirthOf(mother)} dias.\n\n" +
            $"Até lá, {(mother.IsFounder ? "evite a caça" : "ela não sai para caçar")}. Nos últimos {births.LightWorkDays} dias, o trabalho pesado fica para os outros, e o que ela faz rende menos.";
    }

    public static string MarriageQuestion(Colony colony, Person person) =>
        $"Casar com {person.Name}, {colony.AgeOf(person)} anos?\n\n" +
        $"{(colony.TalentOf(person) is { } skill ? $"Destaca-se por {Talent(skill)}. " : "")}Os filhos herdam um pouco das aptidões de cada um. " +
        "O casamento é para a vida toda.";

    public static string BirthText(Colony colony, Person child)
    {
        var other = colony.ParentsOf(child).FirstOrDefault(p => !p.IsFounder);
        var talent = colony.TalentOf(child) is { } skill ? $"Dizem que vai se destacar por {Talent(skill)}.\n\n" : "\n";
        return $"Nasceu {child.Name}, de você{(other is null ? "" : $" e {other.Name}")}.{NameNote(child, colony)}\n{talent}" +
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
        var loss = former.FatalWork is { } work ? $"{former.Name} morreu {AccidentAt(work)}, aos {colony.AgeOf(former)} anos."
            : former.DeathCause is { } cause ? $"{former.Name} morreu de {Name(cause).ToLowerInvariant()}, aos {colony.AgeOf(former)} anos."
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
            (views.Count == 0 ? "Não há mais ninguém para opinar." : $"No grupo, {string.Join(", ", views)}.") +
            (colony.Vow is { State: VowState.Standing } && colony.OpinionOf(person) is { } opinion ? $" {OpinionLine(opinion, colony)}" : "");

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
        0 => person.IsWoman ? "recém-nascida" : "recém-nascido",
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

        if (person.AdopterIds.Count > 0)
        {
            lines.Add($"Adoção: {string.Join(" e ", colony.GuardiansOf(person).Select(p => p.Name))}");
        }

        if (colony.FindPerson(person.NamesakeId ?? 0) is { } namesake)
        {
            lines.Add($"Leva o nome de {namesake.Name}, em memória");
        }

        if (colony.DaysToBirthOf(person) is { } days)
        {
            lines.Add($"Espera um filho: {(days <= 1 ? "falta um dia" : $"faltam {days} dias")}");
        }
        else if (colony.WeddingOf(person) is { GathersAt: null } wedding)
        {
            lines.Add($"Vai se casar com {NameOf(colony, wedding.FirstId == person.Id ? wedding.SecondId : wedding.FirstId)} no fim da tarde");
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

        // O que quem pode suceder pensa aparece antes da escolha, com a causa.
        if (colony.Vow is { State: VowState.Standing } && (colony.Heir == person || colony.CanNameHeir(person.Id) == CommandResult.Ok) && colony.OpinionOf(person) is { } opinion)
        {
            lines.Add(OpinionLine(opinion, colony));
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
        BirthObstacle.OnlyAdoption => "Podem adotar uma criança sem família",
        BirthObstacle.TooOld => "Passaram da idade de ter filhos, mas podem adotar",
        BirthObstacle.TooSoon => "Ainda é cedo para outro filho",
        BirthObstacle.NoHome => "Para ter um filho, falta uma barraca pronta",
        BirthObstacle.LittleFood => "Para ter um filho, falta comida guardada",
        BirthObstacle.Crowded when colony.HadFoodToSpare => $"Já moram {colony.People.Count(p => p.IsAlive)} pessoas aqui: por ora, sem filhos",
        BirthObstacle.Crowded => "A comida mal deu para todos no último ano: por ora, sem filhos",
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
