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

        // Sign bubble + world banner
        private GameObject _signBox;
        private Text _signText;
        private float _signTimer;
        private GameObject _bannerBox;
        private Text _bannerTitle, _bannerName, _bannerAct;
        private CanvasGroup _bannerGroup;
        private float _bannerTimer;

        // HUD change tracking (avoid per-frame string allocations)
        private int _hudHearts = -1, _hudMax = -1, _hudCoins = -1, _hudMeds = -1, _hudMask = -1, _hudEquip = -1, _hudWorld = -1;
        private bool _hudKey;
        private int _bossHpShown = -1, _bossMaxShown = -1;
        private string _bossTitleShown;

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
                    InputDeviceMode.Gamepad => "[Stick] Move · [A] Jump/Glide · [X/B] Power · [Y] Walk · [LB/RB] Switch · [Back] Map · [Start] Pause",
                    InputDeviceMode.Touch => "Multi-Touch Active · Slide Left Stick · Hold JUMP · Tap POWER · Use ◀/▶ to Switch Relics",
                    _ => "[A/D] Move · [Space] Jump · [J/X] Power · [Shift] Walk · [Q/E] Switch · [M] Map · [Esc] Pause"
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

        public void MoveMapCursor(int dx, int dy, GameProgress save, int current)
        {
            int col = _mapCursorIndex % 5;
            int row = _mapCursorIndex / 5;
            col = (col + dx + 5) % 5;
            row = (row - dy + 4) % 4;
            _mapCursorIndex = row * 5 + col;
            RefreshWorldMap(save, current);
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

        public void ShowWorldMap(GameProgress save, int current)
        {
            _worldMapPanel.SetActive(true);
            _mapCursorIndex = current;
            RefreshWorldMap(save, current);
        }

        public void HideWorldMap()
        {
            _worldMapPanel.SetActive(false);
        }

        public void ShowVictory(GameProgress save)
        {
            SetAllPanels(false);
            _victoryPanel.SetActive(true);
            int mins = Mathf.FloorToInt(save.playTimeSeconds / 60f);
            int secs = Mathf.FloorToInt(save.playTimeSeconds % 60f);
            _victoryStatsText.text =
                "THE HARVEST CROWN SHINES AGAIN!\n\n" +
                $"Starlight Medallions:  {save.MedallionCount} / 19\n" +
                $"Relics:  {save.PowerCount} / 6\n" +
                $"Max Hearts:  {save.maxHearts}\n" +
                $"Tumbles:  {save.deaths}\n" +
                $"Adventure Time:  {mins:00}:{secs:00}";
        }

        public void RefreshHud(GameProgress progress, WorldInfo world, PlayerState p)
        {
            if (progress == null || world == null) return;
            if (_hudWorld != world.index)
            {
                _hudWorld = world.index;
                _worldBannerText.text = $"World {world.index + 1}: {world.name}";
                _actSubText.text = StoryDatabase.GetActTitle(world.act);
            }
            int meds = progress.MedallionCount;
            if (p.coins != _hudCoins || meds != _hudMeds || progress.hasRootKey != _hudKey)
            {
                _hudCoins = p.coins;
                _hudMeds = meds;
                _hudKey = progress.hasRootKey;
                _statsText.text = $"Coins {p.coins}/100   ·   Medallions {meds}/19{(progress.hasRootKey ? "   ·   Root Key" : "")}";
            }
            if (p.hearts != _hudHearts || p.maxHearts != _hudMax)
            {
                _hudHearts = p.hearts;
                _hudMax = p.maxHearts;
                for (int i = 0; i < _heartIcons.Count; i++)
                {
                    bool withinMax = i < p.maxHearts;
                    _heartIcons[i].gameObject.SetActive(withinMax);
                    if (withinMax) _heartIcons[i].color = i < p.hearts ? Color.white : new Color(0.25f, 0.2f, 0.25f, 0.45f);
                }
            }
            if (p.unlockedMask != _hudMask || (int)p.equipped != _hudEquip)
            {
                _hudMask = p.unlockedMask;
                _hudEquip = (int)p.equipped;
                for (int i = 0; i < 6; i++)
                {
                    PowerType pw = (PowerType)(i + 1);
                    bool unlocked = p.HasPower(pw);
                    bool equipped = p.equipped == pw;
                    _powerSlotBg[i].color = equipped
                        ? new Color(1f, 0.78f, 0.16f, 0.95f)
                        : (unlocked ? new Color(0.18f, 0.22f, 0.34f, 0.88f) : new Color(0.1f, 0.1f, 0.14f, 0.55f));
                    _powerSlotIcon[i].color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f, 0.32f);
                }
                _touchOverlay?.UpdateActivePowerIcon(p.equipped);
            }
        }

        public void UpdateBossBar(bool show, string title, int hp, int maxHp)
        {
            if (_bossBarPanel == null) return;
            if (_bossBarPanel.activeSelf != show) _bossBarPanel.SetActive(show);
            if (!show) { _bossHpShown = -1; return; }
            if (hp == _bossHpShown && maxHp == _bossMaxShown && title == _bossTitleShown) return;
            _bossHpShown = hp; _bossMaxShown = maxHp; _bossTitleShown = title;
            _bossTitleText.text = title;
            float ratio = maxHp > 0 ? Mathf.Clamp01(hp / (float)maxHp) : 0f;
            _bossFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        }

        public void ShowToast(string msg, float duration = 3.2f)
        {
            if (_toastBox == null || _toastText == null) return;
            _toastText.text = msg;
            if (!_toastBox.activeSelf) _toastGroup.alpha = 1f;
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

        private CanvasGroup _signGroup, _toastGroup, _bossGroup;
        private float _heroViewY = 0.4f;
        private const float LaneTop = 0.885f, LaneGap = 0.008f;

        /// <summary>Hero feet position in viewport space (0 = bottom, 1 = top), used to fade messages the hero is behind.</summary>
        public void SetHeroViewportY(float y) => _heroViewY = y;

        /// <summary>Stacks the active messages top-down under the HUD bar: boss bar, world card, toast, sign.</summary>
        private void LayoutMessageLane()
        {
            float top = LaneTop;
            top = StackMessage(_bossBarPanel, _bossGroup, 0.075f, top, 1f);
            top = StackMessage(_bannerBox, _bannerGroup, 0.15f, top, Mathf.Clamp01(_bannerTimer / 0.6f));
            top = StackMessage(_toastBox, _toastGroup, 0.065f, top, 1f);
            StackMessage(_signBox, _signGroup, 0.12f, top, 1f);
        }

        private float StackMessage(GameObject go, CanvasGroup group, float height, float top, float baseAlpha)
        {
            if (go == null || !go.activeSelf) return top;
            RectTransform rt = (RectTransform)go.transform;
            float bottom = top - height;
            rt.anchorMin = new Vector2(rt.anchorMin.x, bottom);
            rt.anchorMax = new Vector2(rt.anchorMax.x, top);
            if (group != null)
            {
                // if the hero jumps up behind a message, fade it right down so it never hides the action
                bool heroBehind = _heroViewY > bottom - 0.17f;
                float target = baseAlpha * (heroBehind ? 0.22f : 1f);
                group.alpha = heroBehind || baseAlpha < 1f ? Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 6f) : Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 3f);
            }
            return bottom - LaneGap;
        }

        private float _coinPulse;
        private static readonly Color StatsColor = new Color(0.96f, 0.96f, 1f);

        /// <summary>Kick the HUD coin counter when a collected coin lands in it.</summary>
        public void PulseCoins() => _coinPulse = 1f;

        private void Update()
        {
            if (_coinPulse > 0f && _statsText != null)
            {
                _coinPulse = Mathf.Max(0f, _coinPulse - Time.unscaledDeltaTime * 5f);
                float k = Mathf.Sin(_coinPulse * Mathf.PI * 0.5f);
                _statsText.transform.localScale = Vector3.one * (1f + 0.07f * k);
                _statsText.color = Color.Lerp(StatsColor, new Color(1f, 0.85f, 0.25f), k);
            }
            if (_signTimer > 0f)
            {
                _signTimer -= Time.unscaledDeltaTime;
                if (_signTimer <= 0f) _signBox.SetActive(false);
            }
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f) _bannerBox.SetActive(false);
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }
            LayoutMessageLane();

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
            for (int i = 0; i < GameSession.MaxHeartCap; i++)
            {
                GameObject hGo = new GameObject($"Heart_{i}");
                hGo.transform.SetParent(topBar.transform, false);
                RectTransform rt = hGo.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(38f + i * 40f, 14f);
                rt.sizeDelta = new Vector2(38f, 38f);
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
                iImg.sprite = _assets.GetItemSprite(WorldCatalog.RelicIcon((PowerType)(i + 1)));
                iImg.preserveAspect = true;
                _powerSlotIcon[i] = iImg;

                MakeText(slot.transform, "KeyNum", (i + 1).ToString(), 15, TextAnchor.UpperLeft,
                    new Vector2(0.06f, 0.6f), new Vector2(0.45f, 0.98f), Color.white, true);
            }

            // Dynamic controls hint (switches automatically between Keyboard, Gamepad, and Touch!)
            _controlsHintText = MakeText(_hudPanel.transform, "Hint", "[A/D] Move · [Space] Jump · [J/X] Power · [Shift] Walk · [Q/E] Switch · [M] Map · [Esc] Pause",
                16, TextAnchor.LowerRight, new Vector2(0.42f, 0.015f), new Vector2(0.985f, 0.06f), new Color(1f, 1f, 1f, 0.85f), true);

            // Toast Notification Banner
            // Messages (toast, sign, world card, boss bar) live in one lane under the top HUD bar, over the sky,
            // so they never cover the ground the hero is about to land on. See LayoutMessageLane.
            _toastBox = MakePanel(_hudPanel.transform, "Toast", new Vector2(0.22f, 0.82f), new Vector2(0.78f, 0.885f), Vector2.zero, Vector2.zero, new Color(0.09f, 0.07f, 0.2f, 0.88f));
            _toastText = MakeText(_toastBox.transform, "ToastText", "", 21, TextAnchor.MiddleCenter, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), new Color(1f, 0.93f, 0.5f), true);
            _toastGroup = _toastBox.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toastBox.SetActive(false);

            // Signpost speech bubble (non-blocking)
            _signBox = MakePanel(_hudPanel.transform, "Sign", new Vector2(0.18f, 0.765f), new Vector2(0.82f, 0.885f), Vector2.zero, Vector2.zero, new Color(0.30f, 0.19f, 0.10f, 0.94f));
            GameObject inner = MakePanel(_signBox.transform, "SignInner", Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f), new Color(0.98f, 0.92f, 0.76f, 0.97f));
            _signText = MakeText(inner.transform, "SignText", "", 22, TextAnchor.MiddleCenter, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), new Color(0.25f, 0.14f, 0.06f), false);
            _signGroup = _signBox.AddComponent<CanvasGroup>();
            _signGroup.blocksRaycasts = false;
            _signBox.SetActive(false);

            // World title card
            _bannerBox = MakePanel(_hudPanel.transform, "Banner", new Vector2(0.27f, 0.735f), new Vector2(0.73f, 0.885f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.13f, 0.78f));
            _bannerGroup = _bannerBox.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerTitle = MakeText(_bannerBox.transform, "BTitle", "", 20, TextAnchor.MiddleCenter, new Vector2(0f, 0.68f), new Vector2(1f, 0.96f), new Color(1f, 0.85f, 0.35f), true);
            _bannerName = MakeText(_bannerBox.transform, "BName", "", 38, TextAnchor.MiddleCenter, new Vector2(0f, 0.30f), new Vector2(1f, 0.72f), Color.white, true);
            _bannerAct = MakeText(_bannerBox.transform, "BAct", "", 17, TextAnchor.MiddleCenter, new Vector2(0f, 0.04f), new Vector2(1f, 0.30f), new Color(0.8f, 0.85f, 1f), false);
            _bannerBox.SetActive(false);
        }

        public void ShowSign(string text)
        {
            if (_signBox == null) return;
            _signText.text = text;
            if (!_signBox.activeSelf) _signGroup.alpha = 1f;
            _signBox.SetActive(true);
            _signTimer = Mathf.Clamp(text.Length * 0.06f, 3.5f, 8f);
        }

        public void ShowWorldBanner(string title, string name, string act)
        {
            if (_bannerBox == null) return;
            _bannerTitle.text = title;
            _bannerName.text = name;
            _bannerAct.text = act;
            _bannerBox.SetActive(true);
            _bannerTimer = 2.8f;
            _bannerGroup.alpha = 1f;
        }

        private void BuildBossBar(Transform root)
        {
            _bossBarPanel = MakePanel(root, "BossBar", new Vector2(0.24f, 0.81f), new Vector2(0.76f, 0.885f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.04f, 0.15f, 0.9f));
            _bossGroup = _bossBarPanel.AddComponent<CanvasGroup>();
            _bossGroup.blocksRaycasts = false;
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

        private void RefreshWorldMap(GameProgress save, int current)
        {
            _mapSummaryText.text = $"Relics {save.PowerCount}/6   ·   Starlight Medallions {save.MedallionCount}/19   ·   Root Key: {(save.hasRootKey ? "Yes" : "No")}   ·   Select a discovered world to fast-travel to its first shrine";
            for (int i = 0; i < 20; i++)
            {
                WorldInfo w = WorldCatalog.Worlds[i];
                bool discovered = save.IsDiscovered(i);
                bool isCurrent = current == i;
                string star = i < 19 ? (save.HasMedallion(i) ? "  ★" : "  ☆") : "";
                string tag = w.relic != PowerType.Base ? "\n" + WorldCatalog.PowerName(w.relic)
                    : w.grantsRootKey ? "\nRoot Key"
                    : w.bossId > 0 ? "\nBoss: " + WorldCatalog.Bosses[w.bossId].name : "";
                _mapNodeLabel[i].text = discovered ? $"W{i + 1}: {w.name}{star}{tag}" : $"W{i + 1}: ???";

                bool selected = _mapCursorIndex == i;
                _mapNodeBg[i].color = isCurrent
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
            MakeButton(_pausePanel.transform, "MapBtn", "World Map & Fast Travel [M]", new Vector2(0.16f, 0.55f), new Vector2(0.84f, 0.65f),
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
            MakeText(_victoryPanel.transform, "VicTitle", "VICTORY! THE WITHER COURT IS DEFEATED!", 36, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f), new Color(1f, 0.86f, 0.28f), true);
            _victoryStatsText = MakeText(_victoryPanel.transform, "VicStats", "", 24, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.78f), Color.white, false);
            MakeButton(_victoryPanel.transform, "KeepExploringBtn", "Keep Exploring (find every Medallion)", new Vector2(0.10f, 0.08f), new Vector2(0.52f, 0.20f),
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
            MakeText(_titlePanel.transform, "GameSub", "The Wither Court  ·  20 Worlds  ·  30 Foes  ·  6 Relics  ·  5 Bosses", 24, TextAnchor.MiddleCenter,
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
