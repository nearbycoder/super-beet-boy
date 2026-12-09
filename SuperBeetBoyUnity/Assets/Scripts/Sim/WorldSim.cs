using System;
using System.Collections.Generic;

namespace SuperBeetBoy
{
    public enum PickupKind : byte { Coin, Gem, Heart, Medallion, Relic, Key }

    public enum ProjKind : byte
    {
        Fireball,
        Bubble,
        Acorn,
        Snowball,
        Spine,
        Coral,
        Orb,
        Star,
        Shockwave,
        Feather,
        Shell // (unused placeholder for view mapping)
    }

    public struct PlayerState
    {
        public float x, y;          // feet center
        public float vx, vy;
        public int facing;
        public bool grounded;
        public bool wasGrounded;
        public bool onOneWay;
        public int moverIndex;      // -1 = not riding a moving platform
        public int coyote;
        public int jumpBuffer;
        public bool jumping;
        public bool prevJump;
        public bool prevAction;
        public int hearts;
        public int maxHearts;
        public int coins;
        public int invuln;
        public int hurtStun;
        public PowerType equipped;
        public int unlockedMask;
        public bool hasKey;
        public bool inWater;
        public bool inDeep;
        public bool onIce;
        public bool inUpdraft;
        public bool gliding;
        public int dashFrames;
        public bool dashUsed;
        public int dashCooldown;
        public int drillFrames;
        public int drillDirX;
        public int drillDirY;
        public int whipFrames;
        public int spinFrames;
        public bool spinUsedAir;
        public bool drillUsedAir;   // one sideways drill per airtime (no chained mid-air hovering)
        public int actionCooldown;
        public int actionAnim;
        public int hookIndex;       // -1 none
        public int dropThrough;
        public float safeX, safeY;
        public int stompCombo;
        public int landTimer;       // frames since landing (view squash)
        public int airFrames;
        public bool crouch;

        public bool HasPower(PowerType pw) => (unlockedMask & (1 << (int)pw)) != 0;
        public Aabb Box => Aabb.FromFeet(x, y, Phys.PlayerW, Phys.PlayerH);
        public bool Invulnerable => invuln > 0 || dashFrames > 0 || drillFrames > 0;
    }

    public struct EnemyState
    {
        public int def;
        public bool alive;
        public bool active;
        public float x, y;          // feet center
        public float vx, vy;
        public int dir;
        public int hp;
        public int state;
        public int timer;
        public int timer2;
        public float homeX, homeY;
        public float phase;
        public int hurt;            // flash/invuln frames
        public int deadTimer;       // >0 while death animation plays
        public bool grounded;
        public float scaleH;        // 1 = normal; plant lunge / puffer inflation
        public bool intangible;
        public bool hidden;
        public int spawnSlot;
    }

    public struct ProjState
    {
        public ProjKind kind;
        public bool alive;
        public bool fromPlayer;
        public float x, y, vx, vy;
        public int life;
        public int bounces;
        public float gravity;
        public float radius;
    }

    public struct PickupState
    {
        public PickupKind kind;
        public bool alive;
        public float x, y;
        public float vy;
        public bool popping;        // spawned from a block, rising
        public int spawnSlot;
    }

    public struct MoverState
    {
        public float x, y;          // center top surface
        public float w;
        public float minP, maxP;
        public float speed;
        public bool vertical;
        public int dir;
        public float dx, dy;
    }

    public struct GateState
    {
        public int x, y, h;
        public GateType type;
        public bool open;
        public int hintCooldown;
        public int openAnim;
    }

    public struct CrumbleState
    {
        public int idx;
        public int timer;   // counts up while stood on
        public int respawn; // >0 while gone
        public bool gone;
    }

    public struct SpringState
    {
        public float x, y;
        public int squash;
    }

    /// <summary>
    /// One world (level) of Super Beet Boy, fully deterministic and cheaply cloneable so the
    /// playtest bot can search over futures with the exact production rules.
    /// </summary>
    public sealed partial class WorldSim
    {
        public const int MaxProjectiles = 48;
        public const float EnemyGravity = 48f;
        public const float EnemyMaxFall = 15f;

        public readonly LevelData level;
        public readonly WorldInfo info;
        public readonly int width;
        public readonly int height;
        public readonly bool canExitWest;
        public readonly bool canExitEast;
        public readonly V2[] hooks;
        public readonly V2[] checkpoints;
        public readonly V2[] signs;

        public Tile[] tiles;
        private bool _tilesShared;
        private bool _pickupsShared;
        public PlayerState p;
        public EnemyState[] enemies;
        public int enemyCount;
        public ProjState[] projs;
        public PickupState[] pickups;
        public int pickupCount;
        public MoverState[] movers;
        public int moverCount;
        public GateState[] gates;
        public int gateCount;
        public SpringState[] springs;
        public int springCount;
        public CrumbleState[] crumbles;
        public int crumbleCount;
        public BossState boss;
        public bool hasBoss;
        public bool arenaLocked;
        public bool bossCleared;

        public int frame;
        public SimRng rng;
        public int exitDir;
        public bool playerDead;
        public int lastCheckpoint = -1;
        public ulong signsInside;
        public bool medallionTaken;
        public bool relicTaken;
        public bool keyTaken;
        public bool victory;

        // Telemetry for the bot / fun report
        public int statDamage, statHazard, statKills, statStomps, statCoins, statJumps, statPowerUses, statBossHits, statBlocks;

        public List<SimEvent> events = new List<SimEvent>(32);
        public bool recordEvents = true;

        public WorldSim(LevelData level, WorldInfo info, GameProgress progress, bool fromEast, uint seed = 12345)
        {
            this.level = level;
            this.info = info;
            width = level.width;
            height = level.height;
            canExitWest = info.index > 0;
            canExitEast = info.index < WorldCatalog.WorldCount - 1;
            tiles = (Tile[])level.tiles.Clone();
            rng = new SimRng(seed + (uint)info.index * 7919u);

            List<V2> hk = new List<V2>(), cp = new List<V2>(), sg = new List<V2>();
            enemies = new EnemyState[Math.Max(1, level.Count(SpawnKind.Enemy) + 8)];
            pickups = new PickupState[level.spawns.Count + 24];
            movers = new MoverState[Math.Max(1, level.Count(SpawnKind.MoverH) + level.Count(SpawnKind.MoverV))];
            gates = new GateState[Math.Max(1, level.Count(SpawnKind.Gate))];
            springs = new SpringState[Math.Max(1, level.Count(SpawnKind.Spring))];
            projs = new ProjState[MaxProjectiles];
            int crumbleTiles = 0;
            for (int i = 0; i < tiles.Length; i++) if (tiles[i] == Tile.Crumble) crumbleTiles++;
            crumbles = new CrumbleState[Math.Max(1, crumbleTiles)];

            for (int i = 0; i < level.spawns.Count; i++)
            {
                LevelSpawn s = level.spawns[i];
                switch (s.kind)
                {
                    case SpawnKind.Coin: AddPickup(PickupKind.Coin, s.x + 0.5f, s.y + 0.5f, i); break;
                    case SpawnKind.Gem: AddPickup(PickupKind.Gem, s.x + 0.5f, s.y + 0.5f, i); break;
                    case SpawnKind.Heart: AddPickup(PickupKind.Heart, s.x + 0.5f, s.y + 0.5f, i); break;
                    case SpawnKind.Medallion:
                        if (!progress.HasMedallion(info.index)) AddPickup(PickupKind.Medallion, s.x + 0.5f, s.y + 0.5f, i);
                        break;
                    case SpawnKind.Relic:
                        if (info.relic != PowerType.Base && !progress.HasPower(info.relic))
                            AddPickup(PickupKind.Relic, s.x + 0.5f, s.y + 0.6f, i);
                        break;
                    case SpawnKind.Key:
                        if (!progress.hasRootKey) AddPickup(PickupKind.Key, s.x + 0.5f, s.y + 0.6f, i);
                        break;
                    case SpawnKind.Hook: hk.Add(new V2(s.x + 0.5f, s.y + 0.5f)); break;
                    case SpawnKind.Checkpoint: cp.Add(new V2(s.x + 0.5f, s.y)); break;
                    case SpawnKind.Sign: sg.Add(new V2(s.x + 0.5f, s.y)); break;
                    case SpawnKind.Spring:
                        springs[springCount++] = new SpringState { x = s.x + 0.5f, y = s.y };
                        break;
                    case SpawnKind.MoverH:
                    case SpawnKind.MoverV:
                        AddMover(s.x, s.y, s.kind == SpawnKind.MoverV);
                        break;
                    case SpawnKind.Gate:
                    {
                        GateState g = new GateState { x = s.x, y = s.y, h = Math.Max(1, s.b), type = (GateType)s.a };
                        string gid = GateId(gateCount);
                        if (progress.GateOpened(gid)) g.open = true;
                        gates[gateCount++] = g;
                        if (g.open) SetGateTiles(g, Tile.Empty);
                        break;
                    }
                    case SpawnKind.Enemy:
                        SpawnEnemy(s.a, s.x + 0.5f, s.y, i);
                        break;
                    case SpawnKind.Boss:
                        if (info.bossId > 0 && !progress.BossDefeated(info.bossId))
                        {
                            hasBoss = true;
                            InitBoss(info.bossId, s.x + 0.5f, s.y);
                        }
                        break;
                }
            }
            hooks = hk.ToArray();
            checkpoints = cp.ToArray();
            signs = sg.ToArray();

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == Tile.Crumble) crumbles[crumbleCount++] = new CrumbleState { idx = i };
            }

            // Player spawn
            LevelSpawn entry;
            bool haveEntry = fromEast ? level.TryFind(SpawnKind.EntryEast, out entry) || level.TryFind(SpawnKind.EntryWest, out entry)
                                      : level.TryFind(SpawnKind.EntryWest, out entry);
            float sx = haveEntry ? entry.x + 0.5f : 2.5f;
            float sy = haveEntry ? entry.y : 2f;
            p = new PlayerState
            {
                x = sx,
                y = sy,
                facing = fromEast ? -1 : 1,
                hearts = Math.Max(1, progress.hearts),
                maxHearts = progress.maxHearts,
                coins = progress.coins,
                equipped = (PowerType)progress.equippedPower,
                unlockedMask = progress.unlockedPowersMask,
                hasKey = progress.hasRootKey,
                hookIndex = -1,
                moverIndex = -1,
                safeX = sx,
                safeY = sy,
                grounded = true
            };
            if (!p.HasPower(p.equipped)) p.equipped = PowerType.Base;
        }

        private WorldSim(WorldSim o)
        {
            level = o.level; info = o.info; width = o.width; height = o.height;
            canExitWest = o.canExitWest; canExitEast = o.canExitEast;
            hooks = o.hooks; checkpoints = o.checkpoints; signs = o.signs;
            tiles = o.tiles;
            _tilesShared = true;
            o._tilesShared = true;
            p = o.p;
            enemies = (EnemyState[])o.enemies.Clone(); enemyCount = o.enemyCount;
            projs = (ProjState[])o.projs.Clone();
            pickups = o.pickups; pickupCount = o.pickupCount;
            _pickupsShared = true;
            o._pickupsShared = true;
            movers = (MoverState[])o.movers.Clone(); moverCount = o.moverCount;
            gates = (GateState[])o.gates.Clone(); gateCount = o.gateCount;
            springs = (SpringState[])o.springs.Clone(); springCount = o.springCount;
            crumbles = (CrumbleState[])o.crumbles.Clone(); crumbleCount = o.crumbleCount;
            boss = o.boss; hasBoss = o.hasBoss; arenaLocked = o.arenaLocked; bossCleared = o.bossCleared;
            frame = o.frame; rng = o.rng; tileVersion = o.tileVersion; exitDir = o.exitDir; playerDead = o.playerDead;
            lastCheckpoint = o.lastCheckpoint; signsInside = o.signsInside;
            medallionTaken = o.medallionTaken; relicTaken = o.relicTaken; keyTaken = o.keyTaken; victory = o.victory;
            statDamage = o.statDamage; statHazard = o.statHazard; statKills = o.statKills; statStomps = o.statStomps;
            statCoins = o.statCoins; statJumps = o.statJumps; statPowerUses = o.statPowerUses; statBossHits = o.statBossHits;
            statBlocks = o.statBlocks;
            events = null;
            recordEvents = false;
        }

        /// <summary>Cheap deep copy used by the planner (events are not recorded on clones).</summary>
        public WorldSim Clone() => new WorldSim(this);

        public string GateId(int gateIndex) => $"{level.id}:g{gateIndex}";

        // ------------------------------------------------------------------ helpers

        public void Emit(SimEventType t, float x, float y, int a = 0, int b = 0)
        {
            if (recordEvents && events != null) events.Add(new SimEvent(t, x, y, a, b));
        }

        public static int FloorI(float v) => (int)Math.Floor(v);

        public Tile Get(int tx, int ty)
        {
            if (tx < 0 || tx >= width || ty < 0 || ty >= height) return Tile.Empty;
            return tiles[ty * width + tx];
        }

        public void Set(int tx, int ty, Tile t)
        {
            if (tx < 0 || tx >= width || ty < 0 || ty >= height) return;
            SetIdx(ty * width + tx, t);
        }

        private void SetIdx(int idx, Tile t)
        {
            if (tiles[idx] == t) return;
            if (_tilesShared) { tiles = (Tile[])tiles.Clone(); _tilesShared = false; }
            tiles[idx] = t;
            tileVersion++;
        }

        /// <summary>Incremented whenever any tile changes (view + nav-field cache invalidation).</summary>
        public int tileVersion;

        private void OwnPickups()
        {
            if (_pickupsShared) { pickups = (PickupState[])pickups.Clone(); _pickupsShared = false; }
        }

        /// <summary>Solid test used for horizontal movement; level side edges are walls unless they lead to a neighbour world.</summary>
        private bool SolidForBody(int tx, int ty, bool isPlayer)
        {
            if (tx < 0) return !(isPlayer && canExitWest);
            if (tx >= width) return !(isPlayer && canExitEast);
            if (ty < 0) return false;
            // Columns that are solid in the top row extend upward forever: gates and tower walls can't be hopped over the map edge.
            if (ty >= height) ty = height - 1;
            return TileInfo.IsSolid(tiles[ty * width + tx]);
        }

        /// <summary>Ceiling test: like <see cref="Get"/>+IsSolid but the top row extends above the map.</summary>
        private bool SolidCeiling(int tx, int ty)
        {
            if (ty >= height) ty = height - 1;
            return TileInfo.IsSolid(Get(tx, ty));
        }

        public bool IsSolidTile(int tx, int ty)
        {
            if (tx < 0 || tx >= width) return true;
            if (ty < 0) return false;
            // Columns that are solid in the top row extend upward forever: gates and tower walls can't be hopped over the map edge.
            if (ty >= height) ty = height - 1;
            return TileInfo.IsSolid(tiles[ty * width + tx]);
        }

        public bool IsStandable(int tx, int ty)
        {
            Tile t = Get(tx, ty);
            return TileInfo.IsSolid(t) || TileInfo.IsOneWay(t);
        }

        private void AddPickup(PickupKind k, float x, float y, int slot, bool popping = false)
        {
            if (pickupCount >= pickups.Length) return;
            OwnPickups();
            pickups[pickupCount++] = new PickupState { kind = k, alive = true, x = x, y = y, popping = popping, vy = popping ? 6f : 0f, spawnSlot = slot };
        }

        private void AddMover(int tx, int ty, bool vertical)
        {
            // Movers travel until they would enter solid tiles, max 6 tiles each way.
            float cx = tx + 0.5f;
            float cy = ty + 1f;
            float minP, maxP;
            if (vertical)
            {
                int up = 0, down = 0;
                while (up < 7 && !IsSolidTile(tx, ty + up + 1) && ty + up + 1 < height) up++;
                while (down < 7 && !IsSolidTile(tx, ty - down - 1) && ty - down - 1 >= 0) down++;
                minP = cy - down;
                maxP = cy + Math.Max(0, up - 1);
            }
            else
            {
                int l = 0, r = 0;
                while (l < 6 && !IsSolidTile(tx - l - 2, ty)) l++;
                while (r < 6 && !IsSolidTile(tx + r + 2, ty)) r++;
                minP = cx - l;
                maxP = cx + r;
            }
            movers[moverCount++] = new MoverState
            {
                x = cx, y = cy, w = 3f, minP = minP, maxP = maxP, speed = 2.6f, vertical = vertical, dir = 1
            };
        }

        private void SetGateTiles(in GateState g, Tile t)
        {
            for (int i = 0; i < g.h; i++) Set(g.x, g.y + i, t);
        }

        // ------------------------------------------------------------------ step

        public void Step(SimInput input)
        {
            if (events != null) events.Clear();
            if (playerDead || exitDir != 0 || victory) return;
            frame++;

            StepMovers();
            StepPlayer(input);
            if (playerDead || exitDir != 0) return;
            StepEnemies();
            if (hasBoss) StepBoss();
            StepProjectiles();
            StepPickups();
            StepCrumbles();
            StepGates();
            StepTriggers();
        }

        // ------------------------------------------------------------------ body movement

        public struct MoveResult
        {
            public bool hitWall;
            public bool grounded;
            public bool onOneWay;
            public bool hitCeiling;
            public int ceilX, ceilY;
            public int groundX, groundY;
        }

        /// <summary>Axis-separated AABB vs tile-grid movement. Speeds stay below 1 tile/frame so no tunneling.</summary>
        public MoveResult MoveBody(ref float x, ref float y, ref float vx, ref float vy, float w, float h, bool dropThrough, bool isPlayer)
        {
            const float eps = 0.0005f;
            MoveResult r = default;
            float dt = Phys.Dt;
            float hw = w * 0.5f;

            // ---- X
            if (vx != 0f)
            {
                float nx = x + vx * dt;
                int y0 = FloorI(y + eps), y1 = FloorI(y + h - eps);
                if (vx > 0f)
                {
                    int col = FloorI(nx + hw - eps);
                    if (col != FloorI(x + hw - eps))
                    {
                        for (int ty = y0; ty <= y1; ty++)
                        {
                            if (SolidForBody(col, ty, isPlayer)) { nx = col - hw; vx = 0f; r.hitWall = true; break; }
                        }
                    }
                }
                else
                {
                    int col = FloorI(nx - hw);
                    if (col != FloorI(x - hw))
                    {
                        for (int ty = y0; ty <= y1; ty++)
                        {
                            if (SolidForBody(col, ty, isPlayer)) { nx = col + 1 + hw; vx = 0f; r.hitWall = true; break; }
                        }
                    }
                }
                x = nx;
            }

            // ---- Y
            float ny = y + vy * dt;
            int x0 = FloorI(x - hw + eps), x1 = FloorI(x + hw - eps);
            if (vy <= 0f)
            {
                int row = FloorI(ny);
                // Only resolve against a row whose top surface is at/below the old feet.
                if (row + 1 <= y + 0.02f)
                {
                    bool landed = false;
                    bool anySolid = false;
                    int cx = FloorI(x);
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        Tile t = Get(tx, row);
                        bool solid = TileInfo.IsSolid(t);
                        bool oneWay = !solid && TileInfo.IsOneWay(t) && !dropThrough;
                        if (!solid && !oneWay) continue;
                        if (!landed || tx == cx) { r.groundX = tx; r.groundY = row; }
                        landed = true;
                        anySolid |= solid;
                    }
                    if (landed)
                    {
                        ny = row + 1;
                        vy = 0f;
                        r.grounded = true;
                        r.onOneWay = !anySolid;
                    }
                }
            }
            else
            {
                int row = FloorI(ny + h);
                int headRow = FloorI(y + h - eps);
                // Already embedded in a solid row above the feet (a lift or a stand-up pushed the head in): never rise
                // further, or the body would slide straight up through a 1-tile-thick ceiling.
                if (headRow > FloorI(y + eps) && headRow < height && (TileInfo.IsSolid(Get(x0, headRow)) || TileInfo.IsSolid(Get(x1, headRow))))
                {
                    ny = y;
                    vy = 0f;
                    r.hitCeiling = false;
                }
                else if (row != headRow)
                {
                    bool blockedL = SolidCeiling(x0, row);
                    bool blockedR = x1 != x0 && SolidCeiling(x1, row);
                    if (blockedL || blockedR)
                    {
                        // Corner correction: nudge around a ledge corner if the overlap is tiny.
                        bool corrected = false;
                        if (isPlayer && blockedL && !blockedR)
                        {
                            float overlap = (x0 + 1) - (x - hw);
                            if (overlap < 0.32f && !SolidForBody(x0 + 1, row, true) && !SolidForBody(FloorI(x + hw + overlap), FloorI(y + eps), true))
                            { x += overlap + eps; corrected = true; }
                        }
                        else if (isPlayer && blockedR && !blockedL)
                        {
                            float overlap = (x + hw) - x1;
                            if (overlap < 0.32f && !SolidForBody(x1 - 1, row, true) && !SolidForBody(FloorI(x - hw - overlap), FloorI(y + eps), true))
                            { x -= overlap + eps; corrected = true; }
                        }
                        if (!corrected)
                        {
                            ny = row - h;
                            vy = 0f;
                            r.hitCeiling = true;
                            int cx = FloorI(x);
                            r.ceilX = SolidCeiling(cx, row) ? cx : (blockedL ? x0 : x1);
                            r.ceilY = row;
                        }
                    }
                }
            }
            y = ny;
            return r;
        }

        // ------------------------------------------------------------------ movers, crumbles, gates

        private void StepMovers()
        {
            for (int i = 0; i < moverCount; i++)
            {
                ref MoverState m = ref movers[i];
                float before = m.vertical ? m.y : m.x;
                float pos = before + m.dir * m.speed * Phys.Dt;
                if (pos >= m.maxP) { pos = m.maxP; m.dir = -1; }
                else if (pos <= m.minP) { pos = m.minP; m.dir = 1; }
                if (m.vertical) { m.dx = 0f; m.dy = pos - m.y; m.y = pos; }
                else { m.dy = 0f; m.dx = pos - m.x; m.x = pos; }
            }
        }

        private void StepCrumbles()
        {
            for (int i = 0; i < crumbleCount; i++)
            {
                ref CrumbleState c = ref crumbles[i];
                if (c.gone)
                {
                    if (--c.respawn <= 0)
                    {
                        // don't respawn inside the player
                        int tx = c.idx % width, ty = c.idx / width;
                        Aabb tb = new Aabb(tx, ty, tx + 1, ty + 1);
                        if (!tb.Overlaps(p.Box)) { c.gone = false; c.timer = 0; SetIdx(c.idx, Tile.Crumble); }
                        else c.respawn = 10;
                    }
                }
                else if (c.timer > 0)
                {
                    c.timer++;
                    if (c.timer > 26)
                    {
                        c.gone = true;
                        c.respawn = 240;
                        SetIdx(c.idx, Tile.Empty);
                        Emit(SimEventType.Crumble, c.idx % width + 0.5f, c.idx / width + 0.5f);
                    }
                }
            }
        }

        private void TouchCrumble(int tx, int ty)
        {
            int idx = ty * width + tx;
            for (int i = 0; i < crumbleCount; i++)
            {
                if (crumbles[i].idx == idx && !crumbles[i].gone && crumbles[i].timer == 0) { crumbles[i].timer = 1; return; }
            }
        }

        public int CrumbleTimerAt(int tx, int ty)
        {
            int idx = ty * width + tx;
            for (int i = 0; i < crumbleCount; i++) if (crumbles[i].idx == idx) return crumbles[i].timer;
            return 0;
        }

        private void StepGates()
        {
            for (int i = 0; i < gateCount; i++)
            {
                ref GateState g = ref gates[i];
                if (g.hintCooldown > 0) g.hintCooldown--;
                if (g.open && g.openAnim < 60) g.openAnim++;
            }
        }

        public bool TryOpenGate(int i, PowerType via)
        {
            ref GateState g = ref gates[i];
            if (g.open) return false;
            bool ok = g.type == GateType.FinalCitadelGate ? p.hasKey : WorldCatalog.RequiredPowerForGate(g.type) == via;
            if (!ok) return false;
            g.open = true;
            SetGateTiles(g, Tile.Empty);
            Emit(SimEventType.GateOpen, g.x + 0.5f, g.y + g.h * 0.5f, i, (int)g.type);
            return true;
        }

        public Aabb GateBox(int i)
        {
            GateState g = gates[i];
            return new Aabb(g.x, g.y, g.x + 1, g.y + g.h);
        }

        /// <summary>Applies a power's hitbox to gates and destructible tiles.</summary>
        private void ApplyPowerToWorld(Aabb box, PowerType power)
        {
            for (int i = 0; i < gateCount; i++)
            {
                if (gates[i].open) continue;
                if (GateBox(i).Overlaps(box)) TryOpenGate(i, power);
            }
            int x0 = FloorI(box.minX), x1 = FloorI(box.maxX - 0.0001f);
            int y0 = FloorI(box.minY), y1 = FloorI(box.maxY - 0.0001f);
            for (int ty = y0; ty <= y1; ty++)
            {
                for (int tx = x0; tx <= x1; tx++)
                {
                    Tile t = Get(tx, ty);
                    if (t == Tile.Empty) continue;
                    PowerType need = TileInfo.BreakPower(t);
                    bool brick = t == Tile.Brick && power != PowerType.Base && power != PowerType.DewdropAqua;
                    if ((need != PowerType.Base && need == power) || brick)
                    {
                        Set(tx, ty, Tile.Empty);
                        statBlocks++;
                        Emit(SimEventType.TileDestroyed, tx + 0.5f, ty + 0.5f, (int)t);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ triggers (springs, pickups, checkpoints, signs)

        private void StepPickups()
        {
            for (int i = 0; i < pickupCount; i++)
            {
                if (!pickups[i].alive || !pickups[i].popping) continue;
                OwnPickups();
                ref PickupState k = ref pickups[i];
                k.y += k.vy * Phys.Dt;
                k.vy -= 20f * Phys.Dt;
                if (k.vy < 0f) { k.vy = 0f; k.popping = false; }
            }
        }

        private void StepTriggers()
        {
            Aabb pb = p.Box;

            // Pickups
            for (int i = 0; i < pickupCount; i++)
            {
                PickupState k = pickups[i];
                if (!k.alive) continue;
                float r = k.kind == PickupKind.Coin ? 0.42f : 0.55f;
                Aabb kb = Aabb.FromCenter(k.x, k.y, r * 2f, r * 2f);
                if (!kb.Overlaps(pb)) continue;
                OwnPickups();
                pickups[i].alive = false;
                Collect(k.kind, k.x, k.y);
            }

            // Springs
            for (int i = 0; i < springCount; i++)
            {
                ref SpringState s = ref springs[i];
                if (s.squash > 0) s.squash--;
                Aabb sb = new Aabb(s.x - 0.45f, s.y, s.x + 0.45f, s.y + 0.6f);
                if (p.vy <= 0f && sb.Overlaps(pb) && p.y >= s.y + 0.2f)
                {
                    p.vy = p.prevJump ? Phys.SpringVelHeld : Phys.SpringVel;
                    p.jumping = true;
                    p.grounded = false;
                    p.dashUsed = false;
                    p.spinUsedAir = false;
                    p.y = s.y + 0.62f;
                    s.squash = 10;
                    Emit(SimEventType.Spring, s.x, s.y + 0.5f);
                }
            }

            // Checkpoints
            for (int i = 0; i < checkpoints.Length; i++)
            {
                V2 c = checkpoints[i];
                // A tall column: running or jumping past the save crystal always counts.
                Aabb cb = new Aabb(c.x - 0.75f, c.y - 0.5f, c.x + 0.75f, c.y + 6f);
                if (cb.Overlaps(pb) && lastCheckpoint != i)
                {
                    lastCheckpoint = i;
                    p.hearts = p.maxHearts;
                    Emit(SimEventType.Checkpoint, c.x, c.y, i);
                }
            }

            // Signs (edge-triggered)
            for (int i = 0; i < signs.Length && i < 64; i++)
            {
                V2 s = signs[i];
                Aabb sb = new Aabb(s.x - 0.7f, s.y, s.x + 0.7f, s.y + 1.6f);
                ulong bit = 1UL << i;
                bool inside = sb.Overlaps(pb);
                if (inside && (signsInside & bit) == 0) Emit(SimEventType.SignRead, s.x, s.y, i);
                if (inside) signsInside |= bit; else signsInside &= ~bit;
            }

            // Key gates open on touch
            if (p.hasKey)
            {
                Aabb touch = new Aabb(pb.minX - 0.2f, pb.minY, pb.maxX + 0.2f, pb.maxY);
                for (int i = 0; i < gateCount; i++)
                {
                    if (!gates[i].open && gates[i].type == GateType.FinalCitadelGate && GateBox(i).Overlaps(touch))
                        TryOpenGate(i, PowerType.Base);
                }
            }

            // Locked gate hints (bumping into a gate you can't open yet)
            {
                Aabb touch = new Aabb(pb.minX - 0.15f, pb.minY, pb.maxX + 0.15f, pb.maxY);
                for (int i = 0; i < gateCount; i++)
                {
                    ref GateState g = ref gates[i];
                    if (g.open || g.hintCooldown > 0) continue;
                    if (GateBox(i).Overlaps(touch))
                    {
                        g.hintCooldown = 240;
                        Emit(SimEventType.GateLockedHint, g.x + 0.5f, g.y + g.h, i, (int)g.type);
                    }
                }
            }
        }

        private void Collect(PickupKind kind, float x, float y)
        {
            switch (kind)
            {
                case PickupKind.Coin:
                    AddCoins(1);
                    Emit(SimEventType.Coin, x, y, 1);
                    break;
                case PickupKind.Gem:
                    AddCoins(5);
                    Emit(SimEventType.Gem, x, y, 5);
                    break;
                case PickupKind.Heart:
                    if (p.hearts < p.maxHearts) p.hearts++;
                    Emit(SimEventType.Heart, x, y);
                    break;
                case PickupKind.Medallion:
                    medallionTaken = true;
                    Emit(SimEventType.MedallionGet, x, y, info.index);
                    break;
                case PickupKind.Relic:
                    relicTaken = true;
                    p.unlockedMask |= 1 << (int)info.relic;
                    p.equipped = info.relic;
                    p.hearts = p.maxHearts;
                    Emit(SimEventType.RelicGet, x, y, (int)info.relic);
                    break;
                case PickupKind.Key:
                    keyTaken = true;
                    p.hasKey = true;
                    Emit(SimEventType.KeyGet, x, y);
                    break;
            }
        }

        private void AddCoins(int n)
        {
            p.coins += n;
            statCoins += n;
            if (p.coins >= 100)
            {
                p.coins -= 100;
                p.hearts = p.maxHearts;
                Emit(SimEventType.Heart, p.x, p.y + 1.5f, 100);
            }
        }

        // ------------------------------------------------------------------ queries for bot/view

        public int AliveEnemyCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < enemyCount; i++) if (enemies[i].alive && enemies[i].def != 19) n++;
                return n;
            }
        }

        public bool AnyPickupAlive(PickupKind kind)
        {
            for (int i = 0; i < pickupCount; i++) if (pickups[i].alive && pickups[i].kind == kind) return true;
            return false;
        }

        public bool FindPickup(PickupKind kind, out V2 pos)
        {
            for (int i = 0; i < pickupCount; i++)
            {
                if (pickups[i].alive && pickups[i].kind == kind) { pos = new V2(pickups[i].x, pickups[i].y); return true; }
            }
            pos = V2.Zero;
            return false;
        }
    }
}
