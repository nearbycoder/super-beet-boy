using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBeetBoy
{
    /// <summary>
    /// Complete crisp retro-HD UGUI system for Super Beet Boy:
    /// Title Screen, Live Gameplay HUD (Hearts, 6 Power Slots, World/Act Banner, Score/Medallions),
    /// Boss Health Bar, Storybook Dialogue Box with Portrait, Interactive 20-World Metroidvania Map
    /// with one-click Fast Travel, Pause Menu, Toast Banner, and Victory Ending Screen.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;
        private AssetRegistry _assets;

        // Panels
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _dialoguePanel;
        private GameObject _worldMapPanel;
        private GameObject _pausePanel;
        private GameObject _victoryPanel;
        private GameObject _bossBarPanel;
        private Image _fadeCurtain;

        // Title buttons
        private Button _continueBtn;

        // HUD elements
        private readonly List<Image> _heartIcons = new List<Image>(10);
        private readonly Image[] _powerSlotBg = new Image[6];
        private readonly Image[] _powerSlotIcon = new Image[6];
        private Text _worldBannerText;
        private Text _actSubText;
        private Text _statsText;
        private Text _controlsHintText;
        private Text _dialoguePromptText;
        private Text _toastText;
        private GameObject _toastBox;
        private float _toastTimer;
        private Image _bossFill;
        private Text _bossTitleText;
        private TouchControlsOverlay _touchOverlay;
        private InputDeviceMode _lastHintMode = (InputDeviceMode)(-1);
        private int _mapCursorIndex;

        public TouchControlsOverlay TouchOverlay => _touchOverlay;

        // Dialogue elements
        private Image _dlgPortrait;
        private Text _dlgSpeaker;
        private Text _dlgBody;
        private DialogueLine[] _dlgLines;
        private int _dlgIndex;
        private float _dlgCharTimer;
        private int _dlgShownChars;
        private Action _onDialogueDone;

        // World Map buttons (20 worlds)
        private readonly Button[] _mapNodes = new Button[20];
        private readonly Image[] _mapNodeBg = new Image[20];
        private readonly Text[] _mapNodeLabel = new Text[20];
        private Text _mapSummaryText;

        // Victory text
        private Text _victoryStatsText;

        public void Initialize(AssetRegistry assets, InputRouter inputRouter = null)
        {
            _assets = assets;
            _font = LoadDefaultFont();

            GameObject canvasGo = new GameObject("GameCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            BuildHudPanel(canvasGo.transform);
            BuildBossBar(canvasGo.transform);
            if (inputRouter != null)
            {
                _touchOverlay = gameObject.AddComponent<TouchControlsOverlay>();
                _touchOverlay.Initialize(canvasGo.transform, assets, inputRouter, _font);
            }
            BuildDialoguePanel(canvasGo.transform);
            BuildWorldMapPanel(canvasGo.transform);
            BuildPausePanel(canvasGo.transform);
            BuildVictoryPanel(canvasGo.transform);
            BuildTitlePanel(canvasGo.transform);
            BuildFadeCurtain(canvasGo.transform);
            UpdateInputHints(InputDeviceMode.Keyboard);
        }

        public void SyncTouchOverlay(bool show)
        {
            _touchOverlay?.SetVisible(show);
        }

        public void UpdateInputHints(InputDeviceMode mode)
        {
            if (mode == _lastHintMode) return;
            _lastHintMode = mode;
            if (_controlsHintText != null)
            {
                _controlsHintText.text = mode switch
                {
                    InputDeviceMode.Gamepad => "[Stick] Move · [A] Jump/Glide · [X/B] Power · [LB/RB] Switch · [Back] Map · [Start] Pause",
                    InputDeviceMode.Touch => "Multi-Touch Active · Slide Left Stick · Hold JUMP · Tap POWER · Use ◀/▶ to Switch Relics",
                    _ => "[A/D] Move · [Space] Jump · [J/X] Power · [1-6/Q/E] Switch · [M] Map · [Esc] Pause"
                };
            }
            if (_dialoguePromptText != null)
            {
                _dialoguePromptText.text = mode switch
                {
                    InputDeviceMode.Gamepad => "[A / X] Continue   ·   [B] Skip",
                    InputDeviceMode.Touch => "[Tap Screen] Continue",
                    _ => "[Space / Enter] Continue   ·   [Esc] Skip"
                };
            }
        }

        public void MoveMapCursor(int dx, int dy, SaveData save)
        {
            int col = _mapCursorIndex % 5;
            int row = _mapCursorIndex / 5;
            col = (col + dx + 5) % 5;
            row = (row - dy + 4) % 4;
            _mapCursorIndex = row * 5 + col;
            RefreshWorldMap(save);
        }

        public void ActivateSelectedMapNode()
        {
            if (_mapCursorIndex >= 0 && _mapCursorIndex < _mapNodes.Length && _mapNodes[_mapCursorIndex].interactable)
                GameManager.Instance.FastTravelToWorld(_mapCursorIndex);
        }

        private static Font LoadDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f != null) return f;
            f = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next Bold", "Helvetica Neue", "Helvetica", "Arial" }, 24);
            return f;
        }

        public void ShowTitle(bool hasSave)
        {
            SetAllPanels(false);
            _titlePanel.SetActive(true);
            if (_continueBtn != null) _continueBtn.gameObject.SetActive(hasSave);
        }

        public void ShowHud()
        {
            SetAllPanels(false);
            _hudPanel.SetActive(true);
        }

        public void ShowPause(bool show)
        {
            _pausePanel.SetActive(show);
        }

        public void ShowWorldMap(SaveData save)
        {
            _worldMapPanel.SetActive(true);
            RefreshWorldMap(save);
        }

        public void HideWorldMap()
        {
            _worldMapPanel.SetActive(false);
        }

        public void ShowVictory(SaveData save)
        {
            SetAllPanels(false);
            _victoryPanel.SetActive(true);
            int mins = Mathf.FloorToInt(save.playTimeSeconds / 60f);
            int secs = Mathf.FloorToInt(save.playTimeSeconds % 60f);
            _victoryStatsText.text =
                $"THE GREAT HARVEST CROWN IS RESTORED!\n\n" +
                $"Final Score:  {save.score:N0}\n" +
                $"Starlight Medallions:  {save.collectedMedallions.Count} / 20\n" +
                $"Elemental Relics:  {save.UnlockedPowerCount()} / 6\n" +
                $"Worlds Discovered:  {save.discoveredWorlds.Count} / 20\n" +
                $"Golden Beet Coins:  {save.coins}   ·   Gems:  {save.gems}\n" +
                $"Adventure Time:  {mins:00}:{secs:00}";
        }

        public void RefreshHud(SaveData save, WorldDefinition world, PowerType activePower)
        {
            if (save == null || world == null) return;
            _worldBannerText.text = $"World {world.worldNumber}: {world.name}";
            _actSubText.text = StoryDatabase.GetActTitle(world.act);
            _statsText.text = $"Coins: {save.coins}   ·   Gems: {save.gems}   ·   Medallions: {save.collectedMedallions.Count}/20   ·   Score: {save.score:N0}   ·   Lives: {save.lives}";

            for (int i = 0; i < _heartIcons.Count; i++)
            {
                bool withinMax = i < save.maxHealth;
                _heartIcons[i].gameObject.SetActive(withinMax);
                if (withinMax)
                {
                    _heartIcons[i].color = i < save.health ? Color.white : new Color(0.25f, 0.2f, 0.25f, 0.45f);
                }
            }

            for (int i = 0; i < 6; i++)
            {
                PowerType p = (PowerType)(i + 1);
                bool unlocked = save.HasPower(p);
                bool equipped = activePower == p;
                _powerSlotBg[i].color = equipped
                    ? new Color(1f, 0.78f, 0.16f, 0.95f)
                    : (unlocked ? new Color(0.18f, 0.22f, 0.34f, 0.88f) : new Color(0.1f, 0.1f, 0.14f, 0.55f));
                _powerSlotIcon[i].color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f, 0.32f);
            }
            _touchOverlay?.UpdateActivePowerIcon(activePower);
        }

        public void UpdateBossBar(bool show, string title, int hp, int maxHp)
        {
            if (_bossBarPanel == null) return;
            _bossBarPanel.SetActive(show);
            if (!show) return;
            _bossTitleText.text = title;
            float ratio = maxHp > 0 ? Mathf.Clamp01(hp / (float)maxHp) : 0f;
            _bossFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        }

        public void ShowToast(string msg, float duration = 3.2f)
        {
            if (_toastBox == null || _toastText == null) return;
            _toastText.text = msg;
            _toastBox.SetActive(true);
            _toastTimer = duration;
        }

        public void SetFadeAlpha(float alpha)
        {
            if (_fadeCurtain == null) return;
            _fadeCurtain.color = new Color(0.05f, 0.04f, 0.1f, Mathf.Clamp01(alpha));
            _fadeCurtain.raycastTarget = alpha > 0.05f;
        }

        public void BeginDialogue(DialogueLine[] lines, Action onComplete)
        {
            if (lines == null || lines.Length == 0)
            {
                onComplete?.Invoke();
                return;
            }
            _dlgLines = lines;
            _dlgIndex = 0;
            _onDialogueDone = onComplete;
            _dialoguePanel.SetActive(true);
            LoadDialogueLine(0);
        }

        private void LoadDialogueLine(int index)
        {
            DialogueLine line = _dlgLines[index];
            _dlgSpeaker.text = line.speaker;
            _dlgBody.text = "";
            _dlgShownChars = 0;
            _dlgCharTimer = 0f;

            if (line.portraitEnemyIndex >= 0)
            {
                Sprite[] es = _assets.GetEnemySprites(line.portraitEnemyIndex);
                _dlgPortrait.sprite = es.Length > 0 ? es[0] : _assets.WhiteSquareSprite;
            }
            else
            {
                Sprite[] hs = _assets.GetHeroSprites(line.portraitPower);
                _dlgPortrait.sprite = hs.Length > 0 ? hs[0] : _assets.WhiteSquareSprite;
            }
        }

        public void AdvanceOrSkipDialogue(bool skipAll)
        {
            if (!_dialoguePanel.activeSelf || _dlgLines == null) return;
            if (skipAll)
            {
                FinishDialogue();
                return;
            }
            string full = _dlgLines[_dlgIndex].text;
            if (_dlgShownChars < full.Length)
            {
                _dlgShownChars = full.Length;
                _dlgBody.text = full;
                return;
            }
            _dlgIndex++;
            if (_dlgIndex >= _dlgLines.Length)
                FinishDialogue();
            else
                LoadDialogueLine(_dlgIndex);
        }

        private void FinishDialogue()
        {
            _dialoguePanel.SetActive(false);
            Action cb = _onDialogueDone;
            _onDialogueDone = null;
            cb?.Invoke();
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }

            if (_dialoguePanel != null && _dialoguePanel.activeSelf && _dlgLines != null && _dlgIndex < _dlgLines.Length)
            {
                string full = _dlgLines[_dlgIndex].text;
                if (_dlgShownChars < full.Length)
                {
                    _dlgCharTimer += Time.unscaledDeltaTime * 58f;
                    int nextCount = Mathf.Min(full.Length, Mathf.FloorToInt(_dlgCharTimer));
                    if (nextCount > _dlgShownChars)
                    {
                        _dlgShownChars = nextCount;
                        _dlgBody.text = full.Substring(0, _dlgShownChars);
                    }
                }
            }
        }

        private void SetAllPanels(bool active)
        {
            _titlePanel.SetActive(active);
            _hudPanel.SetActive(active);
            _dialoguePanel.SetActive(active);
            _worldMapPanel.SetActive(active);
            _pausePanel.SetActive(active);
            _victoryPanel.SetActive(active);
            _bossBarPanel.SetActive(active);
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = MakePanel(root, "HudPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

            // Top bar translucent banner
            GameObject topBar = MakePanel(_hudPanel.transform, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -108f), Vector2.zero, new Color(0.06f, 0.05f, 0.13f, 0.72f));

            // Hearts row (top-left)
            for (int i = 0; i < 8; i++)
            {
                GameObject hGo = new GameObject($"Heart_{i}");
                hGo.transform.SetParent(topBar.transform, false);
                RectTransform rt = hGo.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(38f + i * 44f, 14f);
                rt.sizeDelta = new Vector2(40f, 40f);
                Image img = hGo.AddComponent<Image>();
                img.sprite = _assets.GetItemSprite(ItemIconIndex.HeartBerry);
                img.preserveAspect = true;
                _heartIcons.Add(img);
            }

            // World & Act title (top-center)
            _worldBannerText = MakeText(topBar.transform, "WorldTitle", "World 1: Sunlit Garden Plains", 28, TextAnchor.MiddleCenter,
                new Vector2(0.32f, 0.45f), new Vector2(0.68f, 0.96f), Color.white, true);
            _actSubText = MakeText(topBar.transform, "ActSub", "Act I — Awakening of the Sprout", 18, TextAnchor.MiddleCenter,
                new Vector2(0.32f, 0.05f), new Vector2(0.68f, 0.48f), new Color(1f, 0.85f, 0.35f), false);

            // Stats (top-right)
            _statsText = MakeText(topBar.transform, "Stats", "Coins: 0", 20, TextAnchor.MiddleRight,
                new Vector2(0.64f, 0.12f), new Vector2(0.98f, 0.92f), new Color(0.96f, 0.96f, 1f), true);

            // 6 Power Quick-Slots (bottom-left)
            GameObject slotsBar = MakePanel(_hudPanel.transform, "PowerSlots", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(456f, 92f), new Color(0.06f, 0.05f, 0.13f, 0.72f));
            for (int i = 0; i < 6; i++)
            {
                GameObject slot = new GameObject($"Slot_{i + 1}");
                slot.transform.SetParent(slotsBar.transform, false);
                RectTransform rt = slot.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(42f + i * 70f, 0f);
                rt.sizeDelta = new Vector2(60f, 60f);
                Image bg = slot.AddComponent<Image>();
                bg.color = new Color(0.12f, 0.12f, 0.18f, 0.75f);
                _powerSlotBg[i] = bg;

                GameObject ico = new GameObject("Icon");
                ico.transform.SetParent(slot.transform, false);
                RectTransform irt = ico.AddComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.1f, 0.1f);
                irt.anchorMax = new Vector2(0.9f, 0.9f);
                irt.offsetMin = irt.offsetMax = Vector2.zero;
                Image iImg = ico.AddComponent<Image>();
                iImg.sprite = _assets.GetItemSprite((ItemIconIndex)i);
                iImg.preserveAspect = true;
                _powerSlotIcon[i] = iImg;

                MakeText(slot.transform, "KeyNum", (i + 1).ToString(), 15, TextAnchor.UpperLeft,
                    new Vector2(0.06f, 0.6f), new Vector2(0.45f, 0.98f), Color.white, true);
            }

            // Dynamic controls hint (switches automatically between Keyboard, Gamepad, and Touch!)
            _controlsHintText = MakeText(_hudPanel.transform, "Hint", "[A/D] Move · [Space] Jump · [J/X] Power · [1-6/Q/E] Switch · [M] Map · [Esc] Pause",
                16, TextAnchor.LowerRight, new Vector2(0.42f, 0.015f), new Vector2(0.985f, 0.06f), new Color(1f, 1f, 1f, 0.85f), true);

            // Toast Notification Banner
            _toastBox = MakePanel(_hudPanel.transform, "Toast", new Vector2(0.22f, 0.78f), new Vector2(0.78f, 0.86f), Vector2.zero, Vector2.zero, new Color(0.09f, 0.07f, 0.2f, 0.90f));
            _toastText = MakeText(_toastBox.transform, "ToastText", "", 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Color(1f, 0.93f, 0.5f), true);
            _toastBox.SetActive(false);
        }

        private void BuildBossBar(Transform root)
        {
            _bossBarPanel = MakePanel(root, "BossBar", new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.18f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.04f, 0.15f, 0.9f));
            _bossTitleText = MakeText(_bossBarPanel.transform, "BossName", "STARLIGHT CITADEL BOSS", 22, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.98f), new Color(1f, 0.84f, 0.28f), true);
            GameObject track = MakePanel(_bossBarPanel.transform, "Track", new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.46f), Vector2.zero, Vector2.zero, new Color(0.2f, 0.1f, 0.22f, 1f));
            GameObject fillGo = MakePanel(track.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.92f, 0.16f, 0.42f, 1f));
            _bossFill = fillGo.GetComponent<Image>();
            _bossBarPanel.SetActive(false);
        }

        private void BuildDialoguePanel(Transform root)
        {
            _dialoguePanel = MakePanel(root, "DialoguePanel", new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.28f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.06f, 0.16f, 0.95f));
            GameObject pBox = MakePanel(_dialoguePanel.transform, "PortraitBg", new Vector2(0.02f, 0.10f), new Vector2(0.16f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.15f, 0.13f, 0.28f, 1f));
            GameObject pImg = new GameObject("Portrait");
            pImg.transform.SetParent(pBox.transform, false);
            RectTransform prt = pImg.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.08f, 0.08f);
            prt.anchorMax = new Vector2(0.92f, 0.92f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            _dlgPortrait = pImg.AddComponent<Image>();
            _dlgPortrait.preserveAspect = true;

            _dlgSpeaker = MakeText(_dialoguePanel.transform, "Speaker", "Elder Sprout", 26, TextAnchor.UpperLeft,
                new Vector2(0.19f, 0.70f), new Vector2(0.96f, 0.92f), new Color(1f, 0.85f, 0.3f), true);
            _dlgBody = MakeText(_dialoguePanel.transform, "Body", "", 24, TextAnchor.UpperLeft,
                new Vector2(0.19f, 0.20f), new Vector2(0.96f, 0.68f), Color.white, false);
            _dialoguePromptText = MakeText(_dialoguePanel.transform, "Prompt", "[Space / Enter] Continue   ·   [Esc] Skip", 16, TextAnchor.LowerRight,
                new Vector2(0.5f, 0.05f), new Vector2(0.97f, 0.18f), new Color(0.75f, 0.8f, 0.95f), false);
            _dialoguePanel.SetActive(false);
        }

        private void BuildWorldMapPanel(Transform root)
        {
            _worldMapPanel = MakePanel(root, "WorldMapPanel", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.14f, 0.96f));
            MakeText(_worldMapPanel.transform, "MapTitle", "HARVEST KINGDOM — 20-WORLD METROIDVANIA MAP (Click any discovered world to Fast-Travel)",
                28, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.97f), new Color(1f, 0.86f, 0.34f), true);
            _mapSummaryText = MakeText(_worldMapPanel.transform, "MapSummary", "", 20, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.03f), new Vector2(0.75f, 0.09f), new Color(0.85f, 0.92f, 1f), false);

            MakeButton(_worldMapPanel.transform, "CloseMapBtn", "Close Map [M]", new Vector2(0.78f, 0.03f), new Vector2(0.96f, 0.09f),
                new Color(0.82f, 0.16f, 0.38f), () => GameManager.Instance.ToggleWorldMap());

            GameObject mapArea = MakePanel(_worldMapPanel.transform, "MapCanvas", new Vector2(0.03f, 0.11f), new Vector2(0.97f, 0.87f), Vector2.zero, Vector2.zero, new Color(0.1f, 0.09f, 0.2f, 0.95f));

            // Create clean 5-column x 4-row grid of all 20 worlds!
            for (int i = 0; i < 20; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float x0 = 0.02f + col * 0.194f;
                float x1 = x0 + 0.180f;
                float y1 = 0.96f - row * 0.238f;
                float y0 = y1 - 0.210f;

                int capturedIdx = i;
                Button btn = MakeButton(mapArea.transform, $"WorldNode_{i + 1}", "", new Vector2(x0, y0), new Vector2(x1, y1),
                    new Color(0.18f, 0.17f, 0.32f), () => GameManager.Instance.FastTravelToWorld(capturedIdx));
                _mapNodes[i] = btn;
                _mapNodeBg[i] = btn.GetComponent<Image>();
                _mapNodeLabel[i] = btn.GetComponentInChildren<Text>();
                _mapNodeLabel[i].fontSize = 16;
                _mapNodeLabel[i].alignment = TextAnchor.MiddleCenter;
            }
            _worldMapPanel.SetActive(false);
        }

        private void RefreshWorldMap(SaveData save)
        {
            _mapSummaryText.text = $"Discovered: {save.discoveredWorlds.Count}/20 Worlds   ·   Relics: {save.UnlockedPowerCount()}/6   ·   Starlight Medallions: {save.collectedMedallions.Count}/20   ·   Root Key: {(save.hasRootKey ? "YES" : "No")}";
            for (int i = 0; i < 20; i++)
            {
                WorldDefinition w = WorldDatabase.Worlds[i];
                bool discovered = save.discoveredWorlds.Contains(i);
                bool current = save.currentWorldIndex == i;
                bool hasMed = save.HasMedallion(i);

                string relicTag = w.relicReward != PowerType.Base ? $"\nRelic: {w.relicReward}" : (w.grantsRootKey ? "\nAncient Root Key" : (w.hasBossArena ? "\nFINAL BOSS" : ""));
                string star = hasMed ? " ★" : "";
                _mapNodeLabel[i].text = discovered
                    ? $"W{w.worldNumber}: {w.name}{star}{relicTag}"
                    : $"W{w.worldNumber}: ??? (Undiscovered)\nGate: {w.entryGate}";

                bool selected = _mapCursorIndex == i;
                _mapNodeBg[i].color = current
                    ? new Color(0.88f, 0.18f, 0.45f, 1f)
                    : (selected ? new Color(0.92f, 0.72f, 0.18f, 0.96f) : (discovered ? new Color(0.20f, 0.32f, 0.50f, 0.96f) : new Color(0.12f, 0.12f, 0.18f, 0.75f)));
                _mapNodes[i].interactable = discovered;
            }
        }

        private void BuildPausePanel(Transform root)
        {
            _pausePanel = MakePanel(root, "PausePanel", new Vector2(0.32f, 0.20f), new Vector2(0.68f, 0.80f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.06f, 0.16f, 0.95f));
            MakeText(_pausePanel.transform, "PauseTitle", "PAUSED", 40, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.94f), new Color(1f, 0.86f, 0.32f), true);
            MakeButton(_pausePanel.transform, "ResumeBtn", "Resume Adventure", new Vector2(0.16f, 0.68f), new Vector2(0.84f, 0.78f),
                new Color(0.22f, 0.68f, 0.35f), () => GameManager.Instance.TogglePause());
            MakeButton(_pausePanel.transform, "MapBtn", "20-World Map [M / Back]", new Vector2(0.16f, 0.55f), new Vector2(0.84f, 0.65f),
                new Color(0.22f, 0.46f, 0.78f), () => { GameManager.Instance.TogglePause(); GameManager.Instance.ToggleWorldMap(); });
            MakeButton(_pausePanel.transform, "TouchToggleBtn", "Toggle On-Screen Touch Controls", new Vector2(0.16f, 0.42f), new Vector2(0.84f, 0.52f),
                new Color(0.18f, 0.56f, 0.64f), () => GameManager.Instance.ToggleTouchOverlay());
            MakeButton(_pausePanel.transform, "MuteBtn", "Toggle Music / SFX", new Vector2(0.16f, 0.29f), new Vector2(0.84f, 0.39f),
                new Color(0.44f, 0.28f, 0.62f), () => GameManager.Instance.ToggleMute());
            MakeButton(_pausePanel.transform, "TitleBtn", "Save & Return to Title", new Vector2(0.16f, 0.14f), new Vector2(0.84f, 0.24f),
                new Color(0.75f, 0.18f, 0.34f), () => GameManager.Instance.ReturnToTitle());
            _pausePanel.SetActive(false);
        }

        private void BuildVictoryPanel(Transform root)
        {
            _victoryPanel = MakePanel(root, "VictoryPanel", new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.05f, 0.18f, 0.96f));
            MakeText(_victoryPanel.transform, "VicTitle", "VICTORY! SUPER BEET BOY SAVED THE HARVEST KINGDOM!", 36, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f), new Color(1f, 0.86f, 0.28f), true);
            _victoryStatsText = MakeText(_victoryPanel.transform, "VicStats", "", 24, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.78f), Color.white, false);
            MakeButton(_victoryPanel.transform, "KeepExploringBtn", "Keep Exploring (100% Medallion Hunt!)", new Vector2(0.10f, 0.08f), new Vector2(0.52f, 0.20f),
                new Color(0.22f, 0.68f, 0.36f), () => GameManager.Instance.ContinueAfterVictory());
            MakeButton(_victoryPanel.transform, "NewGameBtn", "Return to Title", new Vector2(0.56f, 0.08f), new Vector2(0.90f, 0.20f),
                new Color(0.82f, 0.18f, 0.42f), () => GameManager.Instance.ReturnToTitle());
            _victoryPanel.SetActive(false);
        }

        private void BuildTitlePanel(Transform root)
        {
            _titlePanel = MakePanel(root, "TitlePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.07f, 0.05f, 0.16f, 0.82f));

            // Hero portrait centerpiece
            GameObject heroGo = new GameObject("TitleHero");
            heroGo.transform.SetParent(_titlePanel.transform, false);
            RectTransform hrt = heroGo.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.42f, 0.48f);
            hrt.anchorMax = new Vector2(0.58f, 0.78f);
            hrt.offsetMin = hrt.offsetMax = Vector2.zero;
            Image hImg = heroGo.AddComponent<Image>();
            Sprite[] heroSheet = _assets.GetHeroSprites(PowerType.MapleCape);
            hImg.sprite = heroSheet.Length > 15 ? heroSheet[15] : _assets.WhiteSquareSprite;
            hImg.preserveAspect = true;

            MakeText(_titlePanel.transform, "GameTitle", "SUPER BEET BOY", 76, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.94f), new Color(1f, 0.34f, 0.56f), true);
            MakeText(_titlePanel.transform, "GameSub", "The Blight of the Starlight Citadel · 20 Worlds · 30 Enemies · 6 Elemental Powers", 24, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.80f), new Color(1f, 0.9f, 0.42f), true);

            MakeButton(_titlePanel.transform, "StartBtn", "START NEW ADVENTURE", new Vector2(0.34f, 0.32f), new Vector2(0.66f, 0.42f),
                new Color(0.86f, 0.16f, 0.42f), () => GameManager.Instance.StartNewGame());
            _continueBtn = MakeButton(_titlePanel.transform, "ContinueBtn", "CONTINUE SAVED QUEST", new Vector2(0.34f, 0.19f), new Vector2(0.66f, 0.29f),
                new Color(0.22f, 0.65f, 0.38f), () => GameManager.Instance.ContinueSavedGame());

            MakeText(_titlePanel.transform, "ControlsFooter",
                "Keyboard (WASD/Space/J/1-6/M)  ·  Gamepad (Xbox / PlayStation / Switch Pro)  ·  Multi-Touch Virtual Controls",
                18, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.14f), new Color(0.85f, 0.9f, 1f), false);
        }

        private void BuildFadeCurtain(Transform root)
        {
            GameObject f = MakePanel(root, "FadeCurtain", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.1f, 0f));
            _fadeCurtain = f.GetComponent<Image>();
            _fadeCurtain.raycastTarget = false;
        }

        private GameObject MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            if (color.a > 0f || name == "FadeCurtain" || name == "Fill" || name == "Track")
            {
                Image img = go.AddComponent<Image>();
                img.color = color;
            }
            return go;
        }

        private Text MakeText(Transform parent, string name, string content, int size, TextAnchor align, Vector2 aMin, Vector2 aMax, Color color, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Text txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private Button MakeButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Color bgColor, Action onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            MakeText(go.transform, "Label", label, 22, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Color.white, true);
            return btn;
        }
    }
}
