using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Caracteriza o efeito de retirar as ferramentas iniciais, sem alterar a simulação.</summary>
public sealed class InventoryVariant7dTests : IClassFixture<InventoryVariant7dFixture>
{
    private const int Seed = 0;
    private readonly InventoryVariant7dFixture _fixture;

    public InventoryVariant7dTests(InventoryVariant7dFixture fixture) => _fixture = fixture;

    [Theory]
    [InlineData("baseline", true)]
    [InlineData("sem_ferramentas_iniciais", false)]
    public void First_week_inventory_variant_is_recorded(string variant, bool keepStartingTools)
    {
        var scenario = TestGame.Landing with { Tools = keepStartingTools ? TestGame.Landing.Tools : [] };
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, scenario, Seed);
        var startedHunts = 0;
        var previousOrders = new Dictionary<int, (OrderKind? Kind, int? TargetId)>();
        string? huntAssignmentResult = null;
        long? firstTentCompletedMinute = null;
        long? fireCompletedMinute = null;

        for (var minute = 0; minute < 7 * GameTime.MinutesPerDay; minute++)
        {
            if (colony.Time is { Day: 4, Hour: 7, Minute: 0 })
            {
                // Guardar o enum completo preserva tanto aceitação quanto o motivo exato da recusa.
                huntAssignmentResult = colony.Assign(2, Assignment.Hunt).ToString();
            }

            foreach (var person in colony.People)
            {
                var current = (person.Order?.Kind, person.Order?.TargetId);
                if (current.Item1 == OrderKind.Hunt
                    && (!previousOrders.TryGetValue(person.Id, out var previous)
                        || previous.Kind != current.Item1 || previous.TargetId != current.Item2))
                {
                    startedHunts++;
                }

                previousOrders[person.Id] = current;
            }

            colony.Tick();

            var tent = colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Tent && b.IsComplete);
            if (tent is not null && firstTentCompletedMinute is null)
            {
                firstTentCompletedMinute = colony.Time.TotalMinutes;
            }

            if (colony.IsFireBuilt && fireCompletedMinute is null)
            {
                fireCompletedMinute = colony.Time.TotalMinutes;
            }
        }

        // DressPeople() é chamada antes de ToolCrafted, mas o evento não prova que uma roupa foi distribuída.
        var firstDressPeopleDay = colony.Events
            .Where(e => e.Kind == EventKind.ToolCrafted)
            .Select(e => (int?)(e.Minute / GameTime.MinutesPerDay + 1))
            .Min();

        _fixture.Record(new InventoryVariant7dResult(
            variant,
            firstTentCompletedMinute,
            fireCompletedMinute,
            huntAssignmentResult ?? "não executada",
            startedHunts,
            colony.Events.Count(e => e.Kind == EventKind.AnimalCaught),
            firstDressPeopleDay));
    }
}

public sealed class InventoryVariant7dFixture : IDisposable
{
    private const int Seed = 0;
    private readonly object _gate = new();
    private readonly Dictionary<string, InventoryVariant7dResult> _results = [];

    public void Record(InventoryVariant7dResult result)
    {
        lock (_gate)
        {
            _results[result.Variant] = result;
        }
    }

    public void Dispose()
    {
        InventoryVariant7dResult[] results;
        lock (_gate)
        {
            results = _results.Values.OrderBy(r => r.Variant, StringComparer.Ordinal).ToArray();
        }

        var directory = Path.Combine(FindRepositoryRoot(), "artifacts");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "inventory_variants_7d.md");
        var rows = string.Join(Environment.NewLine, results.Select(r =>
            $"| {r.Variant} | {FormatMinute(r.FirstTentCompletedMinute)} | {FormatMinute(r.FireCompletedMinute)} | {r.HuntAssignmentResult} | {r.HuntsStarted} | {r.HuntsCompleted} | {(r.FirstDressPeopleDay?.ToString() ?? "não chamada")} |"));
        var report = string.Join(Environment.NewLine, new[]
        {
            "# Comparação de inventário — primeiros sete dias",
            "",
            "- Cenário: `first_landing`",
            $"- Semente: {Seed}",
            "- Duração: 7 dias simulados (1.440 minutos por dia)",
            "- Intervenção idêntica: atribuir Ana à caça no dia 4, às 07:00.",
            "- Retorno da atribuição: valor exato de `CommandResult`; `Ok` significa aceita.",
            "- Conclusão: minuto absoluto desde o início da simulação, acompanhado do dia e horário.",
            "- Caçadas iniciadas: transições observadas para uma ordem de caça.",
            "- Caçadas concluídas: eventos `AnimalCaught`.",
            "- Primeiro dia DressPeople: primeiro evento `ToolCrafted`; proxy da chamada, não da distribuição efetiva.",
            "",
            "| Variante | Barraca concluída (minuto; dia/hora) | Fogueira concluída (minuto; dia/hora) | Retorno Assign(Hunt) | Caçadas iniciadas | Caçadas concluídas | Primeiro dia DressPeople |",
            "|---|---|---|---|---:|---:|---:|",
            rows,
            "",
        });

        File.WriteAllText(path, report);
    }

    private static string FormatMinute(long? minute)
    {
        if (minute is null)
        {
            return "não concluída";
        }

        var day = minute.Value / GameTime.MinutesPerDay + 1;
        var minuteOfDay = minute.Value % GameTime.MinutesPerDay;
        return $"{minute.Value}; dia {day}, {minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? Directory.GetCurrentDirectory();
    }
}

public sealed record InventoryVariant7dResult(
    string Variant,
    long? FirstTentCompletedMinute,
    long? FireCompletedMinute,
    string HuntAssignmentResult,
    int HuntsStarted,
    int HuntsCompleted,
    int? FirstDressPeopleDay);
