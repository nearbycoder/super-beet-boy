using System;

namespace SuperBeetBoy
{
    public struct BossState
    {
        public int id;
        public int phase;          // final boss: 0 Sentinel, 1 Aubergine, 2 Starfruit
        public int sprite;         // enemy art index for the view
        public float x, y;         // feet center
        public float vx, vy;
        public float w, h;
        public int hp;
        public int maxHp;
        public int state;
        public int timer;
        public int timer2;
        public int dir;
        public int invuln;
        public bool alive;
        public bool awake;
        public bool flying;
        public bool intangible;
        public bool hidden;
        public bool stompable;
        public float groundY;
        public float arenaL, arenaR;
        public float t;
        public int passes;
        public int anchor;
        public int introTimer;
        public float scale;
    }

    public sealed partial class WorldSim
    {
        private void InitBoss(int id, float x, float y)
        {
            BossDef d = WorldCatalog.Bosses[id];
            boss = new BossState
            {
                id = id, sprite = d.spriteEnemy, x = x, y = y, alive = true, dir = -1, groundY = y,
                hp = id == 5 ? 5 : d.hp, maxHp = id == 5 ? 5 : d.hp, scale = d.scale,
                arenaL = level.arenaMinX >= 0 ? level.arenaMinX + 1 : x - 12,
                arenaR = level.arenaMaxX >= 0 ? level.arenaMaxX : x + 6,
                timer = 90
            };
            ConfigureBossBody();
        }

        private void ConfigureBossBody()
        {
            ref BossState b = ref boss;
            b.flying = false;
            b.intangible = false;
            b.hidden = false;
            switch (b.id)
            {
                case 1: b.w = 2.0f; b.h = 2.3f; break;
                case 2: b.w = 2.6f; b.h = 1.7f; break;
                case 3: b.w = 2.0f; b.h = 2.2f; b.flying = true; break;
                case 4: b.w = 2.6f; b.h = 1.4f; b.flying = true; break;
                case 5:
                    if (b.phase == 0) { b.w = 1.9f; b.h = 2.8f; b.sprite = 28; b.scale = 2.3f; }
                    else if (b.phase == 1) { b.w = 1.5f; b.h = 2.2f; b.sprite = 20; b.flying = true; b.scale = 2.2f; }
                    else { b.w = 2.0f; b.h = 2.0f; b.sprite = 29; b.flying = true; b.scale = 2.3f; }
                    break;
            }
        }

        public Aabb BossBox => Aabb.FromFeet(boss.x, boss.y, boss.w, boss.h);

        private void LockArena(bool locked)
        {
            if (level.arenaMinX < 0 || level.arenaMaxX < 0) return;
            for (int ty = 0; ty < height; ty++)
            {
                foreach (int cx in new[] { level.arenaMinX, level.arenaMaxX })
                {
                    Tile t = Get(cx, ty);
                    if (locked && t == Tile.Empty) Set(cx, ty, Tile.GateDoor);
                    else if (!locked && t == Tile.GateDoor) Set(cx, ty, Tile.Empty);
                }
            }
            arenaLocked = locked;
        }

        private void StepBoss()
        {
            ref BossState b = ref boss;
            if (!b.alive) return;
            if (!b.awake)
            {
                if (level.arenaMinX >= 0 && p.x > level.arenaMinX + 1.6f && p.x < level.arenaMaxX - 0.5f && p.grounded)
                {
                    b.awake = true;
                    b.introTimer = 100;
                    LockArena(true);
                    Emit(SimEventType.ArenaLock, b.x, b.y);
                    Emit(SimEventType.BossIntro, b.x, b.y, b.id);
                }
                else return;
            }
            if (b.introTimer > 0) { b.introTimer--; return; }
            if (b.invuln > 0) b.invuln--;
            b.t += Phys.Dt;

            switch (b.id)
            {
                case 1: StepTitan(ref b); break;
                case 2: StepSnapper(ref b); break;
                case 3: StepPhantom(ref b); break;
                case 4: StepAlbatross(ref b); break;
                case 5:
                    if (b.phase == 0) StepSentinelPhase(ref b);
                    else if (b.phase == 1) StepAuberginePhase(ref b);
                    else StepStarfruitPhase(ref b);
                    break;
            }

            // Keep inside the arena
            float minX = b.arenaL + b.w * 0.5f, maxX = b.arenaR - b.w * 0.5f;
            if (b.x < minX) { b.x = minX; if (b.vx < 0) b.vx = 0; }
            if (b.x > maxX) { b.x = maxX; if (b.vx > 0) b.vx = 0; }

            // Contact
            if (!b.intangible && !b.hidden && b.alive)
            {
                Aabb bb = BossBox;
                Aabb pb = p.Box;
                if (bb.Overlaps(pb))
                {
                    float prevBottom = p.y - p.vy * Phys.Dt;
                    bool fromAbove = p.vy <= 2f && prevBottom >= bb.maxY - 0.5f;
                    if (p.dashFrames > 0 || p.drillFrames > 0)
                    {
                        // handled by power hitboxes
                    }
                    else if (fromAbove && b.stompable)
                    {
                        p.y = bb.maxY;
                        p.vy = p.prevJump ? 17f : 14f;
                        p.jumping = true;
                        p.dashUsed = false;
                        p.spinUsedAir = false; p.drillUsedAir = false;
                        Emit(SimEventType.Stomp, p.x, p.y, -1, 1);
                        DamageBoss(1);
                    }
                    else if (fromAbove)
                    {
                        // bounced off an unstompable boss: small hop + hurt
                        HurtPlayer(b.x);
                    }
                    else HurtPlayer(b.x);
                }
            }
        }

        private void BossGroundMove(ref BossState b, out MoveResult r)
        {
            b.vy -= 48f * Phys.Dt;
            if (b.vy < -18f) b.vy = -18f;
            r = MoveBody(ref b.x, ref b.y, ref b.vx, ref b.vy, b.w, b.h, false, false);
        }

        private bool HitBossInBox(Aabb box, PowerType src)
        {
            if (!hasBoss || !boss.alive || !boss.awake || boss.intangible || boss.hidden) return false;
            if (!BossBox.Overlaps(box)) return false;
            // Final phase 1 (Sentinel) shield blocks frontal attacks except the drill and shield-down windows.
            if (boss.id == 5 && boss.phase == 0 && src != PowerType.AcornDrill && boss.state != 3)
            {
                float fromX = box.CenterX;
                if ((fromX - boss.x) * boss.dir > 0f)
                {
                    if (boss.invuln <= 0) { Emit(SimEventType.EnemyHit, boss.x + boss.dir, boss.y + 1.4f, -1); boss.invuln = 8; }
                    return true;
                }
            }
            DamageBoss(1);
            return true;
        }

        private void MeleeHit(Aabb box, PowerType src)
        {
            HitEnemiesInBox(box, src);
            HitBossInBox(box, src);
        }

        private void DamageBoss(int dmg)
        {
            ref BossState b = ref boss;
            if (b.invuln > 0 || !b.alive) return;
            b.hp -= dmg;
            b.invuln = 50;
            statBossHits++;
            Emit(SimEventType.BossHit, b.x, b.y + b.h * 0.6f, b.hp, b.id);
            if (b.hp > 0) return;

            if (b.id == 5 && b.phase < 2)
            {
                b.phase++;
                b.hp = 5;
                b.maxHp = 5;
                b.state = 0;
                b.timer = 90;
                b.invuln = 110;
                b.vx = b.vy = 0f;
                ConfigureBossBody();
                if (b.flying) b.y = b.groundY + 3f;
                Emit(SimEventType.BossPhase, b.x, b.y + 1.5f, b.phase);
                return;
            }

            b.alive = false;
            bossCleared = true;
            LockArena(false);
            p.maxHearts = Math.Min(10, p.maxHearts + 1);
            p.hearts = p.maxHearts;
            for (int i = 0; i < projs.Length; i++) if (!projs[i].fromPlayer) projs[i].alive = false;
            Emit(SimEventType.BossDefeated, b.x, b.y + 1f, b.id);
        }

        // -------------------------------------------------------------- Boss 1: Thicket Titan

        private void StepTitan(ref BossState b)
        {
            bool angry = b.hp <= 2;
            b.stompable = true;
            switch (b.state)
            {
                case 0:
                {
                    b.dir = p.x < b.x ? -1 : 1;
                    b.vx = b.dir * (angry ? 3.4f : 2.4f);
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 1; b.timer = angry ? 24 : 34; }
                    break;
                }
                case 1:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0)
                    {
                        b.state = 2;
                        b.vy = 17f;
                        b.vx = Math.Max(-8f, Math.Min(8f, (p.x - b.x) / 1.1f));
                    }
                    break;
                case 2:
                {
                    BossGroundMove(ref b, out MoveResult r);
                    if (r.grounded && b.vy <= 0f)
                    {
                        b.vx = 0f;
                        SpawnProj(ProjKind.Shockwave, b.x - 1.2f, b.y + 0.35f, -7f, 0f, false, 0f, 0.35f, 95);
                        SpawnProj(ProjKind.Shockwave, b.x + 1.2f, b.y + 0.35f, 7f, 0f, false, 0f, 0.35f, 95);
                        Emit(SimEventType.BossHit, b.x, b.y, -2);
                        b.state = 3;
                        b.timer = angry ? 45 : 65;
                    }
                    break;
                }
                default:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 0; b.timer = 100 + rng.RangeInt(0, 60); }
                    break;
            }
        }

        // -------------------------------------------------------------- Boss 2: Tidecrusher Snapper

        private void StepSnapper(ref BossState b)
        {
            b.stompable = b.state != 2 && b.state != 3;
            switch (b.state)
            {
                case 0:
                    b.dir = p.x < b.x ? -1 : 1;
                    b.vx = b.dir * 2.6f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 1; b.timer = 30; }
                    break;
                case 1:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0)
                    {
                        float dx = p.x - b.x;
                        for (int k = -1; k <= 1; k++)
                            SpawnProj(ProjKind.Coral, b.x, b.y + b.h, Math.Max(-7f, Math.Min(7f, dx * 0.9f)) + k * 2.2f, 10f, false, 24f, 0.3f, 160);
                        Emit(SimEventType.EnemyShot, b.x, b.y + b.h, 13);
                        b.state = 2;
                        b.timer = 42;
                        b.dir = p.x < b.x ? -1 : 1;
                    }
                    break;
                case 2:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 3; b.timer = 120; }
                    break;
                case 3:
                {
                    b.vx = b.dir * 9f;
                    BossGroundMove(ref b, out MoveResult r);
                    bool atEdge = b.x <= b.arenaL + b.w * 0.5f + 0.05f || b.x >= b.arenaR - b.w * 0.5f - 0.05f;
                    if (r.hitWall || atEdge || --b.timer <= 0)
                    {
                        b.state = 4;
                        b.timer = 100;
                        b.vx = 0f;
                        Emit(SimEventType.BossHit, b.x, b.y, -2);
                    }
                    break;
                }
                default:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 0; b.timer = 120; }
                    break;
            }
        }

        // -------------------------------------------------------------- Boss 3: Phantom Shallot

        private void StepPhantom(ref BossState b)
        {
            float cx = (b.arenaL + b.arenaR) * 0.5f;
            float half = (b.arenaR - b.arenaL) * 0.5f - 2.5f;
            b.stompable = true;
            switch (b.state)
            {
                case 0:
                    b.intangible = false;
                    b.hidden = false;
                    b.x = cx + (float)Math.Sin(b.t * 0.9f) * half;
                    b.y = b.groundY + 4.2f + (float)Math.Sin(b.t * 1.8f) * 1.1f;
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer <= 0) { b.state = 1; b.timer = 45; }
                    break;
                case 1:
                    b.intangible = true;
                    if (b.timer < 20) b.hidden = true;
                    if (--b.timer <= 0)
                    {
                        int side = p.x < cx ? 1 : -1;
                        b.x = Math.Max(b.arenaL + 2f, Math.Min(b.arenaR - 2f, p.x + side * 4.2f));
                        b.y = b.groundY + 2.6f;
                        b.state = 2;
                        b.timer = 24;
                        b.hidden = false;
                    }
                    break;
                case 2:
                    b.intangible = true;
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer <= 0) { b.state = 3; b.timer = 26; b.intangible = false; }
                    break;
                case 3:
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer == 10)
                    {
                        float ox = b.x, oy = b.y + b.h * 0.55f;
                        V2 aim = new V2(p.x - ox, p.y + 0.6f - oy).Normalized;
                        int n = b.hp <= 3 ? 5 : 3;
                        for (int k = 0; k < n; k++)
                        {
                            float ang = (k - (n - 1) * 0.5f) * 0.32f;
                            float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                            SpawnProj(ProjKind.Orb, ox, oy, (aim.x * cs - aim.y * sn) * 5f, (aim.x * sn + aim.y * cs) * 5f, false, 0f, 0.3f, 160);
                        }
                        Emit(SimEventType.EnemyShot, ox, oy, 7);
                    }
                    if (b.timer <= 0) { b.state = 4; b.timer = 85; }
                    break;
                default:
                    // linger low and slow: the window to strike
                    b.y = Math.Max(b.groundY + 1.1f, b.y - 1.2f * Phys.Dt);
                    b.x += (p.x < b.x ? -1f : 1f) * 0.6f * Phys.Dt;
                    if (--b.timer <= 0) { b.state = 0; b.timer = 140; b.t = 0f; }
                    break;
            }
        }

        // -------------------------------------------------------------- Boss 4: Stormwing Albatross

        private void StepAlbatross(ref BossState b)
        {
            float cruiseY = b.groundY + 7.5f;
            b.stompable = b.state == 3 || b.state == 4;
            switch (b.state)
            {
                case 0:
                {
                    b.y = cruiseY + (float)Math.Sin(b.t * 3f) * 0.4f;
                    if (b.dir == 0) b.dir = 1;
                    b.x += b.dir * 5f * Phys.Dt;
                    if ((b.x >= b.arenaR - 2f && b.dir > 0) || (b.x <= b.arenaL + 2f && b.dir < 0)) { b.dir = -b.dir; b.passes++; }
                    if (--b.timer2 <= 0)
                    {
                        SpawnProj(ProjKind.Feather, b.x, b.y, b.dir * 1.0f, -5f, false, 12f, 0.28f, 150);
                        b.timer2 = b.hp <= 3 ? 50 : 70;
                    }
                    if (b.passes >= (b.hp <= 3 ? 2 : 1)) { b.passes = 0; b.state = 1; b.timer = 40; }
                    break;
                }
                case 1:
                    b.y = cruiseY + (float)Math.Sin(b.t * 20f) * 0.15f;
                    if (--b.timer <= 0) { b.state = 2; b.timer2 = (int)(p.x * 100); }
                    break;
                case 2:
                {
                    float tx = Math.Max(b.arenaL + 2f, Math.Min(b.arenaR - 2f, b.timer2 / 100f));
                    V2 v = new V2(tx - b.x, b.groundY + 0.25f - b.y);
                    float len = v.Length;
                    if (len < 0.35f) { b.state = 3; b.timer = 75; b.dir = p.x < b.x ? -1 : 1; }
                    else
                    {
                        V2 n = v.Normalized;
                        float step = Math.Min(len, 11f * Phys.Dt);
                        b.x += n.x * step;
                        b.y += n.y * step;
                    }
                    break;
                }
                case 3:
                    b.y = b.groundY + 0.25f;
                    b.x += b.dir * 3.6f * Phys.Dt;
                    if (--b.timer <= 0) { b.state = 4; }
                    break;
                default:
                    b.y += 6f * Phys.Dt;
                    if (b.y >= cruiseY) { b.state = 0; b.timer2 = 20; }
                    break;
            }
        }

        // -------------------------------------------------------------- Boss 5: The Wither Court

        private void StepSentinelPhase(ref BossState b)
        {
            b.stompable = true;
            switch (b.state)
            {
                case 0:
                    b.dir = p.x < b.x ? -1 : 1;
                    b.vx = b.dir * 2.1f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 1; b.timer = 40; }
                    break;
                case 1:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0)
                    {
                        SpawnProj(ProjKind.Shockwave, b.x - 1.2f, b.y + 0.35f, -7.5f, 0f, false, 0f, 0.35f, 95);
                        SpawnProj(ProjKind.Shockwave, b.x + 1.2f, b.y + 0.35f, 7.5f, 0f, false, 0f, 0.35f, 95);
                        Emit(SimEventType.BossHit, b.x, b.y, -2);
                        b.state = 2;
                        b.timer = 18;
                    }
                    break;
                case 2:
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 3; b.timer = 80; b.dir = -b.dir; }
                    break;
                default:
                    // shield lowered & turned: vulnerable from every side
                    b.vx = 0f;
                    BossGroundMove(ref b, out _);
                    if (--b.timer <= 0) { b.state = 0; b.timer = 110; }
                    break;
            }
        }

        private void StepAuberginePhase(ref BossState b)
        {
            b.stompable = true;
            float span = b.arenaR - b.arenaL;
            switch (b.state)
            {
                case 0:
                    b.hidden = false;
                    b.intangible = false;
                    b.y += (float)Math.Sin(b.t * 2.5f) * 0.01f;
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer <= 0) { b.state = 1; b.timer = 30; }
                    break;
                case 1:
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer == 8)
                    {
                        float ox = b.x, oy = b.y + b.h * 0.6f;
                        V2 aim = new V2(p.x - ox, p.y + 0.6f - oy).Normalized;
                        for (int k = -2; k <= 2; k++)
                        {
                            float ang = k * 0.28f;
                            float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                            SpawnProj(ProjKind.Orb, ox, oy, (aim.x * cs - aim.y * sn) * 5.2f, (aim.x * sn + aim.y * cs) * 5.2f, false, 0f, 0.3f, 170);
                        }
                        Emit(SimEventType.EnemyShot, ox, oy, 20);
                    }
                    if (b.timer <= 0) { b.state = 2; b.timer = 70; }
                    break;
                case 2:
                    // descends to taunt: vulnerable window near the ground
                    b.y = Math.Max(b.groundY + 0.6f, b.y - 2.5f * Phys.Dt);
                    if (--b.timer <= 0) { b.state = 3; b.timer = 30; b.intangible = true; }
                    break;
                default:
                    if (b.timer < 18) b.hidden = true;
                    if (--b.timer <= 0)
                    {
                        b.anchor = (b.anchor + 1 + rng.RangeInt(0, 2)) % 4;
                        float fx = 0.2f + 0.2f * b.anchor;
                        b.x = b.arenaL + span * fx;
                        if (Math.Abs(b.x - p.x) < 2.5f) b.x = b.arenaL + span * (1f - fx);
                        b.y = b.groundY + 2.8f + (b.anchor % 2) * 1.2f;
                        b.state = 0;
                        b.timer = 45;
                    }
                    break;
            }
        }

        private void StepStarfruitPhase(ref BossState b)
        {
            float cx = (b.arenaL + b.arenaR) * 0.5f;
            float rx = (b.arenaR - b.arenaL) * 0.5f - 3f;
            b.stompable = b.state == 2 || b.state == 3;
            switch (b.state)
            {
                case 0:
                {
                    b.x = cx + (float)Math.Cos(b.t * 0.9f) * rx;
                    b.y = b.groundY + 5f + (float)Math.Sin(b.t * 1.8f) * 1.5f;
                    b.dir = p.x < b.x ? -1 : 1;
                    if (--b.timer2 <= 0)
                    {
                        float ox = b.x, oy = b.y + b.h * 0.5f;
                        for (int k = 0; k < 8; k++)
                        {
                            float a = k * (float)Math.PI / 4f + b.t;
                            SpawnProj(ProjKind.Star, ox, oy, (float)Math.Cos(a) * 4.4f, (float)Math.Sin(a) * 4.4f, false, 0f, 0.26f, 150);
                        }
                        Emit(SimEventType.EnemyShot, ox, oy, 29);
                        b.timer2 = b.hp <= 2 ? 80 : 115;
                        b.passes++;
                    }
                    if (b.passes >= 3) { b.passes = 0; b.state = 1; b.timer = 30; }
                    break;
                }
                case 1:
                {
                    if (b.timer > 0) { b.timer--; b.anchor = (int)(p.x * 100); break; }
                    float tx = b.anchor / 100f;
                    V2 v = new V2(tx - b.x, b.groundY - b.y);
                    float len = v.Length;
                    if (len < 0.3f) { b.y = b.groundY; b.state = 2; b.timer = 85; Emit(SimEventType.BossHit, b.x, b.y, -2); }
                    else
                    {
                        V2 n = v.Normalized;
                        float step = Math.Min(len, 13f * Phys.Dt);
                        b.x += n.x * step;
                        b.y += n.y * step;
                    }
                    break;
                }
                case 2:
                    // dizzy on the floor
                    if (--b.timer <= 0) { b.state = 3; }
                    break;
                default:
                    b.y += 5f * Phys.Dt;
                    if (b.y >= b.groundY + 5f) { b.state = 0; b.timer2 = 60; b.t = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, (b.x - cx) / Math.Max(0.1f, rx)))) / 0.9f; }
                    break;
            }
        }
    }
}
