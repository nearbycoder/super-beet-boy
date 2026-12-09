using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using SuperBeetBoy;
using SuperBeetBoy.Bot;

/// <summary>
/// Simulation micro-benchmark. For every authored world: record the expert bot's inputs, then replay them on a fresh
/// sim and time pure WorldSim.Step (µs/step, bytes allocated/step), WorldSim.Clone (planner hot path), and the bot's
/// planning throughput. Usage: simbench <levelsDir> [label]
/// </summary>
public static class Bench
{
    public static int Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "SuperBeetBoyUnity/Assets/Resources/Levels";
        string label = args.Length > 1 ? args[1] : "local";
        Func<string, string> load = id => { string p = Path.Combine(dir, id + ".txt"); return File.Exists(p) ? File.ReadAllText(p) : null; };
        var rows = new List<string>();
        double tStep = 0, tClone = 0, tAlloc = 0, tPlanMs = 0, tPlanFrames = 0, tWorst = 0; int n = 0, tOver = 0;
        for (int w = 0; w < WorldCatalog.WorldCount; w++)
        {
            if (load(WorldCatalog.Worlds[w].levelFile) == null) continue;
            GameProgress pr = Progress(w);
            // 1) record
            GameSession s = new GameSession(load, pr.Clone());
            s.LoadWorld(w, false, false);
            BotPilot bot = new BotPilot(s, BotMode.Expert, 1) { completionist = false, asyncBudget = int.TryParse(Environment.GetEnvironmentVariable("BENCH_ASYNC"), out int ab) ? ab : 0 };
            bot.AfterStep();
            var inputs = new List<SimInput>(20000);
            Stopwatch sw = Stopwatch.StartNew();
            Stopwatch one = new Stopwatch();
            double worstPlan = 0; int over8 = 0;
            long botAlloc0 = GC.GetAllocatedBytesForCurrentThread();
            while (s.world.info.index == w && inputs.Count < 60 * 240 && !s.world.victory)
            {
                one.Restart();
                SimInput inp = bot.NextInput();
                double ms1 = one.Elapsed.TotalMilliseconds;
                if (ms1 > worstPlan) worstPlan = ms1;
                if (ms1 > 8.0) over8++;
                inputs.Add(inp);
                s.Step(inp);
                bot.AfterStep();
            }
            double planMs = sw.Elapsed.TotalMilliseconds;
            long botAllocPerFrame = (GC.GetAllocatedBytesForCurrentThread() - botAlloc0) / Math.Max(1, inputs.Count);

            // 2) replay: pure sim step cost
            LevelData lv = s.GetLevel(w);
            double best = double.MaxValue; long alloc = 0;
            for (int rep = 0; rep < 3; rep++)
            {
                WorldSim sim = new WorldSim(lv, WorldCatalog.Worlds[w], pr.Clone(), false);
                sim.recordEvents = true;
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                sw.Restart();
                foreach (SimInput inp in inputs) { sim.Step(inp); if (sim.exitDir != 0 || sim.playerDead) break; }
                double us = sw.Elapsed.TotalMilliseconds * 1000.0 / inputs.Count;
                alloc = (GC.GetAllocatedBytesForCurrentThread() - a0) / Math.Max(1, inputs.Count);
                best = Math.Min(best, us);
            }

            // 3) clone cost (bot planner hot path)
            WorldSim root = new WorldSim(lv, WorldCatalog.Worlds[w], pr.Clone(), false);
            for (int i = 0; i < Math.Min(600, inputs.Count); i++) root.Step(inputs[i]);
            sw.Restart();
            const int clones = 20000;
            for (int i = 0; i < clones; i++) { WorldSim c = root.Clone(); c.Step(inputs[Math.Min(inputs.Count - 1, 600)]); }
            double cloneUs = sw.Elapsed.TotalMilliseconds * 1000.0 / clones;

            rows.Add($"{{\"world\":{w + 1},\"frames\":{inputs.Count},\"stepUs\":{best:F2},\"allocPerStep\":{alloc},\"cloneStepUs\":{cloneUs:F2},\"botMsPerSimSecond\":{planMs / (inputs.Count / 60.0):F1},\"worstPlanMs\":{worstPlan:F1},\"framesOver8ms\":{over8},\"botAllocPerFrame\":{botAllocPerFrame}}}");
            Console.WriteLine($"W{w + 1,2} frames={inputs.Count,5} step={best,6:F2}us alloc/step={alloc,5}B clone+step={cloneUs,6:F2}us bot={planMs / (inputs.Count / 60.0),6:F1}ms/sim-s worstPlan={worstPlan,6:F1}ms over8ms={over8} botAlloc/frame={botAllocPerFrame / 1024}KB");
            tWorst = Math.Max(tWorst, worstPlan); tOver += over8;
            tStep += best; tClone += cloneUs; tAlloc += alloc; tPlanMs += planMs; tPlanFrames += inputs.Count; n++;
        }
        string summary = $"{{\"label\":\"{label}\",\"worlds\":[{string.Join(",", rows)}],\"avgStepUs\":{tStep / n:F2},\"avgCloneStepUs\":{tClone / n:F2},\"avgAllocPerStep\":{tAlloc / n:F0},\"botMsPerSimSecond\":{tPlanMs / (tPlanFrames / 60.0):F1},\"worstPlanMs\":{tWorst:F1},\"framesOver8ms\":{tOver}}}";
        Directory.CreateDirectory("perf");
        File.WriteAllText($"perf/simbench_{label}.json", summary);
        Console.WriteLine($"AVG step={tStep / n:F2}us clone+step={tClone / n:F2}us alloc/step={tAlloc / n:F0}B bot={tPlanMs / (tPlanFrames / 60.0):F1}ms/sim-s worstPlan={tWorst:F1}ms over8ms={tOver}");
        return 0;
    }

    private static GameProgress Progress(int world)
    {
        GameProgress pr = new GameProgress();
        for (int i = 0; i < world; i++)
        {
            WorldInfo wi = WorldCatalog.Worlds[i];
            if (wi.relic != PowerType.Base) pr.UnlockPower(wi.relic);
            if (wi.bossId > 0) pr.DefeatBoss(wi.bossId);
            if (wi.grantsRootKey) pr.hasRootKey = true;
            pr.Discover(i);
        }
        return pr;
    }
}
