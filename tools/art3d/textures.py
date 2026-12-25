#!/usr/bin/env python3
"""Calcula as texturas do mundo em 3D (as do chão repetem sem emenda) e grava em assets/world3d/textures. Nenhuma imagem de terceiros.

Uso: python3 tools/art3d/textures.py. Precisa dos pacotes numpy e pillow.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[2] / "assets" / "world3d" / "textures"
N = 1024


def field(seed, low, high, stretch=(1.0, 1.0), slope=1.0, n=N):
    """Ruído sem emenda, de 0 a 1, com frequências entre low e high; stretch alonga em x ou y."""
    rng = np.random.default_rng(seed)
    fy, fx = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.rfftfreq(n) * n, indexing="ij")
    f = np.hypot(fx * stretch[0], fy * stretch[1])
    keep = np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** slope, 0)
    out = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((n, n))) * keep, s=(n, n))
    a, b = np.percentile(out, (1, 99))
    return np.clip((out - a) / (b - a), 0, 1).astype(np.float32)


def rgb(color):
    return np.array([int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)], dtype=np.float32)


def blend(a, b, t):
    return a + (b - a) * t[..., None]


def write(name, color, size=None):
    image = Image.fromarray((np.clip(color, 0, 1) * 255).astype(np.uint8))
    if size:
        image = image.resize((size, size), Image.LANCZOS)
    image.save(OUT / f"{name}.webp", quality=90, method=6, exact=True)


def save(name, color, height=None, strength=3.0):
    write(name, color)
    if height is not None:
        dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
        dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
        length = np.sqrt(dx * dx + dy * dy + 1)
        normal = np.stack([-dx / length, dy / length, 1 / length], -1) * .5 + .5
        write(f"{name}_n", normal, 512)


def strands(seed, count, length, width, spread):
    """Fios desenhados um sobre o outro ao longo de y; devolve o tom de cada fio."""
    rng = random.Random(seed)
    image = Image.new("L", (N, N), 90)
    draw = ImageDraw.Draw(image)
    for _ in range(count):
        x, y, tall = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(.5, 1.3) * length
        lean, tone = rng.gauss(0, spread) * tall, int(min(255, max(20, rng.gauss(150, 48))))
        for ox in (-N, 0, N):
            if -80 < x + ox < N + 80:
                for oy in (-N, 0):
                    draw.line([(x + ox, y + oy), (x + ox + lean, y + oy + tall)], fill=tone, width=rng.choice(width))
    return np.asarray(image.filter(ImageFilter.GaussianBlur(.6)), dtype=np.float32) / 255


def cells(seed, across, jitter=.38, squash=1.0):
    """Pedras: distância à borda mais próxima e número de cada uma."""
    rng = np.random.default_rng(seed)
    n = N // 2
    down = int(across * squash)
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    x, y = x * across, y * down
    first, second, name = np.full((n, n), 9.), np.full((n, n), 9.), np.zeros((n, n))
    offsets, tones = rng.uniform(-jitter, jitter, (down, across, 2)), rng.random((down, across))
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy
            o = offsets[cy % down, cx % across]
            d = np.hypot(x - cx - .5 - o[..., 0], y - cy - .5 - o[..., 1])
            closer = d < first
            second = np.where(closer, first, np.minimum(second, d))
            name = np.where(closer, tones[cy % down, cx % across], name)
            first = np.where(closer, d, first)
    grow = lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((N, N), Image.BILINEAR))
    return grow(second - first), grow(name)


def ground():
    broad, medium = field(11, 1, 6), field(12, 5, 40)
    blades = strands(13, 26000, 34, (1, 2, 2), .5)
    crossed = strands(14, 26000, 34, (1, 2, 2), .5).T
    leaf = np.where(field(15, 10, 60) > .5, blades, crossed)
    color = blend(rgb("#343b17"), rgb("#8f8f47"), np.clip(leaf * 1.2 - .1, 0, 1))
    color = blend(color, blend(rgb("#5a4a26"), rgb("#b89d5a"), leaf), np.clip(medium * 1.7 - .75, 0, 1) * .7)
    save("grass", color * (.85 + .3 * broad)[..., None], leaf, 3)

    grit = field(16, 60, 500, slope=.4)
    edge, name = cells(17, 26, .45)
    pebble = np.clip((.36 - edge) * -8, 0, 1) * (name > .8)
    color = blend(rgb("#7d6242"), rgb("#c4a47a"), medium * .55 + grit * .45)
    color = blend(color, blend(rgb("#80766a"), rgb("#c0b4a0"), name) * (.8 + .3 * grit)[..., None], pebble)
    save("dirt", color, grit * .35 + medium * .4 + pebble * .5, 4)

    litter = np.clip(strands(18, 30000, 16, (3, 4, 5), 1.2), 0, 1)
    color = blend(rgb("#2a2114"), rgb("#8a6a3c"), litter)
    save("litter", blend(color, color * rgb("#7f9a4c") * 1.3, np.clip(medium * 1.6 - .7, 0, 1)), litter, 4)

    ripple = field(19, 3, 26, (1, 3))
    color = blend(rgb("#a8906a"), rgb("#dcc79e"), grit * .5 + ripple * .5)
    shell = np.clip(field(28, 70, 300, slope=.1) * 9 - 7.9, 0, 1)
    save("sand", blend(color, np.broadcast_to(rgb("#efe4cc"), color.shape), shell * .7), grit * .25 + ripple * .9, 4)

    crack, shard = cells(29, 6, .46)
    rough = field(30, 3, 400, slope=.85)
    color = blend(rgb("#57534c"), rgb("#a39c90"), rough * .7 + shard * .3) * np.clip(.45 + crack * 4, 0, 1)[..., None]
    save("rock", color, rough * 1.4 + np.clip(crack * 5, 0, 1) * .8, 5)

    fine = field(20, 1, 200, slope=1.1)
    save("noise", np.stack([fine, field(21, 1, 200, slope=1.1), field(22, 2, 30)], -1))
    wave = field(23, 3, 60, slope=1.2)
    save("water", np.stack([wave] * 3, -1), wave, 14)
    (OUT / "water.webp").unlink()

    # Mancha e relevo das superfícies gastas dos objetos: cor em r, ruído fino em g.
    grain = field(31, 6, 300, slope=1.05)
    save("grain", np.stack([grain, field(32, 40, 500, slope=.5), grain], -1), grain, 5)


def bark():
    ridge = field(27, 5, 300, (1, 5), .8)
    save("bark", blend(rgb("#2b221a"), rgb("#8d7a64"), np.clip(ridge * 1.3 - .2, 0, 1)), ridge, 7)


def cutout(name, size, paint, color, seed):
    """Folhagem recortada; a cor continua sob o vazio para a borda não escurecer."""
    big = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    paint(ImageDraw.Draw(big), size * 2, random.Random(seed))
    small = np.asarray(big.resize((size, size), Image.LANCZOS)).astype(np.float32) / 255
    alpha = small[..., 3:]
    base = np.broadcast_to(rgb(color), small[..., :3].shape)
    out = np.concatenate([np.where(alpha > .02, small[..., :3] / np.maximum(alpha, .02) * alpha + base * (1 - alpha), base), alpha], -1)
    write(name, out)


def shade(rng, dark, light, t=None):
    t = rng.random() if t is None else t
    c = rgb(dark) + (rgb(light) - rgb(dark)) * t
    return tuple(int(v * 255) for v in c) + (255,)


def leaf(draw, x, y, angle, long, wide, fill, vein):
    c, s = math.cos(angle), math.sin(angle)
    shape = [(0, 0), (.25, .8), (.55, 1), (.82, .55), (1, 0), (.82, -.55), (.55, -1), (.25, -.8)]
    draw.polygon([(x + c * a * long - s * b * wide, y + s * a * long + c * b * wide) for a, b in shape], fill=fill)
    draw.line([(x, y), (x + c * long * .9, y + s * long * .9)], fill=vein, width=2)


def leaves(dark, light, twigs, long):
    """Ponta de galho: raminhos que abrem em leque a partir do pé da textura, com folhas dos dois lados e vãos entre eles."""
    def paint(draw, n, rng):
        for k in range(twigs):
            # Dos de trás, escuros, para os da frente, claros.
            depth = k / (twigs - 1)
            a = -math.pi / 2 + (((k * .618) % 1) - .5) * 2.3 + rng.gauss(0, .08)
            reach = n * (.86 - .34 * abs(a + math.pi / 2)) * rng.uniform(.75, 1.05)
            droop, steps = rng.uniform(.05, .35) * (1 if a > -math.pi / 2 else -1), int(reach / (n * long * .42))
            x, y = n / 2, n * .97
            for j in range(steps):
                t = j / steps
                way = a + droop * t
                x1, y1 = x + math.cos(way) * reach / steps, y + math.sin(way) * reach / steps
                draw.line([(x, y), (x1, y1)], fill=(70, 54, 36, 255), width=max(2, int(n * .008 * (1 - t))))
                x, y = x1, y1
                for side in (-1, 1) if t > .18 else ():
                    size = n * long * rng.uniform(.75, 1.2) * (1 - .3 * t)
                    fill = shade(rng, dark, light, min(1, max(0, .1 + .5 * depth + .3 * t + rng.gauss(0, .1))))
                    leaf(draw, x, y, way + side * rng.uniform(.5, 1.15), size, size * .34, fill, tuple(int(v * .8) for v in fill[:3]) + (255,))
            leaf(draw, x, y, a + droop, n * long, n * long * .34, shade(rng, dark, light, .35 + .5 * depth), (60, 60, 30, 255))
    return paint


def needles(draw, n, rng):
    """Ramo de conífera: talo de baixo para cima, com raminhos e agulhas dos dois lados."""
    draw.line([(n / 2, n), (n / 2, n * .05)], fill=(66, 50, 34, 255), width=10)
    for k in range(17):
        t = k / 17
        y = n * (.98 - .92 * t)
        reach = n * .47 * (1 - t) ** .6 * rng.uniform(.62, 1.05) + n * .03
        for side in (-1, 1):
            a = -math.pi / 2 + side * rng.uniform(.8, 1.05)
            for j in range(int(reach / 9)):
                u = j * 9
                x0, y0 = n / 2 + math.cos(a) * u, y + math.sin(a) * u + (u / n) ** 2 * n * .35
                for s in (-1, 1):
                    b = a + s * rng.uniform(.45, .8)
                    size = n * .03 * rng.uniform(.8, 1.2)
                    draw.line([(x0, y0), (x0 + math.cos(b) * size, y0 + math.sin(b) * size)], fill=shade(rng, "#26351d", "#8a9a55", .15 + .55 * u / reach + rng.uniform(-.1, .2)), width=5)


def blades(dark, light, flowers=None):
    def paint(draw, n, rng):
        for k in range(110):
            t = k / 110
            x, tall = n * (.5 + rng.gauss(0, .15)), n * rng.uniform(.35, .95) * (1 - .35 * t)
            lean, w = rng.gauss(0, .16) * n, n * rng.uniform(.007, .014)
            mid, top = (x + lean * .35, n - tall * .6), (min(n * .97, max(n * .03, x + lean)), n - tall)
            draw.polygon([(x - w, n), (mid[0] - w * .8, mid[1]), top, (mid[0] + w * .8, mid[1]), (x + w, n)], fill=shade(rng, dark, light, min(1, max(0, .2 + .6 * t + rng.gauss(0, .15)))))
            if flowers and k % 9 == 0:
                r = n * .02
                for _ in range(5):
                    dx, dy = rng.gauss(0, r), rng.gauss(0, r)
                    draw.ellipse([top[0] + dx - r * .7, top[1] + dy - r * .7, top[0] + dx + r * .7, top[1] + dy + r * .7], fill=shade(rng, *flowers))
    return paint


def foliage():
    cutout("leaves_a", 512, leaves("#25330f", "#84934a", 15, .085), "#4c5a22", 1)
    cutout("leaves_dry", 512, leaves("#4c2f16", "#a87a42", 14, .085), "#7d5426", 2)
    cutout("leaves_bush", 512, leaves("#1f3012", "#718a4c", 17, .07), "#42582a", 3)
    cutout("needles", 512, needles, "#3d4a28", 4)
    cutout("grass_a", 256, blades("#3f4a1a", "#a5a455"), "#6d7034", 5)
    cutout("grass_b", 256, blades("#6b5a2a", "#d2ba78"), "#a08a4c", 6)
    cutout("flowers", 256, blades("#3f4a1a", "#93994c", ("#c98f2c", "#f0dc8a")), "#6d7034", 7)


def cloth():
    """Pano: em vermelho o desbotado, largo e discreto; em verde os fios da trama. O relevo soma fios e amassados."""
    worn, fine = field(61, 1, 9, slope=1.4), field(62, 40, 400, slope=.5)
    y, x = np.mgrid[0:N, 0:N] / N
    warp, weft = np.sin(x * math.tau * 128), np.sin(y * math.tau * 128)
    weave = np.where((np.floor(x * 128) + np.floor(y * 128)) % 2 > 0, np.abs(warp), np.abs(weft)) * (.75 + .5 * fine)
    crumple = field(63, 2, 14, (1, .45), 1.6)
    save("cloth", np.stack([worn, np.clip(weave, 0, 1), fine], -1), weave * .05 + crumple * 1.6 + fine * .12, 2.2)


def hair():
    """Quatro mechas lado a lado, da raiz, em cima, à ponta: fios de tons variados que rareiam no fim."""
    n, rng = N, random.Random(71)
    lane = n // 4
    tone, alpha = Image.new("L", (n, n), 128), Image.new("L", (n, n), 0)
    paint, cut = ImageDraw.Draw(tone), ImageDraw.Draw(alpha)
    for k in range(4):
        for _ in range(230):
            x = lane * (.5 + max(-.42, min(.42, rng.gauss(0, .21))))
            end = n * min(1, rng.uniform(.62, 1.05) * (1 - .35 * (abs(x / lane - .5) * 2) ** 2))
            start = n * rng.uniform(0, .05)
            drift, wave = rng.gauss(0, .05) * lane, rng.uniform(0, math.tau)
            path = []
            for j in range(15):
                t = j / 14
                path.append((k * lane + min(lane * .96, max(lane * .04, x + drift * t + math.sin(wave + t * 4) * lane * .035 * t)), start + (end - start) * t))
            shade, wide = int(min(255, max(30, rng.gauss(140, 42)))), rng.choice((4, 5, 6, 8))
            for j in range(14):
                w = max(2, round(wide * (1 - .55 * (j / 14) ** 2)))
                paint.line(path[j:j + 2], fill=shade, width=w)
                cut.line(path[j:j + 2], fill=255, width=w)
    tone = tone.filter(ImageFilter.GaussianBlur(.7))
    Image.merge("LA", (tone, alpha.filter(ImageFilter.GaussianBlur(.8)))).convert("RGBA").resize((512, 512), Image.LANCZOS).save(OUT / "hair.webp", quality=90, method=6, exact=True)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for step in (ground, bark, foliage, cloth, hair):
        step()
