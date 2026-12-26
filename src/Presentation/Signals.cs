using Godot;

namespace NovosHorizontes.Presentation;

/// <summary>
/// As cores que dizem se algo vai bem. Diferem também no claro e no escuro, para quem não distingue o verde do vermelho, e
/// nunca vêm sozinhas: junto delas há sempre um sinal ou uma palavra.
/// </summary>
public static class Signals
{
    public static readonly Color Good = new("5b8c94");
    public static readonly Color Low = new("f4d470");
    public static readonly Color Critical = new("d9441f");

    /// <summary>Para textos sobre o fundo escuro dos painéis.</summary>
    public static readonly Color GoodText = new("86b3b9");
    public static readonly Color BadText = new("f0b060");
}
