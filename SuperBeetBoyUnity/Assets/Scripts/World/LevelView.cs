using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Renders a <see cref="WorldSim"/> level: tiles are batched into 16x16 chunk meshes (3 draw layers per chunk:
    /// terrain from the world sheet, blocks from the item sheet, flat-colour liquids/crystal/ice), only dirty chunks
    /// are rebuilt when the sim's tileVersion changes. Static props (springs, hooks, signs, checkpoints, gates,
    /// movers, decorations) use pooled SpriteRenderers.
    /// </summary>
    public class LevelView : MonoBehaviour
    {
        public const int Chunk = 16;

        private AssetRegistry _assets;
        private Material _worldMat, _itemMat, _flatMat;
        private Texture2D _flatTex;
        private int _worldIndex = -1;

        private WorldSim _sim;
        private int _w, _h, _cw, _ch;
        private Tile[] _snapshot;
        private int _lastTileVersion = -1;
        private bool[] _gateCell;

        private MeshFilter[] _terrain, _blocks, _flat;
        private readonly List<Vector3> _v = new List<Vector3>(4096);
        private readonly List<Vector2> _uv = new List<Vector2>(4096);
        private readonly List<Color32> _c = new List<Color32>(4096);
        private readonly List<int> _t = new List<int>(6144);

        private Transform _propRoot;
        private readonly List<SpriteRenderer> _props = new List<SpriteRenderer>(256);
        private int _propUsed;

        // dynamic props
        private SpriteRenderer[] _springSr = new SpriteRenderer[0];
        private SpriteRenderer[] _checkpointSr = new SpriteRenderer[0];
        private SpriteRenderer[] _checkpointGlow = new SpriteRenderer[0];
        private SpriteRenderer[] _gateSr = new SpriteRenderer[0];
        private SpriteRenderer[] _gateIcon = new SpriteRenderer[0];
        private SpriteRenderer[][] _moverSr = new SpriteRenderer[0][];
        private SpriteRenderer[] _hookSr = new SpriteRenderer[0];
        private readonly List<SpriteRenderer> _updraftMotes = new List<SpriteRenderer>(64);
        private readonly List<Vector2> _updraftCols = new List<Vector2>(16);

        public int ChunkCount => _terrain?.Length ?? 0;
        public int LastRebuildChunks { get; private set; }
        private bool[] _dirty;

        private static readonly Rect[] WorldUv = new Rect[18];
        private static readonly Rect[] ItemUv = new Rect[16];

        public void Initialize(AssetRegistry assets)
        {
            _assets = assets;
            Shader sh = Shader.Find("Sprites/Default");
            _worldMat = new Material(sh) { name = "LevelWorld" };
            _itemMat = new Material(sh) { name = "LevelItems" };
            _flatMat = new Material(sh) { name = "LevelFlat" };
            _flatTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            _flatTex.SetPixels32(px);
            _flatTex.Apply();
            _flatMat.mainTexture = _flatTex;

            Texture2D items = assets.GetItemSprites().Length > 0 ? assets.GetItemSprites()[0].texture : _flatTex;
            _itemMat.mainTexture = items;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    ItemUv[r * 4 + c] = CellUv(items, 4, 4, c, r, 2f);

            _propRoot = new GameObject("Props").transform;
            _propRoot.SetParent(transform, false);
        }

        private static Rect CellUv(Texture2D tex, int cols, int rows, int c, int r, float insetPx)
        {
            float cw = tex.width / (float)cols, ch = tex.height / (float)rows;
            float x = c * cw + insetPx, y = tex.height - (r + 1) * ch + insetPx;
            return new Rect(x / tex.width, y / tex.height, (cw - insetPx * 2f) / tex.width, (ch - insetPx * 2f) / tex.height);
        }

        // ------------------------------------------------------------------ build

        public void Build(WorldSim sim)
        {
            _sim = sim;
            if (_worldIndex != sim.info.index)
            {
                _worldIndex = sim.info.index;
                Sprite[] ws = _assets.GetWorldSprites(_worldIndex);
                Texture2D tex = ws.Length > 0 ? ws[0].texture : _flatTex;
                _worldMat.mainTexture = tex;
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 6; c++)
                        WorldUv[r * 6 + c] = CellUv(tex, 6, 3, c, r, 2f);
            }

            ClearChunks();
            _w = sim.width;
            _h = sim.height;
            _cw = (_w + Chunk - 1) / Chunk;
            _ch = (_h + Chunk - 1) / Chunk;
            int n = _cw * _ch;
            _terrain = new MeshFilter[n];
            _blocks = new MeshFilter[n];
            _flat = new MeshFilter[n];
            for (int i = 0; i < n; i++)
            {
                _terrain[i] = MakeLayer("T" + i, _worldMat, 0);
                _blocks[i] = MakeLayer("B" + i, _itemMat, 2);
                _flat[i] = MakeLayer("F" + i, _flatMat, 45);
            }

            _gateCell = new bool[_w * _h];
            for (int g = 0; g < sim.gateCount; g++)
            {
                GateState gs = sim.gates[g];
                for (int y = gs.y; y < gs.y + gs.h; y++)
                    if (gs.x >= 0 && gs.x < _w && y >= 0 && y < _h) _gateCell[y * _w + gs.x] = true;
            }

            _snapshot = (Tile[])sim.tiles.Clone();
            for (int i = 0; i < n; i++) RebuildChunk(i % _cw, i / _cw);
            _lastTileVersion = sim.tileVersion;

            BuildProps(sim);
        }

        private MeshFilter MakeLayer(string name, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mf.sharedMesh = new Mesh { name = name };
            mf.sharedMesh.MarkDynamic();
            return mf;
        }

        private void ClearChunks()
        {
            if (_terrain == null) return;
            foreach (MeshFilter[] arr in new[] { _terrain, _blocks, _flat })
                foreach (MeshFilter mf in arr)
                {
                    if (mf == null) continue;
                    Destroy(mf.sharedMesh);
                    Destroy(mf.gameObject);
                }
            _terrain = _blocks = _flat = null;
        }

        // ------------------------------------------------------------------ per frame

        private Vector2[] _prevMover = new Vector2[0];
        private WorldSim _prevSim;

        /// <summary>Snapshot moving-platform positions before a sim step (render interpolation).</summary>
        public void CapturePrev(WorldSim sim)
        {
            _prevSim = sim;
            if (_prevMover.Length < sim.moverCount) _prevMover = new Vector2[Mathf.Max(8, sim.moverCount)];
            for (int i = 0; i < sim.moverCount; i++) _prevMover[i] = new Vector2(sim.movers[i].x, sim.movers[i].y);
        }

        public void Sync(WorldSim sim, float time, float alpha = 1f)
        {
            if (sim != _sim) { Build(sim); }
            if (sim.tileVersion != _lastTileVersion)
            {
                _lastTileVersion = sim.tileVersion;
                if (_dirty == null || _dirty.Length != _cw * _ch) _dirty = new bool[_cw * _ch];
                bool[] dirty = _dirty;
                System.Array.Clear(dirty, 0, dirty.Length);
                Tile[] t = sim.tiles;
                for (int i = 0; i < t.Length; i++)
                {
                    if (t[i] == _snapshot[i]) continue;
                    _snapshot[i] = t[i];
                    int x = i % _w, y = i / _w;
                    // neighbours affect autotiling
                    MarkDirty(dirty, x, y);
                    MarkDirty(dirty, x - 1, y);
                    MarkDirty(dirty, x + 1, y);
                    MarkDirty(dirty, x, y - 1);
                }
                int rebuilt = 0;
                for (int i = 0; i < dirty.Length; i++)
                    if (dirty[i]) { RebuildChunk(i % _cw, i / _cw); rebuilt++; }
                LastRebuildChunks = rebuilt;
            }
            SyncProps(sim, time, alpha);
        }

        private void MarkDirty(bool[] dirty, int x, int y)
        {
            if (x < 0 || y < 0 || x >= _w || y >= _h) return;
            dirty[(y / Chunk) * _cw + x / Chunk] = true;
        }

        // ------------------------------------------------------------------ meshing

        private Tile T(int x, int y)
        {
            if (x < 0 || x >= _w) return Tile.Solid;
            if (y < 0) return Tile.Solid;
            if (y >= _h) return Tile.Empty;
            return _snapshot[y * _w + x];
        }

        private static bool Earth(Tile t) => t == Tile.Solid || t == Tile.CrackedRock;

        private void RebuildChunk(int cx, int cy)
        {
            int i = cy * _cw + cx;
            int x0 = cx * Chunk, y0 = cy * Chunk;
            int x1 = Mathf.Min(_w, x0 + Chunk), y1 = Mathf.Min(_h, y0 + Chunk);

            // terrain
            Begin();
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Tile t = T(x, y);
                    switch (t)
                    {
                        case Tile.Solid:
                        case Tile.CrackedRock:
                        {
                            int idx = 3;
                            if (!Earth(T(x, y + 1)) && !TileInfo.IsSolid(T(x, y + 1)))
                            {
                                bool l = Earth(T(x - 1, y)), r = Earth(T(x + 1, y));
                                idx = (!l && r) ? 0 : (l && !r) ? 2 : (!l && !r) ? 1 : 1;
                            }
                            Color32 col = t == Tile.CrackedRock ? new Color32(176, 132, 104, 255) : new Color32(255, 255, 255, 255);
                            if (idx == 3)
                            {
                                // subtle depth darkening
                                int depth = 0;
                                for (int k = 1; k <= 4 && Earth(T(x, y + k)); k++) depth++;
                                byte s = (byte)(255 - depth * 14);
                                col = new Color32((byte)(col.r * s / 255), (byte)(col.g * s / 255), (byte)(col.b * s / 255), 255);
                            }
                            Quad(x, y, 1f, 1f, WorldUv[idx], col);
                            break;
                        }
                        // the lattice/plank art sits mid-cell: shift the whole cell so its top edge is the walkable surface
                        case Tile.OneWay: Quad(x - 0.04f, y + 0.27f, 1.08f, 1f, WorldUv[8], White); break;
                        case Tile.Bridge: Quad(x - 0.04f, y + 0.42f, 1.08f, 1f, WorldUv[6], White); break;
                        case Tile.Spikes: Quad(x, y, 1f, 1f, WorldUv[9], White); break;
                        case Tile.Thorns: Quad(x - 0.05f, y, 1.1f, 1.05f, WorldUv[9], new Color32(120, 220, 110, 255)); break;
                        case Tile.QBlockBonus: Quad(x, y, 1f, 1f, WorldUv[10], White); break;
                    }
                }
            End(_terrain[i]);

            // blocks (item sheet)
            Begin();
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    switch (T(x, y))
                    {
                        case Tile.QBlock: Quad(x, y, 1f, 1f, ItemUv[(int)ItemIconIndex.QuestionBlock], White); break;
                        case Tile.QBlockHeart: Quad(x, y, 1f, 1f, ItemUv[(int)ItemIconIndex.QuestionBlock], new Color32(255, 200, 210, 255)); break;
                        case Tile.UsedBlock: Quad(x, y, 1f, 1f, ItemUv[(int)ItemIconIndex.QuestionBlock], new Color32(120, 105, 95, 255)); break;
                        case Tile.Brick: Quad(x, y, 1f, 1f, ItemUv[(int)ItemIconIndex.MossyBrick], White); break;
                        case Tile.Crumble: Quad(x, y, 1f, 1f, ItemUv[(int)ItemIconIndex.MossyBrick], new Color32(255, 186, 120, 255)); break;
                    }
                }
            End(_blocks[i]);

            // flat colour: liquids, ice, crystal, arena barrier, updraft haze
            Begin();
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Tile t = T(x, y);
                    switch (t)
                    {
                        case Tile.Water:
                        case Tile.DeepWater:
                        case Tile.Lava:
                        {
                            bool surface = T(x, y + 1) != t && !TileInfo.IsWater(T(x, y + 1)) && T(x, y + 1) != Tile.Lava;
                            Color32 body = t == Tile.Water ? new Color32(60, 150, 240, 92) : t == Tile.DeepWater ? new Color32(16, 52, 150, 150) : new Color32(255, 96, 24, 235);
                            Color32 top = t == Tile.Water ? new Color32(150, 220, 255, 150) : t == Tile.DeepWater ? new Color32(80, 140, 230, 190) : new Color32(255, 220, 90, 255);
                            if (surface)
                            {
                                Quad(x, y, 1f, 0.82f, Full, body);
                                Quad(x, y + 0.82f, 1f, 0.12f, Full, top);
                            }
                            else Quad(x, y, 1f, 1f, Full, body);
                            break;
                        }
                        case Tile.IceBlock:
                            Quad(x, y, 1f, 1f, Full, new Color32(120, 200, 245, 235));
                            Quad(x + 0.1f, y + 0.1f, 0.8f, 0.8f, Full, new Color32(205, 242, 255, 240));
                            Quad(x + 0.18f, y + 0.6f, 0.3f, 0.12f, Full, new Color32(255, 255, 255, 255));
                            break;
                        case Tile.Crystal:
                            Quad(x, y, 1f, 1f, Full, new Color32(120, 50, 190, 240));
                            Quad(x + 0.12f, y + 0.12f, 0.76f, 0.76f, Full, new Color32(200, 130, 255, 245));
                            Quad(x + 0.22f, y + 0.55f, 0.18f, 0.3f, Full, new Color32(255, 230, 255, 255));
                            break;
                        case Tile.GateDoor:
                            if (!_gateCell[y * _w + x])
                            {
                                Quad(x + 0.1f, y, 0.8f, 1f, Full, new Color32(190, 90, 255, 70));
                                Quad(x + 0.38f, y, 0.24f, 1f, Full, new Color32(255, 210, 255, 150));
                            }
                            break;
                        case Tile.Updraft:
                            Quad(x, y, 1f, 1f, Full, new Color32(220, 250, 255, 26));
                            break;
                    }
                }
            End(_flat[i]);
        }

        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Rect Full = new Rect(0.25f, 0.25f, 0.5f, 0.5f);

        private void Begin() { _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear(); }

        private void Quad(float x, float y, float w, float h, Rect uv, Color32 col)
        {
            int b = _v.Count;
            _v.Add(new Vector3(x, y, 0f));
            _v.Add(new Vector3(x + w, y, 0f));
            _v.Add(new Vector3(x + w, y + h, 0f));
            _v.Add(new Vector3(x, y + h, 0f));
            _uv.Add(new Vector2(uv.xMin, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMax));
            _uv.Add(new Vector2(uv.xMin, uv.yMax));
            _c.Add(col); _c.Add(col); _c.Add(col); _c.Add(col);
            _t.Add(b); _t.Add(b + 2); _t.Add(b + 1);
            _t.Add(b); _t.Add(b + 3); _t.Add(b + 2);
        }

        private void End(MeshFilter mf)
        {
            Mesh m = mf.sharedMesh;
            m.Clear();
            if (_v.Count == 0) { mf.gameObject.SetActive(false); return; }
            mf.gameObject.SetActive(true);
            m.SetVertices(_v);
            m.SetUVs(0, _uv);
            m.SetColors(_c);
            m.SetTriangles(_t, 0, true);
        }

        // ------------------------------------------------------------------ props

        private SpriteRenderer Prop(Sprite s, Vector2 pos, int order, float scale = 1f)
        {
            SpriteRenderer sr;
            if (_propUsed < _props.Count) sr = _props[_propUsed];
            else
            {
                GameObject go = new GameObject("Prop");
                go.transform.SetParent(_propRoot, false);
                sr = go.AddComponent<SpriteRenderer>();
                _props.Add(sr);
            }
            _propUsed++;
            sr.gameObject.SetActive(true);
            sr.sprite = s;
            sr.color = Color.white;
            sr.sortingOrder = order;
            sr.flipX = false;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.transform.localRotation = Quaternion.identity;
            return sr;
        }

        private void BuildProps(WorldSim sim)
        {
            for (int i = 0; i < _props.Count; i++) _props[i].gameObject.SetActive(false);
            _propUsed = 0;
            int wi = sim.info.index;
            Sprite[] ws = _assets.GetWorldSprites(wi);
            Sprite[] items = _assets.GetItemSprites();

            // Decorations on open ground (deterministic hash)
            for (int x = 2; x < _w - 2; x++)
            {
                uint hsh = (uint)(x * 73856093) ^ (uint)(wi * 19349663);
                hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                if (hsh % 100 > 16) continue;
                for (int y = _h - 2; y >= 1; y--)
                {
                    if (Earth(T(x, y - 1)) && T(x, y) == Tile.Empty && T(x, y + 1) == Tile.Empty && T(x - 1, y - 1) != Tile.Empty && T(x + 1, y - 1) != Tile.Empty)
                    {
                        int pi = 12 + (int)(hsh / 100 % 6);
                        if (pi == 14) pi = 15; // prop 2 doubles as the signpost
                        SpriteRenderer sr = Prop(ws[pi], new Vector2(x + 0.5f, y - 0.05f), -2, 0.62f);
                        sr.color = new Color(0.92f, 0.92f, 0.92f, 1f);
                        sr.flipX = (hsh & 1) == 1;
                        break;
                    }
                }
            }

            // Signs
            for (int i = 0; i < sim.signs.Length; i++)
                Prop(ws[14], new Vector2(sim.signs[i].x, sim.signs[i].y), 4, 0.8f);

            // Checkpoints
            _checkpointSr = new SpriteRenderer[sim.checkpoints.Length];
            _checkpointGlow = new SpriteRenderer[sim.checkpoints.Length];
            for (int i = 0; i < sim.checkpoints.Length; i++)
            {
                Vector2 c = new Vector2(sim.checkpoints[i].x, sim.checkpoints[i].y);
                _checkpointGlow[i] = Prop(_assets.SoftCircleSprite, c + new Vector2(0f, 0.9f), 3, 2.6f);
                _checkpointSr[i] = Prop(items[(int)ItemIconIndex.SaveCrystal], c + new Vector2(0f, 0.75f), 5, 1.0f);
            }

            // Springs
            _springSr = new SpriteRenderer[sim.springCount];
            for (int i = 0; i < sim.springCount; i++)
                _springSr[i] = Prop(ws[(int)WorldTileIndex.SpringPad], new Vector2(sim.springs[i].x, sim.springs[i].y), 6, 0.62f);

            // Vine hooks
            _hookSr = new SpriteRenderer[sim.hooks.Length];
            for (int i = 0; i < sim.hooks.Length; i++)
            {
                Vector2 h = new Vector2(sim.hooks[i].x, sim.hooks[i].y);
                SpriteRenderer ring = Prop(_assets.SoftCircleSprite, h, 6, 0.9f);
                ring.color = new Color(0.35f, 0.95f, 0.4f, 0.9f);
                SpriteRenderer core = Prop(_assets.SoftCircleSprite, h, 7, 0.45f);
                core.color = new Color(1f, 0.95f, 0.5f, 1f);
                _hookSr[i] = ring;
            }

            // Gates
            _gateSr = new SpriteRenderer[sim.gateCount];
            _gateIcon = new SpriteRenderer[sim.gateCount];
            for (int i = 0; i < sim.gateCount; i++)
            {
                GateState g = sim.gates[i];
                SpriteRenderer sr = Prop(ws[(int)WorldTileIndex.LockedGate], new Vector2(g.x + 0.5f, g.y), 8, 1f);
                float natH = sr.sprite.bounds.size.y, natW = sr.sprite.bounds.size.x;
                sr.transform.localScale = new Vector3(1.35f / natW, g.h / natH, 1f);
                sr.color = GateTint(g.type);
                _gateSr[i] = sr;
                Sprite icon = g.type == GateType.FinalCitadelGate ? items[(int)ItemIconIndex.RootKey]
                    : items[(int)WorldCatalog.RelicIcon(WorldCatalog.RequiredPowerForGate(g.type))];
                _gateIcon[i] = Prop(icon, new Vector2(g.x + 0.5f, g.y + g.h * 0.5f), 9, 0.75f);
            }

            // Moving platforms
            _moverSr = new SpriteRenderer[sim.moverCount][];
            for (int i = 0; i < sim.moverCount; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(sim.movers[i].w));
                _moverSr[i] = new SpriteRenderer[n];
                for (int k = 0; k < n; k++)
                {
                    SpriteRenderer sr = Prop(ws[(int)WorldTileIndex.SemiSolid], Vector2.zero, 6, 1f);
                    sr.color = new Color(1f, 0.95f, 0.85f, 1f);
                    _moverSr[i][k] = sr;
                }
            }

            // Updraft motes
            _updraftCols.Clear();
            for (int x = 0; x < _w; x++)
            {
                int lo = -1, hi = -1;
                for (int y = 0; y < _h; y++)
                    if (T(x, y) == Tile.Updraft) { if (lo < 0) lo = y; hi = y; }
                if (lo >= 0) _updraftCols.Add(new Vector2(x + 0.5f, lo + (hi - lo + 1) * 1000f));
            }
            foreach (SpriteRenderer m in _updraftMotes) m.gameObject.SetActive(false);
            int need = Mathf.Min(64, _updraftCols.Count * 4);
            while (_updraftMotes.Count < need)
            {
                GameObject go = new GameObject("Mote");
                go.transform.SetParent(_propRoot, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _assets.SoftCircleSprite;
                sr.sortingOrder = 44;
                _updraftMotes.Add(sr);
            }
            for (int i = 0; i < need; i++) _updraftMotes[i].gameObject.SetActive(true);
        }

        private static Color GateTint(GateType t)
        {
            switch (t)
            {
                case GateType.BriarGate: return new Color(0.55f, 1f, 0.55f);
                case GateType.IronRootGate: return new Color(1f, 0.78f, 0.5f);
                case GateType.FrozenGate: return new Color(0.7f, 0.9f, 1f);
                case GateType.CrystalGate: return new Color(1f, 0.6f, 0.85f);
                case GateType.FinalCitadelGate: return new Color(1f, 0.9f, 0.4f);
                default: return Color.white;
            }
        }

        private void SyncProps(WorldSim sim, float time, float alpha)
        {
            for (int i = 0; i < _springSr.Length && i < sim.springCount; i++)
            {
                float sq = sim.springs[i].squash > 0 ? 0.55f + 0.45f * (1f - sim.springs[i].squash / 12f) : 1f;
                _springSr[i].transform.localScale = new Vector3(0.62f * (2f - sq) * 0.5f + 0.31f, 0.62f * sq, 1f);
            }
            for (int i = 0; i < _checkpointSr.Length; i++)
            {
                bool active = sim.lastCheckpoint == i;
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3f + i);
                _checkpointGlow[i].color = active ? new Color(0.5f, 1f, 0.7f, 0.35f + 0.25f * pulse) : new Color(0.6f, 0.7f, 1f, 0.12f);
                _checkpointSr[i].transform.localPosition = new Vector3(sim.checkpoints[i].x, sim.checkpoints[i].y + 0.75f + Mathf.Sin(time * 2f + i) * 0.08f, 0f);
                _checkpointSr[i].color = active ? Color.white : new Color(0.7f, 0.7f, 0.8f, 1f);
            }
            for (int i = 0; i < _hookSr.Length; i++)
            {
                float s = 0.85f + Mathf.Sin(time * 4f + i) * 0.07f;
                _hookSr[i].transform.localScale = new Vector3(s, s, 1f);
            }
            for (int i = 0; i < _gateSr.Length && i < sim.gateCount; i++)
            {
                GateState g = sim.gates[i];
                float a = g.open ? 1f - g.openAnim / 40f : 1f;
                bool vis = a > 0.01f;
                _gateSr[i].gameObject.SetActive(vis);
                _gateIcon[i].gameObject.SetActive(vis);
                if (!vis) continue;
                Color c = GateTint(g.type);
                c.a = a;
                _gateSr[i].color = c;
                _gateIcon[i].color = new Color(1f, 1f, 1f, a);
                float hint = g.hintCooldown > 0 ? Mathf.Sin(time * 40f) * 0.06f : 0f;
                _gateSr[i].transform.localPosition = new Vector3(g.x + 0.5f + hint, g.y + (g.open ? g.openAnim / 40f * g.h : 0f), 0f);
                _gateIcon[i].transform.localPosition = new Vector3(g.x + 0.5f, g.y + g.h * 0.5f + Mathf.Sin(time * 2.5f) * 0.1f, 0f);
            }
            for (int i = 0; i < _moverSr.Length && i < sim.moverCount; i++)
            {
                MoverState m = sim.movers[i];
                SpriteRenderer[] parts = _moverSr[i];
                float mx = m.x, my = m.y;
                if (_prevSim == sim && alpha < 1f && i < _prevMover.Length)
                {
                    Vector2 pv = _prevMover[i];
                    if ((pv.x - mx) * (pv.x - mx) + (pv.y - my) * (pv.y - my) < 4f)
                    {
                        mx = Mathf.Lerp(pv.x, mx, alpha);
                        my = Mathf.Lerp(pv.y, my, alpha);
                    }
                }
                float left = mx - m.w * 0.5f;
                for (int k = 0; k < parts.Length; k++)
                    parts[k].transform.localPosition = new Vector3(left + k + 0.5f, my - 0.5f, 0f);
            }
            for (int i = 0; i < _updraftMotes.Count && _updraftCols.Count > 0; i++)
            {
                SpriteRenderer sr = _updraftMotes[i];
                if (!sr.gameObject.activeSelf) continue;
                Vector2 col = _updraftCols[i % _updraftCols.Count];
                float lo = col.y % 1000f, span = Mathf.Floor(col.y / 1000f);
                float ph = (time * 0.55f + i * 0.37f) % 1f;
                sr.transform.localPosition = new Vector3(col.x + Mathf.Sin(time * 3f + i) * 0.3f, lo + ph * span, 0f);
                sr.transform.localScale = new Vector3(0.22f, 0.5f, 1f);
                sr.color = new Color(0.9f, 1f, 1f, 0.55f * Mathf.Sin(ph * Mathf.PI));
            }
        }
    }
}
