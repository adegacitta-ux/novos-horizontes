using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Um desenho e o ponto dele que fica no chão, em pixels do jogo.</summary>
public sealed record Sprite(Texture2D Texture, Vector2 Anchor)
{
    /// <summary>Pontos do arquivo por pixel do jogo, para o zoom continuar nítido.</summary>
    public const float ImportScale = 4f;

    public Vector2 Size => Texture.GetSize() / ImportScale;

    public Rect2 At(Vector2 ground, float scale = 1f) => new(ground - (Anchor * scale), Size * scale);
}

/// <summary>Um quadro de uma folha: o pedaço da imagem e onde desenhá-lo a partir do apoio, em pixels do jogo.</summary>
/// <param name="Grip">Nas pessoas, onde a mão ou o ombro segura a carga, a partir do chão.</param>
/// <param name="Drop">No que se leva, o quanto ele desce abaixo da mão.</param>
public readonly record struct Frame(Rect2 Region, Rect2 At, Vector2 Grip, float Drop);

/// <summary>Aparência de uma pessoa, a mesma por toda a vida; os filhos puxam a pele e o cabelo dos pais.</summary>
/// <param name="IsGray">Se já chega grisalha à ilha; ninguém nasce assim, e essas não têm desenho de criança.</param>
public sealed record PersonLook(string Skin, string Hair, bool IsGray);

/// <summary>Desenhos de assets/sprites, gerados pelos programas de tools/art.</summary>
public static class Sprites
{
    private const string LooksPath = "res://data/sprites/looks.json";
    private const string HeldLayout = "res://data/sprites/held.json";

    /// <summary>Grupos de folhas de pessoas: adultos, crianças de até 6 anos, crianças maiores e idosos.</summary>
    private static readonly string[] Groups = ["people", "child", "kid", "elder", "expecting"];

    /// <summary>Ponto de cada desenho que fica no chão. As folhas, com vários quadros, não têm um só.</summary>
    private static readonly Dictionary<string, Vector2> Anchors = new()
    {
        ["pine_a"] = new(26, 74),
        ["pine_b"] = new(26, 74),
        ["oak"] = new(36, 74),
        ["pine_a_winter"] = new(26, 74),
        ["pine_b_winter"] = new(26, 74),
        ["oak_autumn"] = new(36, 74),
        ["oak_bare"] = new(36, 74),
        ["bush_autumn"] = new(25, 31),
        ["bush_winter"] = new(25, 31),
        ["stump"] = new(13, 13),
        ["bush"] = new(25, 31),
        ["berry"] = new(4, 5),
        ["rock_large"] = new(41, 60),
        ["rock_small"] = new(33, 34),
        ["tuft_a"] = new(10, 12),
        ["tuft_b"] = new(10, 12),
        ["flowers_a"] = new(12, 13),
        ["flowers_b"] = new(12, 13),
        ["pebbles"] = new(12, 9),
        ["dune_grass_a"] = new(18, 26),
        ["dune_grass_b"] = new(18, 26),
        ["fern_a"] = new(22, 20),
        ["fern_b"] = new(22, 20),
        ["mushrooms_a"] = new(10, 11),
        ["mushrooms_b"] = new(10, 11),
        ["fallen_log"] = new(34, 28),
        ["edge_grass_a"] = new(22, 30),
        ["edge_grass_b"] = new(22, 30),
        ["bramble_a"] = new(26, 25),
        ["bramble_b"] = new(26, 25),
        ["wrack_a"] = new(34, 22),
        ["wrack_b"] = new(34, 22),
        ["driftwood_a"] = new(32, 24),
        ["driftwood_b"] = new(32, 24),
        ["reeds_a"] = new(16, 40),
        ["reeds_b"] = new(16, 40),
        ["wind_tree_a"] = new(30, 56),
        ["wind_tree_b"] = new(30, 56),
        ["crab_0"] = new(12, 12),
        ["crab_1"] = new(12, 12),
        ["wader_stand"] = new(19, 26),
        ["wader_step"] = new(19, 26),
        ["wader_peck"] = new(19, 26),
        ["wader_fly_0"] = new(19, 26),
        ["wader_fly_1"] = new(19, 26),
        ["songbird_stand"] = new(15, 16),
        ["songbird_peck"] = new(15, 16),
        ["songbird_fly_0"] = new(15, 16),
        ["songbird_fly_1"] = new(15, 16),
        ["butterfly_a"] = new(7, 5),
        ["butterfly_b"] = new(7, 5),
        ["butterfly_c"] = new(7, 5),
        ["duck_swim"] = new(17, 17),
        ["duck_dabble"] = new(17, 17),
        ["frog_sit"] = new(13, 12),
        ["frog_leap"] = new(13, 12),
        ["storehouse"] = new(70, 125),
        ["cabin_0"] = new(67, 114),
        ["cabin_1"] = new(67, 114),
        ["cabin_2"] = new(67, 114),
        ["cabin_3"] = new(67, 114),
        ["cabin_4"] = new(67, 114),
        ["cabin_5"] = new(67, 114),
        ["cabin_work_0_back"] = new(67, 114),
        ["cabin_work_0_front"] = new(67, 114),
        ["cabin_work_1_back"] = new(67, 114),
        ["cabin_work_1_front"] = new(67, 114),
        ["cabin_work_2_back"] = new(67, 114),
        ["cabin_work_2_front"] = new(67, 114),
        ["tent_0"] = new(48, 57),
        ["tent_1"] = new(48, 57),
        ["tent_2"] = new(48, 57),
        ["tent_3"] = new(48, 57),
        ["tent_4"] = new(48, 57),
        ["tent_5"] = new(48, 57),
        ["storehouse_work_0"] = new(70, 125),
        ["storehouse_work_1"] = new(70, 125),
        ["storehouse_work_2"] = new(70, 125),
        ["storehouse_work_3"] = new(70, 125),
        ["storehouse_work_4"] = new(70, 125),
        ["storehouse_work_5"] = new(70, 125),
        ["tent_ground"] = new(48, 57),
        ["tent_work_0"] = new(48, 57),
        ["tent_work_1"] = new(48, 57),
        ["tent_work_2"] = new(48, 57),
        ["fire_0"] = new(16, 30),
        ["fire_1"] = new(16, 30),
        ["fire_2"] = new(16, 30),
        ["home_rug"] = new(48, 52),
        ["home_line"] = new(48, 52),
        ["home_garden"] = new(48, 52),
        ["sapling"] = new(12, 23),
        ["barrel"] = new(10, 20),
        ["basket"] = new(12, 15),
        ["logs"] = new(17, 18),
        ["stones"] = new(15, 17),
        ["fish_basket"] = new(12, 15),
        ["tool_rack"] = new(38, 59),
        ["rack_axe"] = new(38, 59),
        ["rack_hammer"] = new(38, 59),
        ["rack_spear"] = new(38, 59),
        ["rack_rod"] = new(38, 59),
        ["rack_knife"] = new(38, 59),
        ["rack_net"] = new(38, 59),
        ["rack_bucket"] = new(38, 59),
        ["rack_basket"] = new(38, 59),
        ["seat_log_0"] = new(32, 28),
        ["seat_log_1"] = new(32, 28),
        ["seat_log_2"] = new(32, 28),
        ["seat_log_3"] = new(32, 28),
        ["workbench"] = new(38, 45),
        ["workbench_work_0"] = new(38, 45),
        ["workbench_work_1"] = new(38, 45),
        ["market"] = new(48, 98),
        ["market_work_0"] = new(48, 98),
        ["market_work_1"] = new(48, 98),
        ["workshop"] = new(54, 103),
        ["workshop_work_0"] = new(54, 103),
        ["workshop_work_1"] = new(54, 103),
        ["workshop_work_2"] = new(54, 103),
        ["bank"] = new(54, 116),
        ["bank_work_0"] = new(54, 116),
        ["bank_work_1"] = new(54, 116),
        ["bank_work_2"] = new(54, 116),
        ["board"] = new(42, 90),
        ["board_1"] = new(42, 90),
        ["board_2"] = new(42, 90),
        ["board_3"] = new(42, 90),
        ["board_work_0"] = new(42, 90),
        ["board_work_1"] = new(42, 90),
        ["workblock"] = new(16, 21),
        ["benches"] = new(30, 30),
        ["benches_work_0"] = new(30, 30),
        ["benches_work_1"] = new(30, 30),
        ["bench_a"] = new(31, 27),
        ["bench_b"] = new(31, 27),
        ["rabbit_0"] = new(17, 25),
        ["rabbit_1"] = new(17, 25),
        ["boar_0"] = new(27, 36),
        ["boar_1"] = new(27, 36),
        ["wolf_0"] = new(33, 46),
        ["wolf_1"] = new(33, 46),
        ["hen_0"] = new(13, 21),
        ["hen_1"] = new(13, 21),
        ["hen_pale_0"] = new(13, 21),
        ["hen_pale_1"] = new(13, 21),
        ["pig_0"] = new(25, 32),
        ["pig_1"] = new(25, 32),
        ["eggs"] = new(12, 15),
        ["torch"] = new(14, 56),
        ["torch_work"] = new(14, 56),
        ["flame_0"] = new(16, 30),
        ["flame_1"] = new(16, 30),
        ["flame_2"] = new(16, 30),
        ["hen_house_back"] = new(70, 74),
        ["hen_house_front"] = new(70, 74),
        ["hen_house_work_0"] = new(70, 74),
        ["hen_house_work_1"] = new(70, 74),
        ["pig_pen_back"] = new(70, 74),
        ["pig_pen_front"] = new(70, 74),
        ["pig_pen_work_0"] = new(70, 74),
        ["pig_pen_work_1"] = new(70, 74),
        ["field_back"] = new(70, 74),
        ["field_front"] = new(70, 74),
        ["field_work_0"] = new(70, 74),
        ["field_work_1"] = new(70, 74),
        ["field_soil_0"] = new(36, 24),
        ["field_soil_1"] = new(36, 24),
        ["field_soil_2"] = new(36, 24),
        ["corn_0"] = new(40, 102),
        ["corn_0b"] = new(40, 102),
        ["corn_1"] = new(40, 102),
        ["corn_1b"] = new(40, 102),
        ["corn_2"] = new(40, 102),
        ["corn_2b"] = new(40, 102),
        ["corn_3"] = new(40, 102),
        ["corn_3b"] = new(40, 102),
        ["corn"] = new(12, 15),
        ["icon_field"] = new(12, 12),
        ["icon_animals"] = new(12, 12),
        ["hides"] = new(15, 17),
        ["fish"] = new(14, 8),
        ["meat"] = new(12, 15),
        ["fire_out"] = new(16, 30),
        ["fire_work"] = new(16, 30),
        ["camp_mark"] = new(12, 40),
        ["boat"] = new(62, 88),
        ["boat_adrift"] = new(62, 88),
        ["reef"] = new(62, 88),
        ["wreck_0"] = new(62, 88),
        ["wreck_1"] = new(62, 88),
        ["wreck_2"] = new(62, 88),
        ["wreck_1_bare"] = new(62, 88),
        ["wreck_2_bare"] = new(62, 88),
        ["vow"] = new(22, 36),
        ["litter_a"] = new(22, 18),
        ["litter_b"] = new(22, 18),
        ["relic_paper"] = new(20, 24),
        ["relic_paper_sand"] = new(20, 17),
        ["relic_crate"] = new(24, 25),
        ["relic_prow"] = new(34, 38),
        ["relic_board"] = new(42, 54),
        ["rabbit_down"] = new(19, 20),
        ["boar_down"] = new(32, 30),
        ["rabbit_dressed"] = new(22, 17),
        ["boar_dressed"] = new(38, 27),
        ["stretched_hide"] = new(36, 27),
        ["wolf_den"] = new(44, 46),
        ["street_sign"] = new(22, 40),
        ["grave"] = new(17, 29),
        ["icon_hammer"] = new(12, 12),
        ["icon_priorities"] = new(12, 12),
        ["icon_mood_content"] = new(12, 12),
        ["icon_mood_calm"] = new(12, 12),
        ["icon_mood_tense"] = new(12, 12),
        ["icon_mood_stressed"] = new(12, 12),
        ["icon_mood_grief"] = new(12, 12),
        ["icon_people"] = new(12, 12),
        ["icon_chronicle"] = new(12, 12),
        ["icon_coins"] = new(12, 12),
        ["icon_follow"] = new(12, 12),
        ["icon_water"] = new(12, 12),
        ["icon_food"] = new(12, 12),
        ["icon_wood"] = new(12, 12),
        ["icon_stone"] = new(12, 12),
        ["icon_axe"] = new(12, 12),
        ["icon_bucket"] = new(12, 12),
        ["icon_basket"] = new(12, 12),
        ["icon_rod"] = new(12, 12),
        ["icon_net"] = new(12, 12),
        ["icon_fish"] = new(12, 12),
        ["icon_knife"] = new(12, 12),
        ["icon_spear"] = new(12, 12),
        ["icon_coat"] = new(12, 12),
        ["icon_hide"] = new(12, 12),
        ["icon_hunt"] = new(12, 12),
        ["icon_demolish"] = new(12, 12),
        ["icon_sound"] = new(12, 12),
        ["icon_mute"] = new(12, 12),
    };

    private static readonly Dictionary<(string Group, string Pose, bool HasCoat, bool IsBack), Frame> PersonFrames = LoadPersonFrames();
    private static readonly Dictionary<string, Frame> HeldFrames = LoadFrames(HeldLayout);
    private static readonly Dictionary<string, Sprite> Loaded = [];
    private static readonly Dictionary<string, Sprite?> LoadedSnowy = [];

    /// <summary>Cópia dos desenhos já apontados pelo cursor, para saber onde têm tinta.</summary>
    private static readonly Dictionary<Texture2D, Image?> Pixels = [];

    /// <summary>Se o desenho tem tinta neste ponto, de 0 a 1, e não só a folga transparente em volta.</summary>
    public static bool IsSolid(Texture2D texture, Vector2 at)
    {
        if (!Pixels.TryGetValue(texture, out var image))
        {
            image = texture.GetImage();
            Pixels[texture] = image;
        }

        return image is null || image.IsEmpty() || image.GetPixel(
            Math.Clamp((int)(at.X * image.GetWidth()), 0, image.GetWidth() - 1),
            Math.Clamp((int)(at.Y * image.GetHeight()), 0, image.GetHeight() - 1)).A > 0.2f;
    }

    public static Sprite Get(string name)
    {
        if (!Loaded.TryGetValue(name, out var sprite))
        {
            sprite = new Sprite(GD.Load<Texture2D>(PathOf(name)), AnchorOf(name));
            Loaded[name] = sprite;
        }

        return sprite;
    }

    /// <summary>Todas as camadas e obras das casas têm o mesmo quadro (DWELLING, em tools/art/render_scenery.py).</summary>
    private static Vector2 AnchorOf(string name) => name.StartsWith("dw_", StringComparison.Ordinal) ? new Vector2(58, 120) : Anchors.GetValueOrDefault(name);

    /// <summary>O mesmo desenho coberto de neve; nulo se a neve não para nele.</summary>
    public static Sprite? Snowy(string name)
    {
        if (!LoadedSnowy.TryGetValue(name, out var sprite))
        {
            // As folhas secas ficam debaixo da neve do inverno; sobre a copa do outono ela não para.
            var file = $"{name switch { "oak_bare" => "oak", "bush_autumn" => "bush", _ => name }}_winter";
            sprite = name != "oak" && ResourceLoader.Exists(PathOf(file)) ? new Sprite(GD.Load<Texture2D>(PathOf(file)), AnchorOf(name)) : null;
            LoadedSnowy[name] = sprite;
        }

        return sprite;
    }

    /// <summary>Cores de cada aparência, na ordem das folhas.</summary>
    public static IReadOnlyList<PersonLook> Looks { get; } =
        JsonSerializer.Deserialize<List<PersonLook>>(FileAccess.GetFileAsString(LooksPath), JsonSerializerOptions.Web)!;

    /// <summary>Pedaço das folhas de um grupo, como people_N.webp, com a pose, e onde desenhá-lo em relação ao chão, em pixels do jogo.</summary>
    public static Frame PersonFrame(string group, string pose, bool hasCoat, bool isBack) => PersonFrames[(group, pose, hasCoat, isBack)];

    public static bool HasPersonFrame(string group, string pose) => PersonFrames.ContainsKey((group, pose, false, false));

    /// <summary>Pedaço da folha held.png com o que alguém leva nas mãos, em relação à mão.</summary>
    public static Frame HeldFrame(string name, bool isBack) => HeldFrames[isBack ? $"back_{name}" : name];

    private static Dictionary<(string Group, string Pose, bool HasCoat, bool IsBack), Frame> LoadPersonFrames()
    {
        var frames = new Dictionary<(string, string, bool, bool), Frame>();
        foreach (var group in Groups)
        {
            foreach (var (key, frame) in LoadFrames($"res://data/sprites/{group}.json"))
            {
                var hasCoat = key.StartsWith("coat_", StringComparison.Ordinal);
                var name = hasCoat ? key["coat_".Length..] : key;
                var isBack = name.StartsWith("back_", StringComparison.Ordinal);
                frames[(group, isBack ? name["back_".Length..] : name, hasCoat, isBack)] = frame;
            }
        }

        return frames;
    }

    /// <summary>
    /// Lê a arrumação de uma folha: lugar, tamanho e ponto de apoio de cada quadro, em pontos da imagem. Depois vêm, nas pessoas,
    /// o ponto em que seguram a carga e, no que elas levam, o quanto ele desce abaixo da mão.
    /// </summary>
    private static Dictionary<string, Frame> LoadFrames(string path)
    {
        var frames = new Dictionary<string, Frame>();
        foreach (var (key, box) in JsonSerializer.Deserialize<Dictionary<string, float[]>>(FileAccess.GetFileAsString(path))!)
        {
            var size = new Vector2(box[2], box[3]);
            frames[key] = new Frame(
                new Rect2(new Vector2(box[0], box[1]), size),
                new Rect2(-new Vector2(box[4], box[5]) / Sprite.ImportScale, size / Sprite.ImportScale),
                (box.Length > 7 ? new Vector2(box[6], box[7]) : Vector2.Zero) / Sprite.ImportScale,
                box.Length == 7 ? box[6] / Sprite.ImportScale : 0f);
        }

        return frames;
    }

    /// <summary>Os desenhos do mundo vêm de modelos 3D, em PNG, e as folhas das pessoas, em WebP; os ícones são SVG.</summary>
    private static string PathOf(string name)
    {
        var kind = name[..Math.Max(0, name.IndexOf('_'))];
        return $"res://assets/sprites/{name}.{(kind == "icon" ? "svg" : name is "portraits" or "pictures" || Groups.Contains(kind) ? "webp" : "png")}";
    }

    /// <summary>Desenho de um recurso, igual no estoque e nas tarefas.</summary>
    public static Texture2D Icon(ResourceKind resource) => resource switch
    {
        ResourceKind.Water => Icon("water"),
        ResourceKind.Food => Icon("food"),
        ResourceKind.Stone => Icon("stone"),
        ResourceKind.Hide => Icon("hide"),
        _ => Icon("wood"),
    };

    public static Texture2D Icon(ToolKind tool) => tool switch
    {
        ToolKind.FishingRod => Icon("rod"),
        _ => Icon(tool.ToString().ToLowerInvariant()),
    };

    public static Texture2D Icon(MoodLevel mood) => Icon($"mood_{mood.ToString().ToLowerInvariant()}");

    /// <summary>O rosto ao lado do nome: triste, e não irritado, em quem está mal por luto.</summary>
    public static Texture2D Icon(MoodLevel mood, Feeling? feeling) =>
        feeling is { Cause: MoodCause.Grief, Level: MoodLevel.Tense or MoodLevel.Stressed } ? Icon("mood_grief") : Icon(mood);

    public static Texture2D Icon(string name) => Get($"icon_{name}").Texture;

    /// <summary>Número estável para variar os desenhos por posição, de 0 a <paramref name="count"/> - 1.</summary>
    public static int Vary(int x, int y, int salt, int count)
    {
        var hash = unchecked((uint)((x * 73856093) ^ (y * 19349663) ^ (salt * 83492791)));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
        return (int)((hash ^ (hash >> 16)) % (uint)count);
    }
}
