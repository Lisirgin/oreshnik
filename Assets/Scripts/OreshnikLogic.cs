using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        const float RAD2DEG = 57.29578f;

        float RR(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }
        int RInt(int n) { return rng.Next(n); }
        bool RBool() { return rng.Next(2) == 0; }
        float RFloat() { return (float)rng.NextDouble(); }

        int CountKind(int kind)
        {
            int n = 0;
            for (int i = 0; i < entities.Count; i++) if (entities[i].kind == kind) n++;
            return n;
        }

        void ClearEntities()
        {
            entities.Clear();
        }

        Vector2? FindFreeSpot(float minOrb, float minDrone)
        {
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float x = RR(fieldL + 0.35f, fieldR - 0.35f);
                float y = RR(fieldB + 0.45f, fieldT - 0.35f);
                if (Hypot(x - orbX, y - orbY) < minOrb) continue;
                bool ok = true;
                for (int i = 0; i < entities.Count; i++)
                {
                    Entity e = entities[i];
                    if (e.kind == K_DRONE && Hypot(x - e.x, y - e.y) < minDrone) { ok = false; break; }
                }
                if (ok) return new Vector2(x, y);
            }
            return null;
        }

        Entity SpawnCharge(float x, float y)
        {
            Entity e = new Entity();
            e.kind = K_CHARGE;
            e.x = x; e.y = y;
            e.radius = 0.22f;
            e.life = 10f;
            e.phase = RR(0f, 6.28f);
            e.rot = RR(0f, 360f);
            e.alpha = 0f;
            entities.Add(e);
            return e;
        }

        void SpawnBullet(float x, float y, float vx, float vy, int ownerDtype = DR_BOSS1)
        {
            Entity e = new Entity();
            e.kind = K_BULLET;
            e.dtype = ownerDtype;
            e.x = x; e.y = y;
            e.vx = vx; e.vy = vy;
            e.radius = 0.16f;
            e.life = 5.0f;
            e.age = 0f;
            e.alpha = 0f;
            entities.Add(e);
        }

        int PickDroneType()
        {
            int total = 0;
            for (int t = 0; t < DR_COUNT; t++)
            {
                if (t != DR_ZBALO && !IsBossDtype(t) && wave >= DR_UNLOCK_WAVE[t]) total += DR_WEIGHT[t];
            }
            if (total <= 0) return DR_STRIZH;
            int r = RInt(total);
            for (int t = 0; t < DR_COUNT; t++)
            {
                if (t == DR_ZBALO || IsBossDtype(t) || wave < DR_UNLOCK_WAVE[t]) continue;
                r -= DR_WEIGHT[t];
                if (r < 0) return t;
            }
            return DR_STRIZH;
        }

        void SpawnDroneWave()
        {
            int t = NextWaveDroneType();
            float m = 0.8f;
            float x = RR(fieldL, fieldR);
            float y = RR(fieldB, fieldT);
            float px, py;
            switch (RInt(4))
            {
                case 0: px = x; py = fieldT + m; break;
                case 1: px = fieldL - m; py = y; break;
                case 2: px = x; py = fieldB - m; break;
                default: px = fieldR + m; py = y; break;
            }
            if (t == DR_SHERSHEN)
            {
                int n = Mathf.Min(4, 2 + wave / 2);
                for (int i = 0; i < n; i++) SpawnDroneAt(DR_SHERSHEN, px + RR(-0.45f, 0.45f), py + RR(-0.45f, 0.45f));
            }
            else
            {
                SpawnDroneAt(t, px, py);
            }
        }

        Entity SpawnDroneAt(int dtype, float x, float y)
        {
            Entity e = new Entity();
            e.kind = K_DRONE;
            e.dtype = dtype;
            e.x = x; e.y = y;
            e.age = 0f;
            e.alpha = 0f;
            float sizeScale = 1f + Mathf.Min(0.45f, (wave - 1) * 0.045f);
            e.sizeScale = sizeScale;
            e.radius = DR_RADIUS[dtype] * sizeScale;
            int hp = DR_HP[dtype];
            if (wave >= 9 && (dtype == DR_ZUBR || dtype == DR_GRACH || dtype == DR_GROZA)) hp += 1;
            e.hp = hp; e.maxHp = hp;
            e.life = dtype == DR_ZBALO ? 6.5f : 999f;
            e.phase = RR(0f, 6.28f);
            e.rot = RR(0f, 360f);
            if (dtype == DR_ZUBR) e.rotSpeed = 25f;
            else if (dtype == DR_GRACH) e.rotSpeed = 30f;
            else if (dtype == DR_STRIZH) e.rotSpeed = RR(55f, 95f) * (RBool() ? 1f : -1f);
            else if (dtype == DR_KORSHUN) e.rotSpeed = 60f;
            else if (dtype == DR_PILA) e.rotSpeed = 520f * (RBool() ? 1f : -1f);
            else e.rotSpeed = RR(-70f, 70f);
            e.orbitR = RR(1.9f, 2.6f);
            e.orbitDir = RBool() ? 1f : -1f;
            e.state = 0;
            if (dtype == DR_DROTIK) e.stateTimer = RR(0.5f, 1.4f);
            else if (dtype == DR_PRIZRAK) e.stateTimer = RR(2.2f, 3.0f);
            else if (dtype == DR_GRACH) e.stateTimer = RR(1.6f, 2.4f);
            else if (dtype == DR_OVOD) e.stateTimer = RR(0.5f, 1.1f);
            else if (dtype == DR_VEYER) e.stateTimer = RR(1.6f, 2.4f);
            else if (dtype == DR_GROZA) e.stateTimer = RR(2.0f, 3.2f);
            else e.stateTimer = 0f;
            if (dtype == DR_PILA)
            {
                float a = Mathf.Atan2(orbY - y, orbX - x) + RR(-0.55f, 0.55f);
                float sp = 5.2f + wave * 0.08f;
                e.vx = Mathf.Cos(a) * sp;
                e.vy = Mathf.Sin(a) * sp;
                e.life = 11f;
            }
            e.nearMissed = false;
            e.hitFlash = 0f;
            e.ringType = 0;
            e.wing = 0f;
            e.burst = 0;
            entities.Add(e);
            AssignWing(e);
            return e;
        }

        void SpawnMine(float x, float y)
        {
            Entity e = new Entity();
            e.kind = K_DRONE;
            e.dtype = DR_ZBALO;
            e.x = Mathf.Clamp(x, fieldL + 0.2f, fieldR - 0.2f);
            e.y = Mathf.Clamp(y, fieldB + 0.2f, fieldT - 0.2f);
            e.radius = 0.20f;
            e.hp = 1; e.maxHp = 1;
            e.life = 6.5f;
            e.age = 0f;
            e.phase = RR(0f, 6.28f);
            e.rot = RR(0f, 360f);
            e.rotSpeed = 90f;
            e.sizeScale = 1f;
            entities.Add(e);
        }

        bool BossAlive()
        {
            for (int i = 0; i < entities.Count; i++)
            {
                Entity e = entities[i];
                if (e.kind == K_DRONE && IsBossDtype(e.dtype)) return true;
            }
            return false;
        }

        void SpawnBoss(int bd)
        {
            Entity e = new Entity();
            e.kind = K_DRONE;
            e.dtype = bd;
            e.x = RR(fieldL + 1.0f, fieldR - 1.0f);
            e.y = fieldT + 1.6f;
            float bossScale = Mathf.Min(1.3f, 1f + 0.05f * Mathf.Max(0, wave - 5));
            e.sizeScale = bossScale;
            e.radius = DR_RADIUS[bd] * bossScale;
            int bi = Mathf.Clamp(bd - DR_BOSS1, 0, BOSS_COUNT - 1);
            int hp = Mathf.Max(BOSS_HP[bi], (int)(wave * BOSS_HP_PER_WAVE[bi]));
            e.hp = hp; e.maxHp = hp;
            e.age = 0f; e.alpha = 0f;
            e.life = 999f;
            e.phase = RR(0f, 6.28f);
            e.rot = 0f;
            e.rotSpeed = 12f * (RBool() ? 1f : -1f);
            e.state = 0;
            e.stateTimer = 3.0f;
            e.orbitR = 0f;
            e.orbitDir = 1f;
            e.burst = bd == DR_BOSS2 ? 14 : (bd == DR_BOSS3 ? 20 : 0);
            e.prevState = -1;
            e.nearMissed = false;
            e.hitFlash = 0f;
            e.ringType = 0;
            entities.Add(e);
        }

        void SpawnRing()
        {
            Vector2? fp = FindFreeSpot(1.4f, 0.9f);
            Vector2 p = fp.HasValue ? fp.Value : new Vector2(RR(fieldL + 0.5f, fieldR - 0.5f), RR(-1f, 2f));
            bool fullShields = shields >= MaxShieldsNow();
            int[] w = new int[RING_COUNT];
            w[RING_SHIELD] = fullShields ? 1 : 4;
            w[RING_TIME] = 2;
            w[RING_MAGNET] = 2;
            w[RING_RAGE] = 2;
            w[RING_ENERGY] = superTimer > 0f ? 1 : 2;
            w[RING_COOLDOWN] = (pulseCooldown <= 0f && gravCooldown <= 0f && salvoCooldown <= 0f) ? 0 : 2;
            int total = 0;
            for (int i = 0; i < RING_COUNT; i++) total += w[i];
            int r = RInt(total);
            int type = RING_SHIELD;
            for (int i = 0; i < RING_COUNT; i++)
            {
                r -= w[i];
                if (r < 0) { type = i; break; }
            }
            Entity e = new Entity();
            e.kind = K_RING;
            e.x = p.x; e.y = p.y;
            e.radius = 0.44f;
            e.life = 10f;
            e.age = 0f;
            e.rot = RR(0f, 360f);
            e.rotSpeed = 70f;
            e.ringType = type;
            e.alpha = 0f;
            entities.Add(e);
            SpawnBurst(p.x, p.y, RING_COLOR[type], 10, 2f, 0.5f, false);
        }

        // ================================================================ обновление сущностей

        void UpdateEntities(float dt)
        {
            int i = entities.Count - 1;
            while (i >= 0)
            {
                if (i >= entities.Count) { i--; continue; }
                Entity e = entities[i];
                e.age += dt;
                switch (e.kind)
                {
                    case K_CHARGE: UpdateCharge(e, dt); break;
                    case K_DRONE: UpdateDrone(e, dt); FaceHero(e, dt); break;
                    case K_RING: UpdateRing(e, dt); break;
                    case K_BULLET: UpdateBullet(e, dt); break;
                    case K_ROCKET: UpdateRocket(e, dt); break;
                }
                i--;
            }
        }

        int CountMines()
        {
            int n = 0;
            for (int i = 0; i < entities.Count; i++)
            {
                Entity e = entities[i];
                if (e.kind == K_DRONE && e.dtype == DR_ZBALO) n++;
            }
            return n;
        }

        // ---- умные враги: все дроны и боссы плавно доворачивают нос к ракете-герою ----

        float DroneTurnRate(int dtype)
        {
            switch (dtype)
            {
                case DR_STRIZH: return 10f;
                case DR_SHERSHEN: return 8f;
                case DR_KORSHUN: return 6f;
                case DR_GRACH: return 3.5f;
                case DR_DROTIK: return 9f;
                case DR_ZUBR: return 3.2f;
                case DR_PRIZRAK: return 6f;
                case DR_OVOD: return 9f;
                case DR_PLANER: return 6f;
                case DR_VEYER: return 4.5f;
                case DR_PILA: return 12f;
                case DR_MIMIK: return 9f;
                case DR_GROZA: return 4.5f;
                default: return IsBossDtype(dtype) ? 3.2f : 6f;
            }
        }

        void FaceHero(Entity e, float dt)
        {
            if (e.age < 0.25f) return;
            float dx = orbX - e.x;
            float dy = orbY - e.y;
            if (dx * dx + dy * dy < 0.0004f) return;
            float target = Mathf.Atan2(dx, dy) * RAD2DEG;
            float rate = DroneTurnRate(e.dtype);
            e.rot = AngleLerp(e.rot, target, 1f - Mathf.Exp(-dt * rate));
        }

        void UpdateDrone(Entity e, float dt)
        {
            float slow = slowTimer > 0f ? 0.5f : 1f;
            e.hitFlash = Mathf.Max(0f, e.hitFlash - dt * 5f);
            float vis = Mathf.Min(1f, e.age / 0.6f);

            switch (e.dtype)
            {
                case DR_STRIZH:
                    ChaseDroneWing(e, dt, (1.65f + wave * 0.18f + Mathf.Min(1.6f, playTime * 0.012f)) * slow, 2.2f + wave * 0.10f, 0.45f, 1.9f, 0.92f);
                    e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                    break;
                case DR_SHERSHEN:
                    ChaseDroneWing(e, dt, (2.45f + wave * 0.12f) * slow, 4.4f, 1.15f, 6.8f, 1.02f);
                    e.rot = Mathf.Atan2(e.vx, e.vy) * RAD2DEG;
                    break;
                case DR_KORSHUN:
                {
                    float dx = orbX - e.x;
                    float dy = orbY - e.y;
                    float d = Hypot(dx, dy) + 0.0001f;
                    float ux = dx / d;
                    float uy = dy / d;
                    float wantR = Mathf.Max(1.05f, e.orbitR - e.age * 0.055f);
                    float tang = e.orbitDir * (1.7f + wave * 0.08f) * slow;
                    float radial = (d - wantR) * 1.7f * slow;
                    float wx = -uy * tang + ux * radial;
                    float wy = ux * tang + uy * radial;
                    float step = 3.5f * dt;
                    float mx = wx - e.vx;
                    float my = wy - e.vy;
                    float ml = Hypot(mx, my);
                    if (ml <= step || ml < 0.0001f) { e.vx = wx; e.vy = wy; }
                    else { e.vx += mx / ml * step; e.vy += my / ml * step; }
                    e.x += e.vx * dt;
                    e.y += e.vy * dt;
                    e.rot += e.rotSpeed * dt;
                    break;
                }
                case DR_GRACH:
                    ChaseDrone(e, dt, (0.85f + wave * 0.05f) * slow, 0.8f, 0.25f, 0.9f);
                    e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                    e.stateTimer -= dt;
                    if (e.age > 1.2f && e.stateTimer <= 0f)
                    {
                        e.stateTimer = 2.4f;
                        if (CountMines() < 10) SpawnMine(e.x + RR(-0.3f, 0.3f), e.y + RR(-0.3f, 0.3f));
                    }
                    break;
                case DR_DROTIK:
                {
                    e.stateTimer -= dt;
                    float dx = orbX - e.x;
                    float dy = orbY - e.y;
                    float d = Hypot(dx, dy);
                    if (e.state == 0)
                    {
                        float sp = 1.25f * slow;
                        float ux = d > 0.001f ? dx / d : 0f;
                        float uy = d > 0.001f ? dy / d : 0f;
                        e.vx += (ux * sp - e.vx) * Mathf.Min(1f, dt * 2f);
                        e.vy += (uy * sp - e.vy) * Mathf.Min(1f, dt * 2f);
                        e.x += e.vx * dt;
                        e.y += e.vy * dt;
                        if (e.stateTimer <= 0f && d < 4.2f) { e.state = 1; e.stateTimer = 0.65f; }
                    }
                    else if (e.state == 1)
                    {
                        e.vx *= 1f - Mathf.Min(1f, dt * 6f);
                        e.vy *= 1f - Mathf.Min(1f, dt * 6f);
                        e.x += e.vx * dt;
                        e.y += e.vy * dt;
                        e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                        if (e.stateTimer <= 0f)
                        {
                            e.dirX = d > 0.001f ? dx / d : 0f;
                            e.dirY = d > 0.001f ? dy / d : 0f;
                            e.state = 2;
                            e.stateTimer = 0.5f;
                        }
                    }
                    else if (e.state == 2)
                    {
                        float sp = (7.6f + wave * 0.28f) * slow;
                        e.x += e.dirX * sp * dt;
                        e.y += e.dirY * sp * dt;
                        e.rot = Mathf.Atan2(e.dirX, e.dirY) * RAD2DEG;
                        if (e.stateTimer <= 0f) { e.state = 3; e.stateTimer = 1.5f; }
                    }
                    else
                    {
                        e.vx *= 1f - Mathf.Min(1f, dt * 2f);
                        e.vy *= 1f - Mathf.Min(1f, dt * 2f);
                        e.x += e.vx * dt;
                        e.y += e.vy * dt;
                        if (e.stateTimer <= 0f) { e.state = 0; e.stateTimer = 0.3f; }
                    }
                    break;
                }
                case DR_ZUBR:
                    ChaseDroneWing(e, dt, (0.85f + wave * 0.05f) * slow, 0.7f, 0.3f, 0.7f, 1.10f);
                    e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                    break;
                case DR_PRIZRAK:
                    e.stateTimer -= dt;
                    if (e.state == 0)
                    {
                        ChaseDrone(e, dt, (1.75f + wave * 0.08f) * slow, 2.6f, 0.6f, 2.1f);
                        if (e.stateTimer <= 0f) { e.state = 1; e.stateTimer = 0.55f; }
                    }
                    else
                    {
                        e.vx *= 1f - Mathf.Min(1f, dt * 5f);
                        e.vy *= 1f - Mathf.Min(1f, dt * 5f);
                        e.x += e.vx * dt;
                        e.y += e.vy * dt;
                        if (e.stateTimer <= 0f)
                        {
                            float ang = RR(0f, 6.2831853f);
                            float rad = RR(2.0f, 2.8f);
                            float nx = Mathf.Clamp(orbX + Mathf.Cos(ang) * rad, fieldL + 0.2f, fieldR - 0.2f);
                            float ny = Mathf.Clamp(orbY + Mathf.Sin(ang) * rad, fieldB + 0.2f, fieldT - 0.2f);
                            SpawnBurst(e.x, e.y, DR_COLOR[DR_PRIZRAK], 8, 2f, 0.4f, false);
                            e.x = nx; e.y = ny;
                            SpawnBurst(e.x, e.y, DR_COLOR[DR_PRIZRAK], 10, 2.4f, 0.45f, false);
                            e.state = 0;
                            e.stateTimer = RR(2.2f, 3.0f);
                        }
                    }
                    e.rot += e.rotSpeed * dt;
                    break;
                case DR_OVOD:
                    e.stateTimer -= dt;
                    if (e.state == 0)
                    {
                        ChaseDroneWing(e, dt, (1.35f + wave * 0.07f) * slow, 2.2f, 0.5f, 3.2f, 1.05f);
                        e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                        if (e.stateTimer <= 0f && e.age > 0.6f)
                        {
                            float dx = orbX - e.x;
                            float dy = orbY - e.y;
                            float d = Hypot(dx, dy) + 0.0001f;
                            e.dirX = dx / d;
                            e.dirY = dy / d;
                            e.state = 1;
                            e.stateTimer = 0.34f;
                        }
                    }
                    else
                    {
                        float sp = (5.4f + wave * 0.12f) * slow;
                        e.vx = e.dirX * sp;
                        e.vy = e.dirY * sp;
                        e.x += e.vx * dt;
                        e.y += e.vy * dt;
                        e.rot = Mathf.Atan2(e.dirX, e.dirY) * RAD2DEG;
                        if (e.stateTimer <= 0f)
                        {
                            e.state = 0;
                            e.stateTimer = RR(0.9f, 1.4f);
                        }
                    }
                    break;
                case DR_PLANER:
                {
                    float dx = orbX - e.x;
                    float dy = orbY - e.y;
                    float lead = Mathf.Min(0.5f, Hypot(dx, dy) / 6f);
                    float tx = orbX + orbVx * lead;
                    float ty = orbY + orbVy * lead;
                    float want = Mathf.Atan2(tx - e.x, ty - e.y);
                    float cur = (e.vx == 0f && e.vy == 0f) ? want : Mathf.Atan2(e.vx, e.vy);
                    float diff = want - cur;
                    while (diff > 3.14159265f) diff -= 6.2831853f;
                    while (diff < -3.14159265f) diff += 6.2831853f;
                    float turn = (1.6f + wave * 0.04f) * dt;
                    float ang = cur + Mathf.Clamp(diff, -turn, turn);
                    float sp = ((2.2f + wave * 0.10f) + Mathf.Min(2.6f, e.age * 0.5f)) * slow;
                    e.vx = Mathf.Sin(ang) * sp;
                    e.vy = Mathf.Cos(ang) * sp;
                    e.x += e.vx * dt;
                    e.y += e.vy * dt;
                    e.rot = ang * RAD2DEG;
                    break;
                }
                case DR_VEYER:
                {
                    e.stateTimer -= dt;
                    ChaseDroneWing(e, dt, (1.2f + wave * 0.05f) * slow, 1.8f, 0.35f, 1.3f, 1.85f);
                    e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                    if (e.age > 0.8f && e.stateTimer <= 0f)
                    {
                        e.stateTimer = RR(2.2f, 3.0f);
                        float baseAng = Mathf.Atan2(orbY - e.y, orbX - e.x);
                        float sp = 2.7f + wave * 0.04f;
                        for (int k = -1; k <= 1; k++)
                        {
                            float ang = baseAng + k * 0.24f;
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.2f), e.y + Mathf.Sin(ang) * (e.radius + 0.2f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, DR_VEYER);
                        }
                    }
                    break;
                }
                case DR_PILA:
                {
                    e.x += e.vx * dt;
                    e.y += e.vy * dt;
                    e.rot += e.rotSpeed * dt;
                    e.life -= dt;
                    bool bounced = false;
                    if (e.x < fieldL || e.x > fieldR)
                    {
                        if (e.burst < 5) { e.vx = -e.vx; bounced = true; }
                        else { entities.Remove(e); return; }
                    }
                    if (e.y < fieldB || e.y > fieldT)
                    {
                        if (e.burst < 5) { e.vy = -e.vy; bounced = true; }
                        else { entities.Remove(e); return; }
                    }
                    if (bounced)
                    {
                        e.burst++;
                        float sp = Hypot(e.vx, e.vy);
                        float ang = Mathf.Atan2(e.vx, e.vy);
                        float want = Mathf.Atan2(orbX - e.x, orbY - e.y);
                        float diff = want - ang;
                        while (diff > 3.14159265f) diff -= 6.2831853f;
                        while (diff < -3.14159265f) diff += 6.2831853f;
                        ang += Mathf.Clamp(diff, -0.45f, 0.45f);
                        e.vx = Mathf.Sin(ang) * sp;
                        e.vy = Mathf.Cos(ang) * sp;
                        if (e.x < fieldL) e.x = fieldL;
                        if (e.x > fieldR) e.x = fieldR;
                        if (e.y < fieldB) e.y = fieldB;
                        if (e.y > fieldT) e.y = fieldT;
                        SpawnBurst(e.x, e.y, DR_COLOR[DR_PILA], 6, 2.0f, 0.32f, false);
                    }
                    if (e.life <= 0f)
                    {
                        if (e.x < fieldL - 2.6f || e.x > fieldR + 2.6f || e.y < fieldB - 2.6f || e.y > fieldT + 2.6f)
                        {
                            entities.Remove(e);
                            return;
                        }
                    }
                    break;
                }
                case DR_MIMIK:
                {
                    float lead = Mathf.Min(0.75f, Hypot(orbX - e.x, orbY - e.y) / 7f);
                    float tx = orbX + orbVx * lead;
                    float ty = orbY + orbVy * lead;
                    ChaseDroneTo(e, dt, tx, ty, (2.0f + wave * 0.10f) * slow, 3.0f, 0.8f, 5.5f);
                    e.rot = Mathf.Atan2(tx - e.x, ty - e.y) * RAD2DEG;
                    break;
                }
                case DR_GROZA:
                {
                    e.stateTimer -= dt;
                    ChaseDroneWing(e, dt, (0.9f + wave * 0.05f) * slow, 0.8f, 0.25f, 0.8f, 1.25f);
                    e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                    if (e.age > 1.0f && e.stateTimer <= 0f)
                    {
                        e.stateTimer = RR(3.0f, 3.8f);
                        int cnt = 6;
                        float off = RR(0f, 6.2831853f);
                        float sp = 2.2f + wave * 0.03f;
                        for (int i = 0; i < cnt; i++)
                        {
                            float ang = off + i * (6.2831853f / cnt);
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.2f), e.y + Mathf.Sin(ang) * (e.radius + 0.2f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, DR_GROZA);
                        }
                        SpawnBurst(e.x, e.y, DR_COLOR[DR_GROZA], 8, 2.2f, 0.4f, false);
                    }
                    break;
                }
                case DR_ZBALO:
                    e.rot += e.rotSpeed * dt;
                    e.life -= dt;
                    if (e.life <= 0f) { entities.Remove(e); return; }
                    vis *= Mathf.Min(1f, e.age / 0.25f) * Mathf.Min(1f, e.life / 0.6f);
                    break;
                default:
                    UpdateBoss(e, dt, slow);
                    break;
            }

            if (IsCloaked(e)) vis = 0.15f;
            if (e.dtype == DR_DROTIK && e.state == 1) vis *= 0.55f + 0.45f * Mathf.Sin(e.age * 40f);
            e.alpha = vis;
            if (e.dtype != DR_PILA)
            {
                e.x = Mathf.Clamp(e.x, fieldL - 2.2f, fieldR + 2.2f);
                e.y = Mathf.Clamp(e.y, fieldB - 2.2f, fieldT + 2.2f);
            }

            if (state != ST_PLAYING) return;
            if (IsCloaked(e)) return;

            float d2 = Hypot(orbX - e.x, orbY - e.y);
            float hitDist = e.radius + HERO_RADIUS;
            if (superTimer > 0f)
            {
                if (d2 < hitDist + 0.06f)
                {
                    if (IsBossDtype(e.dtype))
                    {
                        if (e.hitFlash <= 0.25f)
                        {
                            e.hp -= 1;
                            e.hitFlash = 1f;
                            SpawnBurst(e.x, e.y, DroneColor(e.dtype), 16, 3.6f, 0.6f, true);
                            audio.Play("hit", 0.55f);
                            if (e.hp <= 0) KillDrone(e, 400, true);
                        }
                    }
                    else
                    {
                        KillDrone(e, 25, true);
                    }
                }
                return;
            }
            if (d2 < hitDist + 0.04f)
            {
                if (invuln <= 0f) { HitPlayer(e); return; }
            }
            else if (!e.nearMissed && d2 < hitDist + 0.30f)
            {
                e.nearMissed = true;
                score += 5;
                AddText("+5", e.x, e.y + 0.35f, curAccent, 30, 0.7f);
                SpawnBurst(e.x, e.y, curAccent, 5, 1.6f, 0.3f, false);
            }
            if (e.nearMissed && d2 > 1.3f) e.nearMissed = false;
        }

        // ================================================================ Боссы: 4 характера

        void UpdateBoss(Entity e, float dt, float slow)
        {
            int bd = e.dtype;
            if (bd == DR_BOSS4) { UpdateBossZeleny(e, dt, slow); return; }
            // фаза ярости: ниже половины прочности босс атакует чаще и напористее
            bool enraged = e.maxHp > 0 && e.hp * 2 <= e.maxHp;
            float chaseSp = ((bd == DR_BOSS1 ? 0.78f : (bd == DR_BOSS2 ? 0.88f : 0.70f)) + wave * 0.03f) * (enraged ? 1.15f : 1f);
            ChaseDrone(e, dt, chaseSp * slow, 0.7f, 0.25f, 0.7f);
            e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
            if (e.age <= 1.2f) return;
            e.stateTimer -= dt * (enraged ? 1.35f : 1f);
            if (bd == DR_BOSS1)
            {
                if (e.stateTimer <= 0f)
                {
                    if (e.state == 0)
                    {
                        int cnt = Mathf.Min(5, 2 + wave / 3);
                        for (int i = 0; i < cnt; i++)
                        {
                            float ang = RR(0f, 6.28f);
                            SpawnDroneAt(RBool() ? DR_SHERSHEN : DR_STRIZH, e.x + Mathf.Cos(ang) * (e.radius + 0.5f), e.y + Mathf.Sin(ang) * (e.radius + 0.5f));
                        }
                        SpawnBurst(e.x, e.y, DroneColor(bd), 14, 3.0f, 0.5f, false);
                        audio.Play("click", 0.5f);
                        e.state = 1;
                        e.stateTimer = 4.6f;
                    }
                    else
                    {
                        int cnt = Mathf.Min(16, 8 + (wave / 5) * 2);
                        float off = RR(0f, 6.28f);
                        float sp = 2.5f + wave * 0.05f;
                        for (int i = 0; i < cnt; i++)
                        {
                            float ang = off + i * (6.2831853f / cnt);
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.25f), e.y + Mathf.Sin(ang) * (e.radius + 0.25f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, bd);
                        }
                        audio.Play("bossshot", 0.9f);
                        shake = Mathf.Max(shake, 0.2f);
                        e.state = 0;
                        e.stateTimer = 5.0f;
                    }
                }
            }
            else if (bd == DR_BOSS2)
            {
                if (e.state == 0)
                {
                    if (e.stateTimer <= 0f)
                    {
                        float sp = 2.9f + wave * 0.04f;
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = e.phase + k * 2.0943951f;
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.25f), e.y + Mathf.Sin(ang) * (e.radius + 0.25f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, bd);
                        }
                        e.phase += 0.55f;
                        e.stateTimer = 0.20f;
                        e.burst--;
                        if (e.burst <= 0)
                        {
                            e.state = 1;
                            e.stateTimer = 2.4f;
                            if (CountMines() < 9)
                            {
                                for (int k = 0; k < 3; k++)
                                {
                                    float ang = RR(0f, 6.28f);
                                    SpawnMine(e.x + Mathf.Cos(ang) * (e.radius + 0.5f), e.y + Mathf.Sin(ang) * (e.radius + 0.5f));
                                }
                            }
                            float a2 = RR(0f, 6.28f);
                            for (int k = 0; k < 2; k++)
                            {
                                SpawnDroneAt(DR_DROTIK, e.x + Mathf.Cos(a2 + k * 3.14159265f) * (e.radius + 0.6f),
                                             e.y + Mathf.Sin(a2 + k * 3.14159265f) * (e.radius + 0.6f));
                            }
                            SpawnBurst(e.x, e.y, DroneColor(bd), 16, 3.2f, 0.55f, false);
                            audio.Play("bossshot", 0.8f);
                        }
                    }
                }
                else
                {
                    if (e.stateTimer <= 0f)
                    {
                        e.state = 0;
                        e.burst = 14;
                        e.stateTimer = 0.2f;
                    }
                }
            }
            else
            {
                if (e.state == 0)
                {
                    if (e.stateTimer <= 0f)
                    {
                        float sp = 2.7f + wave * 0.035f;
                        for (int k = 0; k < 2; k++)
                        {
                            float ang = e.phase + k * 3.14159265f;
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.25f), e.y + Mathf.Sin(ang) * (e.radius + 0.25f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, bd);
                        }
                        e.phase += 0.22f;
                        e.stateTimer = 0.14f;
                        e.burst--;
                        if (e.burst <= 0) { e.state = 1; e.stateTimer = 2.2f; }
                    }
                }
                else if (e.state == 1)
                {
                    if (e.stateTimer <= 0f)
                    {
                        int cnt = Mathf.Min(6, 3 + wave / 8);
                        for (int i = 0; i < cnt; i++)
                        {
                            float ang = RR(0f, 6.28f);
                            SpawnDroneAt(i % 2 == 0 ? DR_SHERSHEN : DR_OVOD, e.x + Mathf.Cos(ang) * (e.radius + 0.5f), e.y + Mathf.Sin(ang) * (e.radius + 0.5f));
                        }
                        SpawnBurst(e.x, e.y, DroneColor(bd), 18, 3.4f, 0.6f, false);
                        audio.Play("click", 0.5f);
                        e.state = 2;
                        e.stateTimer = 1.6f;
                    }
                }
                else
                {
                    if (e.stateTimer <= 0f)
                    {
                        int cnt = Mathf.Min(22, 14 + (wave / 15) * 2);
                        float off = RR(0f, 6.28f);
                        float sp = 3.1f + wave * 0.035f;
                        for (int i = 0; i < cnt; i++)
                        {
                            float ang = off + i * (6.2831853f / cnt);
                            SpawnBullet(e.x + Mathf.Cos(ang) * (e.radius + 0.25f), e.y + Mathf.Sin(ang) * (e.radius + 0.25f),
                                Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp, bd);
                        }
                        audio.Play("bossshot", 0.95f);
                        shake = Mathf.Max(shake, 0.28f);
                        e.state = 0;
                        e.burst = 20;
                        e.stateTimer = 0.15f;
                    }
                }
            }
        }

        // «ЗЕЛЁНЫЙ»: тяжёлый низкоплан с толкающим винтом
        void UpdateBossZeleny(Entity e, float dt, float slow)
        {
            bool enraged = e.maxHp > 0 && e.hp * 2 <= e.maxHp; // ярость ниже половины прочности
            bool entered = e.prevState != e.state;
            e.prevState = e.state;
            if (entered)
            {
                if (e.state == 0)
                {
                    float lead = 0.9f;
                    float tx = Mathf.Clamp(orbX + orbVx * lead, fieldL, fieldR);
                    float ty = Mathf.Clamp(orbY + orbVy * lead, fieldB, fieldT);
                    float dx = tx - e.x;
                    float dy = ty - e.y;
                    float d = Hypot(dx, dy) + 0.0001f;
                    e.dirX = dx / d;
                    e.dirY = dy / d;
                    e.stateTimer = 2.3f;
                    e.orbitR = 0f;
                }
                else if (e.state == 1)
                {
                    e.burst = 5;
                    e.wing = 0.25f;
                    e.stateTimer = 2.4f;
                }
                else
                {
                    e.stateTimer = 1.4f;
                    float a0 = RR(0f, 6.28f);
                    if (CountKind(K_DRONE) < 24)
                    {
                        SpawnDroneAt(DR_DROTIK, e.x + Mathf.Cos(a0) * (e.radius + 0.5f), e.y + Mathf.Sin(a0) * (e.radius + 0.5f));
                        SpawnDroneAt(DR_DROTIK, e.x + Mathf.Cos(a0 + 3.14159265f) * (e.radius + 0.5f), e.y + Mathf.Sin(a0 + 3.14159265f) * (e.radius + 0.5f));
                    }
                    SpawnBurst(e.x, e.y, DroneColor(DR_BOSS4), 16, 3.2f, 0.55f, false);
                    audio.Play("click", 0.5f);
                }
            }
            e.stateTimer -= dt;
            if (e.state == 0)
            {
                float sp = (4.6f + wave * 0.05f) * slow * (enraged ? 1.12f : 1f);
                e.vx = e.dirX * sp;
                e.vy = e.dirY * sp;
                e.x += e.vx * dt;
                e.y += e.vy * dt;
                e.rot = Mathf.Atan2(e.dirX, e.dirY) * RAD2DEG;
                bool inField = e.x > fieldL && e.x < fieldR && e.y > fieldB && e.y < fieldT;
                if (inField) e.orbitR = 1f;
                bool left = e.orbitR == 1f && !inField;
                if (e.stateTimer <= 0f || left)
                {
                    e.x = Mathf.Clamp(e.x, fieldL + 0.4f, fieldR - 0.4f);
                    e.y = Mathf.Clamp(e.y, fieldB + 0.4f, fieldT - 0.4f);
                    e.state = 1;
                }
            }
            else if (e.state == 1)
            {
                float dx = orbX - e.x;
                float dy = orbY - e.y;
                float d = Hypot(dx, dy) + 0.0001f;
                float sp = 1.1f * slow;
                e.vx += (dx / d * sp - e.vx) * Mathf.Min(1f, dt * 2f);
                e.vy += (dy / d * sp - e.vy) * Mathf.Min(1f, dt * 2f);
                e.x += e.vx * dt;
                e.y += e.vy * dt;
                e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                e.wing -= dt;
                if (e.burst > 0 && e.wing <= 0f)
                {
                    e.burst--;
                    e.wing = 0.16f;
                    float lead = 0.35f;
                    float tx = orbX + orbVx * lead;
                    float ty = orbY + orbVy * lead;
                    float ba = Mathf.Atan2(ty - e.y, tx - e.x) + RR(-0.07f, 0.07f);
                    float bsp = 3.4f + wave * 0.04f;
                    SpawnBullet(e.x + Mathf.Cos(ba) * (e.radius * 0.7f), e.y + Mathf.Sin(ba) * (e.radius * 0.7f),
                        Mathf.Cos(ba) * bsp, Mathf.Sin(ba) * bsp, DR_BOSS4);
                    audio.Play("bossshot", 0.5f);
                }
                if (e.stateTimer <= 0f && e.burst <= 0) e.state = 2;
            }
            else
            {
                e.vx *= 1f - Mathf.Min(1f, dt * 3f);
                e.vy *= 1f - Mathf.Min(1f, dt * 3f);
                e.x += e.vx * dt;
                e.y += e.vy * dt;
                e.rot = Mathf.Atan2(orbX - e.x, orbY - e.y) * RAD2DEG;
                if (e.stateTimer <= 0f) e.state = 0;
            }
        }

        Color DroneColor(int dtype) { return DR_COLOR[Mathf.Clamp(dtype, 0, DR_COUNT - 1)]; }

        void UpdateCharge(Entity e, float dt)
        {
            e.life -= dt;
            if (e.vx != 0f || e.vy != 0f)
            {
                e.x = Mathf.Clamp(e.x + e.vx * dt, fieldL, fieldR);
                e.y = Mathf.Clamp(e.y + e.vy * dt, fieldB, fieldT);
            }
            if (state == ST_PLAYING)
            {
                float dx = orbX - e.x;
                float dy = orbY - e.y;
                float d = Hypot(dx, dy);
                if (d > 0.001f)
                {
                    if (gravTimer > 0f || magnetTimer > 0f)
                    {
                        float pull = gravTimer > 0f ? 5.5f : 3.0f;
                        e.x += dx / d * pull * dt;
                        e.y += dy / d * pull * dt;
                    }
                    else if (d < MagnetRadiusNow())
                    {
                        float pull = (MagnetRadiusNow() * 1.09f - d) * PullPowerNow();
                        e.x += dx / d * pull * dt;
                        e.y += dy / d * pull * dt;
                    }
                }
                if (Hypot(orbX - e.x, orbY - e.y) < 0.50f) { CollectCharge(e); return; }
            }
            if (e.life <= 0f) { entities.Remove(e); return; }
            e.alpha = Mathf.Min(1f, e.age / 0.35f) * Mathf.Min(1f, e.life / 0.8f);
        }

        void UpdateRing(Entity e, float dt)
        {
            e.rot += e.rotSpeed * dt;
            e.life -= dt;
            float a = Mathf.Min(1f, e.age / 0.5f);
            if (e.life < 1.8f) a *= 0.55f + 0.45f * Mathf.Sin(e.age * 16f);
            e.alpha = a;
            if (state == ST_PLAYING)
            {
                float dx = orbX - e.x;
                float dy = orbY - e.y;
                float d = Hypot(dx, dy);
                if (d > 0.001f && (gravTimer > 0f || magnetTimer > 0f))
                {
                    float pull = gravTimer > 0f ? 5.5f : 3.0f;
                    e.x += dx / d * pull * dt;
                    e.y += dy / d * pull * dt;
                }
                if (Hypot(orbX - e.x, orbY - e.y) < 0.68f) { CollectRing(e); return; }
            }
            if (e.life <= 0f) entities.Remove(e);
        }

        void UpdateBullet(Entity e, float dt)
        {
            e.x += e.vx * dt;
            e.y += e.vy * dt;
            e.life -= dt;
            e.alpha = Mathf.Min(1f, e.age / 0.15f) * Mathf.Min(1f, e.life / 0.5f);
            if (e.life <= 0f || e.x < fieldL - 2.5f || e.x > fieldR + 2.5f || e.y < fieldB - 2.5f || e.y > fieldT + 2.5f)
            {
                entities.Remove(e);
                return;
            }
            if (state == ST_PLAYING)
            {
                float d = Hypot(orbX - e.x, orbY - e.y);
                if (d < e.radius + HERO_RADIUS + 0.03f)
                {
                    Color bcol = DroneColor(e.dtype);
                    if (superTimer > 0f)
                    {
                        SpawnBurst(e.x, e.y, bcol, 6, 2.0f, 0.4f, false);
                        entities.Remove(e);
                        return;
                    }
                    if (invuln <= 0f)
                    {
                        float bx = e.x;
                        float by = e.y;
                        entities.Remove(e);
                        HurtPlayer(bx, by, bcol);
                    }
                }
            }
        }

        void UpdateRocket(Entity e, float dt)
        {
            e.life -= dt;
            e.alpha = Mathf.Min(1f, e.age / 0.08f) * Mathf.Min(1f, e.life / 0.25f);
            Entity t = NearestDrone(e.x, e.y, 3.8f, true);
            if (t != null)
            {
                float dx = t.x - e.x;
                float dy = t.y - e.y;
                if (Hypot(dx, dy) > 0.001f)
                {
                    float sp = Hypot(e.vx, e.vy);
                    float cur = Mathf.Atan2(e.vx, e.vy);
                    float want = Mathf.Atan2(dx, dy);
                    float diff = want - cur;
                    while (diff > 3.14159265f) diff -= 6.2831853f;
                    while (diff < -3.14159265f) diff += 6.2831853f;
                    float maxTurn = 8f * dt;
                    float turn = diff > maxTurn ? maxTurn : (diff < -maxTurn ? -maxTurn : diff);
                    float na = cur + turn;
                    e.vx = Mathf.Sin(na) * sp;
                    e.vy = Mathf.Cos(na) * sp;
                }
            }
            e.x += e.vx * dt;
            e.y += e.vy * dt;
            e.rot = Mathf.Atan2(e.vx, e.vy) * 180f / Mathf.PI;
            if (e.life <= 0f || e.x < fieldL - 2.6f || e.x > fieldR + 2.6f || e.y < fieldB - 2.6f || e.y > fieldT + 2.6f)
            {
                entities.Remove(e);
                return;
            }
            if (state != ST_PLAYING) return;
            int i = entities.Count - 1;
            while (i >= 0)
            {
                if (i >= entities.Count) { i--; continue; }
                Entity o = entities[i];
                if (o != e && o.kind == K_DRONE)
                {
                    if (Hypot(o.x - e.x, o.y - e.y) < o.radius + e.radius)
                    {
                        if (IsCloaked(o)) { i--; continue; }
                        o.hp -= 2;
                        o.hitFlash = 1f;
                        SpawnBoom(e.x, e.y, 0.85f);
                        SpawnBurst(e.x, e.y, curAccent, 7, 2.6f, 0.35f, true);
                        SpawnBurst(o.x, o.y, DroneColor(o.dtype), 6, 2.4f, 0.30f, true);
                        audio.Play("hit", 0.35f);
                        if (o.hp <= 0) KillDrone(o, 20, true);
                        entities.Remove(e);
                        return;
                    }
                }
                else if (o != e && o.kind == K_BULLET && Hypot(o.x - e.x, o.y - e.y) < o.radius + e.radius)
                {
                    SpawnBurst(o.x, o.y, DroneColor(o.dtype), 6, 2f, 0.4f, false);
                    entities.Remove(o);
                    entities.Remove(e);
                    return;
                }
                i--;
            }
        }
    }
}
