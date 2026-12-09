using NUnit.Framework;
using SuperBeetBoy.Bot;
using UnityEngine;

namespace SuperBeetBoy.Tests
{
    /// <summary>Content + simulation integrity: every level parses, every asset exists, the sim is deterministic,
    /// and the expert bot can clear the opening world inside the editor.</summary>
    public class GameIntegrityTests
    {
        [Test]
        public void AllTwentyLevelsParseWithoutErrors()
        {
            for (int i = 0; i < WorldCatalog.WorldCount; i++)
            {
                WorldInfo info = WorldCatalog.Worlds[i];
                string text = GameManager.LoadLevelText(info.levelFile);
                Assert.IsNotNull(text, $"Missing level file Resources/Levels/{info.levelFile}.txt");
                LevelData lv = LevelParser.Parse(text, info.levelFile);
                Assert.IsEmpty(lv.errors, $"{info.levelFile}: {string.Join("; ", lv.errors)}");
                Assert.Greater(lv.Count(SpawnKind.EntryWest), 0, $"{info.levelFile} needs a west entry P");
                if (info.relic != PowerType.Base) Assert.AreEqual(1, lv.Count(SpawnKind.Relic), $"{info.levelFile} must hold its relic");
                if (info.bossId > 0) Assert.AreEqual(1, lv.Count(SpawnKind.Boss), $"{info.levelFile} must hold its boss");
                if (i < 19) Assert.AreEqual(1, lv.Count(SpawnKind.Medallion), $"{info.levelFile} must hold one medallion");
            }
        }

        [Test]
        public void AllArtSheetsLoad()
        {
            AssetRegistry a = new AssetRegistry();
            for (int i = 0; i < 7; i++) Assert.AreEqual(16, a.GetHeroSprites((PowerType)i).Length, $"hero sheet {i}");
            Assert.AreEqual(16, a.GetItemSprites().Length);
            for (int i = 0; i < 30; i++) Assert.AreEqual(16, a.GetEnemySprites(i).Length, $"enemy sheet {i}");
            for (int i = 0; i < 20; i++) Assert.AreEqual(18, a.GetWorldSprites(i).Length, $"world sheet {i}");
            Assert.AreEqual(30, WorldCatalog.Enemies.Length);
        }

        [Test]
        public void SimulationIsDeterministic()
        {
            uint Run()
            {
                GameSession s = new GameSession(GameManager.LoadLevelText, new GameProgress());
                s.LoadWorld(0, false, false);
                BotPilot bot = new BotPilot(s, BotMode.Casual, 42) { completionist = false };
                bot.AfterStep();
                for (int f = 0; f < 900; f++) { s.Step(bot.NextInput()); bot.AfterStep(); }
                unchecked
                {
                    uint h = 2166136261;
                    h = (h ^ (uint)(s.world.p.x * 1000)) * 16777619;
                    h = (h ^ (uint)(s.world.p.y * 1000)) * 16777619;
                    h = (h ^ (uint)s.world.p.coins) * 16777619;
                    h = (h ^ (uint)s.world.frame) * 16777619;
                    return h;
                }
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void ExpertBotClearsWorldOne()
        {
            GameSession s = new GameSession(GameManager.LoadLevelText, new GameProgress());
            s.LoadWorld(0, false, false);
            BotPilot bot = new BotPilot(s, BotMode.Expert, 1) { completionist = false };
            bot.AfterStep();
            int frames = 0;
            while (s.world.info.index == 0 && frames < 60 * 180)
            {
                s.Step(bot.NextInput());
                bot.AfterStep();
                frames++;
            }
            Assert.AreEqual(1, s.world.info.index, "bot should walk off the east edge into World 2");
            Assert.AreEqual(0, s.progress.deaths);
        }

        [Test]
        public void SaveRoundTripsProgress()
        {
            GameProgress p = new GameProgress { currentWorld = 5, coins = 42, hasRootKey = true };
            p.UnlockPower(PowerType.BriarWhip);
            p.AddMedallion(3);
            p.OpenGate("w01:g0");
            GameProgress back = JsonUtility.FromJson<GameProgress>(JsonUtility.ToJson(p));
            Assert.AreEqual(5, back.currentWorld);
            Assert.AreEqual(42, back.coins);
            Assert.IsTrue(back.HasPower(PowerType.BriarWhip));
            Assert.IsTrue(back.HasMedallion(3));
            Assert.IsTrue(back.GateOpened("w01:g0"));
        }
    }
}
