using System;
using System.Collections.Generic;

namespace SuperBeetBoy
{
    /// <summary>
    /// Owns the persistent <see cref="GameProgress"/> and the active <see cref="WorldSim"/>.
    /// Handles world-to-world travel, checkpoints, deaths, fast travel and committing pickups to the save.
    /// Shared verbatim by the Unity runtime and the headless bot.
    /// </summary>
    public sealed class GameSession
    {
        public const int MaxHeartCap = 10;

        public GameProgress progress;
        public WorldSim world;
        public readonly List<SimEvent> events = new List<SimEvent>(64);
        public bool saveRequested;
        public bool victoryPending;
        public int respawnCount;

        private readonly Func<string, string> _loadLevelText;
        private readonly LevelData[] _cache = new LevelData[WorldCatalog.WorldCount];

        public GameSession(Func<string, string> loadLevelText, GameProgress progress = null)
        {
            _loadLevelText = loadLevelText;
            this.progress = progress ?? new GameProgress();
        }

        public int WorldIndex => world != null ? world.info.index : progress.currentWorld;

        public LevelData GetLevel(int index)
        {
            if (_cache[index] != null) return _cache[index];
            WorldInfo info = WorldCatalog.Worlds[index];
            string text = _loadLevelText(info.levelFile) ?? "";
            LevelData lv = LevelParser.Parse(text, info.levelFile);
            _cache[index] = lv;
            return lv;
        }

        public void InvalidateLevelCache()
        {
            for (int i = 0; i < _cache.Length; i++) _cache[i] = null;
        }

        public void StartNew()
        {
            progress = new GameProgress();
            LoadWorld(0, false, false);
        }

        public void Continue()
        {
            int w = progress.checkpointX >= 0 ? progress.checkpointWorld : progress.currentWorld;
            LoadWorld(w, false, progress.checkpointX >= 0);
        }

        public void LoadWorld(int index, bool fromEast, bool atCheckpoint)
        {
            index = Math.Max(0, Math.Min(WorldCatalog.WorldCount - 1, index));
            progress.currentWorld = index;
            progress.Discover(index);
            progress.maxHearts = ComputeMaxHearts();
            if (progress.hearts <= 0) progress.hearts = progress.maxHearts;
            world = new WorldSim(GetLevel(index), WorldCatalog.Worlds[index], progress, fromEast);

            if (atCheckpoint && progress.checkpointWorld == index && progress.checkpointX >= 0)
            {
                world.p.x = progress.checkpointX;
                world.p.y = progress.checkpointY;
                world.p.safeX = world.p.x;
                world.p.safeY = world.p.y;
                // mark nearest shrine as already lit so we don't re-trigger it
                for (int i = 0; i < world.checkpoints.Length; i++)
                {
                    if (Math.Abs(world.checkpoints[i].x - world.p.x) < 1.5f && Math.Abs(world.checkpoints[i].y - world.p.y) < 2f)
                        world.lastCheckpoint = i;
                }
            }
            else
            {
                // Entering a world acts as a soft checkpoint so deaths never bounce you back a whole world.
                progress.checkpointWorld = index;
                progress.checkpointX = world.p.x;
                progress.checkpointY = world.p.y;
            }
            events.Add(new SimEvent(SimEventType.WorldEnter, world.p.x, world.p.y, index, fromEast ? 1 : 0));
        }

        /// <summary>Fast travel to a world's shrine (map screen).</summary>
        public bool FastTravel(int index)
        {
            if (!progress.IsDiscovered(index)) return false;
            LoadWorld(index, false, false);
            if (world.checkpoints.Length > 0)
            {
                // Arrive at the shrine nearest the world's entrance so every part of the world is a short walk away.
                int ci = 0;
                for (int i = 1; i < world.checkpoints.Length; i++)
                    if (world.checkpoints[i].x < world.checkpoints[ci].x) ci = i;
                V2 c = world.checkpoints[ci];
                world.p.x = c.x;
                world.p.y = c.y;
                world.p.safeX = c.x;
                world.p.safeY = c.y;
                world.lastCheckpoint = ci;
                progress.checkpointX = c.x;
                progress.checkpointY = c.y;
            }
            return true;
        }

        public int ComputeMaxHearts()
        {
            int bosses = 0;
            for (int id = 1; id <= 4; id++) if (progress.BossDefeated(id)) bosses++;
            return Math.Min(MaxHeartCap, 3 + bosses + progress.MedallionCount / 4);
        }

        public void Step(SimInput input)
        {
            events.Clear();
            if (world == null) return;
            world.Step(input);
            progress.playTimeSeconds += Phys.Dt;

            List<SimEvent> wev = world.events;
            for (int i = 0; i < wev.Count; i++)
            {
                SimEvent e = wev[i];
                events.Add(e);
                Commit(e);
            }

            progress.hearts = world.p.hearts;
            progress.coins = world.p.coins;
            progress.equippedPower = (int)world.p.equipped;
            progress.unlockedPowersMask |= world.p.unlockedMask;

            if (world.exitDir != 0)
            {
                int next = world.info.index + world.exitDir;
                bool fromEast = world.exitDir < 0;
                saveRequested = true;
                LoadWorld(next, fromEast, false);
            }
            else if (world.playerDead)
            {
                progress.deaths++;
                respawnCount++;
                progress.coins = Math.Max(0, progress.coins - 10);
                progress.hearts = ComputeMaxHearts();
                int w = progress.checkpointX >= 0 ? progress.checkpointWorld : progress.currentWorld;
                LoadWorld(w, false, progress.checkpointX >= 0);
                events.Add(new SimEvent(SimEventType.Respawn, world.p.x, world.p.y, w));
            }
        }

        private void Commit(SimEvent e)
        {
            switch (e.type)
            {
                case SimEventType.RelicGet:
                    progress.UnlockPower((PowerType)e.a);
                    progress.equippedPower = e.a;
                    saveRequested = true;
                    break;
                case SimEventType.MedallionGet:
                {
                    int before = ComputeMaxHearts();
                    progress.AddMedallion(e.a);
                    int after = ComputeMaxHearts();
                    if (after > before)
                    {
                        world.p.maxHearts = after;
                        world.p.hearts = after;
                        events.Add(new SimEvent(SimEventType.MaxHeartUp, e.x, e.y, after));
                    }
                    saveRequested = true;
                    break;
                }
                case SimEventType.KeyGet:
                    progress.hasRootKey = true;
                    saveRequested = true;
                    break;
                case SimEventType.Checkpoint:
                    progress.checkpointWorld = world.info.index;
                    progress.checkpointX = world.checkpoints[e.a].x;
                    progress.checkpointY = world.checkpoints[e.a].y;
                    progress.checkpointWorldsMask |= 1 << world.info.index;
                    saveRequested = true;
                    break;
                case SimEventType.GateOpen:
                    progress.OpenGate(world.GateId(e.a));
                    saveRequested = true;
                    break;
                case SimEventType.BossDefeated:
                    progress.DefeatBoss(e.a);
                    if (e.a == 5)
                    {
                        progress.gameCleared = true;
                        victoryPending = true;
                        events.Add(new SimEvent(SimEventType.Victory, e.x, e.y));
                    }
                    else
                    {
                        world.p.maxHearts = ComputeMaxHearts();
                        world.p.hearts = world.p.maxHearts;
                        events.Add(new SimEvent(SimEventType.MaxHeartUp, e.x, e.y, world.p.maxHearts));
                    }
                    saveRequested = true;
                    break;
                case SimEventType.SignRead:
                {
                    string id = $"{world.level.id}:{e.a}";
                    if (!progress.readSigns.Contains(id)) progress.readSigns.Add(id);
                    break;
                }
                case SimEventType.EnemyDefeated:
                    progress.score += e.b;
                    break;
                case SimEventType.Coin:
                case SimEventType.Gem:
                    progress.score += e.a * 10;
                    break;
            }
        }
    }
}
