#!/usr/bin/env python3
"""Generate the Super Beet Boy themed GitHub Pages marketing site under docs/.

Exports optimized crisp transparent WebP assets for all:
  - 7 Hero 16-frame sprite sheets (Base + 6 Metroidvania Power Forms)
  - 1 Items/Relics/Blocks 16-icon sheet
  - 30 Unique Enemy 16-frame sprite sheets
  - 20 Unique World modular tileset sheets
  - 6 Real Metal-rendered Unity 6 in-game screenshots
And generates docs/index.html + docs/.nojekyll.
"""
import json
from pathlib import Path
from PIL import Image

DOCS = Path("docs")
ASSETS_OUT = DOCS / "assets"


def export_webp(src: Path, dst: Path, max_dim: int, quality: int = 86):
    dst.parent.mkdir(parents=True, exist_ok=True)
    im = Image.open(src)
    mode = "RGBA" if "A" in im.mode else "RGB"
    im = im.convert(mode)
    if max(im.size) > max_dim:
        im.thumbnail((max_dim, max_dim), Image.Resampling.LANCZOS)
    im.save(dst, format="WEBP", quality=quality, method=4)


def main():
    DOCS.mkdir(parents=True, exist_ok=True)
    (DOCS / ".nojekyll").write_text("", encoding="utf-8")

    # 1. Export all 7 Hero sheets (normalized foot-aligned from Unity GameArt!)
    hero_meta = [
        {"id": "super_beet_boy_base_16f", "name": "Super Beet Boy", "tag": "Base Hero", "power": "Core Platforming, Coyote Jump, Wall-Jump & Stomp Combos", "gate": "Starting Form", "color": "#D91E5B", "rows": ["Idle", "Run", "Jump", "Action"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/super_beet_boy_base_16f.png"},
        {"id": "power_01_vine_whip", "name": "Briar Whip Beet", "tag": "Power 1 · World 3", "power": "Thorny Rose-Vine Lash & Overhead Vine-Hook Grapple Swing", "gate": "Unlocks Bramble Gates", "color": "#28A745", "rows": ["Idle", "Run", "Whip", "Grapple"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_01_vine_whip.png"},
        {"id": "power_02_crimson_dash", "name": "Comet Juice Dash", "tag": "Power 2 · World 13", "power": "Invincible Crimson Air-Dash & Downward Meteor Ground Slam", "gate": "Shatters Crystal Gates", "color": "#E62266", "rows": ["Idle", "Sprint", "Dash", "Slam"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_02_crimson_dash.png"},
        {"id": "power_03_chili_flame", "name": "Chili Flame Beet", "tag": "Power 3 · World 10", "power": "Bouncing 16-bit Super Fireballs & Warm Lantern Heat Aura", "gate": "Melts Frozen Ice Gates", "color": "#F25C19", "rows": ["Idle", "Run", "Fireball", "Aura"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_03_chili_flame.png"},
        {"id": "power_04_dewdrop_bubble", "name": "Dewdrop Aqua Beet", "tag": "Power 4 · World 7", "power": "360° Underwater Hydro-Jet Swim & Recharging Bubble Shield", "gate": "Opens Flooded Abyss Gates", "color": "#1CA8D6", "rows": ["Idle", "Swim", "Hydro", "Bubble"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_04_dewdrop_bubble.png"},
        {"id": "power_05_acorn_drill", "name": "Iron-Acorn Drill", "tag": "Power 5 · World 5", "power": "Corkscrew Rock-Drill Charge & Crouched Acorn Shell Armor", "gate": "Drills Iron-Root Gates", "color": "#B86E24", "rows": ["Idle", "March", "Drill", "Burrow"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_05_acorn_drill.png"},
        {"id": "power_06_maple_cape", "name": "Golden Maple Cape", "tag": "Power 6 · World 15", "power": "Classic 16-bit Cape Glide, Dive-Swoop Pull-Up & Spin Deflect", "gate": "Clears Sky Chasm Gates", "color": "#E59819", "rows": ["Idle", "Sprint", "Flight", "Spin"], "src": "SuperBeetBoyUnity/Assets/Resources/GameArt/Hero/power_06_maple_cape.png"},
    ]
    for h in hero_meta:
        dst = ASSETS_OUT / "hero" / f"{h['id']}.webp"
        export_webp(Path(h["src"]), dst, max_dim=768, quality=86)
        h["img"] = f"assets/hero/{h['id']}.webp"
        del h["src"]

    # 2. Export Items sheet
    export_webp(Path("SuperBeetBoyUnity/Assets/Resources/GameArt/Items/items_powers_gates.png"), ASSETS_OUT / "items/items_powers_gates.webp", max_dim=768, quality=88)

    items_meta = [
        ("Briar Whip Relic", "Relic #1 · World 3"), ("Comet Juice Core", "Relic #2 · World 13"),
        ("Chili Flame Relic", "Relic #3 · World 10"), ("Aqua Dewdrop Pearl", "Relic #4 · World 7"),
        ("Iron-Acorn Drill", "Relic #5 · World 5"), ("Golden Maple Feather", "Relic #6 · World 15"),
        ("Ancient Root Key", "Citadel Key · World 19"), ("Starlight Medallion", "20 Hidden Collectibles"),
        ("Golden Beet Coin", "100 Coins = 1-UP"), ("Crimson Heart Berry", "Restores Health"),
        ("Super Seed Gem", "Bonus Treasure"), ("1-UP Sprout Jar", "+1 Life & Max Heart"),
        ("Golden ? Block", "Bump From Below"), ("Mossy Brick Block", "Smash With Powers"),
        ("Emerald Warp Pipe", "World Transitions"), ("Save Shrine Crystal", "Checkpoint & Heal")
    ]

    # 3. Export ALL 30 Unique Enemies
    enemy_details = [
        (1, "01_grumpy_turnip", "Turnip Stomper", 1, "Ground Bruiser", "Waddles & charges head-first when provoked"),
        (2, "02_shell_radish", "Shellback Radish", 1, "Kickable Shell", "Retracts into a striped watermelon-gourd shell you can kick"),
        (3, "03_snap_pea_hopper", "Snap-Pea Hopper", 1, "Spring Hopper", "Three peas in a spring-tailed pod leaping & spitting peas"),
        (4, "04_chomper_flytrap", "Chomper Flytrap", 3, "Ambush Plant", "Snaps spotted jaws and spits purple thorn-seeds"),
        (5, "05_acorn_bomber", "Acorn Bomber", 3, "Ranged Bomber", "Marches under an oak-cap helmet lobbing fuse-lit bombs"),
        (6, "06_cloud_dandelion", "Puff Dandelion", 16, "Sky Dropper", "Goggled dandelion imp riding a smiling cloud dropping burrs"),
        (7, "07_spiky_artichoke", "Artichoke Prickler", 2, "Spiky Roller", "Spike-armored top that curls into a rolling thornball"),
        (8, "08_ghost_onion", "Peekaboo Onions", 12, "Shy Ghost", "Freezes & covers its blushing face when you look at it!"),
        (9, "09_lava_pepper", "Magma Jalapeño", 10, "Volcanic Hopper", "Leaping lava pepper breathing molten salsa sparks"),
        (10, "10_frost_broccoli", "Glacier Broccoling", 9, "Frost Golem", "Snow-capped ice golem breathing frost & slamming glaciers"),
        (11, "11_mushroom_bouncer", "Toadstool Thumper", 4, "Boxer Brute", "Heavyweight spotted mushroom throwing golden haymakers"),
        (12, "12_honey_hornet", "Nectar Hornet", 5, "Aerial Lancer", "Buzzing bee-knight swooping with a honey-dripping lance"),
        (13, "13_cactus_bandit", "Prickle Bandito", 6, "Desert Outlaw", "Sombrero-tossing cactus gunslinger flinging needles"),
        (14, "14_coral_crab", "Reef Snapper", 7, "Coastal Crab", "Conch-shelled hermit crab snapping giant claws & bubbles"),
        (15, "15_puffer_melon", "Puffer Melon", 8, "Inflating Mine", "Watermelon pufferfish inflating into a spiky floating mine"),
        (16, "16_clockwork_beetle", "Brass Cog-Beetle", 13, "Clockwork Dash", "Wind-up steampunk scarab crackling with cyan sparks"),
        (17, "17_crystal_bat", "Amethyst Fruit-Bat", 14, "Cave Swooper", "Crystalline purple cave bat unleashing sonic rings"),
        (18, "18_slime_squash", "Ooze Pumpkin", 11, "Slime Splitter", "Translucent swamp jelly squash that splits when defeated"),
        (19, "19_bone_carrot", "Dry-Root Skeleton", 19, "Crumble Undead", "Crumbles to bones when stomped, then magically reassembles"),
        (20, "20_grimstone_gourd", "Grimstone Gourd", 19, "Crusher Monolith", "Rumbles angrily before slamming violently onto the floor"),
        (21, "21_magi_eggplant", "Magi-Aubergine", 20, "Arcane Boss", "Teleporting eggplant sorcerer casting geometric 16-bit spells"),
        (22, "22_charger_corn", "Chargin' Cob", 15, "Linebacker", "Football-helmeted corn brute popping into popcorn on KO"),
        (23, "23_thunder_lemon", "Volt Citron", 17, "Storm Sprite", "Hyperactive electric lemon zapping neon lightning bolts"),
        (24, "24_shadow_truffle", "Umbra Truffle", 12, "Shadow Ninja", "Vanishes in smoke leaving a wooden mushroom-log decoy"),
        (25, "25_molten_mole", "Cinder Mole", 2, "Burrow Miner", "Pops straight out of subterranean dirt mounds tossing embers"),
        (26, "26_sky_pelican", "Gale Albatross", 16, "Sky Pirate", "Aviator seabird dive-bombing and dropping pinecone cargo"),
        (27, "27_candy_gummy_slime", "Jellyberry Blob", 18, "Gummy Bouncer", "Translucent berry-jam cube that bounces you like a trampoline"),
        (28, "28_clock_ghost_lantern", "Wisp Lantern", 12, "Phantom Light", "Haunted Victorian brass lantern firing blue spirit wisps"),
        (29, "29_iron_rutabaga_knight", "Rutabaga Sentinel", 20, "Citadel Boss", "Shield-bearing iron castle knight with golden halberd cleave"),
        (30, "30_star_sprout_mimic", "Cosmic Starfruit", 20, "Final Overlord", "Celestial starfruit UFO unleashing rainbow star-ring volleys"),
    ]
    enemies_meta = []
    for num, key, name, world_num, role, desc in enemy_details:
        src = Path(f"SuperBeetBoyUnity/Assets/Resources/GameArt/Enemies/{key}.png")
        dst = ASSETS_OUT / "enemies" / f"{key}.webp"
        export_webp(src, dst, max_dim=512, quality=84)
        act = 1 if world_num <= 4 else (2 if world_num <= 8 else (3 if world_num <= 12 else (4 if world_num <= 16 else 5)))
        enemies_meta.append({
            "num": num, "id": key, "name": name, "world": world_num, "act": act,
            "role": role, "desc": desc, "img": f"assets/enemies/{key}.webp"
        })

    # 4. Export ALL 20 Unique Worlds
    world_details = [
        (1, "world_01_sunlit_garden", "Sunlit Garden Plains", 1, "#38A3F1", "#7FD4FF", "Start", "Bramble Shortcut", "Elder Sprout sends Super Beet Boy out across sunlit checkered soil, smiling hills & mushroom springs."),
        (2, "world_02_root_burrow_caverns", "Root Burrow Caverns", 1, "#2A1C16", "#63412B", "Open", "Iron-Root Shortcut", "Glowing golden underground root-veins, mine shafts, radish springs & burrowing Cinder Moles."),
        (3, "world_03_bramble_thicket", "Bramble Thicket Woods", 1, "#184231", "#579D6B", "Briar Whip Relic", "None", "Gnarled mossy forest canopies hiding the Briar Whip Relic and overhead vine grapple rings."),
        (4, "world_04_fungal_grotto", "Bioluminescent Fungal Grotto", 1, "#180C32", "#512687", "Medallion #4", "Briar Gate", "Neon cyan & magenta giant bouncy mushrooms, glowing spores & boxing Toadstool Thumpers."),
        (5, "world_05_amber_honeycomb_hive", "Amber Honeycomb Hive", 2, "#874A10", "#F0A82C", "Iron-Acorn Drill", "Briar Gate", "Dripping hexagonal beeswax climbs patrolled by Nectar Hornets guarding the Iron-Acorn Drill."),
        (6, "world_06_sunkissed_dunes", "Sunkissed Spice Dunes", 2, "#D96B27", "#F7BC5C", "Medallion #6", "Iron-Root Gate", "Terracotta beet-hieroglyph bricks, desert drum springs & sombrero-slinging Prickle Banditos."),
        (7, "world_07_coral_tidepools", "Coral Tidepool Lagoon", 2, "#1CA4D2", "#7CE4F5", "Dewdrop Aqua Relic", "Open", "Sunlit tropical reefs, giant clam-pearl springs & tidepools guarding the Dewdrop Aqua Relic."),
        (8, "world_08_sunken_greenhouse", "Abyssal Sunken Greenhouse", 2, "#08293D", "#1E7894", "Medallion #8", "Flooded Abyss Gate", "Full 360° underwater Victorian brass-and-glass botanical ruins patrolled by Puffer Melons."),
        (9, "world_09_frostmint_peaks", "Frostmint Glacier Peaks", 3, "#2A589E", "#99D2FA", "Medallion #9", "Frozen Ice Gate", "Sparkling icy glacier slopes, frosty snowmen & crystal-fisted Glacier Broccolings."),
        (10, "world_10_chili_caldera", "Chili Caldera Volcano", 3, "#360A09", "#DF5B19", "Chili Flame Relic", "Open", "Scorched obsidian basalt, molten magma bridges & blazing Chili Flame Relic atop the caldera."),
        (11, "world_11_ooze_marsh", "Bogberry Ooze Marsh", 3, "#1D142B", "#526940", "Medallion #11", "Frozen Ice Gate", "Twilight swamp boardwalks, bouncy frog lily-pads, witch cauldrons & splitting Ooze Pumpkins."),
        (12, "world_12_pumpkin_manor", "Haunted Pumpkin Manor", 3, "#150D26", "#4F2B6B", "Medallion #12", "Open", "Classic 16-bit Ghost House floorboards, sneaking-eye portraits, Peekaboo Onions & Umbra Truffles."),
        (13, "world_13_clockwork_conservatory", "Clockwork Conservatory", 4, "#302217", "#B8894B", "Comet Juice Dash", "Open", "Steampunk brass gears, ticking pendulum ledges & steam pipes hiding the Comet Juice Dash."),
        (14, "world_14_amethyst_mines", "Amethyst Crystal Mines", 4, "#1C0E33", "#7F3FA8", "Medallion #14", "Cracked Crystal Gate", "Faceted violet geode caverns, gem-filled minecarts, prism trampolines & Amethyst Fruit-Bats."),
        (15, "world_15_autumn_canopy", "Golden Maple Canopy", 4, "#6B351D", "#F7B354", "Golden Maple Cape", "Crystal Gate", "Crisp golden-crimson treetop rope bridges & updrafts crowning the legendary Golden Maple Cape!"),
        (16, "world_16_cloudtop_orchard", "Cloudtop Sky Orchard", 4, "#2F7EE6", "#A7DBFF", "Medallion #16", "Sky Chasm Gate", "Fluffy smiling cloud islands, rainbow bridges, golden-peach trees & soaring Gale Albatrosses."),
        (17, "world_17_storm_spire", "Thunder-Citron Spire", 5, "#121A30", "#4A6182", "Medallion #17", "Sky Chasm Gate", "Electrified storm-slate towers, crackling copper Tesla coils & hyperactive Volt Citrons."),
        (18, "world_18_sugar_bakery_valley", "Sugarberry Orchard Valley", 5, "#E8669A", "#FFC2D9", "Medallion #18", "Sky Chasm Gate", "Toasted waffle cliffs, strawberry frosting, cupcake islands & bouncy Jellyberry Blobs."),
        (19, "world_19_ancient_root_ruins", "Ancient Root Temple Ruins", 5, "#2C4A2C", "#BFA95E", "Ancient Root Key", "Crystal Gate", "Mayan sandstone reliefs, emerald flame braziers, Grimstone Gourds & the Citadel Skeleton Key."),
        (20, "world_20_starlight_citadel", "Starlight Citadel", 5, "#0B071C", "#54217D", "3-Phase Final Boss", "Grand Citadel Gate", "Obsidian astral masonry, nebula stained glass & the 3-Phase Final Boss to restore the Crown!"),
    ]
    worlds_meta = []
    for num, key, name, act, c1, c2, reward, gate, desc in world_details:
        src = Path(f"assets/worlds/{key}.png")
        dst = ASSETS_OUT / "worlds" / f"{key}.webp"
        export_webp(src, dst, max_dim=840, quality=84)
        home_enemies = [e["name"] for e in enemies_meta if e["world"] == num]
        worlds_meta.append({
            "num": num, "id": key, "name": name, "act": act,
            "c1": c1, "c2": c2, "reward": reward, "gate": gate,
            "desc": desc, "enemies": home_enemies, "img": f"assets/worlds/{key}.webp"
        })

    # 5. Export 6 Real Unity 6 Live Metal Screenshots
    shot_details = [
        ("shot_01_sunlit_garden", "World 1 · Sunlit Garden Plains", "Act I — Base Super Beet Boy facing Turnip Stomper & Shellback Radish"),
        ("shot_02_fungal_grotto", "World 4 · Bioluminescent Fungal Grotto", "Act I — Briar Whip Beet battling Toadstool Thumper beneath glowing spores"),
        ("shot_03_chili_caldera", "World 10 · Chili Caldera Volcano", "Act III — Chili Flame Beet blasting fireballs over molten basalt"),
        ("shot_04_pumpkin_manor", "World 12 · Haunted Pumpkin Manor", "Act III — Comet Juice Dash streaking past Peekaboo Onions & Umbra Truffle"),
        ("shot_05_cloudtop_orchard", "World 16 · Cloudtop Sky Orchard", "Act IV — Golden Maple Cape Beet soaring over rainbow bridges"),
        ("shot_06_starlight_citadel", "World 20 · Starlight Citadel Finale", "Act V — Iron-Acorn Drill Beet challenging the Iron Rutabaga Sentinel Boss"),
    ]
    shots_meta = []
    for key, title, caption in shot_details:
        src = Path(f"assets/previews/unity_shots/{key}.png")
        dst = ASSETS_OUT / "shots" / f"{key}.webp"
        export_webp(src, dst, max_dim=1120, quality=88)
        shots_meta.append({"title": title, "caption": caption, "img": f"assets/shots/{key}.webp"})

    data_json = json.dumps({
        "heroes": hero_meta,
        "items": [{"name": n, "sub": s, "idx": i} for i, (n, s) in enumerate(items_meta)],
        "enemies": enemies_meta,
        "worlds": worlds_meta,
        "shots": shots_meta
    })

    html_doc = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>Super Beet Boy — The Blight of the Starlight Citadel | Retro HD 2D Metroidvania</title>
<meta name="description" content="Super Beet Boy: A vibrant retro 16-bit platformer meets Metroidvania HD 2D platformer built in Unity 6 featuring 7 Hero Forms, 30 Animated Enemies, 20 Worlds, Gamepad & Multi-Touch support." />
<link rel="preconnect" href="https://fonts.googleapis.com" />
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
<link href="https://fonts.googleapis.com/css2?family=Fredoka:wght@500;600;700&family=Nunito:wght@600;700;800&display=swap" rel="stylesheet" />
<style>
  :root {{
    --ink: #2B1328;
    --beet: #D91E5B;
    --beet-dark: #9B0F3E;
    --leaf: #38C152;
    --leaf-dark: #1E7A34;
    --gold: #F8BD2A;
    --gold-dark: #B9770E;
    --parchment: #FFF9EA;
    --cream: #FFFDF7;
    --sky-top: #2694EC;
    --sky-mid: #74D4FF;
    --sky-low: #D8F5FF;
    --citadel: #130926;
    --citadel-mid: #28144F;
    --shadow: 0 6px 0 var(--ink);
    --shadow-sm: 0 4px 0 var(--ink);
  }}
  * {{ box-sizing: border-box; }}
  html {{ scroll-behavior: smooth; }}
  body {{
    margin: 0;
    font-family: 'Nunito', system-ui, -apple-system, sans-serif;
    color: var(--ink);
    background: var(--parchment);
    overflow-x: hidden;
  }}
  h1, h2, h3, h4, .display {{
    font-family: 'Fredoka', 'Nunito', system-ui, sans-serif;
    letter-spacing: 0.01em;
  }}

  /* STICKY GAME HEADER NAV */
  .topbar {{
    position: sticky;
    top: 0;
    z-index: 80;
    background: rgba(43, 19, 40, 0.94);
    backdrop-filter: blur(8px);
    border-bottom: 4px solid var(--gold);
    padding: 10px 20px;
  }}
  .topbar-inner {{
    max-width: 1240px;
    margin: 0 auto;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 14px;
    flex-wrap: wrap;
  }}
  .brand {{
    display: flex;
    align-items: center;
    gap: 10px;
    color: #fff;
    text-decoration: none;
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: 21px;
  }}
  .brand-badge {{
    width: 34px;
    height: 34px;
    border-radius: 10px;
    background: var(--beet);
    border: 2.5px solid var(--gold);
    display: grid;
    place-items: center;
    font-size: 16px;
    color: #fff;
  }}
  .nav-links {{
    display: flex;
    gap: 8px;
    flex-wrap: wrap;
    align-items: center;
  }}
  .nav-links a {{
    color: #FFEBF2;
    text-decoration: none;
    font-weight: 800;
    font-size: 13.5px;
    padding: 6px 12px;
    border-radius: 999px;
    transition: transform 0.12s, background 0.12s;
  }}
  .nav-links a:hover {{
    background: rgba(255,255,255,0.14);
    transform: translateY(-1px);
  }}
  .nav-links a.cta-mini {{
    background: var(--gold);
    color: var(--ink);
    border: 2px solid var(--ink);
  }}

  /* SUNLIT GARDEN HERO */
  .hero {{
    position: relative;
    background: linear-gradient(180deg, var(--sky-top) 0%, var(--sky-mid) 62%, var(--sky-low) 100%);
    padding: 54px 20px 104px;
    overflow: hidden;
  }}
  .cloud {{
    position: absolute;
    background: rgba(255,255,255,0.82);
    border-radius: 999px;
    filter: blur(0.5px);
    animation: drift 28s linear infinite;
    pointer-events: none;
  }}
  .cloud::before, .cloud::after {{
    content: "";
    position: absolute;
    background: inherit;
    border-radius: 50%;
  }}
  .cloud.c1 {{ width: 150px; height: 48px; top: 38px; left: 8%; }}
  .cloud.c1::before {{ width: 68px; height: 68px; top: -28px; left: 22px; }}
  .cloud.c1::after {{ width: 52px; height: 52px; top: -18px; left: 74px; }}
  .cloud.c2 {{ width: 180px; height: 54px; top: 88px; right: 10%; animation-duration: 36s; animation-direction: reverse; }}
  .cloud.c2::before {{ width: 76px; height: 76px; top: -32px; left: 32px; }}
  .cloud.c2::after {{ width: 62px; height: 62px; top: -22px; left: 90px; }}
  @keyframes drift {{
    0% {{ transform: translateX(-30px); }}
    50% {{ transform: translateX(35px); }}
    100% {{ transform: translateX(-30px); }}
  }}
  .hero-inner {{
    position: relative;
    z-index: 2;
    max-width: 1220px;
    margin: 0 auto;
    display: grid;
    grid-template-columns: 1.15fr 0.85fr;
    gap: 32px;
    align-items: center;
  }}
  @media (max-width: 860px) {{
    .hero-inner {{ grid-template-columns: 1fr; text-align: center; }}
    .hero-cta, .pill-row {{ justify-content: center; }}
  }}
  .eyebrow {{
    display: inline-block;
    background: var(--gold);
    color: var(--ink);
    border: 3px solid var(--ink);
    box-shadow: var(--shadow-sm);
    border-radius: 999px;
    padding: 5px 15px;
    font-weight: 800;
    font-size: 13px;
    text-transform: uppercase;
    margin-bottom: 14px;
  }}
  .hero-title {{
    margin: 0;
    font-size: clamp(46px, 7vw, 82px);
    line-height: 0.96;
    color: #FF3B74;
    -webkit-text-stroke: 3.5px var(--ink);
    text-shadow: 0 7px 0 var(--ink), 0 12px 24px rgba(43,19,40,0.28);
  }}
  .hero-subtitle {{
    font-family: 'Fredoka', sans-serif;
    font-size: clamp(20px, 2.8vw, 28px);
    color: var(--ink);
    margin: 14px 0 14px;
  }}
  .hero-desc {{
    font-size: 17px;
    line-height: 1.55;
    font-weight: 700;
    color: #24384E;
    max-width: 600px;
    margin: 0 0 22px;
  }}
  .hero-cta {{
    display: flex;
    gap: 12px;
    flex-wrap: wrap;
    margin-bottom: 20px;
  }}
  .btn {{
    display: inline-flex;
    align-items: center;
    gap: 8px;
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: 17px;
    padding: 13px 22px;
    border-radius: 16px;
    border: 3.5px solid var(--ink);
    box-shadow: var(--shadow);
    text-decoration: none;
    cursor: pointer;
    transition: transform 0.1s, box-shadow 0.1s;
  }}
  .btn:hover {{ transform: translateY(-2px); box-shadow: 0 8px 0 var(--ink); }}
  .btn:active {{ transform: translateY(3px); box-shadow: 0 3px 0 var(--ink); }}
  .btn-primary {{ background: var(--beet); color: #fff; }}
  .btn-gold {{ background: var(--gold); color: var(--ink); }}
  .btn-leaf {{ background: var(--leaf); color: #fff; }}

  .pill-row {{
    display: flex;
    gap: 8px;
    flex-wrap: wrap;
  }}
  .tag-pill {{
    background: rgba(255,255,255,0.88);
    border: 2.5px solid var(--ink);
    border-radius: 999px;
    padding: 5px 12px;
    font-size: 13px;
    font-weight: 800;
    color: var(--ink);
  }}

  /* LIVE HERO SPRITE STAGE CARD */
  .hero-stage-card {{
    background: linear-gradient(180deg, rgba(255,255,255,0.92), rgba(255,248,231,0.96));
    border: 4px solid var(--ink);
    border-radius: 26px;
    box-shadow: 0 10px 0 var(--ink);
    padding: 18px;
    text-align: center;
  }}
  .hero-canvas-wrap {{
    position: relative;
    border-radius: 18px;
    border: 3px solid var(--ink);
    background: linear-gradient(180deg, #49B6FF 0%, #9EE2FF 68%, #41C55B 68%, #C47F38 78%, #A26024 100%);
    height: 280px;
    display: grid;
    place-items: center;
    overflow: hidden;
  }}
  #heroStageCanvas {{ width: 240px; height: 240px; }}
  .hero-mini-switcher {{
    margin-top: 12px;
    display: flex;
    justify-content: center;
    gap: 6px;
    flex-wrap: wrap;
  }}
  .mini-chip {{
    border: 2.5px solid var(--ink);
    background: #fff;
    color: var(--ink);
    font-family: 'Fredoka', sans-serif;
    font-weight: 600;
    font-size: 12px;
    padding: 4px 10px;
    border-radius: 999px;
    cursor: pointer;
  }}
  .mini-chip.active {{ background: var(--beet); color: #fff; }}

  /* GRASSY CHECKERED SOIL DIVIDER */
  .grass-divider {{
    position: absolute;
    left: 0; right: 0; bottom: 0;
    height: 44px;
    background:
      linear-gradient(180deg, var(--leaf) 0 18px, var(--ink) 18px 22px, #C8833D 22px 44px);
    border-top: 4px solid var(--ink);
  }}

  /* SECTION CONTAINERS */
  section {{
    padding: 72px 20px;
  }}
  .container {{
    max-width: 1240px;
    margin: 0 auto;
  }}
  .section-head {{
    text-align: center;
    max-width: 780px;
    margin: 0 auto 36px;
  }}
  .section-head h2 {{
    margin: 0 0 10px;
    font-size: clamp(32px, 4.5vw, 48px);
    color: var(--ink);
  }}
  .section-head p {{
    margin: 0;
    font-size: 17px;
    font-weight: 700;
    color: #573B53;
    line-height: 1.5;
  }}
  .section-badge {{
    display: inline-block;
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: 13px;
    text-transform: uppercase;
    padding: 4px 14px;
    border-radius: 999px;
    border: 2.5px solid var(--ink);
    background: var(--gold);
    color: var(--ink);
    margin-bottom: 10px;
  }}

  /* PLAYABLE ARCADE CABINET SECTION */
  .play-section {{
    background: linear-gradient(180deg, #1A0E33 0%, #2C1554 55%, #160B2B 100%);
    color: #fff;
    border-bottom: 4px solid var(--ink);
    padding: 58px 20px 68px;
  }}
  .play-section .section-head h2 {{ color: var(--gold); }}
  .play-section .section-head p {{ color: #DDD4F5; }}
  .arcade-cabinet {{
    max-width: 1060px;
    margin: 0 auto;
    background: #231144;
    border: 5px solid var(--gold);
    border-radius: 26px;
    box-shadow: 0 12px 0 #090414, 0 24px 60px rgba(0,0,0,0.45);
    overflow: hidden;
  }}
  .arcade-screen {{
    position: relative;
    width: 100%;
    aspect-ratio: 16 / 9;
    background: #0D061B;
    overflow: hidden;
  }}
  .arcade-screen iframe {{
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    border: 0;
    display: block;
  }}
  .arcade-splash {{
    position: absolute;
    inset: 0;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    gap: 14px;
    padding: 20px;
    text-align: center;
    background: linear-gradient(180deg, rgba(19,9,38,0.48), rgba(19,9,38,0.82)), url('assets/shots/shot_01_sunlit_garden.webp') center/cover no-repeat;
  }}
  .arcade-play-btn {{
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: clamp(20px, 3vw, 28px);
    padding: 18px 34px;
    border-radius: 999px;
    border: 4px solid var(--ink);
    background: linear-gradient(180deg, #FF427B 0%, #D91E5B 100%);
    color: #fff;
    box-shadow: 0 7px 0 var(--ink), 0 0 32px rgba(248, 189, 42, 0.55);
    cursor: pointer;
    transition: transform 0.12s, box-shadow 0.12s;
  }}
  .arcade-play-btn:hover {{ transform: translateY(-3px) scale(1.02); box-shadow: 0 10px 0 var(--ink), 0 0 40px rgba(248, 189, 42, 0.78); }}
  .arcade-bar {{
    background: #140928;
    border-top: 3px solid rgba(248, 189, 42, 0.5);
    padding: 12px 18px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    flex-wrap: wrap;
    font-size: 13px;
    font-weight: 700;
    color: #D7CEEE;
  }}
  .arcade-actions {{ display: flex; gap: 8px; flex-wrap: wrap; }}
  .arcade-btn {{
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: 13px;
    padding: 6px 14px;
    border-radius: 999px;
    border: 2px solid var(--gold);
    background: #2C1654;
    color: #fff;
    text-decoration: none;
    cursor: pointer;
  }}
  .arcade-btn:hover {{ background: var(--gold); color: var(--ink); }}

  /* UNITY LIVE RENDERS SECTION */
  .shots-section {{
    background: #FFF2D6;
    border-bottom: 4px solid var(--ink);
  }}
  .shots-grid {{
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(340px, 1fr));
    gap: 20px;
  }}
  .shot-card {{
    background: #fff;
    border: 3.5px solid var(--ink);
    border-radius: 20px;
    box-shadow: var(--shadow);
    overflow: hidden;
    transition: transform 0.15s;
    cursor: pointer;
  }}
  .shot-card:hover {{ transform: translateY(-4px); }}
  .shot-card img {{ width: 100%; display: block; aspect-ratio: 16/9; object-fit: cover; border-bottom: 3px solid var(--ink); }}
  .shot-info {{ padding: 14px 16px; }}
  .shot-info h3 {{ margin: 0 0 4px; font-size: 18px; color: var(--beet-dark); }}
  .shot-info p {{ margin: 0; font-size: 14px; font-weight: 700; color: #533B4E; }}

  /* POWERS & HERO FORMS SECTION */
  .powers-section {{
    background: linear-gradient(180deg, #E8F9EE 0%, #FFF9EA 100%);
    border-bottom: 4px solid var(--ink);
  }}
  .power-tabs {{
    display: flex;
    justify-content: center;
    gap: 10px;
    flex-wrap: wrap;
    margin-bottom: 24px;
  }}
  .power-tab {{
    font-family: 'Fredoka', sans-serif;
    font-weight: 700;
    font-size: 14.5px;
    padding: 9px 16px;
    border-radius: 14px;
    border: 3px solid var(--ink);
    background: #fff;
    color: var(--ink);
    box-shadow: var(--shadow-sm);
    cursor: pointer;
    transition: transform 0.1s;
  }}
  .power-tab.active {{
    background: var(--beet);
    color: #fff;
    transform: translateY(-2px);
  }}
  .power-spotlight {{
    background: #fff;
    border: 4px solid var(--ink);
    border-radius: 24px;
    box-shadow: var(--shadow);
    padding: 24px;
    display: grid;
    grid-template-columns: 1fr 1.15fr;
    gap: 24px;
    align-items: center;
    margin-bottom: 30px;
  }}
  @media (max-width: 820px) {{ .power-spotlight {{ grid-template-columns: 1fr; }} }}
  .power-anim-row {{
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 10px;
  }}
  .anim-tile {{
    background: linear-gradient(180deg, #75D5FF 0%, #D9F5FF 76%, #40C45A 76%, #B46F2D 100%);
    border: 3px solid var(--ink);
    border-radius: 14px;
    padding: 6px;
    text-align: center;
  }}
  .anim-tile canvas {{ width: 100%; aspect-ratio: 1; display: block; }}
  .anim-tile span {{
    display: inline-block;
    margin-top: 4px;
    font-family: 'Fredoka', sans-serif;
    font-size: 12px;
    font-weight: 700;
    background: #fff;
    border: 2px solid var(--ink);
    border-radius: 999px;
    padding: 1px 8px;
  }}
  .sheet-preview {{
    background: #F4F0FA;
    border: 3px solid var(--ink);
    border-radius: 16px;
    padding: 10px;
    text-align: center;
  }}
  .sheet-preview img {{ width: 100%; max-width: 390px; height: auto; display: inline-block; }}

  /* ITEMS VAULT */
  .items-grid {{
    display: grid;
    grid-template-columns: repeat(8, minmax(0, 1fr));
    gap: 12px;
  }}
  @media (max-width: 1040px) {{ .items-grid {{ grid-template-columns: repeat(4, minmax(0, 1fr)); }} }}
  @media (max-width: 560px) {{ .items-grid {{ grid-template-columns: repeat(2, minmax(0, 1fr)); }} }}
  .item-card {{
    background: #fff;
    border: 3px solid var(--ink);
    border-radius: 16px;
    box-shadow: var(--shadow-sm);
    padding: 10px 8px;
    text-align: center;
  }}
  .item-card canvas {{ width: 72px; height: 72px; display: block; margin: 0 auto 6px; }}
  .item-card h4 {{ margin: 0; font-size: 13px; color: var(--ink); }}
  .item-card small {{ font-size: 11px; font-weight: 700; color: #6E4F69; }}

  /* 30-ENEMY ANIMATED BESTIARY */
  .enemies-section {{
    background: #FDF0F6;
    border-bottom: 4px solid var(--ink);
  }}
  .filter-bar {{
    display: flex;
    justify-content: center;
    gap: 8px;
    flex-wrap: wrap;
    margin-bottom: 22px;
  }}
  .pill-btn {{
    font-family: 'Fredoka', sans-serif;
    font-weight: 600;
    font-size: 13.5px;
    padding: 7px 14px;
    border-radius: 999px;
    border: 2.5px solid var(--ink);
    background: #fff;
    color: var(--ink);
    cursor: pointer;
  }}
  .pill-btn.active {{ background: var(--ink); color: var(--gold); }}
  .search-input {{
    font-family: 'Nunito', sans-serif;
    font-weight: 700;
    font-size: 14px;
    padding: 7px 14px;
    border-radius: 999px;
    border: 2.5px solid var(--ink);
    background: #fff;
    min-width: 210px;
  }}
  .enemies-grid {{
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
    gap: 16px;
  }}
  .enemy-card {{
    background: #fff;
    border: 3px solid var(--ink);
    border-radius: 18px;
    box-shadow: var(--shadow-sm);
    padding: 12px;
    display: flex;
    flex-direction: column;
    gap: 8px;
    transition: transform 0.12s;
  }}
  .enemy-card:hover {{ transform: translateY(-3px); }}
  .enemy-stage {{
    background: radial-gradient(circle at 50% 45%, #FFF8EC 0%, #EADDF2 100%);
    border: 2.5px solid var(--ink);
    border-radius: 12px;
    height: 146px;
    display: grid;
    place-items: center;
    position: relative;
  }}
  .enemy-stage canvas {{ width: 128px; height: 128px; }}
  .enemy-num {{
    position: absolute;
    top: 6px; left: 8px;
    font-family: 'Fredoka', sans-serif;
    font-size: 12px;
    font-weight: 700;
    background: var(--gold);
    border: 2px solid var(--ink);
    border-radius: 8px;
    padding: 1px 6px;
  }}
  .enemy-world-tag {{
    position: absolute;
    top: 6px; right: 8px;
    font-size: 11px;
    font-weight: 800;
    background: var(--ink);
    color: #fff;
    border-radius: 8px;
    padding: 2px 7px;
  }}
  .enemy-card h3 {{ margin: 0; font-size: 17px; color: var(--beet-dark); }}
  .enemy-role {{ font-size: 12px; font-weight: 800; color: var(--leaf-dark); text-transform: uppercase; }}
  .enemy-card p {{ margin: 0; font-size: 13px; font-weight: 700; color: #543D51; line-height: 1.35; }}

  /* 20 WORLDS & 5-ACT STORYLINE */
  .worlds-section {{
    background: linear-gradient(180deg, #FFF9EA 0%, #EFE9FA 65%, #1E113B 100%);
    border-bottom: 4px solid var(--ink);
  }}
  .story-acts {{
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
    gap: 12px;
    margin-bottom: 28px;
  }}
  .act-card {{
    background: #fff;
    border: 3px solid var(--ink);
    border-radius: 16px;
    box-shadow: var(--shadow-sm);
    padding: 14px;
    cursor: pointer;
    transition: transform 0.12s;
  }}
  .act-card.active {{ background: var(--gold); transform: translateY(-2px); }}
  .act-card h4 {{ margin: 0 0 4px; font-size: 15px; }}
  .act-card p {{ margin: 0; font-size: 12.5px; font-weight: 700; color: #4A3246; }}

  .worlds-grid {{
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(350px, 1fr));
    gap: 20px;
  }}
  .world-card {{
    background: #fff;
    border: 3.5px solid var(--ink);
    border-radius: 20px;
    box-shadow: var(--shadow);
    overflow: hidden;
    display: flex;
    flex-direction: column;
  }}
  .world-banner {{
    padding: 12px 14px;
    color: #fff;
    border-bottom: 3px solid var(--ink);
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 8px;
  }}
  .world-banner h3 {{ margin: 0; font-size: 18px; text-shadow: 0 2px 0 rgba(0,0,0,0.45); }}
  .world-act-pill {{
    background: rgba(0,0,0,0.35);
    border: 2px solid rgba(255,255,255,0.6);
    border-radius: 999px;
    padding: 2px 10px;
    font-size: 11px;
    font-weight: 800;
    white-space: nowrap;
  }}
  .world-tiles {{
    padding: 10px;
    border-bottom: 3px solid var(--ink);
  }}
  .world-tiles img {{ width: 100%; height: auto; display: block; border-radius: 8px; }}
  .world-body {{
    padding: 13px 15px;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }}
  .world-body p {{ margin: 0; font-size: 13.5px; font-weight: 700; color: #4A3348; line-height: 1.4; }}
  .world-meta {{
    display: flex;
    gap: 6px;
    flex-wrap: wrap;
  }}
  .w-chip {{
    font-size: 11.5px;
    font-weight: 800;
    padding: 3px 8px;
    border-radius: 8px;
    border: 2px solid var(--ink);
    background: #FFF6DC;
  }}
  .w-chip.relic {{ background: #DDFCE5; }}
  .w-chip.gate {{ background: #FFE2EE; }}

  /* CONTROLS & CITADEL FINALE */
  .controls-section {{
    background: var(--citadel);
    color: #fff;
    background-image: radial-gradient(circle at 20% 20%, rgba(168, 52, 235, 0.25), transparent 45%),
                      radial-gradient(circle at 80% 70%, rgba(217, 30, 91, 0.22), transparent 45%);
  }}
  .controls-section .section-head h2 {{ color: var(--gold); }}
  .controls-section .section-head p {{ color: #D7CEEE; }}
  .controls-grid {{
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(290px, 1fr));
    gap: 20px;
    margin-bottom: 42px;
  }}
  .ctrl-card {{
    background: var(--citadel-mid);
    border: 3.5px solid var(--gold);
    border-radius: 20px;
    padding: 22px;
    box-shadow: 0 7px 0 #070311;
  }}
  .ctrl-card h3 {{ margin: 0 0 12px; font-size: 22px; color: var(--gold); }}
  .ctrl-list {{ list-style: none; padding: 0; margin: 0; display: grid; gap: 9px; }}
  .ctrl-list li {{ display: flex; justify-content: space-between; gap: 10px; font-size: 14px; font-weight: 700; border-bottom: 1px dashed rgba(255,255,255,0.16); padding-bottom: 6px; }}
  .kbd {{
    background: #130926;
    border: 2px solid #8D65D6;
    border-radius: 8px;
    padding: 2px 8px;
    font-family: ui-monospace, monospace;
    font-size: 12px;
    color: #FFE47A;
    white-space: nowrap;
  }}
  .footer-cta {{
    text-align: center;
    background: rgba(255,255,255,0.06);
    border: 3px solid rgba(248, 189, 42, 0.55);
    border-radius: 24px;
    padding: 32px 20px;
  }}
  .footer-cta h3 {{ margin: 0 0 8px; font-size: 28px; color: #fff; }}
  .footer-cta p {{ margin: 0 0 20px; color: #D7CEEE; font-weight: 700; }}
  footer {{
    background: #090414;
    color: #A89BC7;
    text-align: center;
    padding: 22px 16px;
    font-size: 13px;
    font-weight: 700;
  }}
  footer a {{ color: var(--gold); text-decoration: none; }}

  /* LIGHTBOX */
  .lightbox {{
    position: fixed; inset: 0; z-index: 200;
    background: rgba(14, 7, 26, 0.9);
    display: none; place-items: center; padding: 20px;
  }}
  .lightbox.open {{ display: grid; }}
  .lightbox-inner {{
    max-width: 1080px; width: 100%;
    background: #1E113B; border: 4px solid var(--gold); border-radius: 20px;
    overflow: hidden;
  }}
  .lightbox-inner img {{ width: 100%; display: block; }}
  .lightbox-cap {{
    padding: 14px 18px; color: #fff; display: flex; justify-content: space-between; align-items: center; gap: 12px;
  }}
</style>
</head>
<body>

<nav class="topbar">
  <div class="topbar-inner">
    <a class="brand" href="#top"><span class="brand-badge">SB</span> Super Beet Boy</a>
    <div class="nav-links">
      <a class="cta-mini" href="#play-now">Play Now</a>
      <a href="#gameplay">Screenshots</a>
      <a href="#hero-powers">Hero &amp; 6 Powers</a>
      <a href="#bestiary">30 Enemies</a>
      <a href="#worlds">20 Worlds</a>
      <a href="#controls">Controls</a>
      <a href="https://github.com/nearbycoder/super-beet-boy" target="_blank" rel="noopener">GitHub</a>
    </div>
  </div>
</nav>

<header id="top" class="hero">
  <div class="cloud c1"></div>
  <div class="cloud c2"></div>
  <div class="hero-inner">
    <div>
      <span class="eyebrow">Retro SNES Spirit · High-Definition 2D · Unity 6</span>
      <h1 class="hero-title">SUPER BEET BOY</h1>
      <div class="hero-subtitle">The Blight of the Starlight Citadel</div>
      <p class="hero-desc">
        Leap, grapple, drill, blaze, swim, and soar across <strong>20 interconnected Metroidvania worlds</strong>!
        Reclaim all <strong>6 Elemental Relics</strong>, outsmart <strong>30 uniquely animated vegetable-kingdom foes</strong>,
        and shatter Magi-Aubergine's Wither Hex to restore the Great Harvest Crown.
      </p>
      <div class="hero-cta">
        <a class="btn btn-primary" href="#play-now" onclick="launchWebGame()">Play Now in Browser</a>
        <a class="btn btn-gold" href="#worlds">Explore All 20 Worlds</a>
        <a class="btn btn-leaf" href="#bestiary">Meet All 30 Enemies</a>
      </div>
      <div class="pill-row">
        <span class="tag-pill">7 Playable Hero Forms</span>
        <span class="tag-pill">30 Animated Enemies (480f)</span>
        <span class="tag-pill">20 Worlds (358 Tiles)</span>
        <span class="tag-pill">Gamepad + Multi-Touch</span>
      </div>
    </div>

    <div class="hero-stage-card">
      <div class="hero-canvas-wrap">
        <canvas id="heroStageCanvas" width="256" height="256"></canvas>
      </div>
      <div id="heroStageName" style="font-family:Fredoka,sans-serif;font-weight:700;font-size:19px;margin-top:10px;color:var(--beet-dark);">Super Beet Boy</div>
      <div id="heroStageSub" style="font-size:13px;font-weight:700;color:#553C52;">Click a form below to preview live animations!</div>
      <div class="hero-mini-switcher" id="heroMiniSwitcher"></div>
    </div>
  </div>
  <div class="grass-divider"></div>
</header>

<section id="play-now" class="play-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">Unity 6 WebGL · Play Directly in Your Browser</span>
      <h2>Play Super Beet Boy Right Here</h2>
      <p>Zero install required! Play the complete 20-world, 30-enemy, 5-act Metroidvania right inside this page with Keyboard, Xbox/PlayStation/Switch Gamepad, or Multi-Touch controls.</p>
    </div>
    <div class="arcade-cabinet">
      <div class="arcade-screen" id="arcadeScreen">
        <div class="arcade-splash" id="arcadeSplash">
          <span class="section-badge" style="margin-bottom:0;">Full 20-World Unity 6 WebGL Build · 19 MB</span>
          <button class="arcade-play-btn" onclick="launchWebGame()">▶ PLAY SUPER BEET BOY NOW</button>
          <div style="font-size:14px;font-weight:800;color:#FFF5CC;text-shadow:0 2px 6px rgba(0,0,0,0.85);">
            WASD / Arrows + Space + J/X · Plug in any Gamepad · Multi-Touch Ready
          </div>
        </div>
      </div>
      <div class="arcade-bar">
        <span>Click inside the game to focus keyboard · Press [M] for the 20-World Map · Toggle Touch HUD in Pause [Esc]</span>
        <div class="arcade-actions">
          <button class="arcade-btn" onclick="launchWebGame()">Launch / Reload</button>
          <button class="arcade-btn" onclick="fullscreenGame()">Fullscreen</button>
          <a class="arcade-btn" href="play/index.html" target="_blank" rel="noopener">Open Full-Tab</a>
        </div>
      </div>
    </div>
  </div>
</section>

<section id="gameplay" class="shots-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">Captured Live From Unity 6 Metal</span>
      <h2>Crisp High-Definition Retro Platforming</h2>
      <p>Every character, enemy, tile, spring pad, secret block, and locked Metroidvania gate is rendered from native RGBA HD art running at a locked 60 FPS with zero steady-state GC allocations.</p>
    </div>
    <div class="shots-grid" id="shotsGrid"></div>
  </div>
</section>

<section id="hero-powers" class="powers-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">7 Hero Forms · 112 Animated Frames · 16 Collectibles</span>
      <h2>Super Beet Boy &amp; His 6 Elemental Powers</h2>
      <p>Discover ancient Elemental Relics across the kingdom to transform Super Beet Boy, unlock sealed Metroidvania gates, and discover hidden Starlight Medallions in earlier worlds.</p>
    </div>
    <div class="power-tabs" id="powerTabs"></div>
    <div class="power-spotlight" id="powerSpotlight">
      <div>
        <span id="spotTag" class="section-badge">Base Hero</span>
        <h3 id="spotTitle" style="font-size:32px;margin:4px 0 8px;color:var(--beet-dark);">Super Beet Boy</h3>
        <p id="spotPower" style="font-size:16px;font-weight:700;line-height:1.5;color:#453042;margin:0 0 12px;"></p>
        <div id="spotGate" class="w-chip relic" style="display:inline-block;font-size:13px;margin-bottom:18px;"></div>
        <div class="power-anim-row" id="spotAnimRow"></div>
      </div>
      <div class="sheet-preview">
        <div style="font-family:Fredoka,sans-serif;font-weight:700;font-size:13px;margin-bottom:6px;color:#563A53;">Complete 16-Frame Native RGBA Sprite Sheet</div>
        <img id="spotSheetImg" src="" alt="Hero Sprite Sheet" />
      </div>
    </div>

    <div class="section-head" style="margin-top:44px;margin-bottom:22px;">
      <span class="section-badge">Power Relics · Keys · Interactive Blocks</span>
      <h2 style="font-size:32px;">All 16 Items &amp; Interactive World Objects</h2>
    </div>
    <div class="items-grid" id="itemsGrid"></div>
  </div>
</section>

<section id="bestiary" class="enemies-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">30 Unique Enemies · 480 Animation Frames</span>
      <h2>The Complete 30-Enemy Animated Bestiary</h2>
      <p>Every enemy has 16 hand-crafted animation frames—including a dedicated 4-frame living environmental idle loop—and custom classic 16-bit platformer inspired AI behaviors.</p>
    </div>
    <div class="filter-bar">
      <button class="pill-btn active" onclick="setEnemyRow(0, this)">Row 1: Living Idle</button>
      <button class="pill-btn" onclick="setEnemyRow(1, this)">Row 2: Patrol / Move</button>
      <button class="pill-btn" onclick="setEnemyRow(2, this)">Row 3: Attack</button>
      <button class="pill-btn" onclick="setEnemyRow(3, this)">Row 4: Special / KO</button>
      <input class="search-input" id="enemySearch" type="search" placeholder="Search all 30 enemies..." oninput="filterEnemies()" />
    </div>
    <div class="enemies-grid" id="enemiesGrid"></div>
  </div>
</section>

<section id="worlds" class="worlds-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">5-Act Storyline · 20 Interconnected Biomes</span>
      <h2>All 20 Worlds of the Harvest Kingdom</h2>
      <p>Journey through five story acts from Sunlit Garden Plains to the Starlight Citadel. Every world features its own modular 18-asset HD tileset, parallax weather, soundtrack, locked gates, and hidden Starlight Medallion.</p>
    </div>
    <div class="story-acts" id="storyActs">
      <div class="act-card active" onclick="filterWorlds(0, this)"><h4>All 5 Acts (20 Worlds)</h4><p>View every single biome &amp; tileset in the Harvest Kingdom.</p></div>
      <div class="act-card" onclick="filterWorlds(1, this)"><h4>Act I · Worlds 1–4</h4><p>Awakening of the Sprout — Garden, Caverns, Bramble &amp; Fungal Grotto.</p></div>
      <div class="act-card" onclick="filterWorlds(2, this)"><h4>Act II · Worlds 5–8</h4><p>Trails of Nectar, Sand &amp; Tide — Hive, Dunes, Lagoon &amp; Sunken Greenhouse.</p></div>
      <div class="act-card" onclick="filterWorlds(3, this)"><h4>Act III · Worlds 9–12</h4><p>Fire, Frost &amp; Phantom Halls — Glacier, Volcano, Marsh &amp; Pumpkin Manor.</p></div>
      <div class="act-card" onclick="filterWorlds(4, this)"><h4>Act IV · Worlds 13–16</h4><p>Gears, Gems &amp; Golden Skies — Clockwork, Mines, Canopy &amp; Cloudtop.</p></div>
      <div class="act-card" onclick="filterWorlds(5, this)"><h4>Act V · Worlds 17–20</h4><p>Ascent to Starlight Citadel — Storm Spire, Sugar Valley, Ruins &amp; Final Boss.</p></div>
    </div>
    <div class="worlds-grid" id="worldsGrid"></div>
  </div>
</section>

<section id="controls" class="controls-section">
  <div class="container">
    <div class="section-head">
      <span class="section-badge">Play Your Way · Auto-Detecting Controls</span>
      <h2>Keyboard, Gamepad &amp; Multi-Touch Ready</h2>
      <p>Plug in an Xbox, PlayStation DualSense, or Nintendo Switch Pro controller, play with classic keyboard controls, or jump right in with responsive multi-touch virtual controls.</p>
    </div>
    <div class="controls-grid">
      <div class="ctrl-card">
        <h3>Gamepad (Xbox / PS / Switch)</h3>
        <ul class="ctrl-list">
          <li><span>Move / Aim / Swim</span><span class="kbd">Left Stick / D-Pad</span></li>
          <li><span>Jump / Wall-Jump / Glide</span><span class="kbd">A / Cross</span></li>
          <li><span>Active Power / Ground Slam</span><span class="kbd">X / Square / B</span></li>
          <li><span>Cycle Elemental Powers</span><span class="kbd">LB / RB · L1 / R1</span></li>
          <li><span>Sprint Boost</span><span class="kbd">Y / Triangle</span></li>
          <li><span>20-World Map / Pause</span><span class="kbd">Back / Start</span></li>
        </ul>
      </div>
      <div class="ctrl-card">
        <h3>Multi-Touch Virtual HUD</h3>
        <ul class="ctrl-list">
          <li><span>360° Analog Movement</span><span class="kbd">Left Thumbstick</span></li>
          <li><span>Variable Jump &amp; Cape Glide</span><span class="kbd">Hold JUMP Pad</span></li>
          <li><span>Dynamic Relic Action</span><span class="kbd">Tap POWER Pad</span></li>
          <li><span>Quick Relic Switch</span><span class="kbd">◀ / ▶ Buttons</span></li>
          <li><span>World Map &amp; Pause</span><span class="kbd">Top-Right Pills</span></li>
          <li><span>Simultaneous Multi-Finger</span><span class="kbd">Move + Jump + Power</span></li>
        </ul>
      </div>
      <div class="ctrl-card">
        <h3>Keyboard Controls</h3>
        <ul class="ctrl-list">
          <li><span>Move / Crouch / Swim</span><span class="kbd">WASD / Arrows</span></li>
          <li><span>Jump / Drop-Through</span><span class="kbd">Space / Z / K</span></li>
          <li><span>Active Power Action</span><span class="kbd">J / X / Click</span></li>
          <li><span>Direct Power Select</span><span class="kbd">1–6 · 0 · Q / E</span></li>
          <li><span>Sprint Boost</span><span class="kbd">Shift</span></li>
          <li><span>20-World Map / Pause</span><span class="kbd">M / Tab · Esc</span></li>
        </ul>
      </div>
    </div>

    <div class="footer-cta">
      <h3>Ready to Restore the Great Harvest Crown?</h3>
      <p>Built in Unity 6 (6000.3.29f1) · 10 Quality &amp; Performance Passes · 15/15 Automated Tests Passing · 4-Voice Procedural Retro Audio</p>
      <div class="hero-cta" style="justify-content:center;margin-bottom:0;">
        <a class="btn btn-gold" href="https://github.com/nearbycoder/super-beet-boy" target="_blank" rel="noopener">Get Super Beet Boy on GitHub</a>
        <a class="btn btn-primary" href="#top">Back to Sunlit Garden</a>
      </div>
    </div>
  </div>
</section>

<footer>
  Super Beet Boy · Built with Unity 6 &amp; HD Native-RGBA 2D Art · <a href="https://github.com/nearbycoder/super-beet-boy" target="_blank" rel="noopener">github.com/nearbycoder/super-beet-boy</a> · <a href="https://buymeacoffee.com/nearbycoder" target="_blank" rel="noopener"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="display:inline;width:1em;height:1em;vertical-align:-.125em;margin-right:.35em"><path d="M4 9h13v7a4 4 0 0 1-4 4H8a4 4 0 0 1-4-4zM17 10h1a3 3 0 0 1 0 6h-1M8 3v2M13 3v2"/></svg>Buy me a coffee</a>
  <br>No accounts, cookies or player tracking. This website counts visitors, page views and play clicks anonymously.
</footer>

<div class="lightbox" id="lightbox" onclick="closeLightbox()">
  <div class="lightbox-inner" onclick="event.stopPropagation()">
    <img id="lbImg" src="" alt="" />
    <div class="lightbox-cap">
      <div><strong id="lbTitle"></strong><div id="lbSub" style="font-size:13px;color:#CFC5EB;"></div></div>
      <button class="pill-btn" onclick="closeLightbox()">Close</button>
    </div>
  </div>
</div>

<script>
const DATA = {data_json};

// Preload image cache for smooth canvas sprite animation
const imgCache = new Map();
function getImg(src) {{
  if (imgCache.has(src)) return imgCache.get(src);
  const im = new Image();
  im.src = src;
  imgCache.set(src, im);
  return im;
}}

// 1. LIVE HERO HEADER STAGE
let heroStageIdx = 0;
let heroStageRow = 1;
const heroMini = document.getElementById('heroMiniSwitcher');
DATA.heroes.forEach((h, i) => {{
  const b = document.createElement('button');
  b.className = 'mini-chip' + (i === 0 ? ' active' : '');
  b.textContent = h.name.replace(' Beet', '');
  b.onclick = () => {{
    heroStageIdx = i;
    heroStageRow = i === 0 ? 1 : 2;
    document.querySelectorAll('.mini-chip').forEach((x, xi) => x.classList.toggle('active', xi === i));
    document.getElementById('heroStageName').textContent = h.name;
    document.getElementById('heroStageSub').textContent = h.gate + ' · ' + h.power;
  }};
  heroMini.appendChild(b);
}});

// 2. LIVE UNITY SCREENSHOTS
const shotsGrid = document.getElementById('shotsGrid');
DATA.shots.forEach(s => {{
  const card = document.createElement('div');
  card.className = 'shot-card';
  card.innerHTML = `<img src="${{s.img}}" alt="${{s.title}}" loading="lazy" /><div class="shot-info"><h3>${{s.title}}</h3><p>${{s.caption}}</p></div>`;
  card.onclick = () => openLightbox(s.img, s.title, s.caption);
  shotsGrid.appendChild(card);
}});

// 3. INTERACTIVE 7 HERO FORMS SPOTLIGHT
let activePowerIdx = 0;
const powerTabs = document.getElementById('powerTabs');
const spotAnimRow = document.getElementById('spotAnimRow');
const spotCanvases = [];

function selectPower(idx) {{
  activePowerIdx = idx;
  const h = DATA.heroes[idx];
  document.querySelectorAll('.power-tab').forEach((b, bi) => b.classList.toggle('active', bi === idx));
  document.getElementById('spotTag').textContent = h.tag;
  document.getElementById('spotTitle').textContent = h.name;
  document.getElementById('spotPower').textContent = h.power;
  document.getElementById('spotGate').textContent = h.gate;
  document.getElementById('spotSheetImg').src = h.img;
  spotAnimRow.innerHTML = '';
  spotCanvases.length = 0;
  h.rows.forEach((lbl, r) => {{
    const div = document.createElement('div');
    div.className = 'anim-tile';
    div.innerHTML = `<canvas width="144" height="144"></canvas><span>${{lbl}}</span>`;
    spotAnimRow.appendChild(div);
    spotCanvases.push({{ canvas: div.querySelector('canvas'), row: r, img: getImg(h.img) }});
  }});
}}

DATA.heroes.forEach((h, i) => {{
  const btn = document.createElement('button');
  btn.className = 'power-tab' + (i === 0 ? ' active' : '');
  btn.textContent = h.name;
  btn.onclick = () => selectPower(i);
  powerTabs.appendChild(btn);
}});
selectPower(0);

// 4. ALL 16 ITEMS VAULT
const itemsGrid = document.getElementById('itemsGrid');
const itemsSheetImg = getImg('assets/items/items_powers_gates.webp');
const itemCanvases = [];
DATA.items.forEach(it => {{
  const c = document.createElement('div');
  c.className = 'item-card';
  c.innerHTML = `<canvas width="128" height="128"></canvas><h4>${{it.name}}</h4><small>${{it.sub}}</small>`;
  itemsGrid.appendChild(c);
  itemCanvases.push({{ canvas: c.querySelector('canvas'), idx: it.idx }});
}});
function drawItems() {{
  if (!itemsSheetImg.complete || !itemsSheetImg.naturalWidth) return;
  const cw = itemsSheetImg.naturalWidth / 4;
  const ch = itemsSheetImg.naturalHeight / 4;
  itemCanvases.forEach(it => {{
    const ctx = it.canvas.getContext('2d');
    ctx.clearRect(0, 0, 128, 128);
    ctx.drawImage(itemsSheetImg, (it.idx % 4) * cw, Math.floor(it.idx / 4) * ch, cw, ch, 4, 4, 120, 120);
  }});
}}
itemsSheetImg.addEventListener('load', drawItems);
if (itemsSheetImg.complete) drawItems();

// 5. ALL 30 ANIMATED ENEMIES BESTIARY
let enemyRow = 0;
const enemiesGrid = document.getElementById('enemiesGrid');
const enemyEntries = [];
const visibleEnemies = new Set();
const enemyObserver = new IntersectionObserver(entries => {{
  entries.forEach(en => {{
    const idx = parseInt(en.target.dataset.eidx, 10);
    if (en.isIntersecting) visibleEnemies.add(idx);
    else visibleEnemies.delete(idx);
  }});
}}, {{ rootMargin: '120px' }});

DATA.enemies.forEach((e, i) => {{
  const card = document.createElement('div');
  card.className = 'enemy-card';
  card.dataset.eidx = i;
  card.dataset.search = (e.name + ' ' + e.role + ' world ' + e.world + ' ' + e.desc).toLowerCase();
  card.innerHTML = `
    <div class="enemy-stage">
      <span class="enemy-num">#${{String(e.num).padStart(2,'0')}}</span>
      <span class="enemy-world-tag">World ${{e.world}}</span>
      <canvas width="160" height="160"></canvas>
    </div>
    <h3>${{e.name}}</h3>
    <div class="enemy-role">${{e.role}}</div>
    <p>${{e.desc}}</p>
  `;
  enemiesGrid.appendChild(card);
  enemyObserver.observe(card);
  enemyEntries.push({{ card, canvas: card.querySelector('canvas'), img: getImg(e.img), idx: i }});
}});

function setEnemyRow(r, btn) {{
  enemyRow = r;
  btn.parentElement.querySelectorAll('.pill-btn').forEach(b => b.classList.remove('active'));
  btn.classList.add('active');
}}
function filterEnemies() {{
  const q = document.getElementById('enemySearch').value.trim().toLowerCase();
  enemyEntries.forEach(en => {{
    en.card.style.display = (!q || en.card.dataset.search.includes(q)) ? '' : 'none';
  }});
}}

// 6. ALL 20 WORLDS SHOWCASE
const worldsGrid = document.getElementById('worldsGrid');
const worldCards = [];
DATA.worlds.forEach(w => {{
  const card = document.createElement('div');
  card.className = 'world-card';
  card.dataset.act = w.act;
  const enemyStr = w.enemies.length ? 'Home Foes: ' + w.enemies.join(', ') : 'Biome Patrols';
  card.innerHTML = `
    <div class="world-banner" style="background:linear-gradient(135deg, ${{w.c1}}, ${{w.c2}});">
      <h3>World ${{w.num}}: ${{w.name}}</h3>
      <span class="world-act-pill">Act ${{w.act}}</span>
    </div>
    <div class="world-tiles" style="background:linear-gradient(180deg, ${{w.c1}}26, ${{w.c2}}26);">
      <img src="${{w.img}}" alt="World ${{w.num}} Tileset" loading="lazy" />
    </div>
    <div class="world-body">
      <p>${{w.desc}}</p>
      <div class="world-meta">
        <span class="w-chip relic">Key Reward: ${{w.reward}}</span>
        <span class="w-chip gate">Gate: ${{w.gate}}</span>
        <span class="w-chip">${{enemyStr}}</span>
      </div>
    </div>
  `;
  worldsGrid.appendChild(card);
  worldCards.push(card);
}});

function filterWorlds(act, el) {{
  document.querySelectorAll('.act-card').forEach(c => c.classList.remove('active'));
  el.classList.add('active');
  worldCards.forEach(c => {{
    c.style.display = (act === 0 || parseInt(c.dataset.act, 10) === act) ? '' : 'none';
  }});
}}

// LIGHTBOX
function openLightbox(src, title, sub) {{
  document.getElementById('lbImg').src = src;
  document.getElementById('lbTitle').textContent = title;
  document.getElementById('lbSub').textContent = sub;
  document.getElementById('lightbox').classList.add('open');
}}
function closeLightbox() {{ document.getElementById('lightbox').classList.remove('open'); }}

// PLAYABLE WEBGL ARCADE LAUNCHER
function launchWebGame() {{
  const screen = document.getElementById('arcadeScreen');
  if (!screen) return;
  screen.innerHTML = '<iframe id="sbbGameFrame" src="play/index.html" allow="fullscreen; gamepad; autoplay" allowfullscreen title="Play Super Beet Boy"></iframe>';
  const frame = document.getElementById('sbbGameFrame');
  if (frame) frame.focus();
}}
function fullscreenGame() {{
  const frame = document.getElementById('sbbGameFrame');
  if (!frame) {{
    launchWebGame();
    setTimeout(fullscreenGame, 350);
    return;
  }}
  if (frame.requestFullscreen) frame.requestFullscreen();
  else if (frame.contentWindow) frame.contentWindow.postMessage('sbb-fullscreen', '*');
}}

// UNIFIED LIGHTWEIGHT SPRITE ANIMATOR TICK (210ms = ~5fps crisp retro-HD loop)
let animTick = 0;
const heroStageCanvas = document.getElementById('heroStageCanvas');
const heroStageCtx = heroStageCanvas.getContext('2d');

function drawFrame(ctx, img, col, row, size) {{
  if (!img || !img.complete || !img.naturalWidth) return;
  const cw = img.naturalWidth / 4;
  const ch = img.naturalHeight / 4;
  ctx.clearRect(0, 0, size, size);
  ctx.drawImage(img, col * cw, row * ch, cw, ch, 0, 0, size, size);
}}

setInterval(() => {{
  const col = animTick % 4;
  animTick++;

  // Header hero canvas
  const hh = DATA.heroes[heroStageIdx];
  drawFrame(heroStageCtx, getImg(hh.img), col, heroStageRow, 256);

  // Power spotlight 4-row canvases
  spotCanvases.forEach(sc => drawFrame(sc.canvas.getContext('2d'), sc.img, col, sc.row, 144));

  // Only animate visible enemy cards in viewport (silky performance!)
  visibleEnemies.forEach(idx => {{
    const en = enemyEntries[idx];
    if (en && en.card.style.display !== 'none') {{
      drawFrame(en.canvas.getContext('2d'), en.img, col, enemyRow, 160);
    }}
  }});
}}, 210);
</script>
<script referrerpolicy="no-referrer">(async u=>{{try{{await fetch(u,{{referrerPolicy:"no-referrer"}});await import(u)}}catch{{}}}})("https://app.bloodhog.com/t.js?k=bhp_vmv0pzxpanWX-gxDD8FDERhCVG3ifzQiM7_yXF1Ddm4")</script>
</body>
</html>
"""
    (DOCS / "index.html").write_text(html_doc, encoding="utf-8")
    total_mb = sum(p.stat().st_size for p in DOCS.rglob("*") if p.is_file()) / (1024 * 1024)
    print(f"Built docs/index.html + assets cleanly ({total_mb:.2f} MB total across {len(list(DOCS.rglob('*.webp')))} WebP assets).")


if __name__ == "__main__":
    main()
