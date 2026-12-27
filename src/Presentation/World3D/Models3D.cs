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
        ["grass_a"] = new(0.45f, 0.44f, 0.41f),
        ["grass_b"] = new(0.35f, 0.35f, 0.34f),
        ["flowers"] = new(0.60f, 0.56f, 0.55f),
    };

    /// <summary>Material dos bichos pequenos; neve e chuva não juntam neles.</summary>
    private const string Critter = "critter";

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

    /// <summary>Uma cópia do material comum sem neve nem chuva, para bichos: nada junta em quem se mexe.</summary>
    public static ShaderMaterial OwnWorn()
    {
        var own = (ShaderMaterial)Worn.Duplicate();
        own.SetShaderParameter("snow", 0f);
        own.SetShaderParameter("wet", 0f);
        own.SetShaderParameter("focus", Vector4.Zero);
        own.SetShaderParameter("seen", default);
        return own;
    }

    private static readonly Dictionary<(string Name, int Look, int Stage), ShaderMaterial> BodyMaterials = [];

    /// <summary>
    /// Material de uma parte do corpo ou da roupa. A pele tem o rosto de cada um, e pele e cabelo mudam com a fase da vida:
    /// 0, adulto; 1, criança; 2, idoso.
    /// </summary>
    public static ShaderMaterial OfBody(string name, int look, int stage)
    {
        var key = name switch { "skin" => (name, look, stage), "hair" => (name, 0, stage), _ => (name, 0, 0) };
        if (BodyMaterials.TryGetValue(key, out var known))
        {
            return known;
        }

        ShaderMaterial made;
        switch (name)
        {
            case "skin":
                made = new ShaderMaterial { Shader = Shader("skin") };
                var face = Texture($"face_{look}");
                made.SetShaderParameter("face", face);

                // O canto da textura é a pele lisa.
                made.SetShaderParameter("bare", face.GetImage().GetPixel(0, 0) with { A = 1f });
                break;
            case "hair":
                made = new ShaderMaterial { Shader = Shader("hair") };
                made.SetShaderParameter("strands", Texture("hair"));
                break;
            default:
                made = OwnWorn();
                if (name == "cloth")
                {
                    made.SetShaderParameter("grain", Texture("cloth"));
                    made.SetShaderParameter("grain_n", Texture("cloth_n"));
                    made.SetShaderParameter("lift", 1.45f);
                }

                break;
        }

        made.SetShaderParameter("stage", stage);
        BodyMaterials[key] = made;
        return made;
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
        else if (name is "stalk" or Critter)
        {
            material.Shader = Shader("frail");
            material.SetShaderParameter("grain", Texture("grain"));
            material.SetShaderParameter("wind", name == Critter ? 0f : 0.05f);
            material.SetShaderParameter("lift", name == Critter ? 1.3f : 2f);
        }
        else if (name == "gull")
        {
            material.Shader = Shader("gull");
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

        material.SetShaderParameter("seen", _seen!);
        Materials[name] = material;
        return material;
    }

    private static Texture2D? _seen;

    /// <summary>O que já se conhece da ilha: o que fica parado em uma célula surge junto com ela.</summary>
    public static void SetVeil(Texture2D seen)
    {
        if (_seen == seen)
        {
            return;
        }

        _seen = seen;
        foreach (var material in Materials.Values)
        {
            material.SetShaderParameter("seen", seen);
        }
    }

    /// <summary>Outono, neve e chuva em tudo o que já foi aberto.</summary>
    public static void SetWeather(float autumn, float snow, float wet)
    {
        foreach (var material in Materials.Where(m => m.Key != Critter).Select(m => m.Value))
        {
            material.SetShaderParameter("autumn", autumn);
            material.SetShaderParameter("snow", snow);
            material.SetShaderParameter("wet", wet);
        }
    }

    /// <summary>Abre as copas e, em um círculo menor, as construções entre a câmera e quem o jogador acompanha.</summary>
    public static void SetFocus(Vector3 place, float radius)
    {
        Worn.SetShaderParameter("focus", new Vector4(place.X, place.Y, place.Z, Mathf.Min(radius * 0.7f, 1.4f)));
        foreach (var name in LeafTints.Keys)
        {
            if (Materials.TryGetValue(name, out var material))
            {
                material.SetShaderParameter("focus", new Vector4(place.X, place.Y, place.Z, radius));
            }
        }
    }
}
