using System.Runtime.CompilerServices;
using System.Reflection;
using NovosHorizontes.Domain.Survival;
using Xunit.Abstractions;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

/// <summary>
/// Emits a reflection-based inventory of Colony state for the manual save-completeness audit.
/// The test deliberately writes only to xUnit output; it does not create files or mutate the game.
/// </summary>
public sealed class ColonyFieldInventoryTests
{
    private readonly ITestOutputHelper _output;

    public ColonyFieldInventoryTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Inventario_de_campos_e_propriedades_de_Colony()
    {
        var type = typeof(Colony);

        _output.WriteLine($"Tipo: {type.FullName}");
        _output.WriteLine("=== Campos de instância ===");
        foreach (var field in type
            .GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OrderBy(field => field.Name, StringComparer.Ordinal))
        {
            var visibility = VisibilityOf(field);
            var modifiers = new List<string>();
            if (field.IsInitOnly) modifiers.Add("readonly");
            if (field.IsLiteral) modifiers.Add("const");
            if (field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)) modifiers.Add("compiler-generated");

            _output.WriteLine(
                $"{field.FieldType.FullName} {field.Name} ({visibility}{FormatModifiers(modifiers)})");
        }

        _output.WriteLine("=== Campos estáticos ===");
        var staticFields = type
            .GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .OrderBy(field => field.Name, StringComparer.Ordinal)
            .ToArray();

        if (staticFields.Length == 0)
        {
            _output.WriteLine("(nenhum)");
        }

        foreach (var field in staticFields)
        {
            var risk = field.IsLiteral
                ? "const"
                : field.IsInitOnly && IsKnownImmutable(field.FieldType)
                    ? "static readonly; tipo conhecido como imutável"
                    : field.IsInitOnly
                        ? "ATENÇÃO: static readonly; conteúdo/instância deve ser inspecionado"
                        : "RISCO: static mutável; investigar compartilhamento entre instâncias";

            _output.WriteLine($"{field.FieldType.FullName} {field.Name} — {risk}");
        }

        _output.WriteLine("=== Propriedades de instância ===");
        foreach (var property in type
            .GetProperties(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OrderBy(property => property.Name, StringComparer.Ordinal))
        {
            var accessors = property.GetAccessors(nonPublic: true);
            var visibility = string.Join(
                ",",
                accessors.Select(accessor => $"{(accessor.ReturnType == typeof(void) ? "set" : "get")}:{VisibilityOf(accessor)}"));

            _output.WriteLine(
                $"{property.PropertyType.FullName} {property.Name} ({visibility})" +
                (property.GetIndexParameters().Length > 0 ? " [indexador]" : ""));
        }

        _output.WriteLine("=== Resumo ===");
        _output.WriteLine($"Campos de instância: {type.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length}");
        _output.WriteLine($"Campos estáticos: {staticFields.Length}");
        _output.WriteLine($"Propriedades de instância: {type.GetProperties(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length}");
    }

    private static string VisibilityOf(FieldInfo field) =>
        field.IsPublic ? "public" :
        field.IsFamily ? "protected" :
        field.IsAssembly ? "internal" :
        field.IsFamilyOrAssembly ? "protected internal" :
        field.IsFamilyAndAssembly ? "private protected" : "private";

    private static string VisibilityOf(MethodInfo method) =>
        method.IsPublic ? "public" :
        method.IsFamily ? "protected" :
        method.IsAssembly ? "internal" :
        method.IsFamilyOrAssembly ? "protected internal" :
        method.IsFamilyAndAssembly ? "private protected" : "private";

    private static string FormatModifiers(IReadOnlyCollection<string> modifiers) =>
        modifiers.Count == 0 ? string.Empty : $", {string.Join(", ", modifiers)}";

    // This is intentionally conservative. Unknown reference types are not assumed immutable.
    private static bool IsKnownImmutable(Type type) =>
        type.IsPrimitive ||
        type.IsEnum ||
        type == typeof(string) ||
        type == typeof(decimal) ||
        type == typeof(DateTime) ||
        type == typeof(DateTimeOffset) ||
        type == typeof(TimeSpan) ||
        type == typeof(Guid) ||
        type == typeof(Uri);
}
