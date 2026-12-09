using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Centralized zero-GC runtime sprite cache for all 58 HD native-RGBA asset sheets:
    /// 7 Hero 4x4 sheets, 1 Items 4x4 sheet, 30 Enemy 4x4 sheets, and 20 World 6x3 sheets.
    /// Slices each texture once with foot-anchored pivots and seamless tile insets.
    /// </summary>
    public class AssetRegistry
    {
        public static readonly string[] HeroResourceKeys =
        {
            "GameArt/Hero/super_beet_boy_base_16f",
            "GameArt/Hero/power_01_vine_whip",
            "GameArt/Hero/power_02_crimson_dash",
            "GameArt/Hero/power_03_chili_flame",
            "GameArt/Hero/power_04_dewdrop_bubble",
            "GameArt/Hero/power_05_acorn_drill",
            "GameArt/Hero/power_06_maple_cape"
        };

        public const string ItemsResourceKey = "GameArt/Items/items_powers_gates";

        public static readonly string[] EnemyResourceKeys =
        {
            "GameArt/Enemies/01_grumpy_turnip",
            "GameArt/Enemies/02_shell_radish",
            "GameArt/Enemies/03_snap_pea_hopper",
            "GameArt/Enemies/04_chomper_flytrap",
            "GameArt/Enemies/05_acorn_bomber",
            "GameArt/Enemies/06_cloud_dandelion",
            "GameArt/Enemies/07_spiky_artichoke",
            "GameArt/Enemies/08_ghost_onion",
            "GameArt/Enemies/09_lava_pepper",
            "GameArt/Enemies/10_frost_broccoli",
            "GameArt/Enemies/11_mushroom_bouncer",
            "GameArt/Enemies/12_honey_hornet",
            "GameArt/Enemies/13_cactus_bandit",
            "GameArt/Enemies/14_coral_crab",
            "GameArt/Enemies/15_puffer_melon",
            "GameArt/Enemies/16_clockwork_beetle",
            "GameArt/Enemies/17_crystal_bat",
            "GameArt/Enemies/18_slime_squash",
            "GameArt/Enemies/19_bone_carrot",
            "GameArt/Enemies/20_grimstone_gourd",
            "GameArt/Enemies/21_magi_eggplant",
            "GameArt/Enemies/22_charger_corn",
            "GameArt/Enemies/23_thunder_lemon",
            "GameArt/Enemies/24_shadow_truffle",
            "GameArt/Enemies/25_molten_mole",
            "GameArt/Enemies/26_sky_pelican",
            "GameArt/Enemies/27_candy_gummy_slime",
            "GameArt/Enemies/28_clock_ghost_lantern",
            "GameArt/Enemies/29_iron_rutabaga_knight",
            "GameArt/Enemies/30_star_sprout_mimic"
        };

        public static readonly string[] WorldResourceKeys =
        {
            "GameArt/Worlds/world_01_sunlit_garden",
            "GameArt/Worlds/world_02_root_burrow_caverns",
            "GameArt/Worlds/world_03_bramble_thicket",
            "GameArt/Worlds/world_04_fungal_grotto",
            "GameArt/Worlds/world_05_amber_honeycomb_hive",
            "GameArt/Worlds/world_06_sunkissed_dunes",
            "GameArt/Worlds/world_07_coral_tidepools",
            "GameArt/Worlds/world_08_sunken_greenhouse",
            "GameArt/Worlds/world_09_frostmint_peaks",
            "GameArt/Worlds/world_10_chili_caldera",
            "GameArt/Worlds/world_11_ooze_marsh",
            "GameArt/Worlds/world_12_pumpkin_manor",
            "GameArt/Worlds/world_13_clockwork_conservatory",
            "GameArt/Worlds/world_14_amethyst_mines",
            "GameArt/Worlds/world_15_autumn_canopy",
            "GameArt/Worlds/world_16_cloudtop_orchard",
            "GameArt/Worlds/world_17_storm_spire",
            "GameArt/Worlds/world_18_sugar_bakery_valley",
            "GameArt/Worlds/world_19_ancient_root_ruins",
            "GameArt/Worlds/world_20_starlight_citadel"
        };

        private static readonly HashSet<int> FlyingEnemyIndices = new HashSet<int>
        {
            5, 7, 11, 14, 16, 19, 20, 22, 25, 27, 29
        };

        private readonly Sprite[][] _heroSheets = new Sprite[7][];
        private Sprite[] _itemSprites;
        private readonly Sprite[][] _enemySheets = new Sprite[30][];
        private readonly Sprite[][] _worldSheets = new Sprite[20][];

        private Sprite _whiteSquareSprite;
        private Sprite _softCircleSprite;
        private Material _spriteMaterial;

        public Sprite WhiteSquareSprite => _whiteSquareSprite ??= BuildWhiteSquareSprite();
        public Sprite SoftCircleSprite => _softCircleSprite ??= BuildSoftCircleSprite();

        public Material SharedSpriteMaterial
        {
            get
            {
                if (_spriteMaterial == null)
                {
                    Shader shader = Shader.Find("Sprites/Default");
                    _spriteMaterial = new Material(shader);
                }
                return _spriteMaterial;
            }
        }

        private Material _flashMaterial;

        /// <summary>Material that draws a sprite as a solid silhouette in its vertex colour (hit flashes).</summary>
        public Material FlashMaterial
        {
            get
            {
                if (_flashMaterial == null)
                {
                    Shader shader = Resources.Load<Shader>("Shaders/SpriteFlash");
                    if (shader == null) shader = Shader.Find("GUI/Text Shader");
                    _flashMaterial = shader != null ? new Material(shader) : SharedSpriteMaterial;
                }
                return _flashMaterial;
            }
        }

        public bool IsEnemyFlying(int enemyIndex) => FlyingEnemyIndices.Contains(enemyIndex);

        public void PreloadCore()
        {
            for (int i = 0; i < HeroResourceKeys.Length; i++)
                GetHeroSprites((PowerType)i);
            GetItemSprites();
            _ = WhiteSquareSprite;
            _ = SoftCircleSprite;
            _ = FlashMaterial;
        }

        public Sprite[] GetHeroSprites(PowerType power)
        {
            int idx = Mathf.Clamp((int)power, 0, HeroResourceKeys.Length - 1);
            if (_heroSheets[idx] != null) return _heroSheets[idx];

            Texture2D tex = Resources.Load<Texture2D>(HeroResourceKeys[idx]);
            if (tex == null)
            {
                Debug.LogError($"[AssetRegistry] Missing hero texture: {HeroResourceKeys[idx]}");
                return Array.Empty<Sprite>();
            }
            // Foot-anchored pivot (8px bottom pad in 256px cell => 0.03125f), PPU=160 => hero ~1.55 units tall
            _heroSheets[idx] = SliceGridTopDown(tex, 4, 4, 160f, new Vector2(0.5f, 0.03125f), 0f);
            return _heroSheets[idx];
        }

        public Sprite[] GetItemSprites()
        {
            if (_itemSprites != null) return _itemSprites;
            Texture2D tex = Resources.Load<Texture2D>(ItemsResourceKey);
            if (tex == null)
            {
                Debug.LogError($"[AssetRegistry] Missing items texture: {ItemsResourceKey}");
                return Array.Empty<Sprite>();
            }
            _itemSprites = SliceGridTopDown(tex, 4, 4, 240f, new Vector2(0.5f, 0.5f), 0f);
            return _itemSprites;
        }

        public Sprite GetItemSprite(ItemIconIndex icon)
        {
            Sprite[] arr = GetItemSprites();
            int idx = (int)icon;
            return (idx >= 0 && idx < arr.Length) ? arr[idx] : WhiteSquareSprite;
        }

        public Sprite[] GetEnemySprites(int enemyIndex)
        {
            int idx = Mathf.Clamp(enemyIndex, 0, EnemyResourceKeys.Length - 1);
            if (_enemySheets[idx] != null) return _enemySheets[idx];

            Texture2D tex = Resources.Load<Texture2D>(EnemyResourceKeys[idx]);
            if (tex == null)
            {
                Debug.LogError($"[AssetRegistry] Missing enemy texture: {EnemyResourceKeys[idx]}");
                return Array.Empty<Sprite>();
            }
            bool flying = IsEnemyFlying(idx);
            Vector2 pivot = flying ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.03125f);
            _enemySheets[idx] = SliceGridTopDown(tex, 4, 4, 165f, pivot, 0f);
            return _enemySheets[idx];
        }

        public Sprite[] GetWorldSprites(int worldIndex)
        {
            int idx = Mathf.Clamp(worldIndex, 0, WorldResourceKeys.Length - 1);
            if (_worldSheets[idx] != null) return _worldSheets[idx];

            Texture2D tex = Resources.Load<Texture2D>(WorldResourceKeys[idx]);
            if (tex == null)
            {
                Debug.LogError($"[AssetRegistry] Missing world texture: {WorldResourceKeys[idx]}");
                return Array.Empty<Sprite>();
            }
            _worldSheets[idx] = SliceWorldSheet(tex);
            return _worldSheets[idx];
        }

        public Sprite GetWorldTile(int worldIndex, WorldTileIndex tile)
        {
            Sprite[] arr = GetWorldSprites(worldIndex);
            int i = (int)tile;
            return (i >= 0 && i < arr.Length) ? arr[i] : WhiteSquareSprite;
        }

        private static Sprite[] SliceGridTopDown(Texture2D tex, int cols, int rows, float ppu, Vector2 pivot, float insetPx)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float cw = tex.width / (float)cols;
            float ch = tex.height / (float)rows;
            Sprite[] sprites = new Sprite[cols * rows];

            for (int r = 0; r < rows; r++)
            {
                // Top-down row ordering: row 0 = top of image
                float y = tex.height - (r + 1) * ch;
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cw;
                    Rect rect = new Rect(x + insetPx, y + insetPx, cw - insetPx * 2f, ch - insetPx * 2f);
                    Sprite sp = Sprite.Create(tex, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
                    sp.name = $"{tex.name}_r{r}_c{c}";
                    sprites[r * cols + c] = sp;
                }
            }
            return sprites;
        }

        private static Sprite[] SliceWorldSheet(Texture2D tex)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            const int cols = 6;
            const int rows = 3;
            float cw = tex.width / (float)cols;   // 256
            float ch = tex.height / (float)rows;  // 256
            Sprite[] sprites = new Sprite[cols * rows];

            for (int r = 0; r < rows; r++)
            {
                float y = tex.height - (r + 1) * ch;
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cw;
                    int idx = r * cols + c;

                    // Ground tiles (0..3) and slope (5): 1.5px inset & matching PPU so 1.0x1.0 tiles butt seamlessly with zero hairline!
                    if (r == 0 && (c <= 3 || c == 5))
                    {
                        float inset = 1.5f;
                        Rect rect = new Rect(x + inset, y + inset, cw - inset * 2f, ch - inset * 2f);
                        float exactPpu = cw - inset * 2f; // exactly 1.0 world unit wide & tall!
                        Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), exactPpu, 0, SpriteMeshType.FullRect);
                        sp.name = $"{tex.name}_tile_{idx}";
                        sprites[idx] = sp;
                    }
                    else if (r == 1 && (c == 0 || c == 2 || c == 4))
                    {
                        // Bridge, semi-solid platform, secret block: centered pivot, 1.0 unit scale
                        Rect rect = new Rect(x + 1f, y + 1f, cw - 2f, ch - 2f);
                        Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), cw - 2f, 0, SpriteMeshType.FullRect);
                        sp.name = $"{tex.name}_tile_{idx}";
                        sprites[idx] = sp;
                    }
                    else
                    {
                        // Floating island, spring pad, spikes, locked gate, and all Row 2 props: bottom-center anchored!
                        Rect rect = new Rect(x + 1f, y + 1f, cw - 2f, ch - 2f);
                        float ppu = (r == 1 && c == 5) ? 95f : (r == 2 ? 125f : 185f);
                        Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.01f), ppu, 0, SpriteMeshType.FullRect);
                        sp.name = $"{tex.name}_prop_{idx}";
                        sprites[idx] = sp;
                    }
                }
            }
            return sprites;
        }

        private static Sprite BuildWhiteSquareSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite BuildSoftCircleSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// Loads every sheet <paramref name="world"/> needs up front (so nothing hitches mid-level) and releases the
        /// world and enemy sheets it does not use. Hero, item and procedural sprites always stay resident.
        /// Returns the number of sheets released.
        /// </summary>
        public int FocusWorld(WorldSim world)
        {
            bool[] keepEnemy = new bool[_enemySheets.Length];
            keepEnemy[1] = true; // kicked shells use the shell-radish frames
            for (int i = 0; i < world.enemyCount; i++)
            {
                int d = world.enemies[i].def;
                if (d >= 0 && d < keepEnemy.Length) keepEnemy[d] = true;
            }
            if (world.hasBoss && world.boss.sprite >= 0 && world.boss.sprite < keepEnemy.Length) keepEnemy[world.boss.sprite] = true;

            int released = 0;
            for (int i = 0; i < _enemySheets.Length; i++)
            {
                if (keepEnemy[i]) GetEnemySprites(i);
                else if (_enemySheets[i] != null) { ReleaseSheet(_enemySheets[i]); _enemySheets[i] = null; released++; }
            }
            int wi = world.info.index;
            for (int i = 0; i < _worldSheets.Length; i++)
            {
                if (i == wi) GetWorldSprites(i);
                else if (_worldSheets[i] != null) { ReleaseSheet(_worldSheets[i]); _worldSheets[i] = null; released++; }
            }
            return released;
        }

        /// <summary>Number of sheet textures currently resident (for the perf HUD / benchmarks).</summary>
        public int ResidentSheetCount
        {
            get
            {
                int n = 1; // items
                foreach (Sprite[] s in _heroSheets) if (s != null) n++;
                foreach (Sprite[] s in _enemySheets) if (s != null) n++;
                foreach (Sprite[] s in _worldSheets) if (s != null) n++;
                return n;
            }
        }

        private static void ReleaseSheet(Sprite[] sheet)
        {
            if (sheet == null || sheet.Length == 0) return;
            Texture2D tex = sheet[0] != null ? sheet[0].texture : null;
            foreach (Sprite s in sheet) if (s != null) UnityEngine.Object.Destroy(s);
            if (tex != null) Resources.UnloadAsset(tex);
        }

        public static int TotalExpectedAssets =>
            HeroResourceKeys.Length + 1 + EnemyResourceKeys.Length + WorldResourceKeys.Length;
    }
}
