using System;
using System.Collections.Generic;

namespace SuperBeetBoy.Bot
{
    /// <summary>
    /// Jump-aware distance field over "feet cells" toward one or more goal cells.
    /// A cell is traversable when the hero's body fits and it lies within jumping reach of
    /// something to stand on (or is water, an updraft with the cape, near a hook with the whip,
    /// above a spring...). Destructible tiles count as passable when the bot owns the right power.
    /// Used as the A* heuristic and as a fast reachability oracle for the route planner.
    /// </summary>
    public sealed class NavField
    {
        public const float Inf = 1e9f;
        public readonly int w, h;
        public readonly float[] dist;
        private readonly bool[] pass;
        private readonly float[] extra;
        private bool[] rise;

        private NavField(int w, int h)
        {
            this.w = w;
            this.h = h;
            dist = new float[w * h];
            pass = new bool[w * h];
            extra = new float[w * h];
        }

        public float At(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return Inf;
            return dist[y * w + x];
        }

        /// <summary>Distance for a body at feet position (x, y); falls back to nearby cells while airborne.</summary>
        public float Sample(float fx, float fy)
        {
            int cx = (int)Math.Floor(fx), cy = (int)Math.Floor(fy + 0.05f);
            if (fy >= h) cy = h - 1;
            if (cy < 0) return Inf;
            float best = At(cx, cy);
            if (best < Inf) return best;
            for (int r = 1; r <= 2; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        float v = At(cx + dx, cy + dy);
                        if (v < Inf) best = Math.Min(best, v + r * 1.5f);
                    }
                if (best < Inf) return best;
            }
            return Inf;
        }

        public static bool CanBreak(Tile t, int powers)
        {
            bool Has(PowerType p) => (powers & (1 << (int)p)) != 0;
            switch (t)
            {
                case Tile.CrackedRock: return Has(PowerType.AcornDrill);
                case Tile.IceBlock: return Has(PowerType.ChiliFlame);
                case Tile.Crystal: return Has(PowerType.CometDash);
                case Tile.Thorns: return Has(PowerType.BriarWhip);
                case Tile.Brick: return (powers & ~1) != 0; // any attacking power
                default: return false;
            }
        }

        public static NavField Build(WorldSim s, IList<int> goalCells)
        {
            int w = s.width, h = s.height;
            NavField f = new NavField(w, h);
            int powers = s.p.unlockedMask;
            bool Has(PowerType p) => (powers & (1 << (int)p)) != 0;
            bool cape = Has(PowerType.MapleCape), aqua = Has(PowerType.DewdropAqua), whip = Has(PowerType.BriarWhip), dash = Has(PowerType.CometDash);

            // 1) blocked / breakable cells
            bool[] blocked = new bool[w * h];
            float[] breakCost = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Tile t = s.tiles[i];
                    if (t == Tile.Lava) { blocked[i] = true; continue; }
                    if (t == Tile.DeepWater && !aqua)
                    {
                        // only the surface row of abyssal water is usable without the Aqua relic
                        if (y + 1 < h && s.tiles[i + w] == Tile.DeepWater) { blocked[i] = true; continue; }
                    }
                    if (!TileInfo.IsSolid(t)) continue;
                    if (t == Tile.GateDoor)
                    {
                        bool openable = false;
                        for (int g = 0; g < s.gateCount; g++)
                        {
                            GateState gs = s.gates[g];
                            if (gs.open || gs.x != x || y < gs.y || y >= gs.y + gs.h) continue;
                            openable = gs.type == GateType.FinalCitadelGate ? s.p.hasKey : Has(WorldCatalog.RequiredPowerForGate(gs.type));
                        }
                        if (openable) { breakCost[i] = 4f; continue; }
                        blocked[i] = true;
                        continue;
                    }
                    if (CanBreak(t, powers)) { breakCost[i] = t == Tile.Thorns ? 4f : 3f; continue; }
                    blocked[i] = true;
                }
            }


            // 2) support: standable surface below the feet cell (or water / mover track)
            bool[] support = new bool[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Tile here = s.tiles[i];
                    if (TileInfo.IsWater(here) && !blocked[i]) { support[i] = true; continue; }
                    if (y == 0) continue;
                    Tile below = s.tiles[i - w];
                    if ((TileInfo.IsSolid(below) || TileInfo.IsOneWay(below)) && below != Tile.Lava) support[i] = true;
                }
            }
            for (int m = 0; m < s.moverCount; m++)
            {
                MoverState mv = s.movers[m];
                if (mv.vertical)
                {
                    int mx = (int)Math.Floor(mv.x);
                    for (int yy = (int)Math.Floor(mv.minP); yy <= (int)Math.Floor(mv.maxP); yy++)
                        for (int dx = -1; dx <= 1; dx++) Mark(support, w, h, mx + dx, yy);
                }
                else
                {
                    int my = (int)Math.Floor(mv.y);
                    for (int xx = (int)Math.Floor(mv.minP - 1.5f); xx <= (int)Math.Floor(mv.maxP + 1.5f); xx++) Mark(support, w, h, xx, my);
                }
            }

            // 3) height above support per column (counting up from the nearest support cell)
            int[] hAbove = new int[w * h];
            for (int x = 0; x < w; x++)
            {
                int run = 999;
                for (int y = 0; y < h; y++)
                {
                    int i = y * w + x;
                    if (blocked[i] && breakCost[i] == 0) { run = 999; hAbove[i] = 999; continue; }
                    if (support[i]) run = 0; else if (run < 999) run++;
                    hAbove[i] = run;
                }
            }

            int vReach = 4;
            int hReach = cape ? 11 : dash ? 6 : 4;
            bool[] airOk = new bool[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (blocked[i]) continue;
                    bool ok = false;
                    for (int dx = -hReach; dx <= hReach && !ok; dx++)
                    {
                        int xx = x + dx;
                        if (xx < 0 || xx >= w) continue;
                        int ha = hAbove[y * w + xx];
                        int allow = vReach + (Math.Abs(dx) <= 1 ? 0 : 0);
                        if (ha <= allow) ok = true;
                    }
                    if (!ok && cape && s.tiles[i] == Tile.Updraft) ok = true;
                    airOk[i] = ok;
                }
            }
            // updraft columns (cape) reach all the way up
            if (cape)
            {
                for (int x = 0; x < w; x++)
                    for (int y = 0; y < h; y++)
                        if (s.tiles[y * w + x] == Tile.Updraft)
                            for (int yy = y; yy < Math.Min(h, y + 4); yy++)
                                for (int dx = -1; dx <= 1; dx++) Mark(airOk, w, h, x + dx, yy, blocked);
            }
            // springs launch ~9 tiles
            for (int sp = 0; sp < s.springCount; sp++)
            {
                int sx = (int)Math.Floor(s.springs[sp].x), sy = (int)Math.Floor(s.springs[sp].y);
                for (int yy = sy; yy < Math.Min(h, sy + 10); yy++)
                    for (int dx = -2; dx <= 2; dx++) Mark(airOk, w, h, sx + dx, yy, blocked);
            }
            // whip hooks
            if (whip)
            {
                for (int k = 0; k < s.hooks.Length; k++)
                {
                    int hx = (int)Math.Floor(s.hooks[k].x), hy = (int)Math.Floor(s.hooks[k].y);
                    for (int yy = hy - 6; yy <= hy + 3; yy++)
                        for (int xx = hx - 6; xx <= hx + 6; xx++) Mark(airOk, w, h, xx, yy, blocked);
                }
            }

            // 3b) falling corridors: any free cell with support somewhere below it (before a blocking tile)
            bool[] fallOk = new bool[w * h];
            for (int x = 0; x < w; x++)
            {
                bool seen = false;
                for (int y = 0; y < h; y++)
                {
                    int i = y * w + x;
                    if (blocked[i]) { seen = false; continue; }
                    if (support[i]) seen = true;
                    fallOk[i] = seen;
                }
            }
            f.rise = airOk;

            // 4) passability of a feet cell: body (2 cells) fits & (reachable by jumping or by falling)
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    bool bodyFits = !blocked[i] && (y + 1 >= h || !blocked[i + w]);
                    f.pass[i] = bodyFits && (airOk[i] || fallOk[i]);
                    f.extra[i] = breakCost[i] + (y + 1 < h ? breakCost[i + w] : 0f);
                    f.dist[i] = Inf;
                }
            }

            // 5) Dijkstra from goals (reverse search; moves are symmetric-ish with asymmetric vertical costs)
            BinaryHeap heap = new BinaryHeap(w * h / 4 + 16);
            foreach (int g in goalCells)
            {
                if (g < 0 || g >= w * h) continue;
                f.dist[g] = 0f;
                heap.Push(g, 0f);
            }
            while (heap.Count > 0)
            {
                heap.Pop(out int i, out float d);
                if (d > f.dist[i]) continue;
                int x = i % w, y = i / w;
                for (int k = 0; k < 8; k++)
                {
                    int dx = Dx[k], dy = Dy[k];
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int ni = ny * w + nx;
                    if (!f.pass[ni]) continue;
                    if (dy < 0 && !f.rise[i]) continue; // hero would be moving up into a cell beyond jump reach
                    if (dx != 0 && dy != 0 && (!f.pass[y * w + nx] && !f.pass[ny * w + x])) continue;
                    // reverse edge: the hero moves from (nx,ny) to (x,y): dy<0 here means hero moves up.
                    float c = dy < 0 ? 1.7f : dy > 0 ? 0.8f : 1f;
                    if (dx != 0 && dy != 0) c *= 1.2f;
                    float nd = d + c + f.extra[ni] * 0.5f;
                    if (nd < f.dist[ni])
                    {
                        f.dist[ni] = nd;
                        heap.Push(ni, nd);
                    }
                }
            }
            return f;
        }

        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private static void Mark(bool[] arr, int w, int h, int x, int y, bool[] blocked = null)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            if (blocked != null && blocked[i]) return;
            arr[i] = true;
        }

        /// <summary>Feet cell index of a world point (clamped).</summary>
        public static int Cell(WorldSim s, float x, float y)
        {
            int cx = Math.Max(0, Math.Min(s.width - 1, (int)Math.Floor(x)));
            int cy = Math.Max(0, Math.Min(s.height - 1, (int)Math.Floor(y)));
            return cy * s.width + cx;
        }
    }

    /// <summary>Minimal binary min-heap of (index, priority).</summary>
    public sealed class BinaryHeap
    {
        private int[] _ids;
        private float[] _pri;
        public int Count { get; private set; }

        public BinaryHeap(int capacity)
        {
            _ids = new int[Math.Max(16, capacity)];
            _pri = new float[_ids.Length];
        }

        public void Clear() => Count = 0;

        public void Push(int id, float pri)
        {
            if (Count == _ids.Length)
            {
                Array.Resize(ref _ids, _ids.Length * 2);
                Array.Resize(ref _pri, _pri.Length * 2);
            }
            int i = Count++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (_pri[parent] <= pri) break;
                _ids[i] = _ids[parent];
                _pri[i] = _pri[parent];
                i = parent;
            }
            _ids[i] = id;
            _pri[i] = pri;
        }

        public void Pop(out int id, out float pri)
        {
            id = _ids[0];
            pri = _pri[0];
            int lastId = _ids[--Count];
            float lastPri = _pri[Count];
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1;
                if (l >= Count) break;
                int r = l + 1;
                int c = (r < Count && _pri[r] < _pri[l]) ? r : l;
                if (_pri[c] >= lastPri) break;
                _ids[i] = _ids[c];
                _pri[i] = _pri[c];
                i = c;
            }
            if (Count > 0)
            {
                _ids[i] = lastId;
                _pri[i] = lastPri;
            }
        }
    }
}
