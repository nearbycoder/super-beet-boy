using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace SuperBeetBoy.Tests
{
    /// <summary>End-to-end: the real GameManager drives the sim, views follow it, and frame cost stays in budget.</summary>
    public class GameplayAndPerfTests
    {
        private static GameManager Game(int world = 0)
        {
            GameManager.TestHarnessRequested = true;
            if (GameManager.Instance == null) new GameObject("TestGameManager").AddComponent<GameManager>();
            GameManager gm = GameManager.Instance;
            GameProgress pr = new GameProgress { seenIntro = true };
            for (int i = 0; i < world; i++)
            {
                WorldInfo w = WorldCatalog.Worlds[i];
                if (w.relic != PowerType.Base) pr.UnlockPower(w.relic);
                if (w.bossId > 0) pr.DefeatBoss(w.bossId);
            }
            gm.BeginSession(pr, false, world);
            return gm;
        }

        [UnityTest]
        public IEnumerator HeroRunsAndJumpsAndViewFollowsSim()
        {
            GameManager gm = Game(0);
            yield return null;
            float x0 = gm.Session.world.p.x;
            gm.StepForTest(SimInput.Make(1, false), 40);
            gm.StepForTest(SimInput.Make(1, true), 12);
            Assert.Greater(gm.Session.world.p.x, x0 + 3f, "hero should run right");
            Assert.IsFalse(gm.Session.world.p.grounded, "hero should be airborne after jumping");
            yield return null;
            // the view is interpolated between the previous and current sim step, so it may trail by at most one step
            Vector3 view = gm.Entities.Hero.position;
            PlayerState hp = gm.Session.world.p;
            Assert.AreEqual(hp.x, view.x, Mathf.Abs(hp.vx) * Phys.Dt + 0.01f);
            Assert.AreEqual(hp.y, view.y, Mathf.Abs(hp.vy) * Phys.Dt + 0.01f);
        }

        [UnityTest]
        public IEnumerator EveryWorldBuildsAndRendersWithinBudget()
        {
            GameManager gm = Game(0);
            Stopwatch sw = new Stopwatch();
            for (int w = 0; w < WorldCatalog.WorldCount; w++)
            {
                sw.Restart();
                gm.Session.LoadWorld(w, false, false);
                gm.StepForTest(SimInput.Make(1, false), 2);
                sw.Stop();
                Debug.Log($"[Perf] W{w + 1} build {sw.Elapsed.TotalMilliseconds:F1} ms, chunks {gm.Level.ChunkCount}");
                Assert.Less(sw.Elapsed.TotalMilliseconds, 250.0, $"World {w + 1} took too long to build");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SteadyStateFrameCostIsLow()
        {
            GameManager gm = Game(0);
            yield return null;
            Stopwatch sw = new Stopwatch();
            double worst = 0, total = 0;
            const int frames = 240;
            for (int i = 0; i < frames; i++)
            {
                sw.Restart();
                gm.StepForTest(SimInput.Make(i % 120 < 90 ? 1 : -1, i % 40 < 12), 1);
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds;
                total += ms;
                if (i > 10) worst = System.Math.Max(worst, ms);
                yield return null;
            }
            Debug.Log($"[Perf] sim+view avg {total / frames:F3} ms, worst {worst:F3} ms");
            Assert.Less(total / frames, 4.0, "average sim+view cost per frame should be well under 4 ms");
        }
    }
}
