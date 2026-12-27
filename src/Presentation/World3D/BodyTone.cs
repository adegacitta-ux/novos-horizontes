using Godot;
using NovosHorizontes.Presentation.Survival;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>Como o humor e o cansaço mudam o corpo, somados ao jeito de cada um.</summary>
/// <param name="Lean">Quanto o tronco se inclina para a frente.</param>
/// <param name="Nod">Quanto a cabeça baixa.</param>
/// <param name="Arms">Balanço dos braços; 1 é o normal.</param>
/// <param name="Hands">Quanto as mãos sobem ao andar: braços mais dobrados.</param>
/// <param name="Stride">Comprimento da passada; mais curta, os passos vêm mais juntos.</param>
/// <param name="Glances">Quanto a cabeça se mexe para os lados.</param>
/// <param name="Fist">Quanto a mão vazia se fecha.</param>
public readonly record struct BodyTone(float Lean, float Nod, float Arms, float Hands, float Stride, float Glances, float Fist)
{
    public static BodyTone Of(Bearing bearing) => bearing switch
    {
        Bearing.Glad => new(-0.035f, -0.12f, 1.2f, 0.015f, 1.06f, 1.4f, 0.25f),
        Bearing.Tense => new(0.035f, 0.04f, 0.55f, 0.075f, 0.86f, 2.4f, 0.6f),
        Bearing.Angry => new(0.1f, 0.1f, 1.15f, 0.045f, 1.08f, 0.6f, 0.9f),
        Bearing.Sad => new(0.095f, 0.48f, 0.4f, -0.005f, 0.88f, 0.4f, 0.2f),
        Bearing.Weary => new(0.15f, 0.3f, 0.55f, -0.01f, 0.84f, 0.6f, 0.2f),
        _ => new(0f, 0f, 1f, 0f, 1f, 1f, 0.3f),
    };

    public static BodyTone Mix(BodyTone a, BodyTone b, float t) => new(
        Mathf.Lerp(a.Lean, b.Lean, t), Mathf.Lerp(a.Nod, b.Nod, t), Mathf.Lerp(a.Arms, b.Arms, t), Mathf.Lerp(a.Hands, b.Hands, t),
        Mathf.Lerp(a.Stride, b.Stride, t), Mathf.Lerp(a.Glances, b.Glances, t), Mathf.Lerp(a.Fist, b.Fist, t));
}
