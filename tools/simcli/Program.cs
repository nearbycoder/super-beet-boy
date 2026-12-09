using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SuperBeetBoy.Cli
{
    /// <summary>
    /// Headless entry point for the deterministic simulation + playtest bot.
    ///   phys                       measure jump arcs (level design reference)
    ///   check [N|all]              parse levels, report errors & content counts
    ///   play [--from N] [--to M] [--mode expert|casual] [--seed S] [--report file] [--trace]
    ///   world N [--powers mask]    bot-run one world with a given power set (designer loop)
    /// </summary>
    public static class Program
    {
        public static string LevelDir = "";

        public static int Main(string[] args)
        {
            List<string> rest = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--levels" && i + 1 < args.Length) { LevelDir = args[++i]; continue; }
                rest.Add(args[i]);
            }
            if (rest.Count == 0) { Console.WriteLine("commands: phys | check | world | play"); return 1; }
            string cmd = rest[0];
            rest.RemoveAt(0);
            try
            {
                switch (cmd)
                {
                    case "phys": return Phys();
                    case "check": return Check(rest);
                    case "world": return Commands.RunWorld(rest);
                    case "reach": return Commands.Reach(rest);
                    case "play": return Commands.RunPlaythrough(rest);
                    default: Console.WriteLine("unknown command " + cmd); return 1;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 2;
            }
        }

        public static string LoadLevelText(string file)
        {
            string path = Path.Combine(LevelDir, file + ".txt");
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public static string Arg(List<string> a, string name, string def)
        {
            int i = a.IndexOf(name);
            return i >= 0 && i + 1 < a.Count ? a[i + 1] : def;
        }

        private static int Check(List<string> a)
        {
            int bad = 0;
            for (int w = 0; w < WorldCatalog.WorldCount; w++)
            {
                if (a.Count > 0 && a[0] != "all" && int.Parse(a[0]) != w + 1) continue;
                WorldInfo info = WorldCatalog.Worlds[w];
                string text = LoadLevelText(info.levelFile);
                if (text == null) { Console.WriteLine($"W{w + 1,2} {info.name}: MISSING"); bad++; continue; }
                LevelData lv = LevelParser.Parse(text, info.levelFile);
                Console.WriteLine($"W{w + 1,2} {lv.name,-30} {lv.width}x{lv.height} enemies={lv.Count(SpawnKind.Enemy)} coins={lv.Count(SpawnKind.Coin)} " +
                                  $"gates={lv.Count(SpawnKind.Gate)} shrines={lv.Count(SpawnKind.Checkpoint)} med={lv.Count(SpawnKind.Medallion)} relic={lv.Count(SpawnKind.Relic)} " +
                                  $"boss={lv.Count(SpawnKind.Boss)} errors={lv.errors.Count}");
                foreach (string e in lv.errors.Take(8)) Console.WriteLine("    ! " + e);
                if (lv.errors.Count > 0) bad++;
            }
            return bad == 0 ? 0 : 1;
        }

        /// <summary>Measures jump height/distance on a flat test level so designers know the real reach.</summary>
        private static int Phys()
        {
            string row = new string('.', 80);
            string ground = new string('#', 80);
            string text = "name: phys\n---\n" + string.Join("\n", Enumerable.Repeat(row, 14)) + "\n" + "P" + row.Substring(1) + "\n" + ground + "\n" + ground;
            LevelData lv = LevelParser.Parse(text, "phys");
            void Measure(string label, bool run, int holdFrames)
            {
                WorldSim w = new WorldSim(lv, WorldCatalog.Worlds[0], new GameProgress(), false);
                // run up to speed
                for (int i = 0; i < 90; i++) w.Step(SimInput.Make(1, false, run));
                float x0 = w.p.x, y0 = w.p.y, peak = y0;
                int f = 0;
                w.Step(SimInput.Make(1, true, run));
                while (f < 300)
                {
                    f++;
                    w.Step(SimInput.Make(1, f < holdFrames, run));
                    peak = Math.Max(peak, w.p.y);
                    if (w.p.grounded) break;
                }
                Console.WriteLine($"{label,-26} height={peak - y0:F2} tiles  distance={w.p.x - x0:F2} tiles  airtime={f / 60f:F2}s");
            }
            Measure("walk full jump", false, 999);
            Measure("run full jump", true, 999);
            Measure("run tap jump (6f)", true, 6);
            Measure("walk tap jump (6f)", false, 6);
            Measure("run half jump (14f)", true, 14);
            return 0;
        }
    }
}
