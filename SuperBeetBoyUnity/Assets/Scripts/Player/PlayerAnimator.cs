using UnityEngine;

namespace SuperBeetBoy
{
    public enum HeroAnimState
    {
        Idle,
        Run,
        Jump,
        PowerAction,
        WallSlide,
        Crouch,
        Hurt,
        Victory
    }

    /// <summary>
    /// Drives all 7 Super Beet Boy 16-frame (4x4) sprite sheets with dedicated 4-frame
    /// breathing/blinking environmental idle loops, smooth movement cycles, power animations,
    /// elastic squash-and-stretch, and hurt invulnerability blink.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private AssetRegistry _assets;
        private Transform _visualTransform;

        private PowerType _activePower = PowerType.Base;
        private HeroAnimState _state = HeroAnimState.Idle;
        private float _animTimer;
        private int _currentFrame;
        private Vector3 _targetScale = Vector3.one;
        private Vector3 _currentScale = Vector3.one;
        private float _flashTimer;
        private float _invulnTimer;
        private float _lean;

        public Sprite CurrentSprite => _sr != null ? _sr.sprite : null;
        public bool FlipX => _sr != null && _sr.flipX;

        public void Initialize(AssetRegistry assets, SpriteRenderer sr, Transform visualTransform)
        {
            _assets = assets;
            _sr = sr;
            _visualTransform = visualTransform;
            _sr.sortingOrder = 30;
            SetPower(PowerType.Base);
            ApplyFrame(0);
        }

        public void SetPower(PowerType power)
        {
            if (_activePower == power && _sr.sprite != null) return;
            _activePower = power;
            TriggerSquash(1.22f, 0.82f);
            ApplyFrame(_currentFrame);
        }

        public void SetFacing(float dirX)
        {
            if (_sr == null) return;
            bool flip = _sr.flipX;
            if (dirX > 0.01f) flip = false;
            else if (dirX < -0.01f) flip = true;
            if (flip != _sr.flipX)
            {
                _sr.flipX = flip;
                // quick pinch on turnaround so direction changes read instantly
                _currentScale = new Vector3(_currentScale.x * 0.82f, _currentScale.y * 1.06f, 1f);
            }
        }

        /// <summary>Take-off stretch: tall and thin for a few frames.</summary>
        public void TriggerJumpStretch() => TriggerSquash(0.74f, 1.3f);

        public void TriggerSquash(float sx, float sy)
        {
            _currentScale = new Vector3(sx, sy, 1f);
        }

        public void TriggerDamageFlash(float invulnDuration)
        {
            _flashTimer = 0.16f;
            _invulnTimer = invulnDuration;
            TriggerSquash(1.28f, 0.74f);
        }

        public void UpdateAnimation(HeroAnimState state, float speedRatio, float verticalVel, float powerActionProgress, float dt, bool capeGliding = false, bool capeDiving = false, float velX = 0f)
        {
            if (_sr == null || _assets == null) return;

            if (_state != state)
            {
                _state = state;
                _animTimer = 0f;
            }
            _animTimer += dt;

            int frame = 0;
            switch (_state)
            {
                case HeroAnimState.Idle:
                {
                    int idx = Mathf.FloorToInt(_animTimer * 5.2f) % 4;
                    frame = idx;
                    float breath = Mathf.Sin(_animTimer * 3.4f) * 0.025f;
                    _targetScale = new Vector3(1f - breath * 0.6f, 1f + breath, 1f);
                    break;
                }
                case HeroAnimState.Run:
                {
                    float fps = Mathf.Lerp(8.5f, 14f, Mathf.Clamp01(speedRatio));
                    frame = 4 + (Mathf.FloorToInt(_animTimer * fps) % 4);
                    // subtle stride bounce synced to the run cycle
                    float stride = Mathf.Abs(Mathf.Sin(_animTimer * fps * Mathf.PI * 0.5f));
                    _targetScale = new Vector3(1f + stride * 0.03f, 1f - stride * 0.04f, 1f);
                    break;
                }
                case HeroAnimState.Jump:
                {
                    if (_activePower == PowerType.Base)
                    {
                        if (verticalVel > 3.5f) frame = 9;
                        else if (verticalVel > -2.0f) frame = 10;
                        else frame = 11;
                    }
                    else if (_activePower == PowerType.MapleCape)
                    {
                        if (capeDiving) frame = 10;
                        else if (capeGliding) frame = verticalVel > 1.2f ? 11 : 9;
                        else if (verticalVel > 2.5f) frame = 8;
                        else frame = 14;
                    }
                    else
                    {
                        frame = verticalVel >= 0f ? 7 : 12;
                    }
                    // stretch along the direction of travel: tall when rising/falling fast, round at the apex
                    float k = Mathf.Clamp01(Mathf.Abs(verticalVel) / 16f);
                    _targetScale = capeGliding ? Vector3.one : new Vector3(1f - k * 0.1f, 1f + k * 0.14f, 1f);
                    break;
                }
                case HeroAnimState.PowerAction:
                {
                    // Row 2 (frames 8..11) for primary signature power animation!
                    int idx = Mathf.Clamp(Mathf.FloorToInt(powerActionProgress * 4f), 0, 3);
                    frame = 8 + idx;
                    _targetScale = Vector3.one;
                    break;
                }
                case HeroAnimState.WallSlide:
                    frame = 12;
                    _targetScale = Vector3.one;
                    break;
                case HeroAnimState.Crouch:
                    frame = (_activePower == PowerType.AcornDrill) ? 14 : 13;
                    _targetScale = Vector3.one;
                    break;
                case HeroAnimState.Hurt:
                    frame = 14;
                    _targetScale = Vector3.one;
                    break;
                case HeroAnimState.Victory:
                    frame = 15;
                    _targetScale = Vector3.one;
                    break;
            }

            ApplyFrame(frame);

            // Elastic spring-back for squash & stretch
            _currentScale = Vector3.Lerp(_currentScale, _targetScale, 1f - Mathf.Exp(-16f * dt));
            if (_visualTransform != null)
                _visualTransform.localScale = _currentScale;

            // lean into horizontal motion (more when sprinting, a touch in the air)
            float targetLean = 0f;
            if (_state == HeroAnimState.Run) targetLean = -Mathf.Clamp(velX / Phys.RunMax, -1f, 1f) * 7f;
            else if (_state == HeroAnimState.Jump && !capeGliding) targetLean = -Mathf.Clamp(velX / Phys.RunMax, -1f, 1f) * 4f;
            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-14f * dt));
            if (_visualTransform != null)
                _visualTransform.localRotation = Quaternion.Euler(0f, 0f, _lean);

            // Flash & invulnerability blink
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                _sr.color = new Color(1f, 0.45f, 0.45f, 1f);
                if (_flash != null) { _flash.gameObject.SetActive(true); _flash.sprite = _sr.sprite; _flash.flipX = _sr.flipX; _flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_flashTimer / 0.16f)); }
            }
            else if (_invulnTimer > 0f)
            {
                _invulnTimer -= dt;
                float blink = Mathf.Sin(Time.unscaledTime * 38f) > 0f ? 1f : 0.35f;
                _sr.color = new Color(1f, 1f, 1f, blink);
            }
            else
            {
                _sr.color = Color.white;
            }
            if (_flashTimer <= 0f && _flash != null && _flash.gameObject.activeSelf) _flash.gameObject.SetActive(false);
        }

        private SpriteRenderer _flash;

        /// <summary>Optional white silhouette overlay used for the damage flash.</summary>
        public void SetFlashRenderer(SpriteRenderer flash) => _flash = flash;

        private void ApplyFrame(int frame)
        {
            _currentFrame = frame;
            Sprite[] sheet = _assets.GetHeroSprites(_activePower);
            if (sheet != null && sheet.Length > 0)
            {
                _sr.sprite = sheet[Mathf.Clamp(frame, 0, sheet.Length - 1)];
            }
        }
    }
}
