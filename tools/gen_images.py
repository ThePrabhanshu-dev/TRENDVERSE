import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = r"D:\T\Trendverse.Web\wwwroot\img"
os.makedirs(OUT, exist_ok=True)


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def diagonal_gradient(w, h, c1, c2):
    img = Image.new("RGB", (w, h), c1)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=lerp(c1, c2, t))
    return img


def radial_glow(img, cx, cy, radius, color, strength=120):
    w, h = img.size
    glow = Image.new("L", (w, h), 0)
    gd = ImageDraw.Draw(glow)
    steps = 60
    for i in range(steps, 0, -1):
        r = radius * i / steps
        v = int(strength * (1 - i / steps) ** 1.6)
        gd.ellipse([cx - r, cy - r, cx + r, cy + r], fill=v)
    glow = glow.filter(ImageFilter.GaussianBlur(radius * 0.12))
    layer = Image.new("RGB", (w, h), color)
    return Image.composite(layer, img, glow)


def load_font(size, bold=True):
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for c in candidates:
        if os.path.exists(c):
            try:
                return ImageFont.truetype(c, size)
            except Exception:
                pass
    return ImageFont.load_default()


def rounded_gradient_tile(w, h):
    base = diagonal_gradient(w, h, (139, 92, 246), (6, 182, 212)).convert("RGBA")
    sheen = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    sd.polygon([(0, h), (w * 0.55, 0), (w * 0.95, 0), (w * 0.35, h)], fill=(255, 255, 255, 26))
    return Image.alpha_composite(base, sheen)


# ---------------- logo.png (512x512) ----------------
logo = rounded_gradient_tile(512, 512)
ld = ImageDraw.Draw(logo)
for (x1, x2, ytop, ybot) in [(96, 150, 280, 400), (186, 240, 220, 400), (276, 330, 300, 400), (366, 420, 180, 400)]:
    ld.rounded_rectangle([x1, ytop, x2, ybot], radius=14, fill=(255, 255, 255, 235))
ld.polygon([(300, 150), (430, 118), (372, 250)], fill=(255, 255, 255, 245))
logo.convert("RGB").save(os.path.join(OUT, "logo.png"), "PNG", optimize=True)

# ---------------- apple-touch-icon.png (180x180) ----------------
icon = rounded_gradient_tile(180, 180)
idd = ImageDraw.Draw(icon)
for (x1, x2, ytop, ybot) in [(34, 56, 108, 150), (68, 90, 88, 150), (102, 124, 116, 150), (136, 158, 78, 150)]:
    idd.rounded_rectangle([x1, ytop, x2, ybot], radius=6, fill=(255, 255, 255, 235))
idd.polygon([(112, 58), (160, 46), (138, 104)], fill=(255, 255, 255, 245))
icon.convert("RGB").save(os.path.join(OUT, "apple-touch-icon.png"), "PNG", optimize=True)

# ---------------- og-cover.png (1200x630) ----------------
W, H = 1200, 630
cover = diagonal_gradient(W, H, (18, 10, 46), (7, 24, 58)).convert("RGB")
cover = radial_glow(cover, 980, 120, 520, (124, 58, 237), 150)
cover = radial_glow(cover, 210, 540, 480, (6, 182, 212), 130)
cover = cover.convert("RGBA")

grid = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gd = ImageDraw.Draw(grid)
for x in range(0, W, 60):
    gd.line([(x, 0), (x, H)], fill=(255, 255, 255, 10))
for y in range(0, H, 60):
    gd.line([(0, y), (W, y)], fill=(255, 255, 255, 10))
cover = Image.alpha_composite(cover, grid)

d = ImageDraw.Draw(cover)
for (cx, cy, cw, chh) in [(880, 300, 250, 96), (940, 430, 190, 70), (120, 90, 150, 60)]:
    d.rounded_rectangle([cx, cy, cx + cw, cy + chh], radius=18, fill=(255, 255, 255, 22), outline=(255, 255, 255, 46))
    d.rounded_rectangle([cx + 18, cy + 26, cx + cw - 40, cy + 40], radius=7, fill=(255, 255, 255, 70))
    d.rounded_rectangle([cx + 18, cy + 52, cx + cw - 90, cy + 62], radius=5, fill=(255, 255, 255, 38))

mark = rounded_gradient_tile(120, 120)
md = ImageDraw.Draw(mark)
for (x1, x2, ytop, ybot) in [(22, 34, 70, 100), (44, 56, 56, 100), (66, 78, 72, 100), (88, 100, 44, 100)]:
    md.rounded_rectangle([x1, ytop, x2, ybot], radius=5, fill=(255, 255, 255, 235))
md.polygon([(74, 42), (104, 34), (90, 70)], fill=(255, 255, 255, 245))
cover.alpha_composite(mark, (88, 150))

f_big = load_font(84)
f_small = load_font(30)
d.text((240, 196), "TRENDVERSE", font=f_big, fill=(255, 255, 255, 255), anchor="lm")
d.text((244, 262), "3D TRENDING TOPICS DISCOVERY", font=f_small, fill=(190, 205, 255, 235), anchor="lm")
d.rounded_rectangle([244, 300, 394, 306], radius=3, fill=(99, 190, 255, 220))
d.text((244, 344), "Live topics  |  18 categories  |  Free public data sources", font=f_small, fill=(175, 190, 230, 200), anchor="lm")

cover.convert("RGB").save(os.path.join(OUT, "og-cover.png"), "PNG", optimize=True)

for f in ("logo.png", "apple-touch-icon.png", "og-cover.png"):
    p = os.path.join(OUT, f)
    print(f, os.path.getsize(p), Image.open(p).size)
