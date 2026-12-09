namespace SuperBeetBoy
{
    public sealed class EnemyDef
    {
        public int index;
        public string id;
        public string name;
        public EnemyBehaviorType behavior;
        public int hp;
        public float speed;
        public bool stompable;     // false = touching from above hurts (spiky / fiery / ghostly)
        public bool flying;        // ignores gravity, art pivot centered
        public float w;
        public float h;
        public int score;

        public EnemyDef(int index, string id, string name, EnemyBehaviorType behavior, int hp, float speed,
            bool stompable, bool flying, float w, float h, int score)
        {
            this.index = index; this.id = id; this.name = name; this.behavior = behavior; this.hp = hp;
            this.speed = speed; this.stompable = stompable; this.flying = flying; this.w = w; this.h = h;
            this.score = score;
        }
    }

    public sealed class WorldInfo
    {
        public int index;
        public int number => index + 1;
        public string name;
        public string levelFile;
        public int act;
        public BiomeMusicMood music;
        public WeatherType weather;
        public PowerType relic;     // Base = none
        public bool grantsRootKey;
        public bool slippery;
        public bool dark;
        public bool underwater;
        public int bossId;          // 0 = none
        public string gimmick;      // short design note shown on the map
        public float mapX;
        public float mapY;
    }

    public sealed class BossDef
    {
        public int id;
        public string name;
        public int spriteEnemy;
        public int hp;
        public float scale;
        public string title;
    }

    /// <summary>
    /// Static design data for every enemy, world and boss. Pure C# so the headless bot and the
    /// Unity runtime agree on every number.
    /// </summary>
    public static class WorldCatalog
    {
        public const int WorldCount = 20;

        public static readonly EnemyDef[] Enemies =
        {
            new EnemyDef(0,  "01_grumpy_turnip",        "Turnip Stomper",      EnemyBehaviorType.Walker,          1, 2.0f, true,  false, 0.90f, 0.95f, 100),
            new EnemyDef(1,  "02_shell_radish",         "Shellback Radish",    EnemyBehaviorType.ShellWalker,     1, 2.1f, true,  false, 0.90f, 0.95f, 150),
            new EnemyDef(2,  "03_snap_pea_hopper",      "Snap-Pea Hopper",     EnemyBehaviorType.Hopper,          1, 2.4f, true,  false, 0.85f, 0.85f, 150),
            new EnemyDef(3,  "04_chomper_flytrap",      "Chomper Flytrap",     EnemyBehaviorType.AmbushPlant,     2, 0.0f, false, false, 0.95f, 1.35f, 200),
            new EnemyDef(4,  "05_acorn_bomber",         "Acorn Bomber",        EnemyBehaviorType.Thrower,         1, 1.6f, true,  false, 0.90f, 0.95f, 200),
            new EnemyDef(5,  "06_cloud_dandelion",      "Puff Dandelion",      EnemyBehaviorType.FloaterSine,     1, 1.8f, true,  true,  0.95f, 0.85f, 200),
            new EnemyDef(6,  "07_spiky_artichoke",      "Artichoke Prickler",  EnemyBehaviorType.SpikyWalker,     2, 1.7f, false, false, 0.90f, 0.95f, 200),
            new EnemyDef(7,  "08_ghost_onion",          "Peekaboo Onion",      EnemyBehaviorType.ShyGhost,        2, 1.7f, false, true,  0.90f, 0.95f, 250),
            new EnemyDef(8,  "09_lava_pepper",          "Magma Jalapeno",      EnemyBehaviorType.Hopper,          1, 2.2f, false, false, 0.80f, 1.00f, 250),
            new EnemyDef(9,  "10_frost_broccoli",       "Glacier Broccoling",  EnemyBehaviorType.Thrower,         2, 1.4f, true,  false, 0.95f, 1.05f, 250),
            new EnemyDef(10, "11_mushroom_bouncer",     "Toadstool Thumper",   EnemyBehaviorType.Hopper,          1, 1.8f, true,  false, 0.95f, 1.00f, 200),
            new EnemyDef(11, "12_honey_hornet",         "Nectar Hornet",       EnemyBehaviorType.Swooper,         1, 3.4f, true,  true,  0.85f, 0.80f, 200),
            new EnemyDef(12, "13_cactus_bandit",        "Prickle Bandito",     EnemyBehaviorType.Thrower,         2, 1.5f, false, false, 0.90f, 1.10f, 250),
            new EnemyDef(13, "14_coral_crab",           "Reef Snapper",        EnemyBehaviorType.Charger,         1, 2.0f, true,  false, 1.00f, 0.85f, 200),
            new EnemyDef(14, "15_puffer_melon",         "Puffer Melon",        EnemyBehaviorType.InflateMine,     1, 1.0f, true,  true,  0.95f, 0.95f, 250),
            new EnemyDef(15, "16_clockwork_beetle",     "Brass Cog-Beetle",    EnemyBehaviorType.SpikyWalker,     2, 2.6f, false, false, 0.95f, 0.85f, 300),
            new EnemyDef(16, "17_crystal_bat",          "Amethyst Fruit-Bat",  EnemyBehaviorType.Swooper,         1, 3.6f, true,  true,  0.90f, 0.75f, 200),
            new EnemyDef(17, "18_slime_squash",         "Ooze Pumpkin",        EnemyBehaviorType.Hopper,          1, 1.8f, true,  false, 0.95f, 0.95f, 200),
            new EnemyDef(18, "19_bone_carrot",          "Dry-Root Skeleton",   EnemyBehaviorType.RebuildSkeleton, 1, 1.9f, true,  false, 0.85f, 1.15f, 250),
            new EnemyDef(19, "20_grimstone_gourd",   "Grimstone Gourd",     EnemyBehaviorType.Crusher,         99, 0.0f, false, true, 1.50f, 1.50f, 0),
            new EnemyDef(20, "21_magi_eggplant",        "Magi-Aubergine",      EnemyBehaviorType.Teleporter,      2, 2.0f, true,  true,  0.90f, 1.10f, 400),
            new EnemyDef(21, "22_charger_corn",         "Chargin' Cob",        EnemyBehaviorType.Charger,         2, 2.2f, true,  false, 0.90f, 1.15f, 300),
            new EnemyDef(22, "23_thunder_lemon",        "Volt Citron",         EnemyBehaviorType.Swooper,         1, 3.8f, false, true,  0.85f, 0.85f, 300),
            new EnemyDef(23, "24_shadow_truffle",       "Umbra Truffle",       EnemyBehaviorType.Teleporter,      1, 2.0f, true,  false, 0.90f, 0.90f, 300),
            new EnemyDef(24, "25_molten_mole",          "Cinder Mole",         EnemyBehaviorType.BurrowMole,      1, 2.6f, true,  false, 0.90f, 0.95f, 200),
            new EnemyDef(25, "26_sky_pelican",          "Gale Albatross",      EnemyBehaviorType.FloaterSine,     2, 2.8f, true,  true,  1.20f, 0.90f, 300),
            new EnemyDef(26, "27_candy_gummy_slime",    "Jellyberry Blob",     EnemyBehaviorType.Hopper,          1, 1.6f, true,  false, 0.95f, 0.85f, 200),
            new EnemyDef(27, "28_clock_ghost_lantern",  "Wisp Lantern",        EnemyBehaviorType.Orbiter,         1, 2.2f, true,  true,  0.85f, 0.95f, 250),
            new EnemyDef(28, "29_iron_rutabaga_knight", "Rutabaga Sentinel",   EnemyBehaviorType.ArmoredSentinel, 3, 1.5f, true,  false, 1.05f, 1.35f, 500),
            new EnemyDef(29, "30_star_sprout_mimic",    "Cosmic Starfruit",    EnemyBehaviorType.Orbiter,         2, 2.6f, true,  true,  0.95f, 0.95f, 450),
        };

        public static readonly BossDef[] Bosses =
        {
            null,
            new BossDef { id = 1, name = "Thicket Titan",        spriteEnemy = 0,  hp = 4, scale = 2.6f, title = "Guardian of the Grotto" },
            new BossDef { id = 2, name = "Tidecrusher Snapper",  spriteEnemy = 13, hp = 6, scale = 2.6f, title = "Terror of the Sunken Greenhouse" },
            new BossDef { id = 3, name = "Phantom Shallot",      spriteEnemy = 7,  hp = 6, scale = 2.6f, title = "Lord of Pumpkin Manor" },
            new BossDef { id = 4, name = "Stormwing Albatross",  spriteEnemy = 25, hp = 6, scale = 2.5f, title = "Sovereign of the Cloudtops" },
            new BossDef { id = 5, name = "The Wither Court",     spriteEnemy = 28, hp = 15, scale = 2.4f, title = "Rutabaga Sentinel - Magi-Aubergine - Cosmic Starfruit" },
        };

        public static readonly WorldInfo[] Worlds = BuildWorlds();

        private static WorldInfo W(int i, string name, string file, int act, BiomeMusicMood mood, WeatherType weather,
            float mx, float my, string gimmick)
        {
            return new WorldInfo
            {
                index = i, name = name, levelFile = file, act = act, music = mood, weather = weather,
                mapX = mx, mapY = my, gimmick = gimmick, relic = PowerType.Base
            };
        }

        private static WorldInfo[] BuildWorlds()
        {
            WorldInfo[] w =
            {
                W(0,  "Sunlit Garden Plains",        "w01", 1, BiomeMusicMood.GardenCheer,  WeatherType.Petals,         0.07f, 0.52f, "Learn to run, stomp and bounce"),
                W(1,  "Root Burrow Caverns",         "w02", 1, BiomeMusicMood.CavernGroove, WeatherType.DustMotes,      0.14f, 0.34f, "Crumbling tunnels and moles"),
                W(2,  "Bramble Thicket Woods",       "w03", 1, BiomeMusicMood.GardenCheer,  WeatherType.Fireflies,      0.21f, 0.55f, "Claim the Briar Whip"),
                W(3,  "Bioluminescent Fungal Grotto","w04", 1, BiomeMusicMood.CavernGroove, WeatherType.GlowingSpores,  0.28f, 0.30f, "Mushroom springs + Boss: Thicket Titan"),
                W(4,  "Amber Honeycomb Hive",        "w05", 2, BiomeMusicMood.GardenCheer,  WeatherType.HoneySparkles,  0.35f, 0.56f, "Claim the Acorn Drill"),
                W(5,  "Sunkissed Spice Dunes",       "w06", 2, BiomeMusicMood.VolcanoDrive, WeatherType.SandShimmer,    0.42f, 0.38f, "Sinking sand and buried ruins"),
                W(6,  "Coral Tidepool Lagoon",       "w07", 2, BiomeMusicMood.AquaticWaltz, WeatherType.Bubbles,        0.48f, 0.62f, "Claim the Dewdrop Aqua"),
                W(7,  "Abyssal Sunken Greenhouse",   "w08", 2, BiomeMusicMood.AquaticWaltz, WeatherType.Bubbles,        0.53f, 0.80f, "Deep dive + Boss: Tidecrusher Snapper"),
                W(8,  "Frostmint Glacier Peaks",     "w09", 3, BiomeMusicMood.SkySoar,      WeatherType.Snowfall,       0.56f, 0.44f, "Slippery ice slides"),
                W(9,  "Chili Caldera Volcano",       "w10", 3, BiomeMusicMood.VolcanoDrive, WeatherType.RisingEmbers,   0.61f, 0.24f, "Claim the Chili Flame"),
                W(10, "Bogberry Ooze Marsh",         "w11", 3, BiomeMusicMood.HauntedManor, WeatherType.Fireflies,      0.65f, 0.56f, "Frozen gate, bog hoppers"),
                W(11, "Haunted Pumpkin Manor",       "w12", 3, BiomeMusicMood.HauntedManor, WeatherType.HauntedMist,    0.70f, 0.74f, "Shy ghosts + Boss: Phantom Shallot"),
                W(12, "Clockwork Conservatory",      "w13", 4, BiomeMusicMood.CavernGroove, WeatherType.SteamPuffs,     0.73f, 0.46f, "Moving gears, claim the Comet Dash"),
                W(13, "Amethyst Crystal Mines",      "w14", 4, BiomeMusicMood.CavernGroove, WeatherType.CrystalSparkles,0.77f, 0.25f, "Crystal walls and dash gaps"),
                W(14, "Golden Maple Canopy",         "w15", 4, BiomeMusicMood.SkySoar,      WeatherType.AutumnLeaves,   0.80f, 0.56f, "Climb the canopy, claim the Maple Cape"),
                W(15, "Cloudtop Sky Orchard",        "w16", 4, BiomeMusicMood.SkySoar,      WeatherType.CloudWisps,     0.84f, 0.78f, "Glide the skies + Boss: Stormwing"),
                W(16, "Thunder-Citron Spire",        "w17", 5, BiomeMusicMood.VolcanoDrive, WeatherType.StormSparks,    0.87f, 0.44f, "Updraft tower climb"),
                W(17, "Sugarberry Orchard Valley",   "w18", 5, BiomeMusicMood.GardenCheer,  WeatherType.SugarSprinkles, 0.90f, 0.66f, "Jelly trampolines"),
                W(18, "Ancient Root Temple Ruins",   "w19", 5, BiomeMusicMood.CavernGroove, WeatherType.DustMotes,      0.92f, 0.30f, "Every power, claim the Root Key"),
                W(19, "Starlight Citadel",           "w20", 5, BiomeMusicMood.CitadelBoss,  WeatherType.CosmicStars,    0.96f, 0.52f, "Final Boss: The Wither Court"),
            };

            w[2].relic = PowerType.BriarWhip;
            w[4].relic = PowerType.AcornDrill;
            w[6].relic = PowerType.DewdropAqua;
            w[9].relic = PowerType.ChiliFlame;
            w[12].relic = PowerType.CometDash;
            w[14].relic = PowerType.MapleCape;
            w[18].grantsRootKey = true;

            w[8].slippery = true;
            w[11].dark = true;
            w[7].underwater = true;

            w[3].bossId = 1;
            w[7].bossId = 2;
            w[11].bossId = 3;
            w[15].bossId = 4;
            w[19].bossId = 5;
            return w;
        }

        /// <summary>The order relics are earned on the critical path.</summary>
        public static readonly PowerType[] RelicOrder =
        {
            PowerType.BriarWhip, PowerType.AcornDrill, PowerType.DewdropAqua,
            PowerType.ChiliFlame, PowerType.CometDash, PowerType.MapleCape
        };

        public static int RelicWorld(PowerType p)
        {
            for (int i = 0; i < Worlds.Length; i++)
                if (Worlds[i].relic == p) return i;
            return -1;
        }

        public static PowerType RequiredPowerForGate(GateType gate)
        {
            switch (gate)
            {
                case GateType.BriarGate: return PowerType.BriarWhip;
                case GateType.CrystalGate: return PowerType.CometDash;
                case GateType.FrozenGate: return PowerType.ChiliFlame;
                case GateType.FloodedGate: return PowerType.DewdropAqua;
                case GateType.IronRootGate: return PowerType.AcornDrill;
                case GateType.SkyChasmGate: return PowerType.MapleCape;
                default: return PowerType.Base;
            }
        }

        public static string PowerName(PowerType p)
        {
            switch (p)
            {
                case PowerType.BriarWhip: return "Briar Whip";
                case PowerType.CometDash: return "Comet Dash";
                case PowerType.ChiliFlame: return "Chili Flame";
                case PowerType.DewdropAqua: return "Dewdrop Aqua";
                case PowerType.AcornDrill: return "Acorn Drill";
                case PowerType.MapleCape: return "Maple Cape";
                default: return "Beet Boy";
            }
        }

        public static ItemIconIndex RelicIcon(PowerType p)
        {
            switch (p)
            {
                case PowerType.BriarWhip: return ItemIconIndex.BriarRelic;
                case PowerType.CometDash: return ItemIconIndex.CometRelic;
                case PowerType.ChiliFlame: return ItemIconIndex.ChiliRelic;
                case PowerType.DewdropAqua: return ItemIconIndex.AquaRelic;
                case PowerType.AcornDrill: return ItemIconIndex.DrillRelic;
                case PowerType.MapleCape: return ItemIconIndex.CapeRelic;
                default: return ItemIconIndex.BeetCoin;
            }
        }
    }
}
