using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O acampamento antes de ser um: a escolha do lugar, a estaca que o marca e a fogueira sendo montada.</summary>
public partial class ColonyView
{
    private (GridPosition Cell, bool IsAllowed)? _campGhost;

    /// <summary>Onde o acampamento ficaria, enquanto o jogador escolhe.</summary>
    public (GridPosition Cell, bool IsAllowed)? CampGhost => _campGhost;

    /// <summary>
    /// Em que pé está uma obra: quanto do chão está pronto, quanto já se ergueu e se há material esperando ao lado.
    /// Erguido é nulo enquanto a barraca só tem o chão limpo e as estacas, antes de o material chegar.
    /// </summary>
    public (float Cleared, float? Raised, bool HasPile) SiteOf(Building building)
    {
        var rule = _colony!.WorkRuleOf(building);
        var cost = rule.WoodCost + rule.StoneCost;
        var missing = _colony.MissingAt(building);
        var ground = _colony.GroundWorkOf(building);
        var isTent = building is { Kind: BuildingKind.Tent, IsComplete: false };
        return (
            Mathf.Min(1f, (float)building.WorkDone / ground),
            isTent && missing == cost ? null : Mathf.Clamp((float)(building.WorkDone - ground) / (rule.WorkMinutes - ground), 0f, 1f),
            !isTent && cost > 0 && (cost - missing) * rule.WorkMinutes > (building.WorkDone + (rule.WorkMinutes / 8)) * cost);
    }

    /// <summary>Mostra onde o acampamento ficaria; nulo esconde.</summary>
    public void SetCampGhost(GridPosition? cell, bool isAllowed) => _campGhost = cell is { } place ? (place, isAllowed) : null;

    private void DrawFireplace(Vector2 camp)
    {
        if (_colony!.Mission == MissionStage.Landing)
        {
            return;
        }

        if (_colony.IsFireBuilt)
        {
            if (_colony.IsFireHigh)
            {
                // A pilha mais alta: outra chama atrás e uma maior na frente.
                DrawSprite($"fire_{(int)((_clock * 7) + 1) % 3}", camp + new Vector2(5, -5));
            }

            DrawSprite(_colony.IsFireLit ? $"fire_{(int)(_clock * 7) % 3}" : "fire_out", camp);
            return;
        }

        if (!_colony.IsFireLaid)
        {
            DrawSprite("camp_mark", camp);
            return;
        }

        var progress = (float)_colony.FireWork / _colony.Rules.FirstMission.FireMinutes;
        DrawSprite(progress < 0.55f ? "fire_work" : "fire_out", camp);
        DrawBar(camp + new Vector2(-18, -34), 36f, progress, new Color("f2d15c"));
        if (progress > 0.75f)
        {
            // O primeiro fio de fumaça, antes da chama.
            DrawSmoke(camp + new Vector2(0, 14));
        }
    }

    private void DrawCampGhost()
    {
        if (_campGhost is not { } ghost)
        {
            return;
        }

        var at = _toWorld(ghost.Cell);
        var color = ghost.IsAllowed ? new Color(0.75f, 0.92f, 0.62f, 0.8f) : new Color(1f, 0.45f, 0.4f, 0.75f);
        var reach = _toWorld(new GridPosition(ghost.Cell.X + _colony!.Rules.FirstMission.CampReach, ghost.Cell.Y)).DistanceTo(at);
        DrawSetTransform(at, 0f, new Vector2(1f, 0.5f));
        DrawArc(Vector2.Zero, reach, 0, Mathf.Tau, 72, color with { A = 0.55f }, 2f, true);
        DrawCircle(Vector2.Zero, reach, color with { A = 0.07f });
        DrawSetTransform(Vector2.Zero);
        DrawSprite("camp_mark", at, 1f, color with { A = 0.9f });
    }
}
