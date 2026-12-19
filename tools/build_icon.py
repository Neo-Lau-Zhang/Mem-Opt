"""Render assets/logo/memopt-logo.svg with headless Edge and pack assets/icon/memopt.ico.

Usage (bundled Python with Pillow):
    python tools/build_icon.py

Requires Microsoft Edge (Chromium). Each icon size is rasterised directly from
the SVG at its native pixel size, then packed as a multi-resolution Windows icon
(32-bit DIB entries for 16-128 px, PNG entry for 256 px).
"""

from __future__ import annotations

import os
import shutil
import struct
import subprocess
import sys
import tempfile
import time
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parent.parent
SVG = ROOT / "assets" / "logo" / "memopt-logo.svg"
ICO = ROOT / "assets" / "icon" / "memopt.ico"
PREVIEW_PNG = ROOT / "assets" / "icon" / "memopt-icon.png"
SIZES = [16, 24, 32, 48, 64, 128, 256]
EDGE_CANDIDATES = [
    Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe"),
]


def find_browser() -> Path:
    for candidate in EDGE_CANDIDATES:
        if candidate.exists():
            return candidate
    raise SystemExit("Edge/Chrome not found; cannot rasterise SVG.")


def render_sizes(work: Path) -> dict[int, Image.Image]:
    browser = find_browser()
    svg_url = SVG.as_uri()
    rendered: dict[int, Image.Image] = {}
    for size in SIZES:
        html = work / f"render-{size}.html"
        shot = work / f"shot-{size}.png"
        profile = work / f"profile-{size}"
        html.write_text(
            "<!doctype html><html><head><meta charset='utf-8'><style>"
            "html,body{margin:0;padding:0;background:transparent;width:512px;height:512px;overflow:hidden}"
            f"img{{display:block;width:{size}px;height:{size}px}}"
            "</style></head><body>"
            f"<img src='{svg_url}' width='{size}' height='{size}' alt=''>"
            "</body></html>",
            encoding="utf-8",
        )
        args = [
            str(browser),
            "--headless=new",
            "--disable-gpu",
            "--hide-scrollbars",
            "--no-first-run",
            "--force-device-scale-factor=1",
            "--default-background-color=00000000",
            "--window-size=512,512",
            f"--user-data-dir={profile}",
            f"--screenshot={shot}",
            html.as_uri(),
        ]
        result = subprocess.run(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=90)
        # Headless Edge occasionally exits non-zero after writing the screenshot.
        if not shot.exists():
            raise SystemExit(f"Failed to render {size}px (exit {result.returncode}).")
        with Image.open(shot) as im:
            im.load()
            if im.mode != "RGBA":
                raise SystemExit(f"Unexpected image mode for {size}px: {im.mode}")
            rendered[size] = im.crop((0, 0, size, size)).copy()
        shutil.rmtree(profile, ignore_errors=True)
    return rendered


def dib_entry(img: Image.Image) -> bytes:
    """32-bit bottom-up DIB with AND mask (bit 1 = transparent for legacy GDI)."""
    w, h = img.size
    rgba = img.tobytes()
    rows = []
    mask = bytearray()
    stride = ((w + 31) // 32) * 4
    for y in range(h - 1, -1, -1):
        row = bytearray()
        mask_row = bytearray(stride)
        for x in range(w):
            r, g, b, a = rgba[(y * w + x) * 4 : (y * w + x) * 4 + 4]
            row += bytes((b, g, r, a))
            if a < 128:
                mask_row[x // 8] |= 0x80 >> (x % 8)
        rows.append(bytes(row))
        mask += mask_row
    pixels = b"".join(rows)
    header = struct.pack(
        "<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, len(pixels) + len(mask), 0, 0, 0, 0
    )
    return header + pixels + bytes(mask)


def write_ico(images: dict[int, Image.Image], target: Path) -> None:
    entries = []
    for size in SIZES:
        img = images[size].convert("RGBA")
        if size >= 256:
            import io

            buf = io.BytesIO()
            img.save(buf, format="PNG", optimize=True)
            data = buf.getvalue()
        else:
            data = dib_entry(img)
        entries.append((size, data))
    offset = 6 + 16 * len(entries)
    header = struct.pack("<HHH", 0, 1, len(entries))
    directory = bytearray()
    payload = bytearray()
    for size, data in entries:
        dim = 0 if size >= 256 else size
        directory += struct.pack("<BBBBHHII", dim, dim, 0, 0, 1, 32, len(data), offset)
        payload += data
        offset += len(data)
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(header + bytes(directory) + bytes(payload))


def write_previews(images: dict[int, Image.Image]) -> None:
    # 256px PNG raster for README / shortcut preview usage.
    images[256].save(PREVIEW_PNG, optimize=True)

    # Contact sheet: actual sizes on dark and light surfaces plus a 4x zoom row.
    zoom_sizes = [16, 24, 32, 48]
    width = 760
    half = 360
    sheet = Image.new("RGBA", (width, half * 2), (0, 0, 0, 0))
    dark = Image.new("RGBA", (width, half), (16, 22, 30, 255))
    light = Image.new("RGBA", (width, half), (242, 246, 250, 255))
    sheet.alpha_composite(dark, (0, 0))
    sheet.alpha_composite(light, (0, half))
    for bg_y in (0, half):
        # Actual-size row, vertically centred around bg_y + 78.
        x = 32
        for size in [16, 24, 32, 48, 64, 128]:
            im = images[size]
            y = bg_y + 78 - size // 2
            sheet.alpha_composite(im, (x, y))
            x += size + 28
        # 4x nearest-neighbour zooms for pixel inspection of the small sizes.
        x = 32
        for size in zoom_sizes:
            z = images[size].resize((size * 4, size * 4), Image.Resampling.NEAREST)
            y = bg_y + 160
            sheet.alpha_composite(z, (x, y))
            x += z.width + 20
    sheet.convert("RGB").save(ROOT / "assets" / "icon" / "memopt-icon-sizes.png", optimize=True)


def main() -> None:
    if not SVG.exists():
        raise SystemExit(f"Missing logo source: {SVG}")
    work = Path(tempfile.mkdtemp(prefix="memopt-icon-"))
    try:
        images = render_sizes(work)
        for size, im in images.items():
            if im.getpixel((0, 0))[3] != 0:
                raise SystemExit(f"{size}px tile corner is not transparent.")
            if im.getpixel((size // 2, size // 2))[3] == 0:
                raise SystemExit(f"{size}px tile is unexpectedly empty.")
        write_ico(images, ICO)
        write_previews(images)
        print(f"ICO: {ICO} ({ICO.stat().st_size} bytes, sizes {SIZES})")
        print(f"PNG: {PREVIEW_PNG}")
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    main()
