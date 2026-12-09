using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Nintendo-grade Super Mario World x Metroidvania 2D player controller.
    /// Features coyote time, jump buffering, variable jump height, apex gravity hang,
    /// corner nudging, wall-slide/wall-jump, underwater swimming, stomp-bounce combos,
    /// and full active gameplay mechanics for all 6 Metroidvania Power Forms.
    /// Zero per-frame heap allocations in Update/FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        public float maxRunSpeed = 8.4f;
        public float sprintBonus = 2.0f;
        public float groundAccel = 62f;
        public float groundDecel = 58f;
        public float iceDecel = 14f;
        public float airAccel = 40f;
        public float airDecel = 22f;

        [Header("Jump & Gravity Tuning")]
        public float jumpVelocity = 14.2f;
        public float baseGravity = 36f;
        public float fallGravityMult = 1.65f;
        public float apexGravityMult = 0.58f;
        public float jumpCutMult = 0.45f;
        public float maxFallSpeed = 20f;
        public float coyoteDuration = 0.13f;
        public float jumpBufferDuration = 0.13f;
        public float wallSlideMaxFall = 3.2f;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private PlayerAnimator _anim;
        private SpriteRenderer _whipBeamSr;
        private Transform _whipBeamTr;
        private SpriteRenderer _auraSr;
        private Transform _shadowTr;
        private SpriteRenderer _shadowSr;

        private readonly Collider2D[] _overlapBuf = new Collider2D[12];
        private static readonly ContactFilter2D AllFilter = ContactFilter2D.noFilter;
        private Collider2D _standingOneWayCol;
        private Collider2D _ignoredOneWayCol;
        private float _ignoreOneWayTimer;
        private float _capeSparkleTimer;
        private bool _isCapeDiving;
        private float _capeDiveMomentum;

        // Input state (supports both live input and automated test injection)
        private float _inputX;
        private float _inputY;
        private bool _jumpHeld;
        private bool _jumpPressed;
        private bool _actionPressed;
        private bool _sprintHeld;
        private bool _testOverrideInput;

        // Movement state
        private float _facingDir = 1f;
        private bool _isGrounded;
        private bool _wasGrounded;
        private bool _onWallLeft;
        private bool _onWallRight;
        private bool _isWallSliding;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _wallJumpLockTimer;
        private float _invulnTimer;
        private float _hurtStunTimer;
        private float _victoryPoseTimer;
        private int _stompCombo;
        private float _runDustTimer;

        // Environment flags set per world
        private bool _isUnderwater;
        private bool _isSlippery;
        private bool _inUpdraft;

        // Active power state
        private PowerType _activePower = PowerType.Base;
        private float _powerCooldown;
        private float _powerActionTimer;
        private float _powerActionDuration = 0.28f;
        private bool _isDashing;
        private bool _isGroundSlamming;
        private bool _isDrilling;
        private bool _isCrouchingShield;
        private bool _isCapeGliding;
        private bool _airDashAvailable = true;
        private float _afterimageTimer;
        private bool _hasBubbleShield;
        private float _bubbleShieldRecharge;

        // Grapple state (Briar Whip)
        private bool _isGrappling;
        private Vector2 _grappleAnchor;
        private float _grappleLength;

        public float FacingDir => _facingDir;
        public bool IsGrounded => _isGrounded;
        public PowerType ActivePower => _activePower;
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public bool IsInvulnerable => _invulnTimer > 0f || _isDashing || _isGroundSlamming || _isDrilling;
        public bool IsDrilling => _isDrilling;
        public bool IsGroundSlamming => _isGroundSlamming;
        public bool IsCrouchingShield => _isCrouchingShield;
        public bool IsCapeGliding => _isCapeGliding;
        public int StompCombo => _stompCombo;

        public void Initialize(AssetRegistry assets)
        {
            gameObject.name = "SuperBeetBoy";
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f; // custom tuned Mario physics gravity!
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _col = gameObject.AddComponent<BoxCollider2D>();
            _col.size = new Vector2(0.72f, 1.18f);
            _col.offset = new Vector2(0f, 0.59f);

            // Visual child anchored at feet (0,0) for elastic squash & stretch without shifting physics collider!
            GameObject vis = new GameObject("Visual");
            vis.transform.SetParent(transform, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            _anim = gameObject.AddComponent<PlayerAnimator>();
            _anim.Initialize(assets, sr, vis.transform);

            // Briar Whip extendable vine beam child
            GameObject beam = new GameObject("WhipBeam");
            beam.transform.SetParent(transform, false);
            _whipBeamTr = beam.transform;
            _whipBeamSr = beam.AddComponent<SpriteRenderer>();
            _whipBeamSr.sprite = assets.WhiteSquareSprite;
            _whipBeamSr.color = new Color(0.22f, 0.88f, 0.34f, 0.95f);
            _whipBeamSr.sortingOrder = 32;
            beam.SetActive(false);

            // Subtle power aura ring (Bubble Shield / Flame Lantern)
            GameObject aura = new GameObject("PowerAura");
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            aura.transform.localScale = new Vector3(1.85f, 1.85f, 1f);
            _auraSr = aura.AddComponent<SpriteRenderer>();
            _auraSr.sprite = assets.SoftCircleSprite;
            _auraSr.sortingOrder = 26;
            _auraSr.enabled = false;

            // Grounded contact shadow disc right under Super Beet Boy's boots for crisp landing perception!
            GameObject shadow = new GameObject("FootShadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            shadow.transform.localScale = new Vector3(0.95f, 0.26f, 1f);
            _shadowTr = shadow.transform;
            _shadowSr = shadow.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = assets.SoftCircleSprite;
            _shadowSr.color = new Color(0.05f, 0.03f, 0.12f, 0.42f);
            _shadowSr.sortingOrder = 25;
        }

        public void ConfigureForWorld(WorldDefinition world)
        {
            _isUnderwater = world != null && world.isUnderwater;
            _isSlippery = world != null && world.isSlippery;
            _inUpdraft = false;
            _isGrappling = false;
            _isDashing = false;
            _isGroundSlamming = false;
            _isDrilling = false;
            if (_whipBeamTr != null) _whipBeamTr.gameObject.SetActive(false);
        }

        public void TeleportTo(Vector2 pos)
        {
            transform.position = new Vector3(pos.x, pos.y, 0f);
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            _isGrappling = false;
            _isDashing = false;
            _isGroundSlamming = false;
            _isDrilling = false;
            _stompCombo = 0;
            if (_whipBeamTr != null) _whipBeamTr.gameObject.SetActive(false);
        }

        public void SetPower(PowerType power)
        {
            _activePower = power;
            _anim?.SetPower(power);
            _hasBubbleShield = (power == PowerType.DewdropAqua);
            _bubbleShieldRecharge = 0f;
            _isGrappling = false;
            if (_whipBeamTr != null) _whipBeamTr.gameObject.SetActive(false);
            UpdateAuraVisual();
        }

        public void TriggerVictoryPose(float duration = 2.0f)
        {
            _victoryPoseTimer = duration;
            if (_rb != null) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }

        public void SetInUpdraft(bool active) => _inUpdraft = active;

        /// <summary>Allows PlayMode automated tests to drive player inputs cleanly.</summary>
        public void SetTestInput(float moveX, float moveY, bool jumpHeld, bool jumpPressed, bool actionPressed)
        {
            _testOverrideInput = true;
            _inputX = moveX;
            _inputY = moveY;
            _jumpHeld = jumpHeld;
            if (jumpPressed) _jumpPressed = true;
            if (actionPressed) _actionPressed = true;
        }

        public void ClearTestInput() => _testOverrideInput = false;

        public void LaunchFromSpring(float launchVel)
        {
            Vector2 v = _rb.linearVelocity;
            v.y = launchVel;
            _rb.linearVelocity = v;
            _isGrounded = false;
            _coyoteTimer = 0f;
            _airDashAvailable = true;
            _anim?.TriggerSquash(0.76f, 1.32f);
            GameManager.Instance?.Audio?.PlaySfx(SfxType.Spring);
            GameManager.Instance?.Vfx?.SpawnBurst(transform.position, new Color(1f, 0.9f, 0.3f, 1f), 8, 5f, 0.25f);
        }

        public void BounceFromStomp(bool highBounce)
        {
            _stompCombo++;
            float bounceVel = highBounce ? 14.8f : 10.6f;
            Vector2 v = _rb.linearVelocity;
            v.y = bounceVel;
            _rb.linearVelocity = v;
            _airDashAvailable = true;
            _isGroundSlamming = false;
            _anim?.TriggerSquash(1.25f, 0.78f);
            GameManager.Instance?.Audio?.PlaySfx(SfxType.Stomp, Mathf.Min(0.4f, (_stompCombo - 1) * 0.08f));
            GameManager.Instance?.TriggerHitStop(0.038f);
            GameManager.Instance?.CameraCtrl?.AddShake(0.18f);
            GameManager.Instance?.AwardStompScore(_stompCombo, transform.position);
        }

        public void TakeDamage(int amount, float knockDirX)
        {
            if (IsInvulnerable || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            // Acorn Drill shell crouch blocks frontal/top damage!
            if (_isCrouchingShield && _activePower == PowerType.AcornDrill)
            {
                GameManager.Instance.Audio?.PlaySfx(SfxType.BlockBump);
                GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.95f, 0.75f, 0.35f), 6, 4f);
                return;
            }

            // Dewdrop Aqua Bubble Shield absorbs one hit!
            if (_hasBubbleShield && _activePower == PowerType.DewdropAqua)
            {
                _hasBubbleShield = false;
                _bubbleShieldRecharge = 7.0f;
                _invulnTimer = 0.8f;
                GameManager.Instance.Audio?.PlaySfx(SfxType.Spring, 0.2f);
                GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.7f, new Color(0.35f, 0.92f, 1f), 12, 5.5f);
                UpdateAuraVisual();
                return;
            }

            _invulnTimer = 1.35f;
            _hurtStunTimer = 0.22f;
            _isGrappling = false;
            _isDashing = false;
            _isDrilling = false;
            _isGroundSlamming = false;
            _rb.linearVelocity = new Vector2(knockDirX * 6.5f, 7.5f);
            _anim?.TriggerDamageFlash(_invulnTimer);
            GameManager.Instance.CameraCtrl?.AddShake(0.42f);
            GameManager.Instance.Audio?.PlaySfx(SfxType.Hurt);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.95f, 0.2f, 0.4f), 10, 5f);
            GameManager.Instance.DamagePlayer(amount);
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            float dt = Time.deltaTime;

            if (!_testOverrideInput)
            {
                ReadLiveInputs();
            }

            if (_jumpPressed)
            {
                _jumpBufferTimer = jumpBufferDuration;
                _jumpPressed = false;
            }
            else if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= dt;
            }

            if (_powerCooldown > 0f) _powerCooldown -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_hurtStunTimer > 0f) _hurtStunTimer -= dt;
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer -= dt;
            if (_victoryPoseTimer > 0f) _victoryPoseTimer -= dt;

            if (_activePower == PowerType.DewdropAqua && !_hasBubbleShield)
            {
                _bubbleShieldRecharge -= dt;
                if (_bubbleShieldRecharge <= 0f)
                {
                    _hasBubbleShield = true;
                    UpdateAuraVisual();
                }
            }

            if (_actionPressed)
            {
                _actionPressed = false;
                if (_powerCooldown <= 0f && _hurtStunTimer <= 0f)
                    ExecuteActivePower();
            }

            UpdateVisualAnimation(dt);
        }

        private void ReadLiveInputs()
        {
            InputRouter inp = GameManager.Instance.Inputs;
            if (inp == null) return;

            _inputX = inp.MoveX;
            _inputY = inp.MoveY;
            _jumpHeld = inp.JumpHeld;
            if (inp.JumpPressed) _jumpPressed = true;
            if (inp.ActionPressed) _actionPressed = true;
            _sprintHeld = inp.SprintHeld;

            if (inp.DirectPowerSlot >= 0)
                GameManager.Instance.TrySelectPower((PowerType)inp.DirectPowerSlot);
            else if (inp.PowerCycleDelta != 0)
                GameManager.Instance.CyclePower(inp.PowerCycleDelta);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                return;
            }

            float dt = Time.fixedDeltaTime;
            SenseEnvironment();

            if (_isGrounded && !_wasGrounded)
            {
                OnLanded();
            }
            _wasGrounded = _isGrounded;

            if (_isGrounded)
            {
                _coyoteTimer = coyoteDuration;
                _airDashAvailable = true;
                _stompCombo = 0;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            }

            if (_inputX > 0.05f && _wallJumpLockTimer <= 0f) _facingDir = 1f;
            else if (_inputX < -0.05f && _wallJumpLockTimer <= 0f) _facingDir = -1f;
            _anim?.SetFacing(_facingDir);

            // Handle active special power motion states
            if (_powerActionTimer > 0f)
            {
                _powerActionTimer -= dt;
                if (_powerActionTimer <= 0f)
                {
                    _isDashing = false;
                    _isDrilling = false;
                    if (_whipBeamTr != null && !_isGrappling) _whipBeamTr.gameObject.SetActive(false);
                }
            }

            if (_isGrappling)
            {
                StepGrapplePhysics(dt);
                return;
            }

            if (_isDashing || _isDrilling)
            {
                StepBurstMotion(dt);
                return;
            }

            if (_isGroundSlamming)
            {
                StepGroundSlam(dt);
                return;
            }

            // Normal platforming OR underwater swim physics
            if (_isUnderwater)
                StepUnderwaterPhysics(dt);
            else
                StepPlatformerPhysics(dt);

            // Pitfall safety respawn
            if (transform.position.y < -8f)
            {
                GameManager.Instance.HandlePlayerPitfall();
            }
        }

        private void SenseEnvironment()
        {
            Vector2 pos = _rb.position;
            // Ground box right under feet
            Vector2 footCenter = new Vector2(pos.x, pos.y + 0.02f);
            Vector2 footSize = new Vector2(0.58f, 0.12f);
            int gHits = Physics2D.OverlapBox(footCenter, footSize, 0f, AllFilter, _overlapBuf);
            _isGrounded = false;
            _standingOneWayCol = null;
            for (int i = 0; i < gHits; i++)
            {
                Collider2D c = _overlapBuf[i];
                if (IsSolidGround(c))
                {
                    _isGrounded = true;
                    if (c.GetComponent<PlatformEffector2D>() != null)
                        _standingOneWayCol = c;
                    break;
                }
            }

            // Re-enable temporarily ignored one-way platform after drop-through window
            if (_ignoreOneWayTimer > 0f)
            {
                _ignoreOneWayTimer -= Time.fixedDeltaTime;
                if (_ignoreOneWayTimer <= 0f && _ignoredOneWayCol != null)
                {
                    Physics2D.IgnoreCollision(_col, _ignoredOneWayCol, false);
                    _ignoredOneWayCol = null;
                }
            }

            // Wall checks left/right
            _onWallLeft = CheckWall(new Vector2(pos.x - 0.40f, pos.y + 0.62f));
            _onWallRight = CheckWall(new Vector2(pos.x + 0.40f, pos.y + 0.62f));
        }

        private bool CheckWall(Vector2 center)
        {
            int hits = Physics2D.OverlapBox(center, new Vector2(0.10f, 0.78f), 0f, AllFilter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                Collider2D c = _overlapBuf[i];
                if (IsSolidGround(c) && c.GetComponent<PlatformEffector2D>() == null)
                    return true;
            }
            return false;
        }

        private bool IsSolidGround(Collider2D c)
        {
            if (c == null || c == _col || c.isTrigger) return false;
            if (c.GetComponent<EnemyBase>() != null || c.GetComponent<FinalBossController>() != null) return false;
            return true;
        }

        private void StepPlatformerPhysics(float dt)
        {
            Vector2 vel = _rb.linearVelocity;
            _isCrouchingShield = _isGrounded && _inputY < -0.55f && Mathf.Abs(_inputX) < 0.25f;

            // Horizontal acceleration with crisp Nintendo ground/air feel
            float topSpeed = maxRunSpeed + (_sprintHeld ? sprintBonus : 0f);
            if (_isCrouchingShield) topSpeed = 0f;
            float targetVx = _inputX * topSpeed;
            float accel;
            if (_wallJumpLockTimer > 0f)
                accel = airAccel * 0.45f;
            else if (_isGrounded)
                accel = Mathf.Abs(targetVx) > 0.1f ? groundAccel : (_isSlippery ? iceDecel : groundDecel);
            else
                accel = Mathf.Abs(targetVx) > 0.1f ? airAccel : airDecel;

            if (_hurtStunTimer <= 0f)
            {
                // Skid-brake turnaround juice when slamming opposite direction at high speed!
                if (_isGrounded && Mathf.Abs(vel.x) > 5.2f && Mathf.Abs(_inputX) > 0.2f && Mathf.Sign(_inputX) != Mathf.Sign(vel.x))
                {
                    _runDustTimer -= dt * 3f;
                    if (_runDustTimer <= 0f)
                    {
                        _runDustTimer = 0.12f;
                        GameManager.Instance.Vfx?.SpawnDustPuff(transform.position, 4);
                    }
                }
                vel.x = Mathf.MoveTowards(vel.x, targetVx, accel * dt);
            }

            // Wall sliding
            _isWallSliding = !_isGrounded && vel.y < -0.5f && ((_onWallLeft && _inputX < -0.1f) || (_onWallRight && _inputX > 0.1f));

            // Drop-through one-way platform (Down + Jump) OR normal Jump / Wall-Jump
            if (_jumpBufferTimer > 0f && _hurtStunTimer <= 0f)
            {
                if (_isGrounded && _inputY < -0.55f && _standingOneWayCol != null)
                {
                    _ignoredOneWayCol = _standingOneWayCol;
                    _ignoreOneWayTimer = 0.24f;
                    Physics2D.IgnoreCollision(_col, _ignoredOneWayCol, true);
                    vel.y = -2.2f;
                    _isGrounded = false;
                    _coyoteTimer = 0f;
                    _jumpBufferTimer = 0f;
                }
                else if (_coyoteTimer > 0f)
                {
                    vel.y = jumpVelocity;
                    _coyoteTimer = 0f;
                    _jumpBufferTimer = 0f;
                    _isGrounded = false;
                    _anim?.TriggerSquash(0.78f, 1.26f);
                    GameManager.Instance.Audio?.PlaySfx(SfxType.Jump);
                    GameManager.Instance.Vfx?.SpawnDustPuff(transform.position, 5);
                }
                else if (_onWallLeft || _onWallRight)
                {
                    float pushDir = _onWallLeft ? 1f : -1f;
                    vel.x = pushDir * (maxRunSpeed * 0.95f);
                    vel.y = jumpVelocity * 0.94f;
                    _facingDir = pushDir;
                    _wallJumpLockTimer = 0.14f;
                    _jumpBufferTimer = 0f;
                    _anim?.TriggerSquash(0.80f, 1.24f);
                    GameManager.Instance.Audio?.PlaySfx(SfxType.Jump, 0.12f);
                    GameManager.Instance.Vfx?.SpawnDustPuff(transform.position + new Vector3(-pushDir * 0.3f, 0.5f, 0f), 5);
                }
            }

            // Variable jump height cut when releasing jump early
            if (!_jumpHeld && vel.y > 2.5f && _hurtStunTimer <= 0f)
            {
                vel.y *= Mathf.Pow(jumpCutMult, dt * 16f);
            }

            // Golden Maple Cape glide, SMW dive-swoop momentum & Wind Updraft soaring!
            _isCapeGliding = false;
            _isCapeDiving = false;
            if (!_isGrounded && _activePower == PowerType.MapleCape && _jumpHeld && vel.y < 1.5f)
            {
                _isCapeGliding = true;
                bool pressingForward = Mathf.Abs(_inputX) > 0.25f && Mathf.Sign(_inputX) == Mathf.Sign(_facingDir);
                bool pullingBack = Mathf.Abs(_inputX) > 0.25f && Mathf.Sign(_inputX) != Mathf.Sign(_facingDir);

                if (_inUpdraft)
                {
                    vel.y = Mathf.Min(vel.y + 42f * dt, 12.2f);
                    _capeDiveMomentum = 0f;
                }
                else if (pressingForward && _inputY < -0.2f)
                {
                    _isCapeDiving = true;
                    _capeDiveMomentum = Mathf.Min(1.5f, _capeDiveMomentum + dt * 2.2f);
                    vel.y = Mathf.MoveTowards(vel.y, -9.5f, 34f * dt);
                }
                else if (pullingBack && _capeDiveMomentum > 0.25f)
                {
                    vel.y = Mathf.Min(vel.y + 38f * dt, 9.2f);
                    _capeDiveMomentum = Mathf.Max(0f, _capeDiveMomentum - dt * 2.6f);
                }
                else
                {
                    _capeDiveMomentum = Mathf.Max(0f, _capeDiveMomentum - dt * 1.2f);
                    if (vel.y < -2.2f)
                        vel.y = Mathf.MoveTowards(vel.y, -2.2f, 48f * dt);
                }
                vel.x = Mathf.MoveTowards(vel.x, _inputX * (maxRunSpeed + 2.6f), 28f * dt);

                _capeSparkleTimer -= dt;
                if (_capeSparkleTimer <= 0f)
                {
                    _capeSparkleTimer = 0.14f;
                    GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.45f, new Color(1f, 0.82f, 0.22f), 2, 1.8f, 0.18f, 0.25f, 1.5f);
                }
            }
            else
            {
                _capeDiveMomentum = 0f;
                // Tuned Mario gravity (hang at apex, snappy fast fall!)
                float gMult = 1f;
                if (Mathf.Abs(vel.y) < 1.6f && _jumpHeld) gMult = apexGravityMult;
                else if (vel.y < 0f) gMult = fallGravityMult;

                vel.y -= baseGravity * gMult * dt;
                if (_inUpdraft) vel.y += 28f * dt;
                if (_isWallSliding) vel.y = Mathf.Max(vel.y, -wallSlideMaxFall);
                else vel.y = Mathf.Max(vel.y, -maxFallSpeed);
            }

            // Subtle running foot dust
            if (_isGrounded && Mathf.Abs(vel.x) > 5.5f)
            {
                _runDustTimer -= dt;
                if (_runDustTimer <= 0f)
                {
                    _runDustTimer = 0.18f;
                    GameManager.Instance.Vfx?.SpawnDustPuff(transform.position, 2);
                }
            }

            // Ceiling corner-nudge correction while rising (classic Mario forgiveness!)
            if (vel.y > 3f)
            {
                CheckHeadBlockBump(ref vel);
            }

            _rb.linearVelocity = vel;
        }

        private void StepUnderwaterPhysics(float dt)
        {
            Vector2 vel = _rb.linearVelocity;
            bool hasAqua = _activePower == PowerType.DewdropAqua || GameManager.Instance.Save.HasPower(PowerType.DewdropAqua);
            float swimSpeed = hasAqua ? 7.6f : 4.4f;
            Vector2 target = new Vector2(_inputX * swimSpeed, _inputY * swimSpeed);
            if (_jumpHeld) target.y = Mathf.Max(target.y, hasAqua ? 6.8f : 4.8f);
            else if (Mathf.Abs(_inputY) < 0.1f) target.y = -1.6f; // gentle underwater sink

            vel = Vector2.MoveTowards(vel, target, (hasAqua ? 28f : 16f) * dt);
            _rb.linearVelocity = vel;
            _coyoteTimer = coyoteDuration;
            _airDashAvailable = true;
        }

        private void CheckHeadBlockBump(ref Vector2 vel)
        {
            Vector2 headCenter = new Vector2(_rb.position.x, _rb.position.y + 1.24f);
            int hits = Physics2D.OverlapBox(headCenter, new Vector2(0.56f, 0.12f), 0f, AllFilter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                InteractiveBlock block = _overlapBuf[i]?.GetComponent<InteractiveBlock>();
                if (block != null)
                {
                    block.BumpFromBelow(this);
                    vel.y = -1.5f;
                    return;
                }
            }

            // Mario/Celeste ceiling corner-correction nudge: if ONLY far-left or far-right corner grazes a solid ledge, glide cleanly past!
            bool leftHit = Physics2D.OverlapBox(new Vector2(_rb.position.x - 0.30f, _rb.position.y + 1.24f), new Vector2(0.10f, 0.10f), 0f, AllFilter, _overlapBuf) > 0 && IsSolidGround(_overlapBuf[0]);
            bool midHit = Physics2D.OverlapBox(new Vector2(_rb.position.x, _rb.position.y + 1.24f), new Vector2(0.18f, 0.10f), 0f, AllFilter, _overlapBuf) > 0 && IsSolidGround(_overlapBuf[0]);
            bool rightHit = Physics2D.OverlapBox(new Vector2(_rb.position.x + 0.30f, _rb.position.y + 1.24f), new Vector2(0.10f, 0.10f), 0f, AllFilter, _overlapBuf) > 0 && IsSolidGround(_overlapBuf[0]);
            if (!midHit)
            {
                if (leftHit && !rightHit) _rb.position += new Vector2(0.14f, 0f);
                else if (rightHit && !leftHit) _rb.position += new Vector2(-0.14f, 0f);
            }
        }

        private void OnLanded()
        {
            _anim?.TriggerSquash(1.24f, 0.78f);
            GameManager.Instance.Vfx?.SpawnDustPuff(transform.position, 6);
            if (_isGroundSlamming)
            {
                FinishGroundSlamImpact();
            }
        }

        private void ExecuteActivePower()
        {
            switch (_activePower)
            {
                case PowerType.Base:
                    // Quick energetic spin-hop kick / nudge
                    _powerCooldown = 0.30f;
                    _powerActionDuration = 0.22f;
                    _powerActionTimer = 0.22f;
                    PerformMeleeSweep(1.35f, 1, PowerType.Base, new Color(0.95f, 0.3f, 0.55f));
                    GameManager.Instance.Audio?.PlaySfx(SfxType.Whip, 0.2f);
                    break;

                case PowerType.BriarWhip:
                    ExecuteBriarWhip();
                    break;

                case PowerType.CometDash:
                    ExecuteCometDashOrSlam();
                    break;

                case PowerType.ChiliFlame:
                    ExecuteChiliFireball();
                    break;

                case PowerType.DewdropAqua:
                    ExecuteHydroJet();
                    break;

                case PowerType.AcornDrill:
                    ExecuteAcornDrill();
                    break;

                case PowerType.MapleCape:
                    ExecuteCapeSpin();
                    break;
            }
        }

        private void ExecuteBriarWhip()
        {
            _powerCooldown = 0.30f;
            _powerActionDuration = 0.24f;
            _powerActionTimer = 0.24f;
            GameManager.Instance.Audio?.PlaySfx(SfxType.Whip);

            // Check for overhead Vine Grapple Hook first!
            Vector2 center = _rb.position + new Vector2(_facingDir * 2.5f, 2.5f);
            int hits = Physics2D.OverlapCircle(center, 4.6f, AllFilter, _overlapBuf);
            VineHook bestHook = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hits; i++)
            {
                VineHook hook = _overlapBuf[i]?.GetComponent<VineHook>();
                if (hook != null)
                {
                    float d = Vector2.Distance(_rb.position, hook.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestHook = hook;
                    }
                }
            }

            if (bestHook != null && !_isGrounded)
            {
                _isGrappling = true;
                _grappleAnchor = bestHook.transform.position;
                _grappleLength = Mathf.Clamp(bestDist, 2.0f, 4.8f);
                _rb.linearVelocity = new Vector2(_facingDir * 10.5f, 5.5f);
                GameManager.Instance.Vfx?.SpawnBurst(_grappleAnchor, new Color(0.3f, 0.95f, 0.45f), 8, 4f);
                return;
            }

            // Otherwise lash thorny Briar Whip forward (3.2 units reach!)
            if (_whipBeamTr != null)
            {
                _whipBeamTr.gameObject.SetActive(true);
                _whipBeamTr.localPosition = new Vector3(_facingDir * 1.85f, 0.68f, 0f);
                _whipBeamTr.localScale = new Vector3(3.2f, 0.20f, 1f);
                _whipBeamTr.localRotation = Quaternion.identity;
            }
            PerformMeleeSweep(3.4f, 2, PowerType.BriarWhip, new Color(0.28f, 0.92f, 0.42f));
        }

        private void StepGrapplePhysics(float dt)
        {
            Vector2 pos = _rb.position + Vector2.up * 0.65f;
            Vector2 toAnchor = _grappleAnchor - pos;
            float dist = toAnchor.magnitude;
            Vector2 dir = dist > 0.01f ? toAnchor / dist : Vector2.up;

            // Update visual vine rope
            if (_whipBeamTr != null)
            {
                _whipBeamTr.gameObject.SetActive(true);
                Vector2 mid = (pos + _grappleAnchor) * 0.5f;
                _whipBeamTr.position = new Vector3(mid.x, mid.y, 0f);
                _whipBeamTr.localScale = new Vector3(dist, 0.16f, 1f);
                float ang = Mathf.Atan2(toAnchor.y, toAnchor.x) * Mathf.Rad2Deg;
                _whipBeamTr.rotation = Quaternion.Euler(0f, 0f, ang);
            }

            Vector2 vel = _rb.linearVelocity;
            vel.y -= baseGravity * 0.72f * dt;
            vel.x += _inputX * 22f * dt;

            // Constrain radius softly to swing arc
            if (dist > _grappleLength)
            {
                float radial = Vector2.Dot(vel, -dir);
                if (radial > 0f) vel += dir * (radial + 2.5f);
            }

            _rb.linearVelocity = vel;

            // Jump releases grapple with exhilarating forward-upward fling!
            if (_jumpBufferTimer > 0f || _isGrounded)
            {
                _isGrappling = false;
                _jumpBufferTimer = 0f;
                _rb.linearVelocity = new Vector2(_facingDir * 10.5f, 13.6f);
                _airDashAvailable = true;
                if (_whipBeamTr != null) _whipBeamTr.gameObject.SetActive(false);
                GameManager.Instance.Audio?.PlaySfx(SfxType.Jump, 0.16f);
            }
        }

        private void ExecuteCometDashOrSlam()
        {
            // Mid-air Down + Action => Meteor Ground Slam!
            if (!_isGrounded && _inputY < -0.45f)
            {
                _isGroundSlamming = true;
                _powerCooldown = 0.45f;
                _powerActionDuration = 0.50f;
                _powerActionTimer = 0.50f;
                _rb.linearVelocity = new Vector2(0f, -22f);
                GameManager.Instance.Audio?.PlaySfx(SfxType.Dash, -0.15f);
                return;
            }

            if (!_airDashAvailable && !_isGrounded) return;
            _airDashAvailable = false;
            _isDashing = true;
            _powerCooldown = 0.40f;
            _powerActionDuration = 0.22f;
            _powerActionTimer = 0.22f;
            _rb.linearVelocity = new Vector2(_facingDir * 18.5f, 0.5f);
            _anim?.TriggerSquash(1.32f, 0.76f);
            GameManager.Instance.Audio?.PlaySfx(SfxType.Dash);
            GameManager.Instance.CameraCtrl?.AddShake(0.18f);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.2f, 0.58f), 10, 6f);
        }

        private void ExecuteChiliFireball()
        {
            if (GameManager.Instance.Projectiles.CountPlayerActive() >= 3) return;
            _powerCooldown = 0.26f;
            _powerActionDuration = 0.24f;
            _powerActionTimer = 0.24f;
            Vector2 spawn = _rb.position + new Vector2(_facingDir * 0.72f, 0.72f);
            GameManager.Instance.Projectiles.Spawn(
                spawn,
                new Vector2(_facingDir * 12.8f, -1.2f),
                ProjectileKind.PlayerFireball,
                true,
                2,
                new Color(1f, 0.52f, 0.08f, 1f),
                scale: 0.48f,
                gravity: 26f,
                bounces: 4,
                lifetime: 3.0f
            );
            GameManager.Instance.Audio?.PlaySfx(SfxType.Fireball);
            GameManager.Instance.Vfx?.SpawnBurst(spawn, new Color(1f, 0.75f, 0.15f), 5, 3.5f, 0.22f);
        }

        private void ExecuteHydroJet()
        {
            _powerCooldown = 0.34f;
            _powerActionDuration = 0.22f;
            _powerActionTimer = 0.22f;
            _isDashing = true;
            Vector2 dir = new Vector2(Mathf.Abs(_inputX) > 0.1f ? _inputX : _facingDir, _isUnderwater ? _inputY : 0.15f).normalized;
            _rb.linearVelocity = dir * (_isUnderwater ? 15.5f : 13.5f);
            GameManager.Instance.Audio?.PlaySfx(SfxType.Cape, 0.15f);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.25f, 0.9f, 1f), 10, 5f);
        }

        private void ExecuteAcornDrill()
        {
            _isDrilling = true;
            _powerCooldown = 0.42f;
            _powerActionDuration = 0.30f;
            _powerActionTimer = 0.30f;
            _rb.linearVelocity = new Vector2(_facingDir * 14.5f, 0f);
            GameManager.Instance.Audio?.PlaySfx(SfxType.Drill);
            GameManager.Instance.CameraCtrl?.AddShake(0.14f);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0.85f, 0.62f, 0.3f), 8, 5f);
        }

        private void ExecuteCapeSpin()
        {
            _powerCooldown = 0.28f;
            _powerActionDuration = 0.24f;
            _powerActionTimer = 0.24f;
            if (!_isGrounded)
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Max(_rb.linearVelocity.y, 4.5f));
            GameManager.Instance.Audio?.PlaySfx(SfxType.Cape);
            GameManager.Instance.Projectiles.DeflectNearbyEnemyProjectiles(_rb.position + Vector2.up * 0.65f, 2.3f, _facingDir);
            PerformMeleeSweep(2.1f, 2, PowerType.MapleCape, new Color(1f, 0.78f, 0.22f));
        }

        private void StepBurstMotion(float dt)
        {
            _afterimageTimer -= dt;
            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = 0.045f;
                Color tint = _activePower == PowerType.CometDash ? new Color(1f, 0.25f, 0.62f)
                    : _activePower == PowerType.DewdropAqua ? new Color(0.25f, 0.92f, 1f)
                    : new Color(0.92f, 0.68f, 0.32f);
                GameManager.Instance.Vfx?.SpawnAfterimage(transform.position, _anim.CurrentSprite, _anim.FlipX, tint);
            }

            // Active dash/drill hitbox destroys enemies, breakable bricks, and matching gates!
            Vector2 hitCenter = _rb.position + new Vector2(_facingDir * 0.55f, 0.65f);
            int hits = Physics2D.OverlapCircle(hitCenter, 0.92f, AllFilter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                Collider2D c = _overlapBuf[i];
                if (c == null) continue;
                EnemyBase e = c.GetComponent<EnemyBase>();
                if (e != null && !e.IsDefeated)
                    e.TakeDamage(2, _facingDir, _activePower);
                FinalBossController boss = c.GetComponent<FinalBossController>();
                if (boss != null && boss.IsActive)
                    boss.TakeDamage(2, _activePower);
                MetroidvaniaGate gate = c.GetComponent<MetroidvaniaGate>();
                if (gate != null)
                    gate.TryUnlockWithAction(_activePower);
                InteractiveBlock blk = c.GetComponent<InteractiveBlock>();
                if (blk != null && blk.isBreakable)
                    blk.BreakBlock();
            }
        }

        private void StepGroundSlam(float dt)
        {
            _rb.linearVelocity = new Vector2(0f, -23f);
            _afterimageTimer -= dt;
            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = 0.04f;
                GameManager.Instance.Vfx?.SpawnAfterimage(transform.position, _anim.CurrentSprite, _anim.FlipX, new Color(1f, 0.2f, 0.55f));
            }
        }

        private void FinishGroundSlamImpact()
        {
            _isGroundSlamming = false;
            GameManager.Instance.CameraCtrl?.AddShake(0.45f);
            GameManager.Instance.Audio?.PlaySfx(SfxType.BossHit);
            GameManager.Instance.Vfx?.SpawnBurst(transform.position, new Color(1f, 0.3f, 0.65f), 16, 7.5f, 0.32f);

            int hits = Physics2D.OverlapCircle(_rb.position, 2.8f, AllFilter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                Collider2D c = _overlapBuf[i];
                if (c == null) continue;
                EnemyBase e = c.GetComponent<EnemyBase>();
                if (e != null && !e.IsDefeated) e.TakeDamage(3, e.transform.position.x >= transform.position.x ? 1f : -1f, PowerType.CometDash);
                FinalBossController boss = c.GetComponent<FinalBossController>();
                if (boss != null && boss.IsActive) boss.TakeDamage(3, PowerType.CometDash);
                MetroidvaniaGate gate = c.GetComponent<MetroidvaniaGate>();
                if (gate != null) gate.TryUnlockWithAction(PowerType.CometDash);
                InteractiveBlock blk = c.GetComponent<InteractiveBlock>();
                if (blk != null && blk.isBreakable) blk.BreakBlock();
            }
        }

        private void PerformMeleeSweep(float reach, int damage, PowerType power, Color sparkColor)
        {
            Vector2 hitCenter = _rb.position + new Vector2(_facingDir * (reach * 0.55f), 0.68f);
            Vector2 hitSize = new Vector2(reach, 1.35f);
            GameManager.Instance.Vfx?.SpawnBurst(hitCenter + Vector2.right * (_facingDir * reach * 0.35f), sparkColor, 7, 4.5f, 0.24f);

            int hits = Physics2D.OverlapBox(hitCenter, hitSize, 0f, AllFilter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                Collider2D c = _overlapBuf[i];
                if (c == null) continue;
                EnemyBase e = c.GetComponent<EnemyBase>();
                if (e != null && !e.IsDefeated)
                    e.TakeDamage(damage, _facingDir, power);
                FinalBossController boss = c.GetComponent<FinalBossController>();
                if (boss != null && boss.IsActive)
                    boss.TakeDamage(damage, power);
                MetroidvaniaGate gate = c.GetComponent<MetroidvaniaGate>();
                if (gate != null)
                    gate.TryUnlockWithAction(power);
                InteractiveBlock blk = c.GetComponent<InteractiveBlock>();
                if (blk != null && blk.isBreakable && power != PowerType.Base)
                    blk.BreakBlock();
            }
        }

        private void UpdateAuraVisual()
        {
            if (_auraSr == null) return;
            if (_activePower == PowerType.DewdropAqua && _hasBubbleShield)
            {
                _auraSr.enabled = true;
                _auraSr.color = new Color(0.3f, 0.92f, 1f, 0.28f);
            }
            else if (_activePower == PowerType.ChiliFlame)
            {
                _auraSr.enabled = true;
                _auraSr.color = new Color(1f, 0.65f, 0.15f, 0.24f);
            }
            else
            {
                _auraSr.enabled = false;
            }
        }

        private void UpdateVisualAnimation(float dt)
        {
            if (_anim == null) return;
            HeroAnimState st;
            float speedRatio = Mathf.Abs(_rb.linearVelocity.x) / maxRunSpeed;
            float powerProgress = _powerActionDuration > 0f ? 1f - Mathf.Clamp01(_powerActionTimer / _powerActionDuration) : 0f;

            if (_victoryPoseTimer > 0f) st = HeroAnimState.Victory;
            else if (_hurtStunTimer > 0f) st = HeroAnimState.Hurt;
            else if (_powerActionTimer > 0f || _isGrappling || _isGroundSlamming) st = HeroAnimState.PowerAction;
            else if (_isWallSliding) st = HeroAnimState.WallSlide;
            else if (_isCrouchingShield) st = HeroAnimState.Crouch;
            else if (!_isGrounded && !_isUnderwater) st = HeroAnimState.Jump;
            else if (Mathf.Abs(_rb.linearVelocity.x) > 0.45f || (_isUnderwater && _rb.linearVelocity.sqrMagnitude > 0.4f)) st = HeroAnimState.Run;
            else st = HeroAnimState.Idle;

            _anim.UpdateAnimation(st, speedRatio, _rb.linearVelocity.y, powerProgress, dt, _isCapeGliding, _isCapeDiving);

            if (_shadowTr != null && _shadowSr != null)
            {
                float sScale = _isGrounded ? 1.0f : 0.62f;
                _shadowTr.localScale = new Vector3(0.95f * sScale, 0.25f * sScale, 1f);
                _shadowSr.color = new Color(0.05f, 0.03f, 0.12f, _isGrounded ? 0.42f : 0.18f);
            }
        }
    }
}
