using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Um instante do golpe, para o corpo todo acompanhar a ferramenta.</summary>
/// <param name="Stroke">De 0 a 1; a batida cai em 0,55.</param>
/// <param name="Power">De -1 a 1: um golpe mais curto ou mais largo que o normal.</param>
/// <param name="Side">De -1 a 1: para que lado ele cai.</param>
/// <param name="IsPause">Se a pessoa parou um instante entre os golpes.</param>
public readonly record struct Swing(float Stroke, float Power, float Side, bool IsPause);

/// <summary>
/// O ritmo de quem bate, corta ou cava. Os golpes vêm em séries desiguais, com uma pausa no fim de cada uma. Tudo sai do relógio
/// das animações: o som e as lascas usam a mesma conta e caem na mesma batida. O trabalho rende o mesmo: quem conta é o domínio.
/// </summary>
public partial class ColonyView
{
    /// <summary>Golpes e pausa de uma série, medidos em golpes.</summary>
    private const int SeriesLength = 9;

    /// <summary>Quanto um golpe pode se adiantar ou atrasar, em golpes.</summary>
    private const float Unevenness = 0.17f;

    public Swing? SwingOf(Figure figure)
    {
        if (figure.Work is null)
        {
            return null;
        }

        var (stroke, turn, isPause) = BeatOf(figure.Person);
        return new Swing(stroke, (Chance(figure.Person.Id, turn, 1) * 2f) - 1f, (Chance(figure.Person.Id, turn, 2) * 2f) - 1f, isPause);
    }

    private bool Strikes(Person person) => person.Order switch
    {
        { Kind: OrderKind.Build or OrderKind.Repair } => true,
        { Kind: OrderKind.Craft } => IsScraping(person) is null,
        { Kind: OrderKind.Gather } => WorkshopOf(person) is null
            && (GatheredBy(person) is NodeKind.Boulder or NodeKind.Wreck || (GatheredBy(person) == NodeKind.Tree && _colony!.ToolOf(person)?.Kind == ToolKind.Axe)),
        { Kind: OrderKind.Farm } => FarmTaskOf(person) is FarmTask.Till or FarmTask.Weed,
        _ => false,
    };

    private bool IsTired(Person person) => person.Energy < _colony!.Rules.Energy.TiredBelow;

    /// <summary>O golpe de agora, o número dele e se é a hora da pausa.</summary>
    private (float Stroke, int Turn, bool IsPause) BeatOf(Person person) => BeatOf(person, StrokesPerSecond(person));

    private (float Stroke, int Turn, bool IsPause) BeatOf(Person person, double perSecond)
    {
        // O ritmo é de cada um: duas pessoas lado a lado não ficam no mesmo compasso.
        var beat = (_clock * perSecond * (0.9 + (0.2 * Chance(person.Id, 0, 6)))) + (person.Id * 0.37);
        var series = (int)Math.Floor(beat / SeriesLength);
        var along = (float)(beat - (series * (double)SeriesLength));
        var strokes = IsTired(person) ? 5 : 6 + (int)(Chance(person.Id, series, 0) * 2.99f);
        var first = series * SeriesLength;
        if (along >= strokes)
        {
            return (0f, first + strokes, true);
        }

        var stroke = (int)along;
        stroke += along < StartOf(stroke) ? -1 : along >= StartOf(stroke + 1) ? 1 : 0;
        var (start, end) = (StartOf(stroke), StartOf(stroke + 1));
        return (Mathf.Clamp((along - start) / (end - start), 0f, 0.9999f), first + stroke, false);

        float StartOf(int n) => n <= 0 || n >= strokes ? n : n + ((Chance(person.Id, first + n, 3) - 0.5f) * 2f * Unevenness);
    }

    /// <summary>De dois jeitos de fazer o mesmo, o desta vez: muda de uma série para outra, e nunca no meio de um gesto.</summary>
    private bool IsOtherWay(Person person) => Chance(person.Id, BeatOf(person).Turn / SeriesLength, 7) > 0.55f;

    /// <summary>Ao fim da série: ajeita a mão, olha a peça ou limpa o suor.</summary>
    private string? WorkPauseOf(Person person)
    {
        if (!Is3D || !Strikes(person) || BeatOf(person) is not { IsPause: true, Turn: var turn })
        {
            return null;
        }

        var tool = person.Order!.Kind == OrderKind.Farm ? "hoe" : WorkFrameOf(person) is AxeFrame or AxeFrame + 1 ? "axe" : "hammer";
        return $"pause_{tool}_{(IsTired(person) ? 1 : (int)(Chance(person.Id, turn, 4) * 2.99f))}";
    }

    /// <summary>Sorteio estável de 0 a 1.</summary>
    private static float Chance(int person, int turn, int kind)
    {
        var mixed = unchecked((uint)((person * 73856093) ^ (turn * 19349663) ^ ((kind + 1) * 83492791)));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
        return ((mixed ^ (mixed >> 16)) & 0xffff) / 65536f;
    }

    /// <summary>Quem trabalha e em que ponto do gesto está; para o teste de cena.</summary>
    public string[] WorkBeats() => [.. Figures.Where(f => f.Work is not null).Select(f => BeatOf(f.Person) is var beat ? $"{f.Person.Id};{beat.Turn};{(beat.IsPause ? 1 : 0)};{(int)(beat.Stroke * 100f)}" : "")];
}
