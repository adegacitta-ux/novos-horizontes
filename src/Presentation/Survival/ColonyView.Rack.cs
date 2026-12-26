using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O suporte com as ferramentas que estão livres de verdade e os troncos em que o grupo se senta junto do fogo.</summary>
public partial class ColonyView
{
    /// <summary>Quantas do mesmo tipo cabem lado a lado no suporte.</summary>
    private const int MostRackedAlike = 2;

    /// <summary>Do centro da fogueira ao meio de cada tronco, em pixels do jogo e no chão.</summary>
    private const float LogRadius = 58f;

    /// <summary>Do meio do tronco a cada um dos dois lugares.</summary>
    private const float SeatAlongLog = 11.5f;

    /// <summary>Onde cada tronco fica em volta do fogo: meia-lua no fundo, para quem se senta mostrar o rosto.</summary>
    private static readonly float[] LogAngles = [21f, 67f, 113f, 159f];

    /// <summary>Ordem em que os lugares se ocupam, do fundo para as pontas.</summary>
    private static readonly int[] SeatOrder = [3, 4, 2, 5, 1, 6, 0, 7];

    /// <summary>Se já há um lugar para as ferramentas: do momento em que o grupo escolhe onde acampar em diante.</summary>
    private bool HasRack => Arrival is null && _colony is { Mission: not MissionStage.Landing };

    /// <summary>Atrás da bancada ou, antes dela, atrás da fogueira.</summary>
    private Vector2 RackPlace => _toWorld(_colony!.ToolPlace) + (_colony.HasWorkbench ? new Vector2(14, -7) : new Vector2(0, -46));

    /// <summary>O suporte e cada ferramenta que está nele, na ordem de desenho.</summary>
    public IEnumerable<(string Name, Vector2 At)> Rack
    {
        get
        {
            if (!HasRack)
            {
                yield break;
            }

            var place = RackPlace;
            yield return ("tool_rack", place);
            foreach (var kind in _colony!.ToolsOnRack.GroupBy(t => t.Kind).OrderBy(g => g.Key))
            {
                for (var i = 0; i < Math.Min(kind.Count(), MostRackedAlike); i++)
                {
                    yield return (RackedNameOf(kind.Key), place + new Vector2(i * 2.4f, i * 1.2f));
                }
            }
        }
    }

    /// <summary>De quem é o clique no suporte: da bancada ou, antes dela, da fogueira.</summary>
    public Pick RackPick => _colony!.HasWorkbench && _colony.BuildingAt(_colony.ToolPlace) is { } bench ? PickOf(bench) : CampPick;

    /// <summary>Os troncos em volta da fogueira pronta, com o número do desenho e a volta no chão, em graus.</summary>
    public IEnumerable<(int Index, Vector2 At, float Turn)> SeatLogs =>
        Arrival is null && _colony is { IsFireBuilt: true }
            ? LogAngles.Select((angle, i) => (i, _toWorld(_colony.Camp) + OnGround(angle, LogRadius, 0), 135f + angle)) : [];

    /// <summary>O lugar no tronco de quem está junto do fogo, a partir da fogueira; nulo de pé ou com os troncos cheios.</summary>
    private Vector2? LogSeatOf(Person person)
    {
        if (!_colony!.IsFireBuilt || !_colony.IsByTheFire(person))
        {
            return null;
        }

        var index = _colony.People.Where(p => p.IsAlive).TakeWhile(p => p != person).Count();
        if (index >= SeatOrder.Length)
        {
            return null;
        }

        var seat = SeatOrder[index];
        return OnGround(LogAngles[seat / 2], LogRadius, seat % 2 == 0 ? -SeatAlongLog : SeatAlongLog);
    }

    /// <summary>Se a pessoa está sentada em um tronco.</summary>
    public bool IsOnLog(Person person) => IsSitting(person) && LogSeatOf(person) is not null;

    /// <summary>Se quem ficasse de pé neste ponto, a partir da fogueira, pisaria nos troncos.</summary>
    private bool IsOnTheLogs(Vector2 fromFire)
    {
        var ground = new Vector2(fromFire.X, fromFire.Y * -2f);
        return _colony!.IsFireBuilt && ground.Y > -12f && Mathf.Abs(ground.Length() - LogRadius) < 14f;
    }

    /// <summary>Um ponto em volta do fogo: a distância, e quanto se anda para o lado, no chão visto de cima.</summary>
    private static Vector2 OnGround(float degrees, float away, float aside)
    {
        var (sin, cos) = MathF.SinCos(Mathf.DegToRad(degrees));
        return new Vector2((away * cos) - (aside * sin), -((away * sin) + (aside * cos)) / 2f);
    }

    /// <summary>O que está na bancada e o quanto já foi feito: a peça nova ou, sem nenhuma, a ferramenta em conserto.</summary>
    public (ToolKind Kind, float Progress)? OnTheBench =>
        _colony!.CraftJobs.Count > 0
            ? (_colony.CraftJobs[0].Kind, (float)_colony.CraftJobs[0].WorkDone / _colony.Rules.Tools[_colony.CraftJobs[0].Kind].WorkMinutes)
            : _colony.Tools.FirstOrDefault(t => t.MendWork > 0) is { } worn ? (worn.Kind, (float)worn.MendWork / _colony.MendingMinutes(worn.Kind)) : null;

    private static string RackedNameOf(ToolKind kind) => kind == ToolKind.FishingRod ? "rack_rod" : $"rack_{kind.ToString().ToLowerInvariant()}";

    private void AddRack(List<(float Depth, Action Draw)> items)
    {
        if (!HasRack)
        {
            return;
        }

        var place = RackPlace;
        items.Add((place.Y, DrawAs(RackPick, () =>
        {
            foreach (var (name, at) in Rack)
            {
                DrawSprite(name, at);
            }
        }
        )));
    }

    private void AddSeatLogs(List<(float Depth, Action Draw)> items)
    {
        foreach (var (index, at, _) in SeatLogs)
        {
            // Quem se senta fica sempre na frente do tronco.
            items.Add((at.Y - 9f, () => DrawSprite($"seat_log_{index}", at)));
        }
    }
}
