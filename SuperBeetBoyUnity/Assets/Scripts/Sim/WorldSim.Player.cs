using System;

namespace SuperBeetBoy
{
    public sealed partial class WorldSim
    {
        private static float Approach(float v, float target, float delta)
        {
            if (v < target) return Math.Min(v + delta, target);
            if (v > target) return Math.Max(v - delta, target);
            return target;
        }

        public void EquipPower(PowerType pw)
        {
            if (!p.HasPower(pw) || p.equipped == pw) return;
            p.equipped = pw;
            Emit(SimEventType.PowerSwitch, p.x, p.y + 1f, (int)pw);
        }

        private void CycleEquip(int dir)
        {
            for (int i = 1; i <= 7; i++)
            {
                int idx = (((int)p.equipped + dir * i) % 7 + 7) % 7;
                if (p.HasPower((PowerType)idx)) { EquipPower((PowerType)idx); return; }
            }
        }

        private void StepPlayer(SimInput inp)
        {
            float dt = Phys.Dt;
            bool jumpPressed = inp.jump && !p.prevJump;
            bool actionPressed = inp.action && !p.prevAction;
            p.prevJump = inp.jump;
            p.prevAction = inp.action;

            if (inp.powerSlot >= 0) EquipPower((PowerType)inp.powerSlot);
            else if (inp.powerCycle != 0) CycleEquip(inp.powerCycle);

            if (p.invuln > 0) p.invuln--;
            if (p.hurtStun > 0) p.hurtStun--;
            if (p.actionCooldown > 0) p.actionCooldown--;
            if (p.dashCooldown > 0) p.dashCooldown--;
            if (p.whipFrames > 0) p.whipFrames--;
            if (p.spinFrames > 0) p.spinFrames--;
            if (p.dropThrough > 0) p.dropThrough--;
            if (p.actionAnim > 0) p.actionAnim--;
            p.landTimer++;
            if (jumpPressed) p.jumpBuffer = Phys.JumpBufferFrames;
            else if (p.jumpBuffer > 0) p.jumpBuffer--;

            // Ride moving platforms
            if (p.moverIndex >= 0 && p.moverIndex < moverCount)
            {
                MoverState m = movers[p.moverIndex];
                float nx = p.x + m.dx;
                // don't get pushed into walls
                if (!SolidForBody(FloorI(nx + (m.dx > 0 ? Phys.PlayerW * 0.5f : -Phys.PlayerW * 0.5f)), FloorI(p.y + 0.1f), true))
                    p.x = nx;
                p.y += m.dy;
            }

            // Environment sensing
            Tile body = Get(FloorI(p.x), FloorI(p.y + 0.65f));
            p.inWater = TileInfo.IsWater(body);
            p.inDeep = body == Tile.DeepWater;
            p.inUpdraft = Get(FloorI(p.x), FloorI(p.y + 0.2f)) == Tile.Updraft || Get(FloorI(p.x), FloorI(p.y + 1.1f)) == Tile.Updraft;
            bool hasAqua = p.HasPower(PowerType.DewdropAqua);
            bool hasCape = p.HasPower(PowerType.MapleCape);
            p.crouch = p.grounded && inp.moveY < 0 && inp.moveX == 0;

            if (p.hookIndex >= 0)
            {
                StepHookZip(inp, jumpPressed);
            }
            else if (p.dashFrames > 0)
            {
                p.dashFrames--;
                p.vx = p.facing * Phys.DashSpeed;
                p.vy = 0f;
                Aabb b = p.Box;
                Aabb ahead = p.facing > 0 ? new Aabb(b.maxX - 0.1f, b.minY + 0.05f, b.maxX + 0.45f, b.maxY - 0.05f)
                                          : new Aabb(b.minX - 0.45f, b.minY + 0.05f, b.minX + 0.1f, b.maxY - 0.05f);
                ApplyPowerToWorld(ahead, PowerType.CometDash);
                MeleeHit(new Aabb(b.minX - 0.2f, b.minY, b.maxX + 0.2f, b.maxY), PowerType.CometDash);
                if (p.dashFrames == 0) p.vx = p.facing * Phys.RunMax * 0.85f;
            }
            else if (p.drillFrames > 0)
            {
                p.drillFrames--;
                Aabb b = p.Box;
                if (p.drillDirY < 0)
                {
                    p.vx = 0f;
                    p.vy = -Phys.DrillSpeed * 1.3f;
                    ApplyPowerToWorld(new Aabb(b.minX + 0.05f, b.minY - 0.45f, b.maxX - 0.05f, b.minY + 0.1f), PowerType.AcornDrill);
                }
                else
                {
                    p.vx = p.drillDirX * Phys.DrillSpeed;
                    p.vy = p.grounded ? -1f : -2.5f; // airborne drills sink slowly instead of hovering
                    Aabb ahead = p.drillDirX > 0 ? new Aabb(b.maxX - 0.1f, b.minY + 0.05f, b.maxX + 0.45f, b.maxY - 0.05f)
                                                 : new Aabb(b.minX - 0.45f, b.minY + 0.05f, b.minX + 0.1f, b.maxY - 0.05f);
                    ApplyPowerToWorld(ahead, PowerType.AcornDrill);
                }
                MeleeHit(new Aabb(b.minX - 0.25f, b.minY - 0.2f, b.maxX + 0.25f, b.maxY), PowerType.AcornDrill);
                if (p.drillFrames == 0 && p.drillDirY < 0) p.vy = -4f;
            }
            else
            {
                // ---- Horizontal control
                bool control = p.hurtStun <= 0;
                if (control && inp.moveX != 0) p.facing = inp.moveX;
                float maxX = p.inWater ? (hasAqua ? Phys.AquaSwimMaxX : Phys.SwimMaxX) : (inp.run ? Phys.RunMax : Phys.WalkMax);
                float target = control ? inp.moveX * maxX : p.vx;
                if (p.crouch) target = 0f;
                float accel;
                if (p.grounded && !p.inWater)
                {
                    bool reversing = inp.moveX != 0 && Math.Sign(p.vx) != 0 && Math.Sign(p.vx) != inp.moveX;
                    if (inp.moveX == 0 || p.crouch) accel = Phys.GroundDecel;
                    else if (reversing) accel = Phys.SkidDecel;
                    else accel = Math.Abs(p.vx) > maxX ? Phys.GroundDecel * 0.5f : Phys.GroundAccel;
                    if (p.onIce) accel *= (inp.moveX == 0 ? Phys.IceDecelMul : Phys.IceAccelMul);
                }
                else
                {
                    accel = inp.moveX != 0 ? Phys.AirAccel : Phys.AirDecel;
                    if (p.inWater) accel *= 0.7f;
                }
                if (control) p.vx = Approach(p.vx, target, accel * dt);

                // ---- Vertical
                if (p.inWater)
                {
                    p.jumping = false;
                    p.gliding = false;
                    bool headOut = !TileInfo.IsWater(Get(FloorI(p.x), FloorI(p.y + Phys.PlayerH + 0.15f)));
                    if (jumpPressed)
                    {
                        if (headOut && (!p.inDeep || hasAqua || p.vy >= -0.5f))
                        {
                            p.vy = 12.5f;
                            p.jumping = true;
                            Emit(SimEventType.Splash, p.x, p.y + 1f);
                        }
                        else
                        {
                            p.vy = hasAqua ? Phys.AquaStroke : Phys.SwimStroke;
                            Emit(SimEventType.Jump, p.x, p.y, 1);
                        }
                        statJumps++;
                    }
                    p.vy -= Phys.SwimGravity * dt;
                    if (hasAqua && inp.moveY != 0) p.vy += inp.moveY * 16f * dt;
                    if (p.inDeep && !hasAqua)
                    {
                        // Without Dewdrop Aqua the abyssal current shoves you back to the surface.
                        if (p.vy < 3f) p.vy = Math.Min(3f, p.vy + 42f * dt);
                    }
                    if (p.vy < -Phys.SwimMaxFall) p.vy = Approach(p.vy, -Phys.SwimMaxFall, 30f * dt);
                    if (p.vy > 9f) p.vy = 9f;
                }
                else
                {
                    if (p.grounded) p.coyote = Phys.CoyoteFrames;
                    else if (p.coyote > 0) p.coyote--;

                    bool dropped = false;
                    if (jumpPressed && inp.moveY < 0 && p.grounded && p.onOneWay)
                    {
                        p.dropThrough = 12;
                        p.jumpBuffer = 0;
                        p.grounded = false;
                        p.moverIndex = -1;
                        dropped = true;
                    }
                    if (!dropped && p.jumpBuffer > 0 && (p.grounded || p.coyote > 0) && p.hurtStun <= 0)
                    {
                        p.vy = Phys.JumpVel + Math.Abs(p.vx) * Phys.JumpRunBonus;
                        p.jumpBuffer = 0;
                        p.coyote = 0;
                        p.grounded = false;
                        p.jumping = true;
                        p.moverIndex = -1;
                        statJumps++;
                        Emit(SimEventType.Jump, p.x, p.y);
                    }

                    float g;
                    if (p.vy > 0f) g = (inp.jump && p.jumping) ? Phys.GravUpHeld : Phys.GravUpReleased;
                    else g = Phys.GravDown;
                    p.vy -= g * dt;
                    if (p.vy <= 0f) p.jumping = false;

                    p.gliding = false;
                    if (hasCape && inp.jump && !p.grounded && p.vy < 0.5f)
                    {
                        p.gliding = true;
                        if (p.vy < -Phys.GlideFall) p.vy = Approach(p.vy, -Phys.GlideFall, 90f * dt);
                    }
                    if (p.inUpdraft && hasCape && inp.jump && !p.grounded)
                    {
                        p.gliding = true;
                        p.vy = Math.Min(Phys.UpdraftMaxRise, p.vy + Phys.UpdraftAccel * dt);
                    }
                    if (p.vy < -Phys.MaxFall) p.vy = -Phys.MaxFall;
                }

                if (actionPressed && p.actionCooldown <= 0 && p.hurtStun <= 0) DoPowerAction(inp);
            }

            // Whip & spin active frames
            if (p.whipFrames >= 5 && p.whipFrames <= 13)
            {
                Aabb b = p.Box;
                Aabb lash = p.facing > 0 ? new Aabb(p.x, b.minY + 0.3f, p.x + Phys.WhipReach, b.minY + 1.2f)
                                         : new Aabb(p.x - Phys.WhipReach, b.minY + 0.3f, p.x, b.minY + 1.2f);
                ApplyPowerToWorld(lash, PowerType.BriarWhip);
                MeleeHit(lash, PowerType.BriarWhip);
            }
            if (p.spinFrames >= 4 && p.spinFrames <= 18)
            {
                Aabb spin = Aabb.FromCenter(p.x, p.y + 0.65f, 3.0f, 2.4f);
                MeleeHit(spin, PowerType.MapleCape);
                for (int i = 0; i < projs.Length; i++)
                {
                    ref ProjState pr = ref projs[i];
                    if (pr.alive && !pr.fromPlayer && Aabb.FromCenter(pr.x, pr.y, pr.radius * 2, pr.radius * 2).Overlaps(spin))
                    {
                        pr.alive = false;
                        Emit(SimEventType.EnemyHit, pr.x, pr.y, -1);
                    }
                }
            }

            // ---- Integrate with collision
            float prevBottom = p.y;
            bool wasGrounded = p.grounded;
            MoveResult r = MoveBody(ref p.x, ref p.y, ref p.vx, ref p.vy, Phys.PlayerW, Phys.PlayerH, p.dropThrough > 0, true);
            p.grounded = r.grounded;
            p.onOneWay = r.onOneWay;
            p.moverIndex = -1;

            // Moving platforms (one-way tops)
            if (!p.grounded && p.vy <= 0f && p.dropThrough <= 0)
            {
                for (int i = 0; i < moverCount; i++)
                {
                    MoverState m = movers[i];
                    if (Math.Abs(p.x - m.x) > m.w * 0.5f + Phys.PlayerW * 0.5f - 0.05f) continue;
                    if (prevBottom >= m.y - 0.06f - Math.Max(0f, -m.dy) && p.y <= m.y + 0.001f)
                    {
                        p.y = m.y;
                        p.vy = 0f;
                        p.grounded = true;
                        p.onOneWay = true;
                        p.moverIndex = i;
                        break;
                    }
                }
            }

            if (r.hitCeiling) BumpTile(r.ceilX, r.ceilY);
            if (r.hitWall && p.dashFrames > 0) { /* dash ends on walls it cannot break */ p.dashFrames = 0; }

            if (p.grounded)
            {
                p.airFrames = 0;
                if (!wasGrounded)
                {
                    p.landTimer = 0;
                    p.dashUsed = false;
                    p.spinUsedAir = false; p.drillUsedAir = false;
                    p.stompCombo = 0;
                    Emit(SimEventType.Land, p.x, p.y);
                }
                if (r.groundY >= 0 && Get(r.groundX, r.groundY) == Tile.Crumble) TouchCrumble(r.groundX, r.groundY);
                p.onIce = info.slippery || Get(r.groundX, r.groundY) == Tile.IceBlock;
                if (p.drillFrames > 0 && p.drillDirY < 0)
                {
                    // Drill dive hit solid unbreakable ground: stop.
                    p.drillFrames = 0;
                }
            }
            else
            {
                p.airFrames++;
            }
            p.wasGrounded = p.grounded;

            // ---- Hazards
            Aabb pb = p.Box;
            int hx0 = FloorI(pb.minX - 0.04f), hx1 = FloorI(pb.maxX + 0.04f);
            int hy0 = FloorI(pb.minY - 0.04f), hy1 = FloorI(pb.maxY - 0.01f);
            bool lava = false;
            float hurtX = float.NaN;
            for (int ty = hy0; ty <= hy1; ty++)
            {
                for (int tx = hx0; tx <= hx1; tx++)
                {
                    Tile t = Get(tx, ty);
                    if (TileInfo.Hurts(t))
                    {
                        // ignore pure-corner diagonal contacts
                        bool overlapX = pb.maxX > tx - 0.03f && pb.minX < tx + 1.03f;
                        bool overlapY = pb.maxY > ty && pb.minY < ty + 1.04f;
                        bool cornerOnly = (pb.maxX <= tx + 0.001f || pb.minX >= tx + 0.999f) && (pb.minY >= ty + 0.999f);
                        if (overlapX && overlapY && !cornerOnly) hurtX = tx + 0.5f;
                    }
                    else if (t == Tile.Lava && ty <= FloorI(pb.minY + 0.4f) && tx >= FloorI(pb.minX + 0.1f) && tx <= FloorI(pb.maxX - 0.1f))
                    {
                        lava = true;
                    }
                }
            }
            if (lava) { HazardRespawn(); return; }
            if (!float.IsNaN(hurtX))
            {
                if (p.drillFrames > 0 && p.drillDirY < 0) { /* drill tip shrugs off spikes below */ }
                else HurtPlayer(hurtX);
                if (playerDead) return;
            }
            if (p.y < -3f) { HazardRespawn(); return; }
            if (p.y > height + 8f) { p.y = height + 8f; if (p.vy > 0f) p.vy = 0f; }

            // ---- Safe ground memory (for hazard respawns)
            if (p.grounded && p.moverIndex < 0 && !p.onOneWay && p.invuln <= 0)
            {
                int lx = FloorI(pb.minX + 0.02f), rx = FloorI(pb.maxX - 0.02f), gy = FloorI(p.y - 0.05f);
                Tile gl = Get(lx, gy), gr = Get(rx, gy);
                bool firm = TileInfo.IsSolid(gl) && TileInfo.IsSolid(gr) && gl != Tile.Crumble && gr != Tile.Crumble
                            && !TileInfo.Hurts(gl) && !TileInfo.Hurts(gr);
                if (firm && !TileInfo.Hurts(Get(lx - 1, gy + 1)) && !TileInfo.Hurts(Get(rx + 1, gy + 1))
                    && Get(lx - 1, gy) != Tile.Lava && Get(rx + 1, gy) != Tile.Lava)
                {
                    p.safeX = p.x;
                    p.safeY = p.y;
                }
            }

            // ---- World exits
            if (p.x < -0.15f && canExitWest) { exitDir = -1; Emit(SimEventType.WorldExit, p.x, p.y, -1); }
            else if (p.x > width + 0.15f && canExitEast) { exitDir = 1; Emit(SimEventType.WorldExit, p.x, p.y, 1); }
        }

        private void StepHookZip(SimInput inp, bool jumpPressed)
        {
            V2 h = hooks[p.hookIndex];
            float tx = h.x, ty = h.y - Phys.PlayerH * 0.55f;
            float dx = tx - p.x, dy = ty - p.y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            bool release = dist < 0.55f || jumpPressed;
            if (!release)
            {
                float sp = 16f;
                p.vx = dx / dist * sp;
                p.vy = dy / dist * sp;
                if (Math.Abs(dx) > 0.2f) p.facing = dx > 0 ? 1 : -1;
            }
            if (release)
            {
                p.hookIndex = -1;
                p.vy = jumpPressed ? 13.5f : 11.5f;
                int dir = inp.moveX != 0 ? inp.moveX : p.facing;
                p.vx = dir * 6.5f;
                p.facing = dir;
                p.jumping = true;
                p.dashUsed = false;
                p.spinUsedAir = false; p.drillUsedAir = false;
            }
        }

        public int FindHook()
        {
            int best = -1;
            float bestD = Phys.HookRange * Phys.HookRange;
            float cy = p.y + 0.9f;
            for (int i = 0; i < hooks.Length; i++)
            {
                float dx = hooks[i].x - p.x, dy = hooks[i].y - cy;
                if (dy < -0.8f) continue;
                if (dx * p.facing < -1.5f) continue;
                float d = dx * dx + dy * dy;
                if (d > bestD) continue;
                if (!LineClear(p.x, cy, hooks[i].x, hooks[i].y)) continue;
                bestD = d;
                best = i;
            }
            return best;
        }

        public bool LineClear(float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            int steps = (int)(Math.Sqrt(dx * dx + dy * dy) / 0.4f) + 1;
            for (int s = 1; s < steps; s++)
            {
                float t = s / (float)steps;
                if (IsSolidTile(FloorI(x0 + dx * t), FloorI(y0 + dy * t))) return false;
            }
            return true;
        }

        private void DoPowerAction(SimInput inp)
        {
            switch (p.equipped)
            {
                case PowerType.BriarWhip:
                {
                    int hk = FindHook();
                    if (hk >= 0 && (!p.grounded || inp.moveY > 0))
                    {
                        p.hookIndex = hk;
                        p.actionCooldown = 10;
                        p.dashUsed = false;
                        Emit(SimEventType.HookLatch, hooks[hk].x, hooks[hk].y, hk);
                        break;
                    }
                    p.whipFrames = 16;
                    p.actionCooldown = 18;
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.BriarWhip);
                    break;
                }
                case PowerType.CometDash:
                    if ((p.dashUsed && !p.grounded) || p.dashCooldown > 0) return;
                    p.dashFrames = Phys.DashFrames;
                    p.dashUsed = !p.grounded;
                    p.dashCooldown = 26;
                    p.vy = 0f;
                    p.jumping = false;
                    if (inp.moveX != 0) p.facing = inp.moveX;
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.CometDash);
                    break;
                case PowerType.ChiliFlame:
                    if (p.inWater || CountPlayerProj(ProjKind.Fireball) >= 2) return;
                    SpawnProj(ProjKind.Fireball, p.x + p.facing * 0.45f, p.y + 0.75f, p.facing * 11.5f, -1.5f, true, 38f, 0.3f, 120);
                    p.actionCooldown = 10;
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.ChiliFlame);
                    break;
                case PowerType.DewdropAqua:
                    if (CountPlayerProj(ProjKind.Bubble) >= 3) return;
                    SpawnProj(ProjKind.Bubble, p.x + p.facing * 0.45f, p.y + 0.75f, p.facing * 10f, inp.moveY * 6f, true, 0f, 0.35f, 42);
                    if (p.inWater)
                    {
                        p.vx = Approach(p.vx, p.facing * 9f, 6f);
                        p.vy += inp.moveY != 0 ? inp.moveY * 5f : 2f;
                    }
                    p.actionCooldown = 14;
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.DewdropAqua);
                    break;
                case PowerType.AcornDrill:
                    if (!p.grounded && inp.moveY >= 0)
                    {
                        if (p.drillUsedAir) return;
                        p.drillUsedAir = true;
                    }
                    p.drillFrames = Phys.DrillFrames;
                    p.drillDirY = (inp.moveY < 0 && !p.grounded) ? -1 : 0;
                    p.drillDirX = p.drillDirY == 0 ? (inp.moveX != 0 ? inp.moveX : p.facing) : 0;
                    if (p.drillDirX != 0) p.facing = p.drillDirX;
                    p.actionCooldown = 24;
                    p.jumping = false;
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.AcornDrill);
                    break;
                case PowerType.MapleCape:
                    p.spinFrames = 20;
                    p.actionCooldown = 22;
                    if (!p.grounded && !p.spinUsedAir)
                    {
                        p.vy = Math.Max(p.vy, 5f);
                        p.spinUsedAir = true;
                    }
                    Emit(SimEventType.PowerUse, p.x, p.y, (int)PowerType.MapleCape);
                    break;
                default:
                    return;
            }
            p.actionAnim = 16;
            statPowerUses++;
        }

        private void BumpTile(int tx, int ty)
        {
            Tile t = Get(tx, ty);
            float cx = tx + 0.5f, cy = ty + 0.5f;
            switch (t)
            {
                case Tile.QBlock:
                    Set(tx, ty, Tile.UsedBlock);
                    AddCoins(1);
                    statBlocks++;
                    Emit(SimEventType.BlockBump, cx, cy, (int)t);
                    Emit(SimEventType.Coin, cx, cy + 1f, 1);
                    break;
                case Tile.QBlockHeart:
                    Set(tx, ty, Tile.UsedBlock);
                    statBlocks++;
                    AddPickup(PickupKind.Heart, cx, cy + 0.8f, -1, true);
                    Emit(SimEventType.BlockBump, cx, cy, (int)t);
                    break;
                case Tile.QBlockBonus:
                    Set(tx, ty, Tile.UsedBlock);
                    statBlocks++;
                    AddCoins(10);
                    Emit(SimEventType.BlockBump, cx, cy, (int)t);
                    Emit(SimEventType.BonusBlock, cx, cy + 1f, 10);
                    break;
                case Tile.Brick:
                    Set(tx, ty, Tile.Empty);
                    statBlocks++;
                    Emit(SimEventType.BlockBreak, cx, cy);
                    break;
                default:
                    Emit(SimEventType.BlockBump, cx, cy, (int)t);
                    return;
            }
            // Enemies standing on a bumped block get knocked out.
            Aabb above = new Aabb(tx, ty + 1f, tx + 1f, ty + 1.6f);
            for (int i = 0; i < enemyCount; i++)
            {
                ref EnemyState e = ref enemies[i];
                if (!e.alive || e.def == 19) continue;
                if (EnemyBox(e).Overlaps(above)) DefeatEnemy(i, cx);
            }
        }

        public void HurtPlayer(float fromX, int amount = 1)
        {
            if (p.Invulnerable || playerDead) return;
            p.hearts -= amount;
            statDamage++;
            p.invuln = Phys.InvulnFrames;
            p.hurtStun = Phys.HurtStunFrames;
            p.vx = (p.x < fromX ? -1f : 1f) * 6f;
            p.vy = 8f;
            p.jumping = false;
            p.hookIndex = -1;
            p.dashFrames = 0;
            p.drillFrames = 0;
            p.grounded = false;
            Emit(SimEventType.Hurt, p.x, p.y + 0.6f, p.hearts);
            if (p.hearts <= 0) KillPlayer();
        }

        private void HazardRespawn()
        {
            statHazard++;
            p.hearts -= 1;
            Emit(SimEventType.HazardRespawn, p.x, p.y, p.hearts);
            if (p.hearts <= 0) { KillPlayer(); return; }
            p.x = p.safeX;
            p.y = p.safeY;
            p.vx = 0f;
            p.vy = 0f;
            p.invuln = 90;
            p.hurtStun = 0;
            p.hookIndex = -1;
            p.dashFrames = 0;
            p.drillFrames = 0;
            p.grounded = true;
            p.jumping = false;
        }

        private void KillPlayer()
        {
            p.hearts = 0;
            playerDead = true;
            Emit(SimEventType.Death, p.x, p.y);
        }

        private int CountPlayerProj(ProjKind k)
        {
            int n = 0;
            for (int i = 0; i < projs.Length; i++) if (projs[i].alive && projs[i].fromPlayer && projs[i].kind == k) n++;
            return n;
        }

        public void SpawnProj(ProjKind kind, float x, float y, float vx, float vy, bool fromPlayer, float gravity, float radius, int life)
        {
            for (int i = 0; i < projs.Length; i++)
            {
                if (projs[i].alive) continue;
                projs[i] = new ProjState
                {
                    kind = kind, alive = true, fromPlayer = fromPlayer, x = x, y = y, vx = vx, vy = vy,
                    gravity = gravity, radius = radius, life = life
                };
                return;
            }
        }

        private void StepProjectiles()
        {
            float dt = Phys.Dt;
            Aabb pb = p.Box;
            for (int i = 0; i < projs.Length; i++)
            {
                ref ProjState pr = ref projs[i];
                if (!pr.alive) continue;
                if (--pr.life <= 0) { pr.alive = false; continue; }
                pr.vy -= pr.gravity * dt;
                if (pr.vy < -16f) pr.vy = -16f;
                float nx = pr.x + pr.vx * dt;
                float ny = pr.y + pr.vy * dt;

                Aabb box = Aabb.FromCenter(nx, ny, pr.radius * 2f, pr.radius * 2f);
                if (pr.fromPlayer)
                {
                    PowerType src = pr.kind == ProjKind.Fireball ? PowerType.ChiliFlame : PowerType.DewdropAqua;
                    if (pr.kind == ProjKind.Fireball && TileInfo.IsWater(Get(FloorI(nx), FloorI(ny))))
                    {
                        pr.alive = false;
                        Emit(SimEventType.Splash, nx, ny, 1);
                        continue;
                    }
                    // Gates & destructible tiles
                    ApplyPowerToWorld(Aabb.FromCenter(nx, ny, pr.radius * 2f + 0.25f, pr.radius * 2f + 0.25f), src);
                    if (HitEnemiesInBox(box, src, true) || HitBossInBox(box, src))
                    {
                        pr.alive = false;
                        continue;
                    }
                }
                else if (pr.kind != ProjKind.Shockwave || true)
                {
                    if (box.Overlaps(pb) && !p.Invulnerable)
                    {
                        HurtPlayer(pr.x);
                        pr.alive = false;
                        if (playerDead) return;
                        continue;
                    }
                }

                // Tile collision
                bool solidHere = IsSolidTile(FloorI(nx), FloorI(ny));
                if (pr.kind == ProjKind.Fireball || pr.kind == ProjKind.Shockwave)
                {
                    // bounce on floors, die on walls
                    if (IsSolidTile(FloorI(nx), FloorI(ny - pr.radius)) && pr.vy < 0f && !IsSolidTile(FloorI(nx), FloorI(pr.y)))
                    {
                        if (pr.kind == ProjKind.Fireball) { pr.vy = 7.5f; pr.bounces++; }
                        else { pr.vy = 0f; }
                        ny = FloorI(ny - pr.radius) + 1 + pr.radius;
                        if (pr.bounces > 6) { pr.alive = false; continue; }
                    }
                    if (IsSolidTile(FloorI(nx + Math.Sign(pr.vx) * pr.radius), FloorI(ny)))
                    {
                        pr.alive = false;
                        Emit(SimEventType.EnemyHit, nx, ny, -1);
                        continue;
                    }
                }
                else if (solidHere)
                {
                    pr.alive = false;
                    Emit(SimEventType.EnemyHit, nx, ny, -1);
                    continue;
                }
                pr.x = nx;
                pr.y = ny;
                if (pr.y < -2f || pr.x < -2f || pr.x > width + 2f) pr.alive = false;
            }
        }
    }
}
