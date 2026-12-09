using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    public struct BuiltWorldResult
    {
        public GameObject root;
        public Vector2 westSpawn;
        public Vector2 eastSpawn;
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;
        public int staticColliderCount;
        public int spawnedEnemyCount;
        public FinalBossController boss;
    }

    /// <summary>
    /// Builds each of the 20 handcrafted Metroidvania Worlds using its dedicated 18-asset HD sheet,
    /// performance-optimized merged horizontal tile colliders, biome props, interactive ?-blocks,
    /// spring pads, vine grapple hooks, wind updrafts, Metroidvania locked gates, power relics,
    /// Starlight Medallions, Save Shrines, Warp Pipes, and all 30 unique home enemies!
    /// </summary>
    public class WorldBuilder
    {
        private readonly AssetRegistry _assets;
        private const int WorldWidth = 76;
        private const int MaxHeight = 20;

        public WorldBuilder(AssetRegistry assets)
        {
            _assets = assets;
        }

        public BuiltWorldResult BuildWorld(WorldDefinition world, SaveData save)
        {
            GameObject root = new GameObject($"World_{world.worldNumber:00}_{world.name}");
            bool[,] solidGrid = new bool[WorldWidth, MaxHeight];
            int[] groundTopY = new int[WorldWidth];

            // 1. Handcraft varied, fun, playable terrain height profile per world!
            BuildTerrainProfile(world, solidGrid, groundTopY);

            // 2. Render seamless modular ground tiles (extend deep fill 3 rows underground so bottom of camera is always solid earth!)
            Transform tileParent = new GameObject("Tiles").transform;
            tileParent.SetParent(root.transform, false);

            Sprite spTopL = _assets.GetWorldTile(world.index, WorldTileIndex.TopLeft);
            Sprite spTopC = _assets.GetWorldTile(world.index, WorldTileIndex.TopCenter);
            Sprite spTopR = _assets.GetWorldTile(world.index, WorldTileIndex.TopRight);
            Sprite spFill = _assets.GetWorldTile(world.index, WorldTileIndex.DeepFill);

            for (int x = 0; x < WorldWidth; x++)
            {
                // Underground skirt tiles (y = -2, -1) whenever column has ground (never under chasm pits!)
                if (solidGrid[x, 0])
                {
                    for (int uy = -2; uy <= -1; uy++)
                    {
                        GameObject ut = new GameObject($"U_{x}_{uy}");
                        ut.transform.SetParent(tileParent, false);
                        ut.transform.position = new Vector3(x + 0.5f, uy + 0.5f, 0f);
                        SpriteRenderer usr = ut.AddComponent<SpriteRenderer>();
                        usr.sprite = spFill;
                        usr.sortingOrder = 0;
                    }
                }
                for (int y = 0; y < MaxHeight; y++)
                {
                    if (!solidGrid[x, y]) continue;
                    bool above = (y + 1 < MaxHeight) && solidGrid[x, y + 1];
                    bool left = (x - 1 >= 0) && solidGrid[x - 1, y];
                    bool right = (x + 1 < WorldWidth) && solidGrid[x + 1, y];

                    Sprite tileSp;
                    if (!above)
                    {
                        if (!left && right) tileSp = spTopL;
                        else if (left && !right) tileSp = spTopR;
                        else tileSp = spTopC;
                    }
                    else
                    {
                        tileSp = spFill;
                    }

                    GameObject t = new GameObject($"T_{x}_{y}");
                    t.transform.SetParent(tileParent, false);
                    t.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = tileSp;
                    sr.sortingOrder = 0;
                }
            }

            // 3. Merge adjacent solid ground tiles into horizontal BoxCollider2D strips (massive physics perf win!)
            int colliderCount = BuildMergedColliders(root.transform, solidGrid);

            // 3b. Add walkable 45-degree slopes at single-step height transitions using each world's Slope45 tile!
            colliderCount += PlaceWalkableSlopes(tileParent, world, solidGrid, groundTopY);

            // 4. Add boundary walls on left/right edges so player never walks off-map unintentionally
            AddEdgeWall(root.transform, -0.5f, 10f, 1f, 24f);
            AddEdgeWall(root.transform, WorldWidth + 0.5f, 10f, 1f, 24f);
            colliderCount += 2;

            // 5. Place world-specific bridges, floating islands, semi-solid platforms, springs, hooks & updrafts
            int extraColliders = PlacePlatformsAndTraversal(root.transform, world, groundTopY);
            colliderCount += extraColliders;

            // 6. Place environmental biome props (smiling hills, flora, signposts, landmarks)
            PlaceBiomeProps(root.transform, world, groundTopY);

            // 7. Place ?-Blocks, Breakable Bricks, Coins, Gems, Heart Berry, Save Shrine & Story Signpost
            PlaceBlocksAndPickups(root.transform, world, save, groundTopY);

            // 8. Place World's Starlight Medallion (1 in every world = 20 total!) & Power Relic / Root Key!
            PlaceProgressionObjectives(root.transform, world, save, groundTopY);

            // 9. Place Metroidvania Locked Gates & West / East / Secret Warp Portals
            PlaceGatesAndPortals(root.transform, world, save, groundTopY);

            // 10. Spawn World's Home Enemies (covers 30/30 unique enemies across Worlds 1..20!) & Final Boss in W20
            int enemiesSpawned = SpawnWorldEnemies(root.transform, world, groundTopY);
            FinalBossController boss = null;
            if (world.hasBossArena && !save.bossDefeated)
            {
                GameObject bossGo = new GameObject("FinalBoss");
                bossGo.transform.SetParent(root.transform, false);
                boss = bossGo.AddComponent<FinalBossController>();
                boss.Initialize(_assets, new Vector2(WorldWidth - 15f, groundTopY[WorldWidth - 15] + 1f));
            }

            Vector2 westSpawn = new Vector2(4.0f, groundTopY[4] + 1.15f);
            Vector2 eastSpawn = new Vector2(WorldWidth - 5.5f, groundTopY[WorldWidth - 6] + 1.15f);

            return new BuiltWorldResult
            {
                root = root,
                westSpawn = westSpawn,
                eastSpawn = eastSpawn,
                minX = 0f,
                maxX = WorldWidth,
                minY = -0.5f,
                maxY = 20f,
                staticColliderCount = colliderCount,
                spawnedEnemyCount = enemiesSpawned,
                boss = boss
            };
        }

        private static void BuildTerrainProfile(WorldDefinition world, bool[,] solid, int[] topY)
        {
            int seed = world.layoutSeed;
            int h = 2;
            for (int x = 0; x < WorldWidth; x++)
            {
                // Safe flat landing zones on far west (0..9) and far east (boss/exit zone)
                if (x < 10)
                {
                    h = 2;
                }
                else if (x >= WorldWidth - 22 && world.hasBossArena)
                {
                    // Flat dramatic Starlight Citadel Throne Arena!
                    h = 2;
                }
                else if (x >= WorldWidth - 10)
                {
                    h = 3;
                }
                else
                {
                    // Controlled exciting chasm gaps (max 3 tiles wide — always jumpable with crisp margin!)
                    bool isGap = !world.isUnderwater && ((x == 22 || x == 23) || (x == 44 || x == 45 || x == 46));
                    if (isGap)
                    {
                        topY[x] = 0;
                        continue;
                    }

                    // Rhythmic Nintendo-style plateau elevation steps (never more than +2 step up!)
                    int seg = x / 8;
                    int pattern = ((seg * 3 + seed) % 4);
                    int targetH = pattern switch
                    {
                        0 => 2,
                        1 => 3,
                        2 => 4,
                        _ => 2
                    };
                    if (targetH > h + 2) targetH = h + 2;
                    h = targetH;
                }

                topY[x] = h;
                for (int y = 0; y <= h; y++)
                    solid[x, y] = true;
            }
        }

        private static int BuildMergedColliders(Transform parent, bool[,] solid)
        {
            GameObject colRoot = new GameObject("MergedGroundColliders");
            colRoot.transform.SetParent(parent, false);
            int count = 0;

            for (int y = 0; y < MaxHeight; y++)
            {
                int runStart = -1;
                for (int x = 0; x <= WorldWidth; x++)
                {
                    bool filled = x < WorldWidth && solid[x, y];
                    if (filled && runStart < 0)
                    {
                        runStart = x;
                    }
                    else if (!filled && runStart >= 0)
                    {
                        int len = x - runStart;
                        BoxCollider2D bc = colRoot.AddComponent<BoxCollider2D>();
                        bc.offset = new Vector2(runStart + len * 0.5f, y + 0.5f);
                        bc.size = new Vector2(len, 1.0f);
                        count++;
                        runStart = -1;
                    }
                }
            }
            return count;
        }

        private int PlaceWalkableSlopes(Transform parent, WorldDefinition world, bool[,] solid, int[] topY)
        {
            Sprite spSlope = _assets.GetWorldTile(world.index, WorldTileIndex.Slope45);
            int placed = 0;
            for (int x = 10; x < WorldWidth - 11; x++)
            {
                // Up-right 1-tile step: solid[x, topY[x]] rises to topY[x+1] == topY[x] + 1
                if (topY[x] > 0 && topY[x + 1] == topY[x] + 1 && topY[x - 1] == topY[x])
                {
                    int sy = topY[x] + 1;
                    GameObject sl = new GameObject($"Slope_{x}_{sy}");
                    sl.transform.SetParent(parent, false);
                    sl.transform.position = new Vector3(x + 0.5f, sy + 0.5f, 0f);
                    SpriteRenderer sr = sl.AddComponent<SpriteRenderer>();
                    sr.sprite = spSlope;
                    sr.sortingOrder = 1;
                    PolygonCollider2D pc = sl.AddComponent<PolygonCollider2D>();
                    pc.SetPath(0, new[]
                    {
                        new Vector2(-0.5f, -0.5f),
                        new Vector2(0.5f, -0.5f),
                        new Vector2(0.5f, 0.5f)
                    });
                    placed++;
                }
            }
            return placed;
        }

        private static void AddEdgeWall(Transform parent, float x, float y, float w, float h)
        {
            GameObject wall = new GameObject("EdgeWall");
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(x, y, 0f);
            BoxCollider2D bc = wall.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, h);
        }

        private int PlacePlatformsAndTraversal(Transform parent, WorldDefinition world, int[] topY)
        {
            Transform trParent = new GameObject("Traversal").transform;
            trParent.SetParent(parent, false);
            int colCount = 0;

            Sprite spBridge = _assets.GetWorldTile(world.index, WorldTileIndex.Bridge);
            Sprite spSemi = _assets.GetWorldTile(world.index, WorldTileIndex.SemiSolid);
            Sprite spIsland = _assets.GetWorldTile(world.index, WorldTileIndex.FloatingIsland);
            Sprite spSpring = _assets.GetWorldTile(world.index, WorldTileIndex.SpringPad);
            Sprite spSpike = _assets.GetWorldTile(world.index, WorldTileIndex.HazardSpikes);

            // Bridge across gap 1 (x=22..23)
            if (!world.isUnderwater)
            {
                for (int bx = 22; bx <= 23; bx++)
                {
                    CreateOneWayPlatform(trParent, $"Bridge_{bx}", spBridge, new Vector2(bx + 0.5f, 2.7f), 1.0f, 0.35f);
                    colCount++;
                }
            }

            // Elevated platforming route cleanly spaced away from ?-blocks & shortcut gates!
            int[] platXs = { 12, 27, 34, 42, 49, 57 };
            for (int i = 0; i < platXs.Length; i++)
            {
                int px = platXs[i];
                if (world.hasBossArena && px > WorldWidth - 24) continue;
                float py = Mathf.Max(topY[px], 2) + 3.8f + (i % 2) * 1.4f;
                int span = (i % 2 == 0) ? 3 : 2;
                for (int s = 0; s < span; s++)
                {
                    CreateOneWayPlatform(trParent, $"Plat_{px}_{s}", (i % 3 == 0) ? spIsland : spSemi, new Vector2(px + s + 0.5f, py), 1.0f, 0.38f);
                    colCount++;
                }
            }

            // Spring pads (Super Mario World bouncy joy!)
            int[] springXs = { 11, 33, 52 };
            for (int i = 0; i < springXs.Length; i++)
            {
                int sx = springXs[i];
                if (world.hasBossArena && sx > WorldWidth - 24) continue;
                float sy = Mathf.Max(topY[sx], 2) + 1.0f;
                GameObject sp = new GameObject($"Spring_{sx}");
                sp.transform.SetParent(trParent, false);
                sp.transform.position = new Vector3(sx + 0.5f, sy, 0f);
                SpriteRenderer sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = spSpring;
                sr.sortingOrder = 10;
                BoxCollider2D bc = sp.AddComponent<BoxCollider2D>();
                bc.isTrigger = true;
                bc.size = new Vector2(0.85f, 0.72f);
                bc.offset = new Vector2(0f, 0.36f);
                sp.AddComponent<SpringPad>();
            }

            // Vine Grapple Hooks over chasms & high alcoves (for Briar Whip!)
            float[] hookXs = { 23.0f, 45.5f };
            for (int i = 0; i < hookXs.Length; i++)
            {
                GameObject hk = new GameObject($"VineHook_{i}");
                hk.transform.SetParent(trParent, false);
                hk.transform.position = new Vector3(hookXs[i], 8.2f, 0f);
                SpriteRenderer sr = hk.AddComponent<SpriteRenderer>();
                sr.sprite = _assets.GetItemSprite(ItemIconIndex.BriarRelic);
                sr.sortingOrder = 12;
                hk.transform.localScale = Vector3.one * 0.65f;
                CircleCollider2D cc = hk.AddComponent<CircleCollider2D>();
                cc.isTrigger = true;
                cc.radius = 0.7f;
                hk.AddComponent<VineHook>();
            }

            // Wind Updraft column in sky/canopy/high-altitude worlds (for Golden Maple Cape!)
            if (world.worldNumber >= 15 || world.worldNumber == 9)
            {
                GameObject up = new GameObject("WindUpdraft");
                up.transform.SetParent(trParent, false);
                up.transform.position = new Vector3(45.5f, 5.5f, 0f);
                SpriteRenderer sr = up.AddComponent<SpriteRenderer>();
                sr.sprite = _assets.SoftCircleSprite;
                sr.color = new Color(0.85f, 0.96f, 1f, 0.22f);
                sr.sortingOrder = 5;
                up.transform.localScale = new Vector3(2.8f, 9.5f, 1f);
                BoxCollider2D bc = up.AddComponent<BoxCollider2D>();
                bc.isTrigger = true;
                bc.size = new Vector2(1.0f, 1.0f);
                up.AddComponent<WindUpdraft>();
            }

            // Compact ground spike hazards (fairly telegraphed, never placed on spawns!)
            int[] spikeXs = { 27, 40 };
            for (int i = 0; i < spikeXs.Length; i++)
            {
                int hx = spikeXs[i];
                if (topY[hx] <= 0) continue;
                GameObject haz = new GameObject($"Hazard_{hx}");
                haz.transform.SetParent(trParent, false);
                haz.transform.position = new Vector3(hx + 0.5f, topY[hx] + 1.0f, 0f);
                SpriteRenderer sr = haz.AddComponent<SpriteRenderer>();
                sr.sprite = spSpike;
                sr.sortingOrder = 10;
                BoxCollider2D bc = haz.AddComponent<BoxCollider2D>();
                bc.isTrigger = true;
                bc.size = new Vector2(0.82f, 0.52f);
                bc.offset = new Vector2(0f, 0.26f);
                haz.AddComponent<HazardZone>();
            }

            return colCount;
        }

        private static void CreateOneWayPlatform(Transform parent, string name, Sprite sprite, Vector2 pos, float w, float h)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 4;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, h);
            bc.usedByEffector = true;
            PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
        }

        private void PlaceBiomeProps(Transform parent, WorldDefinition world, int[] topY)
        {
            Transform propParent = new GameObject("BiomeProps").transform;
            propParent.SetParent(parent, false);

            WorldTileIndex[] propIndices =
            {
                WorldTileIndex.Prop0, WorldTileIndex.Prop1, WorldTileIndex.Prop2,
                WorldTileIndex.Prop3, WorldTileIndex.Prop4, WorldTileIndex.Prop5
            };

            for (int x = 10; x < WorldWidth - 9; x += 8)
            {
                if (topY[x] <= 0) continue;
                // Avoid crowding shortcut pipe (x~19..21), spikes (27, 40), or springs (11, 33, 52)
                if (Mathf.Abs(x - 20) <= 2 || Mathf.Abs(x - 27) <= 1 || Mathf.Abs(x - 40) <= 1) continue;
                WorldTileIndex pIdx = propIndices[(x + world.layoutSeed) % propIndices.Length];
                Sprite sp = _assets.GetWorldTile(world.index, pIdx);
                GameObject prop = new GameObject($"Prop_{x}");
                prop.transform.SetParent(propParent, false);
                prop.transform.position = new Vector3(x + 0.5f, topY[x] + 0.98f, 0f);
                SpriteRenderer sr = prop.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = -5;
            }
        }

        private void PlaceBlocksAndPickups(Transform parent, WorldDefinition world, SaveData save, int[] topY)
        {
            Transform itemParent = new GameObject("BlocksAndPickups").transform;
            itemParent.SetParent(parent, false);

            // Story Signpost near world entrance!
            GameObject sign = new GameObject("StorySignpost");
            sign.transform.SetParent(itemParent, false);
            sign.transform.position = new Vector3(7.2f, topY[7] + 1.0f, 0f);
            SpriteRenderer ssr = sign.AddComponent<SpriteRenderer>();
            ssr.sprite = _assets.GetWorldTile(world.index, WorldTileIndex.Prop2);
            ssr.sortingOrder = -2;
            BoxCollider2D sbc = sign.AddComponent<BoxCollider2D>();
            sbc.isTrigger = true;
            sbc.size = new Vector2(1.4f, 1.8f);
            sbc.offset = new Vector2(0f, 0.9f);
            StorySignpost spComp = sign.AddComponent<StorySignpost>();
            spComp.message = StoryDatabase.WorldSignposts[world.index];

            // Save Shrine Checkpoint mid-world (and near entrance in W1/W20)
            int shrineX = world.hasBossArena ? 50 : 31;
            if (topY[shrineX] <= 0) shrineX = 30;
            GameObject shrine = new GameObject("SaveShrine");
            shrine.transform.SetParent(itemParent, false);
            shrine.transform.position = new Vector3(shrineX + 0.5f, topY[shrineX] + 1.65f, 0f);
            SpriteRenderer shSr = shrine.AddComponent<SpriteRenderer>();
            shSr.sprite = _assets.GetItemSprite(ItemIconIndex.SaveCrystal);
            shSr.sortingOrder = 10;
            shrine.transform.localScale = Vector3.one * 1.15f;
            BoxCollider2D shCol = shrine.AddComponent<BoxCollider2D>();
            shCol.isTrigger = true;
            shCol.size = new Vector2(1.1f, 1.4f);
            shrine.AddComponent<SaveShrine>();

            // Classic Super Mario World ?-Blocks & Breakable Brick rows (cleanly clear of platforms!)
            int[] blockXs = { 16, 17, 18, 37, 38, 39 };
            for (int i = 0; i < blockXs.Length; i++)
            {
                int bx = blockXs[i];
                bool isQ = (i % 3 == 1);
                GameObject blk = new GameObject(isQ ? $"QBlock_{bx}" : $"Brick_{bx}");
                blk.transform.SetParent(itemParent, false);
                blk.transform.position = new Vector3(bx + 0.5f, Mathf.Max(topY[bx], 2) + 4.3f, 0f);
                SpriteRenderer bsr = blk.AddComponent<SpriteRenderer>();
                bsr.sprite = isQ
                    ? _assets.GetItemSprite(ItemIconIndex.QuestionBlock)
                    : _assets.GetItemSprite(ItemIconIndex.MossyBrick);
                bsr.sortingOrder = 8;
                BoxCollider2D bcol = blk.AddComponent<BoxCollider2D>();
                bcol.size = new Vector2(0.98f, 0.98f);
                InteractiveBlock ib = blk.AddComponent<InteractiveBlock>();
                ItemIconIndex reward = (i == 4) ? ItemIconIndex.HeartBerry : (i == 1 ? ItemIconIndex.SeedGem : ItemIconIndex.BeetCoin);
                ib.Setup(isQ, !isQ, reward);
            }

            // Arcs of Golden Beet Coins & Super Seed Gems guiding joyful jump trajectories!
            for (int c = 0; c < 14; c++)
            {
                int cx = 10 + c * 4;
                if (cx >= WorldWidth - 10) break;
                float cy = Mathf.Max(topY[cx], 2) + 2.2f + (c % 3) * 0.9f;
                bool isGem = (c % 5 == 3);
                SpawnCollectible(itemParent, isGem ? ItemIconIndex.SeedGem : ItemIconIndex.BeetCoin, new Vector2(cx + 0.5f, cy), 0.72f);
            }

            // World-specific Secret Block with embossed biome motif
            int sbX = 25;
            GameObject sb = new GameObject("BiomeSecretBlock");
            sb.transform.SetParent(itemParent, false);
            sb.transform.position = new Vector3(sbX + 0.5f, Mathf.Max(topY[sbX], 2) + 4.2f, 0f);
            SpriteRenderer sbsr = sb.AddComponent<SpriteRenderer>();
            sbsr.sprite = _assets.GetWorldTile(world.index, WorldTileIndex.SecretBlock);
            sbsr.sortingOrder = 8;
            BoxCollider2D sbCol = sb.AddComponent<BoxCollider2D>();
            sbCol.size = new Vector2(0.98f, 0.98f);
            sb.AddComponent<InteractiveBlock>().Setup(true, false, ItemIconIndex.OneUpJar);
        }

        private void PlaceProgressionObjectives(Transform parent, WorldDefinition world, SaveData save, int[] topY)
        {
            Transform objParent = new GameObject("Objectives").transform;
            objParent.SetParent(parent, false);

            // 1. Starlight Medallion (1 hidden in EVERY SINGLE WORLD -> 20 total!)
            if (!save.HasMedallion(world.index))
            {
                int mx = world.hasBossArena ? 46 : 49;
                float my = Mathf.Max(topY[mx], 2) + 6.4f;
                CollectibleItem med = SpawnCollectible(objParent, ItemIconIndex.StarlightMedallion, new Vector2(mx + 0.5f, my), 1.15f);
                med.Setup(ItemIconIndex.StarlightMedallion, PowerType.Base, world.index, false, $"medallion_{world.index}");
            }

            // 2. Metroidvania Elemental Power Relic Shrine (6 iconic worlds!)
            if (world.relicReward != PowerType.Base && !save.HasPower(world.relicReward))
            {
                int rx = 57;
                float ry = Mathf.Max(topY[rx], 2) + 5.8f;
                ItemIconIndex relicIcon = (ItemIconIndex)((int)world.relicReward - 1);
                CollectibleItem rel = SpawnCollectible(objParent, relicIcon, new Vector2(rx + 0.5f, ry), 1.25f);
                rel.Setup(relicIcon, world.relicReward, -1, false, $"relic_{world.relicReward}");
            }

            // 3. Ancient Root Skeleton Key in World 19 (unseals World 20 Starlight Citadel!)
            if (world.grantsRootKey && !save.hasRootKey)
            {
                int kx = 57;
                float ky = Mathf.Max(topY[kx], 2) + 5.8f;
                CollectibleItem key = SpawnCollectible(objParent, ItemIconIndex.RootKey, new Vector2(kx + 0.5f, ky), 1.25f);
                key.Setup(ItemIconIndex.RootKey, PowerType.Base, -1, true, "ancient_root_key");
            }
        }

        private CollectibleItem SpawnCollectible(Transform parent, ItemIconIndex icon, Vector2 pos, float scale)
        {
            GameObject go = new GameObject($"Item_{icon}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _assets.GetItemSprite(icon);
            sr.sortingOrder = 16;
            CircleCollider2D cc = go.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 0.52f;
            CollectibleItem item = go.AddComponent<CollectibleItem>();
            item.Setup(icon);
            return item;
        }

        private void PlaceGatesAndPortals(Transform parent, WorldDefinition world, SaveData save, int[] topY)
        {
            Transform gateParent = new GameObject("GatesAndPortals").transform;
            gateParent.SetParent(parent, false);

            // West transition back to previous world
            if (world.westWorld >= 0)
            {
                CreatePortal(gateParent, "WestPortal", world.westWorld, true, GateType.None,
                    WorldDatabase.Worlds[world.westWorld].name,
                    new Vector2(1.4f, topY[1] + 1.0f), _assets.GetItemSprite(ItemIconIndex.WarpPipe), 1.25f);
            }

            // East transition forward to next world (optionally guarded by a Locked Metroidvania Gate!)
            if (world.eastWorld >= 0)
            {
                WorldDefinition eastW = WorldDatabase.Worlds[world.eastWorld];
                if (eastW.entryGate != GateType.None)
                {
                    PlaceLockedGate(gateParent, $"gate_w{world.worldNumber}_to_w{eastW.worldNumber}", eastW.entryGate,
                        world.index, new Vector2(WorldWidth - 6.8f, topY[WorldWidth - 7] + 1.0f));
                }
                CreatePortal(gateParent, "EastPortal", world.eastWorld, false, eastW.entryGate,
                    eastW.name,
                    new Vector2(WorldWidth - 2.2f, topY[WorldWidth - 3] + 1.0f), _assets.GetItemSprite(ItemIconIndex.WarpPipe), 1.25f);
            }

            // Secret Metroidvania Backtracking Shortcut Warp Pipe!
            if (world.secretWorld >= 0)
            {
                WorldDefinition secW = WorldDatabase.Worlds[world.secretWorld];
                Vector2 secPos = new Vector2(20.5f, Mathf.Max(topY[20], 2) + 1.0f);
                if (world.secretGate != GateType.None)
                {
                    PlaceLockedGate(gateParent, $"secret_w{world.worldNumber}_to_w{secW.worldNumber}", world.secretGate,
                        world.index, secPos + new Vector2(-1.4f, 0f));
                }
                CreatePortal(gateParent, "SecretShortcutPipe", world.secretWorld, false, world.secretGate,
                    $"Shortcut: {secW.name}", secPos, _assets.GetItemSprite(ItemIconIndex.WarpPipe), 1.05f);
            }
        }

        private void PlaceLockedGate(Transform parent, string gateId, GateType gateType, int worldIndex, Vector2 pos)
        {
            GameObject g = new GameObject($"Gate_{gateType}");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = _assets.GetWorldTile(worldIndex, WorldTileIndex.LockedGate);
            sr.sortingOrder = 14;

            BoxCollider2D solidCol = g.AddComponent<BoxCollider2D>();
            solidCol.size = new Vector2(1.4f, 3.2f);
            solidCol.offset = new Vector2(0f, 1.6f);

            // Single clean wider trigger collider on the gate so approaching or attacking opens gate smoothly
            BoxCollider2D parentTrig = g.AddComponent<BoxCollider2D>();
            parentTrig.isTrigger = true;
            parentTrig.size = new Vector2(2.6f, 3.6f);
            parentTrig.offset = new Vector2(0f, 1.6f);

            // Floating Relic Emblem badge above the locked gate showing which Relic opens it!
            GameObject badge = new GameObject("GateRelicBadge");
            badge.transform.SetParent(g.transform, false);
            badge.transform.localPosition = new Vector3(0f, 3.15f, 0f);
            badge.transform.localScale = Vector3.one * 0.78f;
            SpriteRenderer bsr = badge.AddComponent<SpriteRenderer>();
            ItemIconIndex emblemIcon = gateType == GateType.FinalCitadelGate
                ? ItemIconIndex.RootKey
                : (ItemIconIndex)((int)WorldDatabase.RequiredPowerForGate(gateType) - 1);
            bsr.sprite = _assets.GetItemSprite(emblemIcon);
            bsr.sortingOrder = 16;

            MetroidvaniaGate gate = g.AddComponent<MetroidvaniaGate>();
            gate.Setup(gateId, gateType, sr, solidCol);
        }

        private static void CreatePortal(Transform parent, string name, int targetWorld, bool spawnEast, GateType reqGate, string label, Vector2 pos, Sprite sprite, float scale)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent, false);
            p.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
            p.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 12;
            BoxCollider2D bc = p.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(1.1f, 1.4f);
            WorldPortal wp = p.AddComponent<WorldPortal>();
            wp.targetWorldIndex = targetWorld;
            wp.spawnAtEastSide = spawnEast;
            wp.requiredGate = reqGate;
            wp.portalLabel = label;
        }

        private int SpawnWorldEnemies(Transform parent, WorldDefinition world, int[] topY)
        {
            Transform enemyParent = new GameObject("Enemies").transform;
            enemyParent.SetParent(parent, false);

            int[] homeList = world.enemyIndices;
            int[] spawnXs = world.hasBossArena
                ? new[] { 15, 25, 34, 42 }
                : new[] { 14, 21, 29, 38, 48, 55, 62 };

            int spawned = 0;
            for (int i = 0; i < spawnXs.Length; i++)
            {
                int sx = spawnXs[i];
                if (sx >= WorldWidth - 6) continue;
                int eIdx = homeList[i % homeList.Length];
                EnemyDefinition def = WorldDatabase.Enemies[eIdx];
                bool flying = _assets.IsEnemyFlying(eIdx);
                float baseGround = Mathf.Max(topY[sx], 2);
                float sy = flying ? baseGround + 4.4f : baseGround + 1.05f;
                if (def.behavior == EnemyBehaviorType.ThwompSlam) sy = baseGround + 5.6f;

                GameObject go = new GameObject();
                go.transform.SetParent(enemyParent, false);
                EnemyBase eb = go.AddComponent<EnemyBase>();
                eb.Initialize(def, _assets, new Vector2(sx + 0.5f, sy), 3.4f);
                spawned++;
            }
            return spawned;
        }
    }
}
