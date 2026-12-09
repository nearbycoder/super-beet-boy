#!/usr/bin/env python3
"""Regenerate the GitHub Pages site data (docs/index.html DATA blob + text) from the game's real content.

- enemies/worlds/bosses come from Sim/WorldCatalog.cs and the authored level files (who actually lives where)
- every world card gets its full level map (rendered by render_level.py) and its real gimmick/relic/medallion info
- gameplay shots come from assets/previews/unity_shots (captured in Unity by the bot)
- the bot fun report (perf/funreport.json) becomes the "Bot-Tested" section
usage: python3 scripts/build_site.py
"""
import json
import os
import re
import sys

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
DOCS = os.path.join(ROOT, "docs")
CATALOG = os.path.join(ROOT, "SuperBeetBoyUnity/Assets/Scripts/Sim/WorldCatalog.cs")
LEVELS = os.path.join(ROOT, "SuperBeetBoyUnity/Assets/Resources/Levels")
PREVIEWS = os.path.join(ROOT, "assets/previews/levels")
SHOTS = os.path.join(ROOT, "assets/previews/unity_shots")

ROLE = {
    "Walker": "Ground Patrol", "ShellWalker": "Kickable Shell", "Hopper": "Hopper", "AmbushPlant": "Ambush Plant",
    "Thrower": "Ranged Thrower", "FloaterSine": "Drifter", "SpikyWalker": "Spiked Walker (don't stomp)",
    "ShyGhost": "Shy Ghost", "Swooper": "Swooper", "InflateMine": "Inflating Mine", "RebuildSkeleton": "Rebuilding Undead",
    "Crusher": "Crusher (invulnerable)", "Teleporter": "Teleporter", "BurrowMole": "Burrower",
    "ArmoredSentinel": "Shield Knight", "Orbiter": "Orbiter", "Charger": "Charger",
}
DESC = {
    "Walker": "Marches back and forth. One stomp sends it packing.",
    "ShellWalker": "Stomp it into its shell, then kick the shell to bowl over everything in its path.",
    "Hopper": "Bounces toward you in big arcs. Time your stomp at the top of its hop.",
    "AmbushPlant": "Waits in the ground and lunges when you get close. Powers work better than stomps.",
    "Thrower": "Keeps its distance and lobs projectiles. Close the gap between throws.",
    "FloaterSine": "Drifts on the breeze in a lazy wave. A handy stepping stone if you're brave.",
    "SpikyWalker": "Covered in spikes, so stomping hurts. Use a relic power to take it down.",
    "ShyGhost": "Creeps closer only when you look away. Face it and it freezes in embarrassment.",
    "Swooper": "Hangs back, then dives straight at you. Dodge, then punish the recovery.",
    "InflateMine": "Puffs up into a spiky ball when you come near. Wait it out or hit it from range.",
    "RebuildSkeleton": "Collapses into a pile of roots when stomped... then pulls itself back together.",
    "Crusher": "A stone block that slams down when you pass beneath. It can't be beaten, only outsmarted.",
    "Teleporter": "Vanishes in a puff and reappears near you to cast. Strike when it materialises.",
    "BurrowMole": "Tunnels under the ground and pops up right where you're standing.",
    "ArmoredSentinel": "Blocks frontal attacks with a tower shield. Hop over and hit it from behind.",
    "Orbiter": "Circles a fixed point in a glowing loop. Read the orbit, then slip through.",
    "Charger": "Spots you, lowers its head and charges. Sidestep and stomp it while it recovers.",
}
WORLD_DESC = [
    "The tutorial meadow: run, hop, stomp, bowl shells and ride springs. A sealed Briar gate hides the first Medallion.",
    "Crumbling tunnels and pop-up moles. Watch the floor: it may not be there for long.",
    "A dense forest guarding the Briar Whip. Lash thorns, open vine gates and zip across chasms on hooks.",
    "Glowing mushrooms bounce you sky-high. At the bottom of the grotto, the Thicket Titan wakes.",
    "Sticky honeycomb halls. Claim the Acorn Drill and bore through cracked rock and Iron-Root gates.",
    "Sun-baked dunes over buried ruins. Drill down to find what the sand is hiding.",
    "Bright tidepools and the Dewdrop Aqua. Dive into deep water that used to push you back up.",
    "A drowned glass greenhouse. Swim deep to reach the Tidecrusher Snapper's lair.",
    "Every surface is slick ice. Momentum is your friend, and your enemy.",
    "Rivers of lava. Win the Chili Flame, then melt ice blocks and frozen gates.",
    "A twilight bog full of hoppers and frozen gates that only fire can open.",
    "A pitch-dark manor lit only by your lantern. Shy ghosts creep closer when you look away.",
    "Brass gears and moving platforms. The Comet Dash lets you blast through crystal.",
    "Crystal walls and wide gaps that only a mid-air dash can cross.",
    "A towering autumn canopy. Climb to the top for the Maple Cape, then ride the updrafts.",
    "Islands in the sky. Glide between them, then face the Stormwing Albatross.",
    "A storm-lashed tower climbed entirely on rising winds.",
    "A sugary valley where living jelly blobs double as trampolines.",
    "An ancient temple that tests every relic in turn. The Root Key waits at its heart.",
    "The finale: every mechanic remixed, a golden Root-Key seal, and the three-phase Wither Court.",
]


def parse_catalog():
    src = open(CATALOG).read()
    enemies = []
    for m in re.finditer(r'new EnemyDef\((\d+),\s*"([^"]+)",\s*"([^"]+)",\s*EnemyBehaviorType\.(\w+)', src):
        enemies.append({"index": int(m.group(1)), "id": m.group(2), "name": m.group(3), "behavior": m.group(4)})
    worlds = []
    for m in re.finditer(r'W\((\d+),\s*"([^"]+)",\s*"(w\d\d)",\s*(\d)', src):
        worlds.append({"index": int(m.group(1)), "name": m.group(2), "file": m.group(3), "act": int(m.group(4))})
    bosses = {}
    for m in re.finditer(r'id = (\d), name = "([^"]+)",\s*spriteEnemy = (\d+),\s*hp = (\d+),\s*scale = [\d.]+f,\s*title = "([^"]+)"', src):
        bosses[int(m.group(1))] = {"name": m.group(2), "sprite": int(m.group(3)), "title": m.group(5)}
    return enemies, worlds, bosses


def level_enemies(file):
    path = os.path.join(LEVELS, file + ".txt")
    if not os.path.exists(path):
        return [], {}
    text = open(path).read()
    head, _, body = text.partition("---")
    mapping = {}
    for line in head.splitlines():
        if line.lower().startswith("enemies:"):
            for pair in line.split(":", 1)[1].replace(",", " ").split():
                k, v = pair.split("=")
                mapping[k] = int(v)
    counts = {}
    for ch in body:
        if ch in mapping:
            counts[mapping[ch]] = counts.get(mapping[ch], 0) + 1
    return sorted(counts, key=lambda e: -counts[e]), {"width": max((len(l) for l in body.splitlines()), default=0)}


def webp(src, dst, max_w=None, max_h=None, quality=82):
    im = Image.open(src).convert("RGB")
    if max_w and im.width > max_w:
        im = im.resize((max_w, int(im.height * max_w / im.width)), Image.LANCZOS)
    if max_h and im.height > max_h:
        im = im.resize((int(im.width * max_h / im.height), max_h), Image.LANCZOS)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    im.save(dst, "WEBP", quality=quality, method=6)


def main():
    enemies, worlds, bosses = parse_catalog()
    relic_world = {2: "Briar Whip", 4: "Acorn Drill", 6: "Dewdrop Aqua", 9: "Chili Flame", 12: "Comet Dash", 14: "Maple Cape"}
    boss_world = {3: 1, 7: 2, 11: 3, 15: 4, 19: 5}
    first_world = {}
    world_rows = []
    for w in worlds:
        home, info = level_enemies(w["file"])
        for e in home:
            first_world.setdefault(e, w["index"] + 1)
        if w["index"] in boss_world:
            first_world.setdefault(bosses[boss_world[w["index"]]]["sprite"], w["index"] + 1)
        prev = os.path.join(PREVIEWS, w["file"] + ".png")
        map_rel = ""
        if os.path.exists(prev):
            map_rel = f"assets/levels/{w['file']}.webp"
            webp(prev, os.path.join(DOCS, map_rel), max_h=360)
        reward = relic_world.get(w["index"]) or ("Root Key" if w["index"] == 18 else "")
        boss = bosses[boss_world[w["index"]]]["name"] if w["index"] in boss_world else ""
        old = json.loads(re.search(r"const DATA = (\{.*?\});", open(os.path.join(DOCS, "index.html")).read()).group(1))["worlds"][w["index"]]
        world_rows.append({
            "num": w["index"] + 1, "id": old["id"], "name": w["name"], "act": w["act"], "c1": old["c1"], "c2": old["c2"],
            "reward": reward or (f"Boss: {boss}" if boss else "Starlight Medallion"),
            "gate": ("Final Boss: " + boss) if w["index"] == 19 else (f"Boss: {boss}" if boss else "Medallion hunt"),
            "desc": WORLD_DESC[w["index"]],
            "enemies": [enemies[e]["name"] for e in home[:4]],
            "img": old["img"], "map": map_rel, "width": info.get("width", 0),
        })

    enemy_rows = []
    for e in enemies:
        enemy_rows.append({
            "num": e["index"] + 1, "id": e["id"], "name": e["name"], "world": first_world.get(e["index"], 20),
            "act": min(5, (first_world.get(e["index"], 20) - 1) // 4 + 1), "role": ROLE.get(e["behavior"], e["behavior"]),
            "desc": DESC.get(e["behavior"], ""), "img": f"assets/enemies/{e['id']}.webp",
        })
    for bid, b in bosses.items():
        for row in enemy_rows:
            if row["num"] - 1 == b["sprite"]:
                row["desc"] += f" Also appears as the boss {b['name']}." if b["name"] != row["name"] else ""

    shots = []
    if os.path.isdir(SHOTS):
        for f in sorted(os.listdir(SHOTS)):
            m = re.match(r"shot_w(\d\d)\.png", f)
            if not m:
                continue
            wi = int(m.group(1)) - 1
            rel = f"assets/shots/{f.replace('.png', '.webp')}"
            webp(os.path.join(SHOTS, f), os.path.join(DOCS, rel), max_w=1280)
            shots.append({"title": f"World {wi + 1} · {worlds[wi]['name']}", "caption": "Live Unity frame. The bot is at the controls.", "img": rel})

    html = open(os.path.join(DOCS, "index.html")).read()
    data = json.loads(re.search(r"const DATA = (\{.*?\});", html).group(1))
    data["worlds"] = world_rows
    data["enemies"] = enemy_rows
    if shots:
        data["shots"] = shots
    hero_power = {
        "super_beet_boy_base_16f": ("Run, variable-height jump, stomp combos, shell kicks", "Starting form"),
        "power_01_vine_whip": ("Lash foes, break bricks, tear thorns, zip to vine hooks", "Opens Briar gates (V)"),
        "power_02_crimson_dash": ("Invincible ground and air dash", "Smashes crystal and Crystal gates (Y)"),
        "power_03_chili_flame": ("Bouncing fireballs", "Melts ice and Frozen gates (F)"),
        "power_04_dewdrop_bubble": ("Deep-water diving and bubble shots", "Opens the deep water"),
        "power_05_acorn_drill": ("Forward corkscrew and downward drill dive", "Bores cracked rock and Iron-Root gates (R)"),
        "power_06_maple_cape": ("Glide, ride updrafts, spin attack", "Crosses sky chasms"),
    }
    for h in data["heroes"]:
        if h["id"] in hero_power:
            h["power"], h["gate"] = hero_power[h["id"]]
    item_names = {
        8: ("Golden Beet Coin", "100 coins = full heal"), 11: ("Sprout Jar", "Bonus treasure"), 7: ("Starlight Medallion", "19 hidden, every 4 = +1 heart"),
        14: ("Emerald Pipe", "Decoration"), 9: ("Heart Berry", "Restores a heart"),
    }
    for it in data["items"]:
        if it["idx"] in item_names:
            it["name"], it["sub"] = item_names[it["idx"]]
    html = html.replace(re.search(r"const DATA = (\{.*?\});", html).group(1), json.dumps(data, ensure_ascii=False))

    # originality pass on prose
    repl = [
        ("A vibrant retro Super Mario World meets Metroidvania HD 2D platformer", "An original retro-styled HD Metroidvania platformer"),
        ("custom Super Mario World–inspired AI behaviors", "its own hand-tuned AI behavior"),
        ("Classic SMW", "Classic"), ("SMW ", ""), ("Super Mario World", "classic 16-bit"),
        ("Full 20-World Unity 6 WebGL Build · 19 MB", "Full 20-World Unity 6 WebGL Build"),
    ]
    for a, b in repl:
        html = html.replace(a, b)

    # world-card level map strip (once)
    if "world-map-strip" not in html:
        html = html.replace(
            """    <div class="world-body">
      <p>${w.desc}</p>""",
            """    ${w.map ? `<div class="world-map-strip" onclick="openLightbox('${w.map}', 'World ${w.num}: ${w.name}', 'Full level map · ${w.width} tiles wide')"><img src="${w.map}" alt="World ${w.num} level map" loading="lazy" /></div>` : ''}
    <div class="world-body">
      <p>${w.desc}</p>""")
        html = html.replace("</style>", """.world-map-strip{height:92px;overflow-x:auto;overflow-y:hidden;background:#0b0918;cursor:zoom-in;border-top:2px solid rgba(255,255,255,.08);scrollbar-width:thin}
.world-map-strip img{height:100%;width:auto;max-width:none;display:block;image-rendering:auto}
</style>""", 1)

    report = os.path.join(ROOT, "perf", "funreport.json")
    if os.path.exists(report):
        rep = json.load(open(report))
        def st(r, who, key, default=0):
            s = r.get(who) or {}
            return s.get(key, default)
        rows = "".join(
            f"<tr><td>W{r['world']}</td><td>{r['name']}</td><td>{st(r, 'expert', 'seconds'):.0f}s</td><td>{st(r, 'casual', 'seconds'):.0f}s</td>"
            f"<td>{st(r, 'casual', 'damage')}</td><td>{r.get('engagement', 0) * 100:.0f}%</td><td>{r.get('score', 0):.0f}</td></tr>"
            for r in rep.get("worlds", []))
        section = f"""<section id="bot-tested" class="controls-section"><div class="container"><div class="section-head">
<span class="section-badge">Every world played start to finish by an AI</span><h2>Bot-Tested for Fun</h2>
<p>A planning bot plays the full game from World 1 to the final boss, twice. An <b>expert</b> run proves every relic, medallion and boss is reachable and fair. A <b>casual</b> run adds human-like reaction delays and sloppy inputs to measure difficulty spikes, dead time and pacing.</p></div>
<div style="overflow-x:auto"><table class="bot-table"><thead><tr><th>World</th><th>Name</th><th>Expert</th><th>Casual</th><th>Casual hits</th><th>Engaged</th><th>Fun score</th></tr></thead><tbody>{rows}</tbody></table></div></div></section>"""
        html = re.sub(r'<section id="bot-tested".*?</section>', "", html, flags=re.S)
        html = html.replace('<section id="controls"', section + '\n\n<section id="controls"', 1)
        if ".bot-table" not in html:
            html = html.replace("</style>", """.bot-table{width:100%;border-collapse:collapse;font-weight:700;background:rgba(10,8,24,.55);border-radius:14px;overflow:hidden}
.bot-table th,.bot-table td{padding:10px 12px;text-align:left;border-bottom:1px solid rgba(255,255,255,.08)}
.bot-table th{background:rgba(255,255,255,.08);color:#FFD866;font-size:13px;text-transform:uppercase;letter-spacing:.06em}
</style>""", 1)

    open(os.path.join(DOCS, "index.html"), "w").write(html)
    left = [t for t in ("Koopa", "Boo-nion", "Puffitu", "Spiny", "Thwomp", "Mario", "SMW", "Dinosaur Land") if t in html]
    print("site updated", "| stale terms:", left or "none")


if __name__ == "__main__":
    sys.exit(main())
