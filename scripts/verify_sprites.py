#!/usr/bin/env python3
"""Inspect generated PNG sprite sheets and tilesets for HD dimensions and true RGBA transparency."""
import json
import sys
from pathlib import Path
from PIL import Image


def inspect_png(path: Path):
    img = Image.open(path)
    w, h = img.size
    mode = img.mode
    info = {
        "file": str(path),
        "width": w,
        "height": h,
        "mode": mode,
        "has_alpha": "A" in mode,
    }
    if "A" in mode:
        alpha = img.getchannel("A")
        hist = alpha.histogram()
        total = w * h
        transparent = hist[0]
        semi = sum(hist[1:255])
        opaque = hist[255]
        # Check corners to verify background transparency
        rgba = img.convert("RGBA")
        corners = [
            rgba.getpixel((0, 0))[3],
            rgba.getpixel((w - 1, 0))[3],
            rgba.getpixel((0, h - 1))[3],
            rgba.getpixel((w - 1, h - 1))[3],
        ]
        info["transparent_pct"] = round(100.0 * transparent / total, 2)
        info["semi_pct"] = round(100.0 * semi / total, 2)
        info["opaque_pct"] = round(100.0 * opaque / total, 2)
        info["corner_alphas"] = corners
        info["true_transparent_bg"] = all(a < 15 for a in corners) and info["transparent_pct"] > 10.0
    else:
        info["transparent_pct"] = 0.0
        info["true_transparent_bg"] = False
    return info


def main():
    paths = [Path(p) for p in sys.argv[1:]]
    if not paths:
        paths = sorted(Path("assets").rglob("*.png"))
    results = [inspect_png(p) for p in paths if p.exists()]
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
