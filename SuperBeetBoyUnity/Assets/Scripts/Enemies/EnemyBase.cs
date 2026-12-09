using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// High-performance 16-frame animated enemy controller powering all 30 unique enemies
    /// across 16 authentic Super Mario World x Metroidvania AI archetypes.
    /// Row 0 (0..3) = 4-frame living environmental idle loop
    /// Row 1 (4..7) = 4-frame patrol / movement / flight loop
    /// Row 2 (8..11) = 4-frame telegraph & signature attack sequence
    /// Row 3 (12..15) = 4-frame special / shell / crumble / hurt / KO states
    /// </summary>
    public class EnemyBase : MonoBehaviour
    {
        private EnemyDefinition _def;
        private AssetRegistry _assets;
        private SpriteRenderer _sr;
        private BoxCollider2D _col;
        private Rigidbody2D _rb;

        private Vector2 _homePos;
        private float _patrolHalfWidth = 3.8f;
        private float _facingDir = -1f; // enemy sheets face left natively!
        private int _hp;
        private bool _defeated;
        private float _animTimer;
        private float _stateTimer;
        private float _attackCooldown;
        private float _flashTimer;
        private int _currentRow;
        private int _overrideFrame = -1;

        // Archetype-specific flags
        private bool _inShell;
        private bool _shellSliding;
        private bool _crumbled;
        private float _crumbleTimer;
        private bool _isInflated;
        private bool _isSlamming;
        private bool _isRising;
        private float _thwompWarningTimer;
        private bool _isSubmerged;
        private float _baseY;
        private bool _isMiniSplit;
        private float _shieldBlockTimer;

        private readonly Collider2D[] _hitBuf = new Collider2D[8];
        private static readonly ContactFilter2D AllFilter = ContactFilter2D.noFilter;

        public int EnemyIndex => _def != null ? _def.index : -1;
        public string EnemyName => _def != null ? _def.name : "";
        public bool IsDefeated => _defeated;
        public bool IsInShell => _inShell;
        public bool IsCrumblePile => _crumbled;

        public void Initialize(EnemyDefinition def, AssetRegistry assets, Vector2 spawnPos, float patrolHalfWidth = 3.8f, bool isMiniSplit = false)
        {
            _def = def;
            _assets = assets;
            _homePos = spawnPos;
            _baseY = spawnPos.y;
            _patrolHalfWidth = patrolHalfWidth;
            _isMiniSplit = isMiniSplit;
            _hp = isMiniSplit ? 1 : def.maxHp;
            _attackCooldown = Random.Range(1.0f, 2.4f);

            gameObject.name = $"Enemy_{def.id}";
            transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            float sc = def.scale * (isMiniSplit ? 0.65f : 1.0f);
            transform.localScale = new Vector3(sc, sc, 1f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = 28;
            Sprite[] sheet = _assets.GetEnemySprites(def.index);
            if (sheet != null && sheet.Length > 0) _sr.sprite = sheet[0];

            bool flying = _assets.IsEnemyFlying(def.index) || def.behavior == EnemyBehaviorType.AmbushPlant;
            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = flying ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            _rb.gravityScale = flying ? 0f : 2.8f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _col = gameObject.AddComponent<BoxCollider2D>();
            _col.size = new Vector2(0.84f, 0.96f);
            _col.offset = flying ? Vector2.zero : new Vector2(0f, 0.48f);

            // Prevent physics pushing between player & enemy on trigger contact via separate hitbox check
            _col.isTrigger = flying;
        }

        public void TakeDamage(int amount, float knockDirX, PowerType sourcePower)
        {
            if (_defeated) return;

            // Armored Sentinel blocks front non-piercing hits from front
            if (_def.behavior == EnemyBehaviorType.ArmoredSentinel &&
                sourcePower == PowerType.Base &&
                Mathf.Sign(knockDirX) != Mathf.Sign(_facingDir))
            {
                _shieldBlockTimer = 0.35f;
                GameManager.Instance?.Audio?.PlaySfx(SfxType.BlockBump);
                GameManager.Instance?.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, Color.yellow, 6, 3.5f);
                GameManager.Instance?.Vfx?.SpawnPopupText(transform.position + Vector3.up * 0.9f, "BLOCKED!", new Color(0.85f, 0.9f, 1f));
                return;
            }

            // Dry-Root Skeleton crumbles unless finished by Fire/Dash/Drill/Whip!
            if (_def.behavior == EnemyBehaviorType.DrySkeleton && _crumbled)
            {
                if (sourcePower == PowerType.ChiliFlame || sourcePower == PowerType.CometDash || sourcePower == PowerType.AcornDrill)
                {
                    Defeat(knockDirX);
                }
                return;
            }

            _hp -= amount;
            _flashTimer = 0.14f;
            GameManager.Instance?.Audio?.PlaySfx(SfxType.Stomp, 0.08f);
            GameManager.Instance?.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.85f, 0.35f), 8, 4.5f);

            if (_hp <= 0)
            {
                if (_def.behavior == EnemyBehaviorType.DrySkeleton && sourcePower == PowerType.Base)
                {
                    EnterCrumbleState();
                    return;
                }
                Defeat(knockDirX);
            }
            else if (_rb.bodyType != RigidbodyType2D.Kinematic)
            {
                _rb.linearVelocity = new Vector2(knockDirX * 5.2f, 4.2f);
            }
        }

        private void EnterCrumbleState()
        {
            _crumbled = true;
            _crumbleTimer = 3.5f;
            _overrideFrame = 13; // Bone pile frame!
            _rb.linearVelocity = Vector2.zero;
            GameManager.Instance?.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.4f, new Color(0.95f, 0.92f, 0.82f), 10, 4.5f);
        }

        private void Defeat(float knockDirX)
        {
            _defeated = true;
            _overrideFrame = 15; // KO frame!
            if (_col != null) _col.enabled = false;
            if (_rb != null)
            {
                _rb.bodyType = RigidbodyType2D.Dynamic;
                _rb.gravityScale = 2.6f;
                _rb.linearVelocity = new Vector2(knockDirX * 4.5f, 6.8f);
            }
            GameManager.Instance?.AddScore(_def.scoreValue);
            Color burstCol = _def.index == 21 ? new Color(1f, 0.98f, 0.85f) : new Color(1f, 0.9f, 0.35f);
            GameManager.Instance?.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.5f, burstCol, _def.index == 21 ? 16 : 12, 5.5f);

            // Ooze Pumpkin (#17) splits into a playful mini slime once!
            if (_def.index == 17 && !_isMiniSplit && GameManager.Instance != null)
            {
                GameManager.Instance.SpawnMiniSlime(_def, transform.position + new Vector3(0.6f, 0.4f, 0f));
            }
            Destroy(gameObject, 0.75f);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                if (_rb != null && _rb.bodyType != RigidbodyType2D.Kinematic) _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_defeated)
            {
                ApplySpriteFrame(15);
                return;
            }

            PlayerController player = GameManager.Instance.Player;
            if (player == null) return;

            // Performance culling: enemies far off-screen stay asleep at zero CPU cost
            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            float sqrDist = toPlayer.sqrMagnitude;
            if (sqrDist > 30f * 30f)
            {
                if (_rb.bodyType != RigidbodyType2D.Kinematic) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                return;
            }

            float dt = Time.fixedDeltaTime;
            _animTimer += dt;
            _stateTimer += dt;
            if (_attackCooldown > 0f) _attackCooldown -= dt;

            // Dry-Root Skeleton reassembly timer
            if (_crumbled)
            {
                _crumbleTimer -= dt;
                _overrideFrame = _crumbleTimer < 0.9f ? 14 : 13;
                if (_crumbleTimer <= 0f)
                {
                    _crumbled = false;
                    _hp = _def.maxHp;
                    _overrideFrame = -1;
                    GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.5f, Color.cyan, 8, 3.5f);
                }
                UpdateVisuals(dt);
                return;
            }

            StepBehavior(player, toPlayer, Mathf.Sqrt(sqrDist), dt);
            CheckPlayerInteraction(player);
            UpdateVisuals(dt);
        }

        private void StepBehavior(PlayerController player, Vector2 toPlayer, float dist, float dt)
        {
            _overrideFrame = -1;
            switch (_def.behavior)
            {
                case EnemyBehaviorType.StomperCharger:
                    StepStomperCharger(toPlayer, dist);
                    break;
                case EnemyBehaviorType.ShellKoopa:
                    StepShellKoopa(dt);
                    break;
                case EnemyBehaviorType.HopperShooter:
                    StepHopperShooter(toPlayer, dist, dt);
                    break;
                case EnemyBehaviorType.AmbushPlant:
                    StepAmbushPlant(toPlayer, dist);
                    break;
                case EnemyBehaviorType.RangedToss:
                    StepRangedToss(toPlayer, dist);
                    break;
                case EnemyBehaviorType.SkyDropper:
                    StepSkyDropper(player, dist, dt);
                    break;
                case EnemyBehaviorType.SpikyRoller:
                    StepSpikyRoller(toPlayer, dist);
                    break;
                case EnemyBehaviorType.ShyGhost:
                    StepShyGhost(player, toPlayer, dist, dt);
                    break;
                case EnemyBehaviorType.SwooperFlyer:
                    StepSwooperFlyer(toPlayer, dist, dt);
                    break;
                case EnemyBehaviorType.InflateMine:
                    StepInflateMine(dist, dt);
                    break;
                case EnemyBehaviorType.DrySkeleton:
                    StepRangedToss(toPlayer, dist);
                    break;
                case EnemyBehaviorType.ThwompSlam:
                    StepThwompSlam(player, dt);
                    break;
                case EnemyBehaviorType.TeleportWizard:
                    StepTeleportWizard(toPlayer, dist, dt);
                    break;
                case EnemyBehaviorType.BurrowMole:
                    StepBurrowMole(toPlayer, dist);
                    break;
                case EnemyBehaviorType.ArmoredSentinel:
                    StepStomperCharger(toPlayer, dist);
                    break;
                case EnemyBehaviorType.CosmicOrbiter:
                    StepCosmicOrbiter(toPlayer, dist, dt);
                    break;
            }
        }

        private void PatrolGround(float speed)
        {
            if (transform.position.x < _homePos.x - _patrolHalfWidth) _facingDir = 1f;
            else if (transform.position.x > _homePos.x + _patrolHalfWidth) _facingDir = -1f;
            _rb.linearVelocity = new Vector2(_facingDir * speed, _rb.linearVelocity.y);
            _currentRow = 1;
        }

        private void StepStomperCharger(Vector2 toPlayer, float dist)
        {
            // Periodic living idle breath when far, charge aggressively when spotting player!
            if (dist < 6.5f && Mathf.Abs(toPlayer.y) < 2.2f)
            {
                _facingDir = toPlayer.x >= 0f ? 1f : -1f;
                _rb.linearVelocity = new Vector2(_facingDir * (_def.moveSpeed * 1.55f), _rb.linearVelocity.y);
                _currentRow = 2;
            }
            else if (Mathf.Sin(_stateTimer * 0.9f) > 0.62f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _currentRow = 0; // dedicated 4-frame living idle loop!
            }
            else
            {
                PatrolGround(_def.moveSpeed);
            }
        }

        private void StepShellKoopa(float dt)
        {
            if (_inShell)
            {
                if (_shellSliding)
                {
                    _rb.linearVelocity = new Vector2(_facingDir * 12.5f, _rb.linearVelocity.y);
                    _currentRow = 2;
                    _overrideFrame = (Mathf.FloorToInt(_animTimer * 14f) % 2 == 0) ? 10 : 11;
                    // Sliding shell bowls through other enemies!
                    int hits = Physics2D.OverlapCircle(transform.position + Vector3.up * 0.45f, 0.65f, AllFilter, _hitBuf);
                    for (int i = 0; i < hits; i++)
                    {
                        EnemyBase other = _hitBuf[i]?.GetComponent<EnemyBase>();
                        if (other != null && other != this && !other.IsDefeated)
                            other.TakeDamage(3, _facingDir, PowerType.CometDash);
                    }
                    if (Mathf.Abs(transform.position.x - _homePos.x) > 18f)
                        _shellSliding = false;
                }
                else
                {
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                    _overrideFrame = 9;
                }
                return;
            }
            if (Mathf.Sin(_stateTimer * 0.85f) > 0.65f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _currentRow = 0;
            }
            else
            {
                PatrolGround(_def.moveSpeed);
            }
        }

        private void StepHopperShooter(Vector2 toPlayer, float dist, float dt)
        {
            if (Mathf.Abs(_rb.linearVelocity.y) < 0.08f)
            {
                _facingDir = toPlayer.x >= 0f ? 1f : -1f;
                if (_attackCooldown <= 0f && dist < 11f)
                {
                    _attackCooldown = 2.1f;
                    _rb.linearVelocity = new Vector2(_facingDir * _def.moveSpeed, 8.8f);
                    _currentRow = 2;
                    Color projColor = _def.index == 8 ? new Color(1f, 0.42f, 0.08f)
                        : _def.index == 17 ? new Color(0.32f, 0.96f, 0.25f)
                        : _def.index == 26 ? new Color(1f, 0.35f, 0.65f)
                        : new Color(0.45f, 0.95f, 0.35f);
                    GameManager.Instance.Projectiles.Spawn(
                        (Vector2)transform.position + new Vector2(_facingDir * 0.55f, 0.6f),
                        new Vector2(_facingDir * 7.2f, 2.2f),
                        ProjectileKind.EnemyOrb, false, 1, projColor, 0.36f, 10f, 0, 2.4f);
                }
                else
                {
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                    _currentRow = 0; // living breathing idle between hops
                }
            }
            else
            {
                _currentRow = 1;
            }
        }

        private void StepAmbushPlant(Vector2 toPlayer, float dist)
        {
            _facingDir = toPlayer.x >= 0f ? 1f : -1f;
            if (dist < 10f)
            {
                _currentRow = _attackCooldown < 0.45f ? 2 : 0;
                if (_attackCooldown <= 0f)
                {
                    _attackCooldown = 2.5f;
                    Vector2 dir = (toPlayer + Vector2.up * 0.5f).normalized;
                    GameManager.Instance.Projectiles.Spawn(
                        (Vector2)transform.position + Vector2.up * 0.6f,
                        dir * 6.8f, ProjectileKind.EnemyOrb, false, 1, new Color(0.85f, 0.22f, 0.9f), 0.38f, 0f, 0, 2.8f);
                }
            }
            else
            {
                _currentRow = 0;
            }
        }

        private void StepRangedToss(Vector2 toPlayer, float dist)
        {
            if (dist < 9.5f && _attackCooldown <= 0f)
            {
                _facingDir = toPlayer.x >= 0f ? 1f : -1f;
                _attackCooldown = 2.4f;
                _currentRow = 2;
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

                ProjectileKind pk = (_def.index == 18 || _def.index == 12) ? ProjectileKind.EnemyBoomerang : ProjectileKind.EnemyBomb;
                Color col = _def.index == 9 ? new Color(0.45f, 0.9f, 1f)
                    : _def.index == 13 ? new Color(0.3f, 0.92f, 0.95f)
                    : _def.index == 18 ? new Color(0.95f, 0.94f, 0.85f)
                    : new Color(0.95f, 0.65f, 0.2f);
                GameManager.Instance.Projectiles.Spawn(
                    (Vector2)transform.position + new Vector2(_facingDir * 0.55f, 0.72f),
                    new Vector2(_facingDir * 7.6f, pk == ProjectileKind.EnemyBomb ? 5.2f : 0.6f),
                    pk, false, 1, col, 0.38f, pk == ProjectileKind.EnemyBomb ? 14f : 0f, 0, 2.6f);
            }
            else if (Mathf.Sin(_stateTimer * 0.9f) > 0.55f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _currentRow = 0;
            }
            else
            {
                PatrolGround(_def.moveSpeed);
            }
        }

        private void StepSkyDropper(PlayerController player, float dist, float dt)
        {
            float targetX = Mathf.Clamp(player.transform.position.x, _homePos.x - 10f, _homePos.x + 10f);
            float x = Mathf.MoveTowards(transform.position.x, targetX, _def.moveSpeed * dt);
            float y = _baseY + Mathf.Sin(_stateTimer * 2.4f) * 0.55f;
            _facingDir = (player.transform.position.x >= transform.position.x) ? 1f : -1f;
            transform.position = new Vector3(x, y, 0f);
            _currentRow = Mathf.Abs(targetX - transform.position.x) > 0.6f ? 1 : 0;

            if (dist < 10f && _attackCooldown <= 0f)
            {
                _attackCooldown = 2.6f;
                _currentRow = 2;
                GameManager.Instance.Projectiles.Spawn(
                    (Vector2)transform.position + Vector2.down * 0.55f,
                    new Vector2(0f, -2.5f), ProjectileKind.EnemyBomb, false, 1, new Color(0.75f, 0.35f, 0.85f), 0.38f, 12f, 0, 2.6f);
            }
        }

        private void StepSpikyRoller(Vector2 toPlayer, float dist)
        {
            if (dist < 7.5f && Mathf.Abs(toPlayer.y) < 2.2f)
            {
                _facingDir = toPlayer.x >= 0f ? 1f : -1f;
                _rb.linearVelocity = new Vector2(_facingDir * (_def.moveSpeed * 1.9f), _rb.linearVelocity.y);
                _currentRow = 2;
            }
            else if (Mathf.Sin(_stateTimer * 0.8f) > 0.65f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _currentRow = 0;
            }
            else
            {
                PatrolGround(_def.moveSpeed);
            }
        }

        private void StepShyGhost(PlayerController player, Vector2 toPlayer, float dist, float dt)
        {
            // Authentic Super Mario World Boo-nion! Freezes, blushes & becomes translucent when watched!
            bool playerFacingGhost = (player.FacingDir > 0f && transform.position.x > player.transform.position.x)
                                  || (player.FacingDir < 0f && transform.position.x < player.transform.position.x);
            _facingDir = toPlayer.x >= 0f ? 1f : -1f;
            if (playerFacingGhost && dist < 12f)
            {
                _overrideFrame = 9; // Bashfully covering face & blushing!
                if (_sr != null) _sr.color = new Color(1f, 1f, 1f, 0.58f);
                return;
            }
            if (_sr != null) _sr.color = new Color(1f, 1f, 1f, 0.92f);
            if (dist < 11f)
            {
                Vector2 next = Vector2.MoveTowards(transform.position, player.transform.position + Vector3.up * 0.65f, _def.moveSpeed * dt);
                transform.position = new Vector3(next.x, next.y, 0f);
                _currentRow = 1;
            }
            else
            {
                float y = _baseY + Mathf.Sin(_stateTimer * 2.2f) * 0.45f;
                transform.position = new Vector3(transform.position.x, y, 0f);
                _currentRow = 0;
            }
        }

        private void StepSwooperFlyer(Vector2 toPlayer, float dist, float dt)
        {
            float px = _homePos.x + Mathf.Sin(_stateTimer * 1.15f) * _patrolHalfWidth;
            float py = _baseY + Mathf.Sin(_stateTimer * 2.8f) * 0.9f;
            _facingDir = px >= transform.position.x ? 1f : -1f;
            transform.position = new Vector3(px, py, 0f);
            _currentRow = dist < 8f ? 1 : 0;

            if (dist < 9.5f && _attackCooldown <= 0f)
            {
                _attackCooldown = 2.4f;
                _currentRow = 2;
                Vector2 dir = (toPlayer + Vector2.up * 0.5f).normalized;
                Color c = _def.index == 22 ? new Color(1f, 0.95f, 0.25f)
                    : _def.index == 27 ? new Color(0.3f, 0.95f, 1f)
                    : _def.index == 16 ? new Color(0.92f, 0.3f, 1f)
                    : new Color(1f, 0.8f, 0.2f);
                GameManager.Instance.Projectiles.Spawn(transform.position, dir * 7.4f, ProjectileKind.EnemyOrb, false, 1, c, 0.36f, 0f, 0, 2.5f);
            }
        }

        private void StepInflateMine(float dist, float dt)
        {
            float px = _homePos.x + Mathf.Sin(_stateTimer * 0.9f) * (_patrolHalfWidth * 0.7f);
            float py = _baseY + Mathf.Cos(_stateTimer * 1.6f) * 0.5f;
            _facingDir = px >= transform.position.x ? 1f : -1f;
            transform.position = new Vector3(px, py, 0f);
            _isInflated = dist < 4.5f;
            if (_isInflated)
            {
                _overrideFrame = 10; // Full spiky inflated watermelon mine!
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (_def.scale * 1.32f), dt * 6f);
            }
            else
            {
                _currentRow = 0;
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * _def.scale, dt * 6f);
            }
        }

        private void StepThwompSlam(PlayerController player, float dt)
        {
            if (_isSlamming)
            {
                transform.position += Vector3.down * (19f * dt);
                _overrideFrame = 9;
                if (transform.position.y <= _baseY - 4.2f)
                {
                    _isSlamming = false;
                    _isRising = true;
                    _attackCooldown = 1.1f;
                    GameManager.Instance?.CameraCtrl?.AddShake(0.32f);
                    GameManager.Instance?.Audio?.PlaySfx(SfxType.BlockBump, -0.25f);
                    GameManager.Instance?.Vfx?.SpawnDustPuff(transform.position + Vector3.down * 0.5f, 10);
                }
                return;
            }
            if (_isRising)
            {
                if (_attackCooldown > 0f)
                {
                    _overrideFrame = 11;
                    return;
                }
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(_homePos.x, _baseY, 0f), 3.6f * dt);
                _overrideFrame = 12;
                if (Mathf.Abs(transform.position.y - _baseY) < 0.05f)
                {
                    _isRising = false;
                    _attackCooldown = 1.2f;
                }
                return;
            }

            // Hover & wait for player to pass underneath — with fair 0.25s angry rumble telegraph before drop!
            if (_thwompWarningTimer > 0f)
            {
                _thwompWarningTimer -= dt;
                float jitter = Mathf.Sin(Time.time * 65f) * 0.10f;
                transform.position = new Vector3(_homePos.x + jitter, _baseY, 0f);
                _overrideFrame = 6;
                if (_thwompWarningTimer <= 0f)
                {
                    transform.position = new Vector3(_homePos.x, _baseY, 0f);
                    _isSlamming = true;
                }
                return;
            }
            float dx = Mathf.Abs(player.transform.position.x - transform.position.x);
            if (dx < 2.4f && player.transform.position.y < transform.position.y && _attackCooldown <= 0f)
            {
                _thwompWarningTimer = 0.26f;
                _overrideFrame = 5;
            }
            else
            {
                _currentRow = dx < 4.5f ? 1 : 0;
            }
        }

        private void StepTeleportWizard(Vector2 toPlayer, float dist, float dt)
        {
            _facingDir = toPlayer.x >= 0f ? 1f : -1f;
            float y = _baseY + Mathf.Sin(_stateTimer * 2.2f) * 0.4f;
            transform.position = new Vector3(transform.position.x, y, 0f);
            _currentRow = 0;

            if (dist < 11f && _attackCooldown <= 0f)
            {
                _attackCooldown = 2.5f;
                _currentRow = 2;
                Vector2 dir = (toPlayer + Vector2.up * 0.5f).normalized;
                Color spellCol = _def.index == 20 ? new Color(0.45f, 0.95f, 1f) : new Color(0.55f, 0.25f, 0.95f);
                GameManager.Instance.Projectiles.Spawn(transform.position, dir * 8.2f, ProjectileKind.EnemyStarRing, false, 1, spellCol, 0.42f, 0f, 0, 2.8f);

                // Umbra Truffle (#23) leaves its classic wooden mushroom-log decoy behind when vanishing!
                if (_def.index == 23)
                {
                    Sprite[] sheet = _assets.GetEnemySprites(23);
                    if (sheet != null && sheet.Length > 12)
                        GameManager.Instance.Vfx?.SpawnAfterimage(transform.position, sheet[12], _sr.flipX, Color.white, 1.15f);
                }
                // Blink to opposite side of patrol area!
                GameManager.Instance.Vfx?.SpawnBurst(transform.position, spellCol, 8, 4f);
                float nextX = _homePos.x + (transform.position.x >= _homePos.x ? -_patrolHalfWidth * 0.7f : _patrolHalfWidth * 0.7f);
                transform.position = new Vector3(nextX, _baseY, 0f);
                GameManager.Instance.Vfx?.SpawnBurst(transform.position, spellCol, 8, 4f);
            }
        }

        private void StepBurrowMole(Vector2 toPlayer, float dist)
        {
            if (dist > 7.5f)
            {
                _isSubmerged = true;
                _overrideFrame = 8; // Peeking out of soil mound!
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            }
            else
            {
                if (_isSubmerged)
                {
                    _isSubmerged = false;
                    _rb.linearVelocity = new Vector2(0f, 7.5f);
                    GameManager.Instance.Vfx?.SpawnDustPuff(transform.position, 8);
                }
                StepStomperCharger(toPlayer, dist);
            }
        }

        private void StepCosmicOrbiter(Vector2 toPlayer, float dist, float dt)
        {
            float px = _homePos.x + Mathf.Cos(_stateTimer * 1.4f) * 3.0f;
            float py = _baseY + Mathf.Sin(_stateTimer * 2.2f) * 1.2f;
            _facingDir = toPlayer.x >= 0f ? 1f : -1f;
            transform.position = new Vector3(px, py, 0f);
            _currentRow = 0;

            if (dist < 11.5f && _attackCooldown <= 0f)
            {
                _attackCooldown = 2.6f;
                _currentRow = 2;
                for (int k = 0; k < 3; k++)
                {
                    float ang = Mathf.Atan2(toPlayer.y, toPlayer.x) + (k - 1) * 0.32f;
                    GameManager.Instance.Projectiles.Spawn(
                        transform.position,
                        new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 7.0f,
                        ProjectileKind.EnemyStarRing, false, 1, new Color(1f, 0.85f, 0.25f), 0.38f, 0f, 0, 2.8f);
                }
            }
        }

        private void CheckPlayerInteraction(PlayerController player)
        {
            if (_defeated) return;
            Vector2 pCenter = (Vector2)player.transform.position + Vector2.up * 0.58f;
            Vector2 eCenter = (Vector2)transform.position + (_assets.IsEnemyFlying(_def.index) ? Vector2.zero : Vector2.up * 0.48f);
            Vector2 delta = pCenter - eCenter;
            if (Mathf.Abs(delta.x) > 0.82f || Mathf.Abs(delta.y) > 0.88f) return;

            // Player diving/dashing/drilling smashes through!
            if (player.IsGroundSlamming || player.IsDrilling)
            {
                TakeDamage(3, player.FacingDir, player.ActivePower);
                return;
            }

            // Check Super Mario World stomp from above!
            bool stomping = delta.y > 0.28f && player.Velocity.y <= 0.6f;
            if (stomping)
            {
                // Jellyberry Blob (#26) acts as a super-bouncy gummy trampoline!
                if (_def.index == 26)
                {
                    player.BounceFromStomp(true);
                    TakeDamage(1, player.FacingDir, PowerType.Base);
                    return;
                }

                // Koopa Radish (#1) retracts into kickable shell on stomp!
                if (_def.behavior == EnemyBehaviorType.ShellKoopa && !_inShell)
                {
                    _inShell = true;
                    _shellSliding = false;
                    player.BounceFromStomp(Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z));
                    return;
                }

                if (_def.stompImmune && !_inShell && !_crumbled)
                {
                    player.TakeDamage(1, delta.x >= 0f ? 1f : -1f);
                    return;
                }

                player.BounceFromStomp(Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z));
                TakeDamage(1, player.FacingDir, PowerType.Base);
                return;
            }

            // Kick stationary Koopa shell!
            if (_inShell && !_shellSliding)
            {
                _shellSliding = true;
                _facingDir = delta.x >= 0f ? -1f : 1f;
                GameManager.Instance.Audio?.PlaySfx(SfxType.Stomp, 0.25f);
                return;
            }

            if (_crumbled) return; // Crumble pile is harmless!

            // Otherwise enemy hurts player
            player.TakeDamage(1, delta.x >= 0f ? 1f : -1f);
        }

        private void UpdateVisuals(float dt)
        {
            if (_sr == null) return;
            // Enemy sprite sheets natively face LEFT; flipX when facing RIGHT
            _sr.flipX = _facingDir > 0f;

            if (_shieldBlockTimer > 0f)
            {
                _shieldBlockTimer -= dt;
                _overrideFrame = 12; // Fortress kite-shield block pose!
            }

            int frame = _overrideFrame >= 0
                ? _overrideFrame
                : (_currentRow * 4 + (Mathf.FloorToInt(_animTimer * (_currentRow == 0 ? 5.2f : 9.0f)) % 4));
            ApplySpriteFrame(frame);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                _sr.color = new Color(1f, 0.45f, 0.45f, 1f);
            }
            else if (_def.behavior != EnemyBehaviorType.ShyGhost)
            {
                _sr.color = Color.white;
            }
        }

        private void ApplySpriteFrame(int frame)
        {
            Sprite[] sheet = _assets.GetEnemySprites(_def.index);
            if (sheet != null && sheet.Length > 0)
                _sr.sprite = sheet[Mathf.Clamp(frame, 0, sheet.Length - 1)];
        }
    }
}
