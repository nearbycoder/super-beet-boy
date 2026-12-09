using System;

namespace SuperBeetBoy
{
    public sealed partial class WorldSim
    {
        // Enemy states shared by several behaviours
        public const int StShell = 1, StShellMoving = 2;
        public const int StCollapsed = 1, StRebuilding = 2;

        public static EnemyDef Def(in EnemyState e) => WorldCatalog.Enemies[e.def];

        public Aabb EnemyBox(in EnemyState e)
        {
            EnemyDef d = WorldCatalog.Enemies[e.def];
            float s = e.scaleH <= 0f ? 1f : e.scaleH;
            if (d.behavior == EnemyBehaviorType.InflateMine)
                return Aabb.FromFeet(e.x, e.y - (s - 1f) * d.h * 0.5f, d.w * s, d.h * s);
            if (d.behavior == EnemyBehaviorType.ShellWalker && (e.state == StShell || e.state == StShellMoving))
                return Aabb.FromFeet(e.x, e.y, d.w * 0.85f, d.h * 0.6f);
            return Aabb.FromFeet(e.x, e.y, d.w, d.h * s);
        }

        private void SpawnEnemy(int def, float x, float y, int slot)
        {
            if (enemyCount >= enemies.Length) return;
            EnemyDef d = WorldCatalog.Enemies[def];
            float fy = d.flying ? y + 0.5f - d.h * 0.5f : y;
            if (d.behavior == EnemyBehaviorType.Crusher) fy = y;
            EnemyState e = new EnemyState
            {
                def = def, alive = true, x = x, y = fy, dir = -1, hp = d.hp, homeX = x, homeY = fy,
                scaleH = 1f, spawnSlot = slot, phase = x * 0.37f, timer = 40 + (int)(x * 7) % 50
            };
            if (d.behavior == EnemyBehaviorType.BurrowMole) { e.hidden = true; e.intangible = true; }
            enemies[enemyCount++] = e;
        }

        private void StepEnemies()
        {
            for (int i = 0; i < enemyCount; i++)
            {
                ref EnemyState e = ref enemies[i];
                if (!e.alive)
                {
                    if (e.deadTimer > 0) e.deadTimer--;
                    continue;
                }
                float adx = Math.Abs(e.x - p.x), ady = Math.Abs(e.y - p.y);
                if (!e.active)
                {
                    if (adx < 22f && ady < 15f) e.active = true;
                    else continue;
                }
                else if (adx > 34f || ady > 24f)
                {
                    continue; // frozen while far away
                }
                if (e.hurt > 0) e.hurt--;
                StepEnemyBehavior(i, ref e);
                if (!e.alive) continue;
                if (e.y < -4f) { e.alive = false; e.deadTimer = 0; continue; }
                CheckEnemyContact(i, ref e);
                if (playerDead) return;
            }
        }

        private void EnemyGravityMove(ref EnemyState e, EnemyDef d, out MoveResult r)
        {
            e.vy -= EnemyGravity * Phys.Dt;
            if (e.vy < -EnemyMaxFall) e.vy = -EnemyMaxFall;
            float h = d.h * (e.scaleH <= 0 ? 1f : e.scaleH);
            if (d.behavior == EnemyBehaviorType.ShellWalker && e.state != 0) h = d.h * 0.6f;
            r = MoveBody(ref e.x, ref e.y, ref e.vx, ref e.vy, d.w, h, false, false);
            e.grounded = r.grounded;
        }

        private bool GroundAhead(in EnemyState e, EnemyDef d, int dir, float dist = 0.1f)
        {
            float fx = e.x + dir * (d.w * 0.5f + dist);
            return IsStandable(FloorI(fx), FloorI(e.y - 0.1f));
        }

        private void Walk(ref EnemyState e, EnemyDef d, float speed, bool turnAtLedges)
        {
            e.vx = e.dir * speed;
            EnemyGravityMove(ref e, d, out MoveResult r);
            if (r.hitWall) e.dir = -e.dir;
            else if (turnAtLedges && e.grounded && !GroundAhead(e, d, e.dir)) e.dir = -e.dir;
        }

        private int DirToPlayer(in EnemyState e) => p.x < e.x ? -1 : 1;

        private void StepEnemyBehavior(int i, ref EnemyState e)
        {
            EnemyDef d = WorldCatalog.Enemies[e.def];
            float dt = Phys.Dt;
            float dx = p.x - e.x, dy = p.y - e.y;
            switch (d.behavior)
            {
                case EnemyBehaviorType.Walker:
                case EnemyBehaviorType.SpikyWalker:
                    Walk(ref e, d, d.speed, true);
                    break;

                case EnemyBehaviorType.ShellWalker:
                    if (e.state == 0) Walk(ref e, d, d.speed, true);
                    else if (e.state == StShell)
                    {
                        e.vx = 0f;
                        EnemyGravityMove(ref e, d, out _);
                        if (--e.timer <= 0) { e.state = 0; e.dir = DirToPlayer(e); }
                    }
                    else
                    {
                        if (e.timer2 > 0) e.timer2--;
                        e.vx = e.dir * 10f;
                        EnemyGravityMove(ref e, d, out MoveResult r);
                        if (r.hitWall) { e.dir = -e.dir; Emit(SimEventType.BlockBump, e.x, e.y + 0.3f, -1); }
                        Aabb sb = EnemyBox(e);
                        for (int j = 0; j < enemyCount; j++)
                        {
                            if (j == i || !enemies[j].alive || enemies[j].intangible) continue;
                            if (WorldCatalog.Enemies[enemies[j].def].behavior == EnemyBehaviorType.Crusher) continue;
                            if (EnemyBox(enemies[j]).Overlaps(sb)) DefeatEnemy(j, e.x);
                        }
                    }
                    break;

                case EnemyBehaviorType.Hopper:
                    if (e.grounded)
                    {
                        e.vx = Approach(e.vx, 0f, 30f * dt);
                        if (--e.timer <= 0)
                        {
                            if (Math.Abs(dx) < 10f) e.dir = dx < 0 ? -1 : 1;
                            if (!GroundAhead(e, d, e.dir, 1.2f) && !GroundAhead(e, d, e.dir, 2.2f)) e.dir = -e.dir;
                            e.vy = e.def == 10 || e.def == 26 ? 12.5f : 10.5f;
                            e.vx = e.dir * d.speed * 1.5f;
                            e.timer = 55 + rng.RangeInt(0, 45);
                            e.grounded = false;
                        }
                    }
                    {
                        EnemyGravityMove(ref e, d, out MoveResult r);
                        if (r.hitWall) { e.dir = -e.dir; e.vx = -e.vx; }
                    }
                    break;

                case EnemyBehaviorType.AmbushPlant:
                    if (e.timer > 0) e.timer--;
                    if (e.state == 0)
                    {
                        e.scaleH = Approach(e.scaleH, 1f, 2f * dt);
                        if (e.timer <= 0 && Math.Abs(dx) < 2.8f && dy > -1.5f && dy < 4f) { e.state = 1; e.timer2 = 34; }
                    }
                    else
                    {
                        e.scaleH = Approach(e.scaleH, 1.65f, 6f * dt);
                        if (--e.timer2 <= 0) { e.state = 0; e.timer = 75; }
                    }
                    e.dir = dx < 0 ? -1 : 1;
                    break;

                case EnemyBehaviorType.Thrower:
                    if (e.state == 0)
                    {
                        Walk(ref e, d, d.speed, true);
                        if (--e.timer <= 0 && Math.Abs(dx) < 9.5f && Math.Abs(dy) < 6f) { e.state = 1; e.timer2 = 26; }
                    }
                    else
                    {
                        e.vx = 0f;
                        e.dir = dx < 0 ? -1 : 1;
                        EnemyGravityMove(ref e, d, out _);
                        if (--e.timer2 <= 0)
                        {
                            ProjKind k = e.def == 9 ? ProjKind.Snowball : e.def == 12 ? ProjKind.Spine : e.def == 13 ? ProjKind.Coral : ProjKind.Acorn;
                            if (k == ProjKind.Spine)
                                SpawnProj(k, e.x + e.dir * 0.5f, e.y + 0.7f, e.dir * 7f, 0f, false, 0f, 0.25f, 110);
                            else
                            {
                                float vx = Math.Max(-7f, Math.Min(7f, dx * 1.05f));
                                SpawnProj(k, e.x, e.y + d.h, vx, 9f + Math.Max(0f, dy) * 1.3f, false, 26f, 0.3f, 150);
                            }
                            Emit(SimEventType.EnemyShot, e.x, e.y + d.h, e.def);
                            e.state = 0;
                            e.timer = 120 + rng.RangeInt(0, 40);
                        }
                    }
                    break;

                case EnemyBehaviorType.FloaterSine:
                {
                    float range = e.def == 25 ? 6f : 3.5f;
                    e.phase += dt * 2.4f;
                    float nx = e.x + e.dir * d.speed * dt;
                    if (nx > e.homeX + range || nx < e.homeX - range || IsSolidTile(FloorI(nx + e.dir * d.w * 0.5f), FloorI(e.y + d.h * 0.5f)))
                        e.dir = -e.dir;
                    else e.x = nx;
                    e.y = e.homeY + (float)Math.Sin(e.phase) * 0.7f;
                    break;
                }

                case EnemyBehaviorType.ShyGhost:
                {
                    bool near = Math.Abs(dx) < 13f && Math.Abs(dy) < 9f;
                    bool watched = p.facing == (e.x > p.x ? 1 : -1);
                    e.state = watched ? 1 : 0;
                    e.phase += dt * 3f;
                    if (near && !watched)
                    {
                        float tx = p.x, ty = p.y + 0.3f;
                        V2 v = new V2(tx - e.x, ty - e.y).Normalized;
                        e.x += v.x * d.speed * dt;
                        e.y += v.y * d.speed * dt;
                        e.dir = v.x < 0 ? -1 : 1;
                    }
                    break;
                }

                case EnemyBehaviorType.Swooper:
                    e.phase += dt * 3f;
                    switch (e.state)
                    {
                        case 0:
                            e.y = e.homeY + (float)Math.Sin(e.phase) * 0.35f;
                            e.x = e.homeX + (float)Math.Sin(e.phase * 0.5f) * 0.8f;
                            if (e.timer > 0) e.timer--;
                            if (e.timer <= 0 && Math.Abs(dx) < 6.5f && dy < 0.8f && dy > -8f) { e.state = 1; e.timer2 = 20; }
                            break;
                        case 1:
                            e.dir = dx < 0 ? -1 : 1;
                            if (--e.timer2 <= 0)
                            {
                                V2 v = new V2(p.x - e.x, p.y + 0.4f - e.y).Normalized;
                                e.vx = v.x * d.speed * 1.55f;
                                e.vy = v.y * d.speed * 1.55f;
                                e.state = 2;
                                e.timer2 = 46;
                            }
                            break;
                        case 2:
                            e.x += e.vx * dt;
                            e.y += e.vy * dt;
                            if (--e.timer2 <= 0 || IsSolidTile(FloorI(e.x), FloorI(e.y))) e.state = 3;
                            break;
                        default:
                        {
                            V2 v = new V2(e.homeX - e.x, e.homeY - e.y);
                            float len = v.Length;
                            if (len < 0.15f) { e.state = 0; e.timer = 70; e.x = e.homeX; e.y = e.homeY; }
                            else
                            {
                                float sp = Math.Min(len, d.speed * dt);
                                V2 n = v.Normalized;
                                e.x += n.x * sp;
                                e.y += n.y * sp;
                                e.dir = n.x < 0 ? -1 : 1;
                            }
                            break;
                        }
                    }
                    break;

                case EnemyBehaviorType.InflateMine:
                    e.phase += dt * 2f;
                    e.y = e.homeY + (float)Math.Sin(e.phase) * 0.6f;
                    e.x = e.homeX + (float)Math.Sin(e.phase * 0.45f) * 1.4f;
                    if (e.timer > 0) e.timer--;
                    if (e.state == 0)
                    {
                        e.scaleH = Approach(e.scaleH, 1f, 2f * dt);
                        if (e.timer <= 0 && Math.Abs(dx) < 3f && Math.Abs(dy + 0.3f) < 3f) { e.state = 1; e.timer2 = 85; }
                    }
                    else
                    {
                        e.scaleH = Approach(e.scaleH, 1.55f, 5f * dt);
                        if (--e.timer2 <= 0) { e.state = 0; e.timer = 50; }
                    }
                    break;

                case EnemyBehaviorType.RebuildSkeleton:
                    if (e.state == 0) Walk(ref e, d, d.speed, true);
                    else
                    {
                        e.vx = 0f;
                        EnemyGravityMove(ref e, d, out _);
                        if (--e.timer <= 0)
                        {
                            if (e.state == StCollapsed) { e.state = StRebuilding; e.timer = 40; }
                            else { e.state = 0; e.intangible = false; e.dir = DirToPlayer(e); }
                        }
                    }
                    break;

                case EnemyBehaviorType.Crusher:
                    switch (e.state)
                    {
                        case 0:
                            e.vy = 0f;
                            if (e.timer > 0) e.timer--;
                            if (e.timer <= 0 && Math.Abs(dx) < 1.9f && dy < 0f && dy > -14f) { e.state = 1; e.timer2 = 14; }
                            break;
                        case 1: // shiver telegraph
                            if (--e.timer2 <= 0) { e.state = 2; e.vy = -6f; }
                            break;
                        case 2:
                        {
                            e.vy = Math.Max(e.vy - 70f * dt, -24f);
                            e.vx = 0f;
                            MoveResult r = MoveBody(ref e.x, ref e.y, ref e.vx, ref e.vy, d.w, d.h, false, false);
                            if (r.grounded || e.y < -2f)
                            {
                                e.state = 3;
                                e.timer2 = 55;
                                Emit(SimEventType.BossHit, e.x, e.y, -2); // used by the view for a heavy thud + shake
                            }
                            break;
                        }
                        case 3:
                            if (--e.timer2 <= 0) e.state = 4;
                            break;
                        default:
                            e.y = Math.Min(e.homeY, e.y + 2.6f * dt);
                            if (e.y >= e.homeY - 0.001f) { e.state = 0; e.timer = 30; }
                            break;
                    }
                    break;

                case EnemyBehaviorType.Teleporter:
                    switch (e.state)
                    {
                        case 0:
                            e.dir = dx < 0 ? -1 : 1;
                            if (d.flying) { e.phase += dt * 2f; e.y = e.homeY + (float)Math.Sin(e.phase) * 0.3f; }
                            else { e.vx = 0f; EnemyGravityMove(ref e, d, out _); }
                            if (--e.timer <= 0 && Math.Abs(dx) < 12f && Math.Abs(dy) < 8f) { e.state = 1; e.timer2 = 28; e.intangible = true; e.hidden = true; }
                            break;
                        case 1:
                            if (--e.timer2 <= 0)
                            {
                                int side = rng.Next01() < 0.5f ? -1 : 1;
                                float tx = p.x + side * (3.5f + rng.Range(0f, 1.5f));
                                if (IsSolidTile(FloorI(tx), FloorI(p.y + 0.5f))) tx = p.x - side * 4f;
                                tx = Math.Max(1.5f, Math.Min(width - 1.5f, tx));
                                if (d.flying)
                                {
                                    e.x = tx;
                                    e.homeY = Math.Min(height - 1.5f, p.y + 2.2f);
                                    e.y = e.homeY;
                                }
                                else
                                {
                                    // find ground under tx
                                    int start = Math.Min(height - 1, FloorI(p.y + 3f));
                                    for (int ty = start; ty > 0; ty--)
                                    {
                                        if (IsStandable(FloorI(tx), ty - 1) && !IsSolidTile(FloorI(tx), ty) && !IsSolidTile(FloorI(tx), ty + 1))
                                        { e.x = tx; e.y = ty; e.vy = 0f; break; }
                                    }
                                }
                                e.state = 2;
                                e.timer2 = 22;
                                e.hidden = false;
                            }
                            break;
                        case 2:
                            if (--e.timer2 <= 0) { e.state = 3; e.timer2 = 30; e.intangible = false; }
                            break;
                        default:
                            e.dir = dx < 0 ? -1 : 1;
                            if (!d.flying) { e.vx = 0f; EnemyGravityMove(ref e, d, out _); }
                            if (--e.timer2 == 12)
                            {
                                V2 v = new V2(p.x - e.x, p.y + 0.6f - (e.y + d.h * 0.6f)).Normalized;
                                SpawnProj(ProjKind.Orb, e.x, e.y + d.h * 0.6f, v.x * 5.5f, v.y * 5.5f, false, 0f, 0.3f, 150);
                                Emit(SimEventType.EnemyShot, e.x, e.y + d.h * 0.6f, e.def);
                            }
                            if (e.timer2 <= 0) { e.state = 0; e.timer = 140 + rng.RangeInt(0, 50); }
                            break;
                    }
                    break;

                case EnemyBehaviorType.BurrowMole:
                    switch (e.state)
                    {
                        case 0:
                        {
                            e.hidden = true;
                            e.intangible = true;
                            if (Math.Abs(dx) < 12f && Math.Abs(dy) < 3f)
                            {
                                int dir = dx < 0 ? -1 : 1;
                                if (GroundAhead(e, d, dir) && !IsSolidTile(FloorI(e.x + dir * 0.6f), FloorI(e.y + 0.3f)))
                                    e.x += dir * d.speed * dt;
                                if (Math.Abs(dx) < 1.3f) { e.state = 1; e.timer2 = 32; }
                            }
                            break;
                        }
                        case 1:
                            e.hidden = false;
                            if (--e.timer2 <= 0) { e.state = 2; e.timer2 = 130; e.intangible = false; e.vy = 6f; }
                            break;
                        default:
                            Walk(ref e, d, d.speed * 0.45f, true);
                            if (--e.timer2 <= 0) { e.state = 0; e.intangible = true; }
                            break;
                    }
                    break;

                case EnemyBehaviorType.ArmoredSentinel:
                    if (e.state == 0)
                    {
                        if (Math.Abs(dx) < 9f && Math.Abs(dy) < 3f) e.dir = dx < 0 ? -1 : 1;
                        Walk(ref e, d, d.speed, true);
                        if (--e.timer <= 0 && Math.Abs(dx) < 3.2f && Math.Abs(dy) < 2f) { e.state = 1; e.timer2 = 26; }
                    }
                    else if (e.state == 1)
                    {
                        e.vx = 0f;
                        EnemyGravityMove(ref e, d, out _);
                        if (--e.timer2 <= 0) { e.state = 2; e.timer2 = 18; }
                    }
                    else
                    {
                        e.vx = e.dir * 6.5f;
                        EnemyGravityMove(ref e, d, out MoveResult r);
                        if (--e.timer2 <= 0 || r.hitWall || !GroundAhead(e, d, e.dir)) { e.state = 0; e.timer = 110; }
                    }
                    break;

                case EnemyBehaviorType.Orbiter:
                {
                    e.phase += dt * d.speed / 1.8f;
                    e.x = e.homeX + (float)Math.Cos(e.phase) * 1.8f;
                    e.y = e.homeY + (float)Math.Sin(e.phase) * 1.8f;
                    e.dir = dx < 0 ? -1 : 1;
                    if (e.def == 29)
                    {
                        if (--e.timer <= 0 && Math.Abs(dx) < 9f && Math.Abs(dy) < 7f)
                        {
                            float cy = e.y + d.h * 0.5f;
                            SpawnProj(ProjKind.Star, e.x, cy, 4.2f, 4.2f, false, 0f, 0.25f, 120);
                            SpawnProj(ProjKind.Star, e.x, cy, -4.2f, 4.2f, false, 0f, 0.25f, 120);
                            SpawnProj(ProjKind.Star, e.x, cy, 4.2f, -4.2f, false, 0f, 0.25f, 120);
                            SpawnProj(ProjKind.Star, e.x, cy, -4.2f, -4.2f, false, 0f, 0.25f, 120);
                            Emit(SimEventType.EnemyShot, e.x, cy, e.def);
                            e.timer = 170;
                        }
                    }
                    break;
                }

                case EnemyBehaviorType.Charger:
                    switch (e.state)
                    {
                        case 0:
                            Walk(ref e, d, d.speed, true);
                            if (Math.Abs(dx) < 8f && Math.Abs(dy) < 1.5f && Math.Sign(dx) == e.dir) { e.state = 1; e.timer2 = 22; }
                            break;
                        case 1:
                            e.vx = 0f;
                            EnemyGravityMove(ref e, d, out _);
                            if (--e.timer2 <= 0) { e.state = 2; e.timer2 = 80; }
                            break;
                        case 2:
                        {
                            e.vx = e.dir * d.speed * 3.3f;
                            EnemyGravityMove(ref e, d, out MoveResult r);
                            if (r.hitWall || --e.timer2 <= 0 || (e.grounded && !GroundAhead(e, d, e.dir)))
                            {
                                e.state = 3;
                                e.timer2 = 48;
                                e.vx = 0f;
                            }
                            break;
                        }
                        default:
                            e.vx = 0f;
                            EnemyGravityMove(ref e, d, out _);
                            if (--e.timer2 <= 0) { e.state = 0; e.dir = DirToPlayer(e); }
                            break;
                    }
                    break;
            }
        }

        public bool EnemyStompable(in EnemyState e)
        {
            EnemyDef d = WorldCatalog.Enemies[e.def];
            if (!d.stompable) return false;
            if (d.behavior == EnemyBehaviorType.InflateMine && e.state == 1) return false;
            return true;
        }

        private void CheckEnemyContact(int i, ref EnemyState e)
        {
            if (e.intangible || e.hidden) return;
            Aabb eb = EnemyBox(e);
            Aabb pb = p.Box;
            if (!eb.Overlaps(pb)) return;
            if (p.dashFrames > 0 || p.drillFrames > 0) return; // handled by power hitboxes
            EnemyDef d = WorldCatalog.Enemies[e.def];
            float prevBottom = p.y - p.vy * Phys.Dt;
            bool fromAbove = p.vy <= 2f && (prevBottom >= eb.maxY - 0.38f || p.y >= eb.maxY - 0.3f) && p.hookIndex < 0;

            if (d.behavior == EnemyBehaviorType.Crusher)
            {
                if (fromAbove)
                {
                    p.y = eb.maxY;
                    p.vy = p.prevJump ? Phys.StompBounceHeld : Phys.StompBounce * 0.85f;
                    p.jumping = true;
                    Emit(SimEventType.Stomp, p.x, p.y, 0, -1);
                }
                else if (e.state == 2 || (p.x > eb.minX + 0.1f && p.x < eb.maxX - 0.1f && pb.maxY > eb.minY)) HurtPlayer(e.x);
                else if (pb.maxY > eb.minY + 0.2f) HurtPlayer(e.x);
                return;
            }

            if (d.behavior == EnemyBehaviorType.ShellWalker && e.state == StShell && !fromAbove)
            {
                KickShell(ref e);
                return;
            }

            if (fromAbove && EnemyStompable(e))
            {
                Stomp(i, ref e, eb);
                return;
            }

            if (d.behavior == EnemyBehaviorType.ShellWalker && e.state == StShellMoving && e.timer2 > 0) return;
            if (d.behavior == EnemyBehaviorType.AmbushPlant && e.state == 0 && pb.minY > eb.minY + 0.9f && !fromAbove) return;
            HurtPlayer(e.x);
        }

        private void KickShell(ref EnemyState e)
        {
            e.state = StShellMoving;
            e.dir = p.x < e.x ? 1 : -1;
            e.timer2 = 14;
            Emit(SimEventType.ShellKick, e.x, e.y + 0.3f);
        }

        private void Stomp(int i, ref EnemyState e, Aabb eb)
        {
            EnemyDef d = WorldCatalog.Enemies[e.def];
            p.y = Math.Max(p.y, eb.maxY);
            p.vy = p.prevJump ? Phys.StompBounceHeld : Phys.StompBounce;
            p.jumping = true;
            p.grounded = false;
            p.dashUsed = false;
            p.spinUsedAir = false; p.drillUsedAir = false;
            p.stompCombo++;
            statStomps++;
            Emit(SimEventType.Stomp, e.x, eb.maxY, e.def, p.stompCombo);

            switch (d.behavior)
            {
                case EnemyBehaviorType.ShellWalker:
                    if (e.state == 0) { e.state = StShell; e.timer = 320; e.vx = 0f; }
                    else if (e.state == StShellMoving) { e.state = StShell; e.timer = 320; }
                    else KickShell(ref e);
                    return;
                case EnemyBehaviorType.RebuildSkeleton:
                    e.state = StCollapsed;
                    e.timer = 210;
                    e.intangible = true;
                    statKills++;
                    return;
                case EnemyBehaviorType.Hopper when e.def == 26:
                    // Jellyberry Blob: a living trampoline
                    p.vy = p.prevJump ? 23f : 19f;
                    e.timer2 = 12;
                    return;
                case EnemyBehaviorType.Hopper when e.def == 10:
                    p.vy = p.prevJump ? 21f : 17f;
                    DamageEnemy(i, ref e, 1, p.x);
                    return;
                default:
                    DamageEnemy(i, ref e, 1, p.x);
                    return;
            }
        }

        public bool DamageEnemy(int i, ref EnemyState e, int dmg, float fromX)
        {
            if (e.hurt > 0 || !e.alive) return false;
            e.hp -= dmg;
            e.hurt = 18;
            if (e.hp <= 0) DefeatEnemy(i, fromX);
            else Emit(SimEventType.EnemyHit, e.x, e.y + 0.5f, e.def);
            return true;
        }

        public void DefeatEnemy(int i, float fromX)
        {
            ref EnemyState e = ref enemies[i];
            if (!e.alive) return;
            e.alive = false;
            e.deadTimer = 45;
            e.vx = (e.x < fromX ? -1f : 1f) * 3f;
            statKills++;
            Emit(SimEventType.EnemyDefeated, e.x, e.y + 0.5f, e.def, WorldCatalog.Enemies[e.def].score);
            if (rng.Next01() < 0.3f) AddPickup(PickupKind.Coin, e.x, e.y + 0.8f, -1, true);
        }

        /// <summary>Applies a power hitbox to enemies. Returns true if anything solid absorbed it.</summary>
        private bool HitEnemiesInBox(Aabb box, PowerType src, bool singleTarget = false)
        {
            bool any = false;
            for (int i = 0; i < enemyCount; i++)
            {
                ref EnemyState e = ref enemies[i];
                if (!e.alive || e.intangible || e.hidden) continue;
                if (!EnemyBox(e).Overlaps(box)) continue;
                EnemyDef d = WorldCatalog.Enemies[e.def];
                if (d.behavior == EnemyBehaviorType.Crusher)
                {
                    if (singleTarget) { Emit(SimEventType.EnemyHit, box.CenterX, box.CenterY, -1); return true; }
                    continue;
                }
                if (d.behavior == EnemyBehaviorType.ArmoredSentinel && src != PowerType.AcornDrill)
                {
                    float fromX = singleTarget ? box.CenterX : p.x;
                    bool front = (fromX - e.x) * e.dir > 0f;
                    if (front && e.state != 2)
                    {
                        if (e.hurt <= 0) { Emit(SimEventType.EnemyHit, e.x + e.dir * 0.5f, e.y + 0.8f, -1); e.hurt = 10; }
                        if (singleTarget) return true;
                        continue;
                    }
                }
                if (d.behavior == EnemyBehaviorType.RebuildSkeleton) e.hp = 1;
                if (DamageEnemy(i, ref e, 1, singleTarget ? box.CenterX : p.x)) any = true;
                if (singleTarget) return true;
            }
            return any;
        }
    }
}
