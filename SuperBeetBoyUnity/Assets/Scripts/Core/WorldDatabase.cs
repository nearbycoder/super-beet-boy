using UnityEngine;

namespace SuperBeetBoy
{
    public class EnemyDefinition
    {
        public int index;
        public string id;
        public string name;
        public EnemyBehaviorType behavior;
        public int maxHp;
        public float moveSpeed;
        public bool stompImmune;
        public int scoreValue;
        public float scale;

        public EnemyDefinition(int index, string id, string name, EnemyBehaviorType behavior, int maxHp, float moveSpeed, bool stompImmune, int scoreValue, float scale = 1.0f)
        {
            this.index = index;
            this.id = id;
            this.name = name;
            this.behavior = behavior;
            this.maxHp = maxHp;
            this.moveSpeed = moveSpeed;
            this.stompImmune = stompImmune;
            this.scoreValue = scoreValue;
            this.scale = scale;
        }
    }

    public class WorldDefinition
    {
        public int index;            // 0..19
        public int worldNumber;      // 1..20
        public string name;
        public int act;              // 1..5
        public BiomeMusicMood music;
        public WeatherType weather;
        public Color skyTop;
        public Color skyMid;
        public Color skyHorizon;
        public Color hillTint;
        public bool isUnderwater;
        public bool isSlippery;
        public bool isDarkManor;
        public bool hasBossArena;
        public int[] enemyIndices;   // home enemies spawned here
        public PowerType relicReward; // Base = none
        public bool grantsRootKey;
        public GateType entryGate;   // gate locking main inner vault / eastern progression
        public int westWorld;        // -1 if none
        public int eastWorld;        // -1 if none
        public int secretWorld;      // optional Metroidvania shortcut connection (-1 if none)
        public GateType secretGate;  // gate protecting secretWorld shortcut
        public Vector2 mapPosition;  // normalized 0..1 coords on World Map UI
        public int layoutSeed;       // deterministic handcrafted rhythm pattern
    }

    /// <summary>
    /// Authoritative database for all 30 unique enemies and all 20 interconnected Metroidvania worlds.
    /// Guarantees every single enemy (30/30), every power relic (6/6), and every world (20/20) is playable & reachable.
    /// </summary>
    public static class WorldDatabase
    {
        public static readonly EnemyDefinition[] Enemies =
        {
            new EnemyDefinition(0,  "01_grumpy_turnip",        "Turnip Stomper",     EnemyBehaviorType.StomperCharger,  1, 2.6f, false, 100, 1.00f),
            new EnemyDefinition(1,  "02_shell_radish",         "Koopa Radish",       EnemyBehaviorType.ShellKoopa,      2, 2.4f, false, 150, 1.05f),
            new EnemyDefinition(2,  "03_snap_pea_hopper",      "Snap-Pea Hopper",    EnemyBehaviorType.HopperShooter,   1, 2.2f, false, 150, 1.00f),
            new EnemyDefinition(3,  "04_chomper_flytrap",      "Chomper Flytrap",    EnemyBehaviorType.AmbushPlant,     2, 0.0f, true,  200, 1.15f),
            new EnemyDefinition(4,  "05_acorn_bomber",         "Acorn Bomber",       EnemyBehaviorType.RangedToss,      2, 2.0f, false, 200, 1.00f),
            new EnemyDefinition(5,  "06_cloud_dandelion",      "Puffitu Cloud",      EnemyBehaviorType.SkyDropper,      2, 3.4f, false, 250, 1.10f),
            new EnemyDefinition(6,  "07_spiky_artichoke",      "Artichoke Spiny",    EnemyBehaviorType.SpikyRoller,     2, 2.5f, true,  200, 1.00f),
            new EnemyDefinition(7,  "08_ghost_onion",          "Boo-nion",           EnemyBehaviorType.ShyGhost,        2, 3.0f, true,  250, 1.05f),
            new EnemyDefinition(8,  "09_lava_pepper",          "Magma Jalapeno",     EnemyBehaviorType.HopperShooter,   2, 2.8f, true,  250, 1.05f),
            new EnemyDefinition(9,  "10_frost_broccoli",       "Glacier Broccoling", EnemyBehaviorType.RangedToss,      3, 1.9f, false, 250, 1.15f),
            new EnemyDefinition(10, "11_mushroom_bouncer",     "Toadstool Thumper",  EnemyBehaviorType.RangedToss,      3, 2.1f, false, 250, 1.15f),
            new EnemyDefinition(11, "12_honey_hornet",         "Nectar Hornet",      EnemyBehaviorType.SwooperFlyer,    2, 3.8f, false, 200, 1.05f),
            new EnemyDefinition(12, "13_cactus_bandit",        "Prickle Bandito",    EnemyBehaviorType.RangedToss,      2, 2.4f, true,  250, 1.10f),
            new EnemyDefinition(13, "14_coral_crab",           "Reef Snapper",       EnemyBehaviorType.RangedToss,      2, 2.6f, false, 200, 1.05f),
            new EnemyDefinition(14, "15_puffer_melon",         "Puffer Melon",       EnemyBehaviorType.InflateMine,     2, 2.2f, true,  250, 1.05f),
            new EnemyDefinition(15, "16_clockwork_beetle",     "Brass Cog-Beetle",   EnemyBehaviorType.SpikyRoller,     3, 3.2f, true,  300, 1.05f),
            new EnemyDefinition(16, "17_crystal_bat",          "Amethyst Fruit-Bat", EnemyBehaviorType.SwooperFlyer,    2, 4.0f, false, 200, 1.00f),
            new EnemyDefinition(17, "18_slime_squash",         "Ooze Pumpkin",       EnemyBehaviorType.HopperShooter,   2, 2.0f, false, 200, 1.05f),
            new EnemyDefinition(18, "19_bone_carrot",          "Dry-Root Skeleton",  EnemyBehaviorType.DrySkeleton,     2, 2.5f, false, 250, 1.10f),
            new EnemyDefinition(19, "20_stone_thwomp_gourd",   "Grimstone Gourd",    EnemyBehaviorType.ThwompSlam,      4, 0.0f, true,  350, 1.30f),
            new EnemyDefinition(20, "21_magi_eggplant",        "Magi-Aubergine",     EnemyBehaviorType.TeleportWizard,  4, 2.6f, false, 400, 1.15f),
            new EnemyDefinition(21, "22_charger_corn",         "Chargin' Cob",       EnemyBehaviorType.StomperCharger,  3, 4.4f, false, 300, 1.15f),
            new EnemyDefinition(22, "23_thunder_lemon",        "Volt Citron",        EnemyBehaviorType.SwooperFlyer,    2, 4.2f, true,  300, 1.00f),
            new EnemyDefinition(23, "24_shadow_truffle",       "Umbra Truffle",      EnemyBehaviorType.TeleportWizard,  2, 3.6f, false, 300, 1.00f),
            new EnemyDefinition(24, "25_molten_mole",          "Cinder Mole",        EnemyBehaviorType.BurrowMole,      2, 3.3f, false, 200, 1.00f),
            new EnemyDefinition(25, "26_sky_pelican",          "Gale Albatross",     EnemyBehaviorType.SkyDropper,      3, 4.1f, false, 300, 1.20f),
            new EnemyDefinition(26, "27_candy_gummy_slime",    "Jellyberry Blob",    EnemyBehaviorType.HopperShooter,   2, 2.1f, false, 200, 1.05f),
            new EnemyDefinition(27, "28_clock_ghost_lantern",  "Wisp Lantern",       EnemyBehaviorType.SwooperFlyer,    2, 2.8f, true,  250, 1.05f),
            new EnemyDefinition(28, "29_iron_rutabaga_knight", "Rutabaga Sentinel",  EnemyBehaviorType.ArmoredSentinel, 5, 2.6f, true,  500, 1.30f),
            new EnemyDefinition(29, "30_star_sprout_mimic",    "Cosmic Starfruit",   EnemyBehaviorType.CosmicOrbiter,   4, 3.5f, false, 450, 1.15f)
        };

        public static readonly WorldDefinition[] Worlds = BuildWorlds();

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.gray;
        }

        private static WorldDefinition[] BuildWorlds()
        {
            return new[]
            {
                new WorldDefinition {
                    index = 0, worldNumber = 1, name = "Sunlit Garden Plains", act = 1,
                    music = BiomeMusicMood.GardenCheer, weather = WeatherType.Petals,
                    skyTop = Hex("#38A3F1"), skyMid = Hex("#7FD4FF"), skyHorizon = Hex("#D6F5FF"), hillTint = Hex("#48B85F"),
                    enemyIndices = new[] { 0, 1, 2 },
                    relicReward = PowerType.Base, entryGate = GateType.None,
                    westWorld = -1, eastWorld = 1, secretWorld = 4, secretGate = GateType.BriarGate,
                    mapPosition = new Vector2(0.08f, 0.50f), layoutSeed = 101
                },
                new WorldDefinition {
                    index = 1, worldNumber = 2, name = "Root Burrow Caverns", act = 1,
                    music = BiomeMusicMood.CavernGroove, weather = WeatherType.DustMotes,
                    skyTop = Hex("#1F1612"), skyMid = Hex("#3B281E"), skyHorizon = Hex("#63412B"), hillTint = Hex("#4A3022"),
                    enemyIndices = new[] { 6, 24, 0 },
                    relicReward = PowerType.Base, entryGate = GateType.None,
                    westWorld = 0, eastWorld = 2, secretWorld = 3, secretGate = GateType.IronRootGate,
                    mapPosition = new Vector2(0.16f, 0.34f), layoutSeed = 102
                },
                new WorldDefinition {
                    index = 2, worldNumber = 3, name = "Bramble Thicket Woods", act = 1,
                    music = BiomeMusicMood.GardenCheer, weather = WeatherType.Fireflies,
                    skyTop = Hex("#163D2D"), skyMid = Hex("#2B6A4A"), skyHorizon = Hex("#6BB37B"), hillTint = Hex("#1D4F38"),
                    enemyIndices = new[] { 3, 4, 1 },
                    relicReward = PowerType.BriarWhip, entryGate = GateType.None,
                    westWorld = 1, eastWorld = 3, secretWorld = 4, secretGate = GateType.BriarGate,
                    mapPosition = new Vector2(0.24f, 0.52f), layoutSeed = 103
                },
                new WorldDefinition {
                    index = 3, worldNumber = 4, name = "Bioluminescent Fungal Grotto", act = 1,
                    music = BiomeMusicMood.CavernGroove, weather = WeatherType.GlowingSpores,
                    skyTop = Hex("#140B29"), skyMid = Hex("#28154E"), skyHorizon = Hex("#4B227C"), hillTint = Hex("#361C63"),
                    enemyIndices = new[] { 10, 16, 3 },
                    relicReward = PowerType.Base, entryGate = GateType.BriarGate,
                    westWorld = 2, eastWorld = 4, secretWorld = -1, secretGate = GateType.None,
                    mapPosition = new Vector2(0.30f, 0.28f), layoutSeed = 104
                },
                new WorldDefinition {
                    index = 4, worldNumber = 5, name = "Amber Honeycomb Hive", act = 2,
                    music = BiomeMusicMood.GardenCheer, weather = WeatherType.HoneySparkles,
                    skyTop = Hex("#7C440F"), skyMid = Hex("#C97B1A"), skyHorizon = Hex("#FFD66B"), hillTint = Hex("#B86B14"),
                    enemyIndices = new[] { 11, 2, 4 },
                    relicReward = PowerType.AcornDrill, entryGate = GateType.BriarGate,
                    westWorld = 3, eastWorld = 5, secretWorld = 0, secretGate = GateType.BriarGate,
                    mapPosition = new Vector2(0.36f, 0.55f), layoutSeed = 105
                },
                new WorldDefinition {
                    index = 5, worldNumber = 6, name = "Sunkissed Spice Dunes", act = 2,
                    music = BiomeMusicMood.VolcanoDrive, weather = WeatherType.SandShimmer,
                    skyTop = Hex("#D96B27"), skyMid = Hex("#F5A642"), skyHorizon = Hex("#FFE6A7"), hillTint = Hex("#C97D38"),
                    enemyIndices = new[] { 12, 6, 24 },
                    relicReward = PowerType.Base, entryGate = GateType.IronRootGate,
                    westWorld = 4, eastWorld = 6, secretWorld = 9, secretGate = GateType.IronRootGate,
                    mapPosition = new Vector2(0.44f, 0.40f), layoutSeed = 106
                },
                new WorldDefinition {
                    index = 6, worldNumber = 7, name = "Coral Tidepool Lagoon", act = 2,
                    music = BiomeMusicMood.AquaticWaltz, weather = WeatherType.Bubbles,
                    skyTop = Hex("#1EA8D6"), skyMid = Hex("#63D9F0"), skyHorizon = Hex("#C8FAF2"), hillTint = Hex("#38B2B8"),
                    enemyIndices = new[] { 13, 14, 1 },
                    relicReward = PowerType.DewdropAqua, entryGate = GateType.None,
                    westWorld = 5, eastWorld = 7, secretWorld = 8, secretGate = GateType.None,
                    mapPosition = new Vector2(0.51f, 0.62f), layoutSeed = 107
                },
                new WorldDefinition {
                    index = 7, worldNumber = 8, name = "Abyssal Sunken Greenhouse", act = 2,
                    music = BiomeMusicMood.AquaticWaltz, weather = WeatherType.Bubbles,
                    skyTop = Hex("#08293D"), skyMid = Hex("#0F4C68"), skyHorizon = Hex("#1F7E99"), hillTint = Hex("#12475E"),
                    isUnderwater = true,
                    enemyIndices = new[] { 14, 13, 11 },
                    relicReward = PowerType.Base, entryGate = GateType.FloodedGate,
                    westWorld = 6, eastWorld = 8, secretWorld = 10, secretGate = GateType.FloodedGate,
                    mapPosition = new Vector2(0.56f, 0.78f), layoutSeed = 108
                },
                new WorldDefinition {
                    index = 8, worldNumber = 9, name = "Frostmint Glacier Peaks", act = 3,
                    music = BiomeMusicMood.SkySoar, weather = WeatherType.Snowfall,
                    skyTop = Hex("#28559A"), skyMid = Hex("#69A8E8"), skyHorizon = Hex("#DDF4FF"), hillTint = Hex("#8EC5F0"),
                    isSlippery = true,
                    enemyIndices = new[] { 9, 5, 16 },
                    relicReward = PowerType.Base, entryGate = GateType.None,
                    westWorld = 7, eastWorld = 9, secretWorld = 14, secretGate = GateType.FrozenGate,
                    mapPosition = new Vector2(0.57f, 0.42f), layoutSeed = 109
                },
                new WorldDefinition {
                    index = 9, worldNumber = 10, name = "Chili Caldera Volcano", act = 3,
                    music = BiomeMusicMood.VolcanoDrive, weather = WeatherType.RisingEmbers,
                    skyTop = Hex("#290909"), skyMid = Hex("#6E1710"), skyHorizon = Hex("#DF5B19"), hillTint = Hex("#4B120E"),
                    enemyIndices = new[] { 8, 24, 6 },
                    relicReward = PowerType.ChiliFlame, entryGate = GateType.None,
                    westWorld = 8, eastWorld = 10, secretWorld = 5, secretGate = GateType.IronRootGate,
                    mapPosition = new Vector2(0.62f, 0.25f), layoutSeed = 110
                },
                new WorldDefinition {
                    index = 10, worldNumber = 11, name = "Bogberry Ooze Marsh", act = 3,
                    music = BiomeMusicMood.HauntedManor, weather = WeatherType.Fireflies,
                    skyTop = Hex("#191124"), skyMid = Hex("#2E2440"), skyHorizon = Hex("#526342"), hillTint = Hex("#2E3A2B"),
                    enemyIndices = new[] { 17, 3, 10 },
                    relicReward = PowerType.Base, entryGate = GateType.FrozenGate,
                    westWorld = 9, eastWorld = 11, secretWorld = 7, secretGate = GateType.FloodedGate,
                    mapPosition = new Vector2(0.66f, 0.56f), layoutSeed = 111
                },
                new WorldDefinition {
                    index = 11, worldNumber = 12, name = "Haunted Pumpkin Manor", act = 3,
                    music = BiomeMusicMood.HauntedManor, weather = WeatherType.HauntedMist,
                    skyTop = Hex("#140C24"), skyMid = Hex("#291742"), skyHorizon = Hex("#4D2A66"), hillTint = Hex("#241538"),
                    isDarkManor = true,
                    enemyIndices = new[] { 7, 23, 27 },
                    relicReward = PowerType.Base, entryGate = GateType.None,
                    westWorld = 10, eastWorld = 12, secretWorld = -1, secretGate = GateType.None,
                    mapPosition = new Vector2(0.71f, 0.72f), layoutSeed = 112
                },
                new WorldDefinition {
                    index = 12, worldNumber = 13, name = "Clockwork Conservatory", act = 4,
                    music = BiomeMusicMood.CavernGroove, weather = WeatherType.SteamPuffs,
                    skyTop = Hex("#2B1F16"), skyMid = Hex("#5E432C"), skyHorizon = Hex("#B8894B"), hillTint = Hex("#4F3722"),
                    enemyIndices = new[] { 15, 27, 4 },
                    relicReward = PowerType.CometDash, entryGate = GateType.None,
                    westWorld = 11, eastWorld = 13, secretWorld = 16, secretGate = GateType.CrystalGate,
                    mapPosition = new Vector2(0.74f, 0.44f), layoutSeed = 113
                },
                new WorldDefinition {
                    index = 13, worldNumber = 14, name = "Amethyst Crystal Mines", act = 4,
                    music = BiomeMusicMood.CavernGroove, weather = WeatherType.CrystalSparkles,
                    skyTop = Hex("#1A0D2E"), skyMid = Hex("#3A1A61"), skyHorizon = Hex("#7B3CA6"), hillTint = Hex("#351854"),
                    enemyIndices = new[] { 16, 15, 19 },
                    relicReward = PowerType.Base, entryGate = GateType.CrystalGate,
                    westWorld = 12, eastWorld = 14, secretWorld = 18, secretGate = GateType.CrystalGate,
                    mapPosition = new Vector2(0.78f, 0.24f), layoutSeed = 114
                },
                new WorldDefinition {
                    index = 14, worldNumber = 15, name = "Golden Maple Canopy", act = 4,
                    music = BiomeMusicMood.SkySoar, weather = WeatherType.AutumnLeaves,
                    skyTop = Hex("#63331D"), skyMid = Hex("#C46B29"), skyHorizon = Hex("#FFD07A"), hillTint = Hex("#9E4D1F"),
                    enemyIndices = new[] { 21, 4, 11 },
                    relicReward = PowerType.MapleCape, entryGate = GateType.CrystalGate,
                    westWorld = 13, eastWorld = 15, secretWorld = 8, secretGate = GateType.FrozenGate,
                    mapPosition = new Vector2(0.81f, 0.56f), layoutSeed = 115
                },
                new WorldDefinition {
                    index = 15, worldNumber = 16, name = "Cloudtop Sky Orchard", act = 4,
                    music = BiomeMusicMood.SkySoar, weather = WeatherType.CloudWisps,
                    skyTop = Hex("#2F7EE6"), skyMid = Hex("#7BC8FF"), skyHorizon = Hex("#FFF4D6"), hillTint = Hex("#B8E3FF"),
                    enemyIndices = new[] { 5, 25, 22 },
                    relicReward = PowerType.Base, entryGate = GateType.SkyChasmGate,
                    westWorld = 14, eastWorld = 16, secretWorld = 17, secretGate = GateType.SkyChasmGate,
                    mapPosition = new Vector2(0.85f, 0.78f), layoutSeed = 116
                },
                new WorldDefinition {
                    index = 16, worldNumber = 17, name = "Thunder-Citron Spire", act = 5,
                    music = BiomeMusicMood.VolcanoDrive, weather = WeatherType.StormSparks,
                    skyTop = Hex("#12192E"), skyMid = Hex("#24365C"), skyHorizon = Hex("#5E708A"), hillTint = Hex("#1E2C4A"),
                    enemyIndices = new[] { 22, 15, 25 },
                    relicReward = PowerType.Base, entryGate = GateType.SkyChasmGate,
                    westWorld = 15, eastWorld = 17, secretWorld = 12, secretGate = GateType.CrystalGate,
                    mapPosition = new Vector2(0.87f, 0.42f), layoutSeed = 117
                },
                new WorldDefinition {
                    index = 17, worldNumber = 18, name = "Sugarberry Orchard Valley", act = 5,
                    music = BiomeMusicMood.GardenCheer, weather = WeatherType.SugarSprinkles,
                    skyTop = Hex("#F279A6"), skyMid = Hex("#FFB3CF"), skyHorizon = Hex("#FFF0D9"), hillTint = Hex("#E88AB2"),
                    enemyIndices = new[] { 26, 21, 2 },
                    relicReward = PowerType.Base, entryGate = GateType.SkyChasmGate,
                    westWorld = 16, eastWorld = 18, secretWorld = 15, secretGate = GateType.SkyChasmGate,
                    mapPosition = new Vector2(0.90f, 0.65f), layoutSeed = 118
                },
                new WorldDefinition {
                    index = 18, worldNumber = 19, name = "Ancient Root Temple Ruins", act = 5,
                    music = BiomeMusicMood.CavernGroove, weather = WeatherType.DustMotes,
                    skyTop = Hex("#2E4A2E"), skyMid = Hex("#638748"), skyHorizon = Hex("#D6C67A"), hillTint = Hex("#526E3C"),
                    enemyIndices = new[] { 18, 19, 23 },
                    relicReward = PowerType.Base, grantsRootKey = true, entryGate = GateType.CrystalGate,
                    westWorld = 17, eastWorld = 19, secretWorld = 13, secretGate = GateType.CrystalGate,
                    mapPosition = new Vector2(0.92f, 0.30f), layoutSeed = 119
                },
                new WorldDefinition {
                    index = 19, worldNumber = 20, name = "Starlight Citadel", act = 5,
                    music = BiomeMusicMood.CitadelBoss, weather = WeatherType.CosmicStars,
                    skyTop = Hex("#0B071C"), skyMid = Hex("#1F1247"), skyHorizon = Hex("#54217D"), hillTint = Hex("#1D133B"),
                    hasBossArena = true,
                    enemyIndices = new[] { 20, 28, 29 },
                    relicReward = PowerType.Base, entryGate = GateType.FinalCitadelGate,
                    westWorld = 18, eastWorld = -1, secretWorld = -1, secretGate = GateType.None,
                    mapPosition = new Vector2(0.96f, 0.50f), layoutSeed = 120
                }
            };
        }

        public static PowerType RequiredPowerForGate(GateType gate)
        {
            return gate switch
            {
                GateType.BriarGate => PowerType.BriarWhip,
                GateType.CrystalGate => PowerType.CometDash,
                GateType.FrozenGate => PowerType.ChiliFlame,
                GateType.FloodedGate => PowerType.DewdropAqua,
                GateType.IronRootGate => PowerType.AcornDrill,
                GateType.SkyChasmGate => PowerType.MapleCape,
                _ => PowerType.Base
            };
        }
    }
}
