using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBeetBoy
{
    /// <summary>
    /// Ergonomic Multi-Touch Virtual Thumbstick handler (left thumb).
    /// Supports sliding in 360° for walking, crouching, looking up, aiming ground slam, and underwater swimming.
    /// </summary>
    public class VirtualThumbstick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _bgRect;
        private RectTransform _knobRect;
        private InputRouter _router;
        private float _maxRadius = 86f;
        private int _activePointerId = -999;

        public void Initialize(RectTransform bgRect, RectTransform knobRect, InputRouter router, float maxRadius = 86f)
        {
            _bgRect = bgRect;
            _knobRect = knobRect;
            _router = router;
            _maxRadius = maxRadius;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointerId = eventData.pointerId;
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -999;
            if (_knobRect != null) _knobRect.anchoredPosition = Vector2.zero;
            _router?.SetTouchMove(0f, 0f);
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (_bgRect == null || _router == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bgRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPt, _maxRadius);
                if (_knobRect != null) _knobRect.anchoredPosition = clamped;
                Vector2 norm = clamped / _maxRadius;
                _router.SetTouchMove(norm.x, norm.y);
            }
        }

        private void OnDisable()
        {
            _activePointerId = -999;
            if (_knobRect != null) _knobRect.anchoredPosition = Vector2.zero;
            _router?.SetTouchMove(0f, 0f);
        }
    }

    /// <summary>
    /// Multi-touch hold/tap button handler supporting simultaneous Jump + Power + Movement across fingers.
    /// </summary>
    public class VirtualHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Action<bool, bool> _onState; // (isHeld, pressedThisEvent)
        private Image _img;
        private Color _idleColor;
        private Color _pressedColor;
        private int _pointerId = -999;

        public void Initialize(Image img, Color idleColor, Color pressedColor, Action<bool, bool> onState)
        {
            _img = img;
            _idleColor = idleColor;
            _pressedColor = pressedColor;
            _onState = onState;
            if (_img != null) _img.color = _idleColor;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerId = eventData.pointerId;
            if (_img != null) _img.color = _pressedColor;
            _onState?.Invoke(true, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        private void Release()
        {
            _pointerId = -999;
            if (_img != null) _img.color = _idleColor;
            _onState?.Invoke(false, false);
        }

        private void OnDisable()
        {
            if (_pointerId != -999) Release();
        }
    }

    /// <summary>
    /// Builds and manages the full Multi-Touch On-Screen Controls Overlay:
    /// Left Virtual Thumbstick + Right JUMP (A) + POWER (X with live active Relic icon!) + Power Cycle + Map/Pause touch pills.
    /// </summary>
    public class TouchControlsOverlay : MonoBehaviour
    {
        private GameObject _root;
        private Image _powerIconImg;
        private AssetRegistry _assets;
        private InputRouter _router;

        public bool IsVisible => _root != null && _root.activeSelf;

        public void Initialize(Transform canvasRoot, AssetRegistry assets, InputRouter router, Font font)
        {
            _assets = assets;
            _router = router;

            _root = new GameObject("TouchControlsOverlay");
            _root.transform.SetParent(canvasRoot, false);
            RectTransform rt = _root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            // LEFT THUMB: Virtual Analog Thumbstick pad
            GameObject stickBase = new GameObject("ThumbstickBase");
            stickBase.transform.SetParent(_root.transform, false);
            RectTransform sbRt = stickBase.AddComponent<RectTransform>();
            sbRt.anchorMin = sbRt.anchorMax = new Vector2(0f, 0f);
            sbRt.anchoredPosition = new Vector2(185f, 210f);
            sbRt.sizeDelta = new Vector2(230f, 230f);
            Image sbImg = stickBase.AddComponent<Image>();
            sbImg.sprite = assets.SoftCircleSprite;
            sbImg.color = new Color(0.08f, 0.07f, 0.18f, 0.56f);

            GameObject knob = new GameObject("ThumbstickKnob");
            knob.transform.SetParent(stickBase.transform, false);
            RectTransform kRt = knob.AddComponent<RectTransform>();
            kRt.anchorMin = kRt.anchorMax = new Vector2(0.5f, 0.5f);
            kRt.anchoredPosition = Vector2.zero;
            kRt.sizeDelta = new Vector2(102f, 102f);
            Image kImg = knob.AddComponent<Image>();
            kImg.sprite = assets.SoftCircleSprite;
            kImg.color = new Color(0.95f, 0.34f, 0.56f, 0.88f);
            kImg.raycastTarget = false;

            VirtualThumbstick stick = stickBase.AddComponent<VirtualThumbstick>();
            stick.Initialize(sbRt, kRt, router, 82f);

            // RIGHT THUMB: Large JUMP button (bottom-right)
            CreateActionButton(_root.transform, "TouchJumpBtn", "JUMP", new Vector2(1f, 0f), new Vector2(-140f, 165f), 156f,
                new Color(0.20f, 0.72f, 0.38f, 0.78f), new Color(0.32f, 0.92f, 0.52f, 0.95f), font,
                (held, down) => router.SetTouchJump(held, down));

            // RIGHT THUMB: Large POWER ACTION button with live active Relic icon!
            GameObject powBtn = CreateActionButton(_root.transform, "TouchPowerBtn", "POWER", new Vector2(1f, 0f), new Vector2(-318f, 235f), 144f,
                new Color(0.88f, 0.18f, 0.45f, 0.78f), new Color(1f, 0.35f, 0.60f, 0.96f), font,
                (held, down) => { if (down) router.TriggerTouchAction(); });

            GameObject iconGo = new GameObject("ActiveRelicIcon");
            iconGo.transform.SetParent(powBtn.transform, false);
            RectTransform irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.22f, 0.28f);
            irt.anchorMax = new Vector2(0.78f, 0.84f);
            irt.offsetMin = irt.offsetMax = Vector2.zero;
            _powerIconImg = iconGo.AddComponent<Image>();
            _powerIconImg.sprite = assets.GetItemSprite(ItemIconIndex.BeetCoin);
            _powerIconImg.preserveAspect = true;
            _powerIconImg.raycastTarget = false;

            // Power Cycle Left / Right quick buttons above Power
            CreateActionButton(_root.transform, "TouchPrevPower", "◀", new Vector2(1f, 0f), new Vector2(-380f, 365f), 74f,
                new Color(0.18f, 0.22f, 0.38f, 0.75f), new Color(0.35f, 0.45f, 0.75f, 0.95f), font,
                (held, down) => { if (down) router.TriggerTouchPowerCycle(-1); });
            CreateActionButton(_root.transform, "TouchNextPower", "▶", new Vector2(1f, 0f), new Vector2(-260f, 365f), 74f,
                new Color(0.18f, 0.22f, 0.38f, 0.75f), new Color(0.35f, 0.45f, 0.75f, 0.95f), font,
                (held, down) => { if (down) router.TriggerTouchPowerCycle(1); });

            // Top-right quick MAP & PAUSE touch pills
            CreateActionButton(_root.transform, "TouchMapBtn", "MAP", new Vector2(1f, 1f), new Vector2(-190f, -155f), 84f,
                new Color(0.20f, 0.42f, 0.78f, 0.76f), new Color(0.35f, 0.62f, 0.95f, 0.95f), font,
                (held, down) => { if (down) router.TriggerTouchMap(); });
            CreateActionButton(_root.transform, "TouchPauseBtn", "II", new Vector2(1f, 1f), new Vector2(-88f, -155f), 84f,
                new Color(0.24f, 0.18f, 0.38f, 0.76f), new Color(0.42f, 0.32f, 0.65f, 0.95f), font,
                (held, down) => { if (down) router.TriggerTouchPause(); });

            _root.SetActive(false);
        }

        private GameObject CreateActionButton(
            Transform parent, string name, string label, Vector2 anchor, Vector2 pos, float size,
            Color idleCol, Color pressCol, Font font, Action<bool, bool> callback)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = _assets.SoftCircleSprite;
            img.color = idleCol;

            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            RectTransform trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            Text txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = size > 110f ? 22 : 18;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = size > 120f && name == "TouchPowerBtn" ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            VirtualHoldButton vhb = go.AddComponent<VirtualHoldButton>();
            vhb.Initialize(img, idleCol, pressCol, callback);
            return go;
        }

        public void SetVisible(bool visible)
        {
            if (_root != null && _root.activeSelf != visible)
                _root.SetActive(visible);
        }

        public void UpdateActivePowerIcon(PowerType power)
        {
            if (_powerIconImg == null || _assets == null) return;
            if (power == PowerType.Base)
            {
                _powerIconImg.sprite = _assets.GetItemSprite(ItemIconIndex.StarlightMedallion);
                _powerIconImg.color = new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                _powerIconImg.sprite = _assets.GetItemSprite((ItemIconIndex)((int)power - 1));
                _powerIconImg.color = Color.white;
            }
        }
    }
}
