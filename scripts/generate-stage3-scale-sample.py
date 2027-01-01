"""Generate an original 4:3 image used to verify Fit/Fill/Stretch behavior."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "test-assets" / "stage3" / "4x3-scale-test.jpg"


def font(size):
    for candidate in (r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\segoeui.ttf"):
        try:
            return ImageFont.truetype(candidate, size)
        except OSError:
            continue
    return ImageFont.load_default()


def main():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    width, height = 1200, 900
    image = Image.new("RGB", (width, height))
    draw = ImageDraw.Draw(image)
    for y in range(height):
        t = y / height
        draw.line((0, y, width, y), fill=(int(28 + 150 * t), int(68 + 80 * t), int(155 - 30 * t)))

    # Colored side bars and top/bottom bands make cropping and stretching obvious.
    draw.rectangle((0, 0, 60, height), fill=(255, 196, 84))
    draw.rectangle((width - 60, 0, width, height), fill=(255, 102, 148))
    draw.rectangle((0, 0, width, 46), fill=(240, 248, 255))
    draw.rectangle((0, height - 46, width, height), fill=(18, 30, 52))
    draw.ellipse((410, 220, 790, 600), fill=(244, 248, 255))
    draw.pieslice((440, 250, 760, 570), 200, 340, fill=(54, 146, 231))
    draw.text((470, 660), "4:3", font=font(120), fill=(255, 255, 255))
    draw.text((470, 790), "1200 × 900", font=font(36), fill=(224, 236, 252))
    image.save(OUT, quality=93, subsampling=0)
    print("Created", OUT, OUT.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
