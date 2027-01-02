using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>A história do Constância que abre a partida, de docs/CONSTANCIA_STORY.md: vale para qualquer nome e pronome.</summary>
public static partial class Texts
{
    public const string PrologueTitle = "Antes da ilha";
    public const string PrologueNote = "A história do Constância, como a família a conta.";

    /// <summary>Letras que se leem por segundo, com folga para olhar a cena.</summary>
    private const float ReadingPace = 17f;

    /// <summary>O texto de cada cena; a última é a do barco que bate nas pedras.</summary>
    public static IReadOnlyList<string> Opening(string founder) =>
    [
        "Me contaram esta história tantas vezes que eu já sei onde a voz de cada um falhava.",
        "Do outro lado do mar, a terra tinha secado. No inverno, quem ainda tinha casa queimava as portas para se aquecer.",
        "Então apareceu um papel. Dez anos de trabalho em uma terra nova e, no fim, um pedaço dela com o seu nome. "
            + "Ninguém perguntou por que o barco sempre voltava vazio.",
        $"O barco se chamava {BoatName}. Levava doze pessoas. Ana guardava no bolso um galho do pomar do pai. "
            + "Bento contava os cobertores toda noite. Clara consertava o que quebrasse, mesmo sem ferramentas.",
        "Na décima nona noite, o mar levou o mastro, o leme e oito dos doze. "
            + $"Foi {WithArticle(founder)} quem cortou as cordas e gritou para os outros se segurarem.",
        "De manhã havia pedras, areia e quatro pessoas. O papel tinha virado polpa. Ninguém mais devia nada a ninguém. "
            + "Faltava passar a noite. Depois, o inverno. Depois, ter um lugar de onde ninguém precisasse fugir.",
    ];

    /// <summary>As quatro frases curtas da abertura cinematográfica; a Crônica conserva o prólogo completo.</summary>
    public static IReadOnlyList<string> OpeningFrames(Colony colony) =>
    [
        "A tempestade não deixou escolha.",
        "O mar levou o navio. E devolveu só o suficiente para passar a noite.",
        $"{colony.People.Count} conseguiram chegar à praia.",
        "A água está fria. A noite vai ser pior.",
    ];

    /// <summary>A história com o nome de quem fundou o lugar, mesmo gerações depois.</summary>
    public static IReadOnlyList<string> Opening(Colony colony) => Opening(colony.People.MinBy(p => p.Id)!.Name);

    /// <summary>As frases de uma cena e quando cada uma aparece, em segundos.</summary>
    public static IReadOnlyList<(string Sentence, float At)> Narration(string text)
    {
        var parts = new List<(string, float)>();
        var letters = 0;
        foreach (var sentence in Regex.Split(text, @"(?<=\.) "))
        {
            parts.Add((sentence, letters / ReadingPace));
            letters += sentence.Length;
        }

        return parts;
    }

    /// <summary>Quanto leva ler uma cena inteira.</summary>
    public static float ReadingSeconds(string text) => text.Length / ReadingPace;

    /// <summary>Sem nome escolhido, quem lidera se chama Fundador, e o artigo faz falta.</summary>
    private static string WithArticle(string name) =>
        name == DefaultName(Address.Feminine) ? "a fundadora" : name == DefaultName(Address.Masculine) ? "o fundador" : name;
}
