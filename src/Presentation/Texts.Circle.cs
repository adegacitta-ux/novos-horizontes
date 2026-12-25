using System;
using System.Globalization;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que o painel da roda de conversa conta: para que ela serve e o que faz por cada um.</summary>
public static partial class Texts
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    public static string CirclePurpose(Colony colony)
    {
        var faster = Math.Round(colony.Rules.Mood.LeisureByCircle / (float)colony.Rules.Mood.LeisureByFire, 1);
        return $"Aqui o grupo descansa a cabeça {faster.ToString("0.#", Portuguese)} vezes mais rápido do que na fogueira. Quem descansa fica com o humor melhor e trabalha mais. "
            + "Quem se senta junto também cria amizades e rivalidades mais depressa.";
    }

    public static string CircleChoice(Colony colony) =>
        "Cada um decide quando vir: quando está cansado de trabalhar ou sem nada para fazer. "
        + $"Você escolhe o lugar da roda{(colony.IsTrustKnown ? " e pode fazer uma festa nela, em Prioridades" : "")}. Clique em um banco para se sentar.";

    /// <summary>O que a roda faz agora por quem está nela, ou que a pessoa está a caminho.</summary>
    public static string CircleEffect(Colony colony, Person person)
    {
        if (!colony.IsAtCircle(person))
        {
            return "A caminho";
        }

        if (person.IsFounder)
        {
            return person.Energy >= GameRules.Full ? "Descansou por completo" : $"Recupera o fôlego: {person.Energy * 100 / GameRules.Full}%";
        }

        if (person.IsVisitor)
        {
            return "Em visita. Ter uma roda aqui conta a favor de ficar";
        }

        if (!colony.HasMood(person))
        {
            return "Ouve os mais velhos";
        }

        // O lazer pesa no humor até a metade e, daí em diante, alivia.
        var isRested = person.Leisure > GameRules.Full / 2;
        return $"Cabeça {person.Leisure * 100 / GameRules.Full}% descansada. {(isRested ? "O humor já melhora" : "O cansaço ainda pesa no humor")}";
    }

    /// <summary>Quanto falta de folga para quem está descansando na roda; vazio para os outros.</summary>
    public static string CircleTime(Colony colony, Person person)
    {
        if (!person.IsTakingTimeOff || colony.IsFeasting || !colony.IsAtCircle(person))
        {
            return "";
        }

        var minutes = Math.Max(0, colony.Rules.Mood.TimeOffUntil - person.Leisure) / Math.Max(1, colony.Rules.Mood.LeisureByCircle);
        return minutes < 60 ? "volta ao trabalho em menos de 1 hora"
            : minutes < 90 ? "volta ao trabalho em cerca de 1 hora" : $"volta ao trabalho em cerca de {(minutes + 30) / 60} horas";
    }
}
