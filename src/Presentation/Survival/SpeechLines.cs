using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Como uma fala soa.</summary>
public enum Tone
{
    Murmur,
    Laugh,
    Argue,
}

/// <summary>Uma fala e o tom dela; sem dizer nada, é um murmúrio.</summary>
public readonly record struct Line(string Text, Tone Tone = Tone.Murmur)
{
    public static implicit operator Line(string text) => new(text);
}

/// <summary>O que cada morador diria agora. Só fala do que está mesmo acontecendo com ele.</summary>
public static class SpeechLines
{
    /// <summary>Abaixo disso, a necessidade vira assunto.</summary>
    private const int Low = GameRules.Full * 4 / 10;

    /// <summary>Até esta hora, como se dormiu ainda é assunto.</summary>
    private const int MorningEnds = 10;

    /// <summary>As falas possíveis e se o assunto é urgente, para passar na frente dos outros.</summary>
    public static (bool IsUrgent, IReadOnlyList<Line> Lines) For(Colony colony, Person person)
    {
        if (IsLow(colony, person, NeedKind.Water))
        {
            return (true, ["Que sede.", "Preciso de água.", "A boca está seca."]);
        }

        if (IsLow(colony, person, NeedKind.Food))
        {
            return (true, colony.Stock[ResourceKind.Food] == 0
                ? ["Não sobrou nada para comer.", "A despensa está vazia."]
                : ["Que fome.", "Preciso comer alguma coisa."]);
        }

        if (IsLow(colony, person, NeedKind.Shelter))
        {
            return (true, ["Estou gelando.", "Não sinto as mãos.", "Preciso me aquecer."]);
        }

        if (person.IsTakingBreak)
        {
            return (true, ["Só um minuto, já volto.", "Preciso recuperar o fôlego.", "Que canseira."]);
        }

        return (false, [.. Everyday(colony, person)]);
    }

    private static bool IsLow(Colony colony, Person person, NeedKind need) =>
        colony.IsNeedActive(need) && person.GetNeed(need).Value < Low;

    private static IEnumerable<Line> Everyday(Colony colony, Person person)
    {
        if (colony.CurrentWedding is { } wedding && colony.IsAtWedding(person))
        {
            var isOver = colony.StageOf(wedding) == WeddingStage.Feast;
            return wedding.Has(person.Id)
                ? isOver ? ["Agora é nós dois.", new("Todo mundo veio!", Tone.Laugh)] : ["Com você, até o fim.", "Eu prometo.", "Minha casa é onde você estiver."]
                : isOver ? [new("Viva os dois!", Tone.Laugh), new("Ha ha! Até que enfim!", Tone.Laugh), "Que durem muito."] : ["Olha a cara dos dois.", "Quieto, vão começar.", "Lembrei dos meus."];
        }

        if (colony.Greeting is { } greeting && (person.Gesture is { Kind: GestureKind.Greet } || colony.IsWaitingForBoat(person)))
        {
            return person.Id != greeting.PersonId ? ["Terra firme, enfim.", "Vimos a fumaça de longe.", "Não esperava ninguém na praia."]
                : colony.Boat is { } boat && colony.Time.TotalMinutes < boat.LandsAt ? ["Estão perto. Já dá para contar as cabeças.", "Que o vento ajude."]
                : greeting.Cause switch
                {
                    GreetingCause.OldFriend => [new("Você voltou!", Tone.Laugh), "Guardei uma história para contar."],
                    GreetingCause.CameLikeThis => ["Eu também cheguei assim.", "O chão para de balançar logo.", "Vem, tem fogo aceso."],
                    _ => ["Bem-vindos. Eu mostro o caminho.", "Cuidado com as pedras.", "Vem, tem fogo aceso."],
                };
        }

        if (colony.IsWaitingForHome(person))
        {
            return ["Tem lugar perto do fogo?", "Eu sei carregar lenha.", "Vocês moram aqui para sempre?"];
        }

        if (person.IsVisitor)
        {
            return ["Então é aqui que vocês vivem.", "Fizeram tudo isso sozinhos?", "Faz tempo que não piso em terra."];
        }

        if (colony.StageOf(person) == LifeStage.Child)
        {
            // Quem já fala repete a história que ouviu.
            if (colony.Tale is { } heard && colony.GrewUpWith(person, heard) && colony.AgeOf(person) >= colony.Rules.Heritage.AsksFrom && (person.Id + colony.Time.Hour) % 3 == 0)
            {
                return [.. Texts.ChildTaleLines(heard).Select(l => new Line(l))];
            }

            // A criança diz do que sente falta, e não que está mal.
            if (colony.ShowsMood(person) && colony.MoodOf(person) is MoodLevel.Tense or MoodLevel.Stressed)
            {
                return person.Feeling?.Cause switch
                {
                    MoodCause.Grief or MoodCause.Missing => ["Quando é que volta?", "Guardei um lugar na roda.", "Posso ficar aqui com você?"],
                    MoodCause.Hunger or MoodCause.Thirst or MoodCause.Rationing => ["Tem mais?", "Minha barriga está fazendo barulho.", "Hoje a gente come?"],
                    MoodCause.Cold or MoodCause.Winter or MoodCause.LeakyTent or MoodCause.Homeless => ["Estou com frio.", "Posso ficar perto do fogo?", "Amanhã esquenta?"],
                    _ => ["Não quero brincar agora.", "Você está bravo comigo?", "Fica aqui um pouco?"],
                };
            }

            return ["Olha o que eu achei!", new("Ha ha! Você não me pega!", Tone.Laugh), "Conta aquela história de novo?", "Quando eu crescer, vou ter um barco."];
        }

        if (colony.ExpectingProgressOf(person) > 0.4f && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            return ["Chutou. Sente aqui.", "Já pensei em três nomes.", new("Come por dois, trabalha por meio. Ha ha!", Tone.Laugh)];
        }

        // Uma descoberta é assunto até o dia seguinte.
        if (colony.Discoveries.LastOrDefault(d => d.FoundAt is { } at && colony.Time.TotalMinutes - at < GameTime.MinutesPerDay) is { } found
            && !person.IsFounder && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            return [.. Texts.DiscoveryLines(found, person).Select(l => new Line(l))];
        }

        // A noite mais fria é assunto no dia seguinte.
        if (colony.ColdNight is { EndedAt: { } dawn } night && !person.IsFounder && colony.Time.TotalMinutes - dawn < GameTime.MinutesPerDay / 2
            && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            return [.. Texts.ColdNightLines(night, person).Select(l => new Line(l))];
        }

        // A história contada às crianças também, e mais ainda no dia em que alguém a desfaz.
        if (colony.Tale is { } tale && !person.IsFounder && colony.Time.TotalMinutes - (tale.UncoveredAt ?? tale.Minute) < GameTime.MinutesPerDay
            && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            return [.. Texts.TaleLines(tale, person, colony.GrewUpWith(person, tale)).Select(l => new Line(l))];
        }

        // A promessa é assunto na noite em que é feita e no dia seguinte; quebrada, também.
        if (colony.Vow is { } vow && !person.IsFounder && colony.Time.TotalMinutes - vow.LastMinute < GameTime.MinutesPerDay
            && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            return [.. Texts.VowLines(vow, colony.IsTouchedBy(person, vow.Kind)).Select(l => new Line(l))];
        }

        if (colony.IsFarewell(person))
        {
            return ["Vi este lugar nascer.", "Cuidem bem disto aqui.", "Já posso descansar."];
        }

        if (person.IsFounder && colony.ShowsMood(person) && colony.MoodOf(person) is MoodLevel.Tense or MoodLevel.Stressed)
        {
            return ["Preciso respirar um pouco.", "Todos esperam que eu saiba o que fazer.", "Já passamos por pior."];
        }

        // De manhã, quem acordou diferente fala disso; no resto do dia, só de vez em quando.
        if (colony.DispositionLevelOf(person) is var level and not DispositionLevel.Common && !colony.IsNight && person.Gesture is null
            && (person.Id + colony.Time.Hour) % (colony.Time.Hour < MorningEnds ? 2 : 6) == 0)
        {
            return Morning(person, level);
        }

        if (colony.HasMood(person) && colony.MoodOf(person) == MoodLevel.Stressed)
        {
            return ["Não aguento mais.", "Me deixem em paz.", "Assim não dá para viver."];
        }

        if (colony.Proposal is { State: ProposalState.Asked } proposal && proposal.PersonId == person.Id)
        {
            return ["Tive uma ideia.", "Preciso falar com você.", "Dava para fazer uma coisa boa ali."];
        }

        // Rivais que se cruzam discutem, quando o trabalho os põe lado a lado.
        if (!colony.IsAtLeisure(person) && RivalBeside(colony, person) is { } rival)
        {
            return [.. Blame(colony, person, rival), new($"Sai da minha frente, {rival.Name}!", Tone.Argue), new($"Isso não é da sua conta, {rival.Name}!", Tone.Argue), new("De novo isso?", Tone.Argue)];
        }

        // O gesto fala por si.
        if (person.Gesture is not null)
        {
            return [];
        }

        if (colony.IsAtLeisure(person))
        {
            return Company(colony, person);
        }

        if (colony.IsRaining)
        {
            return colony.IsSnowing ? ["Mais neve.", "Esse frio não acaba."] : ["Lá vem água.", "A lenha vai molhar."];
        }

        // Na primeira missão, a conversa é sobre onde passar a noite.
        if (colony.Mission == MissionStage.Landing)
        {
            return ["Onde vamos ficar?", "Estamos em terra firme.", "Precisamos de água por perto.", "Será que mora alguém aqui?"];
        }

        if (colony.Mission == MissionStage.Camping && person.Order is null)
        {
            return colony.IsFireBuilt ? ["Pelo menos temos fogo.", "Nunca vi tantas estrelas.", "Amanhã a gente vê o resto."]
                : ["Vai escurecer sem fogo?", "Falta tanta coisa ainda."];
        }

        // De vez em quando, quem tem ofício fala dele no meio do serviço.
        if (person.Trade is { } trade && person.StepTarget is null && person.Choice?.Goal == trade.Goal && (person.Id + colony.Time.Hour) % 3 == 0)
        {
            return colony.TradeLevelOf(person) == TradeLevel.Master
                ? ["Faço isso de olhos fechados.", "Um dia ensino alguém."]
                : ["É disso que eu vivo agora.", "Cada dia sai melhor."];
        }

        if ((person.StepTarget is null || person.Wound is not null) && Danger(colony, person) is { } danger)
        {
            return danger;
        }

        if (colony.Watcher == person)
        {
            return person.Resents is not null ? ["Outra noite. De novo eu.", "Todos dormem. Menos eu."] : ["Quem está aí?", "Só o vento. Só o vento.", "Durmam. Eu fico.", "Falta muito para clarear?"];
        }

        if (person is { Resents: ChoreKind.Stone, StepTarget: null, Choice.Goal: Goal.Stone })
        {
            return ["Essa pedra pesa mais a cada dia.", "E os outros, não têm braço?"];
        }

        // Quem aprende e quem ensina falam do serviço quando estão nele.
        if (person.StepTarget is null && colony.IsLearningKnown && (person.Id + colony.Time.Hour) % 2 == 0)
        {
            if (colony.IsNoviceNow(person))
            {
                return Learning(colony, person);
            }

            if (colony.People.FirstOrDefault(p => p != person && colony.TeacherOf(p) == person) is { } learner)
            {
                return [$"Olha como eu faço, {learner.Name}.", $"Sem pressa, {learner.Name}.", $"Isso, {learner.Name}. Agora de novo.", "Eu também errava no começo."];
            }
        }

        // No cepo da oficina, o assunto é o serviço.
        if (colony.IsPreparing(person))
        {
            return colony.JobOf(person) is { } job && job.Employees.Any(e => e.PersonId == person.Id)
                ? ["Mais essa e hoje rendeu.", "Bem feito vende primeiro.", "No fim do dia a gente acerta."]
                : ["Capricha que o nome é nosso.", "Bem feito vende primeiro."];
        }

        // Diante do balcão, conversa de quem compra e de quem vende.
        if (person.StepTarget is null && person.Cargo?.Use == CargoUse.ForSale && person.StoringMinutes > 0)
        {
            return ["Fresquinho, de hoje.", "Faço por um preço justo.", "Quem leva?"];
        }

        // Do trabalho, só fala quem já chegou nele.
        return (person.StepTarget is null ? person.Order?.Kind : null) switch
        {
            OrderKind.Write => ["Só o que aconteceu, nada mais.", "Essa vai na frente.", "Quem viu isso de perto?"],
            OrderKind.Bank => person.Order!.Errand switch
            {
                BankErrand.Deposit => ["Conta de novo, por favor.", "Aqui fica mais seguro.", "Anota aí no livro."],
                BankErrand.Withdraw => ["Vim buscar o que é meu.", "Só um pouco, o resto fica."],
                _ => ["Eu pago um pouco por dia.", "É para começar um negócio meu.", "Faz a conta e me diz."],
            },
            OrderKind.Shop => ["Quanto está hoje?", "Subiu de novo?", "Esse aqui eu levo."],
            OrderKind.Build => ["Segura firme essa ponta.", "Mais um pouco e fica de pé.", "Essa aqui vai durar."],
            OrderKind.LightFire => ["Só mais um sopro.", "Pega, vai.", "Pedra em volta, lenha no meio."],
            OrderKind.Craft => ["Falta afiar.", "Boa madeira, essa."],
            OrderKind.Hunt => colony.HuntStageOf(person) switch
            {
                HuntStage.Dressing => ["Nada se perde.", "A pele sai inteira, se for com calma.", "Isso dá para uns dias."],
                HuntStage.Missed => ["Escapou!", "Por um triz."],
                _ => ["Silêncio.", "Passou por aqui faz pouco."],
            },
            OrderKind.Track => ["Passaram aqui de noite.", "São dois. Sempre dois.", "Olha o tamanho dessa pata."],
            OrderKind.Repair => ["Se não cuidar, desaba.", "Troco essa tábua e pronto.", "Essa madeira já deu o que tinha."],
            OrderKind.Clean => person.Resents is not null ? ["Sempre eu, a vassoura.", "Amanhã está tudo sujo de novo."] : ["Quem deixa isso no chão?", "Agora dá para pisar.", "Folha, osso, trapo. Tudo meu."],
            OrderKind.Farm => ["Um palmo entre um e outro.", "Terra boa, essa. Escura.", "Meu avô fazia assim.", "Se chover amanhã, melhor."],
            OrderKind.Tend => colony.Buildings.FirstOrDefault(b => b.Id == person.Order!.TargetId)?.Kind == BuildingKind.PigPen
                ? ["Calma, tem para todos.", "Esses porcos comem mais do que eu."]
                : ["Venham, venham.", "Quietas, já vai."],
            OrderKind.Pastime => person.Order!.Pastime switch
            {
                PastimeKind.Home => ["Agora sim, parece uma casa.", "Falta só um capricho."],
                PastimeKind.Teach when colony.CompanionOf(person) is { } pupil && !colony.CanWork(pupil) => ["Foi aqui que eu aprendi.", "Fica perto de mim.", "Um dia você mostra a alguém."],
                PastimeKind.Learn when person.Order.Place is not null && !colony.CanWork(person) => ["Tudo isso é nosso?", "Olha o tamanho!", "A gente volta amanhã?"],
                PastimeKind.Teach when person.Order.Place is not null => ["Repara no silêncio daqui.", "Volta comigo amanhã.", "Isso não se aprende de longe."],
                PastimeKind.Learn when person.Order.Place is not null => ["Nunca tinha reparado.", "E no inverno, como fica?"],
                PastimeKind.Teach => ["Olha como eu faço.", "Sem pressa. De novo."],
                PastimeKind.Learn => ["Assim?", "Quase peguei o jeito."],
                PastimeKind.Animals => ["Vem cá, isso.", "Você me conhece, não é?"],
                PastimeKind.Pave => ["Essa encaixa aqui.", "Chega de lama no pé."],
                PastimeKind.Read => ["Escuta só essa.", "Olha o que saiu aqui.", "Disso eu não sabia."],
                PastimeKind.Plant => ["Essa é para quem vier depois.", "Cresce, pequena."],
                _ => ["Será que alguém procura por nós?", "O mar está calmo hoje."],
            },
            OrderKind.Capture => ["Devagar, sem assustar.", "Vem cá, bicho."],
            OrderKind.Slaughter => ["Nunca me acostumo com isso.", "Nada vai ser desperdiçado."],
            OrderKind.Gather when colony.Nodes.FirstOrDefault(n => n.Id == person.Order!.TargetId) is { } node => node.Kind switch
            {
                NodeKind.Tree => ["Essa dá boa lenha.", "Cuidado, vai cair!"],
                NodeKind.BerryBush => ["Estas estão maduras.", "Deixei umas para depois."],
                NodeKind.FishSpot when node.IsThin => ["Quase não há mais peixe aqui.", "Antes mordiam mais depressa."],
                NodeKind.FishSpot => ["Vamos, morde.", "O mar está bom hoje."],
                NodeKind.Boulder => ["Pedra teimosa.", "Mais uma lasca."],
                NodeKind.Wreck => ["Essa tábua ainda serve.", "Aguentou até onde deu.", "Cuidado com os pregos."],
                _ => ["Água limpa, ainda bem."],
            },
            _ => colony.Season switch
            {
                Season.Autumn => ["O inverno está chegando.", "Os dias estão mais curtos."],
                Season.Winter => ["Falta muito para a primavera?"],
                _ => ["Hoje o dia está bonito.", "Já parece um lugar para morar."],
            },
        };
    }

    /// <summary>O ferimento e o susto recente mandam na conversa; nulo para quem não passou por isso.</summary>
    private static IEnumerable<Line>? Danger(Colony colony, Person person)
    {
        if (person.Wound is { } wound)
        {
            return colony.CarerOf(person) is { } carer && (person.Id + colony.Time.Hour) % 2 == 0 ? [$"Não precisa se preocupar, {carer.Name}.", $"Fica mais um pouco, {carer.Name}."]
                : wound.IsGrave ? ["Só dói quando eu respiro.", "Eu ouvi o estalo. Não deu tempo.", "Quero voltar logo. Não assim."] : ["Está latejando.", "Foi descuido meu.", "Devagar, que o braço reclama."];
        }

        if (colony.People.FirstOrDefault(p => p != person && colony.CarerOf(p) == person) is { } hurt && (person.Id + colony.Time.Hour) % 3 == 0)
        {
            return [$"Fica aí, {hurt.Name}. Eu busco.", $"Deixa eu ver isso, {hurt.Name}.", "Trocar o pano, todo dia."];
        }

        if (!colony.IsWary(person) || (person.Id + colony.Time.Hour) % 2 != 0)
        {
            return null;
        }

        return colony.IsStubborn(person) ? ["Aquilo não foi nada.", "Se eu parar por medo, ninguém trabalha."] : ["Foi por um palmo.", "Ainda ouço aquilo caindo.", "Hoje eu olho duas vezes."];
    }

    /// <summary>O que diz quem ainda não sabe direito o que está fazendo.</summary>
    private static IEnumerable<Line> Learning(Colony colony, Person person) =>
        person.SpoiledAt is { } spoiled && colony.Time.TotalMinutes - spoiled < GameTime.MinutesPerDay / 12
            ? ["Cortei errado. Essa se perdeu.", "Medi duas vezes e errei nas duas.", "Vou ter que começar de novo."]
            : colony.TeacherOf(person) is { } teacher ? [$"Assim, {teacher.Name}?", "Você faz parecer fácil.", "Deixa eu tentar agora."]
            : colony.KnowledgeOf(person, colony.CraftNowOf(person)!.Value) < 50 ? ["Como é que se segura isto?", "Ninguém me ensinou essa parte.", "Devagar eu acerto."]
            : ["Já estou pegando o jeito.", "Ontem saiu pior."];

    /// <summary>O que se diz conforme o que mais pesou ao acordar.</summary>
    private static IEnumerable<Line> Morning(Person person, DispositionLevel level)
    {
        var isLow = level == DispositionLevel.Low;
        return person.Disposition!.Factors.First(f => f.Amount < 0 == isLow).Cause switch
        {
            DispositionCause.SleptLittle => ["Mal preguei o olho.", "Hoje eu durmo cedo.", "Fui deitar tarde demais."],
            DispositionCause.DarkHome => ["A casa ficou gelada a noite toda.", "Sem fogo ninguém dorme.", "Hoje tem que ter lenha."],
            DispositionCause.WokeHungry => ["Trabalhar de barriga vazia não rende.", "Acordei pensando em comida."],
            DispositionCause.WokeThirsty => ["Acordei com a boca seca.", "Primeiro um gole de água."],
            DispositionCause.WokeCold => ["Ainda não esquentei.", "Tremi a noite inteira."],
            DispositionCause.Sore => ["Minhas costas.", "Ontem eu exagerei.", "Tem músculo doendo que eu nem conhecia."],
            DispositionCause.Unwell => ["Ainda não estou bem.", "O corpo não ajuda hoje."],
            DispositionCause.OldAge => ["Esses joelhos já andaram muito.", "Devagar eu também chego.", "Antes eu fazia isso correndo."],
            DispositionCause.NearBirth => ["Mexeu de novo.", "Já não acho posição para dormir."],
            DispositionCause.BadMood => ["Hoje não estou para conversa.", "A cabeça está longe."],
            DispositionCause.SleptWell => ["Dormi feito pedra.", "Que noite boa.", "Descansei de verdade."],
            DispositionCause.GoodMeal => ["Quem come bem trabalha bem.", "Ainda sinto o gosto de ontem."],
            DispositionCause.GoodMood => [new("Hoje vai render!", Tone.Laugh), "Bom dia para trabalhar."],
            DispositionCause.GoodDay => [new("Acordei com vontade!", Tone.Laugh), "Não sei por quê, mas hoje é um bom dia.", "Deixa que eu levo essa."],
            _ => ["Hoje eu não devia ter levantado.", "Tudo está pesando mais.", "Amanhã passa."],
        };
    }

    /// <summary>Quem ficou magoado diz por quê.</summary>
    private static IEnumerable<Line> Blame(Colony colony, Person person, Person rival)
    {
        if (colony.BondBetween(person, rival)?.Grievance is not { } fact || fact.ById != rival.Id)
        {
            yield break;
        }

        yield return new(fact.Kind switch
        {
            GrievanceKind.BrokenTool => $"Tudo o que você pega quebra, {rival.Name}!",
            GrievanceKind.KeptTool => "E eu trabalhando à mão!",
            GrievanceKind.RestedInNeed => $"Descansou bem, {rival.Name}?",
            GrievanceKind.AteWhileHungry => "Você comeu e eu não!",
            GrievanceKind.Theft => $"Eu sei o que você tirou do armazém, {rival.Name}.",
            GrievanceKind.Unpaid => $"Cadê o meu pagamento, {rival.Name}?",
            _ => "E o que você deve ao banco?",
        }, Tone.Argue);
    }

    private static Person? RivalBeside(Colony colony, Person person) => colony.BondsOf(person)
        .Where(b => b.Kind == BondKind.Rivals)
        .Select(b => colony.FindPerson(b.Other(person.Id)))
        .FirstOrDefault(p => p is { IsAlive: true } && p.Position.DistanceTo(person.Position) <= 2);

    /// <summary>Na roda, a conversa depende de quem está junto.</summary>
    private static IEnumerable<Line> Company(Colony colony, Person person)
    {
        foreach (var bond in colony.BondsOf(person))
        {
            if (colony.FindPerson(bond.Other(person.Id)) is not { IsAlive: true } other || !colony.IsAtLeisure(other))
            {
                continue;
            }

            switch (bond.Kind)
            {
                case BondKind.Friends:
                    yield return $"Lembra da travessia, {other.Name}?";
                    yield return $"Senta aqui, {other.Name}.";
                    yield return new($"Ha ha! Só você mesmo, {other.Name}.", Tone.Laugh);
                    yield return new("Ha ha ha! Conta de novo.", Tone.Laugh);
                    break;
                case BondKind.Couple:
                    yield return $"Que bom ter você aqui, {other.Name}.";
                    break;
                case BondKind.Rivals:
                    yield return new($"Lá vem {other.Name} de novo.", Tone.Argue);
                    break;
            }
        }

        if (colony.IsFeasting)
        {
            yield return "Passa mais um pedaço.";
            yield return new("Ha ha! Faz tempo que eu não ria assim.", Tone.Laugh);
            yield return "Devia ser assim toda semana.";
        }

        if (colony.Distrusts(person))
        {
            yield return "Promessa não enche barriga.";
        }

        if (colony.IsUpLate(person))
        {
            yield return "Só mais um pouco e eu vou.";
            yield return "Nunca vi tantas estrelas.";
        }
        else if (colony.IsEvening)
        {
            yield return "O resto fica para amanhã.";
            yield return "Senta, descansa essas costas.";
            yield return "Tem lugar aqui do meu lado.";
        }

        yield return "Era disso que eu precisava.";
        yield return colony.IsFireLit ? "Nada como um bom fogo." : "Alguém acende esse fogo?";
    }
}
