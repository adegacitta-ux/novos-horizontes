using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O corpo conforme a idade: as crianças crescem um pouco a cada ano, e o filho puxa aos pais.</summary>
public partial class ColonyView
{
    /// <summary>Altura das figuras das folhas child e kid, em relação à do adulto.</summary>
    private const float SmallFigure = 0.6f;
    private const float KidFigure = 0.77f;
    private const int KidFrom = 7;
    private const float ElderHeight = 0.9f;

    /// <summary>Altura do adulto em relação ao modelo de 1,75 m: com ela, ele passa pela porta das casas.</summary>
    public const float Stature = 0.9f;

    /// <summary>As folhas de pessoas foram feitas maiores que o resto do 2D; isto as traz para a medida das construções.</summary>
    private const float SheetSize = 0.83f * Stature;

    /// <summary>Altura em cada ano de vida, em relação à do adulto.</summary>
    private static readonly float[] HeightByAge =
        [0.42f, 0.46f, 0.5f, 0.55f, 0.59f, 0.63f, 0.67f, 0.71f, 0.74f, 0.77f, 0.8f, 0.83f, 0.87f, 0.9f, 0.93f, 0.95f, 0.97f, 0.99f];

    private readonly Dictionary<int, int> _familyLooks = [];

    /// <summary>Tom da voz: agudo na criança pequena e cada vez mais perto do adulto.</summary>
    public float PitchOf(Person person) => IsChild(person) ? 1.75f - (0.6f * HeightOf(_colony!.AgeOf(person))) : 1f;

    /// <summary>Tamanho de cada bicho em relação ao desenho dele, para o coelho não chegar ao joelho de ninguém.</summary>
    public static float SizeOf(AnimalKind kind) => kind switch
    {
        AnimalKind.Rabbit => 0.58f,
        AnimalKind.Hen => 0.72f,
        AnimalKind.Wolf => 0.82f,
        _ => 0.88f,
    };

    private static float HeightOf(int age) => age < HeightByAge.Length ? HeightByAge[Math.Max(age, 0)] : 1f;

    private bool IsChild(Person person) => _colony!.StageOf(person) == LifeStage.Child;

    /// <summary>Se a criança corre de um lado para o outro, brincando.</summary>
    private bool IsPlaying(Person person) => Arrival is null && person.Order?.Kind == OrderKind.Move && IsChild(person) && !_colony!.IsRaining;

    /// <summary>Folhas que mostram a pessoa nesta idade, e o tamanho em que são desenhadas.</summary>
    private (string Group, float Scale) SheetOf(Person person)
    {
        var age = _colony!.AgeOf(person);
        return _colony.StageOf(person) switch
        {
            LifeStage.Child when age < KidFrom => ("child", SheetSize * HeightOf(age) / SmallFigure),
            LifeStage.Child => ("kid", SheetSize * HeightOf(age) / KidFigure),
            LifeStage.Elder => ("elder", SheetSize),
            _ when ShowsBelly(person) => ("expecting", SheetSize),
            _ => ("people", SheetSize * HeightOf(age)),
        };
    }

    /// <summary>Altura da figura em relação à do adulto, para o que aparece em cima da cabeça.</summary>
    private float TallnessOf(Person person) =>
        SheetSize * (_colony!.StageOf(person) == LifeStage.Elder ? ElderHeight : HeightOf(_colony.AgeOf(person)));

    /// <summary>
    /// Aparência de quem nasceu aqui: a mais próxima da mistura dos pais, diferente da deles e da dos irmãos e, se houver
    /// outra parecida, da de quem já vivia no assentamento. Depende só de quem veio antes: não muda ao salvar e carregar.
    /// </summary>
    private int FamilyLookOf(Person person)
    {
        if (_familyLooks.TryGetValue(person.Id, out var known))
        {
            return known;
        }

        var parents = _colony!.ParentsOf(person).Select(p => Sprites.Looks[LookOf(p)]).ToList();
        var bornAt = (person.BirthDay - 1L) * GameTime.MinutesPerDay;
        var taken = Enumerable.Range(1, person.Id - 1).Select(_colony.FindPerson).OfType<Person>()
            .Where(p => (p.DiedAt ?? p.DepartedAt ?? long.MaxValue) > bornAt)
            .Select(LookOf).ToHashSet();
        var family = _colony.ParentsOf(person).SelectMany(p => _colony.ChildrenOf(p).Where(c => c.Id < person.Id).Append(p))
            .Select(LookOf).ToHashSet();
        var skin = Blend([.. parents.Select(l => new Color(l.Skin))]);
        var hairs = parents.Where(l => !l.IsGray).DefaultIfEmpty(parents[0]).ToList();
        var hair = hairs[Sprites.Vary(person.Id, 0, 53, hairs.Count)].Hair;
        var look = Enumerable.Range(0, PersonLooks)
            .Where(i => !Sprites.Looks[i].IsGray && i % 2 == 1 == person.IsWoman)
            .OrderBy(i => (Difference(new Color(Sprites.Looks[i].Skin), skin) * 3f)
                + Difference(new Color(Sprites.Looks[i].Hair), new Color(hair)) + (family.Contains(i) ? 1f : taken.Contains(i) ? 0.35f : 0f))
            .First();
        _familyLooks[person.Id] = look;
        return look;
    }

    private static Color Blend(IReadOnlyList<Color> colors) =>
        colors.Aggregate(new Color(0, 0, 0), (sum, c) => sum + c) / colors.Count;

    private static float Difference(Color a, Color b) =>
        new Vector3(a.R - b.R, a.G - b.G, a.B - b.B).Length();
}
