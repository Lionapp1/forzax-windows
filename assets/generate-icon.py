#!/usr/bin/env python3
"""forzaX uygulama ikonunu üretir: kırmızı zemin üzerinde sarı X.

Kullanım: python3 assets/generate-icon.py
Gereksinim: Pillow
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
APP_ASSETS = ROOT / "src" / "ForzaX.App" / "Assets"

SCALE = 4
SIZE = 1024
W = SIZE * SCALE

RED_TOP = (190, 22, 56)
RED_BOTTOM = (110, 10, 33)
YELLOW = (247, 181, 0)
YELLOW_LIGHT = (255, 209, 74)
SHADOW = (60, 0, 14)


def rounded_mask(size: int, radius: int) -> Image.Image:
    mask = Image.new("L", (size, size), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle((0, 0, size - 1, size - 1), radius=radius, fill=255)
    return mask


def vertical_gradient(size: int, top: tuple, bottom: tuple) -> Image.Image:
    img = Image.new("RGB", (size, size))
    draw = ImageDraw.Draw(img)
    for y in range(size):
        t = y / (size - 1)
        color = tuple(round(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        draw.line((0, y, size, y), fill=color)
    return img


def sheared(points, center):
    """Hafif sağa yatık (italic) görünüm."""
    result = []
    for x, y in points:
        result.append((x - 0.10 * (y - center), y))
    return result


def thick_line(draw: ImageDraw.ImageDraw, start, end, width: int, fill):
    draw.line((start, end), fill=fill, width=width)
    radius = width // 2
    for x, y in (start, end):
        draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=fill)


def main() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)
    APP_ASSETS.mkdir(parents=True, exist_ok=True)

    base = vertical_gradient(W, RED_TOP, RED_BOTTOM).convert("RGBA")

    # Sol üstte sıcak bir ışık.
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((-W * 0.35, -W * 0.45, W * 0.75, W * 0.65), fill=(255, 196, 60, 46))
    glow = glow.filter(ImageFilter.GaussianBlur(W * 0.12))
    base.alpha_composite(glow)

    draw = ImageDraw.Draw(base)

    cx = W / 2
    stroke = int(W * 0.145)
    pad = int(W * 0.265)
    p1 = sheared([(pad, pad), (W - pad, W - pad)], cx)
    p2 = sheared([(W - pad, pad), (pad, W - pad)], cx)

    # X'in altına yumuşak gölge.
    shadow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    offset = int(W * 0.018)
    for a, b in (p1, p2):
        thick_line(sd, (a[0], a[1] + offset), (b[0], b[1] + offset), stroke, SHADOW + (150,))
    shadow = shadow.filter(ImageFilter.GaussianBlur(W * 0.012))
    base.alpha_composite(shadow)

    draw = ImageDraw.Draw(base)
    for a, b in (p1, p2):
        thick_line(draw, a, b, stroke, YELLOW)

    # Üst kenara ince, parlak bir vurgu.
    highlight = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    hd = ImageDraw.Draw(highlight)
    for a, b in (p1, p2):
        hd.line((a, b), fill=YELLOW_LIGHT + (110,), width=max(2, stroke // 6))
    highlight = highlight.filter(ImageFilter.GaussianBlur(W * 0.004))
    base.alpha_composite(highlight)

    # İç çerçeve.
    draw = ImageDraw.Draw(base)
    inset = int(W * 0.035)
    draw.rounded_rectangle(
        (inset, inset, W - inset, W - inset),
        radius=int(W * 0.20),
        outline=(255, 255, 255, 38),
        width=max(2, int(W * 0.004)),
    )

    # Yuvarlatılmış köşeler.
    mask = rounded_mask(W, int(W * 0.215))
    icon = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    icon.paste(base, (0, 0), mask)

    master = icon.resize((SIZE, SIZE), Image.LANCZOS)
    master.save(ASSETS / "forzaX-1024.png")
    master.resize((512, 512), Image.LANCZOS).save(ASSETS / "forzaX-512.png")
    master.resize((512, 512), Image.LANCZOS).save(APP_ASSETS / "forzaX-512.png")
    master.resize((256, 256), Image.LANCZOS).save(APP_ASSETS / "forzaX-256.png")
    master.resize((64, 64), Image.LANCZOS).save(APP_ASSETS / "forzaX-64.png")

    ico_sizes = [(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)]
    master.save(APP_ASSETS / "forzaX.ico", format="ICO", sizes=ico_sizes)
    master.save(ASSETS / "forzaX.ico", format="ICO", sizes=ico_sizes)
    print("İkonlar üretildi:", APP_ASSETS)


if __name__ == "__main__":
    main()
