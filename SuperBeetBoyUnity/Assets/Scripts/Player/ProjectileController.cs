using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    public enum ProjectileKind
    {
        PlayerFireball,
        EnemyOrb,
        EnemyBomb,
        EnemyBoomerang,
        EnemyStarRing
    }

    /// <summary>
    /// Zero-GC pooled projectile manager handling player bouncing fireballs and all enemy projectiles.
    /// Uses non-alloc circle casts / overlap checks for crisp, zero-tunneling 2D collisions.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        private sealed class ProjSlot
        {
            public GameObject go;
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 pos;
            public Vector2 vel;
            public ProjectileKind kind;
            public bool fromPlayer;
            public int damage;
            public float radius;
            public float gravity;
            public float age;
            public float lifetime;
            public int bouncesLeft;
            public float spinSpeed;
            public Color color;
            public bool active;
            public Vector2 origin;
        }

        private readonly List<ProjSlot> _slots = new List<ProjSlot>(64);
        private readonly Collider2D[] _hitBuf = new Collider2D[8];
        private static readonly ContactFilter2D AllFilter = ContactFilter2D.noFilter;
        private AssetRegistry _assets;
        private VfxPool _vfx;
        private int _cursor;

        public void Initialize(AssetRegistry assets, VfxPool vfx, int prewarm = 48)
        {
            _assets = assets;
            _vfx = vfx;
            for (int i = 0; i < prewarm; i++)
                _slots.Add(CreateSlot(i));
        }

        private ProjSlot CreateSlot(int idx)
        {
            GameObject go = new GameObject($"Proj_{idx}");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 35;
            return new ProjSlot { go = go, tr = go.transform, sr = sr };
        }

        private ProjSlot Acquire()
        {
            int n = _slots.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = (_cursor + i) % n;
                if (!_slots[idx].active)
                {
                    _cursor = (idx + 1) % n;
                    return _slots[idx];
                }
            }
            ProjSlot recycled = _slots[_cursor];
            _cursor = (_cursor + 1) % n;
            return recycled;
        }

        public int CountPlayerActive()
        {
            int c = 0;
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].active && _slots[i].fromPlayer) c++;
            return c;
        }

        public void Spawn(
            Vector2 pos,
            Vector2 vel,
            ProjectileKind kind,
            bool fromPlayer,
            int damage,
            Color color,
            float scale = 0.42f,
            float gravity = 0f,
            int bounces = 0,
            float lifetime = 3.2f,
            Sprite customSprite = null)
        {
            ProjSlot s = Acquire();
            s.active = true;
            s.pos = pos;
            s.origin = pos;
            s.vel = vel;
            s.kind = kind;
            s.fromPlayer = fromPlayer;
            s.damage = damage;
            s.radius = Mathf.Max(0.18f, scale * 0.48f);
            s.gravity = gravity;
            s.age = 0f;
            s.lifetime = lifetime;
            s.bouncesLeft = bounces;
            s.color = color;
            s.spinSpeed = fromPlayer ? -540f : 360f;
            s.tr.position = new Vector3(pos.x, pos.y, 0f);
            s.tr.localScale = new Vector3(scale, scale, 1f);
            s.tr.rotation = Quaternion.identity;
            s.sr.sprite = customSprite != null ? customSprite : _assets.SoftCircleSprite;
            s.sr.color = color;
            s.go.SetActive(true);
        }

        public void DeflectNearbyEnemyProjectiles(Vector2 center, float radius, float dirX)
        {
            float r2 = radius * radius;
            for (int i = 0; i < _slots.Count; i++)
            {
                ProjSlot s = _slots[i];
                if (!s.active || s.fromPlayer) continue;
                if ((s.pos - center).sqrMagnitude <= r2)
                {
                    s.fromPlayer = true;
                    s.vel = new Vector2(dirX * 14f, 2.5f);
                    s.color = new Color(1f, 0.85f, 0.25f, 1f);
                    s.sr.color = s.color;
                    s.damage = 2;
                    s.age = 0f;
                    _vfx?.SpawnBurst(s.pos, s.color, 6, 4f, 0.22f, 0.25f, 2f);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].active = false;
                _slots[i].go.SetActive(false);
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            float dt = Time.fixedDeltaTime;
            int n = _slots.Count;
            for (int i = 0; i < n; i++)
            {
                ProjSlot s = _slots[i];
                if (!s.active) continue;

                s.age += dt;
                if (s.age >= s.lifetime)
                {
                    Deactivate(s, false);
                    continue;
                }

                if (s.kind == ProjectileKind.EnemyBoomerang && s.age > 0.65f)
                {
                    Vector2 toOrig = (s.origin - s.pos);
                    s.vel = Vector2.MoveTowards(s.vel, toOrig.normalized * 10f, dt * 24f);
                }

                s.vel.y -= s.gravity * dt;
                Vector2 nextPos = s.pos + s.vel * dt;

                // Check world & entity hits cleanly with Unity 6 zero-alloc OverlapCircle
                int hits = Physics2D.OverlapCircle(nextPos, s.radius, AllFilter, _hitBuf);
                bool consumed = false;
                for (int h = 0; h < hits; h++)
                {
                    Collider2D col = _hitBuf[h];
                    if (col == null) continue;

                    if (s.fromPlayer)
                    {
                        EnemyBase enemy = col.GetComponent<EnemyBase>();
                        if (enemy != null && !enemy.IsDefeated)
                        {
                            enemy.TakeDamage(s.damage, s.vel.x >= 0f ? 1f : -1f, PowerType.ChiliFlame);
                            consumed = true;
                            break;
                        }
                        FinalBossController boss = col.GetComponent<FinalBossController>();
                        if (boss != null && boss.IsActive)
                        {
                            boss.TakeDamage(s.damage, PowerType.ChiliFlame);
                            consumed = true;
                            break;
                        }
                        MetroidvaniaGate gate = col.GetComponent<MetroidvaniaGate>();
                        if (gate != null && s.kind == ProjectileKind.PlayerFireball)
                        {
                            gate.TryUnlockWithAction(PowerType.ChiliFlame);
                            consumed = true;
                            break;
                        }
                    }
                    else
                    {
                        PlayerController player = col.GetComponent<PlayerController>();
                        if (player != null)
                        {
                            player.TakeDamage(s.damage, s.vel.x >= 0f ? 1f : -1f);
                            consumed = true;
                            break;
                        }
                    }

                    if (!col.isTrigger && col.GetComponent<EnemyBase>() == null && col.GetComponent<PlayerController>() == null && col.GetComponent<FinalBossController>() == null)
                    {
                        // World geometry collision: bounce for SMW fireballs!
                        if (s.bouncesLeft > 0)
                        {
                            bool verticalBounce = s.vel.y < 0f && Mathf.Abs(nextPos.y - col.bounds.max.y) < 0.45f;
                            if (verticalBounce)
                            {
                                s.vel.y = 7.4f;
                                nextPos.y = col.bounds.max.y + s.radius + 0.02f;
                                s.bouncesLeft--;
                                _vfx?.SpawnBurst(nextPos, s.color, 3, 2.5f, 0.16f, 0.18f, 3f);
                            }
                            else
                            {
                                consumed = true;
                                break;
                            }
                        }
                        else
                        {
                            consumed = true;
                            break;
                        }
                    }
                }

                if (consumed)
                {
                    Deactivate(s, true);
                    continue;
                }

                s.pos = nextPos;
                s.tr.position = new Vector3(s.pos.x, s.pos.y, 0f);
                s.tr.Rotate(0f, 0f, s.spinSpeed * dt);
            }
        }

        private void Deactivate(ProjSlot s, bool burst)
        {
            if (burst)
                _vfx?.SpawnBurst(s.pos, s.color, s.kind == ProjectileKind.EnemyBomb ? 12 : 6, 4.5f, 0.24f, 0.28f, 5f);
            s.active = false;
            s.go.SetActive(false);
        }
    }
}
