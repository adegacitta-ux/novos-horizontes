using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A vila que passa dos primeiros moradores: quem decide se cabe mais gente é a comida que sobrou no inverno, e os
/// canteiros novos nascem dessa conta.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Canteiros combinados com quem lidera e ainda não abertos.</summary>
    private int _fieldsToOpen;

    public int FieldsToOpen => _fieldsToOpen;

    /// <summary>Se o último inverno e o tempo até a colheita deixaram comida de sobra: só assim a vila aceita passar do tamanho de antes.</summary>
    public bool HadFoodToSpare => YearFoodLow >= Rules.Growth.WinterDays * 10;

    /// <summary>Quantos canteiros a vila de hoje pede. O primeiro ensina; os outros vêm depois de uma colheita.</summary>
    public int FieldsWanted => _chronicle.Exists(e => e.Kind == ChronicleKind.FirstHarvest)
        ? Math.Max(1, (LivingCount + PeoplePerField - 1) / PeoplePerField)
        : 1;

    /// <summary>A vila que viu o fundo do armazém planta mais do que a que sempre teve sobra.</summary>
    private int PeoplePerField => HadFoodToSpare ? Rules.Growth.PeoplePerField : Rules.Growth.HungryPeoplePerField;

    /// <summary>Quantos canteiros novos cabem na proposta desta primavera.</summary>
    public int FieldsInProposal => Math.Min(Rules.Growth.FieldsPerSpring, FieldsWanted - _buildings.Count(b => b.Kind == BuildingKind.Field));

    /// <summary>Se ainda cabe gente: até o limite de antes, sempre; daí em diante, conforme o último inverno.</summary>
    private bool HasRoomFor(int people, int limit) => people < limit || (people < Rules.Growth.MaxPeople && HadFoodToSpare);

    private bool IsFieldShort => IsFieldKnown && CanStillSow && _winterLow <= Rules.Fields.LeanDays * 10 && FieldsInProposal > 0;

    /// <summary>Dado o sim, a vila abre os canteiros combinados sem perguntar de novo, um atrás do outro, enquanto dá para semear.</summary>
    private void OpenFields()
    {
        if (_fieldsToOpen == 0 || Time.Minute != 0 || IsNight)
        {
            return;
        }

        if (!CanStillSow || !ProposesWorks)
        {
            _fieldsToOpen = 0;
            return;
        }

        if (HasReachedLimit(BuildingKind.Field) || _buildings.Exists(b => b is { Kind: BuildingKind.Field, IsComplete: false })
            || !CanSpare(Rules.Buildings[BuildingKind.Field]))
        {
            return;
        }

        if (ChooseFieldSite() is { } cell && Place(BuildingKind.Field, cell) == CommandResult.Ok)
        {
            _fieldsToOpen--;
        }
    }

    /// <summary>
    /// Uma ferramenta de trabalho de que a vila tem menos do que pede o tamanho dela, com todas em uso agora. Só com o que sobra:
    /// quarenta pessoas não podem esperar por uma vara só, nem o jogador precisa lembrar disso.
    /// </summary>
    private ToolKind? ToolInDemand()
    {
        var wanted = 1 + ((LivingCount - 1) / Rules.Growth.PeoplePerTool);
        return _tools.GroupBy(t => t.Kind)
            .Where(g => Rules.Tools[g.Key] is { Node: not null } or { ForBuilding: true })
            .Where(g => g.Count() < wanted && g.All(t => t.HolderId is not null) && CanCraft(g.Key) == CommandResult.Ok && CanSpare(Rules.Tools[g.Key]))
            .OrderBy(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => (ToolKind?)g.Key).FirstOrDefault();
    }

    private bool CanSpare(ToolRule rule) =>
        _stock[ResourceKind.Wood] >= rule.WoodCost + ReservedOf(ResourceKind.Wood) + FirewoodPerNight
        && _stock[ResourceKind.Stone] >= rule.StoneCost + ReservedOf(ResourceKind.Stone);

    /// <summary>Se a pessoa passa o tempo livre na frente de casa, como faz quem mora em uma vila em que já não cabem todos na roda.</summary>
    public bool IsAtOwnDoor(Person person) => !IsNight && IsBiggerThanCircle && TentOf(person) is { IsComplete: true } home
        && person.Position != home.Position && IsSettledNear(person, home.Position, 1);

    /// <summary>Se há mais gente do que lugares para sentar juntos.</summary>
    private bool IsBiggerThanCircle => IsSettlement && LivingCount > BenchSeats.Length + Seats.Length;

    /// <summary>Um lugar na frente de casa, para quem não achou assento; nulo se a vila ainda cabe na roda ou se não há espaço.</summary>
    private GridPosition? DoorstepFor(Person person)
    {
        if (!IsBiggerThanCircle || IsNight || person.IsVisitor || TentOf(person) is not { IsComplete: true } home)
        {
            return null;
        }

        return Neighbors(home.Position)
            .Where(c => Map.Contains(c) && IsOpenGround(c))
            .OrderBy(IsTrail).ThenBy(c => c.DistanceTo(LeisurePosition)).ThenBy(c => c.X).ThenBy(c => c.Y)
            .Cast<GridPosition?>().FirstOrDefault(c => CanReach(person, c!.Value));
    }

    /// <summary>Terra encostada nos canteiros que já existem, com um carreiro no meio: a lavoura fica em um lugar só.</summary>
    private GridPosition? ChooseFieldSite()
    {
        var fields = _buildings.Where(b => b.Kind == BuildingKind.Field).ToList();
        var size = Rules.Buildings[BuildingKind.Field].Size;
        return Map.Positions()
            .Where(c => c.DistanceTo(Camp) > 2 && c.DistanceTo(Camp) <= Rules.Growth.FieldReach && IsFree(c))
            .Where(c => FootprintOf(c, size).All(g => !IsTrail(g) && _buildings.TrueForAll(b => DistanceTo(b, g) >= 2)))
            .OrderBy(c => fields.Count == 0 ? 0 : fields.Min(f => f.Position.DistanceTo(c)))
            .ThenBy(c => c.DistanceTo(Camp)).ThenBy(c => c.X).ThenBy(c => c.Y)
            .Cast<GridPosition?>()
            .FirstOrDefault(c => CheckGround(BuildingKind.Field, c!.Value) == CommandResult.Ok);
    }
}
