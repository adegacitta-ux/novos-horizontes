namespace NovosHorizontes.Domain.Survival;

public enum ResourceKind
{
    Water,
    Food,
    Wood,
    Stone,
    Hide,
}

/// <summary>De onde vem a comida; comer de tudo um pouco alegra.</summary>
public enum FoodSource
{
    Fruit,
    Fish,
    Meat,
    Eggs,

    /// <summary>Da lavoura.</summary>
    Crop,
}

public enum NeedKind
{
    Water,
    Food,
    Shelter,
}

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

public enum NodeKind
{
    FreshWater,
    BerryBush,
    Tree,

    /// <summary>Beira das rochas do mapa, de onde se tira pedra.</summary>
    Boulder,

    /// <summary>Cardume perto da praia; só com vara ou rede.</summary>
    FishSpot,

    /// <summary>O casco do barco em que o grupo naufragou. Só dá madeira quando quem lidera manda.</summary>
    Wreck,
}

/// <summary>O que o grupo descobriu antes da hora, por ter enchido o estoque no primeiro dia.</summary>
public enum HeadStart
{
    None,
    Food,
    Storehouse,
}

public enum BuildingKind
{
    /// <summary>Barraca de uma pessoa.</summary>
    Tent,

    /// <summary>Armazém central, onde fica o que o grupo divide.</summary>
    Storehouse,

    /// <summary>Bancada onde o grupo faz as ferramentas mais difíceis.</summary>
    Workbench,

    /// <summary>Roda de conversa: bancos onde o grupo descansa a cabeça.</summary>
    Benches,

    /// <summary>Galinheiro cercado.</summary>
    HenHouse,

    /// <summary>Chiqueiro cercado.</summary>
    PigPen,

    /// <summary>Tocha: um ponto de luz que mantém os lobos longe à noite.</summary>
    Torch,

    /// <summary>Banca, onde as casas vendem o que sobra e compram o que falta.</summary>
    Market,

    /// <summary>Oficina de um negócio, onde a carga é preparada antes de ir para a banca.</summary>
    Workshop,

    /// <summary>Mural, onde fica o jornal.</summary>
    Board,

    /// <summary>Casa do banco, com o cofre e o balcão.</summary>
    Bank,

    /// <summary>Canteiro cercado, para a lavoura.</summary>
    Field,
}

/// <summary>Tarefa que o jogador dá a um habitante; ele escolhe sozinho onde cumpri-la.</summary>
public enum Assignment
{
    None,
    Water,
    Food,
    Wood,
    Build,
    Stone,
    Fish,
    Hunt,

    /// <summary>Tratar dos bichos, pegar os soltos e abater os que sobram.</summary>
    Tend,

    /// <summary>Preparar a terra, semear, cuidar e colher.</summary>
    Farm,

    /// <summary>Varrer o chão da vila.</summary>
    Clean,
}

public enum OrderKind
{
    Move,
    Gather,
    Deposit,
    Build,
    Rest,
    Craft,
    Hunt,
    Repair,
    Tend,
    Capture,
    Slaughter,

    /// <summary>Algo que a pessoa faz por gosto, no tempo livre.</summary>
    Pastime,

    /// <summary>Ir à banca comprar.</summary>
    Shop,

    /// <summary>Montar e acender a primeira fogueira.</summary>
    LightFire,

    /// <summary>Escrever o jornal, diante do mural.</summary>
    Write,

    /// <summary>Ir ao balcão do banco guardar, tirar ou pedir emprestado.</summary>
    Bank,

    /// <summary>O que a lavoura pede no dia: revirar a terra, semear, regar, capinar ou colher.</summary>
    Farm,

    /// <summary>Seguir as pegadas dos lobos até a toca; o alvo é o próximo ponto da trilha.</summary>
    Track,

    /// <summary>Procurar, na parte da ilha que ninguém viu, algo que ainda falta achar.</summary>
    Explore,

    /// <summary>Varrer um monte de sujeira; a célula é a dele.</summary>
    Clean,
}

public enum PastimeKind
{
    /// <summary>Deixar a barraca mais acolhedora.</summary>
    Home,
    Teach,
    Learn,

    /// <summary>Ficar com os bichos: escovar, dar comida na mão.</summary>
    Animals,

    /// <summary>Calçar com pedra a trilha mais usada.</summary>
    Pave,

    /// <summary>Plantar uma muda junto de um toco.</summary>
    Plant,

    /// <summary>Andar até a praia, só ou com um amigo.</summary>
    Stroll,

    /// <summary>Ler o jornal no mural.</summary>
    Read,
}

/// <summary>Corte do fundador, que segue de árvore em árvore até a meta de madeira.</summary>
public enum CuttingStep
{
    /// <summary>A árvore em que o jogador clicou: é cortada até o fim, mesmo com a meta cumprida.</summary>
    Asked,

    /// <summary>Uma das seguintes, escolhida por ele: só enquanto falta madeira.</summary>
    Following,
}

/// <summary>Ação em andamento. <paramref name="TargetId"/> é a fonte, a construção, a fabricação ou o animal, conforme o tipo.
/// <paramref name="ForHome"/> marca o trabalho por conta própria, na barraca de quem o faz.
/// No passatempo, o alvo é a construção ou a companhia, e <paramref name="Skill"/> é o assunto da lição.
/// <paramref name="ForSale"/> marca o que se busca para vender; na compra, <paramref name="Good"/> é a mercadoria, e
/// <paramref name="ForGroup"/> diz que quem paga é a caixa comum. <paramref name="BusinessId"/> é o negócio para o qual se busca.
/// <paramref name="IsSure"/> diz que o jogador confirmou caçar ou pegar um dos últimos de uma espécie.
/// <paramref name="Cutting"/> marca o corte que continua até a meta; <paramref name="Errand"/>, o que se vai fazer no banco;
/// <paramref name="IsOwnIdea"/>, o que quem lidera começou sem ordem do jogador;
/// <paramref name="Place"/>, o lugar da ilha que se ensina ou se aprende;
/// <paramref name="Sought"/>, o trabalho para o qual quem explora procura uma fonte.</summary>
public sealed record Order(
    OrderKind Kind, World.GridPosition? Cell = null, int? TargetId = null, bool ForHome = false,
    PastimeKind? Pastime = null, SkillKind? Skill = null, bool ForSale = false, ResourceKind? Good = null, bool ForGroup = false, int? BusinessId = null, bool IsSure = false,
    CuttingStep? Cutting = null, BankErrand? Errand = null, bool IsOwnIdea = false, World.GridPosition? Place = null, Assignment? Sought = null);

/// <summary>As etapas de uma moradia, da lona à pedra.</summary>
public enum HomeStage
{
    Tent,
    Cabin,
    House,
}
