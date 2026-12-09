#!/usr/bin/env python3
"""Render a Super Beet Boy ASCII level to a PNG preview using the real HD art.

usage: python3 scripts/render_level.py w01 [--tile 32] [--trace trace.csv] [--out path.png]
"""
import argparse
import csv
import os
import sys

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ART = os.path.join(ROOT, "SuperBeetBoyUnity", "Assets", "Resources", "GameArt")
LEVELS = os.path.join(ROOT, "SuperBeetBoyUnity", "Assets", "Resources", "Levels")

WORLD_FILES = [
    "world_01_sunlit_garden", "world_02_root_burrow_caverns", "world_03_bramble_thicket", "world_04_fungal_grotto",
    "world_05_amber_honeycomb_hive", "world_06_sunkissed_dunes", "world_07_coral_tidepools", "world_08_sunken_greenhouse",
    "world_09_frostmint_peaks", "world_10_chili_caldera", "world_11_ooze_marsh", "world_12_pumpkin_manor",
    "world_13_clockwork_conservatory", "world_14_amethyst_mines", "world_15_autumn_canopy", "world_16_cloudtop_orchard",
    "world_17_storm_spire", "world_18_sugar_bakery_valley", "world_19_ancient_root_ruins", "world_20_starlight_citadel",
]
ENEMY_FILES = [
    "01_grumpy_turnip", "02_shell_radish", "03_snap_pea_hopper", "04_chomper_flytrap", "05_acorn_bomber", "06_cloud_dandelion",
    "07_spiky_artichoke", "08_ghost_onion", "09_lava_pepper", "10_frost_broccoli", "11_mushroom_bouncer", "12_honey_hornet",
    "13_cactus_bandit", "14_coral_crab", "15_puffer_melon", "16_clockwork_beetle", "17_crystal_bat", "18_slime_squash",
    "19_bone_carrot", "20_grimstone_gourd", "21_magi_eggplant", "22_charger_corn", "23_thunder_lemon", "24_shadow_truffle",
    "25_molten_mole", "26_sky_pelican", "27_candy_gummy_slime", "28_clock_ghost_lantern", "29_iron_rutabaga_knight", "30_star_sprout_mimic",
]
BOSS_SPRITE = {1: 0, 2: 13, 3: 7, 4: 25, 5: 28}
WORLD_BOSS = {3: 1, 7: 2, 11: 3, 15: 4, 19: 5}
WORLD_RELIC_ICON = {2: 0, 4: 4, 6: 3, 9: 2, 12: 1, 14: 5}  # world index -> item icon index


def cells(img, cols, rows):
    cw, ch = img.width // cols, img.height // rows
    return [img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)) for r in range(rows) for c in range(cols)]


def parse(path):
    header, rows, sep = {}, [], False
    enemies = {}
    for line in open(path).read().replace("\r", "").split("\n"):
        if not sep:
            if line.strip() == "---":
                sep = True
                continue
            if ":" in line:
                k, v = line.split(":", 1)
                header.setdefault(k.strip().lower(), []).append(v.strip())
            continue
        if line.startswith("//"):
            continue
        rows.append(line.rstrip())
    while rows and not rows[-1]:
        rows.pop()
    for pair in " ".join(header.get("enemies", [])).replace(",", " ").split():
        k, v = pair.split("=")
        enemies[k] = int(v)
    w = max(len(r) for r in rows)
    rows = [r.ljust(w, ".") for r in rows]
    return header, rows, enemies


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("level")
    ap.add_argument("--tile", type=int, default=32)
    ap.add_argument("--trace")
    ap.add_argument("--out")
    a = ap.parse_args()

    lid = a.level
    widx = int(lid[1:]) - 1
    header, rows, enemy_map = parse(os.path.join(LEVELS, lid + ".txt"))
    H, W, T = len(rows), len(rows[0]), a.tile

    def at(x, y):  # y up
        if x < 0 or x >= W or y < 0 or y >= H:
            return "."
        return rows[H - 1 - y][x]

    world = cells(Image.open(os.path.join(ART, "Worlds", WORLD_FILES[widx] + ".png")).convert("RGBA"), 6, 3)
    items = cells(Image.open(os.path.join(ART, "Items", "items_powers_gates.png")).convert("RGBA"), 4, 4)
    hero = cells(Image.open(os.path.join(ART, "Hero", "super_beet_boy_base_16f.png")).convert("RGBA"), 4, 4)
    tcache = {}

    def tile(img, key, size=T):
        k = (key, size)
        if k not in tcache:
            tcache[k] = img.resize((size, size), Image.LANCZOS)
        return tcache[k]

    canvas = Image.new("RGBA", (W * T, H * T), (150, 205, 245, 255))
    d = ImageDraw.Draw(canvas)
    # sky gradient
    for py in range(H * T):
        t = py / max(1, H * T - 1)
        d.line([(0, py), (W * T, py)], fill=(int(90 + 120 * t), int(160 + 70 * t), int(235 + 10 * t), 255))

    solid = set("#^?HUBricxtVRFYK")

    def paste(img, x, y, w=1, h=1, anchor_bottom=False):
        px, py = x * T, (H - 1 - y) * T
        im = img.resize((int(w * T), int(h * T)), Image.LANCZOS)
        if anchor_bottom:
            py = (H - y) * T - im.height
        canvas.alpha_composite(im, (int(px), int(py)))

    def fillrect(x, y, color):
        px, py = x * T, (H - 1 - y) * T
        overlay = Image.new("RGBA", (T, T), color)
        canvas.alpha_composite(overlay, (px, py))

    for y in range(H):
        for x in range(W):
            ch = at(x, y)
            if ch == "#":
                if at(x, y + 1) not in solid:
                    l, r = at(x - 1, y) in solid, at(x + 1, y) in solid
                    idx = 0 if (not l and r) else 2 if (l and not r) else 1
                else:
                    idx = 3
                canvas.alpha_composite(tile(world[idx], ("w", idx)), (x * T, (H - 1 - y) * T))
            elif ch in "~w":
                fillrect(x, y, (40, 140, 230, 110) if ch == "~" else (10, 40, 120, 170))
            elif ch == "L":
                fillrect(x, y, (255, 110, 20, 230))
            elif ch == "|":
                fillrect(x, y, (220, 250, 255, 90))

    for y in range(H):
        for x in range(W):
            ch = at(x, y)
            if ch == "=":
                paste(world[8], x, y)
            elif ch == "-":
                paste(world[6], x, y)
            elif ch == "^":
                paste(world[9], x, y)
            elif ch == "t":
                paste(world[9], x, y)
                fillrect(x, y, (40, 160, 40, 70))
            elif ch in "?H":
                paste(items[12], x, y)
                if ch == "H":
                    paste(items[9], x + 0.25, y - 0.25, 0.5, 0.5)
            elif ch == "U":
                paste(world[10], x, y)
            elif ch == "B":
                paste(items[13], x, y)
            elif ch == "r":
                canvas.alpha_composite(tile(world[3], ("w", 3)), (x * T, (H - 1 - y) * T))
                fillrect(x, y, (60, 30, 10, 120))
                d.line([(x * T + 4, (H - 1 - y) * T + 4), ((x + 1) * T - 6, (H - y) * T - 4)], fill=(30, 15, 5, 255), width=2)
            elif ch == "i":
                fillrect(x, y, (170, 230, 255, 220))
            elif ch == "c":
                fillrect(x, y, (190, 110, 255, 220))
            elif ch == "x":
                paste(items[13], x, y)
                fillrect(x, y, (255, 160, 40, 90))
            elif ch in "VRFYK" and at(x, y - 1) != ch:
                run = 1
                while at(x, y + run) == ch:
                    run += 1
                paste(world[11], x - 0.25, y, 1.5, run, anchor_bottom=True)
                d.text((x * T + 4, (H - y - run) * T + 2), ch, fill=(255, 255, 0, 255))
            elif ch == "o":
                paste(items[8], x + 0.15, y - 0.15, 0.7, 0.7)
            elif ch == "g":
                paste(items[10], x, y)
            elif ch == "*":
                paste(items[9], x, y)
            elif ch == "M":
                paste(items[7], x - 0.1, y + 0.1, 1.2, 1.2)
            elif ch == "$":
                paste(items[WORLD_RELIC_ICON.get(widx, 0)], x - 0.1, y + 0.1, 1.2, 1.2)
            elif ch == "k":
                paste(items[6], x, y)
            elif ch == "@":
                paste(items[15], x, y + 1, 1, 2, anchor_bottom=True)
            elif ch == "S":
                paste(world[7], x, y)
            elif ch == "O":
                d.ellipse([x * T + 4, (H - 1 - y) * T + 4, (x + 1) * T - 4, (H - y) * T - 4], outline=(30, 200, 60, 255), width=3)
            elif ch in "mn":
                paste(world[8], x - 1, y, 3, 1)
                d.text((x * T + 8, (H - 1 - y) * T + 8), "<>" if ch == "m" else "^v", fill=(255, 255, 255, 255))
            elif ch == "!":
                paste(world[14], x - 0.5, y, 2, 2, anchor_bottom=True)
            elif ch in "PQ":
                paste(hero[0], x - 0.3, y + 0.6, 1.6, 1.6, anchor_bottom=True)
            elif ch.isdigit() and ch != "0":
                ei = enemy_map.get(ch, 0)
                eimg = cells(Image.open(os.path.join(ART, "Enemies", ENEMY_FILES[ei] + ".png")).convert("RGBA"), 4, 4)[0]
                paste(eimg, x - 0.3, y + 0.6, 1.6, 1.6, anchor_bottom=True)
            elif ch == "Z":
                bi = BOSS_SPRITE.get(WORLD_BOSS.get(widx, 1), 0)
                eimg = cells(Image.open(os.path.join(ART, "Enemies", ENEMY_FILES[bi] + ".png")).convert("RGBA"), 4, 4)[0]
                paste(eimg, x - 1.5, y + 3, 4, 4, anchor_bottom=True)
            elif ch in "[]":
                d.line([(x * T + T // 2, 0), (x * T + T // 2, H * T)], fill=(255, 60, 60, 200), width=2)

    # grid labels every 10 tiles
    for x in range(0, W, 10):
        d.line([(x * T, H * T - 6), (x * T, H * T)], fill=(0, 0, 0, 255))
        d.text((x * T + 2, H * T - 16), str(x), fill=(0, 0, 0, 255))

    if a.trace and os.path.exists(a.trace):
        pts = []
        for r in csv.reader(open(a.trace)):
            if len(r) >= 4 and int(r[1]) == widx:
                pts.append((float(r[2]) * T, (H - float(r[3]) - 0.6) * T))
        for i in range(1, len(pts)):
            d.line([pts[i - 1], pts[i]], fill=(255, 0, 80, 255), width=2)

    out = a.out or os.path.join(ROOT, "assets", "previews", "levels", lid + ".png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    canvas.convert("RGB").save(out)
    print(out, canvas.size)


if __name__ == "__main__":
    sys.exit(main())
