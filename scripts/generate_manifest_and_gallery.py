#!/usr/bin/env python3
"""Generate game-engine-ready assets/manifest.json and standalone master_gallery.html."""
import html
import json
from pathlib import Path
from PIL import Image


def png_meta(path: Path, cols: int, rows: int):
    img = Image.open(path)
    w, h = img.size
    hist = img.getchannel("A").histogram()
    alpha0 = round(100.0 * hist[0] / (w * h), 2)
    return {
        "file": str(path).replace("\\", "/"),
        "width": w,
        "height": h,
        "mode": img.mode,
        "alphaZeroPct": alpha0,
        "grid": {"cols": cols, "rows": rows, "cellWidth": w // cols, "cellHeight": h // rows},
    }


def main():
    catalog = json.loads(Path("assets/asset_catalog.json").read_text(encoding="utf-8"))

    manifest = {
        "project": "Super Beet Boy",
        "version": "1.0.0",
        "artStyle": catalog["artStyle"],
        "summary": {
            "heroSheets": 7,
            "heroPilotSheets": 1,
            "itemSheets": 1,
            "enemySheets": 30,
            "worldSheets": 20,
            "totalPngSheets": 59,
            "totalHeroFrames": 112,
            "totalEnemyFrames": 480,
            "totalItemIcons": 16,
            "totalWorldAssets": 358,
            "totalSpritesAndTiles": 966,
        },
        "hero": [],
        "items": [],
        "enemies": [],
        "worlds": [],
    }

    # Hero sheets (16-frame 4x4 primary sheets)
    hero_specs = [
        ("super_beet_boy_base_16f", "Super Beet Boy (Base 16f)", "Core Movement", None, "assets/hero/super_beet_boy_base_16f_sheet.png", ["idle", "run", "jump_air", "action_reaction"]),
        ("power_01_vine_whip", "Briar Whip Beet", "Vine Whip & Grapple", "Bramble & Chasm Vine-Hook Gates", "assets/hero/power_01_vine_whip_sheet.png", ["idle", "run", "vine_whip", "grapple_guard"]),
        ("power_02_crimson_dash", "Comet Juice Dash Beet", "Crimson Air Dash & Ground Slam", "Cracked Crystal & Brick Barrier Gates", "assets/hero/power_02_crimson_dash_sheet.png", ["idle", "sprint", "comet_dash", "ground_slam"]),
        ("power_03_chili_flame", "Chili Flame Beet", "Fireball Toss & Heat Aura", "Frozen Ice Gates & Shadow Braziers", "assets/hero/power_03_chili_flame_sheet.png", ["idle", "run", "fireball", "flame_aura"]),
        ("power_04_dewdrop_bubble", "Dewdrop Aqua Beet", "Underwater Swim & Hydro Jet", "Flooded Abyssal & Bubble Current Gates", "assets/hero/power_04_dewdrop_bubble_sheet.png", ["idle", "swim", "hydro_jet", "bubble_traversal"]),
        ("power_05_acorn_drill", "Iron-Acorn Drill Beet", "Corkscrew Drill & Burrow", "Hardpan Soil & Iron-Root Gates", "assets/hero/power_05_acorn_drill_sheet.png", ["idle", "march", "drill_charge", "burrow_guard"]),
        ("power_06_maple_cape", "Golden Maple Cape Beet", "Maple Cape Glide, Dive & Spin", "High Sky Chasm & Updraft Gates", "assets/hero/power_06_maple_cape_sheet.png", ["idle", "sprint", "cape_flight", "cape_spin_float"]),
    ]
    for hid, name, power, gate, rel, row_anims in hero_specs:
        entry = {"id": hid, "name": name, "power": power, "unlocksGate": gate, "rowAnimations": row_anims}
        entry.update(png_meta(Path(rel), 4, 4))
        manifest["hero"].append(entry)

    # Also keep reference to 8-frame pilot sheet
    pilot = {"id": "super_beet_boy_base_8f_pilot", "name": "Super Beet Boy (Base 8f Pilot)", "power": "Core Movement (Pilot)", "rowAnimations": ["idle_run", "actions"]}
    pilot.update(png_meta(Path("assets/hero/super_beet_boy_base_sheet.png"), 4, 2))
    manifest["heroPilot"] = pilot

    # Items sheet
    item_entry = {
        "id": "items_powers_gates",
        "name": "Power Relics, Keys, HUD & Interactive Blocks",
        "items": [
            "briar_whip_relic", "comet_juice_core", "chili_flame_relic", "aqua_dewdrop_pearl",
            "iron_acorn_drill_relic", "golden_maple_feather", "ancient_root_key", "starlight_medallion",
            "golden_beet_coin", "crimson_heart_berry", "super_seed_gem", "one_up_sprout_jar",
            "question_block", "mossy_brick_block", "emerald_warp_pipe", "save_shrine_crystal",
        ],
    }
    item_entry.update(png_meta(Path("assets/items/items_powers_gates_sheet.png"), 4, 4))
    manifest["items"].append(item_entry)

    # Enemies (30 x 4x4)
    for e in catalog["enemies"]:
        entry = {
            "id": e["id"],
            "name": e["name"],
            "homeWorld": e["world"],
            "rowAnimations": ["idle_loop_4f", "movement_patrol_4f", "signature_attack_4f", "reaction_defeat_4f"],
        }
        entry.update(png_meta(Path(e["file"]), 4, 4))
        manifest["enemies"].append(entry)

    # Worlds (20 x 6x3)
    for idx, w_info in enumerate(catalog["worlds"], start=1):
        entry = {
            "id": w_info["id"],
            "worldNumber": idx,
            "name": w_info["name"],
            "assetCount": 16 if idx == 1 else 18,
            "rowLayout": [
                "terrain_tiles_6 (top_left, top_center, top_right, deep_fill, floating_island, slope_45)",
                "interactive_6 (bridge, spring_pad, semi_solid_platform, hazard_spikes, secret_block, locked_metroidvania_gate)",
                "props_and_decor (landmarks, flora, signpost, checkpoint, accents)",
            ],
        }
        entry.update(png_meta(Path(w_info["file"]), 6, 3))
        manifest["worlds"].append(entry)

    Path("assets/manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print("Wrote assets/manifest.json")

    # Build standalone interactive master gallery HTML (relative paths from assets/previews/)
    sections = []

    def card_html(title, sub, rel_from_root, badge, cat, cols=None, rows=None):
        rel = "../../" + rel_from_root
        anim = ""
        if cols == 4 and rows == 4:
            anim = """
            <div class="anim-row">
              <canvas class="anim" data-cols="4" data-rows="4" data-frames="0,1,2,3" width="84" height="84"></canvas>
              <canvas class="anim" data-cols="4" data-rows="4" data-frames="4,5,6,7" width="84" height="84"></canvas>
              <canvas class="anim" data-cols="4" data-rows="4" data-frames="8,9,10,11" width="84" height="84"></canvas>
              <canvas class="anim" data-cols="4" data-rows="4" data-frames="12,13,14,15" width="84" height="84"></canvas>
            </div>"""
        return f"""
        <div class="card" data-cat="{cat}">
          <div class="head">
            <div><div class="t">{html.escape(title)}</div><div class="s">{html.escape(sub)}</div></div>
            <span class="b">{html.escape(badge)}</span>
          </div>
          <div class="stage bg-checker"><img src="{html.escape(rel)}" alt="{html.escape(title)}" loading="lazy" /></div>
          {anim}
        </div>"""

    all_cards = []
    for h_item in manifest["hero"]:
        all_cards.append(card_html(
            h_item["name"],
            f"{h_item['power']}" + (f" · Unlocks: {h_item['unlocksGate']}" if h_item["unlocksGate"] else ""),
            h_item["file"],
            f"{h_item['width']}×{h_item['height']} · 16f · {h_item['alphaZeroPct']}% α=0",
            "hero", 4, 4
        ))
    it = manifest["items"][0]
    all_cards.append(card_html(
        it["name"], "16 Power Relics, Keys, Collectibles & Interactive World Blocks",
        it["file"], f"{it['width']}×{it['height']} · 16 icons · {it['alphaZeroPct']}% α=0", "hero"
    ))
    for e_item in manifest["enemies"]:
        all_cards.append(card_html(
            f"#{e_item['id'][:2]} {e_item['name']}", f"Home World {e_item['homeWorld']} · 4-Frame Living Idle + Move + Attack + KO",
            e_item["file"], f"{e_item['width']}×{e_item['height']} · 16f · {e_item['alphaZeroPct']}% α=0",
            "enemies", 4, 4
        ))
    for w_item in manifest["worlds"]:
        all_cards.append(card_html(
            w_item["name"], f"{w_item['assetCount']} Modular Tiles, Platforms, Hazards, Gate & Props",
            w_item["file"], f"{w_item['width']}×{w_item['height']} · {w_item['alphaZeroPct']}% α=0",
            "worlds"
        ))

    gallery = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>Super Beet Boy — Complete HD Retro-2D Asset Library (59 Sheets · 966+ Assets)</title>
<style>
  * {{ box-sizing: border-box; }}
  body {{ margin: 0; padding: 20px; font-family: system-ui, -apple-system, sans-serif; background: #12111a; color: #f3f4f6; }}
  header {{ max-width: 1440px; margin: 0 auto 20px; display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px; }}
  h1 {{ margin: 0; font-size: 22px; }}
  .meta {{ color: #9ca3af; font-size: 13px; margin-top: 4px; }}
  .controls {{ display: flex; gap: 8px; flex-wrap: wrap; }}
  button {{ border: 1px solid #374151; background: #1f1e2c; color: #f3f4f6; padding: 6px 12px; border-radius: 999px; cursor: pointer; font-size: 12px; font-weight: 600; }}
  button.active {{ background: #e11d48; border-color: #e11d48; color: #fff; }}
  .grid {{ max-width: 1440px; margin: 0 auto; display: grid; grid-template-columns: repeat(auto-fill, minmax(360px, 1fr)); gap: 16px; }}
  .card {{ background: #1a1926; border: 1px solid #2d2b40; border-radius: 12px; padding: 12px; display: flex; flex-direction: column; gap: 10px; }}
  .card.hidden {{ display: none; }}
  .head {{ display: flex; justify-content: space-between; align-items: flex-start; gap: 8px; }}
  .t {{ font-weight: 700; font-size: 14px; }}
  .s {{ font-size: 12px; color: #9ca3af; margin-top: 2px; }}
  .b {{ font-family: ui-monospace, monospace; font-size: 10px; background: #262538; color: #cbd5e1; padding: 3px 7px; border-radius: 6px; white-space: nowrap; }}
  .stage {{ border-radius: 8px; overflow: hidden; padding: 8px; border: 1px solid #2d2b40; }}
  .stage img {{ width: 100%; height: auto; display: block; }}
  .bg-checker {{
    background-color: #d8dce3;
    background-image: linear-gradient(45deg, #b8bec9 25%, transparent 25%), linear-gradient(-45deg, #b8bec9 25%, transparent 25%), linear-gradient(45deg, transparent 75%, #b8bec9 75%), linear-gradient(-45deg, transparent 75%, #b8bec9 75%);
    background-size: 16px 16px; background-position: 0 0, 0 8px, 8px -8px, -8px 0;
  }}
  .bg-sky {{ background: linear-gradient(180deg, #4db8ff 0%, #9ce0ff 72%, #c9f2ff 100%); }}
  .bg-cavern {{ background: linear-gradient(180deg, #1b1730 0%, #2c214a 100%); }}
  .anim-row {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 6px; }}
  .anim-row canvas {{ width: 100%; aspect-ratio: 1; border-radius: 6px; border: 1px solid #2d2b40; }}
</style>
</head>
<body>
<header>
  <div>
    <h1>Super Beet Boy — Complete HD Retro-2D Asset Library</h1>
    <div class="meta">59 Native RGBA Transparent PNG Sheets · 7 Hero Forms (112 frames) · 16 Items/Blocks · 30 Unique Enemies (480 frames) · 20 Unique Worlds (358 tiles &amp; props)</div>
  </div>
  <div class="controls">
    <button class="cat active" onclick="filterCat('all', this)">All (58)</button>
    <button class="cat" onclick="filterCat('hero', this)">Hero &amp; Items (8)</button>
    <button class="cat" onclick="filterCat('enemies', this)">Enemies (30)</button>
    <button class="cat" onclick="filterCat('worlds', this)">Worlds (20)</button>
    <button class="bg active" onclick="setBg('bg-checker', this)">Alpha Checker</button>
    <button class="bg" onclick="setBg('bg-sky', this)">16-bit Sky</button>
    <button class="bg" onclick="setBg('bg-cavern', this)">Dark Cavern</button>
  </div>
</header>
<main class="grid">
  {''.join(all_cards)}
</main>
<script>
  function filterCat(cat, btn) {{
    document.querySelectorAll('button.cat').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    document.querySelectorAll('.card').forEach(c => c.classList.toggle('hidden', cat !== 'all' && c.dataset.cat !== cat));
  }}
  function setBg(cls, btn) {{
    document.querySelectorAll('button.bg').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    document.querySelectorAll('.stage, .anim-row canvas').forEach(el => {{
      el.classList.remove('bg-checker', 'bg-sky', 'bg-cavern');
      el.classList.add(cls);
    }});
  }}
  document.querySelectorAll('canvas.anim').forEach(c => {{
    c.classList.add('bg-checker');
    const ctx = c.getContext('2d');
    const cols = +c.dataset.cols, rows = +c.dataset.rows;
    const frames = c.dataset.frames.split(',').map(Number);
    const img = c.closest('.card').querySelector('.stage img');
    let t = 0;
    const draw = () => {{
      if (!img.complete || !img.naturalWidth) return;
      const cw = img.naturalWidth / cols, ch = img.naturalHeight / rows;
      const f = frames[t++ % frames.length];
      ctx.clearRect(0, 0, c.width, c.height);
      ctx.drawImage(img, (f % cols) * cw, Math.floor(f / cols) * ch, cw, ch, 0, 0, c.width, c.height);
    }};
    img.addEventListener('load', draw);
    setInterval(draw, 220);
  }});
</script>
</body>
</html>"""
    Path("assets/previews/master_gallery.html").write_text(gallery, encoding="utf-8")
    print("Wrote assets/previews/master_gallery.html")


if __name__ == "__main__":
    main()
