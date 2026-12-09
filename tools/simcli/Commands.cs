using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using SuperBeetBoy.Bot;

namespace SuperBeetBoy.Cli
{
    public static class Commands
    {
        /// <summary>
        /// Designer loop: bot-plays a single world starting from its west entry with the powers the
        /// player would realistically own at that point (or an explicit --powers mask).
        /// </summary>
        public static int RunWorld(List<string> a)
        {
            int world = int.Parse(a[0]) - 1;
            string modeArg = Program.Arg(a, "--mode", "expert");
            BotMode mode = modeArg == "casual" ? BotMode.Casual : BotMode.Expert;
            GameProgress pr = ProgressAtWorld(world);
            string maskArg = Program.Arg(a, "--powers", null);
            if (maskArg != null) pr.unlockedPowersMask = Convert.ToInt32(maskArg, 2) | 1;
            if (a.Contains("--key")) pr.hasRootKey = true;
            bool noMed = a.Contains("--no-medallion");

            string overrideFile = Program.Arg(a, "--level-file", null);
            Func<string, string> loader = Program.LoadLevelText;
            if (overrideFile != null)
            {
                string wantId = WorldCatalog.Worlds[world].levelFile;
                loader = id => id == wantId ? File.ReadAllText(overrideFile) : Program.LoadLevelText(id);
            }
            GameSession s = new GameSession(loader, pr);
            BotPilot bot = new BotPilot(s, mode, uint.Parse(Program.Arg(a, "--seed", "1"))) { completionist = !noMed };
            s.LoadWorld(world, a.Contains("--from-east"), false);
            if (s.world.level.errors.Count > 0)
            {
                foreach (string e in s.world.level.errors) Console.WriteLine("level error: " + e);
                return 1;
            }
            bot.AfterStep(); // registers the WorldEnter event (level stats)
            bool trace = a.Contains("--trace");
            bot.onLog = line => Console.WriteLine(line);
            Stopwatch sw = Stopwatch.StartNew();
            int maxFrames = 60 * 60 * 8;
            int frames = 0;
            List<string> traceRows = new List<string>();
            while (!bot.finished && frames < maxFrames)
            {
                SimInput inp = bot.NextInput();
                s.Step(inp);
                bot.AfterStep();
                frames++;
                if (trace && frames % 15 == 0)
                    traceRows.Add($"{frames},{s.world.info.index},{s.world.p.x:F2},{s.world.p.y:F2},{s.world.p.hearts},{(s.world.hasBoss ? $"{s.world.boss.x:F1},{s.world.boss.y:F1},{s.world.boss.state},{s.world.boss.hp},{s.world.boss.awake}" : "")}");
                if (s.WorldIndex != world) break; // left the world
            }
            sw.Stop();
            BotWorldStats st = bot.stats[world];
            bool cleared = s.WorldIndex != world || (WorldCatalog.Worlds[world].bossId == 5 && s.progress.gameCleared);
            Console.WriteLine();
            Console.WriteLine($"RESULT W{world + 1} {WorldCatalog.Worlds[world].name}: {(cleared ? "CLEARED" : "NOT CLEARED")} " +
                              $"time={st.Seconds:F1}s dmg={st.damage} falls={st.hazards} deaths={st.deaths} jumps={st.jumps} kills={st.kills} " +
                              $"coins={st.coins}/{st.coinsAvailable} medallion={(st.medallion ? "yes" : "no")} relic={(st.relic ? "yes" : "-")} boss={(st.boss ? "yes" : "-")} " +
                              $"engaged={(st.frames > 0 ? st.engagedFrames / (float)st.frames : 0):P0} quiet={st.longestQuiet / 60f:F1}s plans={st.plans} cpu={sw.ElapsedMilliseconds}ms");
            foreach (string n in st.notes) Console.WriteLine("  note: " + n);
            if (trace) File.WriteAllLines(Program.Arg(a, "--trace-file", "trace.csv"), traceRows);
            return cleared ? 0 : 3;
        }

        /// <summary>Prints the level with cells the bot's nav field considers connected to the east exit (or --to x,y) marked '+'.</summary>
        public static int Reach(List<string> a)
        {
            int world = int.Parse(a[0]) - 1;
            GameProgress pr = ProgressAtWorld(world);
            string maskArg = Program.Arg(a, "--powers", null);
            if (maskArg != null) pr.unlockedPowersMask = Convert.ToInt32(maskArg, 2) | 1;
            if (a.Contains("--key")) pr.hasRootKey = true;
            string overrideFile = Program.Arg(a, "--level-file", null);
            string wantId = WorldCatalog.Worlds[world].levelFile;
            Func<string, string> loader = overrideFile == null ? Program.LoadLevelText : (id => id == wantId ? File.ReadAllText(overrideFile) : Program.LoadLevelText(id));
            GameSession s = new GameSession(loader, pr);
            s.LoadWorld(world, false, false);
            WorldSim w = s.world;
            List<int> cells = new List<int>();
            string to = Program.Arg(a, "--to", null);
            if (to != null)
            {
                string[] xy = to.Split(',');
                cells.Add(int.Parse(xy[1]) * w.width + int.Parse(xy[0]));
            }
            else for (int y = 0; y < w.height; y++) if (!w.IsSolidTile(w.width - 1, y)) cells.Add(y * w.width + w.width - 1);
            NavField f = NavField.Build(w, cells);
            string[] rows = w.level.id == null ? new string[0] : null;
            for (int y = w.height - 1; y >= 0; y--)
            {
                char[] line = new char[w.width];
                for (int x = 0; x < w.width; x++)
                {
                    Tile t = w.Get(x, y);
                    char c = TileInfo.IsSolid(t) ? '#' : t == Tile.Lava ? 'L' : TileInfo.IsWater(t) ? '~' : TileInfo.IsOneWay(t) ? '=' : '.';
                    if (f.At(x, y) < NavField.Inf) c = c == '~' ? 'w' : '+';
                    if ((int)Math.Floor(w.p.x) == x && (int)Math.Floor(w.p.y) == y) c = 'P';
                    line[x] = c;
                }
                Console.WriteLine(new string(line));
            }
            Console.WriteLine($"player cell dist = {f.Sample(w.p.x, w.p.y)}");
            return 0;
        }

        /// <summary>Approximate progress state when first arriving at a world on the critical path.</summary>
        public static GameProgress ProgressAtWorld(int world)
        {
            GameProgress pr = new GameProgress();
            for (int i = 0; i < world; i++)
            {
                WorldInfo wi = WorldCatalog.Worlds[i];
                if (wi.relic != PowerType.Base) pr.UnlockPower(wi.relic);
                if (wi.grantsRootKey) pr.hasRootKey = true;
                if (wi.bossId > 0) pr.DefeatBoss(wi.bossId);
                pr.Discover(i);
            }
            int bosses = 0;
            for (int id = 1; id <= 4; id++) if (pr.BossDefeated(id)) bosses++;
            pr.maxHearts = 3 + bosses;
            pr.hearts = pr.maxHearts;
            return pr;
        }

        public static int RunPlaythrough(List<string> a)
        {
            string modeArg = Program.Arg(a, "--mode", "both");
            uint seed = uint.Parse(Program.Arg(a, "--seed", "1"));
            string reportBase = Program.Arg(a, "--report", null);
            BotPilot expert = null, casual = null;
            if (modeArg == "expert" || modeArg == "both") expert = RunFull(BotMode.Expert, seed, a);
            if (modeArg == "casual" || modeArg == "both") casual = RunFull(BotMode.Casual, seed, a);

            List<FunReport.Row> rows = FunReport.Build(expert, casual);
            string md = FunReport.ToMarkdown(rows, expert, casual);
            Console.WriteLine();
            Console.WriteLine(md);
            if (reportBase != null)
            {
                File.WriteAllText(reportBase + ".md", md);
                File.WriteAllText(reportBase + ".json", FunReport.ToJson(rows, expert, casual));
                if (expert != null) File.WriteAllLines(reportBase + ".expert.log", expert.log);
                if (casual != null) File.WriteAllLines(reportBase + ".casual.log", casual.log);
                Console.WriteLine($"wrote {reportBase}.md/.json");
            }
            bool ok = expert == null || expert.failure == null;
            return ok ? 0 : 3;
        }

        private static BotPilot RunFull(BotMode mode, uint seed, List<string> a)
        {
            GameSession s = new GameSession(Program.LoadLevelText);
            s.StartNew();
            BotPilot bot = new BotPilot(s, mode, seed) { completionist = mode == BotMode.Expert && !a.Contains("--no-medallions") };
            bool verbose = a.Contains("--verbose");
            bot.onLog = line => { if (verbose || line.Contains("entered") || line.Contains("FAIL") || line.Contains("VICTORY") || line.Contains("relic") || line.Contains("boss")) Console.WriteLine($"[{mode}] {line}"); };
            Stopwatch sw = Stopwatch.StartNew();
            long maxFrames = 60L * 60 * 120;
            while (!bot.finished && bot.totalFrames < maxFrames)
            {
                SimInput inp = bot.NextInput();
                s.Step(inp);
                bot.AfterStep();
            }
            if (!bot.finished) bot.failure = "global frame cap reached";
            Console.WriteLine($"[{mode}] finished in {bot.totalFrames / 60f:F0}s game time, {sw.Elapsed.TotalSeconds:F1}s CPU, failure={bot.failure ?? "none"}");
            return bot;
        }
    }
}
