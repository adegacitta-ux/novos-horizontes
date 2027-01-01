using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using Xunit.Abstractions;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class BenchSidesProbe
{
    private readonly ITestOutputHelper _output;

    public BenchSidesProbe(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Tipo_concreto_e_consumidores()
    {
        var value = Colony.BenchSides;
        var type = value.GetType();

        _output.WriteLine($"FullName: {type.FullName}");
        _output.WriteLine($"IsArray: {type.IsArray}");
        _output.WriteLine($"is IList<GridPosition>: {value is IList<GridPosition>}");

        if (value is IList<GridPosition> list)
        {
            try
            {
                var original = list[0];
                list[0] = original;
                _output.WriteLine("IList index setter: aceito (atribuição do mesmo valor)");
            }
            catch (NotSupportedException)
            {
                _output.WriteLine("IList index setter: NotSupportedException");
            }
        }

        try
        {
            var array = (GridPosition[])value;
            _output.WriteLine($"Cast para GridPosition[]: OK, length {array.Length}");
        }
        catch (InvalidCastException)
        {
            _output.WriteLine("Cast para GridPosition[]: InvalidCastException");
        }

        var root = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src")))
            root = root.Parent;

        if (root is null)
        {
            _output.WriteLine("SOURCE_SCAN_ERROR: raiz do repositório não encontrada");
            return;
        }

        _output.WriteLine("SOURCE_SCAN_BEGIN BenchSides src/**/*.cs");
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root.FullName, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
                if (lines[i].Contains("BenchSides", StringComparison.Ordinal))
                    _output.WriteLine($"BenchSides {Path.GetRelativePath(root.FullName, file)}:{i + 1}: {lines[i].Trim()}");
        }
        _output.WriteLine("SOURCE_SCAN_END BenchSides");

        var names = new[] { "Seats", "BenchSeats", "Bearings", "Crafts", "Pastimes" };
        _output.WriteLine("SOURCE_SCAN_BEGIN private static collections Colony partials");
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root.FullName, "src", "Domain", "Survival"), "Colony*.cs", SearchOption.TopDirectoryOnly))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
                foreach (var name in names)
                    if (lines[i].Contains(name, StringComparison.Ordinal))
                        _output.WriteLine($"{name} {Path.GetRelativePath(root.FullName, file)}:{i + 1}: {lines[i].Trim()}");
        }
        _output.WriteLine("SOURCE_SCAN_END private static collections");
    }
}
