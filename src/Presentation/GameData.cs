using System.IO;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;
using FileAccess = Godot.FileAccess;

namespace NovosHorizontes.Presentation;

/// <summary>Dados do jogo e o arquivo de partida salva.</summary>
public sealed class GameData
{
    private readonly GameRules _rules;
    private readonly Scenario _scenario;
    private readonly SaveFile _save = new(ProjectSettings.GlobalizePath("user://saves/partida.json"));

    public GameData(string scenarioPath)
    {
        _rules = GameJson.ParseRules(ReadText("res://data/rules/survival.json"));
        _scenario = GameJson.ParseScenario(ReadText(scenarioPath));
        Map = WorldMapParser.Parse(ReadText($"res://data/maps/{_scenario.Map}.txt"));
    }

    public WorldMap Map { get; }

    public ScenarioArrival Arrival => _scenario.Arrival;

    public bool HasSave => _save.Exists;

    public Colony NewGame() => Colony.Start(_rules, Map, _scenario, (int)(GD.Randi() >> 1));

    public void Save(Colony colony) => _save.Write(colony.ToSnapshot());

    public Colony Load()
    {
        var snapshot = _save.Read();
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
