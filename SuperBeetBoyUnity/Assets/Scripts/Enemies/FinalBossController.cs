using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Epic 3-Phase Grand Finale Boss Encounter in World 20 (Starlight Citadel):
    ///   Phase 1: Iron Rutabaga Sentinel (Enemy #29) — Armored halberd charges & leap slams
    ///   Phase 2: Grand Sorcerer Magi-Aubergine (Enemy #21) — Arcane teleports & SMW geometric spells
    ///   Phase 3: Cosmic Starfruit Overlord (Enemy #30) — Astral swoops & rainbow star-ring volleys
    /// </summary>
    public class FinalBossController : MonoBehaviour
    {
        private AssetRegistry _assets;
        private SpriteRenderer _sr;
        private BoxCollider2D _col;

        private int _phase = 1; // 1..3
        private int _hp = 12;
        private int _maxHp = 12;
        private bool _active;
        private bool _introTriggered;
        private bool _defeated;

        private Vector2 _arenaCenter;
        private float _animTimer;
        private float _attackTimer = 1.6f;
        private float _moveTimer;
        private float _flashTimer;
        private float _invulnTimer;
        private float _facingDir = -1f;

        public bool IsActive => _active && !_defeated;
        public bool IsDefeated => _defeated;
        public int CurrentPhase => _phase;
        public int Hp => _hp;
        public int MaxHp => _maxHp;

        public string CurrentBossTitle => _phase switch
        {
            1 => "Phase I — Iron Rutabaga Sentinel",
            2 => "Phase II — Grand Sorcerer Magi-Aubergine",
            _ => "Phase III — Cosmic Starfruit Overlord"
        };

        private int CurrentSpriteIndex => _phase switch
        {
            1 => 28, // 29_iron_rutabaga_knight
            2 => 20, // 21_magi_eggplant
            _ => 29  // 30_star_sprout_mimic
        };

        public void Initialize(AssetRegistry assets, Vector2 arenaCenter)
        {
            _assets = assets;
            _arenaCenter = arenaCenter;
            gameObject.name = "StarlightCitadelBoss";
            transform.position = new Vector3(arenaCenter.x + 4f, arenaCenter.y, 0f);
            transform.localScale = new Vector3(1.85f, 1.85f, 1f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = 29;
            _col = gameObject.AddComponent<BoxCollider2D>();
            _col.size = new Vector2(1.05f, 1.15f);
            _col.offset = new Vector2(0f, 0.55f);
            _col.isTrigger = true;

            ApplyFrame(0);
        }

        public void TakeDamage(int amount, PowerType sourcePower)
        {
            if (!_active || _defeated || _invulnTimer > 0f) return;

            _hp = Mathf.Max(0, _hp - amount);
            _invulnTimer = 0.35f;
            _flashTimer = 0.18f;
            GameManager.Instance.Audio?.PlaySfx(SfxType.BossHit);
            GameManager.Instance.CameraCtrl?.AddShake(0.35f);
            GameManager.Instance.TriggerHitStop(0.045f);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.25f), 14, 6.5f);
            GameManager.Instance.UI?.UpdateBossBar(true, CurrentBossTitle, _hp, _maxHp);

            if (_hp <= 0)
            {
                AdvancePhaseOrVictory();
            }
        }

        private void AdvancePhaseOrVictory()
        {
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 1f, new Color(0.95f, 0.35f, 1f), 24, 9f, 0.35f, 0.55f);
            if (_phase < 3)
            {
                _phase++;
                _maxHp = _phase == 2 ? 12 : 14;
                _hp = _maxHp;
                _attackTimer = 1.4f;
                _col.offset = _phase == 1 ? new Vector2(0f, 0.55f) : Vector2.zero;
                transform.position = new Vector3(_arenaCenter.x + 3.5f, _arenaCenter.y + (_phase == 1 ? 0f : 2.6f), 0f);
                GameManager.Instance.UI?.UpdateBossBar(true, CurrentBossTitle, _hp, _maxHp);
                GameManager.Instance.StartDialogue(_phase == 2 ? StoryDatabase.BossPhase2Dialogue : StoryDatabase.BossPhase3Dialogue);
            }
            else
            {
                _defeated = true;
                _active = false;
                _col.enabled = false;
                ApplyFrame(15);
                GameManager.Instance.UI?.UpdateBossBar(false, "", 0, 1);
                GameManager.Instance.OnFinalBossDefeated();
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || _defeated)
                return;

            PlayerController player = GameManager.Instance.Player;
            if (player == null) return;

            float distToArena = Mathf.Abs(player.transform.position.x - _arenaCenter.x);
            if (!_introTriggered && distToArena < 12f)
            {
                _introTriggered = true;
                _active = true;
                GameManager.Instance.Audio?.PlayMusic(BiomeMusicMood.CitadelBoss);
                GameManager.Instance.UI?.UpdateBossBar(true, CurrentBossTitle, _hp, _maxHp);
                GameManager.Instance.StartDialogue(StoryDatabase.BossIntroDialogue);
                return;
            }

            if (!_active)
            {
                _animTimer += Time.fixedDeltaTime;
                ApplyFrame(Mathf.FloorToInt(_animTimer * 5f) % 4);
                return;
            }

            float dt = Time.fixedDeltaTime;
            _animTimer += dt;
            _moveTimer += dt;
            _attackTimer -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_flashTimer > 0f) _flashTimer -= dt;

            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            _facingDir = toPlayer.x >= 0f ? 1f : -1f;
            _sr.flipX = _facingDir > 0f;

            int row = 0;
            if (_phase == 1)
            {
                // Phase 1: Rutabaga Sentinel patrols & charges across the throne floor
                float targetX = _arenaCenter.x + Mathf.Sin(_moveTimer * 1.15f) * 6.2f;
                float jumpY = Mathf.Abs(Mathf.Sin(_moveTimer * 2.3f)) > 0.85f ? 1.8f : 0f;
                transform.position = Vector3.Lerp(transform.position, new Vector3(targetX, _arenaCenter.y + jumpY, 0f), dt * 4.5f);
                row = _attackTimer < 0.5f ? 2 : 1;

                if (_attackTimer <= 0f)
                {
                    _attackTimer = 2.0f;
                    // Ground shockwave twin bolts!
                    GameManager.Instance.Projectiles.Spawn((Vector2)transform.position + Vector2.up * 0.5f, new Vector2(-9f, 0f), ProjectileKind.EnemyOrb, false, 1, new Color(1f, 0.78f, 0.2f), 0.48f, 0f, 0, 2.4f);
                    GameManager.Instance.Projectiles.Spawn((Vector2)transform.position + Vector2.up * 0.5f, new Vector2(9f, 0f), ProjectileKind.EnemyOrb, false, 1, new Color(1f, 0.78f, 0.2f), 0.48f, 0f, 0, 2.4f);
                    GameManager.Instance.CameraCtrl?.AddShake(0.22f);
                }
            }
            else if (_phase == 2)
            {
                // Phase 2: Magi-Aubergine floats & teleports launching geometric SMW magic fans!
                float hoverY = _arenaCenter.y + 2.8f + Mathf.Sin(_moveTimer * 2.5f) * 1.1f;
                transform.position = new Vector3(transform.position.x, hoverY, 0f);
                row = _attackTimer < 0.6f ? 2 : 0;

                if (_attackTimer <= 0f)
                {
                    _attackTimer = 1.9f;
                    Vector2 aim = (toPlayer + Vector2.up * 0.5f).normalized;
                    for (int i = -1; i <= 1; i++)
                    {
                        float ang = Mathf.Atan2(aim.y, aim.x) + i * 0.25f;
                        Color magicCol = i == 0 ? Color.cyan : (i < 0 ? Color.magenta : Color.yellow);
                        GameManager.Instance.Projectiles.Spawn(
                            transform.position,
                            new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 8.4f,
                            ProjectileKind.EnemyStarRing, false, 1, magicCol, 0.45f, 0f, 0, 3.0f);
                    }
                    // Teleport across the arena
                    GameManager.Instance.Vfx?.SpawnBurst(transform.position, Color.magenta, 12, 5f);
                    float nextX = _arenaCenter.x + (transform.position.x >= _arenaCenter.x ? -5.8f : 5.8f);
                    transform.position = new Vector3(nextX, _arenaCenter.y + 3.0f, 0f);
                    GameManager.Instance.Vfx?.SpawnBurst(transform.position, Color.cyan, 12, 5f);
                }
            }
            else
            {
                // Phase 3: Cosmic Starfruit Overlord swoops in figure-eight firing radial rainbow star rings!
                float x = _arenaCenter.x + Mathf.Sin(_moveTimer * 1.3f) * 6.8f;
                float y = _arenaCenter.y + 3.0f + Mathf.Sin(_moveTimer * 2.6f) * 1.7f;
                transform.position = new Vector3(x, y, 0f);
                row = _attackTimer < 0.5f ? 2 : 1;

                if (_attackTimer <= 0f)
                {
                    _attackTimer = 1.75f;
                    const int spokes = 6;
                    for (int k = 0; k < spokes; k++)
                    {
                        float ang = (Mathf.PI * 2f * k / spokes) + _moveTimer;
                        Color c = Color.HSVToRGB((k / (float)spokes), 0.75f, 1f);
                        GameManager.Instance.Projectiles.Spawn(
                            transform.position,
                            new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 6.8f,
                            ProjectileKind.EnemyStarRing, false, 1, c, 0.44f, 0f, 0, 3.2f);
                    }
                }
            }

            // Player stomp or contact against boss
            Vector2 pCenter = (Vector2)player.transform.position + Vector2.up * 0.58f;
            Vector2 bCenter = (Vector2)transform.position + (_phase == 1 ? Vector2.up * 0.9f : Vector2.zero);
            Vector2 d = pCenter - bCenter;
            if (Mathf.Abs(d.x) < 1.25f && Mathf.Abs(d.y) < 1.35f)
            {
                if (d.y > 0.35f && player.Velocity.y <= 0.5f)
                {
                    player.BounceFromStomp(true);
                    TakeDamage(2, PowerType.Base);
                }
                else
                {
                    player.TakeDamage(1, d.x >= 0f ? 1f : -1f);
                }
            }

            int frame = row * 4 + (Mathf.FloorToInt(_animTimer * 8f) % 4);
            ApplyFrame(frame);
            _sr.color = _flashTimer > 0f ? new Color(1f, 0.4f, 0.4f, 1f) : Color.white;
        }

        private void ApplyFrame(int frame)
        {
            Sprite[] sheet = _assets.GetEnemySprites(CurrentSpriteIndex);
            if (sheet != null && sheet.Length > 0)
                _sr.sprite = sheet[Mathf.Clamp(frame, 0, sheet.Length - 1)];
        }
    }
}
