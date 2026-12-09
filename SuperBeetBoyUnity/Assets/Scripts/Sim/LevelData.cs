using System;
using System.Collections.Generic;
using System.Globalization;

namespace SuperBeetBoy
{
    public enum SpawnKind
    {
        EntryWest,
        EntryEast,
        Coin,
        Gem,
        Heart,
        Medallion,
        Relic,
        Key,
        Spring,
        Checkpoint,
        Sign,
        Hook,
        MoverH,
        MoverV,
        Enemy,
        Boss,
        Gate
    }

    public struct LevelSpawn
    {
        public SpawnKind kind;
        public int x;
        public int y;
        public int a;  // enemy index / gate type / sign index
        public int b;  // gate height
    }

    /// <summary>
    /// Parsed handcrafted level. ASCII rows are authored top-to-bottom; y = 0 is the bottom row.
    ///
    /// Legend
    ///   .  empty          #  ground           =  semi-solid       -  bridge
    ///   ^  spikes         ~  water            w  deep water (Aqua) L  lava
    ///   ?  coin block     H  heart block      U  bonus block      B  brick
    ///   r  cracked rock (Drill)  i  ice (Chili)  c  crystal (Dash)  t  thorns (Whip)  x  crumble
    ///   |  updraft (Cape) O  vine hook (Whip) S  spring           @  checkpoint
    ///   !  signpost       o  coin             g  gem              *  heart berry
    ///   M  medallion      $  world relic      k  root key         m / n  moving platform (horiz / vert)
    ///   P  entry from west  Q  entry from east  Z  boss  [ ]  boss arena bounds
    ///   1-9 enemy slot (mapped by "enemies:" header)
    ///   V R F Y K  gate doors (vertical run): Whip / Drill / Chili / Dash / Root Key
    /// </summary>
    public sealed class LevelData
    {
        public string id;
        public string name;
        public int width;
        public int height;
        public Tile[] tiles;
        public readonly List<LevelSpawn> spawns = new List<LevelSpawn>();
        public readonly List<string> signs = new List<string>();
        public readonly List<string> errors = new List<string>();
        public int arenaMinX = -1;
        public int arenaMaxX = -1;
        public int[] enemyMap = new int[10];
        public float parTimeSeconds = 120f;

        public Tile Get(int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return Tile.Empty;
            return tiles[y * width + x];
        }

        public bool TryFind(SpawnKind kind, out LevelSpawn s)
        {
            for (int i = 0; i < spawns.Count; i++)
            {
                if (spawns[i].kind == kind) { s = spawns[i]; return true; }
            }
            s = default;
            return false;
        }

        public int Count(SpawnKind kind)
        {
            int n = 0;
            for (int i = 0; i < spawns.Count; i++) if (spawns[i].kind == kind) n++;
            return n;
        }
    }

    public static class LevelParser
    {
        public static LevelData Parse(string text, string id)
        {
            LevelData lv = new LevelData { id = id, name = id };
            for (int i = 0; i < lv.enemyMap.Length; i++) lv.enemyMap[i] = 0;

            string[] lines = text.Replace("\r", "").Split('\n');
            int sep = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim() == "---") { sep = i; break; }
            }
            if (sep < 0)
            {
                lv.errors.Add("missing '---' separator between header and map");
                sep = -1;
            }

            for (int i = 0; i < sep; i++)
            {
                string l = lines[i].Trim();
                if (l.Length == 0 || l.StartsWith("//")) continue;
                int colon = l.IndexOf(':');
                if (colon < 0) continue;
                string key = l.Substring(0, colon).Trim().ToLowerInvariant();
                string val = l.Substring(colon + 1).Trim();
                switch (key)
                {
                    case "name": lv.name = val; break;
                    case "sign": lv.signs.Add(val); break;
                    case "par": float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out lv.parTimeSeconds); break;
                    case "enemies":
                        foreach (string pair in val.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string[] kv = pair.Split('=');
                            if (kv.Length == 2 && int.TryParse(kv[0], out int slot) && int.TryParse(kv[1], out int eIdx)
                                && slot >= 1 && slot <= 9 && eIdx >= 0 && eIdx < WorldCatalog.Enemies.Length)
                                lv.enemyMap[slot] = eIdx;
                            else
                                lv.errors.Add($"bad enemy mapping '{pair}'");
                        }
                        break;
                }
            }

            List<string> rows = new List<string>();
            for (int i = sep + 1; i < lines.Length; i++)
            {
                string l = lines[i];
                if (l.StartsWith("//")) continue;
                rows.Add(l.TrimEnd());
            }
            // Trim trailing blank rows
            while (rows.Count > 0 && rows[rows.Count - 1].Length == 0) rows.RemoveAt(rows.Count - 1);
            while (rows.Count > 0 && rows[0].Length == 0) rows.RemoveAt(0);

            int h = rows.Count;
            int w = 0;
            foreach (string r in rows) w = Math.Max(w, r.Length);
            lv.width = w;
            lv.height = h;
            lv.tiles = new Tile[w * h];
            if (w == 0 || h == 0)
            {
                lv.errors.Add("empty map");
                return lv;
            }

            char At(int x, int y)
            {
                if (y < 0 || y >= h || x < 0) return '.';
                string row = rows[h - 1 - y];
                return x < row.Length ? row[x] : '.';
            }

            int signCounter = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char ch = At(x, y);
                    Tile t = Tile.Empty;
                    switch (ch)
                    {
                        case '.': case ' ': break;
                        case '#': t = Tile.Solid; break;
                        case '=': t = Tile.OneWay; break;
                        case '-': t = Tile.Bridge; break;
                        case '^': t = Tile.Spikes; break;
                        case '~': t = Tile.Water; break;
                        case 'w': t = Tile.DeepWater; break;
                        case 'L': t = Tile.Lava; break;
                        case '?': t = Tile.QBlock; break;
                        case 'H': t = Tile.QBlockHeart; break;
                        case 'U': t = Tile.QBlockBonus; break;
                        case 'B': t = Tile.Brick; break;
                        case 'r': t = Tile.CrackedRock; break;
                        case 'i': t = Tile.IceBlock; break;
                        case 'c': t = Tile.Crystal; break;
                        case 'x': t = Tile.Crumble; break;
                        case 't': t = Tile.Thorns; break;
                        case '|': t = Tile.Updraft; break;
                        case 'P': Add(lv, SpawnKind.EntryWest, x, y); break;
                        case 'Q': Add(lv, SpawnKind.EntryEast, x, y); break;
                        case 'o': Add(lv, SpawnKind.Coin, x, y); t = WaterUnder(At, x, y); break;
                        case 'g': Add(lv, SpawnKind.Gem, x, y); t = WaterUnder(At, x, y); break;
                        case '*': Add(lv, SpawnKind.Heart, x, y); t = WaterUnder(At, x, y); break;
                        case 'M': Add(lv, SpawnKind.Medallion, x, y); t = WaterUnder(At, x, y); break;
                        case '$': Add(lv, SpawnKind.Relic, x, y); break;
                        case 'k': Add(lv, SpawnKind.Key, x, y); break;
                        case 'S': Add(lv, SpawnKind.Spring, x, y); break;
                        case '@': Add(lv, SpawnKind.Checkpoint, x, y); break;
                        case '!': Add(lv, SpawnKind.Sign, x, y, signCounter++); break;
                        case 'O': Add(lv, SpawnKind.Hook, x, y); break;
                        case 'm': Add(lv, SpawnKind.MoverH, x, y); break;
                        case 'n': Add(lv, SpawnKind.MoverV, x, y); break;
                        case 'Z': Add(lv, SpawnKind.Boss, x, y); break;
                        case '[': lv.arenaMinX = x; break;
                        case ']': lv.arenaMaxX = x; break;
                        case 'V': case 'R': case 'F': case 'Y': case 'K':
                        {
                            t = Tile.GateDoor;
                            if (At(x, y - 1) != ch)
                            {
                                int run = 1;
                                while (At(x, y + run) == ch) run++;
                                GateType gt = ch == 'V' ? GateType.BriarGate
                                    : ch == 'R' ? GateType.IronRootGate
                                    : ch == 'F' ? GateType.FrozenGate
                                    : ch == 'Y' ? GateType.CrystalGate
                                    : GateType.FinalCitadelGate;
                                Add(lv, SpawnKind.Gate, x, y, (int)gt, run);
                            }
                            break;
                        }
                        default:
                            if (ch >= '1' && ch <= '9')
                            {
                                Add(lv, SpawnKind.Enemy, x, y, lv.enemyMap[ch - '0']);
                                t = WaterUnder(At, x, y);
                            }
                            else
                            {
                                lv.errors.Add($"unknown char '{ch}' at x={x} y={y}");
                            }
                            break;
                    }
                    lv.tiles[y * w + x] = t;
                }
            }

            if (!lv.TryFind(SpawnKind.EntryWest, out _)) lv.errors.Add("no 'P' west entry");
            if (signCounter > lv.signs.Count)
            {
                for (int i = lv.signs.Count; i < signCounter; i++) lv.signs.Add("...");
            }
            return lv;
        }

        /// <summary>Items drawn inside a water body keep the water underneath them.</summary>
        private static Tile WaterUnder(Func<int, int, char> at, int x, int y)
        {
            char l = at(x - 1, y), r = at(x + 1, y), u = at(x, y + 1), d = at(x, y - 1);
            int water = 0, deep = 0;
            foreach (char c in new[] { l, r, u, d })
            {
                if (c == '~') water++;
                else if (c == 'w') deep++;
            }
            if (deep >= 2) return Tile.DeepWater;
            if (water + deep >= 2) return Tile.Water;
            return Tile.Empty;
        }

        private static void Add(LevelData lv, SpawnKind k, int x, int y, int a = 0, int b = 0)
        {
            lv.spawns.Add(new LevelSpawn { kind = k, x = x, y = y, a = a, b = b });
        }
    }
}
