using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using NUnit.Framework;
using SuperBeetBoy.Bot;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace SuperBeetBoy.Tests
{
    /// <summary>
    /// Runtime benchmark used for the optimisation stages: the expert bot plays every authored world through the
    /// real GameManager loop (uncapped frame rate) and we record frame time, GC allocations, batches and memory.
    /// Output: perf/bench_{SBB_BENCH_LABEL}.json at the repo root.
    /// </summary>
    public class PerfBenchmark
    {
        [UnityTest, Category("Benchmark")]
        public IEnumerator BotPlaysEveryWorldBenchmark()
        {
            string label = System.Environment.GetEnvironmentVariable("SBB_BENCH_LABEL") ?? "local";
            int framesPerWorld = int.TryParse(System.Environment.GetEnvironmentVariable("SBB_BENCH_FRAMES"), out int f) ? f : 600;
            // Boot cost: full system bootstrap including title screen + attract mode (what a player waits for).
            GameManager.TestHarnessRequested = false;
            if (GameManager.Instance != null) Object.DestroyImmediate(GameManager.Instance.gameObject);
            Resources.UnloadUnusedAssets();
            Stopwatch boot = Stopwatch.StartNew();
            new GameObject("BenchGM").AddComponent<GameManager>();
            double bootMs = boot.Elapsed.TotalMilliseconds;
            GameManager.TestHarnessRequested = true;
            GameManager gm = GameManager.Instance;
            Debug.Log($"[Bench] boot {bootMs:F0} ms");
            Application.targetFrameRate = -1;
            GameManager.FixedFrameDt = 1f / 60f + 1e-6f; // one sim step per rendered frame, uncapped: frame time = real cost per step
            QualitySettings.vSyncCount = 0;

            using ProfilerRecorder gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using ProfilerRecorder batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            StringBuilder json = new StringBuilder();
            json.Append("{\"label\":\"").Append(label).Append("\",\"bootMs\":").Append(bootMs.ToString("F0")).Append(",\"worlds\":[");
            List<double> allFrames = new List<double>(20 * framesPerWorld);
            long totalGc = 0;
            Stopwatch sw = new Stopwatch();
            bool first = true;
            for (int w = 0; w < WorldCatalog.WorldCount; w++)
            {
                string text = GameManager.LoadLevelText(WorldCatalog.Worlds[w].levelFile);
                if (string.IsNullOrEmpty(text)) continue;
                GameProgress pr = new GameProgress { seenIntro = true };
                for (int i = 0; i < w; i++)
                {
                    WorldInfo wi = WorldCatalog.Worlds[i];
                    if (wi.relic != PowerType.Base) pr.UnlockPower(wi.relic);
                    if (wi.bossId > 0) pr.DefeatBoss(wi.bossId);
                    if (wi.grantsRootKey) pr.hasRootKey = true;
                }
                sw.Restart();
                gm.BeginSession(pr, false, w);
                double loadMs = sw.Elapsed.TotalMilliseconds;
                int budget = int.TryParse(System.Environment.GetEnvironmentVariable("SBB_BENCH_ASYNC"), out int ab) ? ab : GameManager.LiveBotBudget;
                gm.AutoPilot = new BotPilot(gm.Session, BotMode.Expert, 3) { completionist = false, asyncBudget = budget };
                gm.AutoPilot.AfterStep();
                yield return null;

                List<double> frames = new List<double>(framesPerWorld);
                long worldGc = 0, batchSum = 0;
                double simSum = 0, simMax = 0, presSum = 0, presMax = 0;
                int simSteps = 0;
                sw.Restart();
                for (int i = 0; i < framesPerWorld; i++)
                {
                    yield return null;
                    double ms = sw.Elapsed.TotalMilliseconds;
                    sw.Restart();
                    if (i < 5) continue;
                    frames.Add(ms);
                    if (gc.Valid) worldGc += gc.LastValue;
                    long b = batches.Valid ? batches.LastValue : 0;
#if UNITY_EDITOR
                    if (b == 0) b = UnityEditor.UnityStats.batches;
#endif
                    batchSum += b;
                    simSteps += gm.SimStepsLastFrame;
                    simSum += gm.SimMsLastFrame; simMax = System.Math.Max(simMax, gm.SimMsLastFrame);
                    presSum += gm.PresentMsLastFrame; presMax = System.Math.Max(presMax, gm.PresentMsLastFrame);
                    if (gm.State != GameState.Playing && gm.State != GameState.Dialogue) break;
                    if (gm.State == GameState.Dialogue) gm.UI.AdvanceOrSkipDialogue(true);
                }
                frames.Sort();
                double avg = 0; foreach (double d in frames) avg += d;
                avg /= Mathf.Max(1, frames.Count);
                double p95 = frames.Count > 0 ? frames[(int)(frames.Count * 0.95f)] : 0;
                double max = frames.Count > 0 ? frames[frames.Count - 1] : 0;
                allFrames.AddRange(frames);
                totalGc += worldGc;
                if (!first) json.Append(',');
                first = false;
                json.Append($"{{\"world\":{w + 1},\"loadMs\":{loadMs:F1},\"avgMs\":{avg:F3},\"p95Ms\":{p95:F3},\"maxMs\":{max:F2},\"gcBytesPerFrame\":{worldGc / Mathf.Max(1, frames.Count)},\"batches\":{batchSum / Mathf.Max(1, frames.Count)},\"sprites\":{gm.Entities.ActiveSpriteCount},\"simAvgMs\":{simSum / Mathf.Max(1, frames.Count):F3},\"simMaxMs\":{simMax:F2},\"presentAvgMs\":{presSum / Mathf.Max(1, frames.Count):F3},\"presentMaxMs\":{presMax:F2},\"simSteps\":{simSteps},\"residentSheets\":{gm.Assets.ResidentSheetCount},\"gfxMemMB\":{(Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576f).ToString("F1")}}}");
                Debug.Log($"[Bench] W{w + 1} load {loadMs:F1}ms avg {avg:F2}ms p95 {p95:F2}ms max {max:F1}ms gc/frame {worldGc / Mathf.Max(1, frames.Count)}B batches {batchSum / Mathf.Max(1, frames.Count)} sim avg {simSum / Mathf.Max(1, frames.Count):F2}/max {simMax:F1}ms present avg {presSum / Mathf.Max(1, frames.Count):F3}/max {presMax:F2}ms steps {simSteps} state {gm.State} sheets {gm.Assets.ResidentSheetCount} gfx {Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576f:F1}MB");
            }
            allFrames.Sort();
            double tAvg = 0; foreach (double d in allFrames) tAvg += d;
            tAvg /= Mathf.Max(1, allFrames.Count);
            double tP95 = allFrames.Count > 0 ? allFrames[(int)(allFrames.Count * 0.95f)] : 0;
            long texMem = Profiler.GetAllocatedMemoryForGraphicsDriver();
            long monoUsed = Profiler.GetMonoUsedSizeLong();
            json.Append($"],\"botAsyncBudget\":{(System.Environment.GetEnvironmentVariable("SBB_BENCH_ASYNC") ?? GameManager.LiveBotBudget.ToString())},\"avgMs\":{tAvg:F3},\"p95Ms\":{tP95:F3},\"gcBytesPerFrame\":{totalGc / Mathf.Max(1, allFrames.Count)},\"gfxMemMB\":{texMem / 1048576f:F1},\"monoMB\":{monoUsed / 1048576f:F1},\"totalReservedMB\":{(Profiler.GetTotalReservedMemoryLong() / 1048576f).ToString("F1")}}}");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../perf"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, $"bench_{label}.json"), json.ToString());
            Debug.Log($"[Bench] TOTAL avg {tAvg:F2}ms p95 {tP95:F2}ms gfxMem {texMem / 1048576f:F1}MB mono {monoUsed / 1048576f:F1}MB");
            GameManager.FixedFrameDt = 0f;
            Assert.Greater(allFrames.Count, 0);
        }
    }
}
