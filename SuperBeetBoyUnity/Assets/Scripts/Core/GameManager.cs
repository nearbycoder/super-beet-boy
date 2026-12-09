using System.Collections.Generic;
using SuperBeetBoy.Bot;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Self-bootstrapping orchestrator. Gameplay runs entirely in the deterministic <see cref="GameSession"/> /
    /// <see cref="WorldSim"/> (the same code the headless bot plays); this class steps it at a fixed 60 Hz,
    /// feeds it input, and turns its <see cref="SimEvent"/>s into audio, VFX, camera shake and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Set before creating the GameManager in tests: skips the title/attract mode.</summary>
        public static bool TestHarnessRequested;

        public AssetRegistry Assets { get; private set; }
        public InputRouter Inputs { get; private set; }
        public AudioSynthEngine Audio { get; private set; }
        public VfxPool Vfx { get; private set; }
        public ParallaxBackdrop Backdrop { get; private set; }
        public CameraController CameraCtrl { get; private set; }
        public LevelView Level { get; private set; }
        public EntityViews Entities { get; private set; }
        public GameUI UI { get; private set; }
        public ScreenFx Fx { get; private set; }

        public GameSession Session { get; private set; }
        public GameState State { get; private set; } = GameState.Title;
        public bool DemoMode { get; private set; }
        public int SimStepsLastFrame { get; private set; }
        /// <summary>When set, the bot plays the live session (F8 toggles it; benchmarks use it).</summary>
        public BotPilot AutoPilot { get; set; }
        /// <summary>
        /// Planner expansions per frame for bots that drive the live game (attract mode, F8 autopilot). Searches run
        /// ahead of the queued inputs and are time-sliced (≤2.5 ms per frame) instead of stalling a frame.
        /// </summary>
        public const int LiveBotBudget = 150;
        /// <summary>Benchmarks: when &gt; 0 every rendered frame advances exactly this much game time (one sim step at 1/60).</summary>
        public static float FixedFrameDt;
        public float SimMsLastFrame { get; private set; }
        /// <summary>Wall time of the presentation sync (level, entities, fx, camera, HUD) in the last Update.</summary>
        public float PresentMsLastFrame { get; private set; }

        private WorldSim _shownWorld;
        private float _accum;
        private bool _jumpLatch, _actionLatch;
        private int _powerSlotLatch = -1, _powerCycleLatch;
        private int _hitStop;
        private float _fade;
        private BotPilot _demoBot;
        private bool _testHarness;
        private readonly Queue<DialogueLine[]> _dialogueQueue = new Queue<DialogueLine[]>();
        private float _signCooldown;
        private int _lastAct;
        private readonly System.Diagnostics.Stopwatch _sw = new System.Diagnostics.Stopwatch();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null || !Application.isPlaying || TestHarnessRequested) return;
            new GameObject("SuperBeetBoy_GameManager").AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BootstrapSystems(TestHarnessRequested);
        }

        public static string LoadLevelText(string id)
        {
            TextAsset ta = Resources.Load<TextAsset>("Levels/" + id);
            return ta != null ? ta.text : null;
        }

        public void BootstrapSystems(bool testMode = false)
        {
            if (Assets != null) return;
            _testHarness = testMode;
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
#endif
            Assets = new AssetRegistry();
            Assets.PreloadCore();

            Inputs = Child<InputRouter>("InputRouter");
            Audio = Child<AudioSynthEngine>("Audio");
            Audio.Initialize();
            // Headless runs (tests, benchmarks, builds) stay silent so they never play music on the dev machine.
            if (Application.isBatchMode) AudioListener.volume = 0f;
            Vfx = Child<VfxPool>("Vfx");
            Vfx.Initialize(Assets, 128);

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.18f);
            CameraCtrl = cam.GetComponent<CameraController>() ?? cam.gameObject.AddComponent<CameraController>();
            CameraCtrl.Initialize(cam);

            Backdrop = Child<ParallaxBackdrop>("Backdrop");
            Backdrop.Initialize(Assets, cam);
            Child<PerfHud>("PerfHud");
            Level = Child<LevelView>("Level");
            Level.Initialize(Assets);
            Entities = Child<EntityViews>("Entities");
            Entities.Initialize(Assets, Vfx);
            Fx = Child<ScreenFx>("ScreenFx");
            Fx.Initialize(cam);
            CameraCtrl.SetTarget(Entities.Hero, () => Session?.world != null ? Session.world.p.facing : 1f);

            UI = Child<GameUI>("UI");
            UI.Initialize(Assets, Inputs);
            Vfx.CoinArrived = UI.PulseCoins;

            if (_testHarness) return;
            EnterTitle();
        }

        private T Child<T>(string name) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        // ------------------------------------------------------------------ flow

        private void EnterTitle()
        {
            State = GameState.Title;
            UI.ShowTitle(SaveSystem.HasSave());
            StartDemo();
        }

        /// <summary>Attract mode: the casual bot plays World 1 behind the title screen.</summary>
        private void StartDemo()
        {
            DemoMode = true;
            Session = new GameSession(LoadLevelText, new GameProgress());
            Session.LoadWorld(0, false, false);
            _demoBot = new BotPilot(Session, BotMode.Casual, (uint)Random.Range(1, 9999)) { completionist = false, asyncBudget = LiveBotBudget };
            _demoBot.AfterStep();
            ShowWorld(true);
            Audio.PlayMusic(BiomeMusicMood.GardenCheer);
        }

        public void StartNewGame()
        {
            SaveSystem.Delete();
            BeginSession(new GameProgress(), true);
        }

        public void ContinueSavedGame()
        {
            GameProgress p = SaveSystem.Load();
            if (p == null) { StartNewGame(); return; }
            BeginSession(p, false);
        }

        /// <summary>Test/automation entry: start a session at a given world with a given progress.</summary>
        public void BeginSession(GameProgress progress, bool fresh, int world = -1)
        {
            DemoMode = false;
            _demoBot = null;
            AutoPilot = null;
            Session = new GameSession(LoadLevelText, progress);
            if (world >= 0) Session.LoadWorld(world, false, false);
            else if (fresh) Session.LoadWorld(0, false, false);
            else Session.Continue();
            _lastAct = Session.world.info.act;
            ShowWorld(true);
            State = GameState.Playing;
            UI.ShowHud();
            _accum = 0f;
            _fade = 1f;
            if (!progress.seenIntro && fresh && !_testHarness)
            {
                progress.seenIntro = true;
                QueueDialogue(StoryDatabase.OpeningIntro);
            }
            RefreshHud();
        }

        public void ReturnToTitle()
        {
            if (Session != null && !DemoMode) SaveSystem.Save(Session.progress);
            UI.ShowPause(false);
            UI.HideWorldMap();
            UI.UpdateBossBar(false, "", 0, 1);
            _dialogueQueue.Clear();
            EnterTitle();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) { State = GameState.Paused; UI.ShowPause(true); }
            else if (State == GameState.Paused) { State = GameState.Playing; UI.ShowPause(false); }
        }

        public void ToggleWorldMap()
        {
            if (State == GameState.Playing) { State = GameState.WorldMap; UI.ShowWorldMap(Session.progress, Session.WorldIndex); }
            else if (State == GameState.WorldMap) { State = GameState.Playing; UI.HideWorldMap(); }
        }

        public void FastTravelToWorld(int index)
        {
            if (Session == null || !Session.progress.IsDiscovered(index)) return;
            if (Session.world.arenaLocked) { UI.ShowToast("No escape mid-battle!"); return; }
            Session.FastTravel(index);
            SaveSystem.Save(Session.progress);
            UI.HideWorldMap();
            State = GameState.Playing;
            ShowWorld(true);
            _fade = 1f;
            ProcessEvents();
        }

        public void ToggleTouchOverlay()
        {
            Inputs.ForceShowTouchControls = !Inputs.ForceShowTouchControls;
        }

        public void ToggleMute() => Audio.SetMuted(!Audio.IsMuted);

        public void ContinueAfterVictory()
        {
            State = GameState.Playing;
            UI.ShowHud();
        }

        private void QueueDialogue(DialogueLine[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            _dialogueQueue.Enqueue(lines);
        }

        // ------------------------------------------------------------------ frame loop

        private void Update()
        {
            if (Session == null) return;
            float dt = FixedFrameDt > 0f ? FixedFrameDt : Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            HandleMenuInput();

            if (State == GameState.Dialogue)
            {
                if (Inputs.ConfirmPressed || Inputs.ActionPressed || Input.GetMouseButtonDown(0)) UI.AdvanceOrSkipDialogue(false);
                else if (Inputs.CancelPressed) UI.AdvanceOrSkipDialogue(true);
            }
            else if (State == GameState.Playing && _dialogueQueue.Count > 0)
            {
                State = GameState.Dialogue;
                UI.BeginDialogue(_dialogueQueue.Dequeue(), () => { if (State == GameState.Dialogue) State = Session.victoryPending ? GameState.Victory : GameState.Playing; });
                _jumpLatch = _actionLatch = false;
            }

            bool simulate = State == GameState.Playing || State == GameState.Title;
            SimStepsLastFrame = 0;
            if (simulate)
            {
                LatchInputs();
                _accum += dt;
                _sw.Restart();
                int steps = 0;
                while (_accum >= Phys.Dt && steps < 4)
                {
                    _accum -= Phys.Dt;
                    steps++;
                    // snapshot positions so rendering can blend smoothly between 60 Hz sim steps
                    Entities.CapturePrev(Session.world);
                    Level.CapturePrev(Session.world);
                    if (_hitStop > 0) { _hitStop--; continue; }
                    StepOnce();
                    if (State != GameState.Playing && State != GameState.Title) break;
                }
                if (steps == 4) _accum = 0f;
                _sw.Stop();
                SimStepsLastFrame = steps;
                SimMsLastFrame = (float)_sw.Elapsed.TotalMilliseconds;
            }

            _sw.Restart();
            if (_shownWorld != Session.world) ShowWorld(false);
            float t = Time.time;
            // blend factor between the previous and current sim step (1 = current); frozen during hit-stop
            float alpha = simulate && FixedFrameDt <= 0f ? Mathf.Clamp01(_accum / Phys.Dt) : 1f;
            Level.Sync(Session.world, t, alpha);
            Entities.Sync(Session.world, alpha, dt, t);
            CameraCtrl.SetHeroMotion(Session.world.p.grounded || Session.world.p.inWater, Session.world.p.vy);
            if (CameraCtrl.UnityCamera != null) UI.SetHeroViewportY(CameraCtrl.UnityCamera.WorldToViewportPoint(Entities.Hero.position).y);
            Fx.Sync(new Vector2(Session.world.p.x, Session.world.p.y), DemoMode ? 3 : Session.world.p.hearts, dt, t);
            CameraCtrl.SetArena(Session.world.arenaLocked, Session.world.level.arenaMinX, Session.world.level.arenaMaxX + 1);

            _signCooldown -= dt;
            if (_fade > 0f) { _fade = Mathf.Max(0f, _fade - dt * 2.5f); UI.SetFadeAlpha(_fade); }
            if (!DemoMode) RefreshHud();
            UI.SyncTouchOverlay(Inputs.ShouldDisplayTouchControls && State == GameState.Playing);
            UI.UpdateInputHints(Inputs.ActiveMode);
            _sw.Stop();
            PresentMsLastFrame = (float)_sw.Elapsed.TotalMilliseconds;
        }

        private void HandleMenuInput()
        {
            if (DemoMode) return;
            if (Input.GetKeyDown(KeyCode.F8) && State == GameState.Playing)
            {
                if (AutoPilot == null)
                {
                    AutoPilot = new BotPilot(Session, BotMode.Expert, 1) { completionist = true, asyncBudget = LiveBotBudget };
                    AutoPilot.AfterStep();
                    UI.ShowToast("Autopilot ON: the bot is playing (F8 to take over)", 2.5f);
                }
                else { AutoPilot = null; UI.ShowToast("Autopilot OFF", 1.5f); }
            }
            if (Inputs.PausePressed && (State == GameState.Playing || State == GameState.Paused)) TogglePause();
            else if (Inputs.PausePressed && State == GameState.WorldMap) ToggleWorldMap();
            else if (Inputs.MapPressed && (State == GameState.Playing || State == GameState.WorldMap)) ToggleWorldMap();
            if (State == GameState.WorldMap)
            {
                if (Inputs.MenuNavX != 0 || Inputs.MenuNavY != 0) UI.MoveMapCursor(Inputs.MenuNavX, Inputs.MenuNavY, Session.progress, Session.WorldIndex);
                if (Inputs.ConfirmPressed) UI.ActivateSelectedMapNode();
            }
        }

        private void LatchInputs()
        {
            if (Inputs.JumpPressed) _jumpLatch = true;
            if (Inputs.ActionPressed) _actionLatch = true;
            if (Inputs.DirectPowerSlot >= 0) _powerSlotLatch = Inputs.DirectPowerSlot;
            if (Inputs.PowerCycleDelta != 0) _powerCycleLatch = Inputs.PowerCycleDelta;
        }

        private SimInput BuildInput()
        {
            float mx = Inputs.MoveX, my = Inputs.MoveY;
            SimInput inp = new SimInput
            {
                moveX = (sbyte)(mx > 0.3f ? 1 : mx < -0.3f ? -1 : 0),
                moveY = (sbyte)(my > 0.5f ? 1 : my < -0.5f ? -1 : 0),
                jump = Inputs.JumpHeld || _jumpLatch,
                action = _actionLatch,
                // Run is the default; holding the Run/Walk button walks for precision.
                run = !Inputs.SprintHeld,
                powerSlot = (sbyte)_powerSlotLatch,
                powerCycle = (sbyte)_powerCycleLatch
            };
            _jumpLatch = false;
            _actionLatch = false;
            _powerSlotLatch = -1;
            _powerCycleLatch = 0;
            return inp;
        }

        private void StepOnce()
        {
            SimInput input;
            if (DemoMode)
            {
                input = _demoBot.NextInput();
                Session.Step(input);
                _demoBot.AfterStep();
                if (Session.world.info.index != 0 || Session.world.frame > 60 * 120) StartDemo();
                return;
            }
            input = AutoPilot != null ? AutoPilot.NextInput() : BuildInput();
            Session.Step(input);
            AutoPilot?.AfterStep();
            ProcessEvents();
            if (Session.saveRequested)
            {
                Session.saveRequested = false;
                SaveSystem.Save(Session.progress);
            }
        }

        private void ShowWorld(bool snap)
        {
            WorldSim w = Session.world;
            bool newWorld = _shownWorld == null || _shownWorld.info.index != w.info.index || _shownWorld.level != w.level;
            _shownWorld = w;
            if (newWorld) Assets.FocusWorld(w);
            Level.Build(w);
            Entities.ResetForWorld();
            CameraCtrl.SetBounds(0f, w.width, 0f, Mathf.Max(w.height, 14f));
            Backdrop.ConfigureForWorld(w.info);
            Fx.Configure(w.info);
            if (newWorld || snap)
            {
                Audio.PlayMusic(w.hasBoss && w.boss.awake ? BiomeMusicMood.CitadelBoss : w.info.music);
                Vfx.ClearAll();
            }
            Entities.Sync(w, 1f, 0f, Time.time);
            CameraCtrl.SnapToTarget();
        }

        // ------------------------------------------------------------------ events → presentation

        private void ProcessEvents()
        {
            List<SimEvent> ev = Session.events;
            WorldSim w = Session.world;
            for (int i = 0; i < ev.Count; i++)
            {
                SimEvent e = ev[i];
                Vector2 pos = new Vector2(e.x, e.y);
                switch (e.type)
                {
                    case SimEventType.Jump:
                        Audio.PlaySfx(SfxType.Jump, Random.Range(-0.04f, 0.04f), 0.7f);
                        Entities.HeroAnimator.TriggerJumpStretch();
                        if (w.p.vy > 0f) Vfx.SpawnDustPuff(new Vector2(w.p.x, w.p.y), 3);
                        break;
                    case SimEventType.Land: Vfx.SpawnDustPuff(pos, 6); break;
                    case SimEventType.Stomp:
                        Audio.PlaySfx(SfxType.Stomp, Mathf.Min(0.4f, e.b * 0.06f));
                        Vfx.SpawnBurst(pos, new Color(1f, 0.95f, 0.6f), 8, 4f);
                        Vfx.SpawnImpact(pos, new Color(1f, 0.95f, 0.6f), 0.8f);
                        if (e.b >= 2) Vfx.SpawnPopupText(pos + Vector2.up, "x" + e.b, new Color(1f, 0.85f, 0.3f));
                        _hitStop = 2;
                        CameraCtrl.AddShake(0.12f);
                        break;
                    case SimEventType.Coin:
                        Audio.PlaySfx(SfxType.Coin, 0f, 0.6f);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.85f, 0.2f), 4, 2.5f, 0.18f, 0.25f);
                        if (!DemoMode) Vfx.SpawnCoinFly(pos, Assets.GetItemSprites()[(int)ItemIconIndex.BeetCoin]);
                        break;
                    case SimEventType.Gem: Audio.PlaySfx(SfxType.Gem); Vfx.SpawnBurst(pos, new Color(0.5f, 1f, 0.7f), 8, 3.5f); Vfx.SpawnPopupText(pos + Vector2.up, "+5", new Color(0.5f, 1f, 0.7f)); break;
                    case SimEventType.Heart: Audio.PlaySfx(SfxType.PowerUp, 0.2f); Vfx.SpawnBurst(pos, new Color(1f, 0.4f, 0.5f), 10, 3.5f); break;
                    case SimEventType.Hurt:
                        Audio.PlaySfx(SfxType.Hurt);
                        CameraCtrl.AddShake(0.35f);
                        Vfx.SpawnBurst(new Vector2(w.p.x, w.p.y + 0.7f), new Color(1f, 0.3f, 0.3f), 10, 5f);
                        _hitStop = 4;
                        break;
                    case SimEventType.HazardRespawn:
                        Audio.PlaySfx(SfxType.Hurt, -0.2f);
                        CameraCtrl.AddShake(0.4f);
                        _fade = 0.6f;
                        CameraCtrl.SnapToTarget();
                        break;
                    case SimEventType.Death:
                        Audio.PlaySfx(SfxType.Hurt, -0.4f);
                        CameraCtrl.AddShake(0.6f);
                        break;
                    case SimEventType.Respawn:
                        _fade = 1f;
                        UI.ShowToast("Back at the shrine. (-10 coins)", 2.4f);
                        break;
                    case SimEventType.BlockBump: Audio.PlaySfx(SfxType.BlockBump, 0f, 0.6f); break;
                    case SimEventType.BlockBreak:
                    case SimEventType.TileDestroyed:
                        Audio.PlaySfx(SfxType.Drill, 0.25f, 0.6f);
                        Vfx.SpawnBurst(pos, TileBurstColor(e.a), 10, 5f, 0.3f, 0.45f, 14f);
                        CameraCtrl.AddShake(0.08f);
                        break;
                    case SimEventType.PowerUse: PlayPowerSfx((PowerType)e.a); break;
                    case SimEventType.EnemyDefeated:
                        Vfx.SpawnImpact(pos, new Color(1f, 0.85f, 0.45f), 1.15f);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.8f, 0.4f), 10, 6f);
                        Audio.PlaySfx(SfxType.Stomp, 0.2f, 0.7f);
                        CameraCtrl.AddShake(0.14f);
                        _hitStop = Mathf.Max(_hitStop, 3);
                        break;
                    case SimEventType.EnemyHit:
                        Vfx.SpawnImpact(pos, e.a >= 0 ? new Color(0.7f, 0.95f, 1f) : Color.white, e.a >= 0 ? 0.9f : 0.55f);
                        Vfx.SpawnBurst(pos, Color.white, 5, 3f, 0.2f, 0.2f);
                        if (e.a >= 0) { _hitStop = Mathf.Max(_hitStop, 2); CameraCtrl.AddShake(0.08f); }
                        break;
                    case SimEventType.RelicGet:
                    {
                        Audio.PlaySfx(SfxType.PowerUp);
                        Audio.PlaySfx(SfxType.Victory, 0.3f, 0.6f);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.9f, 0.4f), 28, 7f, 0.4f, 0.8f, 2f);
                        CameraCtrl.AddShake(0.3f);
                        if (StoryDatabase.RelicDialogues.TryGetValue((PowerType)e.a, out DialogueLine[] lines)) QueueDialogue(lines);
                        break;
                    }
                    case SimEventType.MedallionGet:
                        Audio.PlaySfx(SfxType.Victory, 0.1f, 0.8f);
                        Vfx.SpawnBurst(pos, new Color(0.7f, 0.85f, 1f), 24, 6f, 0.35f, 0.7f, 2f);
                        UI.ShowToast($"Starlight Medallion! ({Session.progress.MedallionCount}/19)  Every 4 grows a new heart.", 3.4f);
                        break;
                    case SimEventType.MaxHeartUp:
                        UI.ShowToast($"Max hearts up! ({e.a})", 3f);
                        Audio.PlaySfx(SfxType.PowerUp, 0.4f);
                        break;
                    case SimEventType.KeyGet:
                        Audio.PlaySfx(SfxType.Victory);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.85f, 0.3f), 28, 7f, 0.4f, 0.8f, 2f);
                        QueueDialogue(StoryDatabase.RootKeyDialogue);
                        break;
                    case SimEventType.Checkpoint:
                        Audio.PlaySfx(SfxType.PowerUp, 0.5f, 0.7f);
                        Vfx.SpawnBurst(pos + Vector2.up, new Color(0.5f, 1f, 0.7f), 16, 4f, 0.3f, 0.6f, -2f);
                        UI.ShowToast("Shrine lit: progress saved, hearts restored.", 2.2f);
                        break;
                    case SimEventType.GateOpen:
                        Audio.PlaySfx(SfxType.GateUnlock);
                        CameraCtrl.AddShake(0.25f);
                        Vfx.SpawnBurst(pos, new Color(1f, 1f, 0.7f), 18, 5f);
                        break;
                    case SimEventType.GateLockedHint:
                    {
                        GateType gt = (GateType)e.b;
                        string need = gt == GateType.FinalCitadelGate ? "the Ancient Root Key" : "the " + WorldCatalog.PowerName(WorldCatalog.RequiredPowerForGate(gt));
                        UI.ShowToast($"Sealed. This gate needs {need}. Remember it and come back later!", 3f);
                        break;
                    }
                    case SimEventType.Spring: Audio.PlaySfx(SfxType.Spring); Vfx.SpawnDustPuff(pos, 6); break;
                    case SimEventType.BossIntro:
                    {
                        Audio.PlayMusic(BiomeMusicMood.CitadelBoss);
                        CameraCtrl.AddShake(0.5f);
                        DialogueLine[] lines = e.a > 0 && e.a < StoryDatabase.BossIntros.Length ? StoryDatabase.BossIntros[e.a] : null;
                        QueueDialogue(lines);
                        break;
                    }
                    case SimEventType.BossHit:
                        if (e.a >= 0)
                        {
                            Audio.PlaySfx(SfxType.BossHit);
                            CameraCtrl.AddShake(0.4f);
                            _hitStop = 6;
                            Vfx.SpawnBurst(pos, new Color(1f, 0.5f, 0.3f), 16, 6f);
                            Vfx.SpawnImpact(pos, new Color(1f, 0.6f, 0.35f), 1.6f);
                        }
                        else CameraCtrl.AddShake(0.25f);
                        break;
                    case SimEventType.BossPhase:
                        QueueDialogue(w.boss.phase == 1 ? StoryDatabase.FinalPhase2 : StoryDatabase.FinalPhase3);
                        CameraCtrl.AddShake(0.6f);
                        break;
                    case SimEventType.BossDefeated:
                        Audio.PlaySfx(SfxType.Victory);
                        CameraCtrl.AddShake(0.8f);
                        Vfx.SpawnBurst(pos, new Color(1f, 0.9f, 0.5f), 40, 9f, 0.45f, 1.1f, 3f);
                        if (e.a != 5)
                        {
                            UI.ShowToast($"{WorldCatalog.Bosses[e.a].name} defeated! Max hearts +1", 3.5f);
                            Audio.PlayMusic(w.info.music);
                        }
                        break;
                    case SimEventType.Victory:
                        QueueDialogue(StoryDatabase.VictoryDialogue);
                        Audio.PlayMusic(BiomeMusicMood.VictoryFanfare);
                        SaveSystem.Save(Session.progress);
                        break;
                    case SimEventType.SignRead:
                        if (_signCooldown <= 0f && e.a >= 0 && e.a < w.level.signs.Count)
                        {
                            UI.ShowSign(w.level.signs[e.a]);
                            Audio.PlaySfx(SfxType.DialogueBlip);
                            _signCooldown = 0.5f;
                        }
                        break;
                    case SimEventType.Splash: Vfx.SpawnBurst(pos, new Color(0.6f, 0.85f, 1f, 0.9f), 8, 4f, 0.25f, 0.4f, 10f); break;
                    case SimEventType.PowerSwitch: Audio.PlaySfx(SfxType.PowerUp, 0.6f, 0.4f); Entities.HeroAnimator.TriggerSquash(0.85f, 1.2f); break;
                    case SimEventType.HookLatch: Audio.PlaySfx(SfxType.Whip, 0.3f); break;
                    case SimEventType.ShellKick: Audio.PlaySfx(SfxType.Stomp, -0.2f); CameraCtrl.AddShake(0.1f); break;
                    case SimEventType.EnemyShot: Audio.PlaySfx(SfxType.Fireball, -0.35f, 0.35f); break;
                    case SimEventType.Crumble: Vfx.SpawnBurst(pos, new Color(0.8f, 0.6f, 0.4f), 6, 2.5f, 0.2f, 0.4f, 12f); break;
                    case SimEventType.ArenaLock: CameraCtrl.AddShake(0.3f); Audio.PlaySfx(SfxType.GateUnlock, -0.3f); break;
                    case SimEventType.BonusBlock: Audio.PlaySfx(SfxType.Gem, 0.3f); Vfx.SpawnBurst(pos, new Color(1f, 1f, 0.6f), 14, 5f); break;
                    case SimEventType.WorldEnter: OnWorldEnter(e.a); break;
                }
            }
            if (Session.victoryPending && State == GameState.Playing && _dialogueQueue.Count == 0)
            {
                Session.victoryPending = false;
                State = GameState.Victory;
                UI.ShowVictory(Session.progress);
            }
        }

        private void OnWorldEnter(int world)
        {
            WorldInfo info = WorldCatalog.Worlds[world];
            UI.ShowWorldBanner($"World {world + 1}", info.name, StoryDatabase.GetActTitle(info.act));
            if (info.act > _lastAct && StoryDatabase.ActEntryDialogues.TryGetValue(info.act, out DialogueLine[] lines))
                QueueDialogue(lines);
            _lastAct = Mathf.Max(_lastAct, info.act);
        }

        private static Color TileBurstColor(int tile)
        {
            switch ((Tile)tile)
            {
                case Tile.IceBlock: return new Color(0.7f, 0.95f, 1f);
                case Tile.Crystal: return new Color(0.8f, 0.5f, 1f);
                case Tile.Thorns: return new Color(0.4f, 0.9f, 0.4f);
                case Tile.Brick: return new Color(0.6f, 0.75f, 0.45f);
                default: return new Color(0.7f, 0.5f, 0.35f);
            }
        }

        private void PlayPowerSfx(PowerType p)
        {
            switch (p)
            {
                case PowerType.BriarWhip: Audio.PlaySfx(SfxType.Whip); break;
                case PowerType.ChiliFlame: Audio.PlaySfx(SfxType.Fireball); break;
                case PowerType.CometDash: Audio.PlaySfx(SfxType.Dash); CameraCtrl.AddShake(0.1f); break;
                case PowerType.AcornDrill: Audio.PlaySfx(SfxType.Drill); break;
                case PowerType.MapleCape: Audio.PlaySfx(SfxType.Cape); break;
                case PowerType.DewdropAqua: Audio.PlaySfx(SfxType.Gem, -0.3f, 0.6f); break;
            }
        }

        private void RefreshHud()
        {
            if (Session?.world == null) return;
            WorldSim w = Session.world;
            UI.RefreshHud(Session.progress, w.info, w.p);
            if (w.hasBoss && w.boss.awake && w.boss.alive)
            {
                BossDef d = WorldCatalog.Bosses[w.boss.id];
                string title = w.boss.id == 5 ? (w.boss.phase == 0 ? "Rutabaga Sentinel" : w.boss.phase == 1 ? "Magi-Aubergine" : "Cosmic Starfruit") + "  ·  The Wither Court" : d.name + "  ·  " + d.title;
                UI.UpdateBossBar(true, title, w.boss.hp, w.boss.maxHp);
            }
            else UI.UpdateBossBar(false, "", 0, 1);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Session != null && !DemoMode) SaveSystem.Save(Session.progress);
        }

        private void OnApplicationQuit()
        {
            if (Session != null && !DemoMode) SaveSystem.Save(Session.progress);
        }

        // ------------------------------------------------------------------ test hooks

        /// <summary>Advance the simulation synchronously (tests / automation).</summary>
        public void StepForTest(SimInput input, int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                Session.Step(input);
                ProcessEvents();
            }
            if (_shownWorld != Session.world) ShowWorld(false);
            Level.Sync(Session.world, Time.time);
            Entities.Sync(Session.world, 1f, Phys.Dt, Time.time);
        }
    }
}
