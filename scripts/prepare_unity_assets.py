#!/usr/bin/env python3
"""Prepare all 58 primary Super Beet Boy HD RGBA sheets for Unity 6 (pure Pillow).

Outputs normalized, foot-aligned, seamless-tile PNGs into:
  SuperBeetBoyUnity/Assets/Resources/GameArt/
    Hero/     (7 x 1024x1024 4x4 normalized sheets)
    Items/    (1 x 1024x1024 4x4 normalized sheet)
    Enemies/  (30 x 1024x1024 4x4 normalized sheets)
    Worlds/   (20 x 1536x768 6x3 normalized tile & prop sheets)
    sprite_metrics.json  (exact collider & pivot hints per sheet)
"""
import json
import statistics
from pathlib import Path
from PIL import Image

OUT_ROOT = Path("SuperBeetBoyUnity/Assets/Resources/GameArt")

FLYING_ENEMIES = {
    "06_cloud_dandelion",
    "08_ghost_onion",
    "12_honey_hornet",
    "15_puffer_melon",
    "17_crystal_bat",
    "20_stone_thwomp_gourd",
    "21_magi_eggplant",
    "23_thunder_lemon",
    "26_sky_pelican",
    "28_clock_ghost_lantern",
    "30_star_sprout_mimic",
}


def tight_bbox(rgba_crop: Image.Image, thresh: int = 18):
    alpha = rgba_crop.getchannel("A")
    mask = alpha.point(lambda p: 255 if p > thresh else 0)
    return mask.getbbox()


def normalize_4x4_sheet(src: Path, dst: Path, is_flying: bool = False, is_item: bool = False):
    img = Image.open(src).convert("RGBA")
    w, h = img.size
    cw, ch = w // 4, h // 4
    out = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    cell_size = 256
    pad = 8

    widths = []
    heights = []
    for r in range(4):
        for c in range(4):
            crop = img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch))
            bb = tight_bbox(crop, thresh=18)
            if bb is None:
                continue
            bw = bb[2] - bb[0]
            bh = bb[3] - bb[1]
            sub = crop.crop(bb)

            max_dim = cell_size - 2 * pad
            scale = min(1.0, max_dim / max(bw, bh))
            if is_item:
                scale = min(max_dim / max(bw, bh), 1.05)
            nw = max(1, int(round(bw * scale)))
            nh = max(1, int(round(bh * scale)))
            if nw != bw or nh != bh:
                sub = sub.resize((nw, nh), Image.Resampling.LANCZOS)

            ox = (cell_size - nw) // 2
            if is_flying or is_item:
                oy = (cell_size - nh) // 2
            else:
                oy = cell_size - pad - nh

            out.alpha_composite(sub, (c * cell_size + ox, r * cell_size + oy))
            if r <= 1:
                widths.append(nw / cell_size)
                heights.append(nh / cell_size)

    dst.parent.mkdir(parents=True, exist_ok=True)
    out.save(dst, format="PNG")
    med_w = round(float(statistics.median(widths)) if widths else 0.65, 3)
    med_h = round(float(statistics.median(heights)) if heights else 0.78, 3)
    return {
        "width": 1024,
        "height": 1024,
        "cols": 4,
        "rows": 4,
        "isFlying": is_flying,
        "colliderWidthRatio": med_w,
        "colliderHeightRatio": med_h,
        "pivotY": 0.5 if (is_flying or is_item) else round(pad / cell_size, 4),
    }


def extract_row_segments(row_img: Image.Image, expected: int):
    w, h = row_img.size
    alpha_bytes = row_img.getchannel("A").tobytes()
    col_counts = [0] * w
    for y in range(h):
        row_off = y * w
        for x in range(w):
            if alpha_bytes[row_off + x] > 20:
                col_counts[x] += 1

    runs = []
    in_run = False
    start = 0
    for x in range(w):
        active = col_counts[x] > 2
        if active and not in_run:
            start = x
            in_run = True
        elif not active and in_run:
            if x - start >= 18:
                runs.append((start, x))
            in_run = False
    if in_run and (w - start) >= 18:
        runs.append((start, w))

    while len(runs) > expected:
        best_i = min(range(len(runs) - 1), key=lambda i: runs[i + 1][0] - runs[i][1])
        runs[best_i] = (runs[best_i][0], runs[best_i + 1][1])
        runs.pop(best_i + 1)

    if 3 <= len(runs) <= expected:
        return [row_img.crop((x0, 0, x1, h)) for x0, x1 in runs]

    cw = w / expected
    return [row_img.crop((int(round(i * cw)), 0, int(round((i + 1) * cw)), h)) for i in range(expected)]


def crop_solid_tile_core(sprite: Image.Image):
    w, h = sprite.size
    alpha_bytes = sprite.getchannel("A").tobytes()
    row_counts = [0] * h
    for y in range(h):
        row_off = y * w
        cnt = 0
        for x in range(w):
            if alpha_bytes[row_off + x] > 28:
                cnt += 1
        row_counts[y] = cnt

    min_row_w = max(8, int(w * 0.2))
    ys = [y for y, c in enumerate(row_counts) if c > min_row_w]
    if len(ys) < 10:
        bb = tight_bbox(sprite, 20)
        return sprite.crop(bb) if bb else sprite
    y0, y1 = ys[0], ys[-1] + 1
    tile_h = y1 - y0

    col_counts = [0] * w
    for y in range(y0, y1):
        row_off = y * w
        for x in range(w):
            if alpha_bytes[row_off + x] > 28:
                col_counts[x] += 1

    min_col_h = int(tile_h * 0.42)
    xs = [x for x, c in enumerate(col_counts) if c > min_col_h]
    if len(xs) < 10:
        bb = tight_bbox(sprite, 20)
        return sprite.crop(bb) if bb else sprite
    # Trim 2px inward on left/right/bottom opaque edges so adjacent tiles butt seamlessly with zero hairline seams
    x0 = min(xs[0] + 2, xs[-1] - 4)
    x1 = max(xs[-1] - 1, x0 + 4)
    y1_trim = max(y1 - 2, y0 + 4)
    return sprite.crop((x0, y0, x1, y1_trim))


def normalize_world_sheet(src: Path, dst: Path, world_idx: int):
    img = Image.open(src).convert("RGBA")
    w, h = img.size
    rh = h // 3
    cell = 256
    out = Image.new("RGBA", (cell * 6, cell * 3), (0, 0, 0, 0))

    row_counts = []
    for r in range(3):
        row_img = img.crop((0, r * rh, w, (r + 1) * rh if r < 2 else h))
        expected = 4 if (world_idx == 1 and r == 2) else 6
        segs = extract_row_segments(row_img, expected)
        row_counts.append(len(segs))

        orig_len = len(segs)
        while len(segs) < 6 and orig_len > 0:
            segs.append(segs[len(segs) % orig_len])

        for c in range(min(6, len(segs))):
            seg = segs[c]
            if r == 0 and c in (0, 1, 2, 3):
                core = crop_solid_tile_core(seg)
                fitted = core.resize((cell, cell), Image.Resampling.LANCZOS)
                out.paste(fitted, (c * cell, r * cell))
            elif r == 0 and c == 5:
                bb = tight_bbox(seg, 22)
                sub = seg.crop(bb) if bb else seg
                fitted = sub.resize((cell, cell), Image.Resampling.LANCZOS)
                out.paste(fitted, (c * cell, r * cell))
            else:
                bb = tight_bbox(seg, 18)
                if bb is None:
                    continue
                sub = seg.crop(bb)
                bw, bh = sub.size
                if r == 1 and c in (0, 2):
                    scale = min(cell / bw, (cell - 16) / bh)
                    nw, nh = max(1, int(round(bw * scale))), max(1, int(round(bh * scale)))
                    sub = sub.resize((nw, nh), Image.Resampling.LANCZOS)
                    ox = (cell - nw) // 2
                    oy = (cell - nh) // 2
                elif r == 1 and c == 4:
                    scale = min((cell - 12) / bw, (cell - 12) / bh)
                    nw, nh = max(1, int(round(bw * scale))), max(1, int(round(bh * scale)))
                    sub = sub.resize((nw, nh), Image.Resampling.LANCZOS)
                    ox = (cell - nw) // 2
                    oy = (cell - nh) // 2
                else:
                    max_w = cell - 16
                    max_h = cell - 16
                    scale = min(max_w / bw, max_h / bh)
                    nw, nh = max(1, int(round(bw * scale))), max(1, int(round(bh * scale)))
                    sub = sub.resize((nw, nh), Image.Resampling.LANCZOS)
                    ox = (cell - nw) // 2
                    oy = cell - 2 - nh
                out.alpha_composite(sub, (c * cell + ox, r * cell + oy))

    dst.parent.mkdir(parents=True, exist_ok=True)
    out.save(dst, format="PNG")
    return {
        "width": cell * 6,
        "height": cell * 3,
        "cols": 6,
        "rows": 3,
        "sourceRowCounts": row_counts,
    }


def main():
    metrics = {"hero": {}, "items": {}, "enemies": {}, "worlds": {}}

    hero_files = [
        ("super_beet_boy_base_16f", "assets/hero/super_beet_boy_base_16f_sheet.png"),
        ("power_01_vine_whip", "assets/hero/power_01_vine_whip_sheet.png"),
        ("power_02_crimson_dash", "assets/hero/power_02_crimson_dash_sheet.png"),
        ("power_03_chili_flame", "assets/hero/power_03_chili_flame_sheet.png"),
        ("power_04_dewdrop_bubble", "assets/hero/power_04_dewdrop_bubble_sheet.png"),
        ("power_05_acorn_drill", "assets/hero/power_05_acorn_drill_sheet.png"),
        ("power_06_maple_cape", "assets/hero/power_06_maple_cape_sheet.png"),
    ]
    for key, rel in hero_files:
        metrics["hero"][key] = normalize_4x4_sheet(
            Path(rel), OUT_ROOT / "Hero" / f"{key}.png", is_flying=False, is_item=False
        )

    metrics["items"]["items_powers_gates"] = normalize_4x4_sheet(
        Path("assets/items/items_powers_gates_sheet.png"),
        OUT_ROOT / "Items" / "items_powers_gates.png",
        is_flying=False,
        is_item=True,
    )

    for p in sorted(Path("assets/enemies").glob("*.png")):
        key = p.stem
        metrics["enemies"][key] = normalize_4x4_sheet(
            p, OUT_ROOT / "Enemies" / f"{key}.png", is_flying=(key in FLYING_ENEMIES), is_item=False
        )

    for idx, p in enumerate(sorted(Path("assets/worlds").glob("*.png")), start=1):
        key = p.stem
        metrics["worlds"][key] = normalize_world_sheet(
            p, OUT_ROOT / "Worlds" / f"{key}.png", world_idx=idx
        )

    (OUT_ROOT / "sprite_metrics.json").write_text(json.dumps(metrics, indent=2), encoding="utf-8")
    (OUT_ROOT / "manifest.json").write_text(
        Path("assets/manifest.json").read_text(encoding="utf-8"), encoding="utf-8"
    )
    print(
        f"Prepared Unity GameArt: {len(metrics['hero'])} hero, "
        f"{len(metrics['items'])} items, {len(metrics['enemies'])} enemies, "
        f"{len(metrics['worlds'])} worlds."
    )
    bad_worlds = {k: v["sourceRowCounts"] for k, v in metrics["worlds"].items() if v["sourceRowCounts"] != [6, 6, 6]}
    print("Non-6x3 row counts:", bad_worlds)


if __name__ == "__main__":
    main()
