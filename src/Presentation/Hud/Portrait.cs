using System;
using Godot;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// O rosto de um morador, em uma moldura. Os rostos saem dos mesmos modelos do mundo em 3D (tools/art/render_portraits.gd):
/// em portraits.webp, cada coluna é uma aparência e cada linha, uma idade.
/// </summary>
internal sealed partial class Portrait : Control
{
    private const int Side = 192;
    private const int Adult = 0;
    private const int Elder = 1;
    private const int Kid = 2;
    private const int SmallChild = 3;
    private const int KidFrom = 7;

    /// <summary>Até esta idade, o rosto é de criança: aos 12 anos ninguém tem barba.</summary>
    private const int GrownFrom = 16;

    /// <summary>Fundos em tons de terra, um por pessoa, para distinguir quem tem a mesma aparência.</summary>
    private static readonly Color[] Backs =
        [new("5d6b58"), new("6d5a45"), new("4e6470"), new("75604f"), new("5b5566"), new("6b6a48"), new("7a5548"), new("4f6b66")];

    private int _look;
    private int _age;
    private int _id = -1;
    private bool _isFollowed;

    public Portrait(float width, float height)
    {
        CustomMinimumSize = new Vector2(width, height);
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>Folha de desenho de cada pessoa, a mesma do mundo.</summary>
    public static Func<Person, int> LookOf { get; set; } = _ => 0;

    public void Show(Colony colony, Person person)
    {
        var (look, age, isFollowed) = (LookOf(person), AgeOf(colony, person), colony.IsFollowed(person));

        // Duas aparências só existem em gente grande.
        age = look is 7 or 10 && age >= Kid ? Adult : age;
        if ((look, age, isFollowed, person.Id) == (_look, _age, _isFollowed, _id))
        {
            return;
        }

        (_look, _age, _isFollowed, _id) = (look, age, isFollowed, person.Id);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_id < 0)
        {
            return;
        }

        var frame = new Rect2(Vector2.Zero, Size);
        var back = Backs[_id % Backs.Length];
        DrawRect(frame, new Color(0, 0, 0, 0.5f));
        var inside = frame.Grow(-1.5f);
        DrawPolygon([inside.Position, new(inside.End.X, inside.Position.Y), inside.End, new(inside.Position.X, inside.End.Y)],
            [back.Lightened(0.18f), back.Lightened(0.05f), back.Darkened(0.45f), back.Darkened(0.35f)]);

        // O rosto ocupa a moldura inteira; o que sobra dos lados ou em cima fica de fora.
        var ratio = inside.Size.X / inside.Size.Y;
        var part = ratio < 1 ? new Vector2(Side * ratio, Side) : new Vector2(Side, Side / ratio);
        var corner = new Vector2(_look * Side, _age * Side) + new Vector2((Side - part.X) / 2, (Side - part.Y) / 3);
        DrawTextureRectRegion(Sprites.Get("portraits").Texture, inside, new Rect2(corner, part));

        // Quem o jogador acompanha tem a moldura clara; a marca do nome diz o mesmo sem depender da cor.
        DrawRect(frame.Grow(-0.75f), _isFollowed ? MenuStyle.Gold : MenuStyle.OldGold with { A = 0.7f }, false, _isFollowed ? 2.5f : 1.5f);
    }

    private static int AgeOf(Colony colony, Person person) => colony.AgeOf(person) switch
    {
        _ when colony.StageOf(person) == LifeStage.Elder => Elder,
        < KidFrom => SmallChild,
        < GrownFrom => Kid,
        _ => Adult,
    };
}
