using System;
using System.Collections.Generic;

namespace SuperBeetBoy.Bot
{
    public sealed class PlanResult
    {
        public readonly List<SimInput> inputs = new List<SimInput>(256);
        public bool reached;
        public float startH;
        public float bestH;
        public int expanded;
        public int generated;
    }

    /// <summary>
    /// Weighted A* over *real* simulation states (Baumgarten-style). Every node is a cloned
    /// <see cref="WorldSim"/> advanced by a short input macro, so whatever the planner finds is
    /// exactly reproducible by feeding the same inputs to the live game.
    /// </summary>
    public sealed class BotPlanner
    {
        public int MaxExpansions = 3500;
        public int FramesPerAction = 5;
        public float Weight = 1.5f;
        public float FramesPerTile = 6.6f;
        public float DamagePenalty = 360f;
        public float HazardPenalty = 2400f;

        private struct Act
        {
            public sbyte x, y;
            public bool jump, action;
            public Act(int x, int y, bool jump, bool action) { this.x = (sbyte)x; this.y = (sbyte)y; this.jump = jump; this.action = action; }
        }

        private static readonly Act[] BaseActs =
        {
            new Act(1, 0, false, false), new Act(1, 0, true, false),
            new Act(-1, 0, false, false), new Act(-1, 0, true, false),
            new Act(0, 0, false, false), new Act(0, 0, true, false),
        };

        private static readonly Act[] PowerActs =
        {
            new Act(1, 0, false, true), new Act(-1, 0, false, true), new Act(1, 0, true, true), new Act(-1, 0, true, true), new Act(0, 0, false, true)
        };

        private static readonly Act DropAct = new Act(0, -1, true, false);
        private static readonly Act DrillDownAct = new Act(0, -1, false, true);
        private static readonly Act HookAct = new Act(0, 1, false, true);
        private static readonly Act HookRightAct = new Act(1, 1, true, true);
        private static readonly Act HookLeftAct = new Act(-1, 1, true, true);

        private readonly List<WorldSim> _states = new List<WorldSim>(8192);
        private readonly List<int> _parent = new List<int>(8192);
        private readonly List<Act> _act = new List<Act>(8192);
        private readonly List<float> _g = new List<float>(8192);
        private readonly List<float> _h = new List<float>(8192);
        private readonly List<int> _hurt = new List<int>(8192);
        private readonly HashSet<long> _seen = new HashSet<long>();
        private readonly BinaryHeap _open = new BinaryHeap(8192);
        private readonly List<Act> _acts = new List<Act>(16);

        public static SimInput ToInput(sbyte x, sbyte y, bool jump, bool action, int frameInMacro)
        {
            return new SimInput { moveX = x, moveY = y, jump = jump, action = action && frameInMacro == 0, run = true, powerSlot = -1 };
        }

        /// <summary>
        /// Plans from <paramref name="root"/> toward <paramref name="goal"/>. The heuristic is the nav field.
        /// <paramref name="allowExit"/> says whether leaving the world through an edge is acceptable (only for exit goals).
        /// </summary>
        public PlanResult Plan(WorldSim root, NavField field, Func<WorldSim, bool> goal, int allowExitDir, Func<WorldSim, float> extraH = null)
        {
            Begin(root, field, goal, allowExitDir, extraH);
            Continue(int.MaxValue);
            return _res;
        }

        // ---- node pool: retired search states are recycled so a search allocates almost nothing per node ----
        private const int PoolCap = 4096;
        private readonly Stack<WorldSim> _pool = new Stack<WorldSim>(1024);

        private WorldSim Rent(WorldSim from)
        {
            while (_pool.Count > 0)
            {
                WorldSim d = _pool.Pop();
                if (d.level == from.level) return from.CloneInto(d);
            }
            return from.Clone();
        }

        private void Return(WorldSim s)
        {
            if (_pool.Count < PoolCap) _pool.Push(s);
        }

        // ---- resumable search (time-sliced planning for live play: a few hundred expansions per frame) ----
        private PlanResult _res;
        private NavField _field;
        private Func<WorldSim, bool> _goal;
        private Func<WorldSim, float> _extraH;
        private int _exitDir, _best;

        /// <summary>True while a search started with <see cref="Begin"/> has not finished.</summary>
        public bool Busy { get; private set; }
        public PlanResult Result => _res;

        public void Begin(WorldSim root, NavField field, Func<WorldSim, bool> goal, int allowExitDir, Func<WorldSim, float> extraH = null)
        {
            _res = new PlanResult();
            _field = field; _goal = goal; _exitDir = allowExitDir; _extraH = extraH;
            _states.Clear(); _parent.Clear(); _act.Clear(); _g.Clear(); _h.Clear(); _hurt.Clear(); _seen.Clear(); _open.Clear();
            WorldSim start = Rent(root);
            float h0 = Heuristic(start, field, extraH);
            _res.startH = h0;
            _res.bestH = h0;
            Add(start, -1, default, 0f, h0);
            _best = 0;
            BuildActionSet(start);
            Busy = true;
        }

        /// <summary>Expands up to <paramref name="budget"/> nodes. Returns true when the search has finished.</summary>
        public bool Continue(int budget, double maxMs = 0)
        {
            if (!Busy) return true;
            PlanResult res = _res;
            long deadline = maxMs > 0 ? System.Diagnostics.Stopwatch.GetTimestamp() + (long)(maxMs * System.Diagnostics.Stopwatch.Frequency / 1000.0) : long.MaxValue;
            int sinceCheck = 0;
            while (_open.Count > 0 && res.expanded < MaxExpansions && budget-- > 0)
            {
                if (++sinceCheck >= 8)
                {
                    sinceCheck = 0;
                    if (System.Diagnostics.Stopwatch.GetTimestamp() > deadline) break;
                }
                _open.Pop(out int ni, out _);
                WorldSim s = _states[ni];
                if (s == null) continue;
                res.expanded++;

                for (int a = 0; a < _acts.Count; a++)
                {
                    Act act = _acts[a];
                    if (!Applicable(s, act)) continue;
                    WorldSim c = Rent(s);
                    bool parentJump = ni > 0 && _act[ni].jump;
                    for (int f = 0; f < FramesPerAction; f++)
                    {
                        c.Step(ToInput(act.x, act.y, act.jump, act.action, f));
                        if (c.playerDead || c.exitDir != 0 || _goal(c)) break;
                    }
                    res.generated++;
                    if (c.playerDead) { Return(c); continue; }
                    if (c.exitDir != 0 && c.exitDir != _exitDir) { Return(c); continue; }

                    float g = _g[ni] + FramesPerAction;
                    g += (c.statDamage - s.statDamage) * DamagePenalty;
                    g += (c.statHazard - s.statHazard) * HazardPenalty;
                    if (parentJump && act.jump) g += 0.01f;

                    bool reached = _goal(c) || (_exitDir != 0 && c.exitDir == _exitDir);
                    if (reached)
                    {
                        int id = Add(c, ni, act, g, 0f);
                        res.reached = true;
                        res.bestH = 0f;
                        Reconstruct(id, res);
                        Finish();
                        return true;
                    }

                    float h = Heuristic(c, _field, _extraH);
                    if (h >= NavField.Inf * 0.5f) { Return(c); continue; }
                    long key = Key(c, g);
                    if (!_seen.Add(key)) { Return(c); continue; }
                    int cid = Add(c, ni, act, g, h);
                    int hurt = c.statDamage + c.statHazard * 3;
                    if (hurt < _hurt[_best] || (hurt == _hurt[_best] && (h < _h[_best] - 0.01f || (Math.Abs(h - _h[_best]) <= 0.01f && g < _g[_best])))) _best = cid;
                }
                // free memory of fully expanded interior nodes (their children own copies)
                if (ni != 0) { _states[ni] = null; Return(s); }
            }
            if (_open.Count > 0 && res.expanded < MaxExpansions) return false; // budget exhausted, more to do

            res.bestH = _h[_best];
            Reconstruct(_best, res);
            Finish();
            return true;
        }

        /// <summary>Stops an in-progress search now and publishes the best partial plan found so far as <see cref="Result"/>.</summary>
        public void FinishWithBest()
        {
            if (!Busy) return;
            _res.bestH = _h[_best];
            Reconstruct(_best, _res);
            Finish();
        }

        /// <summary>Abandons an in-progress search.</summary>
        public void Cancel()
        {
            if (Busy) Finish();
        }

        private void Finish()
        {
            Release();
            Busy = false;
            _goal = null; _extraH = null; _field = null;
        }

        private void Release()
        {
            for (int i = 0; i < _states.Count; i++)
            {
                if (_states[i] != null) Return(_states[i]);
                _states[i] = null;
            }
        }

        private void BuildActionSet(WorldSim s)
        {
            _acts.Clear();
            _acts.AddRange(BaseActs);
            if (s.p.equipped != PowerType.Base) _acts.AddRange(PowerActs);
            _acts.Add(DropAct);
            if (s.p.equipped == PowerType.AcornDrill) _acts.Add(DrillDownAct);
            if (s.p.equipped == PowerType.BriarWhip && s.hooks.Length > 0) { _acts.Add(HookAct); _acts.Add(HookRightAct); _acts.Add(HookLeftAct); }
        }

        private static bool Applicable(WorldSim s, Act a)
        {
            if (a.y < 0 && a.jump) return s.p.grounded && s.p.onOneWay;
            if (a.y < 0 && a.action) return !s.p.grounded;
            if (a.y > 0) return s.FindHook() >= 0;
            if (a.action && s.p.actionCooldown > 2) return false;
            if (a.action && s.p.equipped == PowerType.CometDash && s.p.dashUsed && !s.p.grounded) return false;
            return true;
        }

        private float Heuristic(WorldSim s, NavField field, Func<WorldSim, float> extraH)
        {
            float d = field.Sample(s.p.x, s.p.y);
            if (d >= NavField.Inf * 0.5f) return NavField.Inf;
            float h = d * FramesPerTile * Weight;
            if (extraH != null) h += extraH(s);
            return h;
        }

        private static long Key(WorldSim s, float g)
        {
            PlayerState p = s.p;
            long xq = (long)Math.Floor(p.x * 3f) & 0x7FF;
            long yq = (long)Math.Floor(p.y * 3f) & 0x3FF;
            long vxq = Math.Max(0, Math.Min(15, (int)Math.Floor(p.vx / 2.5f) + 8));
            long vyq = Math.Max(0, Math.Min(15, (int)Math.Floor(p.vy / 3f) + 8));
            long tq = Math.Min(63, (long)(g / 30f));
            long k = xq | (yq << 11) | (vxq << 21) | (vyq << 25) | (tq << 29);
            if (p.grounded) k |= 1L << 36;
            if (p.dashUsed || p.drillUsedAir) k |= 1L << 37;
            if (p.hookIndex >= 0) k |= 1L << 38;
            if (p.invuln > 0) k |= 1L << 39;
            if (p.dashFrames > 0 || p.drillFrames > 0) k |= 1L << 40;
            if (s.hasBoss) k |= (long)(s.boss.hp & 15) << 41 | (long)(s.boss.phase & 3) << 45;
            k |= (long)(s.tileVersion & 63) << 47;
            k |= (long)(p.hearts & 15) << 53;
            return k;
        }

        private int Add(WorldSim s, int parent, Act a, float g, float h)
        {
            int id = _states.Count;
            _states.Add(s);
            _parent.Add(parent);
            _act.Add(a);
            _g.Add(g);
            _h.Add(h);
            _hurt.Add(s.statDamage + s.statHazard * 3);
            _open.Push(id, g + h);
            return id;
        }

        private void Reconstruct(int id, PlanResult res)
        {
            List<Act> chain = new List<Act>();
            while (id > 0)
            {
                chain.Add(_act[id]);
                id = _parent[id];
            }
            chain.Reverse();
            foreach (Act a in chain)
                for (int f = 0; f < FramesPerAction; f++)
                    res.inputs.Add(ToInput(a.x, a.y, a.jump, a.action, f));
        }
    }
}
