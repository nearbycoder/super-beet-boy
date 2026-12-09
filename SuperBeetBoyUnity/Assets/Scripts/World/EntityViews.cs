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
        private float _dustTimer;
        private Vector2 _heroDrawPos;

        // render interpolation: positions captured before each sim step, blended toward the current step
        private WorldSim _prevWorld;
        private float _alpha = 1f;
        private Vector2 _prevHero;
        private Vector2[] _prevEnemy = new Vector2[0];
        private int _prevEnemyCount;
        private Vector2 _prevBoss;
        private Vector2[] _prevProj = new Vector2[0];
        private bool[] _prevProjAlive = new bool[0];
        private Vector2[] _prevPickup = new Vector2[0];
        private int _prevPickupCount;

        // enemies
        private readonly List<SpriteRenderer> _enemySr = new List<SpriteRenderer>(64);
        private readonly List<float> _enemyAnimT = new List<float>(64);
        private readonly List<SpriteRenderer> _enemyFlash = new List<SpriteRenderer>(64);
        private readonly List<Vector3> _enemyDeath = new List<Vector3>(64); // x, y, launch dir (0 = not launched yet)
        private readonly List<float> _enemyTrailT = new List<float>(64);
        // boss
        private SpriteRenderer _bossSr, _bossGlow, _bossFlash;
        private int _bossLastInvuln;
        private float _bossFlashT;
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
            _heroAnim.SetFlashRenderer(NewFlash(_heroSr));

            _heroShadow = NewSr("HeroShadow", _heroRoot, assets.SoftCircleSprite, 19);
            _heroShadow.color = new Color(0f, 0f, 0f, 0.28f);
            _heroShadow.transform.localScale = new Vector3(0.9f, 0.22f, 1f);

            _whipSr = NewSr("Whip", _heroRoot, assets.WhiteSquareSprite, 29);
            _whipSr.color = new Color(0.35f, 0.85f, 0.3f, 1f);
            _whipSr.gameObject.SetActive(false);

            _bossGlow = NewSr("BossGlow", transform, assets.SoftCircleSprite, 14);
            _bossSr = NewSr("Boss", transform, null, 16);
            _bossFlash = NewFlash(_bossSr);
            _bossSr.gameObject.SetActive(false);
            _bossGlow.gameObject.SetActive(false);
        }

        /// <summary>Child silhouette renderer that flashes a sprite solid white on impact.</summary>
        private SpriteRenderer NewFlash(SpriteRenderer owner)
        {
            SpriteRenderer f = NewSr("Flash", owner.transform, null, owner.sortingOrder + 1);
            f.sharedMaterial = _assets.FlashMaterial;
            f.gameObject.SetActive(false);
            return f;
        }

        private static void ApplyFlash(SpriteRenderer owner, SpriteRenderer flash, float amount)
        {
            if (amount <= 0.01f) { if (flash.gameObject.activeSelf) flash.gameObject.SetActive(false); return; }
            if (!flash.gameObject.activeSelf) flash.gameObject.SetActive(true);
            flash.sprite = owner.sprite;
            flash.flipX = owner.flipX;
            flash.sortingOrder = owner.sortingOrder + 1;
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(amount));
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
            _prevWorld = null;
            for (int i = 0; i < _enemyDeath.Count; i++) _enemyDeath[i] = Vector3.zero;
        }

        /// <summary>Snapshot positions before a sim step so rendering can blend between steps.</summary>
        public void CapturePrev(WorldSim w)
        {
            _prevWorld = w;
            _prevHero = new Vector2(w.p.x, w.p.y);
            if (_prevEnemy.Length < w.enemyCount) _prevEnemy = new Vector2[Mathf.Max(16, w.enemyCount)];
            for (int i = 0; i < w.enemyCount; i++) _prevEnemy[i] = new Vector2(w.enemies[i].x, w.enemies[i].y);
            _prevEnemyCount = w.enemyCount;
            if (w.hasBoss) _prevBoss = new Vector2(w.boss.x, w.boss.y);
            if (_prevProj.Length < w.projs.Length) { _prevProj = new Vector2[w.projs.Length]; _prevProjAlive = new bool[w.projs.Length]; }
            for (int i = 0; i < w.projs.Length; i++) { _prevProj[i] = new Vector2(w.projs[i].x, w.projs[i].y); _prevProjAlive[i] = w.projs[i].alive; }
            if (_prevPickup.Length < w.pickupCount) _prevPickup = new Vector2[Mathf.Max(64, w.pickupCount)];
            for (int i = 0; i < w.pickupCount; i++) _prevPickup[i] = new Vector2(w.pickups[i].x, w.pickups[i].y);
            _prevPickupCount = w.pickupCount;
        }

        private Vector2 Blend(Vector2 prev, float cx, float cy)
        {
            if (_alpha >= 1f) return new Vector2(cx, cy);
            float dx = cx - prev.x, dy = cy - prev.y;
            if (dx * dx + dy * dy > 4f) return new Vector2(cx, cy); // teleports/respawns snap
            return new Vector2(prev.x + dx * _alpha, prev.y + dy * _alpha);
        }

        /// <param name="alpha">Blend from the previous sim step (0) to the current one (1).</param>
        public void Sync(WorldSim w, float alpha, float dt, float time)
        {
            _alpha = _prevWorld == w ? Mathf.Clamp01(alpha) : 1f;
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
            Vector2 hp = Blend(_prevHero, p.x, p.y);
            _heroDrawPos = hp;
            _heroRoot.localPosition = new Vector3(hp.x, hp.y, 0f);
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

            _heroAnim.UpdateAnimation(st, speed / Phys.RunMax, p.vy, progress, dt, p.gliding, p.drillFrames > 0 && p.drillDirY < 0, p.vx);

            // footstep dust while sprinting, heavier puffs when skidding into a turn
            _dustTimer -= dt;
            if (p.grounded && !p.inWater && _vfx != null && _dustTimer <= 0f)
            {
                bool skid = speed > 2.5f && Mathf.Sign(p.vx) != Mathf.Sign(p.facing);
                if (skid) { _vfx.SpawnSmoke(new Vector2(hp.x + Mathf.Sign(p.vx) * 0.3f, hp.y + 0.15f), 0.32f, 0.3f, new Vector2(-p.vx * 0.15f, 0.3f)); _dustTimer = 0.05f; }
                else if (speed > Phys.RunMax * 0.72f) { _vfx.SpawnSmoke(new Vector2(hp.x - Mathf.Sign(p.vx) * 0.35f, hp.y + 0.1f), 0.24f, 0.3f, new Vector2(-p.vx * 0.08f, 0.2f)); _dustTimer = 0.11f; }
            }

            // ground shadow
            float gy = hp.y;
            int tx = Mathf.FloorToInt(hp.x);
            for (int y = Mathf.FloorToInt(hp.y); y >= 0 && hp.y - y < 10f; y--)
            {
                Tile t = w.Get(tx, y - 1);
                if (TileInfo.IsSolid(t) || TileInfo.IsOneWay(t)) { gy = y; break; }
            }
            float dist = hp.y - gy;
            _heroShadow.transform.position = new Vector3(hp.x, gy + 0.02f, 0f);
            float s = Mathf.Lerp(0.9f, 0.35f, Mathf.Clamp01(dist / 6f));
            _heroShadow.transform.localScale = new Vector3(s, s * 0.24f, 1f);
            _heroShadow.color = new Color(0f, 0f, 0f, 0.28f * (1f - Mathf.Clamp01(dist / 8f)));

            // whip / hook line
            if (p.hookIndex >= 0 && p.hookIndex < w.hooks.Length)
            {
                V2 h = w.hooks[p.hookIndex];
                DrawLine(_whipSr, new Vector2(hp.x, hp.y + 0.9f), new Vector2(h.x, h.y));
            }
            else if (p.whipFrames > 0)
            {
                float ext = Mathf.Sin(Mathf.Clamp01(1f - p.whipFrames / 14f) * Mathf.PI) * Phys.WhipReach;
                DrawLine(_whipSr, new Vector2(hp.x, hp.y + 0.8f), new Vector2(hp.x + p.facing * Mathf.Max(0.3f, ext), hp.y + 0.85f));
            }
            else _whipSr.gameObject.SetActive(false);

            // dash/drill only: a short, faint streak so the power reads; normal running leaves no trail
            _afterimageTimer -= dt;
            if ((p.dashFrames > 0 || p.drillFrames > 0) && _afterimageTimer <= 0f && _vfx != null)
            {
                _afterimageTimer = 0.07f;
                Color tint = p.dashFrames > 0 ? new Color(1f, 0.55f, 0.65f, 1f) : new Color(0.95f, 0.8f, 0.55f, 1f);
                _vfx.SpawnAfterimage(_heroVisual.position, _heroSr.sprite, _heroSr.flipX, tint, 0.12f);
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
                SpriteRenderer esr = NewSr("Enemy", transform, null, 15);
                _enemySr.Add(esr);
                _enemyAnimT.Add(0f);
                _enemyFlash.Add(NewFlash(esr));
                _enemyDeath.Add(Vector3.zero);
                _enemyTrailT.Add(0f);
            }
            for (int i = 0; i < _enemySr.Count; i++)
            {
                SpriteRenderer sr = _enemySr[i];
                if (i >= w.enemyCount) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); continue; }
                EnemyState e = w.enemies[i];
                if (e.alive && _enemyDeath[i].z != 0f) _enemyDeath[i] = Vector3.zero;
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
                Vector2 ep = i < _prevEnemyCount ? Blend(_prevEnemy[i], e.x, e.y) : new Vector2(e.x, e.y);
                Vector3 pos = new Vector3(ep.x, ep.y + yOff + bob, 0f);
                float flash = 0f;
                if (e.deadTimer > 0)
                {
                    // defeated: launched away from the hit in a spinning arc, trailing smoke
                    Vector3 death = _enemyDeath[i];
                    if (death.z == 0f)
                    {
                        float dir = e.vx != 0f ? Mathf.Sign(e.vx) : (e.x >= _heroDrawPos.x ? 1f : -1f);
                        death = new Vector3(pos.x, pos.y, dir);
                        _enemyDeath[i] = death;
                        _enemyTrailT[i] = 0f;
                    }
                    float el = Mathf.Max(0f, (45 - e.deadTimer + _alpha) / 60f);
                    pos = new Vector3(death.x + death.z * 10f * el, death.y + 13f * el - 24f * el * el, 0f);
                    sr.transform.localRotation = Quaternion.Euler(0f, 0f, -death.z * 760f * el);
                    sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((0.75f - el) / 0.25f));
                    flash = 1f - el / 0.1f;
                    _enemyTrailT[i] -= dt;
                    if (_enemyTrailT[i] <= 0f && _vfx != null && el < 0.62f)
                    {
                        _enemyTrailT[i] = 0.02f;
                        _vfx.SpawnSmoke(new Vector2(pos.x, pos.y + d.h * 0.4f), 0.5f + 0.3f * Mathf.Max(d.w, d.h), 0.55f);
                    }
                }
                else
                {
                    sr.transform.localRotation = Quaternion.identity;
                    Color c = Color.white;
                    if (e.hurt > 0)
                    {
                        // brief white flash + recoil away from the hero, then a soft red tint while invulnerable
                        flash = (e.hurt - 12) / 6f;
                        if (flash > 0f) pos.x += (e.x >= _heroDrawPos.x ? 1f : -1f) * 0.14f * flash;
                        else if ((e.hurt / 3) % 2 == 0) c = new Color(1f, 0.6f, 0.6f, 1f);
                    }
                    if (d.behavior == EnemyBehaviorType.ShyGhost) c.a = e.state == 1 ? 0.55f : 0.9f;
                    if (e.intangible && d.behavior == EnemyBehaviorType.Teleporter) c.a = 0.35f;
                    if (d.behavior == EnemyBehaviorType.BurrowMole && e.hidden) { c = new Color(0.6f, 0.5f, 0.4f, 1f); pos.y -= 0.6f; }
                    sr.color = c;
                }
                sr.transform.localPosition = pos;
                sr.transform.localScale = new Vector3(baseScale * (2f - scaleH) * 0.5f + baseScale * 0.5f, baseScale * scaleH, 1f);
                sr.sortingOrder = d.flying ? 17 : 15;
                ApplyFlash(sr, _enemyFlash[i], flash);
            }
            for (int i = 0; i < _enemyFlash.Count; i++)
                if (!_enemySr[i].gameObject.activeSelf && _enemyFlash[i].gameObject.activeSelf) _enemyFlash[i].gameObject.SetActive(false);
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
            Vector2 bp = Blend(_prevBoss, b.x, b.y);
            Vector3 pos = new Vector3(bp.x, bp.y + (centered ? b.h * 0.5f : 0f), 0f);
            if (b.invuln > _bossLastInvuln + 4) _bossFlashT = 0.12f;
            _bossLastInvuln = b.invuln;
            _bossFlashT = Mathf.Max(0f, _bossFlashT - Time.deltaTime);
            if (_bossFlashT > 0f) pos.x += (b.x >= _heroDrawPos.x ? 1f : -1f) * 0.25f * (_bossFlashT / 0.12f);
            _bossSr.transform.localPosition = pos;
            _bossSr.transform.localScale = new Vector3(scale, scale, 1f);
            Color c = Color.white;
            if (b.invuln > 0 && _bossFlashT <= 0f && (b.invuln / 3) % 2 == 0) c = new Color(1f, 0.6f, 0.6f, 1f);
            if (b.intangible) c.a = 0.45f;
            if (!b.alive) c.a = b.invuln / 50f;
            _bossSr.color = c;
            ApplyFlash(_bossSr, _bossFlash, b.alive ? _bossFlashT / 0.12f : 0f);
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
                Vector2 kp = i < _prevPickupCount ? Blend(_prevPickup[i], pk.x, pk.y) : new Vector2(pk.x, pk.y);
                sr.transform.localPosition = new Vector3(kp.x, kp.y + 0.5f + (pk.popping ? 0f : bob), 0f);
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
                Vector2 rp = i < _prevProjAlive.Length && _prevProjAlive[i] ? Blend(_prevProj[i], pr.x, pr.y) : new Vector2(pr.x, pr.y);
                sr.transform.localPosition = new Vector3(rp.x, rp.y, 0f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                sr.transform.localScale = new Vector3(sx, sy, 1f);
            }
            return shown;
        }
    }
}
