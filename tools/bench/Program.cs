using System.Diagnostics;
using NovosHorizontes.Bench;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

// Uso: Bench <pessoas> <escala do mapa> <dias medidos> <laços por pessoa> [ajuda|sem] [arquivo para salvar] [semente]
var population = int.Parse(args[0]);
var scale = int.Parse(args[1]);
var days = double.Parse(args[2]);
var bondsEach = int.Parse(args[3]);
var helps = args.Length < 5 || args[4] != "sem";
var savePath = args.Length > 5 && args[5] != "-" ? args[5] : null;
var seed = args.Length > 6 ? int.Parse(args[6]) : 0;

var root = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(root, "project.godot")))
{
    root = Path.GetDirectoryName(root)!;
}

string Read(string path) => File.ReadAllText(Path.Combine(root, path));
var rules = GameJson.ParseRules(Read("data/rules/survival.json"));
// Os limites de população sobem; todo o resto fica como no jogo.
rules = rules with
{
    Visits = rules.Visits with { MaxPeople = 2 },
    Succession = rules.Succession with { Births = rules.Succession.Births with { MaxPeople = 2 } },
};
var scenario = GameJson.ParseScenario(Read("data/scenarios/first_landing.json"));
var world = Town.Grow(WorldMapParser.Parse(Read($"data/maps/{scenario.Map}.txt")), scenario, scale);
var snapshot = Town.Populate(rules, world.Map, world.Scenario, SaveFile.Parse(Read("tests/Scenes/village.json")), population, bondsEach, seed, out var report);
var colony = Colony.FromSnapshot(rules, world.Map, snapshot, world.Scenario);
Console.WriteLine($"## pessoas={population} mapa={world.Map.Width}x{world.Map.Height} lacos={snapshot.Bonds.Count} {report}");
if (savePath is not null)
{
    File.WriteAllText(savePath, SaveFile.Serialize(snapshot));
}

var aid = new Dictionary<ResourceKind, int> { [ResourceKind.Food] = 0, [ResourceKind.Water] = 0 };
var times = new List<double>();
var perHour = new double[24];
var watch = new Stopwatch();
var wall = Stopwatch.StartNew();
var minutes = (int)(days * GameTime.MinutesPerDay);
var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
var start = colony.Time.TotalMinutes;
for (var i = 0; i < minutes && !colony.IsOver; i++)
{
    if (i == 60)
    {
        // A primeira hora só aquece o compilador.
        Clock.Reset();
        times.Clear();
    }

    watch.Restart();
    colony.Tick();
    times.Add(watch.Elapsed.TotalMilliseconds);
    perHour[colony.Time.Hour] += times[^1];
    Town.Answer(colony);
    if (helps)
    {
        foreach (var resource in aid.Keys.ToList())
        {
            if (colony.Stock[resource] == 0)
            {
                aid[resource] += colony.Give(resource, colony.People.Count(p => p.IsAlive));
            }
        }
    }

    if (wall.Elapsed.TotalSeconds > 420)
    {
        Console.WriteLine($"parou por tempo no minuto {i} de {minutes}");
        break;
    }
}

var played = (colony.Time.TotalMinutes - start) / (double)GameTime.MinutesPerDay;
var sorted = times.Order().ToList();
double At(double q) => sorted[(int)Math.Min(sorted.Count - 1, q * sorted.Count)];
Console.WriteLine($"ms por minuto de jogo: media {times.Average():F3}  mediana {At(.5):F3}  p95 {At(.95):F3}  p99 {At(.99):F3}  max {sorted[^1]:F1}  | KB alocados por minuto {(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore) / 1024.0 / minutes:F0}");
Console.WriteLine($"cabe em 16,7 ms: {100.0 * times.Count(t => t <= 16.7) / times.Count:F1}% dos minutos; em 4 ms: {100.0 * times.Count(t => t <= 4) / times.Count:F1}%");
Console.WriteLine("partes: " + string.Join("  ", Clock.Totals().Take(8).Select(p => $"{p.Name} {p.Ms / times.Count:F3}")));
var living = colony.People.Where(p => p.IsAlive).ToList();
var dead = colony.People.Where(p => !p.IsAlive && p.DiedAt >= start).ToList();
Console.WriteLine($"dias {played:F1}: vivos {living.Count}, mortes {dead.Count} ({string.Join(", ", dead.GroupBy(d => d.DeathCause?.ToString() ?? "velhice").Select(g => g.Key + " " + g.Count()))}), partiram {colony.Departed.Count}, sem teto {living.Count(p => colony.TentOf(p) is not { IsComplete: true })}, lacos {colony.Bonds.Count} ({colony.Bonds.Count(b => b.Kind != BondKind.None)} com nome)");
Console.WriteLine($"ajuda de fora por dia: comida {aid[ResourceKind.Food] / played:F1}, agua {aid[ResourceKind.Water] / played:F1}; estoque max {colony.StorageCapacity}; comida {colony.Stock[ResourceKind.Food]}");
Console.WriteLine($"humor: {string.Join(", ", living.Where(colony.HasMood).GroupBy(colony.MoodOf).Select(g => $"{g.Key} {g.Count()}"))}; cronica {colony.Chronicle.Count}");

var clock = Stopwatch.StartNew();
var saved = colony.ToSnapshot();
var copy = clock.Elapsed.TotalMilliseconds;
var json = SaveFile.Serialize(saved);
var write = clock.Elapsed.TotalMilliseconds;
clock.Restart();
Colony.FromSnapshot(rules, world.Map, SaveFile.Parse(json), world.Scenario);
Console.WriteLine($"partida salva {json.Length / 1024.0:F0} KB; salvar {write:F0} ms (copia {copy:F0}); abrir {clock.Elapsed.TotalMilliseconds:F0} ms");
clock.Restart();
for (var i = 0; i < 20; i++)
{
    colony.GetAlerts();
}

Console.WriteLine($"avisos da tela: {clock.Elapsed.TotalMilliseconds / 20:F2} ms por consulta");
if (savePath is not null)
{
    File.WriteAllText(savePath + ".fim.json", json);
}
