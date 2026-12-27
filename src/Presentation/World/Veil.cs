using System;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>
/// Quanto cada célula já aparece, de 0 (coberta) a 1. A regra descobre a célula de uma vez; aqui ela surge aos poucos, para a
/// neblina recuar e nada pular na tela. É uma textura só, com um ponto por célula, igual para o 2D e o 3D.
/// </summary>
public sealed class Veil
{
    private const float Seconds = 0.9f;

    private Colony? _colony;
    private int _version;
    private bool _isMoving;
    private float[] _seen = [];
    private byte[] _pixels = [];
    private (int Width, int Height) _size;

    /// <summary>Vermelho: o quanto a célula aparece. Verde: o mesmo, suavizado com as vizinhas, para a borda da neblina.</summary>
    public ImageTexture Texture { get; private set; } = new();

    /// <summary>O mesmo para o mar além do mapa, que só se abre com a ilha inteira conhecida.</summary>
    public float Beyond { get; private set; } = 1f;

    /// <summary>Se já não há neblina nenhuma.</summary>
    public bool IsLifted => Beyond >= 1f;

    /// <summary>Passa a seguir esta partida; o que já foi visto nela aparece de uma vez.</summary>
    public void Show(Colony colony)
    {
        _colony = colony;
        _size = (colony.Map.Width, colony.Map.Height);
        _seen = new float[_size.Width * _size.Height];
        _pixels = new byte[_seen.Length * 2];
        Beyond = colony.HasUnseenLand ? 0f : 1f;
        Move(1f);
        using var image = Draw();
        Texture = ImageTexture.CreateFromImage(image);
    }

    public void Advance(double delta)
    {
        if (_colony is null || (!_isMoving && _colony.RevealVersion == _version))
        {
            return;
        }

        Move((float)delta / Seconds);
        // Uma imagem por quadro enquanto a neblina recua: sem soltá-la aqui, elas se juntam até o coletor de memória passar.
        using var image = Draw();
        Texture.Update(image);
    }

    public float SeenAt(GridPosition cell) => _seen.Length == 0 ? 1f
        : _seen[(Math.Clamp(cell.Y, 0, _size.Height - 1) * _size.Width) + Math.Clamp(cell.X, 0, _size.Width - 1)];

    private void Move(float step)
    {
        _version = _colony!.RevealVersion;
        _isMoving = false;
        for (var i = 0; i < _seen.Length; i++)
        {
            if (_seen[i] < 1f && _colony.IsRevealed(new GridPosition(i % _size.Width, i / _size.Width)))
            {
                _seen[i] = Mathf.Min(1f, _seen[i] + step);
                _isMoving |= _seen[i] < 1f;
            }
        }

        if (!_colony.HasUnseenLand && Beyond < 1f)
        {
            Beyond = Mathf.Min(1f, Beyond + step);
            _isMoving |= Beyond < 1f;
        }
    }

    private Image Draw()
    {
        for (var y = 0; y < _size.Height; y++)
        {
            for (var x = 0; x < _size.Width; x++)
            {
                var sum = 0f;
                for (var k = 0; k < 9; k++)
                {
                    sum += SeenAt(new GridPosition(x + (k % 3) - 1, y + (k / 3) - 1));
                }

                var at = ((y * _size.Width) + x) * 2;
                _pixels[at] = (byte)Mathf.RoundToInt(_seen[at / 2] * 255f);
                _pixels[at + 1] = (byte)Mathf.RoundToInt(sum / 9f * 255f);
            }
        }

        return Image.CreateFromData(_size.Width, _size.Height, false, Image.Format.Rg8, _pixels);
    }
}
