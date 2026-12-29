using System;
using System.Globalization;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que a galeria de moradores diz de cada um.</summary>
public static partial class Texts
{
    /// <summary>Por que alguém precisa de quem lidera agora, do mais grave ao mais leve; nulo se está tudo bem.</summary>
    public static string? NeedOf(Colony colony, Person person)
    {
        if (!person.IsAlive || person.IsVisitor)
        {
            return null;
        }

        if (person.Health < GameRules.Full / 2)
        {
            return "Saúde baixa";
        }

        var lacking = Enum.GetValues<NeedKind>().Where(n => colony.IsNeedActive(n) && person.GetNeed(n).Value < GameRules.Full / 4).ToList();
        if (lacking.Count > 0)
        {
            return $"{Name(lacking.MinBy(n => person.GetNeed(n).Value))}: precisa logo";
        }

        if (colony.Request?.PersonId == person.Id)
        {
            return "Fez um pedido";
        }

        if (colony.OpenPromise?.PersonId == person.Id)
        {
            return "Espera a promessa";
        }

        if (colony.Proposal is { State: ProposalState.Asked } proposal && proposal.PersonId == person.Id)
        {
            return "Tem uma ideia";
        }

        return colony.HasMood(person) && colony.MoodOf(person) == MoodLevel.Stressed ? Name(MoodLevel.Stressed) : null;
    }

    /// <summary>Se o nome contém o que o jogador escreveu, sem ligar para acento nem maiúscula.</summary>
    public static bool Matches(string name, string wanted) => CultureInfo.InvariantCulture.CompareInfo
        .IndexOf(name, wanted, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    /// <summary>Se a pessoa está em um serviço, e não no tempo livre, andando ou descansando.</summary>
    public static bool IsAtWork(Person person) => person is { IsAlive: true, IsTakingBreak: false } && person.Order?.Kind
        is not (null or OrderKind.Move or OrderKind.Rest or OrderKind.Pastime or OrderKind.Shop or OrderKind.Bank);
}
