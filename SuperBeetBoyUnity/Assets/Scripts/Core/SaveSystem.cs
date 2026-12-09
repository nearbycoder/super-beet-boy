using System;
using System.IO;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Persists <see cref="GameProgress"/> as JSON. Uses a file on desktop and PlayerPrefs on WebGL
    /// (IndexedDB-backed, survives reloads without needing FS.syncfs).
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "superbeetboy_save_v2.json";
        private const string PrefsKey = "sbb_save_v2";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        private static bool UsePrefs => Application.platform == RuntimePlatform.WebGLPlayer;

        public static bool HasSave()
        {
            try
            {
                return UsePrefs ? PlayerPrefs.HasKey(PrefsKey) : File.Exists(SavePath);
            }
            catch (Exception) { return false; }
        }

        public static void Save(GameProgress progress)
        {
            if (progress == null) return;
            try
            {
                string json = JsonUtility.ToJson(progress);
                if (UsePrefs)
                {
                    PlayerPrefs.SetString(PrefsKey, json);
                    PlayerPrefs.Save();
                }
                else
                {
                    string tmp = SavePath + ".tmp";
                    File.WriteAllText(tmp, json);
                    if (File.Exists(SavePath)) File.Delete(SavePath);
                    File.Move(tmp, SavePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] save failed: " + e.Message);
            }
        }

        public static GameProgress Load()
        {
            try
            {
                string json = null;
                if (UsePrefs) { if (PlayerPrefs.HasKey(PrefsKey)) json = PlayerPrefs.GetString(PrefsKey); }
                else if (File.Exists(SavePath)) json = File.ReadAllText(SavePath);
                if (!string.IsNullOrEmpty(json))
                {
                    GameProgress p = JsonUtility.FromJson<GameProgress>(json);
                    if (p != null && p.version == 2) { Sanitize(p); return p; }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] load failed, starting fresh: " + e.Message);
            }
            return null;
        }

        private static void Sanitize(GameProgress p)
        {
            if (p.openedGates == null) p.openedGates = new System.Collections.Generic.List<string>();
            if (p.readSigns == null) p.readSigns = new System.Collections.Generic.List<string>();
            if (p.heartContainers == null) p.heartContainers = new System.Collections.Generic.List<string>();
            p.currentWorld = Mathf.Clamp(p.currentWorld, 0, WorldCatalog.WorldCount - 1);
            p.checkpointWorld = Mathf.Clamp(p.checkpointWorld, 0, WorldCatalog.WorldCount - 1);
            p.unlockedPowersMask |= 1;
            p.discoveredWorldsMask |= 1;
            p.maxHearts = Mathf.Clamp(p.maxHearts, 3, GameSession.MaxHeartCap);
            p.hearts = Mathf.Clamp(p.hearts, 1, p.maxHearts);
            if (!p.HasPower((PowerType)p.equippedPower)) p.equippedPower = 0;
        }

        public static void Delete()
        {
            try
            {
                if (UsePrefs) PlayerPrefs.DeleteKey(PrefsKey);
                else if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (Exception) { }
        }
    }
}
