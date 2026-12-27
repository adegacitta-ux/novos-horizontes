using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>A primeira lavoura em palavras: o que ela pede, por que cresce ou enfraquece e o que deve dar.</summary>
public static partial class Texts
{
    /// <summary>Quantas linhas da folha contam o que aconteceu com a plantação; as mais antigas saem.</summary>
    private const int NotesShown = 4;

    private static string FieldLesson(GameRules rules) =>
        "Um canteiro dá uma colheita por ano. Na primavera revira-se a terra e semeia-se; no verão ela pede cuidado todo dia; no outono se colhe; no inverno a terra descansa.\n\n" +
        $"Em dia seco, o cuidado é regar, com {rules.Fields.WaterPerDay} de água do estoque. Em dia de chuva, é arrancar o mato. Um dia sem cuidado enfraquece o milho; " +
        "chuva de dois dias seguidos encharca a raiz, e coelhos demais na ilha comem os brotos.\n\n" +
        $"Em uma vila com {rules.Consumption.Pest.MinFields} canteiros ou mais, a lagarta pode chegar. Ela começa em um só, com mariposas voando em cima dele. Catada todo dia, quase não faz falta; largada, come a folha e passa para os canteiros ao lado.\n\n" +
        $"Bem cuidado, o canteiro rende cerca de {rules.Fields.Harvest} de comida. É um reforço para o inverno, e não substitui a caça, a pesca e as frutas; vários canteiros sustentam uma vila maior. O que ficar de pé, o frio leva.\n\n" +
        "Quem mora aqui cuida da lavoura sozinho, conforme a linha Lavoura em Prioridades. As enxadas são feitas com a madeira da obra, e a semente do ano seguinte é separada a cada colheita.";

    private static string VillageLesson(Colony colony) =>
        "Quem decide se cabe mais gente é a comida, do inverno até a colheita seguinte. Se no pior dia ainda havia de sobra, a vila aceita novos moradores e nascem mais filhos. " +
        "Se a comida mal deu, os casais esperam e quem vem de barco segue viagem.\n\n" +
        (colony.YearFoodLow is { } low ? $"Desde o último inverno, no pior momento, havia comida para {Tenths(low)}. " : "") +
        $"É preciso ter pelo menos {(colony.Rules.Growth.WinterDays == 1 ? "um dia" : $"{colony.Rules.Growth.WinterDays} dias")}.\n\n" +
        "As frutas, os peixes e a caça da ilha têm limite, e gente a mais parada não os faz crescer. A terra, sim: " +
        $"depois da primeira colheita, a vila pede um canteiro para cada {colony.Rules.Growth.PeoplePerField} pessoas, ou para cada {colony.Rules.Growth.HungryPeoplePerField} se a comida quase acabou. A cada primavera, alguém propõe os que faltam. Criança que cresce come como adulto: a conta muda mesmo sem chegar ninguém.\n\n" +
        $"A ilha comporta até {colony.Rules.Growth.MaxPeople} pessoas.";

    /// <summary>"menos de um dia", "2,6 dias".</summary>
    private static string Tenths(int tenths) => tenths < 10 ? "menos de um dia" : tenths == 10 ? "um dia"
        : $"{tenths / 10}{(tenths % 10 == 0 ? "" : $",{tenths % 10}")} dias";

    private static string FarmingText(Colony colony, Person person) => BuildingIn(colony, person.Order!.TargetId) is not { } field ? "Na lavoura"
        : person.Cargo is not null ? "Trazendo a colheita"
        : colony.FarmTaskOf(field) switch
        {
            FarmTask.Till => "Revirando a terra",
            FarmTask.Sow => "Semeando milho",
            FarmTask.Water => "Regando a lavoura",
            FarmTask.Weed => "Arrancando o mato da lavoura",
            FarmTask.Pick => "Catando lagartas no milho",
            FarmTask.Harvest => "Colhendo milho",
            _ => "Na lavoura",
        };

    private static string Name(FarmTask task) => task switch
    {
        FarmTask.Till => "Revirar a terra",
        FarmTask.Sow => "Semear",
        FarmTask.Water => "Regar",
        FarmTask.Weed => "Arrancar o mato",
        FarmTask.Pick => "Catar as lagartas",
        _ => "Colher",
    };

    private static string Because(CropCause cause) => cause switch
    {
        CropCause.Care => "foi bem cuidada",
        CropCause.Drought => "passou um dia seco sem água",
        CropCause.Weeds => "o mato cresceu com a chuva e ninguém tirou",
        CropCause.Flood => "choveu dois dias seguidos e a raiz encharcou",
        CropCause.Rabbits => "os coelhos comeram os brotos",
        CropCause.Pest => "as lagartas comeram a folha",
        _ => "a geada queimou as espigas",
    };

    private static string VigorName(int vigor) => vigor switch
    {
        >= 85 => "viçoso",
        >= 65 => "bom",
        >= 45 => "sofrido",
        _ => "quase perdido",
    };

    private static string DaysTo(Colony colony, int day) => (day - colony.Time.Day) switch
    {
        <= 0 => "hoje",
        1 => "amanhã",
        var days => $"em {days} dias, no dia {day}",
    };

    /// <summary>A etapa do ano em uma frase.</summary>
    private static string FieldState(Colony colony, Building field)
    {
        var crop = field.Crop!;
        var wait = colony.WhyNoFarming(field);
        return crop.Stage switch
        {
            CropStage.Fallow when wait == FarmWait.Spring => "A terra descansa. Na primavera o grupo a revira e semeia.",
            CropStage.Fallow => "É tempo de revirar a terra para semear.",
            CropStage.Tilled when wait == FarmWait.Spring => "A terra ficou pronta tarde demais para semear neste ano.",
            CropStage.Tilled => "A terra está pronta para a semente.",
            CropStage.Growing => $"O milho cresce e fica maduro {DaysTo(colony, colony.RipeDayFor(crop.SownDay))}. " + (wait switch
            {
                FarmWait.Tomorrow => "Já teve o cuidado de hoje.",
                FarmWait.Water => $"Falta água no estoque: a rega gasta {colony.WaterFor(field)}.",
                _ when colony.FarmTaskOf(field) == FarmTask.Pick => "Há lagartas nas folhas: é preciso catá-las hoje, antes que passem para os canteiros ao lado.",
                _ => colony.WaterFor(field) > 0 ? $"Hoje está seco: falta regar, com {colony.WaterFor(field)} de água." : "Hoje chove: falta arrancar o mato.",
            }),
            _ => wait == FarmWait.Room ? "O milho está maduro, mas a comida já não cabe no estoque."
                : colony.Season == Season.Winter ? "O frio já queima as espigas que ficaram. Colham o que der."
                : "O milho está maduro. O que ficar de pé, o inverno leva.",
        };
    }

    private static string AddField(Colony colony, Building field, List<SheetLine> lines, List<SheetAction> actions)
    {
        var crop = field.Crop!;
        var task = colony.FarmTaskOf(field);
        if (crop.Stage == CropStage.Growing)
        {
            var growth = colony.GrowthOf(field);
            lines.Add(new SheetLine("Crescimento", $"{growth}%", growth / 100f));
            lines.Add(new SheetLine("Vigor", $"{crop.Vigor}%, {VigorName(crop.Vigor)}", crop.Vigor / 100f, IsBad: crop.Vigor < 45));
            if (crop.Pest > 0)
            {
                lines.Add(new SheetLine("Lagartas", $"{crop.Pest}%{(crop.PickedDay == colony.Time.Day ? ", catadas hoje" : "")}", crop.Pest / 100f, IsBad: crop.Pest > colony.Rules.Consumption.Pest.Eggs));
            }

            lines.Add(new SheetLine("Deve render", $"{colony.ExpectedHarvest(field)} de comida", Resource: ResourceKind.Food));
        }
        else if (crop.Stage == CropStage.Ripe)
        {
            lines.Add(new SheetLine("Para colher", $"{crop.Food} de {crop.Yield}", (float)crop.Food / Math.Max(1, crop.Yield), ResourceKind.Food));
        }
        else
        {
            if (task is not null)
            {
                lines.Add(new SheetLine(crop.Stage == CropStage.Fallow ? "Terra revirada" : "Terra semeada", $"{colony.CellsDone(field)} de 4", colony.CellsDone(field) / 4f));
            }

            if (crop.Harvested > 0)
            {
                lines.Add(new SheetLine("Última colheita", $"{crop.Harvested} de comida", Resource: ResourceKind.Food));
            }
        }

        if (crop.Notes.Count > 0)
        {
            lines.Add(new SheetLine("O que aconteceu com ela"));
            foreach (var note in crop.Notes.TakeLast(NotesShown).Reverse())
            {
                var unit = note.Cause == CropCause.Frost ? " de comida" : "";
                lines.Add(new SheetLine($"   Dia {note.Day}: {Because(note.Cause)}", $"{(note.Change > 0 ? "+" : "")}{note.Change}{unit}", IsBad: note.Change < 0));
            }
        }

        var workers = colony.FarmersOf(field);
        if (workers.Count > 0)
        {
            lines.Add(new SheetLine("Trabalhando", JoinNames(workers.Select(Called))));
        }

        var isBusy = workers.Contains(colony.Founder);
        actions.Add(new SheetAction(
            SheetCommand.Farm, Name(task ?? crop.Stage switch { CropStage.Fallow => FarmTask.Till, CropStage.Tilled => FarmTask.Sow, CropStage.Growing => FarmTask.Water, _ => FarmTask.Harvest }),
            isBusy ? "Você já está nisso."
            : colony.WhyNoFarming(field) switch
            {
                null => null,
                FarmWait.Spring => Describe(CommandResult.WaitsForSpring),
                FarmWait.Water => Describe(CommandResult.NotEnoughWater),
                FarmWait.Room => Describe(CommandResult.NoRoom),
                _ => Describe(CommandResult.AlreadyFarmed),
            }));
        return FieldState(colony, field);
    }

    /// <summary>O canteiro em uma linha, para quem só passa o ponteiro.</summary>
    private static string FieldText(Colony colony, Building field) => field.Crop!.Stage switch
    {
        CropStage.Growing => $"Lavoura: milho com vigor de {field.Crop.Vigor}%. " +
            (colony.FarmTaskOf(field) is { } care ? $"Falta {LowerFirst(Name(care))} hoje" : colony.WhyNoFarming(field) == FarmWait.Water ? "Falta água para regar" : "Já cuidada hoje"),
        CropStage.Ripe => $"Lavoura: {field.Crop.Food} de comida para colher",
        _ => colony.FarmTaskOf(field) is { } task ? $"Lavoura: é hora de {LowerFirst(Name(task))}" : "Lavoura: a terra descansa até a primavera",
    };

    /// <summary>A lavoura em duas ou três palavras, para a lista de prioridades.</summary>
    public static string FieldInBrief(Colony colony)
    {
        var fields = colony.Buildings.Where(b => b is { Kind: BuildingKind.Field, IsComplete: true, Crop: not null }).ToList();
        if (fields.Count == 0)
        {
            return "nenhuma ainda";
        }

        // Com vários canteiros, conta o que mais pede atenção: colher, semear e só então o vigor de todos.
        var ripe = fields.Where(f => f.Crop!.Stage == CropStage.Ripe).Sum(f => f.Crop!.Food);
        var growing = fields.Where(f => f.Crop!.Stage == CropStage.Growing).ToList();
        var toSow = fields.Count(f => f.Crop!.Stage is CropStage.Fallow or CropStage.Tilled && colony.WhyNoFarming(f) != FarmWait.Spring);
        return ripe > 0 ? $"{ripe} para colher"
            : toSow > 0 ? fields.Count == 1 ? "por semear" : $"{toSow} por semear"
            : growing.Count > 0 ? $"vigor de {(int)growing.Average(f => f.Crop!.Vigor)}%"
            : "em descanso";
    }

    private static string DescribeFieldAlert(Colony colony, Alert alert)
    {
        var what = alert.Farm switch
        {
            FarmTask.Till or FarmTask.Sow => "A lavoura precisa ser semeada hoje, ou perde o ano. ",
            FarmTask.Harvest when alert.Cause == ShortageCause.NoSource => $"Há {alert.Amount} de comida para colher na lavoura, e ela não cabe no estoque. ",
            FarmTask.Harvest when colony.Season == Season.Winter => $"O frio está levando a colheita: restam {alert.Amount} de comida no pé. ",
            FarmTask.Harvest => $"O inverno começa amanhã, e há {alert.Amount} de comida no pé. ",
            FarmTask.Weed => "Ninguém tirou o mato da lavoura hoje. ",
            FarmTask.Pick => "Há lagartas no milho, e elas passam de um canteiro para outro. ",
            _ => "A lavoura ficou sem água hoje. ",
        };
        return what + alert.Cause switch
        {
            ShortageCause.Stopped => "Lavoura está em Parar. Aumente em Prioridades",
            ShortageCause.NoSource when alert.Farm == FarmTask.Harvest => "Faça mais um armazém",
            ShortageCause.NoSource => $"Falta água no estoque: a rega gasta {alert.Target}",
            ShortageCause.NoWorkers => "Ninguém livre. Aumente Lavoura em Prioridades",
            _ => "Já há gente indo",
        };
    }

    private static string DescribeField(Colony colony, GameEvent happened) => happened.Kind switch
    {
        EventKind.FieldSown => $"{NameOf(colony, happened.PersonId)} semeou o milho. Bem cuidado, amadurece no dia {happened.Amount}.",
        EventKind.CropHurt when happened.Crop == CropCause.Frost => $"A geada levou {happened.Amount} de comida que ainda estava no pé.",
        EventKind.CropHurt => $"A lavoura enfraqueceu: {Because(happened.Crop!.Value)}. " + happened.Crop switch
        {
            CropCause.Drought => "Em dia seco, alguém precisa regar.",
            CropCause.Weeds => "Em dia de chuva, alguém precisa limpar.",
            CropCause.Flood => "Limpar a terra diminui a perda.",
            CropCause.Pest => "Catar as lagartas todo dia segura a praga.",
            _ => "Caçar alguns ajuda, sem acabar com eles.",
        },
        EventKind.PestFound => "Mariposas em cima do milho: há lagartas em um canteiro. Ainda não fizeram estrago. Se ninguém as catar todo dia, elas comem a folha e passam para os outros.",
        EventKind.CropRipe => $"O milho está maduro: {happened.Amount} de comida para colher antes do inverno.",
        EventKind.HarvestDone => $"A colheita terminou: {happened.Amount} de comida. A semente do ano que vem já está separada.",
        _ => happened.Amount > 0 ? $"O inverno levou o que faltava colher. Entraram {happened.Amount} de comida." : "O inverno levou a lavoura inteira. Ninguém colheu nada.",
    };

    private static string LeanWinter(Colony colony) => colony.WinterFoodLow is not { } low ? ""
        : low < 15 ? "Neste inverno, a comida chegou a dar só para o dia seguinte. " : $"Neste inverno, a comida chegou a dar só para {(low + 5) / 10} dias. ";

    private static string PleaForMoreFields(Colony colony)
    {
        var (has, more) = (colony.Buildings.Count(b => b.Kind == BuildingKind.Field), colony.FieldsInProposal);
        return LeanWinter(colony) + $"Já somos {colony.People.Count(p => p.IsAlive)}, e {(has == 1 ? "um canteiro não dá" : $"{has} canteiros não dão")} conta. " +
            (more == 1 ? "Mais um agora, na primavera, e o próximo inverno fica mais leve." : $"Mais {more} agora, na primavera, e o próximo inverno fica mais leve.");
    }

    private static string PleaForField(Colony colony) => LeanWinter(colony) +
        $"Sobrou um punhado de milho dos mantimentos do {BoatName}, e eu guardei para semente. Se a terra for revirada agora, dá para colher no outono.";
}
