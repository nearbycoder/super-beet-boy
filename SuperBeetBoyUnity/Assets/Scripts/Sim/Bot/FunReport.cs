using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SuperBeetBoy.Bot
{
    /// <summary>
    /// Turns bot telemetry into a per-world "is this fun?" scorecard.
    /// Heuristics (tuned for a fast, precise 2D platformer):
    ///  - Pacing: engagement (frames with an enemy, hazard, pickup or airborne challenge nearby) >= 70%,
    ///    no quiet stretch longer than 5 s.
    ///  - Length: expert clear 35-160 s per world (boss worlds may run longer).
    ///  - Variety: at least 3 distinct enemy types met in worlds 3+, power usage once powers exist.
    ///  - Difficulty curve: casual-bot damage should rise gently by act; spikes > 2.2x the act average are flagged.
    ///  - Fairness: the expert bot should take (almost) no unavoidable damage; any death or hazard fall for the
    ///    expert means a likely unfair/blind setup.
    /// </summary>
    public static class FunReport
    {
        public sealed class Row
        {
            public int world;
            public string name;
            public BotWorldStats expert;
            public BotWorldStats casual;
            public float engagement;
            public float quietSeconds;
            public int enemyTypes;
            public float score;
            public readonly List<string> flags = new List<string>();
        }

        public static List<Row> Build(BotPilot expert, BotPilot casual)
        {
            List<Row> rows = new List<Row>();
            for (int i = 0; i < WorldCatalog.WorldCount; i++)
            {
                BotWorldStats e = expert?.stats[i];
                BotWorldStats c = casual?.stats[i];
                BotWorldStats basis = e ?? c;
                if (basis == null || basis.frames == 0) continue;
                Row r = new Row { world = i, name = WorldCatalog.Worlds[i].name, expert = e, casual = c };
                r.engagement = basis.frames > 0 ? basis.engagedFrames / (float)basis.frames : 0f;
                r.quietSeconds = basis.longestQuiet / 60f;
                r.enemyTypes = CountBits(basis.enemyTypesMask);
                rows.Add(r);
            }

            // Difficulty curve from casual damage per minute
            Dictionary<int, List<float>> byAct = new Dictionary<int, List<float>>();
            foreach (Row r in rows)
            {
                if (r.casual == null || r.casual.frames == 0) continue;
                int act = WorldCatalog.Worlds[r.world].act;
                if (!byAct.ContainsKey(act)) byAct[act] = new List<float>();
                byAct[act].Add(DamagePerMinute(r.casual));
            }

            foreach (Row r in rows)
            {
                WorldInfo info = WorldCatalog.Worlds[r.world];
                BotWorldStats b = r.expert ?? r.casual;
                float secs = b.Seconds;
                float score = 100f;

                if (r.engagement < 0.70f) { r.flags.Add($"PACING engagement {r.engagement:P0}"); score -= (0.70f - r.engagement) * 120f; }
                if (r.quietSeconds > 5f) { r.flags.Add($"QUIET {r.quietSeconds:F1}s with nothing happening"); score -= (r.quietSeconds - 5f) * 4f; }
                float maxLen = info.bossId > 0 ? 220f : 160f;
                if (r.expert != null && r.expert.frames > 0)
                {
                    if (r.expert.Seconds < 30f) { r.flags.Add($"SHORT {r.expert.Seconds:F0}s"); score -= 10f; }
                    if (r.expert.Seconds > maxLen) { r.flags.Add($"LONG {r.expert.Seconds:F0}s"); score -= 10f; }
                    if (r.expert.deaths > 0 || r.expert.hazards > 0) { r.flags.Add($"UNFAIR expert bot lost {r.expert.deaths} lives / {r.expert.hazards} falls"); score -= 15f; }
                    if (r.expert.stuck > 0) { r.flags.Add($"NAV expert bot got stuck x{r.expert.stuck}"); score -= 5f * r.expert.stuck; }
                    if (r.expert.jumps < 12) { r.flags.Add($"FLAT only {r.expert.jumps} jumps"); score -= 10f; }
                }
                if (r.world >= 2 && r.enemyTypes < 3) { r.flags.Add($"VARIETY only {r.enemyTypes} enemy types met"); score -= 8f; }
                if (r.casual != null && r.casual.frames > 0)
                {
                    float dpm = DamagePerMinute(r.casual);
                    if (byAct.TryGetValue(info.act, out List<float> list) && list.Count > 1)
                    {
                        float avg = 0f; foreach (float v in list) avg += v; avg /= list.Count;
                        if (dpm > avg * 2.2f && dpm > 2f) { r.flags.Add($"SPIKE casual damage {dpm:F1}/min vs act avg {avg:F1}"); score -= 10f; }
                    }
                    float cap = 1.5f + info.act * 1.2f;
                    if (dpm > cap) { r.flags.Add($"HARSH casual damage {dpm:F1}/min (cap {cap:F1})"); score -= 8f; }
                    if (r.casual.deaths > 1 + info.act / 2) { r.flags.Add($"DEATHS casual bot died {r.casual.deaths}x"); score -= 6f * r.casual.deaths; }
                }
                if (b.notes.Count > 0) foreach (string n in b.notes) r.flags.Add("NOTE " + n);
                r.score = Math.Max(0f, Math.Min(100f, score));
            }
            return rows;
        }

        public static float DamagePerMinute(BotWorldStats s) => s.frames <= 0 ? 0f : (s.damage + s.hazards * 1f) / (s.frames / 3600f);

        private static int CountBits(int v)
        {
            int n = 0;
            while (v != 0) { n += v & 1; v >>= 1; }
            return n;
        }

        public static string ToMarkdown(List<Row> rows, BotPilot expert, BotPilot casual)
        {
            StringBuilder sb = new StringBuilder();
            CultureInfo ic = CultureInfo.InvariantCulture;
            sb.AppendLine("# Super Beet Boy - Bot Playtest Report");
            sb.AppendLine();
            if (expert != null) sb.AppendLine($"- Expert bot: {(expert.failure == null ? "cleared the game" : "FAILED: " + expert.failure)} in {expert.totalFrames / 60f:F0}s game time, medallions {expert.session.progress.MedallionCount}/20, relics {expert.session.progress.PowerCount}/6");
            if (casual != null) sb.AppendLine($"- Casual bot: {(casual.failure == null ? "cleared the game" : "stopped: " + casual.failure)} in {casual.totalFrames / 60f:F0}s game time, deaths {casual.session.progress.deaths}");
            sb.AppendLine();
            sb.AppendLine("| W | World | Expert s | Casual s | Casual dmg | Casual deaths | Engaged | Longest quiet | Enemy types | Jumps | Kills | Coins | Score | Flags |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|");
            foreach (Row r in rows)
            {
                BotWorldStats e = r.expert, c = r.casual;
                string es = e != null && e.frames > 0 ? e.Seconds.ToString("F0", ic) : "-";
                string cs = c != null && c.frames > 0 ? c.Seconds.ToString("F0", ic) : "-";
                string cd = c != null && c.frames > 0 ? (c.damage + c.hazards).ToString(ic) : "-";
                string cdt = c != null && c.frames > 0 ? c.deaths.ToString(ic) : "-";
                BotWorldStats b = e ?? c;
                sb.AppendLine($"| {r.world + 1} | {r.name} | {es} | {cs} | {cd} | {cdt} | {r.engagement:P0} | {r.quietSeconds:F1}s | {r.enemyTypes} | {b.jumps} | {b.kills} | {b.coins}/{b.coinsAvailable} | {r.score:F0} | {string.Join("; ", r.flags)} |");
            }
            return sb.ToString();
        }

        public static string ToJson(List<Row> rows, BotPilot expert, BotPilot casual)
        {
            StringBuilder sb = new StringBuilder();
            CultureInfo ic = CultureInfo.InvariantCulture;
            sb.Append("{\n");
            if (expert != null) sb.Append($"  \"expert\": {{\"cleared\": {(expert.failure == null ? "true" : "false")}, \"failure\": {Q(expert.failure)}, \"seconds\": {(expert.totalFrames / 60f).ToString("F1", ic)}, \"medallions\": {expert.session.progress.MedallionCount}, \"relics\": {expert.session.progress.PowerCount}}},\n");
            if (casual != null) sb.Append($"  \"casual\": {{\"cleared\": {(casual.failure == null ? "true" : "false")}, \"failure\": {Q(casual.failure)}, \"seconds\": {(casual.totalFrames / 60f).ToString("F1", ic)}, \"deaths\": {casual.session.progress.deaths}}},\n");
            sb.Append("  \"worlds\": [\n");
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                sb.Append("    {");
                sb.Append($"\"world\": {r.world + 1}, \"name\": {Q(r.name)}, \"score\": {r.score.ToString("F1", ic)}, \"engagement\": {r.engagement.ToString("F3", ic)}, \"quietSeconds\": {r.quietSeconds.ToString("F2", ic)}, \"enemyTypes\": {r.enemyTypes}, ");
                sb.Append($"\"expert\": {StatsJson(r.expert, ic)}, \"casual\": {StatsJson(r.casual, ic)}, ");
                sb.Append("\"flags\": [");
                for (int f = 0; f < r.flags.Count; f++) sb.Append((f > 0 ? ", " : "") + Q(r.flags[f]));
                sb.Append("]}");
                sb.Append(i < rows.Count - 1 ? ",\n" : "\n");
            }
            sb.Append("  ]\n}\n");
            return sb.ToString();
        }

        private static string StatsJson(BotWorldStats s, CultureInfo ic)
        {
            if (s == null || s.frames == 0) return "null";
            return $"{{\"seconds\": {s.Seconds.ToString("F1", ic)}, \"damage\": {s.damage}, \"hazards\": {s.hazards}, \"deaths\": {s.deaths}, \"stomps\": {s.stomps}, \"kills\": {s.kills}, " +
                   $"\"coins\": {s.coins}, \"coinsAvailable\": {s.coinsAvailable}, \"blocks\": {s.blocks}, \"jumps\": {s.jumps}, \"powerUses\": {s.powerUses}, \"bossHits\": {s.bossHits}, " +
                   $"\"medallion\": {(s.medallion ? "true" : "false")}, \"plans\": {s.plans}, \"expansions\": {s.expansions}, \"stuck\": {s.stuck}}}";
        }

        private static string Q(string s)
        {
            if (s == null) return "null";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }
}
