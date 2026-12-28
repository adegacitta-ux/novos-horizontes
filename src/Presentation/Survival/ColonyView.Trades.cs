using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A placa pendurada na entrada da barraca, que mostra do que a casa vive.</summary>
public partial class ColonyView
{
    /// <summary>Ponta da vara da entrada, de onde a placa pende, a partir do centro da barraca.</summary>
    private static readonly Vector2 SignSize = new(12, 11);
    private const float SignCord = 6f;

    private static readonly Color CordColor = new("4a3a2a");
    private static readonly Color BoardColor = new("8a6a45");
    private static readonly Color BoardEdge = new("3a2c1f");
    private static readonly Color PaintColor = new(1f, 0.95f, 0.85f, 0.95f);

    /// <summary>Do que vive a casa desta barraca; nulo sem ofício. Vale para os dois mundos.</summary>
    public Goal? TradeAt(Building tent) => _colony!.People.Where(p => p.IsAlive && tent.Shelters(p.Id) && p.Trade is not null).OrderByDescending(p => p.Id == tent.OwnerId).FirstOrDefault()?.Trade?.Goal;

    /// <summary>O desenho pintado na placa de cada ofício.</summary>
    public static string TradeIcon(Goal goal) => goal switch
    {
        Goal.Water => "water",
        Goal.Food => "food",
        Goal.Wood => "wood",
        Goal.Stone => "stone",
        Goal.Animals => "animals",
        Goal.Fields => "field",
        _ => "hammer",
    };

    private void AddTradeSign(Building tent, Vector2 at, List<(float Depth, Action Draw)> items)
    {
        if (tent.Rebuild is null && TradeAt(tent) is { } goal)
        {
            // Logo depois da própria barraca, para quem passa na frente cobrir a placa.
            items.Add((at.Y + 0.5f, () => DrawSign(at + (DwellingOf(tent) is { } dwelling ? Lifted(ShapeOf(dwelling.Form).Hook) : SignHookOf(tent.Stage)), TradeIcon(goal))));
        }
    }

    private void DrawSign(Vector2 hook, string icon)
    {
        var board = new Rect2(hook + new Vector2(-SignSize.X / 2, SignCord), SignSize);
        DrawLine(hook, board.Position + new Vector2(2, 0), CordColor, 0.8f);
        DrawLine(hook, board.Position + new Vector2(SignSize.X - 2, 0), CordColor, 0.8f);
        DrawRect(board, BoardColor);
        DrawLine(board.Position + new Vector2(0, SignSize.Y / 2), board.Position + new Vector2(SignSize.X, SignSize.Y / 2), new Color(BoardEdge, 0.4f), 0.8f);
        DrawRect(board, BoardEdge, false, 0.9f);
        DrawSprite($"icon_{icon}", board.GetCenter(), 0.38f, PaintColor);
    }
}
