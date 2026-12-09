using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SuperBeetBoy.Tests
{
    public class GameIntegrityTests
    {
        [Test]
        public void All58AssetSheetsLoadAndSliceCleanly()
        {
            AssetRegistry reg = new AssetRegistry();

            // 7 Hero sheets x 16 frames = 112 sprites
            for (int i = 0; i < 7; i++)
            {
                Sprite[] sprites = reg.GetHeroSprites((PowerType)i);
                Assert.AreEqual(16, sprites.Length, $"Hero {(PowerType)i} must slice into 16 frames");
                for (int f = 0; f < 16; f++)
                    Assert.IsNotNull(sprites[f], $"Hero {(PowerType)i} frame {f} is null");
            }

            // 1 Items sheet x 16 icons
            Sprite[] items = reg.GetItemSprites();
            Assert.AreEqual(16, items.Length, "Items sheet must slice into 16 icons");
            for (int i = 0; i < 16; i++)
                Assert.IsNotNull(items[i], $"Item icon {i} is null");

            // 30 Unique Enemy sheets x 16 frames = 480 sprites
            for (int e = 0; e < 30; e++)
            {
                Sprite[] sprites = reg.GetEnemySprites(e);
                Assert.AreEqual(16, sprites.Length, $"Enemy #{e + 1} must slice into 16 frames");
                for (int f = 0; f < 16; f++)
                    Assert.IsNotNull(sprites[f], $"Enemy #{e + 1} frame {f} is null");
            }

            // 20 Unique World sheets x 18 modular tiles/props = 360 sprites
            for (int w = 0; w < 20; w++)
            {
                Sprite[] tiles = reg.GetWorldSprites(w);
                Assert.AreEqual(18, tiles.Length, $"World {w + 1} must slice into 18 modular sprites");
                for (int t = 0; t < 18; t++)
                    Assert.IsNotNull(tiles[t], $"World {w + 1} tile {t} is null");
            }
        }

        [Test]
        public void All30UniqueEnemiesAreUsedAcrossThe20Worlds()
        {
            HashSet<int> usedEnemies = new HashSet<int>();
            foreach (WorldDefinition w in WorldDatabase.Worlds)
            {
                Assert.IsNotNull(w.enemyIndices, $"World {w.worldNumber} missing enemyIndices");
                Assert.Greater(w.enemyIndices.Length, 0, $"World {w.worldNumber} has zero enemies");
                foreach (int eIdx in w.enemyIndices)
                {
                    Assert.GreaterOrEqual(eIdx, 0);
                    Assert.Less(eIdx, 30);
                    usedEnemies.Add(eIdx);
                }
            }

            for (int e = 0; e < 30; e++)
            {
                Assert.IsTrue(usedEnemies.Contains(e), $"Enemy #{e + 1} ({WorldDatabase.Enemies[e].name}) is never spawned in any world!");
            }
        }

        [Test]
        public void MetroidvaniaProgressionGraphIs100PercentSolvable()
        {
            SaveData sim = new SaveData();
            HashSet<int> reachable = new HashSet<int> { 0 };
            bool progressed = true;

            while (progressed)
            {
                progressed = false;
                List<int> snapshot = new List<int>(reachable);
                foreach (int wIdx in snapshot)
                {
                    WorldDefinition w = WorldDatabase.Worlds[wIdx];

                    // Collect relic / root key in reachable world
                    if (w.relicReward != PowerType.Base && !sim.HasPower(w.relicReward))
                    {
                        sim.UnlockPower(w.relicReward);
                        progressed = true;
                    }
                    if (w.grantsRootKey && !sim.hasRootKey)
                    {
                        sim.hasRootKey = true;
                        progressed = true;
                    }

                    // Try traversing West, East, and Secret Metroidvania links
                    if (w.westWorld >= 0 && !reachable.Contains(w.westWorld))
                    {
                        reachable.Add(w.westWorld);
                        progressed = true;
                    }
                    if (w.eastWorld >= 0 && !reachable.Contains(w.eastWorld))
                    {
                        WorldDefinition eastW = WorldDatabase.Worlds[w.eastWorld];
                        if (sim.CanOpenGate(eastW.entryGate))
                        {
                            reachable.Add(w.eastWorld);
                            progressed = true;
                        }
                    }
                    if (w.secretWorld >= 0 && !reachable.Contains(w.secretWorld) && sim.CanOpenGate(w.secretGate))
                    {
                        reachable.Add(w.secretWorld);
                        progressed = true;
                    }
                }
            }

            Assert.AreEqual(6, sim.UnlockedPowerCount(), "All 6 Elemental Relics must be reachable from World 1!");
            Assert.IsTrue(sim.hasRootKey, "Ancient Root Key must be reachable!");
            Assert.AreEqual(20, reachable.Count, "All 20 Worlds must be reachable without softlocks!");
            Assert.IsTrue(reachable.Contains(19), "World 20 Starlight Citadel must be reachable!");
        }

        [Test]
        public void StoryDatabaseCompleteForAll20WorldsAnd6Relics()
        {
            Assert.GreaterOrEqual(StoryDatabase.OpeningIntro.Length, 3);
            Assert.AreEqual(20, StoryDatabase.WorldSignposts.Length);
            for (int i = 0; i < 20; i++)
                Assert.IsFalse(string.IsNullOrWhiteSpace(StoryDatabase.WorldSignposts[i]), $"World {i + 1} signpost empty");

            for (int p = 1; p <= 6; p++)
            {
                Assert.IsTrue(StoryDatabase.RelicDialogues.ContainsKey((PowerType)p), $"Missing relic dialogue for {(PowerType)p}");
                Assert.Greater(StoryDatabase.RelicDialogues[(PowerType)p].Length, 0);
            }

            Assert.Greater(StoryDatabase.BossIntroDialogue.Length, 0);
            Assert.Greater(StoryDatabase.BossPhase2Dialogue.Length, 0);
            Assert.Greater(StoryDatabase.BossPhase3Dialogue.Length, 0);
            Assert.Greater(StoryDatabase.VictoryDialogue.Length, 0);
        }

        [Test]
        public void SaveDataSerializationAndGateRulesWork()
        {
            SaveData s = new SaveData();
            Assert.IsTrue(s.HasPower(PowerType.Base));
            Assert.IsFalse(s.CanOpenGate(GateType.BriarGate));
            s.UnlockPower(PowerType.BriarWhip);
            Assert.IsTrue(s.CanOpenGate(GateType.BriarGate));
            s.CollectMedallion(0);
            s.CollectMedallion(19);
            s.MarkGateOpened("gate_w3_to_w4");
            s.score = 12345;

            string json = JsonUtility.ToJson(s);
            SaveData restored = JsonUtility.FromJson<SaveData>(json);
            Assert.AreEqual(12345, restored.score);
            Assert.IsTrue(restored.HasPower(PowerType.BriarWhip));
            Assert.IsTrue(restored.HasMedallion(0));
            Assert.IsTrue(restored.HasMedallion(19));
            Assert.IsTrue(restored.IsGateOpened("gate_w3_to_w4"));
        }

        [Test]
        public void GamepadRadialDeadzoneFiltersDriftAndPreservesDirection()
        {
            Assert.AreEqual(Vector2.zero, InputRouter.ApplyRadialDeadzone(new Vector2(0.10f, -0.12f)));
            Vector2 fullRight = InputRouter.ApplyRadialDeadzone(new Vector2(1f, 0f));
            Assert.AreEqual(1f, fullRight.x, 0.001f);
            Assert.AreEqual(0f, fullRight.y, 0.001f);
            Vector2 mid = InputRouter.ApplyRadialDeadzone(new Vector2(0.61f, 0f));
            Assert.Greater(mid.x, 0.45f);
            Assert.Less(mid.x, 0.55f);
        }
    }
}
