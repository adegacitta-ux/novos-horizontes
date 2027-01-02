using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma ferramenta, construção ou mantimento, fotografado do mundo em 3D (tools/art/render_pictures.gd): em pictures.webp, uma coluna
/// por desenho: ferramentas, construções e recursos, na ordem dos tipos, e no fim o que chega ao estoque de outro jeito.
/// </summary>
internal static class Picture
{
    private const int Side = 192;

    private static readonly int Buildings = Enum.GetValues<ToolKind>().Length;
    private static readonly int Resources = Buildings + Enum.GetValues<BuildingKind>().Length;
    private static readonly int Extras = Resources + Enum.GetValues<ResourceKind>().Length;

    public static TextureRect Of(ToolKind kind, Vector2 size) => At((int)kind, size);

    public static TextureRect Of(BuildingKind kind, Vector2 size) => At(Buildings + (int)kind, size);

    public static Texture2D TextureOf(ResourceKind kind) => Cut(Resources + (int)kind);

    /// <summary>O que entrou ou saiu do estoque, e por qual caminho.</summary>
    public static TextureRect Of(StockFlow flow, ResourceKind resource, Vector2 size) => flow switch
    {
        StockFlow.Fished => At(Extras, size),
        StockFlow.Butchered when resource == ResourceKind.Food => At(Extras + 1, size),
        StockFlow.Eggs => At(Extras + 2, size),
        StockFlow.Harvested => At(Extras + 3, size),
        StockFlow.Salvaged => Of(Sprites.Icon("demolish"), size),
        StockFlow.Bought => Of(BuildingKind.Market, size),
        StockFlow.Consumed or StockFlow.Shared or StockFlow.Feast => Of(Sprites.Icon("people"), size),
        StockFlow.Campfire or StockFlow.Hearths => Of(Sprites.Icon("fire"), size),
        StockFlow.Torches => Of(BuildingKind.Torch, size),
        StockFlow.Construction or StockFlow.Repairs => Of(Sprites.Icon("hammer"), size),
        StockFlow.Tools => Of(Sprites.Icon(resource == ResourceKind.Hide ? "coat" : "axe"), size),
        StockFlow.Homes => Of(Sprites.Icon("camp"), size),
        StockFlow.AnimalFeed or StockFlow.Wolves => Of(Sprites.Icon("animals"), size),
        StockFlow.Fields => Of(Sprites.Icon("field"), size),
        _ => Of(TextureOf(resource), size),
    };

    /// <summary>Um ícone no mesmo lugar em que ficaria um desenho.</summary>
    public static TextureRect Of(Texture2D icon, Vector2 size) => new()
    {
        Texture = icon,
        CustomMinimumSize = size,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private static TextureRect At(int column, Vector2 size) => Of(Cut(column), size);

    private static AtlasTexture Cut(int column) =>
        new() { Atlas = Sprites.Get("pictures").Texture, Region = new Rect2(column * Side, 0, Side, Side), FilterClip = true };
}
