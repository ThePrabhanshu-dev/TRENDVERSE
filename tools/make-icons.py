"""Generates the TRENDVERSE PWA icons from the site's own gradient + mark.

Run from the repository root:  python tools/make-icons.py
"""
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Trendverse.Web", "wwwroot", "img")

VIOLET = (139, 92, 246)
CYAN = (6, 182, 212)
INK = (5, 6, 15)
WHITE = (255, 255, 255)


def gradient(size, start, end):
    """Diagonal violet -> cyan gradient, matching the site logo."""
    image = Image.new("RGB", (size, size), start)
    draw = ImageDraw.Draw(image)
    for step in range(size * 2):
        t = step / (size * 2 - 1)
        colour = tuple(round(start[i] + (end[i] - start[i]) * t) for i in range(3))
        draw.line([(step, 0), (0, step)], fill=colour)
    return image


def rounded_mask(size, radius):
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, size - 1, size - 1], radius=radius, fill=255)
    return mask


def draw_mark(image, size, inset=0.0):
    """The rising 'trend' polyline from the site favicon, scaled to the icon."""
    draw = ImageDraw.Draw(image)
    span = size * (1 - inset * 2)
    origin = size * inset

    points = [
        (0.16, 0.72),
        (0.38, 0.26),
        (0.52, 0.55),
        (0.66, 0.42),
        (0.84, 0.72),
    ]
    scaled = [(origin + x * span, origin + y * span) for x, y in points]

    width = max(2, round(size * 0.075))
    draw.line(scaled, fill=WHITE, width=width, joint="curve")
    for point in scaled:
        r = width * 0.62
        draw.ellipse([point[0] - r, point[1] - r, point[0] + r, point[1] + r], fill=WHITE)


def build_icon(size, maskable=False):
    base = gradient(size, VIOLET, CYAN)

    if maskable:
        # Maskable icons are cropped by the platform, so the mark sits inside the safe zone.
        draw_mark(base, size, inset=0.22)
        return base

    radius = round(size * 0.24)
    icon = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    icon.paste(base, (0, 0), rounded_mask(size, radius))
    draw_mark(icon, size, inset=0.1)
    return icon


def main():
    os.makedirs(OUT, exist_ok=True)

    for size, name in ((192, "icon-192.png"), (512, "icon-512.png")):
        build_icon(size).save(os.path.join(OUT, name), optimize=True)

    build_icon(512, maskable=True).save(os.path.join(OUT, "icon-maskable-512.png"), optimize=True)

    # Apple wants a flat, non-transparent 180x180 tile.
    apple = build_icon(180).convert("RGB")
    apple.save(os.path.join(OUT, "apple-touch-icon.png"), optimize=True)

    print("icons written to", OUT)


if __name__ == "__main__":
    main()
