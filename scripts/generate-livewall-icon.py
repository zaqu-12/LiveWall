"""Create the original LiveWall application icon (no third-party artwork)."""

from pathlib import Path
from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "src/LiveWall.App/Assets/livewall.ico"


def make_icon(size):
    scale = 4
    s = size * scale
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)

    radius = int(s * 0.25)
    margin = int(s * 0.055)
    box = (margin, margin, s - margin, s - margin)

    # Deep blue vertical gradient inside a rounded square.
    gradient = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gradient)
    for y in range(s):
        t = y / max(1, s - 1)
        color = (
            int(44 + (22 - 44) * t),
            int(104 + (61 - 104) * t),
            int(232 + (176 - 232) * t),
            255,
        )
        gd.line((0, y, s, y), fill=color)
    mask = Image.new("L", (s, s), 0)
    ImageDraw.Draw(mask).rounded_rectangle(box, radius, fill=255)
    image.paste(gradient, (0, 0), mask)
    draw = ImageDraw.Draw(image)

    # Light play triangle with a small orbit arc suggests motion.
    cx = s * 0.52
    cy = s * 0.50
    r = s * 0.22
    triangle = [
        (cx - r * 0.62, cy - r),
        (cx - r * 0.62, cy + r),
        (cx + r * 1.05, cy),
    ]
    draw.polygon(triangle, fill=(246, 250, 255, 255))
    draw.ellipse(
        (s * 0.19, s * 0.19, s * 0.81, s * 0.81),
        outline=(255, 255, 255, 66),
        width=max(1, int(s * 0.035)),
    )
    return image.resize((size, size), Image.Resampling.LANCZOS)


def main():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    images = [make_icon(size) for size in sizes]
    images[-1].save(OUT, format="ICO", sizes=[(s, s) for s in sizes])
    print("Created", OUT, OUT.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
