using System;

namespace SuperBeetBoy
{
    // ------------------------------------------------------------------
    //  Pure, engine-free simulation types. Nothing in Assets/Scripts/Sim may
    //  reference UnityEngine: the same code runs inside Unity and inside the
    //  headless bot CLI (tools/simcli) so the bot plays the *real* game rules.
    // ------------------------------------------------------------------

    public enum PowerType
    {
        Base = 0,
        BriarWhip = 1,
        CometDash = 2,
        ChiliFlame = 3,
        DewdropAqua = 4,
        AcornDrill = 5,
        MapleCape = 6
    }

    public enum GateType
    {
        None = 0,
        BriarGate = 1,     // V  — lash with Briar Whip
        CrystalGate = 2,   // Y  — smash with Comet Dash
        FrozenGate = 3,    // F  — melt with Chili Flame
        FloodedGate = 4,   // (deep water, needs Dewdrop Aqua — not a door)
        IronRootGate = 5,  // R  — bore with Acorn Drill
        SkyChasmGate = 6,  // (wide chasm/updraft, needs Maple Cape — not a door)
        FinalCitadelGate = 7 // K — Ancient Root Key
    }

    public enum ItemIconIndex
    {
        BriarRelic = 0,
        CometRelic = 1,
        ChiliRelic = 2,
        AquaRelic = 3,
        DrillRelic = 4,
        CapeRelic = 5,
        RootKey = 6,
        StarlightMedallion = 7,
        BeetCoin = 8,
        HeartBerry = 9,
        SeedGem = 10,
        OneUpJar = 11,
        QuestionBlock = 12,
        MossyBrick = 13,
        WarpPipe = 14,
        SaveCrystal = 15
    }

    public enum WorldTileIndex
    {
        TopLeft = 0,
        TopCenter = 1,
        TopRight = 2,
        DeepFill = 3,
        FloatingIsland = 4,
        Slope45 = 5,
        Bridge = 6,
        SpringPad = 7,
        SemiSolid = 8,
        HazardSpikes = 9,
        SecretBlock = 10,
        LockedGate = 11,
        Prop0 = 12,
        Prop1 = 13,
        Prop2 = 14,
        Prop3 = 15,
        Prop4 = 16,
        Prop5 = 17
    }

    public enum EnemyBehaviorType
    {
        Walker,
        ShellWalker,
        Hopper,
        AmbushPlant,
        Thrower,
        FloaterSine,
        SpikyWalker,
        ShyGhost,
        Swooper,
        InflateMine,
        RebuildSkeleton,
        Crusher,
        Teleporter,
        BurrowMole,
        ArmoredSentinel,
        Orbiter,
        Charger
    }

    public enum BiomeMusicMood
    {
        GardenCheer,
        CavernGroove,
        AquaticWaltz,
        HauntedManor,
        VolcanoDrive,
        SkySoar,
        CitadelBoss,
        VictoryFanfare
    }

    public enum WeatherType
    {
        Petals,
        DustMotes,
        Fireflies,
        GlowingSpores,
        HoneySparkles,
        SandShimmer,
        Bubbles,
        Snowfall,
        RisingEmbers,
        HauntedMist,
        SteamPuffs,
        CrystalSparkles,
        AutumnLeaves,
        CloudWisps,
        StormSparks,
        SugarSprinkles,
        CosmicStars
    }

    /// <summary>Tile cell contents. Kept as a byte grid so cloning a world for the bot is a memcpy.</summary>
    public enum Tile : byte
    {
        Empty = 0,
        Solid,        // '#'
        OneWay,       // '='
        Bridge,       // '-'
        Spikes,       // '^' solid + hurts
        Water,        // '~'
        DeepWater,    // 'w' needs Dewdrop Aqua to dive
        Lava,         // 'L'
        QBlock,       // '?' coin
        QBlockHeart,  // 'H'
        QBlockBonus,  // 'U' (10-coin bonus, uses secret block art)
        UsedBlock,
        Brick,        // 'B'
        CrackedRock,  // 'r' Acorn Drill
        IceBlock,     // 'i' Chili Flame
        Crystal,      // 'c' Comet Dash
        Crumble,      // 'x'
        Thorns,       // 't' Briar Whip cuts it
        GateDoor,     // V/R/F/Y/K door cells (state lives on the gate entity)
        Updraft,      // '|' (non-solid wind)
    }

    public static class TileInfo
    {
        public static bool IsSolid(Tile t)
        {
            switch (t)
            {
                case Tile.Solid:
                case Tile.Spikes:
                case Tile.QBlock:
                case Tile.QBlockHeart:
                case Tile.QBlockBonus:
                case Tile.UsedBlock:
                case Tile.Brick:
                case Tile.CrackedRock:
                case Tile.IceBlock:
                case Tile.Crystal:
                case Tile.Crumble:
                case Tile.Thorns:
                case Tile.GateDoor:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsOneWay(Tile t) => t == Tile.OneWay || t == Tile.Bridge;
        public static bool IsWater(Tile t) => t == Tile.Water || t == Tile.DeepWater;
        public static bool IsQuestion(Tile t) => t == Tile.QBlock || t == Tile.QBlockHeart || t == Tile.QBlockBonus;
        public static bool Hurts(Tile t) => t == Tile.Spikes || t == Tile.Thorns;

        /// <summary>Which power (if any) can destroy a tile. Base = not destructible by a power.</summary>
        public static PowerType BreakPower(Tile t)
        {
            switch (t)
            {
                case Tile.CrackedRock: return PowerType.AcornDrill;
                case Tile.IceBlock: return PowerType.ChiliFlame;
                case Tile.Crystal: return PowerType.CometDash;
                case Tile.Thorns: return PowerType.BriarWhip;
                default: return PowerType.Base;
            }
        }
    }

    [Serializable]
    public struct V2
    {
        public float x;
        public float y;

        public V2(float x, float y) { this.x = x; this.y = y; }

        public static readonly V2 Zero = new V2(0f, 0f);
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
        public static V2 operator *(V2 a, float s) => new V2(a.x * s, a.y * s);
        public float LengthSq => x * x + y * y;
        public float Length => (float)Math.Sqrt(x * x + y * y);
        public V2 Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-5f ? new V2(x / l, y / l) : Zero;
            }
        }
        public override string ToString() => $"({x:F2},{y:F2})";
    }

    /// <summary>Axis-aligned box stored as min/max.</summary>
    public struct Aabb
    {
        public float minX, minY, maxX, maxY;

        public Aabb(float minX, float minY, float maxX, float maxY)
        {
            this.minX = minX; this.minY = minY; this.maxX = maxX; this.maxY = maxY;
        }

        /// <summary>Box whose bottom-center sits at (cx, bottom).</summary>
        public static Aabb FromFeet(float cx, float bottom, float w, float h) =>
            new Aabb(cx - w * 0.5f, bottom, cx + w * 0.5f, bottom + h);

        public static Aabb FromCenter(float cx, float cy, float w, float h) =>
            new Aabb(cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f);

        public bool Overlaps(in Aabb o) => minX < o.maxX && maxX > o.minX && minY < o.maxY && maxY > o.minY;
        public float CenterX => (minX + maxX) * 0.5f;
        public float CenterY => (minY + maxY) * 0.5f;
    }

    /// <summary>Deterministic xorshift RNG (cloneable value type).</summary>
    public struct SimRng
    {
        public uint state;
        public SimRng(uint seed) { state = seed == 0 ? 0x9E3779B9u : seed; }

        public uint NextU()
        {
            uint x = state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x;
            return x;
        }

        public float Next01() => (NextU() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Next01();
        public int RangeInt(int a, int bExclusive) => a + (int)(NextU() % (uint)Math.Max(1, bExclusive - a));
    }

    /// <summary>One fixed-step worth of controller state. Edges (pressed) are derived by the sim.</summary>
    public struct SimInput
    {
        public sbyte moveX;      // -1, 0, 1
        public sbyte moveY;      // -1 (down), 0, 1 (up)
        public bool jump;        // held
        public bool action;      // held
        public bool run;         // held
        public sbyte powerSlot;  // -1 none, 0..6 equip directly (edge event)
        public sbyte powerCycle; // -1/0/+1 (edge event)

        public static SimInput None => new SimInput { powerSlot = -1 };

        public static SimInput Make(int x, bool jump, bool run = true, bool action = false, int y = 0)
        {
            return new SimInput
            {
                moveX = (sbyte)x,
                moveY = (sbyte)y,
                jump = jump,
                action = action,
                run = run,
                powerSlot = -1,
                powerCycle = 0
            };
        }
    }

    public enum SimEventType
    {
        Jump,
        Land,
        Stomp,
        Coin,
        Gem,
        Heart,
        Hurt,
        HazardRespawn,
        Death,
        BlockBump,
        BlockBreak,
        TileDestroyed,
        PowerUse,
        EnemyDefeated,
        EnemyHit,
        RelicGet,
        MedallionGet,
        KeyGet,
        Checkpoint,
        GateOpen,
        GateLockedHint,
        Spring,
        BossIntro,
        BossHit,
        BossPhase,
        BossDefeated,
        SignRead,
        WorldExit,
        Splash,
        PowerSwitch,
        HookLatch,
        ShellKick,
        EnemyShot,
        Crumble,
        ArenaLock,
        BonusBlock,
        WorldEnter,
        Respawn,
        Victory,
        MaxHeartUp
    }

    public struct SimEvent
    {
        public SimEventType type;
        public float x;
        public float y;
        public int a;   // payload (enemy index, power, coins, sign index, exit dir, ...)
        public int b;

        public SimEvent(SimEventType type, float x, float y, int a = 0, int b = 0)
        {
            this.type = type; this.x = x; this.y = y; this.a = a; this.b = b;
        }
    }

    public static class Phys
    {
        public const float Dt = 1f / 60f;

        // Run & walk (tiles per second)
        public const float WalkMax = 5.6f;
        public const float RunMax = 9.0f;
        public const float GroundAccel = 34f;
        public const float GroundDecel = 40f;
        public const float SkidDecel = 66f;
        public const float AirAccel = 26f;
        public const float AirDecel = 9f;
        public const float IceAccelMul = 0.32f;
        public const float IceDecelMul = 0.10f;

        // Jump: ~3.6 tiles walking, ~4.4 tiles at full run, tap jump ~1.4 tiles
        public const float JumpVel = 15.4f;
        public const float JumpRunBonus = 0.19f;
        public const float GravUpHeld = 33f;
        public const float GravUpReleased = 96f;
        public const float GravDown = 56f;
        public const float MaxFall = 18f;
        public const int CoyoteFrames = 6;
        public const int JumpBufferFrames = 7;

        // Stomps & springs
        public const float StompBounce = 11.5f;
        public const float StompBounceHeld = 15.5f;
        public const float SpringVel = 21.5f;
        public const float SpringVelHeld = 25.5f;

        // Water
        public const float SwimGravity = 9f;
        public const float SwimMaxFall = 3.2f;
        public const float SwimStroke = 5.8f;
        public const float SwimMaxX = 4.2f;
        public const float AquaSwimMaxX = 6.4f;
        public const float AquaStroke = 7.2f;

        // Powers
        public const float GlideFall = 2.3f;
        public const float UpdraftAccel = 70f;
        public const float UpdraftMaxRise = 9f;
        public const float DashSpeed = 17f;
        public const int DashFrames = 13;
        public const float DrillSpeed = 10f;
        public const int DrillFrames = 18;
        public const float WhipReach = 2.7f;
        public const float HookRange = 5.5f;

        // Player body
        public const float PlayerW = 0.72f;
        public const float PlayerH = 1.30f;
        public const int InvulnFrames = 75;
        public const int HurtStunFrames = 18;
    }
}
