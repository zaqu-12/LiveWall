"""Generate original, CC0 test wallpapers for the Stage 2 verification harness.

These are deliberately small, original graphics created for this project. They are test
samples only and are not part of the application or an official wallpaper pack.
"""

from pathlib import Path
import math
import shutil
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont


REPO_ROOT = Path(__file__).resolve().parents[1]
ROOT = REPO_ROOT / "test-assets" / "stage2"
UI_ROOT = REPO_ROOT / "test-assets" / "stage2-ui"
WIDTH, HEIGHT = 1920, 1080


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def vertical_gradient(top, bottom, size=(WIDTH, HEIGHT)):
    image = Image.new("RGB", size)
    draw = ImageDraw.Draw(image)
    for y in range(size[1]):
        draw.line((0, y, size[0], y), fill=lerp(top, bottom, y / max(1, size[1] - 1)))
    return image


def glow_layer(draw, cx, cy, radius, color, alpha):
    for r in range(radius, 0, -4):
        t = 1.0 - r / radius
        a = int(alpha * t * t)
        draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=color + (a,))


def font(size):
    for candidate in (r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\segoeui.ttf"):
        try:
            return ImageFont.truetype(candidate, size)
        except OSError:
            continue
    return ImageFont.load_default()


def label(image, title, subtitle):
    overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    draw.text((92, HEIGHT - 188), title, font=font(78), fill=(245, 250, 255, 245))
    draw.text((96, HEIGHT - 84), subtitle, font=font(32), fill=(185, 210, 240, 220))
    return Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")


def aurora_peaks(with_label=True):
    image = vertical_gradient((4, 13, 35), (55, 24, 84))
    overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    for cx, cy, radius, color, alpha in (
        (420, 280, 520, (62, 210, 190), 150),
        (1120, 200, 520, (86, 130, 246), 130),
        (1600, 350, 460, (190, 88, 224), 120),
    ):
        glow_layer(draw, cx, cy, radius, color, alpha)
    backdrop = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(backdrop)

    # Layered mountain silhouettes.
    polygons = [
        ([(0, 870), (240, 660), (500, 780), (760, 560), (1080, 800), (1370, 600),
          (1700, 820), (1920, 660), (1920, 1080), (0, 1080)], (25, 42, 76)),
        ([(0, 980), (350, 800), (680, 920), (980, 760), (1320, 930), (1630, 790),
          (1920, 910), (1920, 1080), (0, 1080)], (13, 25, 48)),
    ]
    for points, fill in polygons:
        draw.polygon(points, fill=fill)

    # Stars.
    for i in range(150):
        x = (i * 7919 + 31) % WIDTH
        y = (i * 104729 + 17) % 520
        size = 1 + (i % 3)
        draw.ellipse((x, y, x + size, y + size), fill=(210, 230, 255))

    return label(backdrop, "极光山脉", "Aurora Peaks · 原创测试图") if with_label else backdrop


def ocean_dawn(with_label=True):
    image = vertical_gradient((22, 42, 82), (247, 144, 96))
    overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    glow_layer(draw, 1320, 640, 430, (255, 206, 130), 170)
    backdrop = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(backdrop)
    draw.ellipse((1215, 535, 1425, 745), fill=(255, 224, 168))
    draw.rectangle((0, 690, WIDTH, HEIGHT), fill=(24, 68, 105))
    for i in range(22):
        y = 720 + i * 16
        half = 150 + i * 28
        draw.rounded_rectangle(
            (1320 - half, y, 1320 + half, y + 6), radius=3, fill=(255, 176, 117)
        )
    for i in range(11):
        x = 40 + i * 186
        height = 45 + (i * 37) % 150
        draw.line((x, 695, x, 695 - height), fill=(20, 34, 60), width=8)
        draw.ellipse((x - 14, 681 - height, x + 14, 709 - height), fill=(20, 34, 60))
    return label(backdrop, "海面晨光", "Ocean Dawn · 原创测试图") if with_label else backdrop


def gif_frames():
    frames = []
    for index in range(24):
        phase = index / 24.0 * math.tau
        image = vertical_gradient((9, 20, 48), (62, 31, 101), size=(960, 540))
        overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
        draw = ImageDraw.Draw(overlay)
        for k in range(3):
            cx = 480 + math.cos(phase + k * math.tau / 3) * 250
            cy = 270 + math.sin(phase * 2 + k * 2.1) * 90
            color = ((91, 156, 255), (79, 209, 161), (242, 126, 196))[k]
            glow_layer(draw, int(cx), int(cy), 170, color, 190)
        frame = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
        frames.append(frame)
    frames[0].save(
        ROOT / "sample-animation.gif",
        save_all=True,
        append_images=frames[1:],
        duration=60,
        loop=0,
        optimize=False,
    )


def main():
    ROOT.mkdir(parents=True, exist_ok=True)
    image1 = aurora_peaks()
    image1.save(ROOT / "sample-image-1.png", optimize=True)
    image2 = ocean_dawn()
    image2.save(ROOT / "sample-image-2.jpg", quality=92, subsampling=0)
    gif_frames()
    UI_ROOT.mkdir(parents=True, exist_ok=True)
    aurora_peaks(with_label=False).save(UI_ROOT / "极光山脉.png", optimize=True)
    ocean_dawn(with_label=False).save(UI_ROOT / "海面晨光.jpg", quality=92, subsampling=0)
    shutil.copy2(ROOT / "sample-animation.gif", UI_ROOT / "流光.gif")
    print("Samples written to", ROOT)
    for path in sorted(ROOT.iterdir()):
        print(f"  {path.name}: {path.stat().st_size:,} bytes")


if __name__ == "__main__":
    sys.exit(main())
