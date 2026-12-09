using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SuperBeetBoy
{
    [Serializable]
    public class SaveData
    {
        public int currentWorldIndex;
        public int lastShrineWorldIndex;
        public float shrineX = 4f;
        public float shrineY = 3f;
        public int unlockedPowersMask = 1; // bit 0 = Base always unlocked
        public int equippedPower = 0;
        public bool hasRootKey;
        public bool bossDefeated;
        public bool seenOpeningIntro;
        public int highestActSeen = 1;
        public int health = 6;
        public int maxHealth = 6;
        public int lives = 5;
        public int coins;
        public int gems;
        public int score;
        public float playTimeSeconds;
        public List<int> discoveredWorlds = new List<int> { 0 };
        public List<int> collectedMedallions = new List<int>();
        public List<string> openedGates = new List<string>();
        public List<string> collectedOneTimeIds = new List<string>();

        public bool HasPower(PowerType power)
        {
            return (unlockedPowersMask & (1 << (int)power)) != 0;
        }

        public void UnlockPower(PowerType power)
        {
            unlockedPowersMask |= (1 << (int)power);
        }

        public int UnlockedPowerCount()
        {
            int count = 0;
            for (int i = 1; i <= 6; i++)
            {
                if ((unlockedPowersMask & (1 << i)) != 0) count++;
            }
            return count;
        }

        public bool CanOpenGate(GateType gate)
        {
            if (gate == GateType.None) return true;
            if (gate == GateType.FinalCitadelGate) return hasRootKey || UnlockedPowerCount() >= 6;
            return HasPower(WorldDatabase.RequiredPowerForGate(gate));
        }

        public bool IsGateOpened(string gateId) => openedGates.Contains(gateId);
        public void MarkGateOpened(string gateId)
        {
            if (!openedGates.Contains(gateId)) openedGates.Add(gateId);
        }

        public bool HasMedallion(int worldIndex) => collectedMedallions.Contains(worldIndex);
        public void CollectMedallion(int worldIndex)
        {
            if (!collectedMedallions.Contains(worldIndex)) collectedMedallions.Add(worldIndex);
        }

        public void MarkWorldDiscovered(int worldIndex)
        {
            if (!discoveredWorlds.Contains(worldIndex)) discoveredWorlds.Add(worldIndex);
        }
    }

    public static class SaveSystem
    {
        private const string FileName = "super_beet_boy_save.json";
        private const string WebPrefsKey = "SuperBeetBoy_SaveJson_v1";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSaveFile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebPrefsKey);
#else
            return File.Exists(SavePath);
#endif
        }

        public static void Save(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebPrefsKey, json);
                PlayerPrefs.Save();
#else
                File.WriteAllText(SavePath, json);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Could not write save: {ex.Message}");
            }
        }

        public static SaveData LoadOrNew()
        {
            try
            {
                string json = null;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (PlayerPrefs.HasKey(WebPrefsKey))
                    json = PlayerPrefs.GetString(WebPrefsKey);
#else
                if (File.Exists(SavePath))
                    json = File.ReadAllText(SavePath);
#endif
                if (!string.IsNullOrEmpty(json))
                {
                    SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                    if (loaded != null)
                    {
                        loaded.unlockedPowersMask |= 1;
                        if (loaded.discoveredWorlds == null) loaded.discoveredWorlds = new List<int> { 0 };
                        if (loaded.collectedMedallions == null) loaded.collectedMedallions = new List<int>();
                        if (loaded.openedGates == null) loaded.openedGates = new List<string>();
                        if (loaded.collectedOneTimeIds == null) loaded.collectedOneTimeIds = new List<string>();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Could not load save: {ex.Message}");
            }
            return new SaveData();
        }

        public static void DeleteSave()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.DeleteKey(WebPrefsKey);
                PlayerPrefs.Save();
#else
                if (File.Exists(SavePath)) File.Delete(SavePath);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] DeleteSave warning: {ex.Message}");
            }
        }
    }
}
