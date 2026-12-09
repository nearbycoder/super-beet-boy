using System;
using System.Collections.Generic;

namespace SuperBeetBoy.Bot
{
    public enum BotMode
    {
        Expert,  // full-knowledge, frame-perfect: proves every world, relic, medallion and boss is beatable
        Casual   // limited lookahead, late/early button presses, slower reactions: approximates a real player
    }

    public enum BotObjective
    {
        None,
        Relic,
        Key,
        Medallion,
        Boss,
        ExitEast,
        Done
    }

    public sealed class BotWorldStats
    {
        public int world;
        public int visits;
        public int frames;
        public int damage, hazards, deaths, stomps, kills, coins, blocks, jumps, powerUses, bossHits;
        public int engagedFrames;
        public int longestQuiet;
        public int curQuiet;
        public int plans;
        public long expansions;
        public int stuck;
        public bool medallion, relic, key, boss;
        public int enemyTypesMask;
        public int enemiesInLevel;
        public int coinsAvailable;
        public int powerSwitches;
        public int minY = int.MaxValue, maxY = int.MinValue;
        public readonly List<string> notes = new List<string>();
        public float Seconds => frames / 60f;
    }

    /// <summary>
    /// Plays Super Beet Boy end-to-end through a <see cref="GameSession"/>: picks objectives
    /// (relics, medallions, the root key, bosses, exits, backtracking with fast travel), plans
    /// inputs with <see cref="BotPlanner"/>, and records per-world fun/difficulty telemetry.
    /// The same class drives the Unity attract-mode demo and the headless CLI playtests.
    /// </summary>
    public sealed class BotPilot
    {
        public readonly GameSession session;
        public readonly BotMode mode;
        public bool completionist = true;
        public int maxFramesPerWorldVisit = 60 * 60 * 6;
        public readonly BotWorldStats[] stats = new BotWorldStats[WorldCatalog.WorldCount];
        public readonly List<string> log = new List<string>();
        public bool finished;
        public string failure;
        public long totalFrames;
        public BotObjective objective;
        public string objectiveLabel = "";
        public Action<string> onLog;

        private readonly BotPlanner _planner = new BotPlanner();

        /// <summary>
        /// Planner expansions per frame for live play. 0 (default) plans synchronously the moment the input queue
        /// runs dry. When &gt; 0 the bot plans ahead from the *exact* predicted state at the end of its queued inputs
        /// (the sim is deterministic) and spreads the search over the frames it takes to play them out, so no single
        /// frame pays for a whole A* search.
        /// </summary>
        public int asyncBudget;
        private const int BootstrapFrames = 12;
        /// <summary>Wall-clock cap for one frame's slice of background planning.</summary>
        public double AsyncSliceMs = 2.5;
        private bool _bootstrapTried, _bootstrapping;
        private const int AsyncLookahead = 60;
        private bool _asyncActive, _asyncTried;
        private WorldSim _asyncRoot;
        private readonly Queue<SimInput> _queue = new Queue<SimInput>(512);
        private SimRng _noise;
        private NavField _field;
        private int _fieldVersion = -1;
        private int _fieldWorld = -1;
        private BotObjective _fieldObjective;
        private float _fieldTargetX, _fieldTargetY;
        private float _bestDist = float.MaxValue;
        private int _noProgress;
        private int _stuckLevel;
        private int _visitFrames;
        private readonly bool[] _skipMedallion = new bool[WorldCatalog.WorldCount];
        private bool _sweepDone;
        private int _sweepTarget = -1;
        private int _pendingEquip = -1;

        public BotPilot(GameSession session, BotMode mode, uint seed = 1)
        {
            this.session = session;
            this.mode = mode;
            _noise = new SimRng(seed * 2654435761u + 17u);
            for (int i = 0; i < stats.Length; i++) stats[i] = new BotWorldStats { world = i };
            if (mode == BotMode.Casual)
            {
                _planner.MaxExpansions = 1800;
                _planner.Weight = 1.9f;
            }
        }

        private void Log(string s)
        {
            string line = $"[{totalFrames / 60f,7:F1}s W{session.WorldIndex + 1}] {s}";
            log.Add(line);
            onLog?.Invoke(line);
        }

        // ------------------------------------------------------------------ main loop hooks

        /// <summary>Returns the controller state for the next fixed step.</summary>
        public SimInput NextInput()
        {
            if (finished) return SimInput.None;
            if (_pendingEquip >= 0)
            {
                SimInput eq = SimInput.None;
                eq.powerSlot = (sbyte)_pendingEquip;
                _pendingEquip = -1;
                return eq;
            }
            if (asyncBudget > 0)
            {
                if (_asyncActive) _planner.Continue(_bootstrapping ? asyncBudget * 3 : asyncBudget, _bootstrapping ? AsyncSliceMs * 2 : AsyncSliceMs);
                else if (!_asyncTried && _queue.Count > 0 && _queue.Count <= AsyncLookahead) TryStartAsync();
            }
            if (_queue.Count == 0)
            {
                if (_asyncActive) CompleteAsync();
                if (_queue.Count == 0)
                {
                    if (asyncBudget > 0 && !_bootstrapTried)
                    {
                        // Nothing planned yet (world entry, respawn, a missed prediction): idle for a few frames while a
                        // search runs in the background instead of stalling this frame with a full synchronous plan.
                        _bootstrapTried = true;
                        for (int i = 0; i < BootstrapFrames; i++) _queue.Enqueue(SimInput.None);
                        _asyncTried = false;
                        TryStartAsync();
                        _bootstrapping = _asyncActive;
                    }
                    else
                    {
                        _bootstrapTried = false;
                        Think(null);
                    }
                }
            }
            if (_queue.Count == 0) return SimInput.None;
            return _queue.Dequeue();
        }

        /// <summary>Call after every <see cref="GameSession.Step"/> to collect telemetry and react to world changes.</summary>
        public void AfterStep()
        {
            totalFrames++;
            _visitFrames++;
            WorldSim w = session.world;
            BotWorldStats st = stats[w.info.index];
            st.frames++;
            int py = (int)Math.Floor(w.p.y);
            if (py < st.minY) st.minY = py;
            if (py > st.maxY) st.maxY = py;

            bool engaged = IsEngaged(w, st);
            if (engaged) { st.engagedFrames++; st.curQuiet = 0; }
            else { st.curQuiet++; if (st.curQuiet > st.longestQuiet) st.longestQuiet = st.curQuiet; }

            foreach (SimEvent e in session.events)
            {
                switch (e.type)
                {
                    case SimEventType.Hurt: st.damage++; break;
                    case SimEventType.HazardRespawn: st.hazards++; break;
                    case SimEventType.Stomp: st.stomps++; break;
                    case SimEventType.EnemyDefeated: st.kills++; break;
                    case SimEventType.Coin:
                    case SimEventType.Gem:
                    case SimEventType.BonusBlock: st.coins += e.a; break;
                    case SimEventType.BlockBump:
                    case SimEventType.BlockBreak:
                    case SimEventType.TileDestroyed: st.blocks++; break;
                    case SimEventType.Jump: st.jumps++; break;
                    case SimEventType.PowerUse: st.powerUses++; break;
                    case SimEventType.PowerSwitch: st.powerSwitches++; break;
                    case SimEventType.BossHit: if (e.a >= 0) st.bossHits++; break;
                    case SimEventType.MedallionGet: st.medallion = true; Log("collected Starlight Medallion"); break;
                    case SimEventType.RelicGet: st.relic = true; Log($"claimed relic {WorldCatalog.PowerName((PowerType)e.a)}"); break;
                    case SimEventType.KeyGet: st.key = true; Log("claimed the Ancient Root Key"); break;
                    case SimEventType.BossDefeated: st.boss = true; Log($"defeated boss {WorldCatalog.Bosses[e.a].name}"); break;
                    case SimEventType.GateOpen: Log($"opened {(GateType)e.b}"); break;
                    case SimEventType.Death:
                        st.deaths++;
                        Log("died");
                        break;
                    case SimEventType.Respawn:
                        ResetPlan();
                        break;
                    case SimEventType.WorldEnter:
                    {
                        ResetPlan();
                        _visitFrames = 0;
                        BotWorldStats ns = stats[e.a];
                        ns.visits++;
                        if (ns.visits == 1)
                        {
                            LevelData lv = session.world.level;
                            ns.enemiesInLevel = lv.Count(SpawnKind.Enemy);
                            int qb = 0;
                            for (int i = 0; i < lv.tiles.Length; i++)
                            {
                                Tile t = lv.tiles[i];
                                if (t == Tile.QBlock) qb++;
                                else if (t == Tile.QBlockBonus) qb += 10;
                            }
                            ns.coinsAvailable = lv.Count(SpawnKind.Coin) + lv.Count(SpawnKind.Gem) * 5 + qb;
                        }
                        Log($"entered {WorldCatalog.Worlds[e.a].name}");
                        break;
                    }
                    case SimEventType.Victory:
                        Log("VICTORY - the Wither Court is defeated");
                        break;
                }
            }

            if (session.progress.gameCleared && session.victoryPending)
            {
                // the bot keeps going only to finish the sweep - victory ends the run
                finished = true;
                objective = BotObjective.Done;
            }

            if (_visitFrames > maxFramesPerWorldVisit && !finished)
            {
                Fail($"timed out after {_visitFrames / 60}s in world {w.info.index + 1} pursuing {objective}");
            }
        }

        private void Fail(string why)
        {
            failure = why;
            finished = true;
            stats[session.WorldIndex].notes.Add("FAIL: " + why);
            Log("FAIL " + why);
        }

        private void ResetPlan()
        {
            _queue.Clear();
            _planner.Cancel();
            _asyncActive = false;
            _asyncTried = false;
            _bootstrapTried = false;
            _bootstrapping = false;
            _field = null;
            _bestDist = float.MaxValue;
            _noProgress = 0;
            _stuckLevel = 0;
            _planner.MaxExpansions = mode == BotMode.Casual ? 1800 : 3500;
        }

        private bool IsEngaged(WorldSim w, BotWorldStats st)
        {
            PlayerState p = w.p;
            bool engaged = false;
            for (int i = 0; i < w.enemyCount; i++)
            {
                EnemyState e = w.enemies[i];
                if (!e.alive || !e.active) continue;
                if (Math.Abs(e.x - p.x) < 7.5f && Math.Abs(e.y - p.y) < 5.5f)
                {
                    engaged = true;
                    st.enemyTypesMask |= 1 << e.def;
                }
            }
            if (w.hasBoss && w.boss.awake && w.boss.alive) engaged = true;
            if (!engaged)
            {
                for (int i = 0; i < w.pickupCount; i++)
                {
                    PickupState k = w.pickups[i];
                    if (k.alive && Math.Abs(k.x - p.x) < 4f && Math.Abs(k.y - p.y) < 4f) { engaged = true; break; }
                }
            }
            if (!engaged)
            {
                int cx = (int)Math.Floor(p.x), cy = (int)Math.Floor(p.y);
                for (int dy = -3; dy <= 3 && !engaged; dy++)
                    for (int dx = -3; dx <= 3 && !engaged; dx++)
                    {
                        Tile t = w.Get(cx + dx, cy + dy);
                        if (t == Tile.Lava || TileInfo.Hurts(t) || t == Tile.Crumble || t == Tile.Updraft ||
                            TileInfo.IsQuestion(t) || TileInfo.BreakPower(t) != PowerType.Base || t == Tile.Water || t == Tile.DeepWater)
                            engaged = true;
                    }
                // airborne over a gap or riding something is engaging too
                if (!p.grounded && p.airFrames > 10) engaged = true;
                for (int i = 0; i < w.moverCount && !engaged; i++)
                    if (Math.Abs(w.movers[i].x - p.x) < 4f && Math.Abs(w.movers[i].y - p.y) < 4f) engaged = true;
                for (int i = 0; i < w.springCount && !engaged; i++)
                    if (Math.Abs(w.springs[i].x - p.x) < 3f && Math.Abs(w.springs[i].y - p.y) < 3f) engaged = true;
            }
            return engaged;
        }

        // ------------------------------------------------------------------ thinking

        private void TryStartAsync()
        {
            _asyncTried = true;
            if (completionist && session.progress.hasRootKey) return; // the medallion sweep fast-travels (side effects)
            WorldSim pred = session.world.Clone();
            foreach (SimInput inp in _queue)
            {
                pred.Step(inp);
                if (pred.exitDir != 0 || pred.playerDead || pred.victory) return;
            }
            if (Think(pred)) { _asyncActive = true; _asyncRoot = pred; }
        }

        private void CompleteAsync()
        {
            _asyncActive = false;
            if (_planner.Busy && !_planner.Continue(asyncBudget * 2, AsyncSliceMs * 2)) { _planner.FinishWithBest(); }
            WorldSim w = session.world;
            WorldSim r = _asyncRoot;
            _asyncRoot = null;
            // the prediction is exact unless the session did something outside WorldSim.Step (world change, respawn)
            if (w.info.index != r.info.index || w.frame != r.frame || w.p.x != r.p.x || w.p.y != r.p.y || w.tileVersion != r.tileVersion) { return; }
            ApplyPlan(w, _planner.Result);
        }

        /// <summary>Decides what to do next. With <paramref name="pred"/> set (async look-ahead) it only ever starts a
        /// planner search and returns true; anything else is left to the synchronous path.</summary>
        private bool Think(WorldSim pred)
        {
            bool async = pred != null;
            WorldSim w = pred ?? session.world;
            if (session.progress.gameCleared) { if (!async) { finished = true; objective = BotObjective.Done; } return false; }

            if (!ChooseObjective(w, out List<int> goalCells, out Func<WorldSim, bool> goal, out int exitDir))
                return false;

            BotWorldStats st = stats[w.info.index];
            // A new goal (relic/key/medallion taken, boss woke, exit) means distances are measured to something else:
            // restart progress tracking so the old best distance doesn't read as "stuck".
            bool newGoal = _field == null || _fieldWorld != w.info.index || _fieldObjective != objective ||
                           (objective != BotObjective.Boss && (Math.Abs(_fieldTargetX - _targetX) > 0.5f || Math.Abs(_fieldTargetY - _targetY) > 0.5f));
            if (newGoal) { _bestDist = float.MaxValue; _noProgress = 0; }
            bool rebuild = _field == null || _fieldVersion != w.tileVersion || _fieldWorld != w.info.index || _fieldObjective != objective
                           || objective == BotObjective.Boss || Math.Abs(_fieldTargetX - _targetX) > 0.5f || Math.Abs(_fieldTargetY - _targetY) > 0.5f;
            if (rebuild)
            {
                _field = NavField.Build(w, goalCells);
                _fieldVersion = w.tileVersion;
                _fieldWorld = w.info.index;
                _fieldObjective = objective;
                _fieldTargetX = _targetX;
                _fieldTargetY = _targetY;
            }

            // Equip the right relic for the obstacles ahead (or the best weapon for a fight).
            PowerType want = ChooseEquip(w, _field);
            if (want != w.p.equipped && w.p.HasPower(want))
            {
                if (!async) _pendingEquip = (int)want;
                return false;
            }

            float here = _field.Sample(w.p.x, w.p.y);
            if (here < _bestDist - 0.5f) { _bestDist = here; _noProgress = 0; }
            else _noProgress++;

            int stuckThreshold = objective == BotObjective.Boss ? 60 : 14;
            if (_noProgress > stuckThreshold && async) { _noProgress--; return false; }
            if (_noProgress > stuckThreshold)
            {
                _stuckLevel++;
                st.stuck++;
                _noProgress = 0;
                _planner.MaxExpansions = Math.Min(30000, _planner.MaxExpansions * 2);
                Log($"stuck on {objectiveLabel} (dist {here:F1}); widening search to {_planner.MaxExpansions}");
                if (_stuckLevel >= 5)
                {
                    if (objective == BotObjective.Medallion)
                    {
                        _skipMedallion[w.info.index] = true;
                        st.notes.Add($"medallion skipped: could not reach it (from {w.p.x:F1},{w.p.y:F1})");
                        Log("giving up on medallion for now");
                        ResetPlan();
                        return false;
                    }
                    Fail($"STUCK pursuing {objectiveLabel} at ({w.p.x:F1},{w.p.y:F1})");
                    return false;
                }
                // shake loose: a burst of random inputs
                for (int i = 0; i < 24; i++)
                {
                    int a = _noise.RangeInt(0, 6);
                    _queue.Enqueue(SimInput.Make(a % 3 - 1, a >= 3, true, _noise.Next01() < 0.2f));
                }
                return false;
            }

            Func<WorldSim, float> extraH = null;
            if (async)
            {
                _planner.Begin(w, _field, goal, exitDir, extraH);
                return true;
            }
            PlanResult plan = _planner.Plan(w, _field, goal, exitDir, extraH);
            ApplyPlan(w, plan);
            return false;
        }

        private void ApplyPlan(WorldSim w, PlanResult plan)
        {
            BotWorldStats st = stats[w.info.index];
            st.plans++;
            st.expansions += plan.expanded;
            _asyncTried = false;
            _bootstrapTried = false;
            _bootstrapping = false;

            int take = plan.inputs.Count;
            if (!plan.reached) take = Math.Min(take, objective == BotObjective.Boss ? 20 : 40);
            if (mode == BotMode.Casual) take = Math.Min(take, 24);
            if (take == 0)
            {
                // nothing better than standing still: wait a moment
                for (int i = 0; i < 10; i++) _queue.Enqueue(SimInput.Make(0, false));
                return;
            }

            if (mode == BotMode.Casual) EnqueueWithHumanNoise(plan.inputs, take);
            else for (int i = 0; i < take; i++) _queue.Enqueue(plan.inputs[i]);
        }

        private float _targetX, _targetY;

        private bool ChooseObjective(WorldSim w, out List<int> cells, out Func<WorldSim, bool> goal, out int exitDir)
        {
            cells = new List<int>();
            goal = null;
            exitDir = 0;
            GameProgress pr = session.progress;
            int wi = w.info.index;

            // 1) Boss fight in progress
            if (w.hasBoss && w.boss.alive && w.boss.awake)
            {
                objective = BotObjective.Boss;
                objectiveLabel = WorldCatalog.Bosses[w.boss.id].name;
                int hp0 = w.boss.hp, ph0 = w.boss.phase;
                goal = s => !s.boss.alive || s.boss.hp < hp0 || s.boss.phase != ph0;
                _targetX = w.boss.x;
                _targetY = w.boss.y;
                int bx = (int)Math.Floor(w.boss.x);
                int top = (int)Math.Floor(w.boss.y + w.boss.h);
                int ground = (int)Math.Floor(w.boss.groundY);
                if (w.boss.y - w.boss.groundY > 5.5f)
                {
                    // Out of reach (cruising overhead): shadow it from the side, away from whatever it drops.
                    int side = w.p.x < w.boss.x ? -1 : 1;
                    for (int dx = 4; dx <= 6; dx++)
                    {
                        AddCell(w, cells, bx + side * dx, ground, false);
                        AddCell(w, cells, bx - side * dx, ground, false);
                    }
                    if (cells.Count > 0) return true;
                }
                for (int y = Math.Min(top, w.height - 1); y >= Math.Max(0, ground); y--)
                    for (int dx = -2; dx <= 2; dx++) AddCell(w, cells, bx + dx, y, false);
                return true;
            }

            // 2) Relic / key / medallion in this world
            if (TryItemObjective(w, PickupKind.Relic, BotObjective.Relic, cells, ref goal)) return true;
            if (TryItemObjective(w, PickupKind.Key, BotObjective.Key, cells, ref goal)) return true;
            if (completionist && !_skipMedallion[wi] && TryItemObjective(w, PickupKind.Medallion, BotObjective.Medallion, cells, ref goal)) return true;

            // 3) Backtracking sweep: once the Root Key is ours, fast-travel to collect missing medallions.
            if (completionist && pr.hasRootKey && !_sweepDone)
            {
                int target = -1;
                for (int i = 0; i < 19; i++)
                {
                    if (!pr.HasMedallion(i) && !_skipMedallion[i] && pr.IsDiscovered(i)) { target = i; break; }
                }
                if (target >= 0 && target != wi)
                {
                    Log($"fast travel to W{target + 1} for its medallion");
                    _sweepTarget = target;
                    session.FastTravel(target);
                    ResetPlan();
                    return false;
                }
                if (target == wi)
                {
                    // we're in the target world but the medallion objective was rejected (unreachable) -> skip it
                    _skipMedallion[wi] = true;
                    stats[wi].notes.Add("medallion unreachable during sweep");
                    return false;
                }
                _sweepDone = true;
                if (wi != 18)
                {
                    Log("sweep finished: fast travel back to W19");
                    session.FastTravel(18);
                    ResetPlan();
                    return false;
                }
            }

            // 4) Head east (W20: go meet the boss)
            if (wi == WorldCatalog.WorldCount - 1)
            {
                if (w.hasBoss && w.boss.alive)
                {
                    objective = BotObjective.Boss;
                    objectiveLabel = "boss arena";
                    _targetX = w.boss.x;
                    _targetY = w.boss.y;
                    for (int dx = -3; dx <= 3; dx++) AddCell(w, cells, (int)Math.Floor(w.boss.x) + dx, (int)Math.Floor(w.boss.y), false);
                    goal = s => s.boss.awake;
                    return true;
                }
                finished = true;
                return false;
            }
            objective = BotObjective.ExitEast;
            objectiveLabel = "east exit";
            _targetX = w.width;
            _targetY = 0;
            for (int y = 0; y < w.height; y++) AddCell(w, cells, w.width - 1, y, true);
            exitDir = 1;
            goal = s => s.exitDir == 1;
            if (cells.Count == 0) { Fail("no open cell on the east edge"); return false; }
            return true;
        }

        private bool TryItemObjective(WorldSim w, PickupKind kind, BotObjective obj, List<int> cells, ref Func<WorldSim, bool> goal)
        {
            if (!w.FindPickup(kind, out V2 pos)) return false;
            cells.Clear();
            int px = (int)Math.Floor(pos.x), py = (int)Math.Floor(pos.y);
            for (int dy = -1; dy <= 0; dy++)
                for (int dx = -1; dx <= 1; dx++) AddCell(w, cells, px + dx, py + dy, false);
            if (cells.Count == 0) return false;
            // reachable with our current powers?
            NavField f = (_field != null && _fieldObjective == obj && _fieldWorld == w.info.index && _fieldVersion == w.tileVersion
                          && Math.Abs(_fieldTargetX - pos.x) < 0.5f && Math.Abs(_fieldTargetY - pos.y) < 0.5f)
                ? _field : NavField.Build(w, cells);
            if (f.Sample(w.p.x, w.p.y) >= NavField.Inf * 0.5f)
            {
                if (obj == BotObjective.Medallion) return false;
                return false;
            }
            objective = obj;
            objectiveLabel = obj.ToString().ToLowerInvariant();
            _targetX = pos.x;
            _targetY = pos.y;
            if (_field != f)
            {
                _field = f;
                _fieldVersion = w.tileVersion;
                _fieldWorld = w.info.index;
                _fieldObjective = obj;
                _fieldTargetX = pos.x;
                _fieldTargetY = pos.y;
            }
            goal = kind switch
            {
                PickupKind.Relic => (Func<WorldSim, bool>)(s => s.relicTaken),
                PickupKind.Key => s => s.keyTaken,
                _ => s => s.medallionTaken
            };
            return true;
        }

        private static void AddCell(WorldSim w, List<int> cells, int x, int y, bool requireFree)
        {
            if (x < 0 || y < 0 || x >= w.width || y >= w.height) return;
            if (requireFree && (w.IsSolidTile(x, y) || w.IsSolidTile(x, Math.Min(w.height - 1, y + 1)))) return;
            if (requireFree && w.Get(x, y) == Tile.Lava) return;
            cells.Add(y * w.width + x);
        }

        private PowerType ChooseEquip(WorldSim w, NavField f)
        {
            int powers = w.p.unlockedMask;
            bool Has(PowerType p) => (powers & (1 << (int)p)) != 0;

            // Follow the distance gradient and look for the first obstacle that needs a specific power.
            int cx = Math.Max(0, Math.Min(w.width - 1, (int)Math.Floor(w.p.x)));
            int cy = Math.Max(0, Math.Min(w.height - 1, (int)Math.Floor(w.p.y + 0.05f)));
            float d = f.At(cx, cy);
            for (int step = 0; step < 70 && d > 0 && d < NavField.Inf; step++)
            {
                for (int oy = -1; oy <= 2; oy++)
                {
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        PowerType need = NeedFor(w, cx + ox, cy + oy);
                        if (need != PowerType.Base && Has(need) && f.At(cx, cy) < NavField.Inf && IsOnPath(w, f, cx + ox, cy + oy, d)) return need;
                    }
                }
                int bx = cx, by = cy;
                float bd = d;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        float v = f.At(cx + dx, cy + dy);
                        if (v < bd) { bd = v; bx = cx + dx; by = cy + dy; }
                    }
                if (bx == cx && by == cy) break;
                cx = bx; cy = by; d = bd;
            }

            // Hooks nearby -> whip
            if (Has(PowerType.BriarWhip))
            {
                for (int i = 0; i < w.hooks.Length; i++)
                    if (Math.Abs(w.hooks[i].x - w.p.x) < 7f && Math.Abs(w.hooks[i].y - w.p.y) < 7f && f.Sample(w.hooks[i].x, w.hooks[i].y - 1.5f) < f.Sample(w.p.x, w.p.y) + 2f)
                        return PowerType.BriarWhip;
            }
            bool water = w.p.inWater;
            if (objective == BotObjective.Boss)
            {
                if (Has(PowerType.ChiliFlame) && !water) return PowerType.ChiliFlame;
                if (Has(PowerType.BriarWhip)) return PowerType.BriarWhip;
            }
            if (Has(PowerType.ChiliFlame) && !water) return PowerType.ChiliFlame;
            if (Has(PowerType.BriarWhip)) return PowerType.BriarWhip;
            if (Has(PowerType.DewdropAqua)) return PowerType.DewdropAqua;
            if (Has(PowerType.AcornDrill)) return PowerType.AcornDrill;
            return w.p.equipped;
        }

        private static bool IsOnPath(WorldSim w, NavField f, int x, int y, float dHere)
        {
            float v = f.At(x, y);
            return v < NavField.Inf && v <= dHere + 2f;
        }

        private static PowerType NeedFor(WorldSim w, int x, int y)
        {
            Tile t = w.Get(x, y);
            if (t == Tile.GateDoor)
            {
                for (int g = 0; g < w.gateCount; g++)
                {
                    GateState gs = w.gates[g];
                    if (!gs.open && gs.x == x && y >= gs.y && y < gs.y + gs.h)
                        return gs.type == GateType.FinalCitadelGate ? PowerType.Base : WorldCatalog.RequiredPowerForGate(gs.type);
                }
                return PowerType.Base;
            }
            return TileInfo.BreakPower(t);
        }

        private void EnqueueWithHumanNoise(List<SimInput> inputs, int take)
        {
            // Humans press jump a little late/early and hold it for slightly different lengths.
            List<SimInput> buf = new List<SimInput>(take + 4);
            for (int i = 0; i < take; i++) buf.Add(inputs[i]);
            for (int i = 1; i < buf.Count; i++)
            {
                bool press = buf[i].jump && !buf[i - 1].jump;
                if (press && _noise.Next01() < 0.22f)
                {
                    int delay = 1 + _noise.RangeInt(0, 3);
                    for (int k = 0; k < delay && i + k < buf.Count; k++)
                    {
                        SimInput s = buf[i + k];
                        s.jump = false;
                        buf[i + k] = s;
                    }
                    i += delay;
                }
                bool release = !buf[i < buf.Count ? i : buf.Count - 1].jump && buf[i - 1].jump;
                if (release && i < buf.Count && _noise.Next01() < 0.25f)
                {
                    int extra = _noise.RangeInt(1, 4);
                    for (int k = 0; k < extra && i + k < buf.Count; k++)
                    {
                        SimInput s = buf[i + k];
                        s.jump = true;
                        buf[i + k] = s;
                    }
                }
            }
            foreach (SimInput s in buf) _queue.Enqueue(s);
        }
    }
}
