namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// A vila que cresce: passada a população que cada regra já aceitava, só há lugar para mais gente quando, do inverno ao
/// fim do verão, sobrou comida, e a comida só acompanha se houver mais terra plantada.
/// </summary>
public sealed record GrowthRule
{
    /// <summary>O máximo que a ilha recebe, por mais comida que haja.</summary>
    public required int MaxPeople { get; init; }

    /// <summary>Dias de comida que precisam ter sobrado no pior momento, do último inverno ao fim do verão, para a vila aceitar mais gente.</summary>
    public required int WinterDays { get; init; }

    /// <summary>Quantas pessoas pedem um canteiro.</summary>
    public required int PeoplePerField { get; init; }

    /// <summary>O mesmo, na vila em que a comida desceu abaixo de WinterDays.</summary>
    public required int HungryPeoplePerField { get; init; }

    /// <summary>Quantos canteiros novos a vila abre em uma primavera, no máximo.</summary>
    public required int FieldsPerSpring { get; init; }

    /// <summary>Até onde, a partir da fogueira, o grupo procura terra para os canteiros, em células.</summary>
    public required int FieldReach { get; init; }

    /// <summary>Quantos canteiros encostados formam uma fileira; o seguinte começa outra, com um carreiro no meio.</summary>
    public required int FieldsPerRow { get; init; }

    /// <summary>Até onde, a partir da fogueira, o chão fica livre para o grupo se juntar, em células.</summary>
    public required int PlazaRadius { get; init; }

    /// <summary>Quantas pessoas dividem uma ferramenta de cada tipo; acima disso, o grupo faz outra quando todas estão em uso.</summary>
    public required int PeoplePerTool { get; init; }

    internal bool IsValid => MaxPeople > 0 && WinterDays >= 0 && PeoplePerField >= HungryPeoplePerField && HungryPeoplePerField > 0 && FieldsPerSpring > 0 && FieldReach > PlazaRadius && FieldsPerRow > 0 && PlazaRadius >= 1 && PeoplePerTool > 0;
}
