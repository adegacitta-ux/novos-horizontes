using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O mural do jornal: as folhas pregadas, quem escreve com o carvão e quem para diante dele para ler. Vale para os dois mundos.</summary>
public partial class ColonyView
{
    /// <summary>Quantas folhas cabem no mural: a nova no meio e as duas anteriores dos lados.</summary>
    private const int SheetsShown = 3;

    /// <summary>
    /// Onde cada um para, a partir do centro da célula do mural e na ordem de <see cref="Colony.FrontOf"/>: quem escreve ou
    /// chegou primeiro, ao alcance da folha do meio; os outros, um passo atrás e dos lados, sem tapar a vista.
    /// </summary>
    private static readonly Vector2[] FrontPlaces = [new(0.52f, 0f), new(0.8f, 0.62f), new(0.8f, -0.62f)];

    /// <summary>Nome do desenho do mural, conforme as folhas que já saíram.</summary>
    public string BoardLook => _colony!.Editions.Count == 0 ? "board" : $"board_{Mathf.Min(_colony.Editions.Count, SheetsShown)}";

    /// <summary>O mural diante do qual a pessoa escreve ou lê; nulo se ela não está nele.</summary>
    private Building? BoardOf(Person person) => _colony!.Board is { } board
        && (_colony.IsWriting(person) || (IsAt(person, PastimeKind.Read) && _colony.IsEnjoyingPastime(person))) ? board : null;

    private Vector2 BoardSpotOf(Person person, Building board)
    {
        var place = FrontPlaces[Mathf.Max(0, Colony.FrontOf(board.Position).ToList().IndexOf(person.Position))];
        return _toWorld(board.Position) - _toWorld(person.Position) + Flat(place.X, place.Y);
    }

    /// <summary>Quem escreve risca uma linha e volta para a seguinte; quem lê leva a mão ao queixo e às vezes se ajeita.</summary>
    private string BoardPoseOf(Person person)
    {
        if (_colony!.IsWriting(person))
        {
            return StrokeOf(person) < 0.62f ? "write_0" : "write_1";
        }

        return GestureRoll(person, 3.4) switch { < 8 => "read", < 10 => "hips", _ => "stand" };
    }
}
