using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Um assunto do caderno.</summary>
public sealed record Lesson(string Group, string Title, string Text);

/// <summary>
/// O caderno: o que o jogo já explicou, para reler quando quiser. Um assunto só entra depois de aparecer na partida,
/// e o texto é o mesmo do aviso que o apresentou. Ver docs/TUTORIAL_AND_KNOWLEDGE.md, seção 3.4.
/// </summary>
public static partial class Texts
{
    public static IReadOnlyList<Lesson> Lessons(Colony colony)
    {
        const string Survival = "Sobrevivência";
        const string Making = "Obras e ferramentas";
        const string Society = "Sociedade";
        const string Trade = "Trocas e notícias";
        var rules = colony.Rules;
        var lessons = new List<Lesson>();
        Add(true, Survival, "Andar e trabalhar",
            "Clique no chão para o fundador andar até lá. Clique em uma árvore, no lago, em um arbusto ou em uma obra para ele trabalhar ali.\n\n" +
            "Antes de clicar, passe o mouse: uma linha no canto de baixo, à esquerda, diz o que é cada coisa.\n\n" +
            "Para construir, abra Construir, embaixo, escolha a obra e clique em um lugar do chão. Verde pode, vermelho não pode. Esc desiste.");
        Add(true, Survival, "Câmera e zoom", CameraLesson);
        Add(true, Survival, "Onde fica cada informação", ScreenLesson);
        Add(true, Survival, "O tempo e a pausa",
            $"{KeyBindings.NameOf("time_pause")} para o tempo quando você quiser, sem custo. Em pausa dá para olhar tudo e dar ordens.\n\n" +
            $"{KeyBindings.NameOf("time_normal")}, {KeyBindings.NameOf("time_fast")} e {KeyBindings.NameOf("time_fastest")} mudam a velocidade. O jogo salva sozinho a cada amanhecer e ao sair.");
        Add(true, Survival, "Os meses e as estações", CalendarHint(rules) +
            $"\n\nAgora é {Month(rules, colony.Time.Day)}. Setembro, outubro e novembro são a primavera; dezembro, janeiro e fevereiro, o verão; " +
            "março, abril e maio, o outono; junho, julho e agosto, o inverno.");
        Add(colony.IsNeedKnown(NeedKind.Water), Survival, "Água",
            "Todos bebem do estoque. Clique no lago para o fundador coletar, ou deixe alguém com essa tarefa. Com um armazém pronto, a chuva também enche os barris." +
            (colony.IsCraftingKnown ? " Com um balde, a água rende o dobro." : ""));
        Add(colony.IsNeedKnown(NeedKind.Food), Survival, "Comida",
            "Os arbustos dão frutas, que voltam a crescer, mas quase nada no inverno. " +
            (colony.IsHuntingKnown ? "A caça dá carne, e a pesca ajuda quando faltam frutas.\n\n" : "\n\n") +
            $"No inverno a fome aperta, e guardar comida no outono é o que faz diferença. Ele começa no dia {(rules.DaysPerSeason * 3) + 1} de cada ano.");
        Add(true, Survival, "Cansaço e sono",
            "O trabalho cansa. Quem fica sem fôlego para um pouco, e à noite todos dormem. Dormir em uma barraca descansa; ao relento, quase nada.\n\n" +
            "Para o fundador dormir, clique onde ele mora. Enquanto ele dorme, a noite passa na velocidade mais rápida. Se algo importante acontece, o tempo volta ao normal, e de manhã também. A velocidade que você escolher vale mais.");
        Add(colony.IsNeedActive(NeedKind.Shelter), Survival, "Frio, chuva e neve",
            "Chuva e noite esfriam quem está fora de um abrigo. Uma barraca aquece, e uma fogueira acesa aquece mais.\n\n" +
            "No inverno a barraca sozinha não basta: é preciso lenha para a noite inteira ou roupa de pele.");
        Add(colony.ColdNight is not null || colony.Events.Any(e => e.Kind == EventKind.ColdNightNear), Survival, "A noite mais fria",
            $"Cada inverno tem uma noite pior que as outras, no {rules.ColdNight.DayOfWinter}º dia da estação. O vento avisa na véspera.\n\n" +
            "Quem tem roupa de pele dorme bem. Quem não tem perde o calor do corpo, a saúde cai e a pessoa amanhece cansada. " +
            $"Lenha sobrando deixa fazer um fogo alto, que gasta {rules.ColdNight.HighFireWood} a mais e aquece todas as barracas.");
        Add(colony.IsFireBuilt, Survival, "Fogueira",
            "Dá luz e calor durante a noite e queima madeira do estoque; no inverno, o dobro." +
            (colony.AreWolvesKnown ? " Os lobos não chegam perto dela." : "") + " Clique nela para ver quanta lenha uma noite inteira gasta.");
        Add(colony.AreHearthsKnown, Survival, "O fogo de cada casa",
            "Quando a vila já não cabe em volta da fogueira, cada casa acende o próprio fogo à noite, com madeira do estoque. A fogueira tem a parte dela garantida.\n\n" +
            $"No inverno, uma barraca gasta {rules.Consumption.Hearths.WoodPerNight[Season.Winter]} por noite, e uma casa de madeira e pedra, {(rules.Consumption.Hearths.WoodPerNight[Season.Winter] * rules.Consumption.Hearths.WoodPercent[HomeStage.House] + 99) / 100}: parede boa segura o calor. No verão, nenhuma.\n\n" +
            "Se faltar, acendem primeiro as casas de quem menos aguenta o frio. Quem dorme sem fogo descansa mal, sente mais frio e acorda aborrecido. A lenha ao lado da porta e a fumaça mostram quem tem fogo.");
        Add(colony.AreClothesWearing, Making, "Roupa que se gasta",
            "O trabalho, a chuva e a neve gastam a roupa de pele. Puída, ela incomoda quem veste; se ninguém remendar, um dia se desfaz.\n\n" +
            $"O remendo é feito na bancada, com {Hides(rules.Consumption.Clothes.MendHides)}, e entra em Obras. As peles vêm da caça, em Peles.");
        Add(colony.AreWolvesKnown, Survival, "Lobos",
            "Vêm de longe, à noite, e evitam a luz. Quem está em uma barraca ou junto da fogueira acesa fica a salvo; quem passa a noite ao relento, longe da luz, não. Sem fogo, eles também levam comida.\n\n" +
            "Uma lança ajuda, mas não é garantia: às vezes o lobo passa e morde, só que menos. Gente por perto e conhecer a trilha deles aumentam a chance; a fome do inverno diminui.\n\n" +
            "As pegadas mostram o caminho até a toca. Clique nelas de dia para segui-las: quem conhece bem a trilha avisa na véspera que eles vêm." + (colony.IsAvailable(BuildingKind.Torch) ? " Uma tocha protege o que fica longe da fogueira e gasta uma madeira por noite." : ""));
        Add(true, Survival, "O que se ouve",
            "Dois sinos que sobem trazem uma novidade, e quatro, uma conquista. Duas batidas que descem são um problema a resolver, escrito com \"!\". " +
            "O tambor é perigo agora, escrito com \"!!\".\n\n" +
            "O som vem do lado em que a coisa está. Uivo e ataque ganham uma placa com uma seta para o lugar" +
            (colony.IsLivestockKnown ? ", e galinhas e porcos se agitam quando sentem um lobo" : "") + ".\n\n" +
            "Mata cheia tem mais pássaros do que mata gasta. Nada importante existe só no som: tudo também aparece na tela.");
        Add(colony.IsAvailable(BuildingKind.Tent), Making, "Construir",
            "Escolha a obra em Construir, embaixo, e clique em um lugar livre. O material vai nas mãos, da pilha até a obra, e quem constrói faz o resto. " +
            "Para desistir antes de marcar o lugar, use o botão Largar, Esc ou o botão direito.\n\n" +
            $"Demolir devolve {rules.DemolitionRefundPercent}% do material.");
        Add(colony.IsSettlement && colony.IsMoodKnown, Making, "Cabanas e casas", HomesLesson(rules.Homes));
        Add(colony.IsAvailable(BuildingKind.Storehouse), Making, "Armazém",
            "O que é de todos fica no estoque, e o estoque tem limite. O que passa dele não cabe. Cada armazém central aumenta o limite.");
        Add(colony.Wreck is not null, Making, "Casco do barco",
            "O casco que ficou na praia pode virar madeira, uma vez só. Clique nele e escolha Desmontar o casco. As tábuas saem mais depressa do que a madeira de uma árvore, " +
            $"com até {rules.Vow.WreckHands} pessoas por vez, e dá para parar no meio.\n\nSem essa ordem, ninguém mexe nele.");
        Add(colony.IsCraftingKnown, Making, "Ferramentas",
            "Com a ferramenta certa o trabalho rende mais e cansa menos. Elas se gastam e quebram: a página Ferramentas, em Trabalho, mostra quanto falta, com quem cada uma está e faz outra.\n\n" +
            "As livres ficam penduradas no suporte, junto da fogueira e depois atrás da bancada. Quem vai trabalhar passa ali, pega a sua e a devolve no fim.\n\n" +
            "Sem ferramenta livre, trabalha-se à mão, mais devagar. Vara, rede e outras peças pedem a bancada.");
        Add(colony.HasWorkbench, Making, "Conserto de ferramentas",
            $"Na bancada, a ferramenta com menos de {rules.Mending.BelowPercent}% de uso volta a ficar como nova, por cerca de {rules.Mending.CostPercent}% do material de uma nova. " +
            "Os moradores consertam sozinhos quando há material. Para o fundador consertar, clique na bancada.\n\nA que quebra não tem conserto.");
        Add(colony.IsHuntingKnown, Making, "Caça e roupas",
            "Coelhos e javalis dão carne e peles, e com peles se faz roupa quente. A faca só serve para coelhos; a lança, para todos.\n\n" +
            "Quem caça chega abaixado, espera e dá um golpe só. Se erra, o bicho foge e é preciso ir atrás de novo; o javali ainda machuca. " +
            "Passe o mouse em um bicho para ver quantos golpes costumam acertar.\n\n" +
            "Com o bicho no chão, a faca separa a carne e a pele; sem faca, uma lasca de pedra serve. A pele vai crua para o estoque, e é raspada e costurada na hora de virar roupa.\n\n" +
            "Os bichos precisam se reproduzir. Quem caça demais fica sem eles, e o jogo avisa quando restam poucos.");
        Add(colony.Nodes.Any(n => n is { Kind: NodeKind.Tree, Stage: not TreeStage.Adult }), Making, "A mata que cresce",
            "A árvore cortada até o fim deixa um toco e não volta ali. Se houver árvore adulta por perto, uma muda nasce ao lado, vira jovem e, em cerca de um ano, adulta. " +
            "Só a adulta dá madeira cheia, e por isso os moradores poupam as jovens.\n\n" +
            "Onde não sobrou árvore adulta, só volta a crescer o que alguém plantar, e a muda plantada cresce mais depressa. Clique em uma árvore, em uma muda ou em um toco para ver como está a mata.\n\n" +
            "A maior mata da ilha é antiga e tem árvores mais grossas. O que a vila faz com uma mata pode dar nome a ela.");
        Add(colony.Places.Any(p => colony.PeopleWho(PlaceGrade.Never, p).Count < colony.People.Count(h => h.IsAlive)), Survival, "Lugares da ilha", PlacesLesson(colony));
        Add(colony.IsUpkeepKnown, Making, "Conservação",
            "O tempo e a chuva gastam telhados e cercas. Os moradores consertam com madeira do estoque. Uma moradia muito gasta deixa a chuva entrar.\n\n" +
            "Cabana e casa se gastam mais devagar do que a barraca, mas o conserto demora mais e pede mais material; o da casa também usa pedra.");
        Add(colony.IsLivestockKnown, Making, "Criação", LivestockLesson(rules.Livestock[AnimalKind.Hen]));
        Add(colony.IsFieldKnown, Survival, "A lavoura", FieldLesson(rules));
        Add(colony.Chronicle.Any(e => e.Kind == ChronicleKind.FirstHarvest), Society, "Uma vila maior", VillageLesson(colony));
        Add(colony.IsSettlement, Society, "Prioridades", SettlementLesson);
        Add(colony.IsMoodKnown, Society, "Humor e amizades",
            "O rosto pequeno no retrato mostra como cada um está. Clique no retrato para ver as causas. Quem está bem rende mais; quem está no limite larga o trabalho. O seu humor e o das crianças também aparecem, no rosto e no corpo, sem mudar o que cada um faz.\n\n" +
            "Tempo livre, companhia e uma roda de conversa aliviam. Da convivência nascem amizades e casais.\n\n" +
            "Uma rivalidade nasce de um fato: alguém ficou com o único machado, tirou comida escondido, não pagou. " +
            "A ficha de cada pessoa mostra a mágoa antes de ela virar briga, e a Crônica guarda o dia.");
        Add(colony.People.Any(colony.HasDisposition), Society, "A disposição de cada dia", DispositionLesson);
        Add(colony.IsLearningKnown, Society, "Aprender um serviço", LearningLesson(colony));
        Add(colony.IsRiskKnown, Society, "Risco no trabalho", RiskLesson(colony));
        Add(colony.AreChoresKnown, Society, "O serviço que ninguém quer", ChoresLesson(colony));
        Add(colony.IsMoodKnown, Society, "O clima de cada casa",
            "Em Moradores, escolha Casas para ver uma linha por casa: como ela está, por quê e desde quando. As que precisam de você vêm primeiro. Clique em um rosto para abrir a ficha da pessoa.\n\n" +
            "Vale o clima de quem está pior, e não a média: fome, frio e luto não ficam escondidos atrás de uma vila contente. A seta abre a casa e mostra o que cada um faz.\n\n" +
            "Quando a vila cresce, a lista passa a abrir por casas. Em Pessoas, cada um aparece com o seu retrato, e os botões do alto mostram só quem precisa de você, quem trabalha, quem está de folga ou os mais novos.");
        Add(colony.Visitors.Count + colony.Departed.Count > 0 || colony.Chronicle.Any(e => e.Kind == ChronicleKind.Joined), Society, "Visitantes", VisitLesson(colony));
        Add(colony.Greeting is not null || colony.Events.Any(e => e.Kind == EventKind.GuestsGreeted), Society, "Quem recebe o barco", NewcomersLesson);
        Add(colony.Street is not null, Society, "A rua da vila", StreetLesson(colony));
        Add(colony.IsTrustKnown, Society, "Confiança", TrustLesson(colony));
        Add(colony.Vow is not null, Society, "A promessa da vila",
            "A vila gravou em uma tábua o que promete a quem vem depois. Clique na tábua para ler as palavras e ver se elas ainda valem.\n\n" +
            "A promessa não tem prazo. Quebrá-la custa confiança, mais de quem foi tocado por ela, e o jogo avisa antes de uma escolha que a quebra.\n\n" +
            "Quem herda a vila responde por ela: mantém, adapta para o que dá para cumprir, ou a abandona. A resposta vem em uma noite calma, depois de assumir.");
        Add(colony.IsFamilyKnown && (colony.Terms.Count > 1 || colony.Vow is not null || colony.Tale is not null), Society, LegacyTitle,
            "O que cada pessoa viveu muda o que ela pensa: quem perdeu alguém para a fome, quem chegou pelo mar, quem cresceu com uma história. " +
            "No painel de quem pode suceder você, há o que essa pessoa faria com a promessa, e por quê. Isso nunca impede uma ordem sua. " +
            "Agir como a pessoa pensa pesa menos; agir contra convence menos.\n\n" +
            "O herdeiro anunciado também passa a propor as obras que a vida dele ensinou a pedir.\n\n" +
            $"Na Crônica, a página {LegacyTitle} junta a promessa, o que foi contado às crianças e os fatos pelos quais a vila é lembrada.");
        Add(colony.Discoveries.Any(d => d.FoundAt is not null), Society, "O que a ilha guarda",
            "O barco e a ilha têm uma história que ninguém contou a vocês. Ela aparece em objetos e em conversas, conforme o que acontece aqui.\n\n" +
            "Clique em um objeto para ler de novo. O que ninguém viu de perto ainda também pode ser clicado, para você ir ver. Tudo fica na Crônica, e nada disso tem prazo.");
        Add(colony.IsFamilyKnown, Society, "Família e sucessão", FamilyIntro(colony));
        Add(colony.IsFamilyKnown, Society, "Filhos e adoção", ChildrenLesson(colony));
        Add(colony.Chronicle.Any(e => e.Kind == ChronicleKind.TradeStarted), Society, "Ofícios", TradesLesson);
        Add(colony.IsLedgerKnown, Trade, "Contas do estoque", LedgerLesson);
        Add(colony.AreCoinsKnown, Trade, "Banca e moedas", MarketLesson);
        Add(colony.AreBusinessesKnown, Trade, "Negócios", BusinessLesson(colony));
        Add(colony.Editions.Count > 0, Trade, "Jornal", NewspaperLesson);
        Add(colony.Chronicle.Any(e => e.Kind == ChronicleKind.BankOpened), Trade, "Banco", BankLesson(colony));
        return lessons;

        void Add(bool isKnown, string group, string title, string text)
        {
            if (isKnown)
            {
                lessons.Add(new Lesson(group, title, text));
            }
        }
    }
}
