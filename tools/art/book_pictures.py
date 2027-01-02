"""As gravuras do livro e do jornal: fotos do jogo em 3D passadas a tinta e aquarela.

Uso: python3 tools/art/book_pictures.py foto.jpg assets/book/camp.webp [x y largura altura]

A foto é uma captura da tela sem a interface, em qualquer tamanho; os quatro números escolhem um pedaço dela.
Sem argumentos, refaz o grão do papel, assets/book/paper.webp. Precisa de `pip install opencv-python-headless numpy`.
"""
import sys

import cv2
import numpy as np

WIDTH, HEIGHT = 1200, 760


def noise(rng, shape, sigma):
    blur = cv2.GaussianBlur(rng.normal(0, 1, shape).astype(np.float32), (0, 0), sigma)
    return blur / np.abs(blur).max()


def paint(source, target, box=None):
    rng = np.random.default_rng(3)
    photo = cv2.imread(source)
    if photo is None:
        sys.exit(f"não abriu: {source}")
    if box:
        x, y, w, h = box
        photo = photo[y:y + h, x:x + w]
    h, w = photo.shape[:2]
    zoom = max(WIDTH / w, HEIGHT / h)
    photo = cv2.resize(photo, None, fx=zoom, fy=zoom, interpolation=cv2.INTER_CUBIC)
    y, x = (photo.shape[0] - HEIGHT) // 2, (photo.shape[1] - WIDTH) // 2
    photo = photo[y:y + HEIGHT, x:x + WIDTH]

    # Manchas de cor chapada, claras e com menos saturação, como tinta diluída.
    wash = cv2.pyrMeanShiftFiltering(cv2.resize(photo, (WIDTH // 2, HEIGHT // 2)), 9, 22)
    wash = cv2.resize(wash, (WIDTH, HEIGHT), interpolation=cv2.INTER_CUBIC)
    wash = cv2.edgePreservingFilter(wash, flags=1, sigma_s=20, sigma_r=.35).astype(np.float32) / 255
    wash = np.clip(wash, 0, 1) ** .62
    grey = wash.mean(2, keepdims=True)
    wash = grey + (wash - grey) * .78
    paper = np.array([0xc0, 0xd9, 0xe8], np.float32) / 255
    wash = (wash * .86 + .14) * paper * 1.06 * (1 + .10 * noise(rng, (HEIGHT, WIDTH), 14)[..., None])

    # O traço a pena, onde a luz muda depressa.
    light = cv2.cvtColor(cv2.bilateralFilter(photo, 7, 45, 7), cv2.COLOR_BGR2GRAY)
    edge = cv2.GaussianBlur(light, (0, 0), 1.0).astype(np.float32) - cv2.GaussianBlur(light, (0, 0), 2.2).astype(np.float32)
    ink = np.clip((-edge - 1.0) / 9, 0, 1)[..., None] * .85
    wash = wash * (1 - ink) + np.array([0x1c, 0x2a, 0x3c], np.float32) / 255 * ink

    # A borda irregular deixa o papel aparecer.
    yy, xx = np.mgrid[0:HEIGHT, 0:WIDTH].astype(np.float32)
    inside = np.minimum(np.minimum(xx, WIDTH - 1 - xx) / WIDTH * 1.5, np.minimum(yy, HEIGHT - 1 - yy) / HEIGHT)
    inside += noise(rng, (HEIGHT, WIDTH), 9) * .02 + noise(rng, (HEIGHT, WIDTH), 34) * .04
    alpha = np.clip((inside - .045) / .035, 0, 1)
    cv2.imwrite(target, np.dstack([np.clip(wash, 0, 1) * 255, alpha * 255]).astype(np.uint8), [cv2.IMWRITE_WEBP_QUALITY, 84])


def paint_paper(target, side=512):
    """Manchas marrons quase transparentes, que se repetem sem emenda."""
    rng = np.random.default_rng(5)
    stain = np.zeros((side, side), np.float32)
    for sigma, weight in ((3, .12), (9, .2), (26, .35), (60, .33)):
        grain = np.tile(rng.normal(0, 1, (side, side)).astype(np.float32), (3, 3))
        grain = cv2.GaussianBlur(grain, (0, 0), sigma)[side:2 * side, side:2 * side]
        stain += weight * grain / np.abs(grain).max()
    alpha = np.clip(stain * 1.1 + .02, 0, 1) * .42 * 255
    color = [np.full((side, side), value, np.float32) for value in (0x26, 0x52, 0x73)]
    cv2.imwrite(target, np.dstack([*color, alpha]).astype(np.uint8), [cv2.IMWRITE_WEBP_QUALITY, 80])


if __name__ == "__main__":
    if len(sys.argv) == 1:
        paint_paper("assets/book/paper.webp")
    elif len(sys.argv) in (3, 7):
        paint(sys.argv[1], sys.argv[2], [int(n) for n in sys.argv[3:]] or None)
    else:
        sys.exit(__doc__)
