using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>A noite mais fria: o aviso, a conta do que há, a escolha e a causa ligada ao efeito.</summary>
public static partial class Texts
{
    public static string ColdNightTitle(Colony colony) => $"A noite mais fria · dia {colony.Time.Day}, {colony.Time.Hour}h · deve chegar a {Degrees(colony.LowestTemperatureAhead)}";

    public static string ColdNightWood(ColdNight night) => $"Lenha: {night.Wood}. O fogo pede {night.WoodNeeded} até amanhecer";

    public static string ColdNightFood(ColdNight night) => $"Comida: {night.Food}. O grupo come {night.FoodNeeded} até o meio-dia";

    /// <summary>Por que alguém preocupa; nulo para quem está bem.</summary>
    public static string? FrailtyOf(Colony colony, ColdNight night, Person person)
    {
        var limit = colony.Rules.ColdNight.FrailBelow;
        return !night.Frail.Contains(person.Id) ? null
            : person.Health < limit ? $"saúde {person.Health * 100 / GameRules.Full}%"
            : person.GetNeed(NeedKind.Food).Value < limit ? "com fome" : "com frio";
    }

    /// <summary>O que falta e o que cada resposta custa; nulo quando não falta nada.</summary>
    public static string? ColdNightQuestion(Colony colony, ColdNight night)
    {
        var options = colony.ColdNightOptions;
        var bare = YouAnd(colony, night.WithoutCoat);
        if (options.Contains(ColdNightChoice.FeedTheWeak))
        {
            var coat = colony.CoatGiver is { } giver && colony.CoatReceiver(giver) is { } cold ? $" {giver.Name} já pôs a própria roupa nos ombros de {cold.Name}." : "";
            return $"A comida não chega para todos até o meio-dia. Quem fica para depois só come quando houver mais.{coat}\n\nQuem come primeiro?";
        }

        if (options.Count == 0)
        {
            return night.WithoutCoat.Count > 0 ? $"Falta roupa de pele para {bare}, e não há lenha para um fogo mais alto. É atravessar a noite."
                : night.IsWoodShort ? "A lenha não chega ao amanhecer. As roupas vão ter de bastar." : null;
        }

        var lines = new List<string> { $"Falta roupa de pele para {bare}. Só a barraca não segura o frio desta noite." };
        if (options.Contains(ColdNightChoice.GiftedCoat))
        {
            lines.Add($"{colony.CoatGiver!.Name} oferece a própria roupa a {colony.CoatReceiver(colony.CoatGiver)!.Name}, por esta noite, e passa o frio no lugar.");
        }

        if (options.Contains(ColdNightChoice.HighFire))
        {
            var rule = colony.Rules.ColdNight;
            lines.Add($"Um fogo alto aquece mais todas as barracas e gasta {rule.HighFireWood} de lenha além do normal. Sobrariam {night.Wood - rule.HighFireWood - night.WoodNeeded} para as outras noites.");
        }

        return string.Join("\n", lines);
    }

    public static string Name(ColdNightChoice choice, Colony colony) => choice switch
    {
        ColdNightChoice.GiftedCoat => $"Aceitar a roupa de {colony.CoatGiver!.Name}",
        ColdNightChoice.LeaderCoat => $"Dar a sua a {colony.CoatReceiver(colony.Founder)!.Name}",
        ColdNightChoice.HighFire => "Fogo alto a noite toda",
        ColdNightChoice.FeedTheWeak => "Quem está mais fraco",
        ColdNightChoice.FeedTheAble => "Quem busca comida amanhã",
        _ => colony.ColdNightOptions.Contains(ColdNightChoice.FeedTheWeak) ? "Todos, enquanto durar" : "Cada um com o que tem",
    };

    /// <summary>O aviso da véspera diz o que ainda dá tempo de arrumar.</summary>
    private static string ColdNightWarning(Colony colony)
    {
        var bare = colony.People.Where(p => p.IsAlive && !colony.HasCoat(p)).Select(p => p.Id).ToList();
        const string Wind = "O vento virou. A próxima noite deve ser a mais fria do inverno.";
        return bare.Count == 0 && colony.Stock[ResourceKind.Wood] >= colony.FirewoodPerNight * 2 ? Wind
            : bare.Count == 0 ? $"{Wind} Guarde lenha: a fogueira pede {colony.FirewoodPerNight} por noite."
            : $"{Wind} Falta roupa de pele para {YouAnd(colony, bare)}. Ainda dá tempo de costurar ou de guardar lenha para um fogo alto.";
    }

    /// <summary>A linha da crônica: o que faltava, o que se fez e quem pagou por isso.</summary>
    public static string ColdNightStory(Colony colony, ColdNight night)
    {
        var parts = new List<string>
        {
            night.WithoutCoat.Count == 0 ? "Na noite mais fria do primeiro inverno, todos tinham roupa de pele"
                : $"Na noite mais fria do primeiro inverno, faltava roupa de pele para {NamesOf(colony, night.WithoutCoat)}",
        };
        parts[0] += night.FireOutAt is { } dark ? $", e a lenha acabou às {new GameTime(dark).Hour}h."
            : night.WithoutCoat.Count == 0 ? ", e a lenha durou até amanhecer." : ".";
        if (night is { GiverId: { } giver, ReceiverId: { } receiver })
        {
            parts.Add($"{NameOf(colony, giver)} deu a sua a {NameOf(colony, receiver)}.");
        }

        if (night.Choice == ColdNightChoice.HighFire)
        {
            parts.Add($"O fogo ficou alto a noite toda e levou {colony.Rules.ColdNight.HighFireWood} de lenha a mais.");
        }
        else if (night.FedFirst.Count > 0)
        {
            parts.Add($"A comida não dava para todos, e {NamesOf(colony, night.FedFirst)} {(night.FedFirst.Count == 1 ? "comeu" : "comeram")} primeiro.");
        }

        return string.Join(" ", parts);
    }

    /// <summary>O que a noite custou; nulo se não custou nada a ninguém.</summary>
    public static string? ColdNightCost(Colony colony, ColdNight night)
    {
        var parts = new List<string>();
        if (night.Chilled.Count > 0)
        {
            var one = night.Chilled.Count == 1;
            parts.Add($"{NamesOf(colony, night.Chilled)} {(one ? "perdeu" : "perderam")} o calor do corpo e {(one ? "amanheceu" : "amanheceram")} sem forças.");
        }

        if (night.Hungry.Count > 0)
        {
            parts.Add($"{NamesOf(colony, night.Hungry)} {(night.Hungry.Count == 1 ? "passou" : "passaram")} fome.");
        }

        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    /// <summary>De manhã, o aviso junta a causa, o efeito e o que ainda dá para fazer.</summary>
    public static string ColdNightMorning(Colony colony, ColdNight night)
    {
        var bare = colony.People.Count(p => p.IsAlive && !colony.HasCoat(p));
        var ahead = $"O inverno ainda tem mais {Counted(colony.Rules.DaysPerSeason - colony.Rules.ColdNight.DayOfWinter, "noite", "noites")}, menos fria. " +
            (bare > 0 ? $"{(bare == 1 ? "Falta" : "Faltam")} {Counted(bare, "roupa de pele", "roupas de pele")}, e há {colony.Stock[ResourceKind.Wood]} de lenha."
                : $"Há {colony.Stock[ResourceKind.Wood]} de lenha e {colony.Stock[ResourceKind.Food]} de comida.");
        return string.Join("\n\n", new[] { ColdNightStory(colony, night), ColdNightCost(colony, night), ahead }.OfType<string>());
    }

    /// <summary>O que se comenta no dia seguinte, conforme a noite de cada um.</summary>
    public static IReadOnlyList<string> ColdNightLines(ColdNight night, Person person) =>
        night.ReceiverId == person.Id ? ["Dormi com a roupa de outra pessoa.", "Isso eu não esqueço."]
        : night.GiverId == person.Id ? ["Já passei noite pior.", "Ainda não sinto os dedos."]
        : night.Chilled.Contains(person.Id) ? ["Não parei de tremer.", "Outra noite dessas, não."]
        : night.Chilled.Count > 0 ? ["Ouvi alguém batendo os dentes.", "Tem gente que não dormiu."]
        : ["Que frio fez lá fora.", "Hoje a água amanheceu dura."];

    /// <summary>Os nomes de uma lista em uma fala dita a quem joga.</summary>
    private static string YouAnd(Colony colony, IEnumerable<int> ids) => Join([.. ids.Select(i => i == colony.Founder.Id ? "você" : NameOf(colony, i))]);

    private static string NamesOf(Colony colony, IEnumerable<int> ids) => Join([.. ids.Select(i => NameOf(colony, i))]);
}
