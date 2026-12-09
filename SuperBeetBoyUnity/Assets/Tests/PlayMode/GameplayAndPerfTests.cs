using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace SuperBeetBoy.Tests
{
    public class GameplayAndPerfTests
    {
        private GameManager EnsureGame()
        {
            if (GameManager.Instance == null)
            {
                GameObject go = new GameObject("TestGameManager");
                GameManager gm = go.AddComponent<GameManager>();
                gm.BootstrapSystems(testMode: true);
            }
            GameManager.Instance.BootstrapSystems(testMode: true);
            GameManager.Instance.EnterPlayModeForTest();
            return GameManager.Instance;
        }

        [UnityTest]
        public IEnumerator HeroPhysicsJumpRunAndLandingAreCrispAndTunnelFree()
        {
            GameManager gm = EnsureGame();
            gm.LoadWorldImmediate(0, false);
            PlayerController p = gm.Player;
            Assert.IsNotNull(p);

            // Settle onto ground
            p.SetTestInput(0f, 0f, false, false, false);
            for (int i = 0; i < 15; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(p.IsGrounded, "Hero should be firmly grounded on World 1 spawn terrain");
            float startY = p.transform.position.y;
            float startX = p.transform.position.x;

            // Jump while running right
            p.SetTestInput(1f, 0f, true, true, false);
            yield return new WaitForFixedUpdate();
            float peakY = startY;
            p.SetTestInput(1f, 0f, true, false, false);
            for (int i = 0; i < 28; i++)
            {
                yield return new WaitForFixedUpdate();
                if (p.transform.position.y > peakY) peakY = p.transform.position.y;
            }
            Assert.Greater(peakY, startY + 2.2f, $"Hero jump apex too low: {peakY - startY:F2}");
            Assert.Greater(p.transform.position.x, startX + 2.0f, "Hero should move smoothly right");

            // Land cleanly without tunneling below ground
            p.SetTestInput(0f, 0f, false, false, false);
            for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(p.transform.position.y, 1.5f, "Hero tunneled through ground!");
            p.ClearTestInput();
        }

        [UnityTest]
        public IEnumerator AllSixMetroidvaniaPowersExecuteCleanly()
        {
            GameManager gm = EnsureGame();
            gm.LoadWorldImmediate(0, false);
            PlayerController p = gm.Player;

            for (int i = 1; i <= 6; i++)
            {
                PowerType pw = (PowerType)i;
                gm.Save.UnlockPower(pw);
                gm.TrySelectPower(pw);
                Assert.AreEqual(pw, p.ActivePower);

                p.SetTestInput(1f, 0f, false, false, true);
                yield return new WaitForFixedUpdate();
                p.SetTestInput(1f, 0f, false, false, false);
                for (int f = 0; f < 10; f++) yield return new WaitForFixedUpdate();
            }

            // Specifically verify Chili Flame spawns bouncing fireball projectile
            gm.TrySelectPower(PowerType.ChiliFlame);
            for (int f = 0; f < 22; f++) yield return new WaitForFixedUpdate(); // wait cooldown
            p.SetTestInput(1f, 0f, false, false, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(gm.Projectiles.CountPlayerActive(), 1, "Chili Flame must launch fireball projectile!");
            p.ClearTestInput();
        }

        [UnityTest]
        public IEnumerator All20WorldsBuildFastWithLeanMergedColliders()
        {
            GameManager gm = EnsureGame();
            Stopwatch sw = new Stopwatch();
            double worstMs = 0;
            int maxColliders = 0;
            int totalEnemies = 0;

            for (int w = 0; w < 20; w++)
            {
                sw.Restart();
                gm.LoadWorldImmediate(w, false);
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds;
                if (ms > worstMs) worstMs = ms;

                BuiltWorldResult res = gm.ActiveWorldResult;
                if (res.staticColliderCount > maxColliders) maxColliders = res.staticColliderCount;
                totalEnemies += res.spawnedEnemyCount;

                Assert.IsNotNull(res.root, $"World {w + 1} root null");
                Assert.Less(res.staticColliderCount, 65, $"World {w + 1} too many unmerged colliders: {res.staticColliderCount}");
                Assert.GreaterOrEqual(res.spawnedEnemyCount, 4, $"World {w + 1} spawned too few enemies");
                yield return null;
            }

            Debug.Log($"[PERF] All 20 worlds built cleanly. Worst build={worstMs:F1}ms, Max static colliders={maxColliders}, Total enemies spawned={totalEnemies}");
            Assert.Less(worstMs, 250.0, $"World build exceeded 250ms budget: {worstMs:F1}ms");
        }

        [UnityTest]
        public IEnumerator FinalBoss3PhaseDefeatTriggersVictory()
        {
            GameManager gm = EnsureGame();
            gm.Save.bossDefeated = false;
            gm.Save.health = gm.Save.maxHealth;
            gm.LoadWorldImmediate(19, false); // World 20 Starlight Citadel
            FinalBossController boss = gm.ActiveWorldResult.boss;
            Assert.IsNotNull(boss, "World 20 must spawn FinalBossController!");

            // Enter arena edge (within 12-unit activation range, safe from Phase 1 contact)
            gm.Player.TeleportTo(new Vector2(53f, 3.2f));
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(boss.IsActive, "Boss should activate when player enters throne arena");
            Assert.AreEqual(1, boss.CurrentPhase);

            // Fight through all 3 phases!
            int safety = 0;
            while (!boss.IsDefeated && safety < 60)
            {
                gm.Save.health = gm.Save.maxHealth;
                boss.TakeDamage(4, PowerType.CometDash);
                for (int k = 0; k < 22; k++) yield return new WaitForFixedUpdate();
                safety++;
            }

            Assert.IsTrue(boss.IsDefeated, "Boss should be defeated after 3 phases");
            Assert.IsTrue(gm.Save.bossDefeated, "SaveData.bossDefeated should be true");
            Assert.AreEqual(GameState.Victory, gm.State, "GameState should enter Victory after final boss");
        }

        [UnityTest]
        public IEnumerator SignatureEnemyArchetypesAndStoryActTransitionsWork()
        {
            GameManager gm = EnsureGame();
            gm.Save.highestActSeen = 1;
            // Verify Act II transition updates highestActSeen cleanly
            gm.LoadWorldImmediate(4, false); // World 5 = Act II
            Assert.AreEqual(2, gm.Save.highestActSeen, "Entering World 5 should advance story to Act II");

            // Load World 12 (Haunted Pumpkin Manor) which spawns Boo-nion (#08), Umbra Truffle (#24), Wisp Lantern (#28)
            gm.LoadWorldImmediate(11, false);
            EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(enemies.Length, 4, "World 12 should spawn haunted enemies");
            bool foundGhost = false;
            foreach (EnemyBase e in enemies)
            {
                if (e.EnemyIndex == 7) foundGhost = true;
            }
            Assert.IsTrue(foundGhost, "World 12 must contain Boo-nion (#08)!");
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator SteadyStatePerformanceAndPoolBoundsStayGreen()
        {
            GameManager gm = EnsureGame();
            gm.LoadWorldImmediate(0, false);
            gm.Save.UnlockPower(PowerType.ChiliFlame);
            gm.TrySelectPower(PowerType.ChiliFlame);

            // Warmup
            for (int i = 0; i < 10; i++) yield return null;

            long memBefore = System.GC.GetTotalMemory(true);
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < 90; i++)
            {
                if (i % 15 == 0)
                    gm.Vfx.SpawnBurst(gm.Player.transform.position, Color.yellow, 8, 4f);
                if (i % 30 == 0)
                    gm.Vfx.SpawnPopupText(gm.Player.transform.position, "+100", Color.yellow);
                yield return null;
            }
            sw.Stop();
            long memAfter = System.GC.GetTotalMemory(false);
            double avgFrameMs = sw.Elapsed.TotalMilliseconds / 90.0;
            long deltaKb = (memAfter - memBefore) / 1024;

            Debug.Log($"[PERF] 90-frame steady state: avg={avgFrameMs:F2}ms/frame, heapDelta={deltaKb}KB, activeVfx={gm.Vfx.ActiveCount}");
            Assert.Less(avgFrameMs, 33.3, $"Average frame time exceeded 30fps budget: {avgFrameMs:F2}ms");
            Assert.LessOrEqual(gm.Vfx.ActiveCount, 220, "VFX pool exceeded hard cap!");
        }

        [UnityTest]
        public IEnumerator Pass8_AudioSynthAllClipsCleanAndNonClipping()
        {
            GameManager gm = EnsureGame();
            bool ok = gm.Audio.VerifyAudioQuality(out string report);
            Debug.Log($"[AUDIO] {report}");
            Assert.IsTrue(ok, report);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pass9_FortyWorldTransitionsZeroTextureOrSceneLeak()
        {
            GameManager gm = EnsureGame();
            Stopwatch sw = new Stopwatch();
            double worstSecondPassMs = 0;

            // Pass 1: warm all 20 worlds
            for (int w = 0; w < 20; w++)
            {
                gm.LoadWorldImmediate(w, false);
                yield return null;
            }
            // Pass 2: rapid repeat transitions across all 20 worlds
            for (int w = 0; w < 20; w++)
            {
                sw.Restart();
                gm.LoadWorldImmediate(w, false);
                sw.Stop();
                if (sw.Elapsed.TotalMilliseconds > worstSecondPassMs)
                    worstSecondPassMs = sw.Elapsed.TotalMilliseconds;
                yield return null;
            }

            Assert.AreEqual(20, gm.Backdrop.CachedSkyTextureCount, "Expected exactly 20 cached skybox textures (zero leaks)");
            // Verify only 1 active World root remains after 40 transitions
            int activeWorlds = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("World_")) activeWorlds++;
            }
            Assert.AreEqual(1, activeWorlds, $"Orphaned world roots detected: {activeWorlds}");
            Debug.Log($"[PERF] 40-world stress test passed! Worst cached reload={worstSecondPassMs:F2}ms, CachedSkies=20, ActiveWorldRoots=1");
            Assert.Less(worstSecondPassMs, 40.0, $"Cached world reload too slow: {worstSecondPassMs:F2}ms");
        }

        [UnityTest]
        public IEnumerator GamepadAndMultiTouchControlsDriveHeroAndOverlayCleanly()
        {
            GameManager gm = EnsureGame();
            gm.LoadWorldImmediate(0, false);
            gm.Save.UnlockPower(PowerType.ChiliFlame);
            gm.TrySelectPower(PowerType.ChiliFlame);
            gm.Player.ClearTestInput();

            // Settle grounded
            gm.Inputs.ResetTouchInputs();
            for (int i = 0; i < 15; i++) yield return new WaitForFixedUpdate();
            float startX = gm.Player.transform.position.x;

            // Simulate multi-touch simultaneous thumbstick right + jump + power tap!
            gm.Inputs.ForceShowTouchControls = true;
            gm.Inputs.SetTouchMove(1f, 0f);
            gm.Inputs.SetTouchJump(true, true);
            gm.Inputs.TriggerTouchAction();
            yield return null; // let Update sample touch inputs & show overlay
            Assert.AreEqual(InputDeviceMode.Touch, gm.Inputs.ActiveMode, "Touch input must switch ActiveMode to Touch");
            Assert.IsTrue(gm.UI.TouchOverlay.IsVisible, "TouchControlsOverlay must be visible when active");

            for (int i = 0; i < 15; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(gm.Player.transform.position.x, startX + 0.8f, "Multi-touch thumbstick must move hero right");
            Assert.GreaterOrEqual(gm.Projectiles.CountPlayerActive(), 1, "Touch power button must launch Chili Flame fireball");

            // Clean up & verify Gamepad mode switch + UI hint update
            gm.Inputs.ResetTouchInputs();
            gm.Inputs.ForceShowTouchControls = false;
            gm.Inputs.SetModeForTest(InputDeviceMode.Gamepad);
            gm.UI.UpdateInputHints(InputDeviceMode.Gamepad);
            yield return null;
            Assert.AreEqual(InputDeviceMode.Gamepad, gm.Inputs.ActiveMode);
            Assert.IsFalse(gm.UI.TouchOverlay.IsVisible, "Touch overlay hides automatically when switching to Gamepad");
        }
    }
}
