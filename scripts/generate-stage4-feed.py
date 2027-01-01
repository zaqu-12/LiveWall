"""Generate the original Stage 4 official feed, curated wallpapers and static packages.

Outputs (committed with the app):
  - src/LiveWall.App/OfficialFeed/packs/*.zip
  - src/LiveWall.App/OfficialFeed/covers/*.jpg
  - src/LiveWall.App/OfficialFeed/feed.json

Every package is a plain ZIP containing pack.json and ASCII-named media files.
Wallpaper titles and attribution stay in pack.json. All generated images/GIFs are
original CC0 artwork made by this project; Big Buck Bunny clips keep their CC BY 3.0
attribution. No account, backend, network service or paid asset is used.
"""

from __future__ import annotations

import argparse
import hashlib
import io
import json
import math
import zipfile
from datetime import datetime, timezone
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps


REPO_ROOT = Path(__file__).resolve().parents[1]
DEFAULT_OUT = REPO_ROOT / "src" / "LiveWall.App" / "OfficialFeed"
TEST_FIXTURES = REPO_ROOT / "tests" / "fixtures" / "stage2"
WIDTH, HEIGHT = 1920, 1080
PACK_LICENSE = "CC0-1.0"
PACK_SOURCE = "LiveWall 原创绘制"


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
        draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=tuple(color) + (a,))


def font(size, bold=False):
    candidates = (
        r"C:\Windows\Fonts\msyhbd.ttc" if bold else r"C:\Windows\Fonts\msyh.ttc",
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
    )
    for candidate in candidates:
        try:
            return ImageFont.truetype(candidate, size)
        except OSError:
            continue
    return ImageFont.load_default()


def aurora_peaks():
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
    polygons = [
        ([(0, 870), (240, 660), (500, 780), (760, 560), (1080, 800), (1370, 600),
          (1700, 820), (1920, 660), (1920, 1080), (0, 1080)], (25, 42, 76)),
        ([(0, 980), (350, 800), (680, 920), (980, 760), (1320, 930), (1630, 790),
          (1920, 910), (1920, 1080), (0, 1080)], (13, 25, 48)),
    ]
    for points, fill in polygons:
        draw.polygon(points, fill=fill)
    for i in range(180):
        x = (i * 7919 + 31) % WIDTH
        y = (i * 104729 + 17) % 500
        size = 1 + (i % 3)
        draw.ellipse((x, y, x + size, y + size), fill=(210, 230, 255))
    return backdrop


def ocean_dawn():
    image = vertical_gradient((22, 42, 82), (247, 144, 96))
    overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    glow_layer(draw, 1320, 640, 430, (255, 206, 130), 170)
    backdrop = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(backdrop)
    draw.ellipse((1215, 535, 1425, 745), fill=(255, 224, 168))
    draw.rectangle((0, 690, WIDTH, HEIGHT), fill=(24, 68, 105))
    for i in range(24):
        y = 716 + i * 15
        half = 130 + i * 31
        draw.rounded_rectangle((1320 - half, y, 1320 + half, y + 6), radius=3, fill=(255, 176, 117))
    for i in range(11):
        x = 40 + i * 186
        height = 45 + (i * 37) % 150
        draw.line((x, 695, x, 695 - height), fill=(20, 34, 60), width=8)
        draw.ellipse((x - 14, 681 - height, x + 14, 709 - height), fill=(20, 34, 60))
    return backdrop


def misty_valley():
    image = vertical_gradient((7, 24, 48), (138, 156, 169))
    overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    glow_layer(draw, 430, 455, 390, (255, 196, 130), 155)
    backdrop = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(backdrop)
    draw.ellipse((338, 372, 512, 546), fill=(255, 238, 196))
    for points, fill in (
        ([(0, 650), (250, 500), (500, 610), (800, 470), (1120, 620), (1450, 500),
          (1740, 600), (1920, 530), (1920, 1080), (0, 1080)], (80, 110, 128)),
        ([(0, 780), (300, 620), (610, 740), (940, 600), (1310, 750), (1650, 620),
          (1920, 720), (1920, 1080), (0, 1080)], (44, 74, 94)),
        ([(0, 930), (280, 800), (680, 910), (1060, 790), (1480, 900), (1770, 820),
          (1920, 860), (1920, 1080), (0, 1080)], (20, 42, 58)),
    ):
        draw.polygon(points, fill=fill)
    fog = Image.new("RGBA", image.size, (0, 0, 0, 0))
    fog_draw = ImageDraw.Draw(fog)
    for y, height, alpha in ((690, 55, 85), (770, 38, 70), (850, 46, 64), (935, 30, 52)):
        fog_draw.rounded_rectangle((-80, y, WIDTH + 80, y + height), radius=height // 2, fill=(220, 234, 244, alpha))
    fog = fog.filter(ImageFilter.GaussianBlur(18))
    return Image.alpha_composite(backdrop.convert("RGBA"), fog).convert("RGB")


def flowing_light_frames():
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
        frames.append(Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB"))
    return frames


def neon_tide_frames():
    frames = []
    for index in range(24):
        phase = index / 24.0 * math.tau
        image = vertical_gradient((5, 14, 35), (8, 46, 62), size=(960, 540))
        overlay = Image.new("RGBA", image.size, (0, 0, 0, 0))
        draw = ImageDraw.Draw(overlay)
        for wave in range(4):
            points = []
            base = 175 + wave * 80
            for x in range(0, 961, 6):
                y = base + math.sin(x / 112.0 + phase + wave * 0.8) * (28 + wave * 5)
                y += math.sin(x / 47.0 - phase * 2 + wave) * 8
                points.append((x, int(y)))
            color = ((74, 219, 214), (103, 135, 255), (232, 105, 188), (112, 242, 170))[wave]
            draw.line(points, fill=color + (185,), width=5, joint="curve")
            for dx, dy in ((0, 6), (0, -6)):
                shifted = [(x + dx, y + dy) for x, y in points]
                draw.line(shifted, fill=color + (55,), width=14, joint="curve")
        frame = Image.alpha_composite(image.convert("RGBA"), overlay).convert("RGB")
        frames.append(frame)
    return frames


def gif_bytes(frames, duration_ms):
    buffer = io.BytesIO()
    frames[0].save(
        buffer,
        format="GIF",
        save_all=True,
        append_images=frames[1:],
        duration=duration_ms,
        loop=0,
        optimize=False,
    )
    return buffer.getvalue()


def image_bytes(image, fmt, **kwargs):
    buffer = io.BytesIO()
    image.save(buffer, format=fmt, **kwargs)
    return buffer.getvalue()


def make_cover(image, title, subtitle):
    cover = ImageOps.fit(image.convert("RGB"), (640, 360), method=Image.Resampling.LANCZOS)
    overlay = Image.new("RGBA", cover.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    for y in range(cover.height):
        alpha = int(210 * max(0.0, (y - 120) / 240.0) ** 1.4)
        draw.line((0, y, cover.width, y), fill=(4, 10, 22, alpha))
    merge = Image.alpha_composite(cover.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(merge)
    draw.text((34, 251), title, font=font(40, bold=True), fill=(247, 250, 255))
    draw.text((37, 309), subtitle, font=font(18), fill=(186, 209, 232))
    return image_bytes(merge, "JPEG", quality=88, subsampling=0)


def write_zip(path, pack_id, name, version, description, license_name, source, items):
    path.parent.mkdir(parents=True, exist_ok=True)
    manifest_items = [item for item, _ in items]
    manifest = {
        "schemaVersion": 1,
        "id": pack_id,
        "name": name,
        "version": version,
        "description": description,
        "license": license_name,
        "source": source,
        "items": manifest_items,
    }
    manifest_bytes = json.dumps(manifest, ensure_ascii=False, indent=2).encode("utf-8")
    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        _write_entry(archive, "pack.json", manifest_bytes)
        for item, data in items:
            _write_entry(archive, item["file"], data)
    return manifest_bytes


def _write_entry(archive, name, data):
    info = zipfile.ZipInfo(name, date_time=(2027, 1, 1, 0, 0, 0))
    info.compress_type = zipfile.ZIP_DEFLATED
    info.external_attr = 0o644 << 16
    archive.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)


def build_pack(out, pack_id, name, version, description, license_name, source, seeds):
    archive_path = out / "packs" / f"{pack_id}-{version}.zip"
    items = []
    payload = []
    for seed in seeds:
        data = seed["bytes"]
        item = {
            "title": seed["title"],
            "file": seed["file"],
            "size": len(data),
            "sha256": hashlib.sha256(data).hexdigest(),
            "license": seed.get("license", license_name),
            "source": seed.get("source", source),
        }
        items.append(item)
        payload.append(data)
    manifest_items = [item for item in items]
    manifest_bytes = write_zip(archive_path, pack_id, name, version, description, license_name, source,
                               list(zip(manifest_items, payload)))
    del manifest_bytes
    archive = archive_path.read_bytes()
    cover = seeds[0]["cover"]
    cover_path = out / "covers" / f"{pack_id}.jpg"
    cover_path.parent.mkdir(parents=True, exist_ok=True)
    cover_path.write_bytes(cover)
    return {
        "id": pack_id,
        "name": name,
        "version": version,
        "description": description,
        "license": license_name,
        "source": source,
        "items": items,
        "packageUrl": f"packs/{pack_id}-{version}.zip",
        "packageSize": len(archive),
        "packageSha256": hashlib.sha256(archive).hexdigest(),
        "coverUrl": f"covers/{pack_id}.jpg",
        "coverSha256": hashlib.sha256(cover).hexdigest(),
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default=str(DEFAULT_OUT))
    args = parser.parse_args()
    out = Path(args.output)
    (out / "packs").mkdir(parents=True, exist_ok=True)
    (out / "covers").mkdir(parents=True, exist_ok=True)

    aurora = aurora_peaks()
    ocean = ocean_dawn()
    valley = misty_valley()
    flow_frames = flowing_light_frames()
    tide_frames = neon_tide_frames()
    flow_bytes = gif_bytes(flow_frames, 60)
    tide_bytes = gif_bytes(tide_frames, 80)

    horizon_description = "三张原创静态壁纸：极光山脉、海面晨光与晨雾山谷。柔和渐变与层叠山海，适合安静的桌面。"
    horizon_seeds = [
        {
            "title": "极光山脉",
            "file": "aurora-peaks.png",
            "bytes": image_bytes(aurora, "PNG", optimize=True),
            "cover": make_cover(aurora, "山海晨昏", "原创静态壁纸 · 3 张"),
        },
        {
            "title": "海面晨光",
            "file": "ocean-dawn.jpg",
            "bytes": image_bytes(ocean, "JPEG", quality=92, subsampling=0),
        },
        {
            "title": "晨雾山谷",
            "file": "misty-valley.jpg",
            "bytes": image_bytes(valley, "JPEG", quality=92, subsampling=0),
        },
    ]
    horizon = build_pack(out, "originals-horizons", "山海晨昏", "1.0.0", horizon_description,
                         PACK_LICENSE, PACK_SOURCE, horizon_seeds)

    motion_description = "两张原创动态壁纸：流光与霓虹潮汐。建议使用 1× 或 2× 速度，3× 会更耗 CPU。"
    motion_seeds = [
        {
            "title": "流光",
            "file": "flowing-light.gif",
            "bytes": flow_bytes,
            "cover": make_cover(flow_frames[0], "流光夜色", "原创动态壁纸 · 2 张"),
        },
        {
            "title": "霓虹潮汐",
            "file": "neon-tide.gif",
            "bytes": tide_bytes,
        },
    ]
    motion = build_pack(out, "originals-motion", "流光夜色", "1.0.0", motion_description,
                        PACK_LICENSE, PACK_SOURCE, motion_seeds)

    bunny_mp4 = TEST_FIXTURES / "sample-video.mp4"
    bunny_webm = TEST_FIXTURES / "sample-video.webm"
    if not bunny_mp4.exists() or not bunny_webm.exists():
        raise FileNotFoundError("Big Buck Bunny test assets are required to build the open-animation pack.")
    bunny_license = "CC-BY-3.0"
    bunny_source = "© 2008 Blender Foundation / bigbuckbunny.org；转码 Test-Videos.co.uk"
    bunny_cover_base = vertical_gradient((22, 38, 72), (104, 152, 126))
    cover_draw = ImageDraw.Draw(bunny_cover_base)
    cover_draw.ellipse((250, 120, 430, 300), fill=(245, 238, 220))
    cover_draw.ellipse((300, 190, 322, 212), fill=(46, 58, 74))
    cover_draw.ellipse((360, 190, 382, 212), fill=(46, 58, 74))
    cover_draw.ellipse((326, 225, 356, 247), fill=(222, 152, 152))
    bunny_cover = make_cover(bunny_cover_base, "开源动画", "大雄兔 · 两段 10 秒循环片段")
    bunny = build_pack(
        out,
        "open-animation-bunny",
        "开源动画：大雄兔",
        "1.0.0",
        "Blender 基金会开源动画短片《Big Buck Bunny》的两段 10 秒循环片段，含 1080p MP4 与轻量 WebM。",
        bunny_license,
        bunny_source,
        [
            {
                "title": "大雄兔·1080p",
                "file": "big-buck-bunny-1080p.mp4",
                "bytes": bunny_mp4.read_bytes(),
                "license": bunny_license,
                "source": bunny_source,
                "cover": bunny_cover,
            },
            {
                "title": "大雄兔·轻量",
                "file": "big-buck-bunny-light.webm",
                "bytes": bunny_webm.read_bytes(),
                "license": bunny_license,
                "source": bunny_source,
            },
        ],
    )

    feed = {
        "schemaVersion": 1,
        "generatedAt": datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z"),
        "packs": [horizon, motion, bunny],
        "app": {
            "latestVersion": "1.0.0",
            "downloadPageUrl": "release.html",
            "publishedAt": "2027-01-01",
            "releaseNotes": (
                "LiveWall 1.0.0 · 首个正式版\n\n"
                "• 官方精选：3 个内置壁纸包，支持完整性校验、离线缓存与更新；安装包保持精简\n"
                "• 在线图库：17 张开放许可高清壁纸相册式浏览，按需下载、校验后加入壁纸库或直接设为桌面\n"
                "• 桌面：图片/GIF/视频、每显示器独立设置、缩放与速度、定时轮换、全屏自动暂停\n"
                "• 系统：托盘、开机自启动、单实例唤回与启动恢复\n"
                "• 提供安装包与便携版；首版未签名，Windows 可能提示“未知发布者”\n"
                "• 已知限制：Windows 11 与多显示器尚未真机验证；使用前请阅读发布说明"
            ),
        },
    }
    feed_path = out / "feed.json"
    # Write bytes so Windows does not translate "\n" into CRLF; the committed feed stays LF/UTF-8.
    feed_path.write_bytes((json.dumps(feed, ensure_ascii=False, indent=2) + "\n").encode("utf-8"))
    print("Official feed written:", feed_path)
    for pack in feed["packs"]:
        print(f"  {pack['id']} {pack['version']}: {len(pack['items'])} items, "
              f"{pack['packageSize']:,} bytes, cover {pack['coverSha256'][:12]}…")


if __name__ == "__main__":
    main()
