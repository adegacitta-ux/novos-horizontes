using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>Modelos, texturas e materiais do mundo em 3D, gerados pelos programas de tools/art3d. Cada um é aberto uma vez.</summary>
public static class Models3D
{
    private const string Folder = "res://assets/world3d";

    /// <summary>Materiais de folhagem, com o tom que combina a textura com a luz.</summary>
    private static readonly Dictionary<string, Vector3> LeafTints = new()
    {
        ["leaves_a"] = new(0.62f, 0.58f, 0.60f),
        ["leaves_dry"] = new(0.72f, 0.62f, 0.55f),
        ["leaves_bush"] = new(0.70f, 0.64f, 0.64f),
        ["needles"] = new(0.80f, 0.76f, 0.80f),
        ["grass_a"] = new(0.56f, 0.53f, 0.50f),
        ["grass_b"] = new(0.44f, 0.43f, 0.42f),
        ["flowers"] = new(0.60f, 0.56f, 0.55f),
    };

    private static readonly Dictionary<string, Mesh> Meshes = [];
    private static readonly Dictionary<string, ShaderMaterial> Materials = [];

    public static Texture2D Texture(string name) => GD.Load<Texture2D>($"{Folder}/textures/{name}.webp");

    public static Shader Shader(string name) => GD.Load<Shader>($"{Folder}/shaders/{name}.gdshader");

    public static PackedScene Scene(string name) => GD.Load<PackedScene>($"{Folder}/models/{name}.glb");

    /// <summary>O material das superfícies gastas, comum a quase tudo.</summary>
    public static ShaderMaterial Worn => Material("worn");

    public static Mesh Get(string name)
    {
        if (!Meshes.TryGetValue(name, out var mesh))
        {
            var scene = Scene(name).Instantiate();
            mesh = scene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().First().Mesh;
            Paint(mesh);
            scene.Free();
            Meshes[name] = mesh;
        }

        return mesh;
    }

    /// <summary>Troca os materiais do arquivo pelos do jogo, que têm o mesmo nome.</summary>
    public static void Paint(Mesh mesh)
    {
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            if (mesh.SurfaceGetMaterial(i) is not ShaderMaterial)
            {
                mesh.SurfaceSetMaterial(i, Material(mesh.SurfaceGetMaterial(i).ResourceName));
            }
        }
    }

    /// <summary>O material comum para corpos: a neve não junta em quem se mexe.</summary>
    public static ShaderMaterial Body { get; } = OwnWorn();

    /// <summary>Uma cópia de <see cref="Body"/>, para quem precisa de um valor só seu.</summary>
    public static ShaderMaterial OwnWorn()
    {
        var own = (ShaderMaterial)Worn.Duplicate();
        own.SetShaderParameter("snow", 0f);
        own.SetShaderParameter("wet", 0f);
        return own;
    }

    public static ShaderMaterial Material(string name)
    {
        if (Materials.TryGetValue(name, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial();
        if (LeafTints.TryGetValue(name, out var tint))
        {
            var isGrass = name.StartsWith("grass", StringComparison.Ordinal) || name == "flowers";
            material.Shader = Shader("leaf");
            material.SetShaderParameter("albedo", Texture(name));
            material.SetShaderParameter("tint", tint);
            material.SetShaderParameter("wind", isGrass ? 0.05f : 0.09f);
            material.SetShaderParameter("rooted", isGrass ? 1f : 0f);
        }
        else if (name == "bark")
        {
            var bark = new ShaderMaterial { Shader = Shader("bark") };
            bark.SetShaderParameter("albedo", Texture("bark"));
            bark.SetShaderParameter("relief", Texture("bark_n"));
            material = bark;
        }
        else
        {
            material.Shader = Shader("worn");
            material.SetShaderParameter("grain", Texture("grain"));
            material.SetShaderParameter("grain_n", Texture("grain_n"));
        }

        Materials[name] = material;
        return material;
    }

    /// <summary>Outono, neve e chuva em tudo o que já foi aberto.</summary>
    public static void SetWeather(float autumn, float snow, float wet)
    {
        foreach (var material in Materials.Values)
        {
            material.SetShaderParameter("autumn", autumn);
            material.SetShaderParameter("snow", snow);
            material.SetShaderParameter("wet", wet);
        }
    }

    /// <summary>Abre as copas entre a câmera e quem o jogador acompanha.</summary>
    public static void SetFocus(Vector3 place, float radius)
    {
        foreach (var name in LeafTints.Keys)
        {
            if (Materials.TryGetValue(name, out var material))
            {
                material.SetShaderParameter("focus", new Vector4(place.X, place.Y, place.Z, radius));
            }
        }
    }
}
