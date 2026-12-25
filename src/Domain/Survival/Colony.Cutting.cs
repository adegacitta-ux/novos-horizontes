using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O corte do fundador, que não pede um clique por árvore. Ver docs/FOUNDER_CONTINUOUS_GATHERING.md.</summary>
public sealed partial class Colony
{
    /// <summary>A próxima árvore ou nulo, com o motivo guardado para o painel.</summary>
    private Order? KeepCutting(Person person)
    {
        person.CuttingHalt = WhyStopCutting(person) ?? WhyNoGathering(person, Assignment.Wood, NodeKind.Tree);
        return person.CuttingHalt is null && ChooseGathering(person, NodeKind.Tree) is { } next
            ? next with { Cutting = CuttingStep.Following }
            : null;
    }

    /// <summary>Se é hora de parar entre uma árvore e outra, com a mesma meta que o grupo usa.</summary>
    private IdleCause? WhyStopCutting(Person person) =>
        _priorities[Goal.Wood] == PriorityLevel.Stopped ? new IdleCause(IdleKind.Stopped, Assignment.Wood, Goal.Wood)
        : _stock[ResourceKind.Wood] >= StorageCapacity ? new IdleCause(IdleKind.StockFull, Assignment.Wood)
        : ProgressOf(Goal.Wood) >= TargetOf(Goal.Wood) ? new IdleCause(IdleKind.GoalsMet, Assignment.Wood, Goal.Wood)
        : IsNight ? new IdleCause(IdleKind.Nightfall, Assignment.Wood)
        : null;
}
