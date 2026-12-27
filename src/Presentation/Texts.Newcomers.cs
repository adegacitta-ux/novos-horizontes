using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>Quem recebe o barco, o filho levado para conhecer a ilha e a rua com o nome de quem fundou a vila.</summary>
public static partial class Texts
{
    /// <summary>O aviso do barco. Quem vai receber aparece no nome; ir ver é escolha do jogador.</summary>
    public static string BoatNotice(Colony colony) => colony.Greeting is { } greeting
        ? $"Um barco vem para cá, e {NameOf(colony, greeting.PersonId)} vai receber"
        : "Um barco vem para cá";

    public static string StreetNotice(Colony colony) => $"A vila tem uma rua com nome: {StreetName(colony)}";

    internal static string StreetName(Colony colony) => $"Rua {NameOf(colony, colony.Street?.PersonId)}";

    /// <summary>Por que esta pessoa, e não outra, foi à praia; em uma segunda linha.</summary>
    private static string GreetingReason(Colony colony) => colony.Greeting is { } greeting ? $"\nMotivo: {LowerFirst(Name(greeting.Cause))}" : "";

    private static string Name(GreetingCause cause) => cause switch
    {
        GreetingCause.OldFriend => "Já conhece quem vem",
        GreetingCause.CameLikeThis => "Também chegou assim, pelo mar",
        _ => "Conhece bem a ilha e quer mostrá-la",
    };

    private static string GreetingText(Colony colony, Person person) => colony.Greeting is { } greeting
        ? greeting.PersonId == person.Id ? "Cumprimentando quem chegou" + GreetingReason(colony) : $"Conversando com {NameOf(colony, greeting.PersonId)}"
        : "Cumprimentando";

    private static string DescribeGreeting(GameEvent happened, Colony colony)
    {
        var who = NameOf(colony, happened.PersonId);
        return happened.Greeting switch
        {
            GreetingCause.OldFriend => $"{who} foi à praia rever quem já conhecia, e sobe com os visitantes até a fogueira.",
            GreetingCause.CameLikeThis => $"{who} também chegou pelo mar e lembra como foi. Recebeu os visitantes na praia e sobe com eles até a fogueira.",
            _ => $"{who} recebeu os visitantes na praia e mostra o caminho até a fogueira.",
        } + " Quem é bem recebido já conhece alguém daqui.";
    }

    /// <summary>Se a lição é um passeio da própria família, e não a de um morador a outro.</summary>
    private static bool IsShowingToChild(Colony colony, Person person) =>
        person.Order?.Place is not null && colony.CompanionOf(person) is { } child && !colony.CanWork(child) && colony.GuardiansOf(child).Contains(person);

    private static bool IsShownByParent(Colony colony, Person person) =>
        person.Order?.Place is not null && !colony.CanWork(person) && colony.CompanionOf(person) is { } parent && colony.GuardiansOf(person).Contains(parent);

    private static string DescribeOuting(int? parentId, int? childId, GridPosition? place, Colony colony) =>
        $"{NameOf(colony, parentId)} levou {NameOf(colony, childId)} para ver {PlaceIn(colony, place)} pela primeira vez.";

    private static string DescribeStreet(int? founderId, Colony colony) =>
        $"A trilha calçada mais usada passou a se chamar Rua {NameOf(colony, founderId)}, de quem fundou a vila.";

    private static Sheet? DescribeStreetSign(Colony colony)
    {
        if (colony.Street is not { } street || colony.FindPerson(street.PersonId) is not { } founder)
        {
            return null;
        }

        var cells = colony.Map.Positions().Count(colony.IsOnStreet);
        return new Sheet(StreetName(colony), $"A trilha calçada mais usada da vila. O nome é de {founder.Name}, que começou tudo isto.",
        [
            new SheetLine("Nome dado", $"dia {street.NamedDay}"),
            new SheetLine($"{founder.Name} morreu", $"dia {new GameTime(founder.DiedAt ?? 0).Day}"),
            new SheetLine("Tamanho", $"{cells} trechos calçados"),
        ], []);
    }

    private const string NewcomersLesson =
        "Quando um barco aparece, alguém da vila pode ir à praia receber quem chega. Só vai quem tem motivo: já conhece quem vem, também chegou pelo mar ou conhece bem a ilha. " +
        "Sem ninguém com motivo, ninguém vai, e os visitantes sobem sozinhos.\n\n" +
        "Quem é recebido desce do barco já conhecendo uma pessoa daqui, e isso pesa quando decide se fica.\n\n" +
        "O aviso do barco tem um botão para ver a chegada. Se você não clicar, a câmera fica onde está.";

    private static string StreetLesson(Colony colony) =>
        $"{StreetName(colony)} é a trilha calçada mais pisada da vila. O nome veio com a morte de quem a fundou.\n\n" +
        "Os moradores continuam a calçá-la com pedras no tempo livre, e o trecho novo entra na mesma rua. Clique na placa para ver o tamanho dela.";
}
