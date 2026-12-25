#!/usr/bin/env python3
"""Calcula as texturas da amostra (todas repetem sem emenda) e grava em textures/. Nenhuma imagem de terceiros.

Uso: python3 tools/textures.py. Precisa dos pacotes numpy e pillow.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[1] / "textures"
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


def save(name, color, height=None, strength=3.0):
    Image.fromarray((np.clip(color, 0, 1) * 255).astype(np.uint8)).save(OUT / f"{name}.png")
    if height is not None:
        dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
        dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
        length = np.sqrt(dx * dx + dy * dy + 1)
        normal = np.stack([-dx / length, dy / length, 1 / length], -1) * .5 + .5
        Image.fromarray((normal * 255).astype(np.uint8)).save(OUT / f"{name}_n.png")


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


def thatch():
    tone = strands(1, 15000, 210, (2, 3, 3, 4), .05)
    patch = field(2, 1, 8)
    color = blend(rgb("#4f3a1f"), rgb("#d9b673"), np.clip(tone * 1.25 - .12, 0, 1))
    color = blend(color, color * rgb("#a39a86"), patch * .55)
    save("thatch", color, tone, 4)


def wood():
    """Tábuas gastas ao longo de y: oito por imagem. wood é o mesmo veio, sem as frestas."""
    grain = field(3, 6, 400, (1, 14), .8)
    long = field(4, 2, 60, (1, 10), 1)
    fine = field(5, 60, 500, (1, 22), .3)
    height = grain * .5 + long * .3 + fine * .3
    color = blend(rgb("#2e2118"), rgb("#96795a"), np.clip(height * 1.15 - .1, 0, 1))
    gray = field(6, 1, 12, (1, 3))
    color = blend(color, np.repeat(color.mean(-1, keepdims=True), 3, -1) * rgb("#fff4e4") * 1.08, gray * .55)
    save("wood", color, height, 3)
    x = np.arange(N) / N * 8
    index = np.floor(x).astype(int)
    tone = np.array([.86, 1.1, .95, .78, 1.14, .9, 1.04, .82])[index]
    shift = np.array([0, 330, 710, 120, 540, 860, 240, 620])[index]
    rows = (np.arange(N)[:, None] + shift[None, :]) % N
    color = np.take_along_axis(color, np.repeat(rows[..., None], 3, -1), 0) * tone[None, :, None]
    height = np.take_along_axis(height, rows, 0)
    edge = np.minimum(x - index, index + 1 - x)
    gap = np.clip(edge / .035, 0, 1)
    save("planks", color * (.18 + .82 * gap)[None, :, None], height * .5 + gap[None, :] * .9, 3)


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


def stone():
    edge, name = cells(7, 7, .34, 1.4)
    rough = field(8, 4, 300, slope=.9)
    body = np.clip(edge / .16, 0, 1) ** .6
    color = blend(rgb("#6c665c"), rgb("#a89f8f"), name) * (.62 + .6 * rough)[..., None]
    color = blend(rgb("#3a332a"), color, body)
    save("stone", color, body * .9 + rough * .35, 5)


def shingle():
    """Telhas de madeira em 10 fiadas desencontradas, com o lado de baixo mais escuro."""
    rng = np.random.default_rng(9)
    y, x = np.mgrid[0:N, 0:N] / N
    row = np.floor(y * 10).astype(int)
    across = x * 12 + (row % 2) * .5 + np.array(rng.uniform(-.12, .12, 10))[row]
    col = np.floor(across).astype(int) % 12
    tone, drop = rng.uniform(.62, 1.2, (10, 12))[row, col], rng.uniform(0, .18, (10, 12))[row, col]
    v = y * 10 - row
    gap = np.clip(np.minimum(across % 1, 1 - across % 1) / .06, 0, 1) * np.clip((1 - drop - v) / .07, 0, 1)
    grain = field(10, 8, 400, (1, 12), .7)
    color = blend(rgb("#4c3826"), rgb("#a27c54"), grain) * (tone * (.6 + .4 * v))[..., None]
    save("shingle", color * (.2 + .8 * gap)[..., None], v * .7 * gap + grain * .2, 5)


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

    y = np.arange(N)[:, None] / N
    furrow = (.5 + .5 * np.cos(y * math.tau * 4)) * np.ones((1, N))
    clod = field(19, 12, 200, slope=.7)
    color = blend(rgb("#2f2115"), rgb("#77573a"), np.clip(furrow * .55 + clod * .55, 0, 1))
    save("soil", color, furrow * 1.6 + clod * .7, 6)

    fine = field(20, 1, 200, slope=1.1)
    save("noise", np.stack([fine, field(21, 1, 200, slope=1.1), field(22, 2, 30)], -1))
    wave = field(23, 3, 60, slope=1.2)
    save("water", np.stack([wave] * 3, -1), wave, 14)
    (OUT / "water.png").unlink()


def plaster():
    rough, patch = field(24, 20, 400, slope=.6), field(25, 1, 10)
    save("plaster", blend(rgb("#a8946f"), rgb("#d8c8a4"), patch * .6 + rough * .4), rough * .5, 3)
    weave = field(26, 80, 500, slope=.2)
    save("plain", np.repeat((.86 + .14 * weave * (.6 + .4 * patch))[..., None], 3, -1), weave * .4, 2)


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
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(OUT / f"{name}.png")


def shade(rng, dark, light, t=None):
    t = rng.random() if t is None else t
    c = rgb(dark) + (rgb(light) - rgb(dark)) * t
    return tuple(int(v * 255) for v in c) + (255,)


def leaf(draw, x, y, angle, long, wide, fill, vein):
    c, s = math.cos(angle), math.sin(angle)
    shape = [(0, 0), (.25, .8), (.55, 1), (.82, .55), (1, 0), (.82, -.55), (.55, -1), (.25, -.8)]
    draw.polygon([(x + c * a * long - s * b * wide, y + s * a * long + c * b * wide) for a, b in shape], fill=fill)
    draw.line([(x, y), (x + c * long * .9, y + s * long * .9)], fill=vein, width=2)


def leaves(dark, light, count, long):
    def paint(draw, n, rng):
        for k in range(count):
            # De fora para dentro e do escuro para o claro, como um tufo visto de cima.
            t = k / count
            r, a = n * .40 * math.sqrt(rng.random()) * (1 - .25 * t), rng.uniform(0, math.tau)
            x, y = n / 2 + r * math.cos(a), n / 2 + r * math.sin(a)
            size = n * long * rng.uniform(.7, 1.2)
            fill = shade(rng, dark, light, min(1, max(0, .12 + t * .75 + rng.gauss(0, .14))))
            leaf(draw, x, y, a + rng.gauss(0, .9), size, size * .36, fill, tuple(int(v * .82) for v in fill[:3]) + (255,))
    return paint


def needles(draw, n, rng):
    """Ramo de conífera: talo de baixo para cima, com raminhos e agulhas dos dois lados."""
    draw.line([(n / 2, n), (n / 2, n * .05)], fill=(66, 50, 34, 255), width=10)
    for k in range(34):
        t = k / 34
        y = n * (.98 - .92 * t)
        reach = n * .47 * (1 - t) ** .6 * rng.uniform(.85, 1.05) + n * .03
        for side in (-1, 1):
            a = -math.pi / 2 + side * rng.uniform(.8, 1.05)
            for j in range(int(reach / 9)):
                u = j * 9
                x0, y0 = n / 2 + math.cos(a) * u, y + math.sin(a) * u + (u / n) ** 2 * n * .35
                for s in (-1, 1):
                    b = a + s * rng.uniform(.45, .8)
                    size = n * .042 * rng.uniform(.8, 1.2)
                    draw.line([(x0, y0), (x0 + math.cos(b) * size, y0 + math.sin(b) * size)], fill=shade(rng, "#26351d", "#8a9a55", .15 + .55 * u / reach + rng.uniform(-.1, .2)), width=6)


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
    cutout("leaves_a", 512, leaves("#25330f", "#8c9c42", 250, .11), "#4c5a22", 1)
    cutout("leaves_b", 512, leaves("#3b3d12", "#b4a745", 260, .10), "#6c6a28", 2)
    cutout("leaves_bush", 512, leaves("#1f3012", "#77914a", 340, .085), "#42582a", 3)
    cutout("needles", 512, needles, "#3d4a28", 4)
    cutout("grass_a", 256, blades("#3f4a1a", "#a5a455"), "#6d7034", 5)
    cutout("grass_b", 256, blades("#6b5a2a", "#d2ba78"), "#a08a4c", 6)
    cutout("flowers", 256, blades("#3f4a1a", "#93994c", ("#c98f2c", "#f0dc8a")), "#6d7034", 7)
    cutout("crop", 256, leaves("#24461a", "#8bb04c", 90, .22), "#4c7030", 8)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for step in (thatch, wood, stone, shingle, ground, plaster, bark, foliage):
        step()
