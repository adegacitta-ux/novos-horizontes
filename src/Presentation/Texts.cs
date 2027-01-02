using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>Textos em português para os conceitos do domínio.</summary>
public static partial class Texts
{
    public const string Intro =
        "UM LUGAR PARA CHAMAR DE ABRIGO\n\n" +
        "Vocês são quatro, com o pouco que deu para salvar do naufrágio do Constância. " +
        "A história de como chegaram aqui fica na Crônica, que abre depois da primeira noite.\n\n" +
        "Antes de escurecer, o grupo precisa de um lugar para ficar, de uma barraca e de uma fogueira.\n\n" +
        "Siga o cartão do objetivo, à direita, e a seta amarela no mapa: eles mostram o que fazer. Dicas curtas, embaixo, ensinam os controles um por vez.";

    public static string IntroFor(Colony colony)
    {
        var survivors = colony.People.Count(p => p.IsAlive);
        var count = survivors == 1 ? "um sobrevivente" : $"{survivors} sobreviventes";
        return Intro.Replace("Vocês são quatro", $"Na praia restam {count}");
    }

    public const string SkipScene = "Pular";
    public const string SkipArrival = "Pular";

    /// <summary>O resumo dos controles, na explicação do botão Menu, com as teclas que o jogador escolheu.</summary>
    public static string Help =>
        $"Clique: andar, agir   |   {KeyBindings.NameOfMoves()}: câmera   |   Roda: zoom   |   {KeyBindings.NameOf("time_pause")}: pausar   |   " +
        $"{KeyBindings.NameOf("time_normal")}, {KeyBindings.NameOf("time_fast")}, {KeyBindings.NameOf("time_fastest")}: tempo   |   Esc: menu";

    /// <summary>O que o mouse faz; as teclas têm uma lista própria na mesma página.</summary>
    public const string MouseControls =
        "Clique esquerdo: andar com o fundador, coletar, construir, ver uma pessoa ou construção\n" +
        "Botão direito: arrastar a câmera ou, sem arrastar, largar a construção escolhida\n" +
        "Roda: aproximar e afastar. Botão do meio: girar em 3D. Borda da tela: andar com a câmera\n" +
        "Esc: fechar o painel, tirar o destaque ou abrir o menu\n" +
        "Enter: usar os painéis sem mouse, com as setas ou Tab para andar e Enter para escolher";

    public static string Name(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => "Mar",
        TerrainType.Sand => "Areia",
        TerrainType.Grass => "Grama",
        TerrainType.Forest => "Floresta",
        TerrainType.Rock => "Rocha",
        TerrainType.Ford => "Vau: água rasa, dá para atravessar",
        _ => terrain.ToString(),
    };

    public static string Name(ResourceKind resource) => resource switch
    {
        ResourceKind.Water => "Água",
        ResourceKind.Food => "Comida",
        ResourceKind.Wood => "Madeira",
        ResourceKind.Stone => "Pedra",
        ResourceKind.Hide => "Pele",
        _ => resource.ToString(),
    };

    public static string Name(NeedKind need) => need switch
    {
        NeedKind.Water => "Sede",
        NeedKind.Food => "Fome",
        NeedKind.Shelter => "Frio",
        _ => need.ToString(),
    };

    public static string Name(NodeKind node) => node switch
    {
        NodeKind.FreshWater => "Água doce",
        NodeKind.BerryBush => "Arbusto de frutas",
        NodeKind.Tree => "Árvore",
        NodeKind.Boulder => "Pedras",
        NodeKind.FishSpot => "Cardume",
        NodeKind.Wreck => $"Casco do {BoatName}",
        _ => node.ToString(),
    };

    public static string Name(BuildingKind building) => building switch
    {
        BuildingKind.Tent => "Barraca",
        BuildingKind.Storehouse => "Armazém",
        BuildingKind.Workbench => "Bancada",
        BuildingKind.Benches => "Roda de conversa",
        BuildingKind.HenHouse => "Galinheiro",
        BuildingKind.PigPen => "Chiqueiro",
        BuildingKind.Torch => "Tocha",
        BuildingKind.Market => "Banca de trocas",
        BuildingKind.Workshop => "Oficina",
        BuildingKind.Board => "Mural",
        BuildingKind.Bank => "Banco",
        BuildingKind.Field => "Lavoura",
        _ => building.ToString(),
    };

    public static string Name(Assignment assignment) => assignment switch
    {
        Assignment.None => "Livre",
        Assignment.Water => "Água",
        Assignment.Food => "Comida",
        Assignment.Wood => "Madeira",
        Assignment.Build => "Construir",
        Assignment.Stone => "Pedra",
        Assignment.Fish => "Pescar",
        Assignment.Hunt => "Caçar",
        Assignment.Tend => "Animais",
        Assignment.Farm => "Lavoura",
        Assignment.Clean => "Limpeza",
        _ => assignment.ToString(),
    };

    public static string Name(Goal goal) => goal switch
    {
        Goal.Water => "Água",
        Goal.Food => "Comida",
        Goal.Wood => "Madeira",
        Goal.Stone => "Pedra",
        Goal.Hides => "Peles",
        Goal.Works => "Obras",
        Goal.Animals => "Animais",
        Goal.Fields => "Lavoura",
        Goal.Cleaning => "Limpeza",
        _ => goal.ToString(),
    };

    public static string Name(PriorityLevel level) => level switch
    {
        PriorityLevel.Stopped => "Parar",
        PriorityLevel.Low => "Baixa",
        PriorityLevel.Normal => "Normal",
        PriorityLevel.High => "Alta",
        _ => level.ToString(),
    };

    public static string Name(SkillKind skill) => skill switch
    {
        SkillKind.Strength => "Força",
        SkillKind.Handcraft => "Mãos habilidosas",
        SkillKind.Nature => "Olho para a mata",
        _ => skill.ToString(),
    };

    /// <summary>Nome curto da aptidão que se destaca em alguém.</summary>
    public static string Talent(SkillKind skill) => skill switch
    {
        SkillKind.Strength => "força",
        SkillKind.Handcraft => "mãos habilidosas",
        _ => "olho para a mata",
    };

    /// <summary>As aptidões de uma pessoa e o que cada uma faz.</summary>
    public static string Skills(Colony colony, Person person) => string.Join("\n", Enum.GetValues<SkillKind>().Select(s =>
        $"{Name(s)} {colony.SkillPercent(person, s)}%: " + s switch
        {
            SkillKind.Strength => "água, madeira e pedra",
            SkillKind.Handcraft => "obras e ferramentas",
            _ => "frutas, pesca, caça e bichos",
        })) + "\nO comum é 100%. A prática aumenta." + (KnowledgeNote(colony, person) is { Length: > 0 } known ? "\n" + known : "");

    public static string SettlementIntro(Colony colony) =>
        $"O inverno passou, e {colony.People.Count(p => p.IsAlive)} pessoas continuam de pé. O acampamento virou um assentamento.\n\n" +
        SettlementLesson;

    private const string SettlementLesson =
        "Ninguém mais espera uma ordem sua para cada tarefa. Cada um escolhe o que fazer pelo que está faltando, pelo que " +
        "faz melhor e pela distância, e o painel do grupo mostra o motivo.\n\n" +
        "Quando alguém sentir falta de uma obra, vem propor. Com o seu sim, o grupo cuida dela do começo ao fim.\n\n" +
        "Você decide o que importa mais, em Trabalho, na página Prioridades, e continua escolhendo os seus próprios passos.";

    public static string LivestockIntro(LivestockRule hens) =>
        "Alguém ouviu cacarejos na mata. São galinhas soltas: as que fugiram do nosso barco, no dia do naufrágio.\n\n" +
        LivestockLesson(hens);

    private static string LivestockLesson(LivestockRule hens) =>
        "Com um galinheiro, o grupo pega as galinhas vivas e passa a ter ovos, crias e carne sem depender da mata. Em troca, " +
        "elas comem do estoque e precisam de trato todo dia. Se ninguém cuida, elas fogem em " + $"{hens.HungryDays + 1} dias.\n\n" +
        "Faça o cercado perto da fogueira. Os lobos atacam o que fica fora da luz. Se ele ficar longe do fogo, marque uma tocha ao lado: ela acende sozinha à noite, com uma madeira do estoque.";

    public static string VisitIntro(Colony colony)
    {
        var names = string.Join(" e ", colony.Visitors.Select(v => v.Name));
        var isOne = colony.Visitors.Count == 1;
        return $"A notícia de que há gente vivendo aqui se espalhou. {names} {(isOne ? "desembarcou" : "desembarcaram")} para conhecer o lugar.\n\n" +
            VisitLesson(colony);
    }

    private static string VisitLesson(Colony colony) =>
        $"Visitantes ficam {colony.Rules.Visits.StayDays} dias. Comem do estoque, não trabalham e dormem no barco. Reparam na comida guardada, " +
        "no humor dos moradores, na roda de conversa e em quem os trata bem. Quem gostar vai pedir para ficar, e a decisão é sua.\n\n" +
        "O barco também leva quem quer ir embora. Um morador infeliz por muito tempo avisa antes: ainda dá tempo de ajudar.";

    /// <summary>Quem é o visitante e para que lado ele pende.</summary>
    public static string VisitorMind(Colony colony, Person person) =>
        colony.IsWaitingForHome(person) ? "Perdeu a família e viaja com a tripulação. Se um casal daqui tiver casa, comida e vontade, pode ficar."
        : $"{colony.StoryOf(person)}\n" + (person.IsBoarding ? "Vai partir no barco."
            : colony.WouldStay(person) ? "Pelo que viu até agora, gostaria de ficar."
            : "Pelo que viu até agora, seguiria viagem.");

    public static string Describe(VisitFactor factor, Colony colony) => factor.Cause switch
    {
        VisitCause.GoodCompany => $"Boa conversa com {NameOf(colony, factor.PersonId)}",
        VisitCause.BadCompany => $"Estranhou-se com {NameOf(colony, factor.PersonId)}",
        VisitCause.PlentyOfFood => "Comida farta no estoque",
        VisitCause.LittleFood => "Pouca comida guardada",
        VisitCause.HappyPeople => "Gente de bem com a vida",
        VisitCause.UnhappyPeople => "Gente cansada e tensa",
        VisitCause.Circle => "Uma roda onde conversar",
        VisitCause.Homeless => "Há moradores sem barraca",
        VisitCause.RecentDeath => "Uma morte recente",
        VisitCause.CastawaysHelped => "Aqui os náufragos tiveram ajuda",
        VisitCause.CastawaysRefused => "Aqui os náufragos foram mandados embora",
        VisitCause.Crowded => "Já há gente demais aqui",
        VisitCause.LeanWinter => "No último ano a comida mal deu para quem já mora aqui",
        VisitCause.WantsRoots => "Procura onde criar raízes",
        VisitCause.LikesToTravel => "Gosta da vida no mar",
        VisitCause.FewPeople => "Falta gente aqui, e cada mão conta",
        _ => factor.Cause.ToString(),
    };

    /// <summary>O que pesou para o visitante seguir viagem.</summary>
    private static string Regret(VisitCause? cause) => cause switch
    {
        VisitCause.LittleFood => "Achou pouca a comida guardada.",
        VisitCause.UnhappyPeople => "Achou o povo daqui cansado e tenso.",
        VisitCause.BadCompany => "Não se entendeu com um dos moradores.",
        VisitCause.Homeless => "Viu gente sem barraca e não quis arriscar.",
        VisitCause.RecentDeath => "A morte recente pesou.",
        VisitCause.CastawaysRefused => "Soube dos náufragos mandados embora.",
        VisitCause.Crowded => "Achou que já há gente demais aqui.",
        VisitCause.LeanWinter => "Soube que no último ano a comida mal deu para quem já mora aqui.",
        VisitCause.LikesToTravel => "Prefere a vida no mar, mas pode voltar.",
        _ => "Faltou um bom motivo para ficar.",
    };

    public static string Name(MoodLevel mood) => mood switch
    {
        MoodLevel.Content => "De bem com a vida",
        MoodLevel.Calm => "Humor tranquilo",
        MoodLevel.Tense => "Humor tenso",
        _ => "No limite",
    };

    /// <summary>O humor e o efeito dele no trabalho.</summary>
    public static string Describe(MoodLevel mood, bool isMourning, int workPercent) =>
        $"{(isMourning ? "De luto" : Name(mood))}. " + (workPercent == 100 ? "Trabalha no ritmo de sempre."
            : $"Rende {Math.Abs(workPercent - 100)}% {(workPercent > 100 ? "a mais" : "a menos")} no trabalho.");

    /// <summary>Quem lidera e as crianças: o humor se vê, e não muda o que fazem.</summary>
    public static string SilentMood(MoodLevel mood, bool isMourning, bool isLeader) => $"{(isMourning ? "De luto" : Name(mood))}. " + (isLeader
        ? "Quem dá as ordens é você: o humor aparece no corpo e no rosto, sem mudar o trabalho."
        : "Criança sente a casa em que vive: o humor aparece nas brincadeiras e no jeito de andar.");

    public static string Describe(MoodFactor factor, Colony colony) => factor.Cause switch
    {
        MoodCause.Grief => $"Luto por {NameOf(colony, factor.PersonId)}",
        MoodCause.Rival => $"Não se dá com {NameOf(colony, factor.PersonId)}",
        MoodCause.Friend => $"Tem a amizade de {NameOf(colony, factor.PersonId)}",
        MoodCause.Missing => $"Saudade de {NameOf(colony, factor.PersonId)}",
        MoodCause.Partner => $"Vive um amor com {NameOf(colony, factor.PersonId)}",
        _ => Name(factor.Cause),
    };

    private static string Name(MoodCause cause) => cause switch
    {
        MoodCause.Overwork => "Muito trabalho, pouco lazer",
        MoodCause.CozyHome => "Moradia bem cuidada",
        MoodCause.GoodMeal => "Uma refeição comprada na banca",
        MoodCause.OwnTrade => "Tem um ofício que é seu",
        MoodCause.Unpaid => "O pagamento não veio",
        MoodCause.LostBusiness => "O negócio da casa fechou",
        MoodCause.LeaderHoards => "Moedas presas na casa de quem lidera",
        MoodCause.Thirst => "Sede",
        MoodCause.Hunger => "Fome",
        MoodCause.Cold => "Frio",
        MoodCause.Homeless => "Sem barraca pronta",
        MoodCause.Hurt => "Saúde fraca",
        MoodCause.CastawaysRefused => "Os náufragos mandados embora",
        MoodCause.Rationing => "Comida repartida",
        MoodCause.Winter => "Dias escuros de inverno",
        MoodCause.Rested => "Lazer em dia",
        MoodCause.CastawaysHelped => "Orgulho de ter ajudado os náufragos",
        MoodCause.AteWell => "Um inverno de mesa farta",
        MoodCause.LeakyTent => "Goteira em casa",
        MoodCause.ColdHearth => "Noite sem fogo em casa",
        MoodCause.WornClothes => "Roupa puída",
        MoodCause.SameFood => "Sempre a mesma comida",
        MoodCause.VariedFood => "Mesa variada",
        MoodCause.WordKept => "Uma promessa cumprida",
        MoodCause.WordBroken => "Uma promessa quebrada",
        MoodCause.Feast => "A lembrança da festa",
        MoodCause.Punished => "A punição na frente de todos",
        MoodCause.Pushed => "O ritmo apertado do outono",
        MoodCause.RestKept => "As folgas mantidas",
        MoodCause.ForestLost => "A mata sendo derrubada",
        MoodCause.AlwaysBadWork => "Faz sempre o serviço que ninguém quer",
        MoodCause.DirtyVillage => "A vila suja",
        MoodCause.SafeNight => "Dormiu com alguém de vigia",
        MoodCause.NewLeaderLiked => "Gosta de quem assumiu",
        MoodCause.NewLeaderDoubted => "Desconfia de quem assumiu",
        _ => cause.ToString(),
    };

    public static string Describe(BondKind bond, string name) => bond switch
    {
        BondKind.Couple => $"{name}: casal",
        BondKind.Friends => $"{name}: amizade",
        _ => $"{name}: rivalidade",
    };

    /// <summary>O que aliviaria quem está no limite.</summary>
    private static string Relief(MoodCause? cause, bool hasCircle) => cause switch
    {
        MoodCause.Overwork when hasCircle => "muito trabalho e pouco lazer. Baixe algumas prioridades",
        MoodCause.Overwork => "muito trabalho e pouco lazer. Baixe prioridades ou construa a roda de conversa",
        MoodCause.Thirst => "sede. Aumente Água em Prioridades",
        MoodCause.Hunger => "fome. Aumente Comida em Prioridades",
        MoodCause.Cold => "frio. Faltam lenha ou roupas de pele",
        MoodCause.Homeless => "sem barraca pronta. Aumente Obras em Prioridades",
        MoodCause.Hurt => "saúde fraca. Comida, água e calor recuperam",
        MoodCause.Grief => "luto. O tempo e os amigos ajudam",
        MoodCause.Missing => "saudade de quem partiu. O tempo e os amigos ajudam",
        MoodCause.CastawaysRefused => "a decisão sobre os náufragos. Vai passar com os dias",
        MoodCause.LeakyTent => "goteira em casa. Aumente Obras em Prioridades e guarde madeira para o conserto",
        MoodCause.ColdHearth => "a casa passou a noite sem fogo. Aumente Madeira em Prioridades",
        MoodCause.WornClothes => "a roupa de pele está puída. Aumente Peles e Obras em Prioridades",
        MoodCause.SameFood => "sempre a mesma comida. Varie entre frutas, peixe, carne e ovos",
        MoodCause.Rationing => "a comida repartida. Melhora no fim do inverno",
        MoodCause.Punished => "a punição na frente de todos. Uma festa ou uma promessa cumprida ajudam",
        MoodCause.Pushed => "o ritmo apertado do outono. Acaba em poucos dias",
        MoodCause.AlwaysBadWork => "faz sempre o serviço que ninguém quer. Em Trabalho, na página Prioridades, divida em rodízio ou recompense",
        MoodCause.DirtyVillage => "a vila suja. Aumente Limpeza em Prioridades",
        MoodCause.WordBroken => "a promessa quebrada. Cumpra a próxima",
        MoodCause.Unpaid => "o pagamento não veio. O negócio precisa vender mais ou pagar menos por carga",
        MoodCause.LostBusiness => "o negócio fechou. O tempo ajuda, e a oficina vazia pode ser ocupada de novo",
        MoodCause.LeaderHoards => "a sua casa ficou com quase todas as moedas. Divida algumas no painel de moedas",
        MoodCause.NewLeaderDoubted => "desconfia de você no comando. Uma promessa cumprida ou uma festa ajudam",
        _ => "o pior já passou, e o lazer está ajudando",
    };

    /// <summary>Quando o arquivo principal se perdeu e a partida veio da cópia anterior.</summary>
    public static string BackupOpened(Colony colony) =>
        $"O arquivo desta partida estava danificado. Esta é a cópia anterior, do dia {colony.Time.Day}.\n\n" +
        "O que aconteceu depois dela se perdeu. Em Carregar partida pode haver um salvamento mais novo.";

    /// <summary>Décimos de dia, como "1,5 dia".</summary>
    private static string Days(int tenths) => tenths < 10 ? "menos de um dia" : $"{tenths / 10},{tenths % 10} dia";

    public static string Name(ToolKind tool) => tool switch
    {
        ToolKind.Axe => "Machado",
        ToolKind.Hammer => "Martelo",
        ToolKind.Bucket => "Balde",
        ToolKind.Basket => "Cesto",
        ToolKind.FishingRod => "Vara de pesca",
        ToolKind.Net => "Rede de pesca",
        ToolKind.Knife => "Faca",
        ToolKind.Spear => "Lança",
        ToolKind.Coat => "Roupa de pele",
        _ => tool.ToString(),
    };

    public static string Name(AnimalKind animal) => animal switch
    {
        AnimalKind.Rabbit => "Coelho",
        AnimalKind.Boar => "Javali",
        AnimalKind.Wolf => "Lobo",
        AnimalKind.Hen => "Galinha",
        AnimalKind.Pig => "Porco",
        _ => animal.ToString(),
    };

    private static string Plural(AnimalKind? animal) => animal switch
    {
        AnimalKind.Rabbit => "coelhos",
        AnimalKind.Boar => "javalis",
        _ => "lobos",
    };

    /// <summary>Para que serve a ferramenta.</summary>
    public static string Use(ToolKind tool) => tool switch
    {
        ToolKind.Axe => "Corta madeira duas vezes mais rápido, com menos cansaço.",
        ToolKind.Hammer => "Constrói duas vezes mais rápido, com menos cansaço.",
        ToolKind.Bucket => "Busca água duas vezes mais rápido, com menos cansaço.",
        ToolKind.Basket => "Colhe frutas duas vezes mais rápido, com menos cansaço.",
        ToolKind.FishingRod => "Permite pescar na beira do mar.",
        ToolKind.Net => "Pesca duas vezes mais rápido do que a vara, mas cansa mais.",
        ToolKind.Knife => "Serve para caçar coelhos e para separar a carne e a pele.",
        ToolKind.Spear => "Caça coelhos e javalis e ajuda contra os lobos, sem ser garantia.",
        ToolKind.Coat => "Quem a veste perde bem menos calor. Em uma vila grande, o trabalho e a chuva a gastam, e um remendo a refaz.",
        _ => "",
    };

    /// <summary>Custo como "2 madeira, 3 pedra".</summary>
    public static string Cost(int wood, int stone, int hides = 0) =>
        string.Join(", ", new[] { (wood, "madeira"), (stone, "pedra"), (hides, "peles") }.Where(c => c.Item1 > 0).Select(c => $"{c.Item1} {c.Item2}"));

    public static string Name(Season season) => season switch
    {
        Season.Spring => "Primavera",
        Season.Summer => "Verão",
        Season.Autumn => "Outono",
        Season.Winter => "Inverno",
        _ => season.ToString(),
    };

    /// <summary>Temperatura do ar com a tendência, como "12 °C ↑".</summary>
    public static string Temperature(Colony colony) => $"{Degrees(colony.Temperature)} " + colony.TemperatureTrend switch
    {
        TemperatureTrend.Rising => "↑",
        TemperatureTrend.Falling => "↓",
        _ => "→",
    };

    public static string TemperatureHint(Colony colony)
    {
        var trend = colony.TemperatureTrend switch
        {
            TemperatureTrend.Rising => "subindo",
            TemperatureTrend.Falling => "caindo",
            _ => "estável",
        };
        var snow = colony.SnowCover switch
        {
            0 => "",
            < ClimateRule.FullSnow / 3 => "\nPouca neve no chão.",
            < ClimateRule.FullSnow => "\nNeve no chão.",
            _ => "\nO chão está coberto de neve.",
        };
        return $"Temperatura do ar: {Degrees(colony.Temperature)}, {trend} na última hora."
            + $"\nCom {Degrees(colony.Rules.Climate.SnowBelow)} ou menos, a chuva vira neve.{snow}";
    }

    private static string Degrees(int tenths) => $"{(int)Math.Round(tenths / 10.0, MidpointRounding.AwayFromZero)} °C";

    /// <summary>O céu de agora, como "chuva".</summary>
    public static string Sky(Colony colony) =>
        colony.IsSnowing ? "neve" : colony.IsRaining ? "chuva" : colony.IsNight ? "noite" : "sol";

    /// <summary>A data como o jogo a mostra; o dia conta desde a chegada.</summary>
    public static string Date(GameRules rules, int day) =>
        $"Ano {rules.YearOf(day)}, {Month(rules, day)} ({Name(rules.SeasonOf(day)).ToLowerInvariant()}), dia {day}";

    /// <summary>O mês de um dia da partida, como "setembro".</summary>
    public static string Month(GameRules rules, int day) => Months[rules.MonthOf(day) - 1];

    private static readonly string[] Months =
    [
        "janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro",
    ];

    /// <summary>A época do ano, como "Setembro, primavera".</summary>
    public static string MonthAndSeason(GameRules rules, int day)
    {
        var month = Month(rules, day);
        return $"{char.ToUpperInvariant(month[0])}{month[1..]}, {Name(rules.SeasonOf(day)).ToLowerInvariant()}";
    }

    /// <summary>Como o ano passa e quando vêm os aniversários.</summary>
    public static string CalendarHint(GameRules rules)
    {
        return $"O ano tem {rules.DaysPerYear} dias e vai de setembro a agosto. Cada mês dura {Counted(rules.DaysPerYear / GameRules.MonthsPerYear, "dia", "dias")}; " +
            $"cada estação, {rules.DaysPerSeason}." +
            "\nO tempo muda aos poucos: a chuva, as frutas e os peixes já vão mudando antes de a estação virar. O dia conta desde a chegada." +
            $"\nA vida passa mais depressa do que o calendário: cada pessoa faz um ano a cada {rules.Succession.DaysPerYearOfLife} dias, no seu próprio dia.";
    }

    /// <summary>O que a pessoa está fazendo agora.</summary>
    public static string Activity(Colony colony, Person person)
    {
        if (person.IsVisitor)
        {
            return person.IsBoarding ? "Vai para o barco" : colony.IsAboard(person) ? "De visita. Está no barco" : "De visita. Conhece o lugar";
        }

        if (person.DeathCause is { } cause)
        {
            return $"Morreu de {Name(cause).ToLowerInvariant()}";
        }

        if (person.FatalWork is { } fatal)
        {
            return $"Morreu {AccidentAt(fatal)}";
        }

        if (!person.IsAlive)
        {
            return "Morreu de velhice";
        }

        var cargo = person.Cargo is { } load ? $" ({load.Amount} {Name(load.Resource).ToLowerInvariant()})" : "";
        if (person is { Refreshing: null, Gesture: { } gesture })
        {
            return gesture.Kind switch
            {
                GestureKind.Stumps => "Parou diante de um toco",
                GestureKind.Found => "Olhando de perto o que achou",
                GestureKind.Tents => "Olhando se os outros estão cobertos",
                GestureKind.Greet => GreetingText(colony, person),
                GestureKind.Scare => person.Wound is null ? "Se recompondo do susto" : "Parou: se machucou",
                _ => "Guardando as ferramentas de todos",
            };
        }

        if (person.Refreshing is { } pause)
        {
            return (pause.Need == NeedKind.Water ? "Bebendo água" : "Comendo") + cargo;
        }

        if (!person.IsTakingBreak && Dealing(colony, person) is { } dealing)
        {
            var end = dealing.IndexOf('\n', StringComparison.Ordinal);
            return end < 0 ? dealing + cargo : dealing[..end] + cargo + dealing[end..];
        }

        if (person.StoringMinutes > 0)
        {
            return (Colony.IsPickingUp(person) ? "Pegando material para a obra"
                : person.Cargo is { Use: CargoUse.ForSite } ? "Deixando o material na obra" : "Guardando no estoque") + cargo;
        }

        if (colony.IsFendingWolf(person))
        {
            return "Mantendo um lobo longe com a lança";
        }

        if (person.IsTakingBreak)
        {
            return "Recuperando o fôlego" + cargo;
        }

        if (colony.ToolBeingFetchedBy(person) is { } fetched)
        {
            return $"Indo buscar: {Name(fetched.Kind).ToLowerInvariant()}" + cargo;
        }

        if (colony.Watcher == person)
        {
            return person.StepTarget is null ? "De vigia, junto do fogo" : "Indo para a vigia";
        }

        var activity = person.Order?.Kind switch
        {
            OrderKind.Move when colony.ToolOf(person) is { } idle && person.Order.Cell is { } end && end.DistanceTo(colony.ToolPlace) <= 1 =>
                $"Indo guardar: {Name(idle.Kind).ToLowerInvariant()}",
            OrderKind.Move when colony.IsGoingToWedding(person) => "Indo ao casamento",
            OrderKind.Move when colony.IsGoingToGreet(person) => "Indo à praia receber o barco" + GreetingReason(colony),
            OrderKind.Move => IsPlaying(colony, person) ? "Correndo por aí" : "Andando",
            OrderKind.Gather => person.Order.ForHome ? "Buscando madeira para a barraca" : Gathering(colony, person),
            OrderKind.Deposit => person.Cargo is { Use: CargoUse.Belongings } ? "Levando os pertences ao acampamento" : "Levando ao estoque",
            OrderKind.LightFire => "Montando a fogueira",
            OrderKind.Build when person.Cargo is { Use: CargoUse.ForSite } => "Levando material para a obra",
            OrderKind.Build when colony.IsWaitingForMaterial(person) && BuildingIn(colony, person.Order.TargetId) is { } waiting =>
                $"A obra espera {colony.MissingAt(waiting)} de material",
            OrderKind.Build when BuildingIn(colony, person.Order.TargetId) is { } site && person.StepTarget is null
                && site.WorkDone < colony.GroundWorkOf(site) => "Preparando o chão",
            OrderKind.Build => person.Order.ForHome ? "Montando a própria barraca" : "Construindo",
            OrderKind.Hunt when person.Cargo is not null => "Trazendo a caça",
            OrderKind.Hunt => Hunting(colony, person),
            OrderKind.Explore => $"Explorando a ilha: procura {PlaceOf(person.Order.Sought ?? Assignment.Water)}",
            OrderKind.Track => person.StepTarget is null && colony.WolfTrail.Contains(person.Position) ? "Lendo as pegadas dos lobos" : "Seguindo a trilha dos lobos",
            OrderKind.Repair => "Consertando: " + (BuildingIn(colony, person.Order.TargetId) is { } worn ? LowerFirst(BuildingName(colony, worn)) : "obra"),
            OrderKind.Farm => FarmingText(colony, person),
            OrderKind.Clean => person.StepTarget is null ? "Varrendo a vila" : "Indo varrer a vila",
            OrderKind.Tend => $"Tratando dos bichos: {PenName(colony, person.Order.TargetId)}",
            OrderKind.Slaughter => $"Abatendo um bicho: {PenName(colony, person.Order.TargetId)}",
            OrderKind.Capture => colony.Animals.FirstOrDefault(a => a.Id == person.Order.TargetId) is { } caught
                ? $"{(caught.LeaderId is null ? "Pegando vivo" : "Levando ao cercado")}: {Name(caught.Kind).ToLowerInvariant()}"
                : "Pegando um bicho",
            OrderKind.Craft => colony.CraftJobs.FirstOrDefault(j => j.Id == person.Order.TargetId) is { } job
                ? job.Kind == ToolKind.Coat && person.StepTarget is null
                    ? job.WorkDone * 2 < colony.Rules.Tools[job.Kind].WorkMinutes ? "Raspando a pele para fazer roupa" : "Costurando a roupa de pele"
                    : $"Fabricando: {Name(job.Kind).ToLowerInvariant()}"
                : colony.ToolBeingMendedBy(person) is { } broken
                    ? broken.Kind == ToolKind.Coat ? $"{(person.StepTarget is null ? "Remendando" : "Indo remendar")} {CoatName(colony, broken, person)}"
                    : $"{(person.StepTarget is null ? "Consertando" : "Indo consertar")}: {Name(broken.Kind).ToLowerInvariant()}"
                    : "Fabricando",
            OrderKind.Pastime => Pastime(colony, person),
            OrderKind.Write => colony.IsWriting(person) ? $"Escrevendo a folha nº {colony.Editions.Count + 1} no mural" : "Indo escrever a folha do mural",
            OrderKind.Bank => Banking(colony, person),
            OrderKind.Rest => person.StepTarget is not null ? $"Indo para a {HomeWord(colony, person)}"
                : $"{(colony.IsNight ? "Dormindo" : person.Wound is { IsGrave: true } ? "De cama, se recuperando," : colony.IsSleepingAfterWatch(person) ? "Dormindo, depois da vigia," : "Se aquecendo")} na {HomeWord(colony, person)}",
            _ => person.StepTarget is not null ? (IsPlaying(colony, person) ? "Correndo por aí" : "Andando") : Idle(colony, person),
        };
        return activity + cargo + (colony.FullStockBehind(person) is { } full ? $"\n{Name(full)} cheia: ajudando onde falta" : Reason(colony, person) + Cutting(colony, person) + Waiting(colony, person));
    }

    /// <summary>O que a pessoa faz por gosto, e com quem.</summary>
    private static string Pastime(Colony colony, Person person)
    {
        var order = person.Order!;
        var isThere = colony.IsEnjoyingPastime(person);
        var companion = colony.CompanionOf(person)?.Name;
        return order.Pastime switch
        {
            PastimeKind.Home => (isThere ? "Ajeitando: " : "Indo ajeitar: ")
                + (BuildingIn(colony, order.TargetId) is { } home ? $"{LowerFirst(BuildingName(colony, home))}, {NextComfort(home)}" : "barraca"),
            PastimeKind.Teach when IsShowingToChild(colony, person) => $"{(isThere ? "Mostrando" : "Levando")} {companion}{(isThere ? "" : " para conhecer")}: {PlaceIn(colony, order.Place)}",
            PastimeKind.Learn when IsShownByParent(colony, person) => $"{(isThere ? "Conhecendo" : "Indo conhecer")} com {companion}: {PlaceIn(colony, order.Place)}",
            PastimeKind.Teach => $"{(isThere ? "Ensinando" : "Vai ensinar")} {companion}: {(order.Place is null ? Subject(order.Skill) : PlaceIn(colony, order.Place))}",
            PastimeKind.Learn => $"{(isThere ? "Aprendendo" : "Vai aprender")} com {companion}: {(order.Place is null ? Subject(order.Skill) : PlaceIn(colony, order.Place))}",
            PastimeKind.Animals => isThere ? "Mimando os bichos" : "Indo ver os bichos",
            PastimeKind.Pave => isThere ? "Calçando a trilha com pedras" : "Levando pedras para a trilha",
            PastimeKind.Read => isThere ? "Lendo a folha no mural" : "Indo ler a folha nova",
            PastimeKind.Plant => isThere ? "Plantando uma muda" : "Levando uma muda para a mata",
            _ => (isThere ? "Olhando o mar" : "Passeando até a praia") + (companion is null ? "" : $" com {companion}"),
        } + (colony.WhyIdle(person) is { Kind: not (IdleKind.Deciding or IdleKind.Unknown) } cause ? $"\nMotivo: {Describe(cause, colony).Split('\n')[0].Split(": ")[^1]}" : "\nMotivo: tempo livre");
    }

    private static string Subject(SkillKind? skill) => skill switch
    {
        SkillKind.Strength => "o jeito do machado",
        SkillKind.Handcraft => "o ofício da bancada",
        _ => "a escolher o que colher",
    };

    /// <summary>O que falta na barraca, na ordem em que os moradores fazem.</summary>
    private static string NextComfort(Building tent) => tent.Comfort switch
    {
        0 => "um tapete e um banquinho",
        1 => "um varal",
        _ => "um canteiro",
    };

    public static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text[1..];

    private static Building? BuildingIn(Colony colony, int? id) => colony.Buildings.FirstOrDefault(b => b.Id == id);

    private static string PenName(Colony colony, int? id) =>
        BuildingIn(colony, id) is { } pen ? Name(pen.Kind).ToLowerInvariant() : "cercado";

    private static bool IsFeminine(BuildingKind kind) =>
        kind is BuildingKind.Tent or BuildingKind.Workbench or BuildingKind.Benches or BuildingKind.Torch or BuildingKind.Market or BuildingKind.Workshop or BuildingKind.Field;

    /// <summary>"o galinheiro", "a barraca de Ana".</summary>
    private static string WithArticle(Colony colony, GameEvent gameEvent) => gameEvent.Building switch
    {
        BuildingKind.Tent => $"A{HomeOf(colony, gameEvent.PersonId)[1..]}",
        { } kind => $"{(IsFeminine(kind) ? "A" : "O")} {Name(kind).ToLowerInvariant()}",
        _ => "Uma construção",
    };

    /// <summary>No assentamento, por que a pessoa escolheu esse trabalho.</summary>
    private static string Reason(Colony colony, Person person)
    {
        if (person.Choice is not { } choice || colony.IsNight || person.Order is null or { ForHome: true } or { Kind: OrderKind.Rest })
        {
            return "";
        }

        var reason = choice.Reason switch
        {
            ChoiceReason.Shortage => $"{Name(choice.Goal).ToLowerInvariant()} para menos de um dia",
            ChoiceReason.PlayerPriority => "prioridade alta",
            ChoiceReason.Winter => "preparo para o inverno",
            ChoiceReason.WorkToFinish => "há obra ou conserto a fazer",
            ChoiceReason.AnimalsWaiting => "os bichos precisam de alguém",
            ChoiceReason.LitterWaiting => "há sujeira no chão da vila",
            ChoiceReason.FieldWaiting => "a lavoura precisa de alguém",
            ChoiceReason.OwnTrade => $"vive {TradeOf(choice.Goal)}",
            ChoiceReason.OwnWill => "não confia em você e escolheu por conta própria",
            _ => $"{Name(choice.Goal).ToLowerInvariant()} abaixo da meta",
        };
        return $"\n{(person.IsFounder ? "Por conta própria" : "Motivo")}: {reason}{(choice.IsTalented ? ", e leva jeito" : "")}";
    }

    private static string Gathering(Colony colony, Person person)
    {
        var node = colony.Nodes.FirstOrDefault(n => n.Id == person.Order!.TargetId)?.Kind;
        var action = node switch
        {
            NodeKind.FreshWater => "Buscando água",
            NodeKind.BerryBush => "Colhendo frutas",
            NodeKind.Tree => "Cortando madeira",
            NodeKind.Boulder => "Quebrando pedra",
            NodeKind.FishSpot => "Pescando",
            NodeKind.Wreck => "Tirando tábuas do casco",
            _ => "Coletando",
        };
        return colony.ToolOf(person) is { } tool && colony.Rules.Tools[tool.Kind].Node == node ? $"{action} com {Name(tool.Kind).ToLowerInvariant()}" : action;
    }

    public static string Describe(Alert alert, Colony colony) => alert.Kind switch
    {
        AlertKind.PersonInDanger => $"{NameOf(colony, alert.PersonId)} perde saúde: {Danger(colony, alert.PersonId, alert.Need)}",
        AlertKind.OutOfStock => $"Acabou: {Name(alert.Resource!.Value).ToLowerInvariant()}",
        AlertKind.LowStock => $"Estoque baixo: {Name(alert.Resource!.Value).ToLowerInvariant()} ({alert.Amount})",
        AlertKind.NotEnoughShelter => alert.Amount == 1
            ? "1 pessoa ainda sem barraca"
            : $"{alert.Amount} pessoas ainda sem barraca",
        AlertKind.NotEnoughFirewood => $"Guarde {alert.Amount} de madeira para a fogueira da noite",
        AlertKind.NotEnoughHearthWood => $"{(alert.Amount == 1 ? "1 casa vai" : $"{alert.Amount} casas vão")} dormir sem fogo: a noite pede {alert.Target} de madeira, e há {colony.Stock[ResourceKind.Wood]}. " +
            (colony.Priorities[Goal.Wood] == PriorityLevel.Stopped ? "Madeira está em Parar. Aumente em Prioridades" : colony.WorkersOn(Goal.Wood) > 0 ? "Já há gente cortando" : "Aumente Madeira em Prioridades"),
        AlertKind.ClothesWorn => $"{(alert.Amount == 1 ? "1 roupa de pele está" : $"{alert.Amount} roupas de pele estão")} por um fio. " + alert.Cause switch
        {
            ShortageCause.Stopped => "Obras está em Parar. Aumente em Prioridades",
            ShortageCause.NoSource when !colony.HasWorkbench => "O remendo é feito na bancada, e a vila não tem uma",
            ShortageCause.NoSource => $"Falta pele: cada remendo usa {colony.Rules.Consumption.Clothes.MendHides}. Aumente Peles em Prioridades",
            ShortageCause.NoWorkers => "Ninguém livre para remendar. Aumente Obras em Prioridades",
            _ => "Já há gente remendando",
        },
        AlertKind.NotReadyForWinter => alert.Resource switch
        {
            ResourceKind.Food => $"Para o inverno: {alert.Amount} de {alert.Target} de comida",
            ResourceKind.Wood => $"Para o inverno: {alert.Amount} de {alert.Target} de lenha",
            _ => $"Para o inverno: {alert.Amount} de {alert.Target} com roupa de pele",
        },
        AlertKind.RunningOut => $"{Name(alert.Resource!.Value)} para {Days(alert.Amount)}: " + alert.Cause switch
        {
            ShortageCause.Stopped => "a prioridade está em Parar. Aumente em Prioridades",
            ShortageCause.NoSource when alert.Resource == ResourceKind.Food =>
                "não há frutas nem ferramenta livre para pescar ou caçar. Faça vara, rede ou lança",
            ShortageCause.NoSource => "não há de onde tirar agora",
            ShortageCause.NoWorkers => "todos estão em outro trabalho. Aumente em Prioridades",
            _ => "já há gente cuidando disso",
        } + SpendingNote(colony, alert.Resource!.Value),
        AlertKind.PersonStressed => $"{NameOf(colony, alert.PersonId)} está no limite: {Relief(alert.Mood, colony.LeisurePosition != colony.Camp)}",
        AlertKind.PersonMayLeave =>
            $"{NameOf(colony, alert.PersonId)} pensa em ir embora: {Relief(alert.Mood, colony.LeisurePosition != colony.Camp)}",
        AlertKind.PersonLeaving =>
            $"{NameOf(colony, alert.PersonId)} vai embora no próximo barco, se nada melhorar: " +
            Relief(alert.Mood, colony.LeisurePosition != colony.Camp),
        AlertKind.BuildingsWorn => alert.Building switch
        {
            BuildingKind.Tent => $"{(alert.Amount == 1 ? "1 moradia" : $"{alert.Amount} moradias")} com goteira: quem mora ali se estressa. ",
            BuildingKind.Storehouse => "O armazém tem goteira: a comida estraga na chuva. ",
            _ => $"Cerca caída ({Name(alert.Building!.Value).ToLowerInvariant()}): os bichos fogem. ",
        } + alert.Cause switch
        {
            ShortageCause.Stopped => "Obras está em Parar. Aumente em Prioridades",
            ShortageCause.NoSource => colony.Buildings.Where(b => b.Kind == alert.Building && colony.IsLeaking(b)).Select(colony.RepairOf).MinBy(r => r.WoodCost) is { } cost
                ? $"Falta material: o conserto usa {LowerFirst(Cost(cost.WoodCost, cost.StoneCost))}" : "Falta material para o conserto",
            ShortageCause.NoWorkers => "Ninguém livre para o conserto. Aumente Obras em Prioridades",
            _ => "Já há gente consertando",
        },
        AlertKind.AnimalsUntended => $"Bichos sem trato hoje ({Name(alert.Building!.Value).ToLowerInvariant()}). Sem trato, eles fogem. " + alert.Cause switch
        {
            ShortageCause.Stopped => "Animais está em Parar. Aumente em Prioridades",
            ShortageCause.NoSource => $"Falta comida: eles comem {alert.Amount} por dia",
            ShortageCause.NoWorkers => "Ninguém livre. Aumente Animais em Prioridades",
            _ => "Já há gente indo",
        },
        AlertKind.VillageDirty => DirtyAlert(alert),
        AlertKind.FieldWaiting => DescribeFieldAlert(colony, alert),
        AlertKind.PromiseOpen =>
            $"Você prometeu a {NameOf(colony, alert.PersonId)}: {Vow(alert.Promise!.Value, alert.Target)}" +
            (alert.Target > 1 ? $" ({alert.Amount} de {alert.Target})" : "") + $", até o fim do dia {alert.LastDay}",
        AlertKind.PersonDying when alert.PersonId == colony.Founder.Id => $"Você está no fim da vida: {DaysLeft(alert.Amount)}",
        AlertKind.PersonDying => $"{NameOf(colony, alert.PersonId)} está no fim da vida: {DaysLeft(alert.Amount)}",
        AlertKind.NoHeirNamed => "Ninguém sabe quem vai continuar depois de você. Clique no rosto de alguém da família e anuncie",
        AlertKind.LeaderHoards => $"A sua casa guarda {alert.Amount}% das moedas, e os outros se ressentem. Divida algumas em Estoque, Moedas",
        AlertKind.ShoalThin => $"Cardume {PlaceOfShoal(colony, alert.NodeId)} com pouco peixe, e ainda se pesca nele. " + ShoalAdvice(colony),
        AlertKind.PersonCold => $"{NameOf(colony, alert.PersonId)} passa frio: falta lenha ou roupa de pele",
        AlertKind.ToolWorn => $"Quase quebrando: {Name(alert.Tool!.Value).ToLowerInvariant()}. " +
            (colony.HasWorkbench ? "Conserte na bancada" : "Faça outra em Ferramentas"),
        AlertKind.StorageFull => $"Estoque cheio: {Name(alert.Resource!.Value).ToLowerInvariant()}" +
            (colony.IsAvailable(BuildingKind.Storehouse) && colony.Buildings.All(b => b.Kind != BuildingKind.Storehouse)
                ? ". Construa o armazém"
                : colony.IsSettlement && colony.Buildings.Count(b => b.Kind == BuildingKind.Storehouse) < colony.LimitOf(BuildingKind.Storehouse)
                    ? ". O grupo cresceu: já dá para fazer mais um armazém"
                    : ""),
        AlertKind.ForestDegrading => $"A mata está com {alert.Amount}% em pé e caindo: a coleta tirou mais do que ela repôs. " +
            "Clique numa árvore dela e deixe a mata em pousio, ou colete na outra",
        _ => alert.Kind.ToString(),
    };

    public static string Describe(GameEvent gameEvent, Colony colony) => gameEvent.Kind switch
    {
        EventKind.ChallengeAnnounced => gameEvent.Need switch
        {
            NeedKind.Food => "Os mantimentos do barco não vão durar. Amanhã a fome começa: procure os arbustos de frutas.",
            NeedKind.Shelter =>
                "O tempo está virando. Amanhã as noites serão frias, e quem dormir ao relento vai sofrer. " +
                "Quem ainda não tem barraca monta a sua no tempo livre.",
            _ => "Um novo desafio começa amanhã.",
        },
        EventKind.ChallengeStarted => gameEvent.Need switch
        {
            NeedKind.Water => "O grupo precisa de água doce para sobreviver.",
            NeedKind.Food => "A fome chegou. Mantenha comida no estoque. Com madeira, um armazém central permite guardar mais.",
            NeedKind.Shelter => "As noites agora são frias. Quem dormir fora da barraca perde calor.",
            _ => "Um novo desafio começou.",
        },
        EventKind.PersonDied when gameEvent.Goal is { } work =>
            $"{NameOf(colony, gameEvent.PersonId)} morreu {AccidentAt(work)}. Os avisos vieram antes.",
        EventKind.PersonDied when gameEvent.Need is null =>
            $"{NameOf(colony, gameEvent.PersonId)} morreu de velhice, aos {colony.AgeOf(colony.FindPerson(gameEvent.PersonId!.Value)!)} anos.",
        EventKind.PersonDied =>
            $"{NameOf(colony, gameEvent.PersonId)} morreu de {Name(gameEvent.Need!.Value).ToLowerInvariant()}: " +
            $"{Danger(colony, gameEvent.PersonId, gameEvent.Need)}.",
        EventKind.BuildingCompleted when gameEvent.PersonId is not null =>
            $"{NameOf(colony, gameEvent.PersonId)} terminou a própria barraca.",
        EventKind.BuildingCompleted => $"Construção pronta: {Name(gameEvent.Building!.Value).ToLowerInvariant()}.",
        EventKind.SeasonStarted => gameEvent.Season switch
        {
            Season.Summer => "Chegou o verão: chove menos, e as noites são mais amenas.",
            Season.Autumn => "Chegou o outono: as frutas crescem devagar. O inverno vem depois: guarde comida e lenha, e faça roupas de pele.",
            Season.Winter => "Chegou o inverno: quase nenhuma fruta cresce, há menos peixe, e a fome triplica. A barraca sozinha não segura o frio: mantenha a fogueira acesa a noite toda.",
            _ => "Chegou a primavera: os dias esquentam aos poucos, e as frutas voltam a crescer.",
        },
        EventKind.RainStarted => "Começou a chover. A chuva esfria quem está fora; os moradores voltam para a barraca quando precisam. " +
                "O armazém recolhe água.",
        EventKind.SnowStarted => "Começou a nevar. Quem fica fora da barraca esfria depressa, e o armazém não recolhe água da neve.",
        EventKind.FirstBreak =>
            $"{NameOf(colony, gameEvent.PersonId)} cansou e parou para descansar. O trabalho gasta o fôlego. " +
            "Uma pausa recupera um pouco, e uma noite de sono recupera tudo.",
        EventKind.CraftingLearned =>
            "O grupo começou a fazer ferramentas de madeira e pedra. Com elas o trabalho rende o dobro e cansa menos: " +
            "junte madeira e abra Ferramentas, em Trabalho.",
        EventKind.ToolCrafted => $"Ferramenta pronta: {Name(gameEvent.Tool!.Value).ToLowerInvariant()}. {Use(gameEvent.Tool.Value)}",
        EventKind.ToolBroke when gameEvent.Tool == ToolKind.Coat =>
            $"A roupa de pele de {NameOf(colony, gameEvent.PersonId)} se desfez de tão gasta. Com duas peles, alguém costura outra.",
        EventKind.ToolBroke =>
            $"Quebrou na mão de {NameOf(colony, gameEvent.PersonId)}: {Name(gameEvent.Tool!.Value).ToLowerInvariant()}. " +
            (colony.IsCraftingKnown ? "Faça outra em Ferramentas, no grupo Trabalho." + (colony.HasWorkbench ? " Na bancada, dá para consertar antes de quebrar." : "") : "Sem ela, o trabalho fica mais lento e cansativo."),
        EventKind.HuntingLearned =>
            "O grupo aprendeu a caçar. A carne alimenta, e as peles viram roupa quente para o inverno. Faça uma lança em " +
            "Ferramentas.",
        EventKind.AnimalCaught =>
            $"{NameOf(colony, gameEvent.PersonId)} abateu um {Name(gameEvent.Animal!.Value).ToLowerInvariant()} e separou " +
            $"{colony.Rules.Animals[gameEvent.Animal.Value].Meat} de carne e {(colony.Rules.Animals[gameEvent.Animal.Value].Hides is 1 ? "1 pele" : $"{colony.Rules.Animals[gameEvent.Animal.Value].Hides} peles")}.",
        EventKind.HunterHurt =>
            $"O golpe falhou: o {Name(gameEvent.Animal!.Value).ToLowerInvariant()} feriu {NameOf(colony, gameEvent.PersonId)} e fugiu. " +
            "Comida, água e calor recuperam a saúde.",
        EventKind.SpeciesScarce =>
            $"Restam só dois {Plural(gameEvent.Animal)}. Os moradores vão poupá-los para que se reproduzam.",
        EventKind.ShoalThinned =>
            $"O cardume {PlaceOfShoal(colony, gameEvent.NodeId)} está ralo: saiu mais peixe do que nasceu. Os moradores vão deixá-lo em paz até se recuperar.",
        EventKind.SpeciesDoomed when colony.CountOf(gameEvent.Animal!.Value) == 0 =>
            $"Acabaram os {Plural(gameEvent.Animal)} da ilha.",
        EventKind.SpeciesDoomed => $"Resta um só {Name(gameEvent.Animal!.Value).ToLowerInvariant()}. A espécie não vai mais se reproduzir.",
        EventKind.WolvesAnnounced =>
            $"O grupo ouviu uivos, e as pegadas estão frescas: os lobos vêm nesta noite. A fogueira os afasta, mas agora gasta madeira à noite: guarde " +
            $"{colony.FirewoodPerNight} por noite e durma na barraca.",
        EventKind.WolfTracksFound =>
            $"{(gameEvent.PersonId is null ? "Alguém" : NameOf(colony, gameEvent.PersonId))} achou pegadas de lobo que vêm {WolfOrigin(colony)}. " +
            "São de noites atrás. No dia em que estiverem frescas, os lobos virão à noite.",
        EventKind.WolvesCame => $"Uivos ao longe. Os lobos saíram {WolfOrigin(colony)} e vêm andando. Fique perto da fogueira ou dentro da barraca.",
        EventKind.WolfBite when gameEvent.Tool == ToolKind.Spear =>
            $"A lança não bastou: um lobo mordeu {NameOf(colony, gameEvent.PersonId)}, mas a mordida foi menor. Perto do fogo ou dentro da barraca, eles não chegam.",
        EventKind.WolfBite =>
            $"Um lobo mordeu {NameOf(colony, gameEvent.PersonId)}. À noite, quem está longe da fogueira e fora da barraca corre perigo.",
        EventKind.WolfScared => $"{NameOf(colony, gameEvent.PersonId)} afastou um lobo com a lança. Ela ajuda, mas não é garantia: luz e companhia protegem mais.",
        EventKind.WolfDenFound =>
            $"{NameOf(colony, gameEvent.PersonId)} seguiu as pegadas até a toca dos lobos, {WolfHome(colony)}. Ossos velhos, pelo na entrada, ninguém em casa. " +
            "Quem voltar a ler a trilha vai aprender a prever as noites deles.",
        EventKind.WolvesForeseen =>
            $"{NameOf(colony, gameEvent.PersonId)} leu a trilha: os lobos vêm amanhã à noite. Há tempo de juntar lenha e de não deixar ninguém longe do fogo.",
        EventKind.WolfStole => $"Os lobos comeram {gameEvent.Amount} de comida do estoque. Mantenha a fogueira acesa com madeira.",
        EventKind.SightFound => gameEvent.Sight switch
        {
            Sight.Water => "Água doce! Dá para beber daqui.",
            Sight.Trees => "Uma mata fechada: madeira não vai faltar.",
            Sight.Food => "Arbustos carregados de frutas.",
            _ => "Javalis na mata. Se ninguém mexer com eles, não atacam, mas é bom acampar longe.",
        },
        EventKind.CampChosen => "O lugar está escolhido. Todos levam para lá o que veio no barco.",
        EventKind.FireLit => $"{NameOf(colony, gameEvent.PersonId)} acendeu a fogueira. Agora há luz e calor no acampamento.",
        EventKind.StoryTold => $"{NameOf(colony, gameEvent.PersonId)} contou de onde veio. Clique no rosto, no painel do grupo, para reler.",
        EventKind.WishGranted => $"O desejo de {NameOf(colony, gameEvent.PersonId)} se cumpriu: {Name(colony.WishOf(colony.FindPerson(gameEvent.PersonId!.Value)!)!)}. Vai trabalhar com mais vontade.",
        EventKind.FirstWeekOver => "A primeira semana passou. Daqui em diante, você escolhe os próximos objetivos.",
        EventKind.FirstNightOver => $"A primeira noite passou: {gameEvent.Amount} de {colony.People.Count(p => p.IsAlive)} dormiram sob um teto.",
        EventKind.FireWentOut => "A fogueira apagou por falta de madeira. Os lobos podem chegar perto, e as barracas esfriam.",
        EventKind.WinterNear =>
            "O inverno chega amanhã. Sem lenha para a noite inteira ou roupa de pele, o grupo passa frio até dentro da " +
            "barraca. Veja em Situação o que ainda falta.",
        EventKind.SettlementFounded => "O acampamento virou um assentamento. Agora cada morador escolhe o próprio trabalho, e você define as prioridades.",
        EventKind.MoodLearned => "Cada morador agora tem humor. O rosto ao lado do nome mostra como ele está.",
        EventKind.PersonBrokeDown => $"{NameOf(colony, gameEvent.PersonId)} chegou ao limite e largou o trabalho por umas horas."
            + (colony.Events.First(e => e.Kind == EventKind.PersonBrokeDown) == gameEvent ? " O painel dessa pessoa mostra as causas." : ""),
        EventKind.BondFormed => $"{NameOf(colony, gameEvent.PersonId)} e {NameOf(colony, gameEvent.OtherId)} " + gameEvent.Bond switch
        {
            BondKind.Couple => "agora são um casal.",
            BondKind.Friends when IsFirst(colony, gameEvent, ChronicleKind.Friends) => "fizeram amizade, a primeira daqui. Vão preferir trabalhar lado a lado.",
            BondKind.Friends => "fizeram amizade.",
            _ => $"não se suportam mais, e vão evitar trabalhar juntos.{GrievanceNote(gameEvent.Grievance, colony)}",
        },
        EventKind.TrailFormed =>
            "De tanto o grupo passar pelos mesmos lugares, surgiu uma trilha. Nela se anda mais depressa. Onde ninguém passa, o mato volta.",
        EventKind.HomeImproved => (gameEvent.OtherId == gameEvent.PersonId || gameEvent.OtherId is null
                ? $"{NameOf(colony, gameEvent.PersonId)} ajeitou onde mora: "
                : $"{NameOf(colony, gameEvent.OtherId)} ajeitou {HomeOf(colony, gameEvent.PersonId)}: ")
            + gameEvent.Amount switch { 1 => "um tapete e um banquinho.", 2 => "um varal.", _ => "um canteiro na entrada." },
        EventKind.HomeStarted => DescribeHomeStarted(gameEvent, colony),
        EventKind.HomeRaised => DescribeHomeRaised(gameEvent.PersonId, gameEvent.OtherId, gameEvent.Stage!.Value, BuildersOf(colony, gameEvent.BuildingId, gameEvent.Stage), colony),
        EventKind.HomeShared => $"{Dwellers(colony, gameEvent.PersonId, gameEvent.OtherId)} passaram a morar juntos, {HomeOf(colony, gameEvent.PersonId).Insert(0, "n")}.",
        EventKind.SkillLearned =>
            $"{NameOf(colony, gameEvent.PersonId)} aprendeu com {NameOf(colony, gameEvent.OtherId)} e agora leva jeito: {Subject(gameEvent.Skill)}.",
        EventKind.FirstPaving =>
            $"{NameOf(colony, gameEvent.PersonId)} calçou o primeiro trecho de trilha. Sobre as pedras se anda ainda mais depressa.",
        EventKind.BoatSighted => "Um barco apareceu no horizonte e vem para cá.",
        EventKind.GuestsGreeted => DescribeGreeting(gameEvent, colony),
        EventKind.ChildShownPlace => DescribeOuting(gameEvent.PersonId, gameEvent.OtherId, gameEvent.Place, colony),
        EventKind.StreetNamed => DescribeStreet(gameEvent.PersonId, colony),
        EventKind.BoatLanded when gameEvent.OtherId is not null =>
            $"{NameOf(colony, gameEvent.PersonId)} e {NameOf(colony, gameEvent.OtherId)} desembarcaram para uma visita.",
        EventKind.BoatLanded when gameEvent.PersonId is not null => $"{NameOf(colony, gameEvent.PersonId)} desembarcou para uma visita.",
        EventKind.BoatLanded => "O barco parou na praia. Ele parte em alguns dias.",
        EventKind.VisitorJoined => $"{NameOf(colony, gameEvent.PersonId)} agora mora aqui. Vai cuidar de ter onde dormir e depois ajudar no trabalho.",
        EventKind.VisitorDeclined => $"{NameOf(colony, gameEvent.PersonId)} ouviu que não há lugar e vai seguir viagem.",
        EventKind.VisitorLeft => $"{NameOf(colony, gameEvent.PersonId)} vai seguir viagem. {Regret(gameEvent.Visit)}",
        EventKind.LeavingConsidered =>
            $"{NameOf(colony, gameEvent.PersonId)} pensa em ir embora. Causa: {Relief(gameEvent.Mood, colony.LeisurePosition != colony.Camp)}.",
        EventKind.LeavingDecided =>
            $"{NameOf(colony, gameEvent.PersonId)} decidiu partir no próximo barco. Se as coisas melhorarem antes, ainda pode ficar.",
        EventKind.LeavingGivenUp => $"{NameOf(colony, gameEvent.PersonId)} está melhor e desistiu de ir embora.",
        EventKind.ResidentLeft when gameEvent.OtherId is not null =>
            $"{NameOf(colony, gameEvent.PersonId)} foi embora com {NameOf(colony, gameEvent.OtherId)}.",
        EventKind.ResidentLeft => $"{NameOf(colony, gameEvent.PersonId)} foi embora no barco. A moradia fica para quem precisar.",
        EventKind.UpkeepLearned =>
            "A chuva e o tempo começam a gastar telhados e cercas. Os moradores consertam por conta própria, dentro de Obras, " +
            "e cada conserto usa madeira.",
        EventKind.HearthsLearned =>
            $"Já não cabemos todos em volta de uma fogueira só. A partir do dia {gameEvent.Amount}, cada casa acende o próprio fogo à noite e gasta madeira do estoque. " +
            $"Hoje seriam {colony.HearthWoodPerNight} por noite; no inverno é bem mais.",
        EventKind.HearthsOut =>
            $"Faltou madeira, e {(gameEvent.Amount == 1 ? "1 casa dorme" : $"{gameEvent.Amount} casas dormem")} sem fogo. Quem mora ali descansa mal. Se chegar madeira ainda nesta noite, o fogo acende.",
        EventKind.ClothesLearned =>
            "As roupas de pele estão ficando velhas: o trabalho, a chuva e a neve as gastam. Com uma pele, alguém remenda na bancada antes que se percam.",
        EventKind.PestFound => DescribeField(colony, gameEvent),
        EventKind.LearningStarted =>
            "Cada serviço agora pede jeito: quem nunca fez demora mais, gasta mais a ferramenta e às vezes estraga madeira. Ao lado de quem sabe, aprende depressa.",
        EventKind.RiskLearned =>
            "O serviço pesado agora pode machucar: madeira, pedra e obras. Com cansaço, chuva, ferramenta gasta ou pouca prática juntos, o perigo cresce. Primeiro vem um susto; ouça o aviso.",
        EventKind.ChoresLearned => ChoresLearned,
        EventKind.ChoreComplaint or EventKind.WatchDroveWolves => DescribeChore(colony, gameEvent),
        EventKind.WorkScare or EventKind.WorkerHurt or EventKind.WorkerHealed => DescribeRisk(colony, gameEvent),
        EventKind.CraftLearned => gameEvent.OtherId is null
            ? $"{NameOf(colony, gameEvent.PersonId)} já sabe {Doing(gameEvent.Goal!.Value)}. Aprendeu fazendo."
            : $"{NameOf(colony, gameEvent.PersonId)} já sabe {Doing(gameEvent.Goal!.Value)}. Quem ensinou foi {NameOf(colony, gameEvent.OtherId)}.",
        EventKind.BuildingWorn => WithArticle(colony, gameEvent) + " precisa de conserto: " + gameEvent.Building switch
        {
            BuildingKind.Tent => "a goteira estressa quem dorme ali.",
            BuildingKind.Storehouse => "com a goteira, a comida estraga na chuva.",
            _ => "a cerca caiu, e os bichos podem fugir.",
        },
        EventKind.OverlookSighted => $"{NameOf(colony, gameEvent.PersonId)} viu um morro. De lá de cima deve aparecer um bom pedaço da ilha.",
        EventKind.IslandOverlooked => $"Do alto do morro, {NameOf(colony, gameEvent.PersonId)} viu longe em toda a volta. A vila já conhece {gameEvent.Amount}% da ilha.",
        EventKind.HensSighted => "As galinhas que fugiram do naufrágio estão vivas, soltas na mata. Com um galinheiro dá para criá-las.",
        EventKind.AnimalPenned =>
            $"{NameOf(colony, gameEvent.PersonId)} trouxe {(gameEvent.Animal == AnimalKind.Hen ? "uma galinha" : "um porco")} " +
            $"para o {Name(gameEvent.Building!.Value).ToLowerInvariant()}.",
        EventKind.AnimalBorn => gameEvent.Animal == AnimalKind.Hen ? "Nasceu um pintinho no galinheiro." : "Nasceu um leitão no chiqueiro.",
        EventKind.AnimalEscaped =>
            $"{(gameEvent.Animal == AnimalKind.Hen ? "Uma galinha" : "Um porco")} fugiu: " +
            (gameEvent.Amount == 1 ? "a cerca está caída. Falta conserto." : "faltou trato por dias seguidos. Dá para pegar de novo."),
        EventKind.AnimalSlaughtered =>
            $"{NameOf(colony, gameEvent.PersonId)} abateu {(gameEvent.Animal == AnimalKind.Hen ? "uma galinha" : "um porco")}: " +
            $"{gameEvent.Amount} de comida.",
        EventKind.WolfTookAnimal =>
            $"Um lobo pulou a cerca e levou {(gameEvent.Animal == AnimalKind.Hen ? "uma galinha" : "um porco")}. " +
            $"O {Name(gameEvent.Building!.Value).ToLowerInvariant()} fica fora da luz. Uma tocha por perto afasta os lobos.",
        EventKind.DecisionMade => gameEvent.Choice switch
        {
            DilemmaChoice.Ration => "O grupo vai repartir a comida até o fim do inverno. O descanso rende menos.",
            DilemmaChoice.ShareProvisions => "O grupo comeu até se fartar. Por uns dias, o trabalho cansa menos.",
            DilemmaChoice.SaveProvisions => "O grupo vai comer pouco por uns dias. A comida dura mais, e o descanso rende menos.",
            DilemmaChoice.EatWell => "O grupo vai comer bem no inverno. Fique de olho no estoque.",
            DilemmaChoice.Welcome when colony.IsSettlement => "Os náufragos foram acolhidos. Eles vão montar as próprias barracas e ajudar no trabalho.",
            DilemmaChoice.Welcome => "Os náufragos foram acolhidos. Dê uma tarefa a cada um no painel do grupo.",
            DilemmaChoice.Punish => "O roubo foi punido na frente de todos.",
            DilemmaChoice.Forgive => "O roubo foi perdoado. Nem todos concordaram.",
            DilemmaChoice.OpenStore => "O estoque foi aberto por um dia, e todos comeram à vontade.",
            DilemmaChoice.SpareForest => "A mata vai descansar. A madeira rende menos por uns dias.",
            DilemmaChoice.CutForest => "O machado não para. A madeira rende mais, e as mudas não crescem por uns dias.",
            DilemmaChoice.PushHarder => "O grupo aperta o ritmo até o inverno.",
            DilemmaChoice.KeepRest => "As folgas ficam, com inverno ou sem inverno.",
            DilemmaChoice.LetItOut => "A folha saiu como foi escrita, com o que havia contra quem lidera.",
            DilemmaChoice.HoldItBack => "A folha saiu com um espaço em branco, a pedido de quem lidera.",
            DilemmaChoice.GiveFood => "Os náufragos receberam comida e seguiram viagem, agradecidos.",
            _ => "Os náufragos foram mandados embora.",
        },
        EventKind.TrustLearned =>
            "Os moradores começam a cobrar o que você diz. Quem confia rende mais; quem não confia ignora as suas prioridades.",
        EventKind.FoodStolen => $"Sumiram {gameEvent.Amount} de comida do estoque. Foi {NameOf(colony, gameEvent.PersonId)}.",
        EventKind.FeastHeld => $"Festa na roda de conversa: {gameEvent.Amount} de comida na mesa, e a tarde de folga para todos.",
        EventKind.PromiseMade =>
            $"Você deu a palavra a {NameOf(colony, gameEvent.PersonId)}. O prazo é o fim do dia {gameEvent.Amount}.",
        EventKind.PromiseKept => $"Promessa cumprida: {Vow(gameEvent.Promise!.Value)}. {NameOf(colony, gameEvent.PersonId)} não vai esquecer.",
        EventKind.PromiseBroken =>
            $"Promessa quebrada: {Vow(gameEvent.Promise!.Value)}. {NameOf(colony, gameEvent.PersonId)} e os outros confiam menos em você.",
        EventKind.PromiseRefused => $"{NameOf(colony, gameEvent.PersonId)} não gostou da recusa, mas respeitou a franqueza.",
        EventKind.MilestoneReached => $"Meta alcançada: {Name(gameEvent.Milestone!.Value)}.",
        EventKind.TorchesOut => "Falta madeira para as tochas: parte delas ficou apagada nesta noite.",
        EventKind.FamilyLearned => "Agora você pode formar uma família. Clique no rosto de alguém com quem você fez amizade.",
        EventKind.ChildBorn when colony.FindPerson(gameEvent.PersonId!.Value) is { } child => DescribeBirth(child, colony),
        EventKind.ChildExpected => $"{NameOf(colony, gameEvent.PersonId)} espera um filho de {NameOf(colony, gameEvent.OtherId)}. Nasce em {gameEvent.Amount} dias.",
        EventKind.ChildAdopted when colony.FindPerson(gameEvent.PersonId!.Value) is { } child => DescribeAdoption(child, gameEvent.Amount > 0, colony),
        EventKind.OrphanLanded => $"{NameOf(colony, gameEvent.PersonId)} veio no barco sem a família. Um casal daqui pode querer dar um lar a essa criança.",
        EventKind.OrphanLeft => $"Ninguém aqui pôde acolher {NameOf(colony, gameEvent.PersonId)}, que segue viagem no barco.",
        EventKind.WeddingNear => $"{NameOf(colony, gameEvent.PersonId)} e {NameOf(colony, gameEvent.OtherId)} vão se casar junto da fogueira. A vila está se juntando.",
        EventKind.WeddingHeld => DescribeWedding(gameEvent.PersonId, gameEvent.OtherId, gameEvent.Amount, colony),
        EventKind.ChildGrew when gameEvent.Amount >= colony.Rules.Succession.AdultFrom =>
            $"{NameOf(colony, gameEvent.PersonId)} fez {gameEvent.Amount} anos, chegou à vida adulta e vai cuidar de ter a própria barraca.",
        EventKind.ChildGrew => $"{NameOf(colony, gameEvent.PersonId)} fez {gameEvent.Amount} anos e começa a ajudar no trabalho.",
        EventKind.FarewellNear => $"{NameOf(colony, gameEvent.PersonId)} está no fim da vida: {DaysLeft(gameEvent.Amount)}.{LastToKnow(colony, gameEvent.PersonId)}",
        EventKind.HeirNamed => $"Todos já sabem: {NameOf(colony, gameEvent.PersonId)} vai continuar depois de você.",
        EventKind.TradeStarted => $"{DescribeTradeStart(colony, gameEvent.PersonId, gameEvent.OtherId, gameEvent.Goal!.Value)} "
            + "Quem se dedica cuida disso antes do resto e melhora com o tempo.",
        EventKind.TradeLearned => DescribeTradeLesson(colony, gameEvent.PersonId, gameEvent.OtherId, gameEvent.Goal!.Value),
        EventKind.TradeImproved => $"{NameOf(colony, gameEvent.PersonId)}, que vive {TradeOf(gameEvent.Goal!.Value)}, "
            + (gameEvent.Amount == (int)TradeLevel.Master ? "virou mestre no ofício." : "pegou boa prática no ofício."),
        EventKind.TradeLeft => $"Sem serviço há dias, {NameOf(colony, gameEvent.PersonId)} deixou de viver {TradeOf(gameEvent.Goal!.Value)} e voltou a fazer de tudo.",
        EventKind.MarketOpened => $"A banca abriu, e cada pessoa ficou com {Coins(gameEvent.Amount)}. As casas já podem vender e comprar.",
        EventKind.BusinessesLearned => "As casas já podem abrir negócios, e a sua também.",
        EventKind.BusinessPlanned or EventKind.BusinessOpened or EventKind.WorkerHired or EventKind.WorkerLeft or EventKind.BusinessInherited
            or EventKind.BusinessClosed => DescribeBusiness(colony, gameEvent),
        EventKind.BankPlanned or EventKind.BankOpened or EventKind.CoinsSaved or EventKind.CoinsWithdrawn or EventKind.VaultRanShort or EventKind.LoanGranted
            or EventKind.LoanRefused or EventKind.LoanLate or EventKind.LoanRepaid or EventKind.LoanLost or EventKind.BankInherited or EventKind.BankClosing
            or EventKind.BankClosed => DescribeBank(colony, gameEvent),
        EventKind.FounderHelps => "Sem outra ordem, você foi ajudar o grupo, e de manhã levanta junto com todos. Qualquer ordem sua vale na hora. " +
            "Para ficar parado, clique em você e escolha Ficar aqui.",
        EventKind.NewspaperLearned => "Já há muito o que contar por aqui. Com um mural, alguém pode escrever as notícias.",
        EventKind.EditionPublished => $"{NameOf(colony, gameEvent.PersonId)} pregou no mural a folha nº {gameEvent.Amount}.",
        EventKind.NewsLeaked => "O que foi tirado da folha correu de boca em boca. Todos confiam menos em você.",
        EventKind.CoinsShared => $"{(gameEvent.PersonId is null ? "A caixa comum" : "A sua casa")} dividiu moedas: {gameEvent.Amount} para cada adulto das outras casas.",
        EventKind.FirstSale => DescribeFirstSale(colony, gameEvent.PersonId, gameEvent.OtherId, gameEvent.Good),
        EventKind.ChestSpent => $"{NameOf(colony, gameEvent.PersonId)} usou {Coins(gameEvent.Amount)} da caixa comum para comprar {Name(gameEvent.Good!.Value).ToLowerInvariant()} para o grupo.",
        EventKind.LedgerLearned => "O grupo passou a anotar tudo o que entra e sai do estoque. Veja em Armazém, embaixo.",
        EventKind.SavingsReady => $"O material guardado já paga a obra: {Name(gameEvent.Building!.Value).ToLowerInvariant()}. Escolha o lugar.",
        EventKind.LeaderChanged => DescribeChange(colony, gameEvent.PersonId, gameEvent.OtherId, gameEvent.Succession),
        EventKind.WreckGone => $"Saiu a última tábua do {BoatName}. Na praia ficaram só as pedras.",
        EventKind.VowMade => colony.Vow is { } vow ? $"A vila gravou uma promessa: {LowerFirst(Words(vow.Kind))}" : "",
        EventKind.VowInherited => colony.Vow is { Turns: [.., var turn] } inherited ? TellTurn(turn, inherited, colony) : "",
        EventKind.TaleTold => colony.Tale is { } tale ? TellTale(tale, colony) : "",
        EventKind.TaleUncovered => colony.Tale is { UncoveredAt: not null } undone ? TellUncovered(undone, colony) : "",
        EventKind.Discovered => colony.Known(gameEvent.Discovery!.Value) is { } found ? Tell(found, colony) : "",
        EventKind.ColdNightNear => ColdNightWarning(colony),
        EventKind.ColdNightOver => colony.ColdNight is { } night && ColdNightCost(colony, night) is { } cost ? $"A noite mais fria passou. {cost}" : "A noite mais fria passou.",
        EventKind.VowBroken => "A vila faltou com a promessa que gravou.",
        EventKind.FieldSown or EventKind.CropHurt or EventKind.CropRipe or EventKind.HarvestDone or EventKind.CropLost => DescribeField(colony, gameEvent),
        EventKind.SeedlingSprouted => "Uma muda nasceu perto de um toco. A mata volta sozinha onde sobram árvores adultas, e leva cerca de um ano.",
        EventKind.ForestNamed => $"{WhyNamed(gameEvent.Forest!.Value)}.",
        EventKind.PlaceLearned or EventKind.PlaceFading or EventKind.PlaceForgotten => DescribePlace(colony, gameEvent),
        EventKind.NodeDepleted when gameEvent.Node == NodeKind.Tree => "Uma árvore caiu e deixou um toco.",
        EventKind.NodeDepleted => $"Esgotado por enquanto: {Name(gameEvent.Node!.Value).ToLowerInvariant()}.",
        _ => gameEvent.Kind.ToString(),
    };

    /// <summary>A situação do dilema; as opções vêm nos botões.</summary>
    public static string Describe(DilemmaKind dilemma, Colony colony) => dilemma switch
    {
        DilemmaKind.WinterFood =>
            $"É inverno, e quase nenhuma fruta cresce até a primavera. Há {colony.Stock[ResourceKind.Food]} de comida no estoque. " +
            $"Só com ele, comer bem até lá pede cerca de {colony.FoodToEndOfWinter}.\n\nRepartir: todos comem bem menos, mas descansam mal e param mais vezes.\n" +
            "Comer bem: todos trabalham com força, e a comida acaba mais depressa.\n\nO que o grupo faz?",
        DilemmaKind.NewResident when colony.Applicant is { } visitor => DescribeApplicant(visitor, colony),
        DilemmaKind.Provisions => DescribeProvisions(colony),
        DilemmaKind.Theft => DescribeTheft(colony),
        DilemmaKind.Forest =>
            $"De cada cem árvores da ilha, {colony.CutForestPercent} já estão ralas ou no toco. Quem conhece a mata está preocupado.\n\n" +
            $"Deixar a mata descansar: por {colony.Rules.Community.ForestDays} dias a madeira rende " +
            $"{100 - colony.Rules.Community.SpareWoodPercent}% a menos, e as árvores continuam crescendo.\n" +
            $"Seguir derrubando: a madeira rende {colony.Rules.Community.CutWoodPercent - 100}% a mais pelos mesmos dias, mas nenhuma " +
            "muda cresce, e a mata pelada entristece o grupo.\n\nO que você decide?",
        DilemmaKind.Rhythm =>
            $"O outono começou, e em {colony.Rules.DaysPerSeason} dias chega o inverno. Uns querem trabalhar sem parar até lá; outros dizem " +
            "que ninguém aguenta assim.\n\n" +
            $"Apertar o ritmo: tudo rende {colony.Rules.Community.PushWorkPercent - 100}% a mais por {colony.Rules.Community.RhythmDays} dias, " +
            "e todos ficam mais tensos.\n" +
            "Manter as folgas: o trabalho segue como está, e o grupo ganha confiança em você.\n\nO que você decide?",
        DilemmaKind.Request when colony.Request is { } request => DescribeRequest(request, colony),
        DilemmaKind.BadNews => DescribeBadNews(colony),
        DilemmaKind.Adoption when colony.ChildToAdopt is { } child => DescribeAdoptionChoice(child, colony),
        _ =>
            $"Dois náufragos chegaram à praia, famintos e feridos. Há {colony.Stock[ResourceKind.Food]} de comida no estoque.\n\n" +
            "Acolher: são mais dois para trabalhar, e mais duas bocas no inverno.\n" +
            $"Dar comida: eles recebem {colony.Rules.Dilemmas.FoodGift} de comida e seguem viagem.\n" +
            "Mandar embora: nada muda no estoque, mas o grupo vai se lembrar.\n\nO que você decide?",
    };

    private static string DescribeTheft(Colony colony)
    {
        var rule = colony.Rules.Community;
        var thief = colony.Thief;
        var worry = thief is null ? null : colony.MoodFactorsOf(thief).FirstOrDefault(f => f.Amount > 0);
        return $"Sumiram {rule.FoodStolen} de comida, e {thief?.Name ?? "alguém"} foi quem pegou. " +
            (worry is null ? "" : $"O que mais pesa nos seus dias: {LowerFirst(Describe(worry, colony))}.") + "\n\n" +
            "Punir na frente de todos: o grupo vê justiça, e quem roubou se afasta de você e guarda a mágoa.\n" +
            "Perdoar: quem roubou não esquece o gesto, e os outros acham injusto.\n" +
            $"Abrir o estoque: todos comem à vontade hoje. Custa {colony.SharedFoodCost} de comida e agrada a todos.\n\nO que você decide?";
    }

    private static string DescribeRequest(Promise request, Colony colony)
    {
        var who = colony.FindPerson(request.PersonId)!;
        var why = request.Kind switch
        {
            PromiseKind.FoodStore => $"\"Durmo contando o que há no estoque.\" Hoje são {colony.ProgressOf(request)} de comida.",
            PromiseKind.Repairs => "\"Está tudo caindo aos pedaços, e só a gente vê.\"",
            PromiseKind.Coats => $"\"O inverno não espera.\" Só {colony.ProgressOf(request)} de {request.Target} têm roupa de pele.",
            PromiseKind.Circle => "\"Aqui só se trabalha. Falta um lugar para sentar e conversar.\"",
            PromiseKind.Torches => "\"De noite escuto os lobos perto dos bichos.\" Há cercado fora da luz.",
            _ => "\"Faz tempo que ninguém ri por aqui. Uma festa faria bem.\"",
        };
        return $"{who.Name} quer a sua palavra: {Vow(request.Kind, request.Target)}, até o fim do dia {request.LastDay}.\n{why}\n\n" +
            $"{HowTo(request.Kind, colony)}\n\n" +
            "Prometer: cumprir aumenta a confiança de todos. Quebrar custa caro, e a pessoa nunca esquece.\n" +
            "Dizer que não dá: decepciona um pouco, mas só a quem pediu.";
    }

    /// <summary>O que foi prometido, para completar uma frase.</summary>
    private static string Vow(PromiseKind promise, int target = 0) => promise switch
    {
        PromiseKind.FoodStore => target > 0 ? $"guardar {target} de comida" : "encher o estoque de comida",
        PromiseKind.Repairs => "consertar o que está gasto",
        PromiseKind.Coats => "roupa de pele para todos",
        PromiseKind.Circle => "construir a roda de conversa",
        PromiseKind.Torches => "iluminar os cercados com tochas",
        _ => "fazer uma festa",
    };

    private static string HowTo(PromiseKind promise, Colony colony) => promise switch
    {
        PromiseKind.FoodStore => "Para cumprir: aumente Comida em Prioridades.",
        PromiseKind.Repairs => $"Para cumprir: aumente Obras em Prioridades e guarde madeira. O conserto de uma barraca usa {colony.Rules.Upkeep.WoodCost}; o de uma casa pede mais, e pedra.",
        PromiseKind.Coats => "Para cumprir: aumente Peles e Obras em Prioridades. A roupa é costurada quando há duas peles.",
        PromiseKind.Circle => "Para cumprir: marque a roda de conversa em Construir.",
        PromiseKind.Torches => "Para cumprir: marque uma tocha perto do cercado.",
        _ => $"Para cumprir: use o botão Fazer uma festa, em Prioridades. Custa {colony.FeastCost} de comida.",
    };

    public static string TrustIntro(Colony colony) =>
        "Já são mais de vinte dias de escolhas suas, e as pessoas se lembram delas.\n\n" +
        TrustLesson(colony);

    private static string TrustLesson(Colony colony) =>
        "Cada morador tem uma confiança em você, de 0 a 100. Quem vive bem confia um pouco mais a cada dia. Com " +
        $"{colony.Rules.Trust.TrustsFrom} ou mais, a pessoa rende melhor. Com {colony.Rules.Trust.DistrustsBelow} ou menos, ela ignora as suas " +
        "prioridades e faz o que acha certo.\n\n" +
        "De tempos em tempos alguém vai pedir a sua palavra. Prometa só o que puder cumprir.\n\n" +
        "Tudo o que marca este lugar fica na Crônica. Clique no rosto de alguém para ver o que essa pessoa lembra e para acompanhar a vida dela.";

    public static string RootedText(Colony colony) =>
        $"{Date(colony.Rules, colony.Time.Day)}. Vocês chegaram em quatro, de um naufrágio. Hoje são {colony.People.Count(p => p.IsAlive)}.\n\n" +
        "Há bichos no cercado, luz na noite e gente que confia em você. O acampamento de náufragos criou raízes.\n\n" +
        "As metas do assentamento estão cumpridas. A vida segue, e a crônica também.";

    /// <summary>A confiança da pessoa no fundador e o efeito dela.</summary>
    public static string Trust(Colony colony, Person person) => $"Confiança em você: {person.Trust}. " + (colony.Distrusts(person)
        ? "Ignora as suas prioridades."
        : colony.Trusts(person) ? $"Rende {colony.Rules.Trust.TrustedWorkPercent - 100}% a mais."
        : "Segue as suas prioridades.");

    public static string Name(MilestoneKind milestone) => milestone switch
    {
        MilestoneKind.FirstWinter => "atravessar o primeiro inverno",
        MilestoneKind.FirstCouple => "ver nascer o primeiro casal",
        MilestoneKind.Herds => "criar um casal de galinhas e um de porcos",
        MilestoneKind.SafeNights => "ter três tochas acesas na mesma noite",
        MilestoneKind.WordKept => "cumprir duas promessas",
        MilestoneKind.Trusted => "ganhar a confiança do grupo",
        MilestoneKind.FullHouse => "chegar a doze moradores",
        _ => milestone.ToString(),
    };

    /// <summary>Um fato da crônica, escrito a partir do que foi guardado.</summary>
    public static string Describe(ChronicleEntry entry, Colony colony)
    {
        var who = NameOf(colony, entry.PersonId);
        return entry.Kind switch
        {
            ChronicleKind.StoryTold => $"Junto do fogo, {who} contou de onde veio.",
            ChronicleKind.WishGranted => $"{who} viu o seu desejo se cumprir: {Name(colony.WishOf(colony.FindPerson(entry.PersonId!.Value)!)!)}.",
            ChronicleKind.Arrival => colony.Wreck is null ? "Quatro sobreviventes chegaram à ilha." : $"O {BoatName} naufragou, e quatro sobreviventes chegaram à ilha.",
            ChronicleKind.SettlementFounded => "O acampamento virou um assentamento.",
            ChronicleKind.Joined => $"{who} passou a morar aqui.",
            ChronicleKind.Left when Ending.IsRescue(colony, entry) => $"Um barco levou {who} para longe da ilha.",
            ChronicleKind.Left => entry.OtherId is null ? $"{who} foi embora no barco." : $"{who} foi embora com {NameOf(colony, entry.OtherId)}.",
            ChronicleKind.Died => $"{who} morreu" + (entry.Goal is { } work ? $" {AccidentAt(work)}." : entry.Cause is { } cause ? $" de {Name(cause).ToLowerInvariant()}." : $" de velhice, aos {colony.AgeOf(colony.FindPerson(entry.PersonId!.Value)!)} anos."),
            ChronicleKind.WorkerHurt => $"{who} se feriu gravemente no serviço de {Doing(entry.Goal!.Value)}.",
            ChronicleKind.Friends => $"{who} e {NameOf(colony, entry.OtherId)} fizeram amizade.",
            ChronicleKind.Couple => $"{who} e {NameOf(colony, entry.OtherId)} viraram um casal.",
            ChronicleKind.HomeRaised => DescribeHomeRaised(entry.PersonId, entry.OtherId, entry.Stage ?? HomeStage.House, BuildersOf(colony, entry.BuildingId, entry.Stage), colony),
            ChronicleKind.HomeShared => $"{Dwellers(colony, entry.PersonId, entry.OtherId)} passaram a morar juntos.",
            ChronicleKind.Rivals => $"{who} e {NameOf(colony, entry.OtherId)} brigaram e não se falam.{GrievanceNote(entry.Grievance, colony)}",
            ChronicleKind.FirstBuilding => entry.Building switch
            {
                { } kind when IsFeminine(kind) => $"Ficou pronta a primeira {Name(kind).ToLowerInvariant()}.",
                { } kind => $"Ficou pronto o primeiro {Name(kind).ToLowerInvariant()}.",
                _ => "Ficou pronta uma construção.",
            },
            ChronicleKind.Choice => Describe(new GameEvent(EventKind.DecisionMade, entry.Minute, Choice: entry.Choice), colony),
            ChronicleKind.PromiseMade => $"{LeaderAt(colony, entry.Minute)} deu a palavra a {who}: {Vow(entry.Promise!.Value)}.",
            ChronicleKind.PromiseKept => $"{LeaderAt(colony, entry.Minute)} cumpriu o que prometeu a {who}: {Vow(entry.Promise!.Value)}.",
            ChronicleKind.PromiseBroken => $"{LeaderAt(colony, entry.Minute)} não cumpriu o que prometeu a {who}: {Vow(entry.Promise!.Value)}.",
            ChronicleKind.PromiseRefused => $"{who} fez um pedido, e a resposta foi não: {Vow(entry.Promise!.Value)}.",
            ChronicleKind.WinterEndured => "O inverno acabou, e o grupo continuava de pé.",
            ChronicleKind.FirstTamed => entry.Animal == AnimalKind.Hen ? "A primeira galinha entrou no cercado." : "O primeiro porco entrou no cercado.",
            ChronicleKind.Theft => $"{who} pegou comida escondido.",
            ChronicleKind.Feast => "Houve festa na roda de conversa.",
            ChronicleKind.Born when colony.FindPerson(entry.PersonId!.Value) is { } child => DescribeBirth(child, colony),
            ChronicleKind.Adopted when colony.FindPerson(entry.PersonId!.Value) is { } child => DescribeAdoption(child, child.ParentIds.Count == 0, colony),
            ChronicleKind.ChildShownPlace => DescribeOuting(entry.PersonId, entry.OtherId, entry.Place, colony),
            ChronicleKind.StreetNamed => DescribeStreet(entry.PersonId, colony),
            ChronicleKind.Wedding => $"{who} e {NameOf(colony, entry.OtherId)} se casaram.",
            ChronicleKind.HeirNamed => $"{who} foi anunciado para continuar a gestão.",
            ChronicleKind.TradeStarted => DescribeTradeStart(colony, entry.PersonId, entry.OtherId, entry.Goal!.Value),
            ChronicleKind.TradeLearned => DescribeTradeLesson(colony, entry.PersonId, entry.OtherId, entry.Goal!.Value),
            ChronicleKind.TradeMastered => $"{who} virou mestre no ofício {TradeOf(entry.Goal!.Value)}.",
            ChronicleKind.BusinessOpened => $"{who} abriu um negócio: {BusinessIn(colony, entry.BusinessId)}.",
            ChronicleKind.BusinessInherited => $"{who} assumiu o negócio que era de {NameOf(colony, entry.OtherId)}: {BusinessIn(colony, entry.BusinessId)}.",
            ChronicleKind.BusinessClosed => $"Fechou um negócio de {who}: {BusinessIn(colony, entry.BusinessId)}.",
            ChronicleKind.BankOpened => $"{who} abriu um banco.",
            ChronicleKind.LoanLost => $"{who} não conseguiu pagar o que devia ao banco de {NameOf(colony, entry.OtherId)}.",
            ChronicleKind.BankInherited => $"{who} passou a cuidar do banco que era de {NameOf(colony, entry.OtherId)}.",
            ChronicleKind.BankClosed => $"O banco de {who} fechou.",
            ChronicleKind.FirstSowing => $"{who} pôs a primeira semente na terra da ilha. Era o que sobrara do {BoatName}.",
            ChronicleKind.FirstHarvest => "A vila colheu o que plantou, pela primeira vez.",
            ChronicleKind.CropLost => "O inverno chegou antes da colheita, e a lavoura se perdeu.",
            ChronicleKind.FirstSeedling => "A primeira muda nasceu perto de um toco.",
            ChronicleKind.ForestNamed => $"{WhyNamed(entry.Forest!.Value)}.",
            ChronicleKind.PlaceKnown => Learned(colony, entry.PersonId, entry.Place, entry.Minute),
            ChronicleKind.PlaceForgotten => Forgotten(who, PlaceIn(colony, entry.Place)),
            ChronicleKind.ForestFallow => "Uma mata foi deixada em pousio, para descansar da coleta.",
            ChronicleKind.ForestDegraded => "Uma mata ficou rala de tanto corte.",
            ChronicleKind.ForestRecovered => "Uma mata se recuperou do corte.",
            ChronicleKind.FirstSale => DescribeFirstSale(colony, entry.PersonId, entry.OtherId, null),
            ChronicleKind.LeaderChanged => DescribeChange(colony, entry.PersonId, entry.OtherId, entry.Succession),
            ChronicleKind.Milestone => $"Meta alcançada: {Name(entry.Milestone!.Value)}.",
            _ => entry.Kind.ToString(),
        };
    }

    private static string DescribeApplicant(Person visitor, Colony colony)
    {
        var liked = colony.VisitFactorsOf(visitor).Where(f => f.Amount > 0).Take(3).Select(f => Describe(f, colony)).ToList();
        var talent = colony.TalentOf(visitor) is { } skill ? $"Destaca-se por {Talent(skill)}." : "Faz um pouco de tudo.";
        return $"{visitor.Name}, {colony.AgeOf(visitor)} anos, quer morar aqui.\n{colony.StoryOf(visitor)}\n\n" +
            $"Do que gostou: {string.Join(", ", liked.Select(LowerFirst))}.\n{talent}\n\n" +
            "Aceitar: são mais duas mãos no trabalho, mais uma boca no inverno e mais alguém para se dar bem ou mal com os outros.\n" +
            "Recusar: a vida segue como está, e quem fez amizade vai sentir falta.\n\nO que você decide?";
    }

    public static string Name(DilemmaChoice choice) => choice switch
    {
        DilemmaChoice.Ration => "Repartir a comida",
        DilemmaChoice.EatWell => "Comer bem",
        DilemmaChoice.ShareProvisions => "Comer bem hoje",
        DilemmaChoice.SaveProvisions => "Poupar",
        DilemmaChoice.Welcome => "Acolher",
        DilemmaChoice.GiveFood => "Dar comida",
        DilemmaChoice.Refuse => "Mandar embora",
        DilemmaChoice.AcceptVisitor => "Aceitar",
        DilemmaChoice.DeclineVisitor => "Recusar",
        DilemmaChoice.Punish => "Punir",
        DilemmaChoice.Forgive => "Perdoar",
        DilemmaChoice.OpenStore => "Abrir o estoque",
        DilemmaChoice.SpareForest => "Deixar a mata descansar",
        DilemmaChoice.CutForest => "Seguir derrubando",
        DilemmaChoice.PushHarder => "Apertar o ritmo",
        DilemmaChoice.KeepRest => "Manter as folgas",
        DilemmaChoice.MakePromise => "Prometer",
        DilemmaChoice.LetItOut => "Deixar sair",
        DilemmaChoice.HoldItBack => "Pedir para tirar",
        DilemmaChoice.Adopt => "Adotar",
        DilemmaChoice.DeclineAdoption => "Agora não",
        DilemmaChoice.DeclinePromise => "Dizer que não dá",
        _ => choice.ToString(),
    };

    /// <summary>Título e instrução do passo que o jogo está ensinando.</summary>
    public static (string Title, string HowTo) Describe(Objective objective, bool isSettlement = false)
    {
        var (title, howTo) = Describe(objective);
        return isSettlement ? (title, WithPriorities(howTo)) : (title, howTo);
    }

    /// <summary>No assentamento não há tarefa por pessoa: a instrução passa a falar das prioridades.</summary>
    private static string WithPriorities(string howTo) =>
        Regex.Replace(howTo, @"(?<verb>[Ee])scolha a tarefa (?<task>\w+) para (alguém|mais de uma pessoa)", match =>
        {
            var goal = match.Groups["task"].Value switch
            {
                "Construir" => "Obras",
                "Pescar" or "Caçar" => "Comida",
                var task => task,
            };
            return $"{(match.Groups["verb"].Value == "E" ? "A" : "a")}umente {goal} em Trabalho, na página Prioridades";
        });

    private static (string Title, string HowTo) Describe(Objective objective) => objective.Kind switch
    {
        ObjectiveKind.GetWater => (
            "Garanta água",
            "Clique no lago para o fundador coletar. Para não precisar cuidar disso sempre, escolha a tarefa Água " +
            "para alguém no painel do grupo."),
        ObjectiveKind.GetFood => (
            "Garanta comida",
            "Escolha a tarefa Comida para alguém no painel do grupo, ou clique em um arbusto com frutas."),
        ObjectiveKind.ExploreIsland => ("Conheça o restante da ilha", "Comida e lenha estão encaminhadas. Escolha um rumo e caminhe com o fundador: descubra novas áreas, observe a costa e procure recursos e sinais que ainda não entraram no conhecimento da comunidade."),
        ObjectiveKind.LookAround => (
            $"Conheça o entorno: {objective.Progress} de {objective.Target}",
            $"Clique no chão para andar; {KeyBindings.NameOfMoves()} levam a câmera. Procure água, árvores, frutas e sinais de perigo antes de escolher onde ficar. " +
            "A ilha está coberta de neblina e aparece por onde alguém passa. Se já gostou de um lugar, escolha agora mesmo, em Construir, embaixo."),
        ObjectiveKind.ChooseCamp => (
            "Escolha o lugar do acampamento",
            "Em Construir, clique em Escolher o lugar do acampamento e passe o mouse pelo chão: o jogo diz a que distância ficam a água, " +
            "a mata e os perigos. A seta mostra um bom lugar, mas a escolha é sua, e só se faz uma vez."),
        ObjectiveKind.Unload => (
            $"Levem os pertences: {objective.Progress} de {objective.Target}",
            "Cada um leva ao acampamento o que trouxe do barco: água em barris e comida em cestos."),
        ObjectiveKind.WoodForTent => (
            $"Juntem madeira para a barraca: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore para o fundador ajudar. Quem está sem tarefa já vai buscar madeira."),
        ObjectiveKind.WoodForFire => (
            $"Junte lenha para a fogueira: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore, ou espere quem está sem tarefa trazer."),
        ObjectiveKind.LightFire => (
            objective.Progress > 0 ? $"Acenda a fogueira: {Percent(objective)}%" : "Acenda a fogueira",
            "Em Construir, clique em Acender a fogueira, ou na marca do acampamento. Ela dá luz e calor a quem ficar sem teto."),
        ObjectiveKind.ShelterAll => (
            $"Um teto para cada um: {objective.Progress} de {objective.Target}",
            "Quem está sem tarefa monta a própria barraca antes de escurecer. Quem recebe uma tarefa agora só cuida da barraca depois das 15h."),
        ObjectiveKind.SpendFirstNight => (
            "Passe a primeira noite",
            "Ao escurecer, clique na sua barraca para o fundador dormir. De manhã, você vê como cada um passou a noite. " +
            $"As teclas {KeyBindings.NameOf("time_fast")} e {KeyBindings.NameOf("time_fastest")} aceleram o tempo."),
        ObjectiveKind.PlaceTent => (
            "Escolha onde montar a barraca",
            "Embaixo, em Construir, escolha Sua barraca e clique em um lugar livre no chão, perto do acampamento."),
        ObjectiveKind.FinishTent => (
            $"Montem a barraca: {Percent(objective)}%",
            "O material vai nas mãos, da pilha até a obra, enquanto alguém prepara o chão. Clique na obra para o fundador ajudar."),
        ObjectiveKind.WoodForWarehouse => (
            $"Junte madeira para o armazém: {objective.Progress} de {objective.Target}",
            "O armazém central guarda mais do que o acampamento. Clique em uma árvore, ou escolha a tarefa Madeira " +
            "para alguém."),
        ObjectiveKind.PlaceWarehouse => (
            "Construa o armazém central",
            "Embaixo, em Construir, escolha Armazém central e clique em um lugar livre no chão."),
        ObjectiveKind.FinishWarehouse => (
            $"Termine o armazém: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém. No fim do dia, o grupo ajuda."),
        ObjectiveKind.WarmUp => (
            "Aqueça o fundador",
            "O frio pegou. Clique na sua barraca para ele entrar e se aquecer."),
        ObjectiveKind.SetPriorities => (
            "Diga o que vem primeiro",
            "Agora cada morador escolhe o próprio trabalho. Embaixo, em Trabalho, abra Prioridades e aumente o que você quer adiantar: " +
            "comida para o próximo inverno, madeira para obras ou pedra para ferramentas."),
        ObjectiveKind.ReachMilestone => (
            $"Próxima conquista: {Name(objective.Milestone!.Value)}" + (objective.Target > 0 ? $" ({objective.Progress} de {objective.Target})" : ""),
            HowTo(objective.Milestone.Value)),
        ObjectiveKind.StoreFoodForWinter => (
            $"Guarde comida para o inverno: {objective.Progress} de {objective.Target}",
            "No inverno quase nenhuma fruta cresce. Escolha a tarefa Comida para mais de uma pessoa enquanto é outono. " +
            "Pescar também ajuda."),
        ObjectiveKind.StoreWoodForWinter => (
            $"Guarde lenha para o inverno: {objective.Progress} de {objective.Target}",
            "No frio a fogueira gasta o dobro, e são as brasas dela que aquecem as barracas. Escolha a tarefa Madeira " +
            "para mais de uma pessoa."),
        ObjectiveKind.GetStone => (
            $"Junte pedra para uma ferramenta: {objective.Progress} de {objective.Target}",
            "Clique em uma pedra na beira das rochas, ou escolha a tarefa Pedra para alguém."),
        ObjectiveKind.WoodForBucket => (
            $"Junte madeira para um balde: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.CraftBucket => (
            "Faça a primeira ferramenta: um balde",
            "Embaixo, em Trabalho, abra Ferramentas e escolha Balde. Com ele a água rende o dobro."),
        ObjectiveKind.CraftAxe => (
            "Faça um machado novo",
            "Embaixo, em Trabalho, abra Ferramentas e escolha Machado. Com ele a madeira rende o dobro."),
        ObjectiveKind.FinishCraft => (
            $"Termine a ferramenta: {Percent(objective)}%",
            "Clique no lugar da fabricação e, na bancada, em Trabalhar na peça. No fim do dia, o grupo ajuda."),
        ObjectiveKind.StoneForWorkbench => (
            $"Junte pedra para a bancada: {objective.Progress} de {objective.Target}",
            "Na bancada o grupo faz ferramentas melhores, como a vara de pesca. Clique em uma pedra, ou escolha a " +
            "tarefa Pedra para alguém."),
        ObjectiveKind.WoodForWorkbench => (
            $"Junte madeira para a bancada: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceWorkbench => (
            "Construa a bancada",
            "Embaixo, em Construir, escolha Bancada e clique em um lugar livre no chão."),
        ObjectiveKind.FinishWorkbench => (
            $"Termine a bancada: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém."),
        ObjectiveKind.WoodForBenches => (
            $"Junte madeira para a roda de conversa: {objective.Progress} de {objective.Target}",
            "Com bancos e uma mesa, o tempo livre descansa mais. Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceBenches => (
            "Faça uma roda de conversa",
            "Embaixo, em Construir, escolha Roda de conversa e clique em um lugar livre no chão, com espaço em volta."),
        ObjectiveKind.FinishBenches => (
            $"Termine a roda de conversa: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém."),
        ObjectiveKind.WoodForHenHouse => (
            $"Junte madeira para o galinheiro: {objective.Progress} de {objective.Target}",
            "Galinhas dão ovos todo dia. Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceHenHouse => (
            "Construa o galinheiro",
            "Embaixo, em Construir, escolha Galinheiro e clique em um lugar livre perto da fogueira. Ele ocupa quatro quadrados."),
        ObjectiveKind.FinishHenHouse => (
            $"Termine o galinheiro: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém. Depois o grupo vai atrás das galinhas."),
        ObjectiveKind.WoodForPigPen => (
            $"Junte madeira para o chiqueiro: {objective.Progress} de {objective.Target}",
            "Um javali pego vivo vira porco de criação: come mais que as galinhas, mas dá muita carne e couro. Clique em uma " +
            "árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlacePigPen => (
            "Construa o chiqueiro",
            "Embaixo, em Construir, escolha Chiqueiro e clique em um lugar livre perto da fogueira. Ele ocupa quatro quadrados."),
        ObjectiveKind.FinishPigPen => (
            $"Termine o chiqueiro: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém. Depois o grupo pega um casal de javalis."),
        ObjectiveKind.WoodForField => (
            $"Junte madeira para a lavoura: {objective.Progress} de {objective.Target}",
            "Semeado na primavera, o milho é colhido no outono e reforça o inverno. Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceField => (
            "Marque o lugar da lavoura",
            "Embaixo, em Construir, escolha Lavoura e clique em um lugar livre no chão. Ela ocupa quatro quadrados e precisa ser semeada na primavera."),
        ObjectiveKind.FinishField => (
            $"Termine a cerca da lavoura: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém. Depois o grupo revira a terra e semeia."),
        ObjectiveKind.WoodForTorch => (
            $"Junte madeira para uma tocha: {objective.Progress} de {objective.Target}",
            "Há bichos fora da luz, e os lobos chegam até eles. Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceTorch => (
            "Ilumine o cercado",
            "Os lobos temem a luz. Embaixo, em Construir, escolha Tocha e clique em um lugar livre junto do cercado."),
        ObjectiveKind.FinishTorch => (
            $"Termine a tocha: {Percent(objective)}%",
            "Clique na obra. A tocha acende ao anoitecer e queima uma madeira por noite."),
        ObjectiveKind.WoodForMarket => (
            $"Junte madeira para a banca: {objective.Progress} de {objective.Target}",
            "As casas já vivem de coisas diferentes. Em uma banca, elas podem trocar o que sobra pelo que falta. O grupo busca a madeira."),
        ObjectiveKind.PlaceMarket => (
            "Construa a banca de trocas",
            "Embaixo, em Construir, escolha Banca de trocas e clique em um lugar livre perto das barracas."),
        ObjectiveKind.FinishMarket => (
            $"Termine a banca: {Percent(objective)}%",
            "Clique na obra ou aumente Obras em Prioridades. Quando ela abrir, as moedas do barco serão divididas."),
        ObjectiveKind.WoodForBoard => (
            $"Junte madeira para um mural: {objective.Progress} de {objective.Target}",
            "Muita coisa acontece sem que todos saibam. Em um mural, alguém do grupo pode escrever as notícias. O grupo busca a madeira."),
        ObjectiveKind.PlaceBoard => (
            "Construa o mural",
            "Embaixo, em Construir, escolha Mural e clique em um lugar por onde as pessoas passam, com chão livre na frente."),
        ObjectiveKind.FinishBoard => (
            $"Termine o mural: {Percent(objective)}%",
            "Clique na obra ou aumente Obras em Prioridades. A primeira folha sai em uma das manhãs seguintes."),
        ObjectiveKind.AnswerProposal => (
            $"Alguém quer falar de uma obra: {LowerFirst(Name(objective.Building!.Value))}",
            "Ouça e decida. Com um sim, o grupo cuida dela do começo ao fim."),
        ObjectiveKind.GroupGathers => (
            $"O grupo junta material para a obra: {objective.Progress} de {objective.Target}",
            $"{Name(objective.Building!.Value)}. Não é preciso mandar ninguém. Você pode ajudar com madeira ou pedra."),
        ObjectiveKind.PlaceProposed => (
            $"Escolha o lugar: {LowerFirst(Name(objective.Building!.Value))}",
            "O material está junto. Embaixo, em Construir, clique na obra acesa e depois no lugar que preferir."),
        ObjectiveKind.GroupBuilds => (
            $"O grupo ergue a obra: {Percent(objective)}%",
            $"{Name(objective.Building!.Value)}. Não é preciso mandar ninguém. Para ajudar, clique na obra."),
        ObjectiveKind.ChangeTask => (
            objective.Target == 1 ? "Mude a tarefa de alguém" : $"Mude a tarefa de {objective.Target} pessoas",
            "O que elas buscam já enche o estoque. Embaixo, em Moradores, escolha outra tarefa, como Madeira ou Pedra."),
        ObjectiveKind.CraftRod => (
            "Faça uma vara de pesca",
            "Embaixo, em Trabalho, abra Ferramentas e escolha Vara de pesca. O peixe ajuda quando faltam frutas."),
        ObjectiveKind.GetFirewood => (
            $"Guarde lenha para a noite: {objective.Progress} de {objective.Target}",
            "A fogueira acesa afasta os lobos. Escolha a tarefa Madeira para alguém, ou clique em uma árvore."),
        ObjectiveKind.CraftSpear => (
            "Faça uma lança",
            "Embaixo, em Trabalho, abra Ferramentas e escolha Lança. Ela serve para caçar e ajuda contra os lobos."),
        ObjectiveKind.GoHunting => (
            "Cace para ter carne e peles",
            "Escolha a tarefa Caçar para alguém, ou clique em um animal. Não cace todos: eles precisam se reproduzir."),
        ObjectiveKind.CraftCoat => (
            $"Vista o grupo: {objective.Progress} de {objective.Target}",
            "Embaixo, em Trabalho, abra Ferramentas e escolha Roupa de pele. Quem a veste sente bem menos frio."),
        ObjectiveKind.GoFishing => (
            "Pesque na praia",
            "Escolha a tarefa Pescar para alguém, ou clique em um cardume perto da praia."),
        _ => (objective.Kind.ToString(), ""),
    };

    /// <summary>A ordem foi ouvida, mas o trabalho espera o fôlego.</summary>
    public static string Winded(Person person) => $"{person.Name} está sem fôlego: descansa um pouco e começa em seguida.";

    /// <summary>Explica por que um comando foi recusado; nulo quando deu certo.</summary>
    public static string? Describe(CommandResult result) => result switch
    {
        CommandResult.Ok => null,
        CommandResult.GameOver => "A partida terminou.",
        CommandResult.NotAvailableYet => "Ainda não disponível.",
        CommandResult.InvalidPlace => "Não dá para construir aqui.",
        CommandResult.NeedsRoom => "A roda de conversa precisa de chão livre em toda a volta, sem encostar no armazém nem nas pilhas dele.",
        CommandResult.NeedsCounter => "O balcão da banca precisa de chão livre na frente, longe das pilhas do armazém.",
        CommandResult.NeedsCampRoom => "Aqui não há espaço em volta para as barracas de todos.",
        CommandResult.NotExplored => "Ninguém daqui viu este lugar ainda. Mande alguém até perto dele primeiro.",
        CommandResult.ChooseCampFirst => "Antes, escolha o lugar do acampamento, em Construir, embaixo.",
        CommandResult.NeedsYard => "A oficina precisa de chão livre na frente e do lado, onde o serviço é feito.",
        CommandResult.NoSeat => "Os bancos da roda estão todos ocupados.",
        CommandResult.NeedsMarket => "Antes é preciso ter a banca, onde o negócio vende.",
        CommandResult.NeedsGate => "Precisa de chão livre diante da porteira.",
        CommandResult.NeedsPen => "Precisa de um cercado pronto com lugar.",
        CommandResult.NoAnimals => "Não há bicho para criar por perto agora.",
        CommandResult.AlreadyTended => "Estes bichos já foram tratados hoje.",
        CommandResult.AlreadyFarmed => "A lavoura já teve o cuidado de hoje.",
        CommandResult.WaitsForSpring => "A terra só recebe semente na primavera ou no começo do verão.",
        CommandResult.NotEnoughWater => "Falta água no estoque para regar.",
        CommandResult.NoRoom => "O estoque de comida está cheio.",
        CommandResult.NotEnoughWood => "Falta madeira no estoque.",
        CommandResult.NotEnoughStone => "Falta pedra no estoque.",
        CommandResult.NeedsCare => "Antes, a moradia precisa estar ajeitada e sem goteira.",
        CommandResult.NeedsWorkbench => "Precisa da bancada.",
        CommandResult.EndangersSpecies => "Restam poucos desta espécie.",
        CommandResult.NeedsWeapon => "O grupo não tem arma compatível com os animais da ilha. A faca só serve para coelhos.",
        CommandResult.NotEnoughFood => "Falta comida no estoque.",
        CommandResult.NotEnoughHide => "Falta pele no estoque.",
        CommandResult.NeedsCircle => "A festa precisa da roda de conversa pronta.",
        CommandResult.TooLate => "Já é noite. Espere amanhecer.",
        CommandResult.EnoughAlready => "Já há o bastante por enquanto.",
        CommandResult.NeedsTool => "Precisa de uma vara ou rede de pesca livre.",
        CommandResult.QueueFull => "Já há três ferramentas na fila. Termine uma primeiro.",
        CommandResult.Unreachable => "Não há caminho até lá.",
        CommandResult.NeedsFront => "O mural precisa de chão livre na frente, para quem lê.",
        CommandResult.NothingToRead => "Ainda não há folha no mural.",
        CommandResult.MarketFull => "A banca já está cheia disso.",
        CommandResult.NothingToTrade => "Traga comida ou madeira para vender, ou volte com fome para comprar uma refeição.",
        CommandResult.BankClosed => "O banco está fechado agora.",
        CommandResult.VaultEmpty => "O cofre está vazio: as moedas estão emprestadas.",
        CommandResult.NotEnoughCoins => "Faltam moedas na sua casa.",
        CommandResult.NothingToDo => "Não há nada para coletar aqui agora.",
        CommandResult.AlreadyBuilt => "O grupo já tem essa construção.",
        CommandResult.NotYours => "Isto é de outra casa.",
        CommandResult.ChoosesAlone => "Agora cada um escolhe o próprio trabalho. Use Prioridades, em Trabalho.",
        CommandResult.InvalidTarget => "Alvo inválido.",
        CommandResult.NeedsFriendship => "Falta amizade entre vocês. Passe mais tempo por perto, na roda de conversa.",
        CommandResult.SameFamily => "Vocês são da mesma família.",
        CommandResult.AgesDoNotMatch => "A idade de vocês não combina.",
        CommandResult.AlreadyPaired => "Um dos dois já tem um par.",
        CommandResult.TooYoung => "Ainda é criança.",
        _ => result.ToString(),
    };

    /// <summary>O que se perde ao caçar ou pegar um dos últimos de uma espécie.</summary>
    public static string LastOfSpecies(Colony colony, AnimalKind kind, bool isHunt)
    {
        var name = Name(kind).ToLowerInvariant();
        var plural = kind == AnimalKind.Boar ? "javalis" : "coelhos";
        var loss = isHunt ? $"não haverá mais carne nem pele de {name} na ilha" : $"não haverá mais {plural} soltos na ilha";
        if (colony.WildCountOf(kind) <= 1)
        {
            return $"ESTE É O ÚLTIMO {name.ToUpperInvariant()} DA ILHA\n\nSem ele, a espécie acaba aqui, e {loss}. Isso não se desfaz.";
        }

        // Javalis não formam casal fixo, e deixá-los em paz não garante filhotes.
        return kind == AnimalKind.Boar
            ? $"RESTAM SÓ DOIS {plural.ToUpperInvariant()}\n\nTirar um deles acaba com a chance de filhotes na ilha, e quando o outro se for {loss}. "
                + "Deixá-los em paz permite que o grupo se recupere, sem garantia."
            : $"RESTAM SÓ DOIS {plural.ToUpperInvariant()}\n\nSem um casal não nascem filhotes. Se você tirar um deles, a espécie acaba com o outro, e {loss}. "
                + "Deixando os dois em paz, eles voltam a se multiplicar.";
    }

    /// <summary>Como chegar a cada conquista do assentamento.</summary>
    private static string HowTo(MilestoneKind milestone) => milestone switch
    {
        MilestoneKind.Trusted => "A confiança sobe quando ninguém passa falta, quando você cumpre o que promete e nas festas. Abra um morador para ver o que ele pensa.",
        MilestoneKind.Herds => "Com o galinheiro e o chiqueiro prontos, clique em uma galinha ou em um javali solto para pegar. Um casal de cada já basta.",
        MilestoneKind.SafeNights => "Construa tochas em volta das casas e dos cercados. À noite, elas mantêm os lobos longe.",
        MilestoneKind.FirstCouple => "Quem convive com calma vira amigo e, com o tempo, casal. Bancos em volta da fogueira e tempo livre ajudam.",
        MilestoneKind.FullHouse => "Chegam barcos com visitantes, e eles ficam onde há comida, água, lugar e gente satisfeita. Mantenha o estoque cheio e o grupo calmo.",
        MilestoneKind.WordKept => "Um morador vai pedir algo ao grupo. Prometa só o que dá para cumprir e cumpra no prazo.",
        _ => "Siga cuidando do grupo.",
    };

    public static string DescribeCell(Colony colony, GridPosition cell)
    {
        if (colony.AnimalAt(cell) is { } animal)
        {
            return AnimalText(colony, animal);
        }

        if (cell == colony.Camp && colony.Mission != MissionStage.Landing)
        {
            if (!colony.IsFireBuilt)
            {
                return $"Acampamento, ainda sem fogueira: {StockText(colony)}";
            }

            return $"Acampamento: {StockText(colony)}";
        }

        if (colony.BuildingAt(cell) is { } building)
        {
            var rule = colony.Rules.Buildings[building.Kind];
            return building.IsComplete
                ? (building.Kind == BuildingKind.Storehouse ? $"Armazém: {StockText(colony)}"
                    : building.Kind == BuildingKind.Market ? MarketText(colony)
                    : building.Kind == BuildingKind.Workshop ? WorkshopText(colony, building)
                    : building.Kind == BuildingKind.Board ? BoardText(colony)
                    : building.Kind == BuildingKind.Bank ? BankText(colony)
                    : building.Kind == BuildingKind.Field ? FieldText(colony, building)
                    : colony.SpeciesOf(building.Kind) is not null ? PenText(colony, building)
                    : building.Kind == BuildingKind.Torch
                        ? (colony.IsTorchLit(building) ? "Tocha acesa: os lobos não chegam perto" : colony.IsNight ? "Tocha apagada: faltou madeira" : "Tocha: acende ao anoitecer, com uma madeira do estoque")
                    : building.Rebuild is { } next ? $"{HomeShortName(colony, building)}, virando {Name(next).ToLowerInvariant()}: {100 * building.WorkDone / colony.WorkRuleOf(building).WorkMinutes}%"
                    : HomeShortName(colony, building) + Comforts(building))
                    + (colony.NeedsRepair(building) ? $". Gasto: {building.Condition}%, precisa de conserto" : "")
                : $"{BuildingName(colony, building)} em obra: {100 * building.WorkDone / rule.WorkMinutes}%"
                    + (colony.MissingAt(building) is > 0 and var missing ? $". Material a caminho: {missing} de {rule.WoodCost + rule.StoneCost}" : "");
        }

        if (colony.NodeAt(cell) is { } node)
        {
            return colony.IsInfinite(node)
                ? Name(node.Kind)
                : node.Kind == NodeKind.Tree && node.Stage != TreeStage.Adult
                    ? $"{TreeName(node)}: {(colony.DaysToGrow(node) is { } days ? days == 1 ? "adulta em cerca de 1 dia" : $"adulta em cerca de {days} dias" : "só volta com muda plantada")}"
                : node.Kind == NodeKind.FishSpot ? $"{NameOfShoal(colony, node)}: {LowerFirst(ShoalState(node, colony))}"
                : $"{Name(node.Kind)}: {node.Amount} de {colony.CapacityOf(node)}";
        }

        if (colony.WolfTracks is { } tracks && colony.WolfTrail.Contains(cell))
        {
            return tracks == TrackAge.Old ? "Pegadas velhas de lobo: hoje eles não vêm" + (colony.IsNight ? "" : ". Clique para segui-las")
                : colony.IsNight ? "Pegadas de lobo: é por aqui que eles passam" : "Pegadas frescas de lobo: eles vêm à noite. Clique para segui-las";
        }

        return colony.IsOnStreet(cell) ? $"{StreetName(colony)}: anda-se mais depressa" : colony.RankOf(cell) is { } rank ? DescribeTrail(rank) : Name(colony.Map.GetTerrain(cell));
    }

    private static string DescribeTrail(TrailRank rank) => rank switch
    {
        TrailRank.Main => "Rua principal, a de mais movimento: anda-se mais depressa",
        TrailRank.Street => "Rua calçada: anda-se mais depressa",
        TrailRank.Lane => "Viela calçada, com pouco movimento: anda-se mais depressa",
        _ => "Trilha de terra, aberta pelos passos",
    };

    private static string AnimalText(Colony colony, Animal animal) =>
        colony.PenFor(animal.Kind) is not null ? $"{Name(animal.Kind)}{(animal.Kind == AnimalKind.Hen ? " solta" : " solto")}: clique para pegar"
        : colony.IsPlentiful(animal.Kind) || animal.Kind == AnimalKind.Wolf ? Name(animal.Kind) + CatchOdds(colony, animal.Kind)
        : colony.WildCountOf(animal.Kind) == 1 ? $"{Name(animal.Kind)}: o último da ilha" : $"{Name(animal.Kind)}: um dos dois últimos da ilha";

    /// <summary>Quanto o fundador costuma acertar com a arma que pegaria; vazio sem arma ou para quem não se caça.</summary>
    private static string CatchOdds(Colony colony, AnimalKind kind) =>
        !colony.IsHuntingKnown || colony.Rules.Animals[kind].CatchMinutes == 0 ? ""
        : colony.Tools.FirstOrDefault(t => (t.HolderId is null || t.HolderId == colony.Founder.Id) && colony.Rules.Tools[t.Kind].Prey.Contains(kind)) is not { } weapon
            ? kind == AnimalKind.Rabbit ? ": precisa de lança ou faca livre" : ": precisa de uma lança livre"
        : $": com a {Name(weapon.Kind).ToLowerInvariant()}, {OutOfTen(colony.CatchPercentOf(kind, weapon.Kind))} golpes acertam";

    /// <summary>"7 de cada 10". Nunca diz 10: nenhuma dessas chances é certeza.</summary>
    private static string OutOfTen(int percent) => $"{Math.Clamp((percent + 5) / 10, 1, 9)} de cada 10";

    /// <summary>Em que passo da caça a pessoa está.</summary>
    private static string Hunting(Colony colony, Person person)
    {
        var kind = colony.Animals.FirstOrDefault(a => a.Id == person.Order!.TargetId)?.Kind ?? colony.Carcasses.FirstOrDefault(c => c.Id == person.Order!.TargetId)?.Kind;
        if (kind is null)
        {
            return "Caçando";
        }

        var prey = Name(kind.Value).ToLowerInvariant();
        return colony.HuntStageOf(person) switch
        {
            HuntStage.Stalking => $"Chegando perto do {prey}, sem barulho",
            HuntStage.Aiming => $"Esperando a hora de acertar o {prey}",
            HuntStage.Striking => $"Atacando o {prey}",
            HuntStage.Missed => $"O {prey} escapou: indo atrás de novo",
            HuntStage.Dressing => $"Separando a carne e a pele do {prey}",
            _ => $"Caçando: {prey}",
        };
    }

    /// <summary>O que os donos já fizeram pela barraca.</summary>
    private static string Comforts(Building building) => building.Comfort switch
    {
        0 => "",
        1 => ", com tapete e banquinho",
        2 => ", com tapete e varal",
        _ => ", com tapete, varal e canteiro",
    };

    /// <summary>Quantos bichos há, o que comem e o que falta fazer hoje.</summary>
    private static string PenText(Colony colony, Building pen)
    {
        var animals = colony.AnimalsIn(pen).ToList();
        if (animals.Count == 0)
        {
            return $"{Name(pen.Kind)} vazio: clique para ver e para pegar um bicho vivo";
        }

        var young = animals.Count(colony.IsYoung);
        return $"{Name(pen.Kind)}: {animals.Count} de {colony.Rules.Livestock[animals[0].Kind].Capacity}" +
            (young > 0 ? $", com {young} {(young == 1 ? "filhote" : "filhotes")}" : "") +
            $". Comem {colony.FeedFor(pen)} por dia. " +
            (colony.IsTended(pen) ? "Já tratados hoje" : "Clique para ver e tratar deles") +
            (colony.IsLitAtNight(pen.Position) ? "" : ". Fora da luz: os lobos alcançam. Uma tocha por perto resolve");
    }

    private static string BuildingName(Colony colony, Building building) =>
        building.Kind == BuildingKind.Tent ? HomeName(colony, building)
        : building.OwnerId is not { } owner || building.Kind is BuildingKind.Workshop or BuildingKind.Bank ? Name(building.Kind)
        : $"{Name(building.Kind)} de {NameOf(colony, owner)}";

    private static string StockText(Colony colony) =>
        "estoque do grupo com " + string.Join(", ", colony.Stock
            .Where(s => s.Value > 0)
            .Select(s => $"{s.Value} de {Name(s.Key).ToLowerInvariant()}")
            .DefaultIfEmpty("nada guardado"));

    private static int Percent(Objective objective) => 100 * objective.Progress / Math.Max(1, objective.Target);

    /// <summary>Se é a primeira vez que isso acontece na partida; só então o aviso explica o que muda.</summary>
    private static bool IsFirst(Colony colony, GameEvent happened, ChronicleKind kind) =>
        colony.Chronicle.FirstOrDefault(e => e.Kind == kind) is { } first && first.Minute == happened.Minute && first.PersonId == happened.PersonId;

    private static string Idle(Colony colony, Person person)
    {
        if (WeddingNote(colony, person) is { } wedding)
        {
            return wedding;
        }

        if (colony.IsWaitingForBoat(person))
        {
            return "Esperando o barco na praia" + GreetingReason(colony);
        }

        if (person.IsFounder)
        {
            return colony.IsFounderHelping && colony.IsAtLeisure(person) && (colony.IsEvening || colony.IsUpLate(person)) ? "Junto dos outros, no fim do dia"
                : colony.IsFounderOnBench ? "Descansando no banco"
                : person.IsStaying ? "Ficando aqui, como você pediu"
                : colony.IsFounderHelping && !colony.IsNight ? "Esperando: não há trabalho útil agora" : "Aguardando você";
        }

        if (colony.IsNight)
        {
            return colony.IsUpLate(person) ? "De conversa junto do fogo" : "Dormindo ao relento";
        }

        if (colony.StageOf(person) == LifeStage.Child)
        {
            return colony.IsBaby(person) ? "No colo, em casa" : colony.IsRaining ? "Em casa, por causa da chuva"
                : colony.IsAtOwnDoor(person) ? "Na porta de casa" : colony.IsAtLeisure(person) ? "Ouvindo os mais velhos" : "Brincando";
        }

        if (colony.IsFeasting)
        {
            return "Na festa";
        }

        if (colony.IsByTheFire(person))
        {
            var told = colony.TellerToday;
            return told is null || !colony.IsStoryTime ? "Junto dos outros, no fim do dia" : told == person ? "Contando de onde veio" : $"Ouvindo {told.Name}";
        }

        if (colony.IsEvening && colony.IsAtLeisure(person))
        {
            return colony.IsAtOwnDoor(person) ? "Na porta de casa, no fim do dia" : "Junto dos outros, no fim do dia";
        }

        if (person.IsTakingTimeOff)
        {
            return "De folga\nMotivo: precisa descansar a cabeça";
        }

        if (colony.RivalAvoidedBy(person) is { } rival)
        {
            return $"Tempo livre\nMotivo: não quer trabalhar com {rival.Name}";
        }

        // Com as mãos cheias e o estoque também, nada anda até sobrar lugar.
        if (person.Cargo is not null)
        {
            return colony.IsSettlement ? "Espera espaço no estoque" : "Estoque cheio. Mude a tarefa ao lado";
        }

        return colony.WhyIdle(person) is { } cause ? Describe(cause, colony) : "Parado";
    }

    private static string Danger(Colony colony, int? personId, NeedKind? need) => need switch
    {
        NeedKind.Water => "faltou água no estoque",
        NeedKind.Food => "faltou comida no estoque",
        NeedKind.Shelter when colony.Buildings.Any(b => b.IsComplete && b.Kind == BuildingKind.Tent && personId is { } id && b.Shelters(id)) =>
            "passou frio, e faltou lenha na fogueira ou roupa de pele",
        NeedKind.Shelter => "passou noites frias sem barraca",
        _ => "necessidade não atendida",
    };

    internal static string NameOf(Colony colony, int? personId) =>
        (personId is { } id ? colony.FindPerson(id)?.Name : null) ?? "Alguém";
}
