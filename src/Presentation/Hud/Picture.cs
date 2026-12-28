using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma ferramenta ou construção, fotografada do mundo em 3D (tools/art/render_pictures.gd): em pictures.webp, uma coluna
/// por desenho, primeiro as ferramentas e depois as construções, na ordem dos tipos.
/// </summary>
internal static class Picture
{
    private const int Side = 192;

    public static TextureRect Of(ToolKind kind, Vector2 size) => At((int)kind, size);

    public static TextureRect Of(BuildingKind kind, Vector2 size) => At(Enum.GetValues<ToolKind>().Length + (int)kind, size);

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

    private static TextureRect At(int column, Vector2 size) =>
        Of(new AtlasTexture { Atlas = Sprites.Get("pictures").Texture, Region = new Rect2(column * Side, 0, Side, Side), FilterClip = true }, size);
}
