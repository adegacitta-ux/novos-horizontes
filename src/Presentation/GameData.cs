using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;
using FileAccess = Godot.FileAccess;

namespace NovosHorizontes.Presentation;

/// <summary>Dados do jogo e as partidas salvas.</summary>
public sealed class GameData
{
    private readonly GameRules _rules;
    private readonly Scenario _scenario;
    private readonly SaveStore _saves = new(ProjectSettings.GlobalizePath("user://saves"));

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
    public Colony NewGame(string? founderName = null) => Colony.Start(
        _rules, Map, _scenario, (int)(GD.Randi() >> 1), string.IsNullOrWhiteSpace(founderName) ? null : founderName);

    public void Save(Colony colony, string slot) => _saves.Write(slot, colony.ToSnapshot());

    public void AutoSave(Colony colony) => _saves.AutoSave(colony.ToSnapshot());

    /// <summary>Dia, estação, pessoas e quando foi salva.</summary>
    public string Describe(SaveInfo save)
    {
        var when = $"{(save.IsAuto ? "automático, " : "")}{save.SavedAt:dd/MM HH:mm}";
        if (save.Game is not { } game)
        {
            return $"Arquivo danificado ({when})";
        }

        var day = new GameTime(game.Minute).Day;
        var living = game.People.Count(p => p.DeathCause is null && p.DiedAt is null);
        return $"Dia {day}, {Texts.Name(_rules.SeasonOf(day)).ToLowerInvariant()}, " +
            $"{living} {(living == 1 ? "pessoa" : "pessoas")} ({when})";
    }

    public Colony Load(string name)
    {
        var snapshot = _saves.Read(name);
        if (snapshot.ScenarioId != _scenario.Id)
        {
            throw new System.FormatException($"A partida salva é de outro cenário: {snapshot.ScenarioId}.");
        }

        return Colony.FromSnapshot(_rules, Map, snapshot, _scenario);
    }

    private static string ReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new IOException($"Não foi possível abrir {path}: {FileAccess.GetOpenError()}");
        return file.GetAsText();
    }
}
