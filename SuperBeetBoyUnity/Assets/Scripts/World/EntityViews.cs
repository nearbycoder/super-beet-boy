using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Pooled SpriteRenderer views for everything that moves in a <see cref="WorldSim"/>:
    /// hero, enemies, boss, pickups and projectiles. Purely presentational — reads sim state, never writes it.
    /// </summary>
    public class EntityViews : MonoBehaviour
    {
        private AssetRegistry _assets;

        // hero
        private Transform _heroRoot, _heroVisual;
        private SpriteRenderer _heroSr, _heroShadow, _whipSr;
        private PlayerAnimator _heroAnim;
        private int _lastInvuln;
        private float _afterimageTimer;

        // enemies
        private readonly List<SpriteRenderer> _enemySr = new List<SpriteRenderer>(64);
        private readonly List<float> _enemyAnimT = new List<float>(64);
        // boss
        private SpriteRenderer _bossSr, _bossGlow;
        // pickups / projectiles
        private readonly List<SpriteRenderer> _pickupSr = new List<SpriteRenderer>(256);
        private readonly List<SpriteRenderer> _projSr = new List<SpriteRenderer>(WorldSim.MaxProjectiles);

        private VfxPool _vfx;

        public Transform Hero => _heroRoot;
        public SpriteRenderer HeroSprite => _heroSr;
        public PlayerAnimator HeroAnimator => _heroAnim;
        public int ActiveSpriteCount { get; private set; }

        public void Initialize(AssetRegistry assets, VfxPool vfx)
        {
            _assets = assets;
            _vfx = vfx;

            _heroRoot = new GameObject("Hero").transform;
            _heroRoot.SetParent(transform, false);
            _heroVisual = new GameObject("Visual").transform;
            _heroVisual.SetParent(_heroRoot, false);
            _heroSr = _heroVisual.gameObject.AddComponent<SpriteRenderer>();
            _heroAnim = _heroVisual.gameObject.AddComponent<PlayerAnimator>();
            _heroAnim.Initialize(assets, _heroSr, _heroVisual);

            _heroShadow = NewSr("HeroShadow", _heroRoot, assets.SoftCircleSprite, 19);
            _heroShadow.color = new Color(0f, 0f, 0f, 0.28f);
            _heroShadow.transform.localScale = new Vector3(0.9f, 0.22f, 1f);

            _whipSr = NewSr("Whip", _heroRoot, assets.WhiteSquareSprite, 29);
            _whipSr.color = new Color(0.35f, 0.85f, 0.3f, 1f);
            _whipSr.gameObject.SetActive(false);

            _bossGlow = NewSr("BossGlow", transform, assets.SoftCircleSprite, 14);
            _bossSr = NewSr("Boss", transform, null, 16);
            _bossSr.gameObject.SetActive(false);
            _bossGlow.gameObject.SetActive(false);
        }

        private SpriteRenderer NewSr(string name, Transform parent, Sprite s, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        public void ResetForWorld()
        {
            foreach (SpriteRenderer sr in _enemySr) sr.gameObject.SetActive(false);
            foreach (SpriteRenderer sr in _pickupSr) sr.gameObject.SetActive(false);
            foreach (SpriteRenderer sr in _projSr) sr.gameObject.SetActive(false);
            _bossSr.gameObject.SetActive(false);
            _bossGlow.gameObject.SetActive(false);
            _lastInvuln = 0;
        }

        public void Sync(WorldSim w, float alpha, float dt, float time)
        {
            int count = 0;
            SyncHero(w, dt, time);
            count++;
            count += SyncEnemies(w, dt, time);
            count += SyncBoss(w, time);
            count += SyncPickups(w, time);
            count += SyncProjectiles(w, time);
            ActiveSpriteCount = count;
        }

        // ------------------------------------------------------------------ hero

        private void SyncHero(WorldSim w, float dt, float time)
        {
            PlayerState p = w.p;
            _heroRoot.localPosition = new Vector3(p.x, p.y, 0f);
            _heroAnim.SetPower(p.equipped);
            _heroAnim.SetFacing(p.facing);

            if (p.invuln > _lastInvuln + 5 && p.hurtStun > 0) _heroAnim.TriggerDamageFlash(p.invuln / 60f);
            _lastInvuln = p.invuln;
            if (p.landTimer == 1) _heroAnim.TriggerSquash(1.22f, 0.8f);

            HeroAnimState st;
            float speed = Mathf.Abs(p.vx);
            float progress = 0f;
            if (w.victory) st = HeroAnimState.Victory;
            else if (p.hurtStun > 0) st = HeroAnimState.Hurt;
            else if (p.actionAnim > 0 || p.whipFrames > 0 || p.spinFrames > 0 || p.drillFrames > 0 || p.dashFrames > 0)
            {
                st = HeroAnimState.PowerAction;
                float total = p.drillFrames > 0 ? Phys.DrillFrames : p.dashFrames > 0 ? Phys.DashFrames : 16f;
                float left = Mathf.Max(p.actionAnim, Mathf.Max(p.whipFrames, Mathf.Max(p.spinFrames, Mathf.Max(p.drillFrames, p.dashFrames))));
                progress = Mathf.Clamp01(1f - left / total);
            }
            else if (!p.grounded) st = HeroAnimState.Jump;
            else if (p.crouch) st = HeroAnimState.Crouch;
            else if (speed > 0.4f) st = HeroAnimState.Run;
            else st = HeroAnimState.Idle;

            _heroAnim.UpdateAnimation(st, speed / Phys.RunMax, p.vy, progress, dt, p.gliding, p.drillFrames > 0 && p.drillDirY < 0);

            // ground shadow
            float gy = p.y;
            int tx = Mathf.FloorToInt(p.x);
            for (int y = Mathf.FloorToInt(p.y); y >= 0 && p.y - y < 10f; y--)
            {
                Tile t = w.Get(tx, y - 1);
                if (TileInfo.IsSolid(t) || TileInfo.IsOneWay(t)) { gy = y; break; }
            }
            float dist = p.y - gy;
            _heroShadow.transform.position = new Vector3(p.x, gy + 0.02f, 0f);
            float s = Mathf.Lerp(0.9f, 0.35f, Mathf.Clamp01(dist / 6f));
            _heroShadow.transform.localScale = new Vector3(s, s * 0.24f, 1f);
            _heroShadow.color = new Color(0f, 0f, 0f, 0.28f * (1f - Mathf.Clamp01(dist / 8f)));

            // whip / hook line
            if (p.hookIndex >= 0 && p.hookIndex < w.hooks.Length)
            {
                V2 h = w.hooks[p.hookIndex];
                DrawLine(_whipSr, new Vector2(p.x, p.y + 0.9f), new Vector2(h.x, h.y));
            }
            else if (p.whipFrames > 0)
            {
                float ext = Mathf.Sin(Mathf.Clamp01(1f - p.whipFrames / 14f) * Mathf.PI) * Phys.WhipReach;
                DrawLine(_whipSr, new Vector2(p.x, p.y + 0.8f), new Vector2(p.x + p.facing * Mathf.Max(0.3f, ext), p.y + 0.85f));
            }
            else _whipSr.gameObject.SetActive(false);

            // dash/drill afterimages
            _afterimageTimer -= dt;
            if ((p.dashFrames > 0 || p.drillFrames > 0 || Mathf.Abs(p.vx) > Phys.RunMax - 0.3f) && _afterimageTimer <= 0f && _vfx != null)
            {
                _afterimageTimer = 0.045f;
                Color tint = p.dashFrames > 0 ? new Color(1f, 0.4f, 0.55f, 0.6f) : p.drillFrames > 0 ? new Color(0.9f, 0.7f, 0.4f, 0.6f) : new Color(1f, 1f, 1f, 0.28f);
                _vfx.SpawnAfterimage(_heroVisual.position, _heroSr.sprite, _heroSr.flipX, tint);
            }
        }

        private void DrawLine(SpriteRenderer sr, Vector2 a, Vector2 b)
        {
            sr.gameObject.SetActive(true);
            Vector2 d = b - a;
            sr.transform.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            Vector2 sz = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(d.magnitude / sz.x, 0.14f / sz.y, 1f);
        }

        // ------------------------------------------------------------------ enemies

        private int SyncEnemies(WorldSim w, float dt, float time)
        {
            int shown = 0;
            while (_enemySr.Count < w.enemyCount)
            {
                _enemySr.Add(NewSr("Enemy", transform, null, 15));
                _enemyAnimT.Add(0f);
            }
            for (int i = 0; i < _enemySr.Count; i++)
            {
                SpriteRenderer sr = _enemySr[i];
                if (i >= w.enemyCount) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); continue; }
                EnemyState e = w.enemies[i];
                bool vis = (e.alive || e.deadTimer > 0) && e.active;
                EnemyDef d = WorldCatalog.Enemies[e.def];
                if (e.hidden && e.deadTimer <= 0 && d.behavior != EnemyBehaviorType.BurrowMole) vis = false;
                if (!vis) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); continue; }
                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                shown++;
                _enemyAnimT[i] += dt;
                Sprite[] sheet = _assets.GetEnemySprites(e.def);
                int frame = EnemyFrame(e, d, _enemyAnimT[i]);
                sr.sprite = sheet[Mathf.Clamp(frame, 0, sheet.Length - 1)];
                sr.flipX = e.dir > 0;
                bool flyPivot = _assets.IsEnemyFlying(e.def);
                float yOff = flyPivot ? d.h * 0.5f : 0f;
                float bob = (d.flying && e.deadTimer <= 0) ? Mathf.Sin(time * 5f + i) * 0.05f : 0f;
                float scaleH = e.scaleH > 0f ? e.scaleH : 1f;
                float baseScale = Mathf.Max(d.w, d.h) / 0.95f;
                Vector3 pos = new Vector3(e.x, e.y + yOff + bob, 0f);
                if (e.deadTimer > 0)
                {
                    float k = e.deadTimer / 30f;
                    sr.transform.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 200f * (e.dir > 0 ? -1 : 1));
                    sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.5f));
                }
                else
                {
                    sr.transform.localRotation = Quaternion.identity;
                    Color c = Color.white;
                    if (e.hurt > 0 && (e.hurt / 3) % 2 == 0) c = new Color(1f, 0.45f, 0.45f, 1f);
                    if (d.behavior == EnemyBehaviorType.ShyGhost) c.a = e.state == 1 ? 0.55f : 0.9f;
                    if (e.intangible && d.behavior == EnemyBehaviorType.Teleporter) c.a = 0.35f;
                    if (d.behavior == EnemyBehaviorType.BurrowMole && e.hidden) { c = new Color(0.6f, 0.5f, 0.4f, 1f); pos.y -= 0.6f; }
                    sr.color = c;
                }
                sr.transform.localPosition = pos;
                sr.transform.localScale = new Vector3(baseScale * (2f - scaleH) * 0.5f + baseScale * 0.5f, baseScale * scaleH, 1f);
                sr.sortingOrder = d.flying ? 17 : 15;
            }
            return shown;
        }

        private static int Loop(float t, float fps, int start) => start + (Mathf.FloorToInt(t * fps) & 3);

        private static int EnemyFrame(EnemyState e, EnemyDef d, float t)
        {
            if (e.deadTimer > 0) return 15;
            bool moving = Mathf.Abs(e.vx) > 0.2f || d.flying;
            switch (d.behavior)
            {
                case EnemyBehaviorType.ShellWalker:
                    if (e.state == WorldSim.StShell) return 12;
                    if (e.state == WorldSim.StShellMoving) return 12 + (Mathf.FloorToInt(t * 16f) & 1);
                    break;
                case EnemyBehaviorType.RebuildSkeleton:
                    if (e.state == WorldSim.StCollapsed) return 13;
                    if (e.state == WorldSim.StRebuilding) return 14;
                    break;
                case EnemyBehaviorType.AmbushPlant:
                    return e.state == 1 ? Loop(t, 10f, 8) : Loop(t, 5f, 0);
                case EnemyBehaviorType.ShyGhost:
                    return e.state == 1 ? 9 : Loop(t, 7f, 4);
                case EnemyBehaviorType.InflateMine:
                    return e.state == 1 ? 10 : Loop(t, 6f, 0);
                case EnemyBehaviorType.Crusher:
                    return e.state == 0 ? Loop(t, 4f, 0) : e.state == 1 ? 8 : e.state == 2 ? 9 : e.state == 3 ? 10 : 5;
                case EnemyBehaviorType.BurrowMole:
                    return e.state == 0 ? 8 : e.state == 1 ? 9 : Loop(t, 10f, 4);
                case EnemyBehaviorType.ArmoredSentinel:
                    if (e.state == 0) return Loop(t, 8f, 4);
                    return e.state == 1 ? 12 : Loop(t, 14f, 8);
                case EnemyBehaviorType.Thrower:
                case EnemyBehaviorType.Swooper:
                case EnemyBehaviorType.Charger:
                case EnemyBehaviorType.Teleporter:
                    if (e.state >= 1) return Loop(t, 12f, 8);
                    break;
                case EnemyBehaviorType.Hopper:
                    if (!e.grounded) return e.vy > 0 ? 9 : 10;
                    if (e.timer2 > 0 && e.def == 26) return 12;
                    break;
            }
            return moving ? Loop(t, 9f, 4) : Loop(t, 5f, 0);
        }

        // ------------------------------------------------------------------ boss

        private int SyncBoss(WorldSim w, float time)
        {
            if (!w.hasBoss || (!w.boss.alive && w.boss.invuln <= 0)) { _bossSr.gameObject.SetActive(false); _bossGlow.gameObject.SetActive(false); return 0; }
            BossState b = w.boss;
            if (b.hidden) { _bossSr.gameObject.SetActive(false); _bossGlow.gameObject.SetActive(false); return 0; }
            _bossSr.gameObject.SetActive(true);
            _bossGlow.gameObject.SetActive(true);
            Sprite[] sheet = _assets.GetEnemySprites(b.sprite);
            int frame;
            if (!b.awake) frame = Loop(time, 4f, 0);
            else if (b.invuln > 30) frame = 14;
            else if (b.state == 0) frame = Loop(time, 8f, 4);
            else frame = Loop(time, 11f, 8);
            _bossSr.sprite = sheet[Mathf.Clamp(frame, 0, sheet.Length - 1)];
            _bossSr.flipX = b.dir > 0;
            bool centered = _assets.IsEnemyFlying(b.sprite);
            float scale = b.scale * Mathf.Max(b.w, b.h) / 2.4f;
            Vector3 pos = new Vector3(b.x, b.y + (centered ? b.h * 0.5f : 0f), 0f);
            _bossSr.transform.localPosition = pos;
            _bossSr.transform.localScale = new Vector3(scale, scale, 1f);
            Color c = Color.white;
            if (b.invuln > 0 && (b.invuln / 3) % 2 == 0) c = new Color(1f, 0.5f, 0.5f, 1f);
            if (b.intangible) c.a = 0.45f;
            if (!b.alive) c.a = b.invuln / 50f;
            _bossSr.color = c;
            _bossGlow.transform.localPosition = pos + new Vector3(0f, centered ? 0f : b.h * 0.5f, 0f);
            float gs = scale * 2.6f + Mathf.Sin(time * 3f) * 0.2f;
            _bossGlow.transform.localScale = new Vector3(gs, gs, 1f);
            _bossGlow.color = b.id == 5 ? new Color(0.75f, 0.3f, 1f, 0.32f) : new Color(1f, 0.5f, 0.3f, b.stompable ? 0.38f : 0.18f);
            return 1;
        }

        // ------------------------------------------------------------------ pickups

        private int SyncPickups(WorldSim w, float time)
        {
            int shown = 0;
            Sprite[] items = _assets.GetItemSprites();
            while (_pickupSr.Count < w.pickupCount) _pickupSr.Add(NewSr("Pickup", transform, null, 12));
            for (int i = 0; i < _pickupSr.Count; i++)
            {
                SpriteRenderer sr = _pickupSr[i];
                if (i >= w.pickupCount || !w.pickups[i].alive) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); continue; }
                PickupState pk = w.pickups[i];
                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                shown++;
                float scale = 0.62f, bob = Mathf.Sin(time * 3.2f + pk.x * 0.7f) * 0.08f;
                ItemIconIndex icon;
                switch (pk.kind)
                {
                    case PickupKind.Coin: icon = ItemIconIndex.BeetCoin; scale = 0.55f; break;
                    case PickupKind.Gem: icon = ItemIconIndex.SeedGem; scale = 0.7f; break;
                    case PickupKind.Heart: icon = ItemIconIndex.HeartBerry; scale = 0.7f; break;
                    case PickupKind.Medallion: icon = ItemIconIndex.StarlightMedallion; scale = 1.05f; bob *= 2f; break;
                    case PickupKind.Relic: icon = WorldCatalog.RelicIcon(w.info.relic); scale = 1.2f; bob *= 2.5f; break;
                    default: icon = ItemIconIndex.RootKey; scale = 1.1f; bob *= 2f; break;
                }
                sr.sprite = items[(int)icon];
                float spin = pk.kind == PickupKind.Coin ? Mathf.Abs(Mathf.Cos(time * 4f + pk.x)) * 0.8f + 0.2f : 1f;
                sr.transform.localPosition = new Vector3(pk.x, pk.y + 0.5f + (pk.popping ? 0f : bob), 0f);
                sr.transform.localScale = new Vector3(scale * spin, scale, 1f);
                sr.sortingOrder = pk.kind >= PickupKind.Medallion ? 18 : 12;
            }
            return shown;
        }

        // ------------------------------------------------------------------ projectiles

        private int SyncProjectiles(WorldSim w, float time)
        {
            int shown = 0;
            while (_projSr.Count < WorldSim.MaxProjectiles) _projSr.Add(NewSr("Proj", transform, _assets.SoftCircleSprite, 25));
            for (int i = 0; i < _projSr.Count; i++)
            {
                SpriteRenderer sr = _projSr[i];
                if (i >= w.projs.Length || !w.projs[i].alive) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); continue; }
                ProjState pr = w.projs[i];
                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                shown++;
                Color c; float sx = pr.radius * 2.6f, sy = sx; float rot = 0f;
                Sprite s = _assets.SoftCircleSprite;
                switch (pr.kind)
                {
                    case ProjKind.Fireball: c = new Color(1f, 0.55f + Mathf.Sin(time * 30f) * 0.15f, 0.15f, 1f); break;
                    case ProjKind.Bubble: c = new Color(0.6f, 0.9f, 1f, 0.85f); break;
                    case ProjKind.Acorn: c = new Color(0.65f, 0.4f, 0.18f, 1f); break;
                    case ProjKind.Snowball: c = new Color(0.92f, 0.97f, 1f, 1f); break;
                    case ProjKind.Spine: c = new Color(0.55f, 0.85f, 0.3f, 1f); sx *= 1.6f; sy *= 0.5f; rot = Mathf.Atan2(pr.vy, pr.vx) * Mathf.Rad2Deg; break;
                    case ProjKind.Coral: c = new Color(1f, 0.5f, 0.6f, 1f); break;
                    case ProjKind.Orb: c = new Color(0.75f, 0.35f, 1f, 1f); break;
                    case ProjKind.Star: c = new Color(1f, 0.92f, 0.35f, 1f); rot = time * 600f; break;
                    case ProjKind.Shockwave: c = new Color(1f, 0.7f, 0.3f, 0.85f); sx *= 1.8f; sy *= 0.9f; break;
                    case ProjKind.Feather: c = new Color(0.95f, 0.95f, 1f, 1f); sx *= 0.6f; sy *= 1.6f; rot = Mathf.Sin(time * 8f + i) * 30f; break;
                    case ProjKind.Shell:
                    {
                        Sprite[] sh = _assets.GetEnemySprites(1);
                        s = sh[12 + (Mathf.FloorToInt(time * 16f) & 1)];
                        c = Color.white; sx = sy = 1f;
                        break;
                    }
                    default: c = Color.white; break;
                }
                if (!pr.fromPlayer && pr.kind != ProjKind.Shell) c = Color.Lerp(c, new Color(1f, 0.25f, 0.4f, c.a), 0.15f);
                sr.sprite = s;
                sr.color = c;
                sr.transform.localPosition = new Vector3(pr.x, pr.y, 0f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                sr.transform.localScale = new Vector3(sx, sy, 1f);
            }
            return shown;
        }
    }
}
