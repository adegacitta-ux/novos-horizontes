using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A moradia em cada etapa: barraca, cabana e casa, e a obra que sobe em volta de quem ainda dorme ali.</summary>
public partial class ColonyView
{
    /// <summary>Quantos desenhos tem a obra de cada etapa.</summary>
    public const int HomeWorks = 3;

    /// <summary>Desenho da moradia, com a cor de quem mora nela.</summary>
    public string HomeLook(Building home)
    {
        var look = home.OwnerId is { } id && _colony!.FindPerson(id) is { } owner ? TentLookOf(owner) : 0;
        return $"{NameOf(home.Stage)}_{look}";
    }

    /// <summary>Desenho da moradia de uma pessoa, para os painéis; as crianças moram com os pais. Nulo para quem ainda não tem uma.</summary>
    public Texture2D? HomePictureOf(Person person) =>
        _colony!.Buildings.FirstOrDefault(b => b is { Kind: BuildingKind.Tent, IsComplete: true } && b.Shelters(person.Id)) is { } home
            ? Sprites.Get(HomeLook(home)).Texture : null;

    /// <summary>Desenho da obra em volta da moradia; nulo sem obra.</summary>
    public string? HomeWorkLook(Building home) => home.Rebuild is { } next
        ? $"{NameOf(next)}_work_{Math.Min((int)((SiteOf(home).Raised ?? 0f) * HomeWorks), HomeWorks - 1)}"
        : null;

    /// <summary>Se há alguém dentro, dormindo ou se protegendo.</summary>
    public bool IsSleepingIn(Building home) => _colony!.People.Any(p => home.Shelters(p.Id) && IsInsideTent(p));

    /// <summary>A fumaça sai com gente em casa e frio lá fora: pela chaminé ou, onde não há uma, pelo alto do telhado e da lona.</summary>
    public bool HasChimneySmoke(Building home) => home.Rebuild is null && IsSleepingIn(home) && !_colony!.IsDark(home)
        && (_colony.IsHearthBurning(home) || (home.Stage == HomeStage.House && (_colony.IsNight || _colony.Season == Season.Winter)));

    /// <summary>Quem leva a lenha da noite para casa: um dos adultos, sempre o mesmo.</summary>
    private Person? FirewoodCarrierOf(Building home) => _colony!.IsHearthBurning(home)
        ? _colony.People.FirstOrDefault(p => p.IsAlive && _colony.CanWork(p) && _colony.TentOf(p) == home) : null;

    /// <summary>Se a pessoa vai para casa com a lenha da noite nos braços.</summary>
    private bool IsTakingFirewoodHome(Person person) =>
        person is { Cargo: null, StepTarget: not null, Order.Kind: OrderKind.Rest } && _colony!.Time.Hour >= _colony.Rules.NightStartHour
        && _colony.TentOf(person) is { } home && FirewoodCarrierOf(home) == person;

    /// <summary>Se a lenha da noite já está ao lado da porta: só depois que alguém chega com ela.</summary>
    public bool HasFirewoodPile(Building home) => home is { Kind: BuildingKind.Tent, IsComplete: true, Rebuild: null }
        && FirewoodCarrierOf(home) is { } carrier && IsInsideTent(carrier);

    /// <summary>Quanto da luz de dentro se vê: sem fogo, só um resto de vela.</summary>
    public float IndoorLight(Building home) => _colony!.IsDark(home) ? 0.25f : 1f;

    /// <summary>Do lado da porta, fora do caminho de quem entra.</summary>
    private static readonly Vector2 FirewoodSpot = new(-27f, 9f);

    private static string NameOf(HomeStage stage) => stage switch { HomeStage.House => "house", HomeStage.Cabin => "cabin", _ => "tent" };

    /// <summary>Altura do desenho, para o que fica acima dele.</summary>
    private static float TopOf(Building home) => Math.Max(TopOf(home.Stage), TopOf(home.Rebuild ?? HomeStage.Tent));

    private static float TopOf(HomeStage stage) => stage switch { HomeStage.House => 72f, HomeStage.Cabin => 62f, _ => 52f };

    /// <summary>De onde pende a placa do ofício: a ponta da cumeeira de cada etapa.</summary>
    private static Vector2 SignHookOf(HomeStage stage) => stage switch { HomeStage.House => new(18, -42), HomeStage.Cabin => new(18, -38), _ => new(11, -40) };

    private void DrawHome(Building home, Vector2 at)
    {
        var work = HomeWorkLook(home);
        if (work is not null)
        {
            DrawSprite($"{work}_back", at);
        }

        DrawSprite(HomeLook(home), at, 1f, WearOf(home));
        if (IsSleepingIn(home))
        {
            DrawOccupied(home.Stage, at, IndoorLight(home));
        }

        if (HasFirewoodPile(home))
        {
            DrawSprite("logs", at + FirewoodSpot, 0.55f);
        }

        if (work is not null)
        {
            DrawSprite($"{work}_front", at);
            if (SiteOf(home).HasPile)
            {
                DrawSprite("logs", at + new Vector2(-34f, 6f), 0.8f);
            }

            var top = TopOf(home) + 6f;
            DrawWorkBadge(at + new Vector2(-27, 2 - top), at + new Vector2(-16, -top), (float)home.WorkDone / _colony!.WorkRuleOf(home).WorkMinutes);
            return;
        }

        DrawRepairSign(home, at - new Vector2(0, TopOf(home)));
        if (HasChimneySmoke(home))
        {
            DrawChimneySmoke(at + home.Stage switch { HomeStage.House => new Vector2(-12, -56), HomeStage.Cabin => new Vector2(0, -50), _ => new Vector2(0, -42) }, home.Id, home.Stage == HomeStage.House ? 1f : 0.6f);
        }
    }

    /// <summary>Luz de lanterna: pela abertura da barraca, ou pela janela e pelas frestas da porta.</summary>
    private void DrawOccupied(HomeStage stage, Vector2 at, float strength)
    {
        var flicker = 1f + (0.08f * Mathf.Sin((float)(_clock * 5) + at.X));

        // Perto da fogueira a luz dela já soma verde; ali o brilho é mais vermelho, para não sair amarelo.
        var green = Mathf.Lerp(0.34f, 0.72f, Mathf.Clamp(at.DistanceTo(_toWorld(_colony!.Camp)) / 300f, 0f, 1f));
        var glow = new Color(1.5f * flicker, green * flicker, 0.18f, (_colony!.IsNight ? 0.8f : 0.22f) * strength);
        if (stage == HomeStage.Tent)
        {
            DrawPolygon(
                [at + new Vector2(13, -20), at + new Vector2(10, 9), at + new Vector2(20, 3)],
                [glow with { A = glow.A * 0.15f }, glow, glow with { A = glow.A * 0.7f }]);
            return;
        }

        var window = at + (stage == HomeStage.House ? new Vector2(-16.5f, -10f) : new Vector2(-17.5f, -6.5f));
        DrawPolygon(
            [window + new Vector2(-3.6f, -5.4f), window + new Vector2(3.6f, -1.8f), window + new Vector2(3.6f, 5.4f), window + new Vector2(-3.6f, 1.8f)],
            [glow, glow, glow with { A = glow.A * 0.8f }, glow with { A = glow.A * 0.8f }]);
        var sill = at + new Vector2(12, 8);
        DrawLine(sill, sill + new Vector2(8, -4), glow with { A = glow.A * 0.7f }, 1f, true);
    }

    private void DrawChimneySmoke(Vector2 chimney, int seed, float strength)
    {
        for (var i = 0; i < 4; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * 0.13) + (i / 4.0) + (seed * 0.23), 1.0);
            var puff = chimney + new Vector2((rise * 11f) + (Mathf.Sin((rise * 6f) + i) * 2f), -rise * 34f);
            var size = 2.5f + (rise * 8f);
            DrawTextureRect(SoftDot, new Rect2(puff - (Vector2.One * size), Vector2.One * size * 2f), false, new Color(0.7f, 0.69f, 0.66f, 0.38f * strength * (1f - rise)));
        }
    }
}
