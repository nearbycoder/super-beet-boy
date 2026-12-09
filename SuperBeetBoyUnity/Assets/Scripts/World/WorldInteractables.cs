using UnityEngine;

namespace SuperBeetBoy
{
    public class SpringPad : MonoBehaviour
    {
        public float launchVelocity = 19.5f;
        private float _squashTimer;
        private Vector3 _baseScale;

        private void Awake() => _baseScale = transform.localScale;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p != null)
            {
                p.LaunchFromSpring(launchVelocity);
                _squashTimer = 0.25f;
            }
        }

        private void Update()
        {
            if (_squashTimer > 0f)
            {
                _squashTimer -= Time.deltaTime;
                float s = Mathf.Sin(_squashTimer * 35f) * 0.24f;
                transform.localScale = new Vector3(_baseScale.x * (1f - s), _baseScale.y * (1f + s), 1f);
                if (_squashTimer <= 0f) transform.localScale = _baseScale;
            }
        }
    }

    public class InteractiveBlock : MonoBehaviour
    {
        public bool isBreakable;
        public bool isQuestionBlock;
        public ItemIconIndex rewardIcon = ItemIconIndex.BeetCoin;
        private bool _used;
        private Vector3 _basePos;
        private float _bumpTimer;
        private SpriteRenderer _sr;

        public void Setup(bool question, bool breakable, ItemIconIndex reward)
        {
            isQuestionBlock = question;
            isBreakable = breakable;
            rewardIcon = reward;
            _basePos = transform.position;
            _sr = GetComponent<SpriteRenderer>();
        }

        public void BumpFromBelow(PlayerController player)
        {
            if (_used)
            {
                GameManager.Instance?.Audio?.PlaySfx(SfxType.BlockBump, -0.2f);
                return;
            }
            _bumpTimer = 0.16f;
            GameManager.Instance?.Audio?.PlaySfx(SfxType.BlockBump);

            if (isBreakable && player.ActivePower != PowerType.Base)
            {
                BreakBlock();
                return;
            }

            if (isQuestionBlock)
            {
                _used = true;
                if (_sr != null) _sr.color = new Color(0.62f, 0.56f, 0.48f, 1f);
                GameManager.Instance?.SpawnBlockReward(transform.position + Vector3.up * 1.15f, rewardIcon);
                GameManager.Instance?.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.9f, 0.3f), 8, 4f);
            }
        }

        public void BreakBlock()
        {
            if (_used) return;
            _used = true;
            GameManager.Instance?.Audio?.PlaySfx(SfxType.BlockBump, -0.1f);
            GameManager.Instance?.Vfx?.SpawnBurst(transform.position, new Color(0.75f, 0.52f, 0.32f), 12, 6f, 0.28f);
            GameManager.Instance?.AddScore(50);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_bumpTimer > 0f)
            {
                _bumpTimer -= Time.deltaTime;
                float u = Mathf.Clamp01(_bumpTimer / 0.16f);
                float lift = Mathf.Sin(u * Mathf.PI) * 0.28f;
                transform.position = _basePos + Vector3.up * lift;
                if (_bumpTimer <= 0f) transform.position = _basePos;
            }
        }
    }

    public class MetroidvaniaGate : MonoBehaviour
    {
        public string gateId;
        public GateType gateType;
        private BoxCollider2D _solidCol;
        private SpriteRenderer _sr;
        private bool _opened;
        private float _hintCooldown;

        public void Setup(string id, GateType type, SpriteRenderer sr, BoxCollider2D solidCol)
        {
            gateId = id;
            gateType = type;
            _sr = sr;
            _solidCol = solidCol;
            if (GameManager.Instance != null && GameManager.Instance.Save.IsGateOpened(id))
            {
                OpenImmediate();
            }
        }

        public bool TryUnlockWithAction(PowerType actionPower)
        {
            if (_opened || GameManager.Instance == null) return false;
            bool matches = false;
            if (gateType == GateType.FinalCitadelGate)
                matches = GameManager.Instance.Save.CanOpenGate(gateType);
            else
                matches = (actionPower == WorldDatabase.RequiredPowerForGate(gateType)) || GameManager.Instance.Save.CanOpenGate(gateType);

            if (matches)
            {
                Unlock();
                return true;
            }
            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_opened) return;
            PlayerController p = other.GetComponent<PlayerController>();
            if (p == null || GameManager.Instance == null) return;

            if (GameManager.Instance.Save.CanOpenGate(gateType))
            {
                Unlock();
            }
            else if (Time.unscaledTime - _hintCooldown > 2.5f)
            {
                _hintCooldown = Time.unscaledTime;
                string req = gateType == GateType.FinalCitadelGate
                    ? "the Ancient Root Key (World 19) or all 6 Elemental Relics"
                    : WorldDatabase.RequiredPowerForGate(gateType).ToString();
                GameManager.Instance.ShowToast($"Sealed {gateType}! Requires {req}.");
                GameManager.Instance.Audio?.PlaySfx(SfxType.BlockBump, -0.3f);
            }
        }

        private void Unlock()
        {
            _opened = true;
            GameManager.Instance.Save.MarkGateOpened(gateId);
            SaveSystem.Save(GameManager.Instance.Save);
            GameManager.Instance.Audio?.PlaySfx(SfxType.GateUnlock);
            GameManager.Instance.CameraCtrl?.AddShake(0.32f);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 1.2f, new Color(0.55f, 1f, 0.72f), 18, 7f, 0.34f);
            GameManager.Instance.Vfx?.SpawnPopupText(transform.position + Vector3.up * 1.5f, "UNSEALED!", new Color(0.45f, 1f, 0.65f));
            GameManager.Instance.ShowToast($"Unsealed {gateType}!");
            OpenImmediate();
        }

        private void OpenImmediate()
        {
            _opened = true;
            if (_solidCol != null) _solidCol.enabled = false;
            if (_sr != null) _sr.color = new Color(1f, 1f, 1f, 0.22f);
        }
    }

    public class CollectibleItem : MonoBehaviour
    {
        public ItemIconIndex icon;
        public PowerType grantsPower = PowerType.Base;
        public int medallionWorldIndex = -1;
        public bool grantsRootKey;
        public string oneTimeId;

        private Vector3 _basePos;
        private float _bobPhase;
        private bool _collected;

        public void Setup(ItemIconIndex iconType, PowerType power = PowerType.Base, int medallionWorld = -1, bool rootKey = false, string id = "")
        {
            icon = iconType;
            grantsPower = power;
            medallionWorldIndex = medallionWorld;
            grantsRootKey = rootKey;
            oneTimeId = id;
            _basePos = transform.position;
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (_collected) return;
            float bob = Mathf.Sin(Time.time * 3.6f + _bobPhase) * 0.14f;
            transform.position = _basePos + Vector3.up * bob;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            PlayerController p = other.GetComponent<PlayerController>();
            if (p == null || GameManager.Instance == null) return;

            _collected = true;
            GameManager.Instance.OnCollectItem(this);
            Destroy(gameObject);
        }
    }

    public class SaveShrine : MonoBehaviour
    {
        private bool _activated;
        private SpriteRenderer _sr;

        private void Awake() => _sr = GetComponent<SpriteRenderer>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p == null || GameManager.Instance == null) return;

            GameManager.Instance.ActivateSaveShrine(transform.position);
            if (!_activated)
            {
                _activated = true;
                if (_sr != null) _sr.color = new Color(0.85f, 1f, 0.95f, 1f);
            }
        }
    }

    public class VineHook : MonoBehaviour
    {
        private void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.08f;
            transform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    public class WindUpdraft : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p != null) p.SetInUpdraft(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p != null) p.SetInUpdraft(false);
        }
    }

    public class HazardZone : MonoBehaviour
    {
        public int damage = 1;
        private void OnTriggerStay2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p != null)
            {
                float dir = p.transform.position.x >= transform.position.x ? 1f : -1f;
                p.TakeDamage(damage, dir);
            }
        }
    }

    public class StorySignpost : MonoBehaviour
    {
        public string message;
        private float _lastShown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController p = other.GetComponent<PlayerController>();
            if (p != null && Time.unscaledTime - _lastShown > 3.5f)
            {
                _lastShown = Time.unscaledTime;
                GameManager.Instance?.ShowToast(message, 5.2f);
            }
        }
    }

    public class WorldPortal : MonoBehaviour
    {
        public int targetWorldIndex;
        public bool spawnAtEastSide;
        public GateType requiredGate = GateType.None;
        public string portalLabel;
        private float _cooldown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.unscaledTime < _cooldown) return;
            PlayerController p = other.GetComponent<PlayerController>();
            if (p == null || GameManager.Instance == null) return;

            if (requiredGate != GateType.None && !GameManager.Instance.Save.CanOpenGate(requiredGate))
            {
                _cooldown = Time.unscaledTime + 2.0f;
                string req = requiredGate == GateType.FinalCitadelGate
                    ? "the Ancient Root Key or all 6 Relics"
                    : WorldDatabase.RequiredPowerForGate(requiredGate).ToString();
                GameManager.Instance.ShowToast($"Path to {portalLabel} sealed! Requires {req}.");
                return;
            }

            _cooldown = Time.unscaledTime + 1.0f;
            GameManager.Instance.TransitionToWorld(targetWorldIndex, spawnAtEastSide);
        }
    }
}
