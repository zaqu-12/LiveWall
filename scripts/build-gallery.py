"""Build the static online-gallery manifest and thumbnails.

Input:  release-assets/OpenGallery/catalog.json plus the referenced source images.
Output: gallery-site/gallery.json and gallery-site/thumbs/*.jpg

The full-resolution source images stay in release-assets/OpenGallery and are copied
into the Pages artifact by scripts/build-pages.ps1 and the Pages workflow. They are
never added to the application's bundled OfficialFeed or to the installer.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
from datetime import datetime, timezone
from pathlib import Path, PurePosixPath

from PIL import Image, ImageOps


REPO_ROOT = Path(__file__).resolve().parents[1]
SOURCE_ROOT = REPO_ROOT / "release-assets" / "OpenGallery"
DEFAULT_OUT = REPO_ROOT / "gallery-site"
ITEM_ID = re.compile(r"^[a-z0-9][a-z0-9-]{0,62}$")


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default=str(DEFAULT_OUT))
    args = parser.parse_args()
    out = Path(args.output)
    catalog_path = SOURCE_ROOT / "catalog.json"
    if not catalog_path.exists():
        raise FileNotFoundError(catalog_path)
    catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
    if catalog.get("schemaVersion") != 1:
        raise ValueError("unsupported open-gallery catalog schemaVersion")
    source_items = catalog.get("items") or []
    if not (1 <= len(source_items) <= 200):
        raise ValueError(f"open-gallery catalog must contain 1 to 200 items, got {len(source_items)}")
    if out.exists():
        shutil.rmtree(out)
    thumbs_dir = out / "thumbs"
    thumbs_dir.mkdir(parents=True, exist_ok=True)

    seen_ids: set[str] = set()
    items = []
    for source in source_items:
        item_id = source["id"]
        rel_file = source["file"].replace("\\", "/")
        if not ITEM_ID.match(item_id) or item_id in seen_ids:
            raise ValueError(f"invalid or duplicate item id: {item_id}")
        seen_ids.add(item_id)
        rel_parts = PurePosixPath(rel_file).parts
        if not rel_parts or any(part in ("", ".", "..") for part in rel_parts):
            raise ValueError(f"invalid gallery source path: {rel_file}")
        source_root = SOURCE_ROOT.resolve()
        path = (SOURCE_ROOT / rel_file).resolve()
        if source_root not in path.parents:
            raise ValueError(f"gallery source path escapes release-assets/OpenGallery: {rel_file}")
        if not path.is_file():
            raise FileNotFoundError(path)
        if path.suffix.lower() not in (".jpg", ".jpeg", ".png"):
            raise ValueError(f"unsupported gallery image type: {rel_file}")
        data = path.read_bytes()
        with Image.open(path) as image:
            image.load()
            width, height = image.size
            thumb = ImageOps.fit(image.convert("RGB"), (640, 360), method=Image.Resampling.LANCZOS)
        thumb_path = thumbs_dir / (item_id + ".jpg")
        thumb.save(thumb_path, format="JPEG", quality=86, subsampling=0, optimize=True)
        items.append(
            {
                "id": item_id,
                "title": source["title"],
                "description": source["description"],
                "imageUrl": "gallery/images/" + rel_file,
                "imageSize": len(data),
                "imageSha256": hashlib.sha256(data).hexdigest(),
                "thumbUrl": "gallery/thumbs/" + item_id + ".jpg",
                "width": width,
                "height": height,
                "license": source["license"],
                "source": source["source"],
                "author": source["author"],
            }
        )
        print(f"  {item_id}: {width}x{height}, {len(data):,} bytes, thumb {thumb_path.stat().st_size:,} bytes")

    manifest = {
        "schemaVersion": 1,
        "generatedAt": datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z"),
        "items": items,
    }
    manifest_path = out / "gallery.json"
    manifest_path.write_bytes((json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode("utf-8"))
    print(f"Gallery manifest written: {manifest_path} ({len(items)} items)")


if __name__ == "__main__":
    main()
