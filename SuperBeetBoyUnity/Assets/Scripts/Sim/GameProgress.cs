using System;
using System.Collections.Generic;

namespace SuperBeetBoy
{
    /// <summary>
    /// Persistent run state (the save file). Plain serializable fields so Unity's JsonUtility
    /// can round-trip it; no engine types.
    /// </summary>
    [Serializable]
    public class GameProgress
    {
        public int version = 2;
        public int currentWorld;
        public int checkpointWorld;
        public float checkpointX = -1f;
        public float checkpointY = -1f;
        public int unlockedPowersMask = 1;
        public int equippedPower;
        public bool hasRootKey;
        public int bossesDefeatedMask;
        public int medallionsMask;
        public int discoveredWorldsMask = 1;
        public int checkpointWorldsMask;
        public int maxHearts = 3;
        public int hearts = 3;
        public int coins;
        public int score;
        public int deaths;
        public float playTimeSeconds;
        public bool seenIntro;
        public bool gameCleared;
        public List<string> openedGates = new List<string>();
        public List<string> readSigns = new List<string>();
        public List<string> heartContainers = new List<string>();

        public bool HasPower(PowerType p) => (unlockedPowersMask & (1 << (int)p)) != 0;
        public void UnlockPower(PowerType p) => unlockedPowersMask |= 1 << (int)p;

        public int PowerCount
        {
            get
            {
                int n = 0;
                for (int i = 1; i <= 6; i++) if ((unlockedPowersMask & (1 << i)) != 0) n++;
                return n;
            }
        }

        public bool HasMedallion(int world) => (medallionsMask & (1 << world)) != 0;
        public void AddMedallion(int world) => medallionsMask |= 1 << world;

        public int MedallionCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < 20; i++) if ((medallionsMask & (1 << i)) != 0) n++;
                return n;
            }
        }

        public bool BossDefeated(int bossId) => (bossesDefeatedMask & (1 << bossId)) != 0;
        public void DefeatBoss(int bossId) => bossesDefeatedMask |= 1 << bossId;

        public bool IsDiscovered(int world) => (discoveredWorldsMask & (1 << world)) != 0;
        public void Discover(int world) => discoveredWorldsMask |= 1 << world;

        public bool HasCheckpointIn(int world) => (checkpointWorldsMask & (1 << world)) != 0;

        public bool GateOpened(string id) => openedGates.Contains(id);
        public void OpenGate(string id)
        {
            if (!openedGates.Contains(id)) openedGates.Add(id);
        }

        public bool CanOpen(GateType gate)
        {
            if (gate == GateType.None) return true;
            if (gate == GateType.FinalCitadelGate) return hasRootKey;
            return HasPower(WorldCatalog.RequiredPowerForGate(gate));
        }

        public GameProgress Clone()
        {
            GameProgress c = (GameProgress)MemberwiseClone();
            c.openedGates = new List<string>(openedGates);
            c.readSigns = new List<string>(readSigns);
            c.heartContainers = new List<string>(heartContainers);
            return c;
        }
    }
}
