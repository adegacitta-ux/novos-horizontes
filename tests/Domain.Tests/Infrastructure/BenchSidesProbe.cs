using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using Xunit.Abstractions;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class BenchSidesProbe
{
    private readonly ITestOutputHelper _output;

    public BenchSidesProbe(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Tipo_concreto()
    {
        var value = Colony.BenchSides;
        var type = value.GetType();

        _output.WriteLine($"FullName: {type.FullName}");
        _output.WriteLine($"IsArray: {type.IsArray}");
        _output.WriteLine($"is IList<GridPosition>: {value is IList<GridPosition>}");

        try
        {
            var array = (GridPosition[])value;
            _output.WriteLine($"Cast para GridPosition[]: OK, length {array.Length}");
        }
        catch (InvalidCastException)
        {
            _output.WriteLine("Cast para GridPosition[]: InvalidCastException");
        }
    }
}
