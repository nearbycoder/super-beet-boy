using System.Collections;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Self-bootstrapping central game orchestrator for Super Beet Boy.
    /// Automatically initializes all core systems, worlds, hero, audio, VFX, projectiles,
    /// camera, and UI cleanly from any empty scene with zero fragile inspector links!
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public AssetRegistry Assets { get; private set; }
        public InputRouter Inputs { get; private set; }
        public AudioSynthEngine Audio { get; private set; }
        public VfxPool Vfx { get; private set; }
        public ProjectilePool Projectiles { get; private set; }
        public ParallaxBackdrop Backdrop { get; private set; }
        public CameraController CameraCtrl { get; private set; }
        public PlayerController Player { get; private set; }
        public GameUI UI { get; private set; }
        public SaveData Save { get; private set; }

        public GameState State { get; private set; } = GameState.Title;
        public int CurrentWorldIndex { get; private set; }
        public BuiltWorldResult ActiveWorldResult { get; private set; }

        private WorldBuilder _worldBuilder;
        private GameObject _activeWorldRoot;
        private bool _isTransitioning;
        private float _hitStopTimer;
        private bool _isTestHarness;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            // Do not auto-spawn during EditMode; only during PlayMode/Built player
            if (!Application.isPlaying) return;
            GameObject go = new GameObject("SuperBeetBoy_GameManager");
            go.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BootstrapSystems();
        }

        public void BootstrapSystems(bool testMode = false)
        {
            if (Assets != null) return;
            _isTestHarness = testMode;
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1; // Sync smoothly with browser requestAnimationFrame
#else
            Application.targetFrameRate = 60;
#endif
            Physics2D.gravity = new Vector2(0f, -30f);

            Assets = new AssetRegistry();
            Assets.PreloadCore();

            Inputs = new GameObject("InputRouter").AddComponent<InputRouter>();
            Inputs.transform.SetParent(transform, false);

            Audio = new GameObject("AudioSynthEngine").AddComponent<AudioSynthEngine>();
            Audio.transform.SetParent(transform, false);
            Audio.Initialize();

            Vfx = new GameObject("VfxPool").AddComponent<VfxPool>();
            Vfx.transform.SetParent(transform, false);
            Vfx.Initialize(Assets, 96);

            Projectiles = new GameObject("ProjectilePool").AddComponent<ProjectilePool>();
            Projectiles.transform.SetParent(transform, false);
            Projectiles.Initialize(Assets, Vfx, 48);

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            CameraCtrl = cam.gameObject.GetComponent<CameraController>() ?? cam.gameObject.AddComponent<CameraController>();
            CameraCtrl.Initialize(cam);

            Backdrop = new GameObject("ParallaxBackdrop").AddComponent<ParallaxBackdrop>();
            Backdrop.transform.SetParent(transform, false);
            Backdrop.Initialize(Assets, cam);

            GameObject playerGo = new GameObject("SuperBeetBoy");
            playerGo.transform.SetParent(transform, false);
            Player = playerGo.AddComponent<PlayerController>();
            Player.Initialize(Assets);
            CameraCtrl.SetTarget(Player.transform, Player);

            UI = new GameObject("GameUI").AddComponent<GameUI>();
            UI.transform.SetParent(transform, false);
            UI.Initialize(Assets, Inputs);

            _worldBuilder = new WorldBuilder(Assets);
            Save = SaveSystem.LoadOrNew();

            // Load World 1 backdrop right behind the Title Screen so the title looks vibrant & alive!
            LoadWorldImmediate(Save.currentWorldIndex, false);
            if (!_isTestHarness)
            {
                State = GameState.Title;
                UI.ShowTitle(SaveSystem.HasSaveFile());
                Audio.PlayMusic(BiomeMusicMood.GardenCheer);
            }
            else
            {
                State = GameState.Playing;
                UI.ShowHud();
            }
        }

        public void StartNewGame()
        {
            SaveSystem.DeleteSave();
            Save = new SaveData();
            State = GameState.Playing;
            UI.ShowHud();
            LoadWorldImmediate(0, false);
            Player.SetPower(PowerType.Base);
            UI.RefreshHud(Save, WorldDatabase.Worlds[0], Player.ActivePower);

            if (!Save.seenOpeningIntro)
            {
                Save.seenOpeningIntro = true;
                StartDialogue(StoryDatabase.OpeningIntro);
            }
            SaveSystem.Save(Save);
        }

        public void ContinueSavedGame()
        {
            Save = SaveSystem.LoadOrNew();
            State = GameState.Playing;
            UI.ShowHud();
            LoadWorldImmediate(Save.currentWorldIndex, false);
            Player.SetPower((PowerType)Save.equippedPower);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        public void EnterPlayModeForTest()
        {
            _isTestHarness = true;
            State = GameState.Playing;
            Time.timeScale = 1f;
            if (UI != null) UI.ShowHud();
        }
        public void ReturnToTitle()
        {
            SaveSystem.Save(Save);
            State = GameState.Title;
            UI.ShowTitle(SaveSystem.HasSaveFile());
            Audio.PlayMusic(BiomeMusicMood.GardenCheer);
        }

        public void ContinueAfterVictory()
        {
            State = GameState.Playing;
            UI.ShowHud();
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
            Audio.PlayMusic(WorldDatabase.Worlds[CurrentWorldIndex].music);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                UI.ShowPause(true);
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                UI.ShowPause(false);
            }
        }

        public void ToggleWorldMap()
        {
            if (State == GameState.Playing)
            {
                State = GameState.WorldMap;
                UI.ShowWorldMap(Save);
            }
            else if (State == GameState.WorldMap)
            {
                State = GameState.Playing;
                UI.HideWorldMap();
            }
        }

        public void ToggleTouchOverlay()
        {
            if (Inputs == null) return;
            Inputs.ForceShowTouchControls = !Inputs.ForceShowTouchControls;
            UI?.SyncTouchOverlay(State == GameState.Playing && Inputs.ShouldDisplayTouchControls);
            ShowToast(Inputs.ForceShowTouchControls ? "Touch Controls Enabled" : "Touch Controls Auto", 1.8f);
        }

        public void ToggleMute()
        {
            Audio.SetMuted(!Audio.IsMuted);
            UI.ShowToast(Audio.IsMuted ? "Audio Muted" : "Audio Unmuted", 1.8f);
        }

        public void FastTravelToWorld(int worldIndex)
        {
            if (worldIndex < 0 || worldIndex >= WorldDatabase.Worlds.Length) return;
            if (!Save.discoveredWorlds.Contains(worldIndex)) return;
            UI.HideWorldMap();
            State = GameState.Playing;
            TransitionToWorld(worldIndex, false);
        }

        public void TransitionToWorld(int worldIndex, bool spawnEast)
        {
            if (_isTransitioning || worldIndex < 0 || worldIndex >= WorldDatabase.Worlds.Length) return;
            StartCoroutine(TransitionRoutine(worldIndex, spawnEast));
        }

        private IEnumerator TransitionRoutine(int worldIndex, bool spawnEast)
        {
            _isTransitioning = true;
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime * 5.5f)
            {
                UI.SetFadeAlpha(a);
                yield return null;
            }
            UI.SetFadeAlpha(1f);

            LoadWorldImmediate(worldIndex, spawnEast);
            SaveSystem.Save(Save);

            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 5.5f)
            {
                UI.SetFadeAlpha(a);
                yield return null;
            }
            UI.SetFadeAlpha(0f);
            _isTransitioning = false;
        }

        public void LoadWorldImmediate(int worldIndex, bool spawnAtEast)
        {
            worldIndex = Mathf.Clamp(worldIndex, 0, WorldDatabase.Worlds.Length - 1);
            CurrentWorldIndex = worldIndex;
            Save.currentWorldIndex = worldIndex;
            Save.MarkWorldDiscovered(worldIndex);

            Projectiles.ClearAll();
            Vfx.ClearAll();
            UI.UpdateBossBar(false, "", 0, 1);

            if (_activeWorldRoot != null) Destroy(_activeWorldRoot);

            WorldDefinition world = WorldDatabase.Worlds[worldIndex];
            ActiveWorldResult = _worldBuilder.BuildWorld(world, Save);
            _activeWorldRoot = ActiveWorldResult.root;

            Backdrop.ConfigureForWorld(world);
            Player.ConfigureForWorld(world);
            Vector2 spawn = spawnAtEast ? ActiveWorldResult.eastSpawn : ActiveWorldResult.westSpawn;
            Player.TeleportTo(spawn);

            CameraCtrl.SetBounds(ActiveWorldResult.minX, ActiveWorldResult.maxX, ActiveWorldResult.minY, ActiveWorldResult.maxY);
            CameraCtrl.SnapToTarget();

            Audio.PlayMusic(world.music);
            UI.RefreshHud(Save, world, Player.ActivePower);
            if (State == GameState.Playing)
            {
                UI.ShowToast($"Entered World {world.worldNumber}: {world.name}", 2.6f);
                if (world.act > Save.highestActSeen)
                {
                    Save.highestActSeen = world.act;
                    if (StoryDatabase.ActEntryDialogues.TryGetValue(world.act, out DialogueLine[] actLines))
                        StartDialogue(actLines);
                }
            }
        }

        public void TrySelectPower(PowerType power)
        {
            if (!Save.HasPower(power)) return;
            Save.equippedPower = (int)power;
            Player.SetPower(power);
            Audio.PlaySfx(SfxType.Coin, 0.12f, 0.7f);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], power);
        }

        public void CyclePower(int delta)
        {
            int cur = (int)Player.ActivePower;
            for (int step = 1; step <= 7; step++)
            {
                int next = ((cur + delta * step) % 7 + 7) % 7;
                if (Save.HasPower((PowerType)next))
                {
                    TrySelectPower((PowerType)next);
                    return;
                }
            }
        }

        public void OnCollectItem(CollectibleItem item)
        {
            Vector2 pos = item.transform.position;
            if (item.grantsPower != PowerType.Base)
            {
                Save.UnlockPower(item.grantsPower);
                Save.equippedPower = (int)item.grantsPower;
                Player.SetPower(item.grantsPower);
                Player.TriggerVictoryPose(1.6f);
                Save.score += 1000;
                Audio.PlaySfx(SfxType.PowerUp);
                Vfx.SpawnBurst(pos, new Color(1f, 0.85f, 0.25f), 20, 7f, 0.34f);
                if (StoryDatabase.RelicDialogues.TryGetValue(item.grantsPower, out DialogueLine[] lines))
                    StartDialogue(lines);
                SaveSystem.Save(Save);
            }
            else if (item.grantsRootKey)
            {
                Save.hasRootKey = true;
                Save.score += 2000;
                Player.TriggerVictoryPose(1.6f);
                Audio.PlaySfx(SfxType.PowerUp);
                Vfx.SpawnBurst(pos, new Color(0.35f, 1f, 0.65f), 20, 7f, 0.34f);
                StartDialogue(StoryDatabase.RootKeyDialogue);
                SaveSystem.Save(Save);
            }
            else if (item.medallionWorldIndex >= 0)
            {
                Save.CollectMedallion(item.medallionWorldIndex);
                Save.score += 1500;
                Player.TriggerVictoryPose(1.0f);
                Audio.PlaySfx(SfxType.Victory);
                Vfx.SpawnBurst(pos, new Color(1f, 0.92f, 0.28f), 18, 6.5f, 0.32f);
                ShowToast($"Starlight Medallion Collected! ({Save.collectedMedallions.Count}/20)", 3.5f);
                SaveSystem.Save(Save);
            }
            else
            {
                switch (item.icon)
                {
                    case ItemIconIndex.BeetCoin:
                        Save.coins++;
                        Save.score += 100;
                        Audio.PlaySfx(SfxType.Coin);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.86f, 0.2f), 6, 3.8f, 0.22f);
                        if (Save.coins % 100 == 0) { Save.lives++; ShowToast("100 Coins — 1-UP!"); }
                        break;
                    case ItemIconIndex.SeedGem:
                        Save.gems++;
                        Save.score += 300;
                        Audio.PlaySfx(SfxType.Gem);
                        Vfx.SpawnBurst(pos, new Color(0.28f, 0.96f, 0.45f), 10, 4.8f, 0.26f);
                        break;
                    case ItemIconIndex.HeartBerry:
                        Save.health = Mathf.Min(Save.maxHealth, Save.health + 2);
                        Audio.PlaySfx(SfxType.PowerUp, 0.2f, 0.7f);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.22f, 0.42f), 10, 4.5f, 0.26f);
                        break;
                    case ItemIconIndex.OneUpJar:
                        Save.lives++;
                        Save.maxHealth = Mathf.Min(8, Save.maxHealth + 1);
                        Save.health = Save.maxHealth;
                        Audio.PlaySfx(SfxType.PowerUp);
                        Vfx.SpawnBurst(pos, new Color(0.45f, 1f, 0.55f), 14, 5.5f, 0.30f);
                        ShowToast("1-UP Sprout Jar! +1 Life & Max Heart!");
                        break;
                }
            }
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        public void SpawnBlockReward(Vector2 pos, ItemIconIndex icon)
        {
            if (_activeWorldRoot == null) return;
            GameObject go = new GameObject($"Reward_{icon}");
            go.transform.SetParent(_activeWorldRoot.transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.82f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Assets.GetItemSprite(icon);
            sr.sortingOrder = 18;
            CircleCollider2D cc = go.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 0.52f;
            go.AddComponent<CollectibleItem>().Setup(icon);
        }

        public void SpawnMiniSlime(EnemyDefinition def, Vector3 pos)
        {
            if (_activeWorldRoot == null) return;
            GameObject go = new GameObject();
            go.transform.SetParent(_activeWorldRoot.transform, false);
            go.AddComponent<EnemyBase>().Initialize(def, Assets, pos, 2.2f, isMiniSplit: true);
        }

        public void ActivateSaveShrine(Vector2 pos)
        {
            Save.lastShrineWorldIndex = CurrentWorldIndex;
            Save.shrineX = pos.x;
            Save.shrineY = pos.y + 0.5f;
            Save.health = Save.maxHealth;
            SaveSystem.Save(Save);
            Audio.PlaySfx(SfxType.Gem);
            Vfx.SpawnBurst(pos, new Color(0.75f, 0.45f, 1f), 14, 5f);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
            ShowToast("Progress Saved & Hearts Restored!", 2.4f);
        }

        public void AwardStompScore(int combo, Vector2 pos)
        {
            int pts = 100 * (1 << Mathf.Min(combo - 1, 4));
            Save.score += pts;
            string popLabel = combo >= 5 ? "1-UP!" : (combo > 1 ? $"{pts} x{combo}!" : $"+{pts}");
            Color popCol = combo >= 5 ? new Color(0.4f, 1f, 0.55f) : new Color(1f, 0.92f, 0.3f);
            Vfx?.SpawnPopupText(pos, popLabel, popCol);
            if (combo >= 5) { Save.lives++; ShowToast("5x Stomp Combo — 1-UP!"); }
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        public void AddScore(int pts)
        {
            Save.score += pts;
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        public void DamagePlayer(int amount)
        {
            Save.health = Mathf.Max(0, Save.health - amount);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
            if (Save.health <= 0)
            {
                RespawnAtShrine();
            }
        }

        public void HandlePlayerPitfall()
        {
            Audio.PlaySfx(SfxType.Hurt);
            Save.health = Mathf.Max(0, Save.health - 2);
            if (Save.health <= 0)
                RespawnAtShrine();
            else
                Player.TeleportTo(ActiveWorldResult.westSpawn);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        private void RespawnAtShrine()
        {
            Save.lives = Mathf.Max(1, Save.lives - 1);
            Save.health = Save.maxHealth;
            // Respawn cleanly at the current world's shrine/entrance (snappy Mario-style retry without jarring world kicks!)
            Vector2 respawnPos = (Save.lastShrineWorldIndex == CurrentWorldIndex)
                ? new Vector2(Save.shrineX, Save.shrineY)
                : ActiveWorldResult.westSpawn;
            Player.TeleportTo(respawnPos);
            ShowToast("Respawned with Full Hearts!", 2.4f);
            UI.RefreshHud(Save, WorldDatabase.Worlds[CurrentWorldIndex], Player.ActivePower);
        }

        public void OnFinalBossDefeated()
        {
            Save.bossDefeated = true;
            Save.score += 10000;
            SaveSystem.Save(Save);
            Player.TriggerVictoryPose(4.0f);
            Audio.PlayMusic(BiomeMusicMood.VictoryFanfare);
            Audio.PlaySfx(SfxType.Victory);
            StartDialogue(StoryDatabase.VictoryDialogue, () =>
            {
                State = GameState.Victory;
                UI.ShowVictory(Save);
            });
        }

        public void StartDialogue(DialogueLine[] lines, System.Action onComplete = null)
        {
            if (_isTestHarness)
            {
                onComplete?.Invoke();
                return;
            }
            State = GameState.Dialogue;
            UI.BeginDialogue(lines, () =>
            {
                State = GameState.Playing;
                onComplete?.Invoke();
            });
        }

        public void ShowToast(string msg, float duration = 3.0f) => UI?.ShowToast(msg, duration);

        public void TriggerHitStop(float seconds)
        {
            if (_isTestHarness) return;
            _hitStopTimer = Mathf.Max(_hitStopTimer, seconds);
            Time.timeScale = 0.04f;
        }

        private void Update()
        {
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= Time.unscaledDeltaTime;
                if (_hitStopTimer <= 0f) Time.timeScale = 1f;
            }

            if (Inputs == null) return;

            UI?.UpdateInputHints(Inputs.ActiveMode);
            UI?.SyncTouchOverlay(State == GameState.Playing && Inputs.ShouldDisplayTouchControls);

            if (State == GameState.Title)
            {
                if (Inputs.ConfirmPressed)
                {
                    if (SaveSystem.HasSaveFile()) ContinueSavedGame();
                    else StartNewGame();
                }
            }
            else if (State == GameState.Playing)
            {
                Save.playTimeSeconds += Time.deltaTime;
                if (Inputs.MapPressed)
                    ToggleWorldMap();
                else if (Inputs.PausePressed)
                    TogglePause();
            }
            else if (State == GameState.WorldMap)
            {
                if (Inputs.MenuNavX != 0 || Inputs.MenuNavY != 0)
                    UI?.MoveMapCursor(Inputs.MenuNavX, Inputs.MenuNavY, Save);
                else if (Inputs.ConfirmPressed)
                    UI?.ActivateSelectedMapNode();
                else if (Inputs.MapPressed || Inputs.CancelPressed || Inputs.PausePressed)
                    ToggleWorldMap();
            }
            else if (State == GameState.Paused)
            {
                if (Inputs.PausePressed || Inputs.CancelPressed)
                    TogglePause();
                else if (Inputs.ConfirmPressed)
                    TogglePause();
            }
            else if (State == GameState.Dialogue)
            {
                if (Inputs.ConfirmPressed || Inputs.ActionPressed || Input.GetMouseButtonDown(0))
                {
                    Audio.PlaySfx(SfxType.DialogueBlip);
                    UI.AdvanceOrSkipDialogue(false);
                }
                else if (Inputs.CancelPressed)
                {
                    UI.AdvanceOrSkipDialogue(true);
                }
            }
            else if (State == GameState.Victory)
            {
                if (Inputs.ConfirmPressed) ContinueAfterVictory();
                else if (Inputs.CancelPressed) ReturnToTitle();
            }
        }
    }
}
