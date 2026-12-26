using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;
using NovosHorizontes.Presentation.Hud;
using NovosHorizontes.Presentation.Title;
using FileAccess = Godot.FileAccess;

namespace NovosHorizontes.Presentation;

/// <summary>Dados do jogo e as partidas salvas.</summary>
public sealed class GameData
{
    private readonly GameRules _rules;
    private readonly Scenario _scenario;
    private readonly SaveStore _saves = new(
        ProjectSettings.GlobalizePath("user://saves"), ProjectSettings.GetSetting("application/config/version").AsString());

    public GameData(string scenarioPath)
    {
        _rules = GameJson.ParseRules(ReadText("res://data/rules/survival.json"));
        _scenario = GameJson.ParseScenario(ReadText(scenarioPath));
        Map = WorldMapParser.Parse(ReadText($"res://data/maps/{_scenario.Map}.txt"));
    }

    public WorldMap Map { get; }

    public ScenarioArrival Arrival => _scenario.Arrival;

    /// <summary>O lugar que o jogo sugere para o acampamento.</summary>
    public GridPosition SuggestedCamp => _scenario.Camp;

    /// <summary>Todos os que podem aparecer, na ordem das folhas de desenho das pessoas.</summary>
    public IReadOnlyList<string> Cast =>
        [.. _scenario.People.Concat(_scenario.Castaways).Concat(_scenario.Visitors).Select(p => p.Name)];

    public IReadOnlyList<SaveInfo> Saves => _saves.List();

    /// <summary>Sem nome, o fundador usa o do cenário.</summary>
    public Colony NewGame(FounderChoice? founder = null) => Colony.Start(
        _rules, Map, _scenario, (int)(GD.Randi() >> 1),
        founder is null ? null : string.IsNullOrWhiteSpace(founder.Name) ? Texts.DefaultName(founder.Address) : founder.Name,
        founder?.Look, founder?.Address ?? Address.Masculine);

    public void Save(Colony colony, string slot) => _saves.Write(slot, colony.ToSnapshot());

    public void AutoSave(Colony colony) => _saves.AutoSave(colony.ToSnapshot());

    /// <summary>As partidas que chegaram ao fim.</summary>
    public IReadOnlyList<SaveInfo> Families => _saves.Families();

    public void KeepFamily(Colony colony) => _saves.KeepFamily(colony.ToSnapshot());

    /// <summary>De quem foi a partida, quanta gente passou por ela e quanto durou.</summary>
    public string DescribeFamily(SaveInfo save)
    {
        if (save.Game is not { } game)
        {
            return Describe(save);
        }

        var first = game.Terms.Count > 0 ? game.Terms[0].PersonId : game.People[0].Id;
        var founder = game.People.Concat(game.Departed).FirstOrDefault(p => p.Id == first)?.Name ?? "Alguém";
        var day = new GameTime(game.Minute).Day;
        var others = game.People.Count + game.Departed.Count(p => game.Chronicle?.Any(e => e.Kind == ChronicleKind.Left && e.PersonId == p.Id) == true) - 1;
        var company = others switch { 0 => "", 1 => " e mais 1 pessoa", _ => $" e mais {others} pessoas" };
        return $"{founder}{company}: {(day == 1 ? "1 dia" : $"{day} dias")}, até o ano {_rules.YearOf(day)} ({save.SavedAt:dd/MM HH:mm})";
    }

    /// <summary>Dia, estação, pessoas e quando foi salva.</summary>
    public string Describe(SaveInfo save)
    {
        var kind = save.IsKept ? "cópia de antes da atualização, "
            : (save.IsAuto ? "automático, " : "") + (save.State == SaveState.Backup ? "cópia anterior, " : "");
        var when = $"{kind}{save.SavedAt:dd/MM HH:mm}";
        if (save.Game is not { } game)
        {
            return save.State == SaveState.OtherVersion
                ? $"Inteira, mas feita em outra versão do jogo{(save.GameVersion is { } version ? $", a {version}" : "")} ({when})"
                : $"Arquivo danificado ({when})";
        }

        var day = new GameTime(game.Minute).Day;
        var living = LivingIn(game);
        return $"{Texts.Date(_rules, day)}, " +
            $"{living} {(living == 1 ? "pessoa" : "pessoas")} ({when})";
    }

    /// <summary>Os dados da partida para a tela de abertura; nulo se ela não abriria.</summary>
    public SaveSummary? Summarize(SaveInfo save)
    {
        if (save.Game is not { } game || game.ScenarioId != _scenario.Id)
        {
            return null;
        }

        var day = new GameTime(game.Minute).Day;
        var place = save.IsKept ? "Cópia de antes da atualização" : save.IsAuto ? "Salvamento automático" : $"Espaço {SaveStore.Slots.ToList().IndexOf(save.Name) + 1}";
        return new SaveSummary(_rules.YearOf(day), Texts.Name(_rules.SeasonOf(day)), day, LivingIn(game), place, save.SavedAt);
    }

    /// <param name="isBackup">Se o arquivo principal se perdeu e a partida veio da cópia anterior.</param>
    public Colony Load(string name, out bool isBackup)
    {
        (var snapshot, _, isBackup) = _saves.Open(name);
        if (snapshot.ScenarioId != _scenario.Id)
        {
            throw new System.FormatException($"A partida salva é de outro cenário: {snapshot.ScenarioId}.");
        }

        return Colony.FromSnapshot(_rules, Map, snapshot, _scenario);
    }

    private static int LivingIn(ColonySnapshot game) => game.People.Count(p => p.DeathCause is null && p.DiedAt is null);

    private static string ReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new IOException($"Não foi possível abrir {path}: {FileAccess.GetOpenError()}");
        return file.GetAsText();
    }
}
