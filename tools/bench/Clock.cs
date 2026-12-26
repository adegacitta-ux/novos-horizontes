using System.Diagnostics;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Bench
{
    /// <summary>Tempo gasto em cada parte do Tick.</summary>
    public static class Clock
    {
        private static readonly Dictionary<string, long> Spent = [];

        public static void Run(string name, Action part)
        {
            var from = Stopwatch.GetTimestamp();
            part();
            Add(name, from);
        }

        public static void Run(string name, Action<Person> part, Person person)
        {
            var from = Stopwatch.GetTimestamp();
            part(person);
            Add(name, from);
        }

        public static void Reset() => Spent.Clear();

        public static IEnumerable<(string Name, double Ms)> Totals() =>
            Spent.Select(s => (s.Key, s.Value * 1000.0 / Stopwatch.Frequency)).OrderByDescending(s => s.Item2);

        private static void Add(string name, long from) =>
            Spent[name] = Spent.GetValueOrDefault(name) + Stopwatch.GetTimestamp() - from;
    }

    /// <summary>Correções candidatas; ver variants.sh.</summary>
    public static class Variant
    {
        public static readonly bool UsesIndex = Environment.GetEnvironmentVariable("MEDIR_INDICE") == "1";
        public static readonly int MoodEvery = int.Parse(Environment.GetEnvironmentVariable("MEDIR_HUMOR") ?? "1");
    }
}

namespace NovosHorizontes.Domain.Survival
{
    public sealed partial class Colony
    {
        private readonly Dictionary<(int, int), int> _pairs = [];

        /// <summary>A lista de laços só cresce, então o lugar de cada um não muda.</summary>
        private int IndexOf(int one, int other)
        {
            for (var i = _pairs.Count; i < _bonds.Count; i++)
            {
                _pairs[(Math.Min(_bonds[i].FirstId, _bonds[i].SecondId), Math.Max(_bonds[i].FirstId, _bonds[i].SecondId))] = i;
            }

            return _pairs.TryGetValue((Math.Min(one, other), Math.Max(one, other)), out var at) ? at : -1;
        }

        /// <summary>Só na medição: comida ou água vinda de fora, para contar quanto a ilha deixa de produzir.</summary>
        public int Give(ResourceKind resource, int amount)
        {
            _stock[resource] += amount;
            return amount;
        }
    }
}
