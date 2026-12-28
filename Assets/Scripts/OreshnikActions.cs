using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ производные характеристики

        // 2.13: прокачка «утяжелена» — меньше прибавка за уровень, дольше откаты
        int MaxShieldsNow() { return 4 + up[UP_SHIELD]; }
        float SpeedCapNow() { return BASE_SPEED * (1f + 0.08f * up[UP_SPEED]) * (superTimer > 0f ? 1.15f : 1f); }
        float MagnetRadiusNow() { return 1.15f * (1f + 0.18f * up[UP_MAGNET]); }
        float PullPowerNow() { return 3.4f * (1f + 0.18f * up[UP_MAGNET]); }
        float PulseRadiusNow() { return PULSE_RADIUS * (1f + 0.08f * up[UP_PULSE]); }
        float PulseCdNow() { return PULSE_CD_MAX * (1f - 0.08f * up[UP_PULSE]); }
        int PulseDmgNow() { return 1 + up[UP_PLASMA]; }
        float EnergyMultNow() { return 1f + 0.12f * up[UP_ENERGY]; }
        float SuperMaxNow() { return 5f + 1.5f * up[UP_SUPER]; }
        float SalvoRadiusNow() { return 2.6f * (1f + 0.10f * up[UP_SALVO]); }
        float SalvoCdNow() { return 15f * (1f - 0.10f * up[UP_SALVO]); }
        float GravDurationNow() { return 3.0f + 0.8f * up[UP_GRAV]; }
        float GravCdNow() { return 18f * (1f - 0.15f * up[UP_GRAV]); }
        float ShardRadiusNow() { return up[UP_SHARD] <= 0 ? 0f : 0.7f + 0.15f * (up[UP_SHARD] - 1); }
        float CritChanceNow() { return 0.08f * up[UP_CRIT]; }
        float RegenIntervalNow() { return up[UP_REGEN] <= 0 ? 0f : 30f - 8f * (up[UP_REGEN] - 1); }
        float RageMultNow() { return rageTimer > 0f ? 2f : 1f; }
        float SuperMultNow() { return superTimer > 0f ? 2f : 1f; }

        // ================================================================ XP и прокачка

        void AddXp(int n)
        {
            xp += n;
            while (xp >= XpNeedFor(level))
            {
                xp -= XpNeedFor(level);
                level++;
                pendingLevelUps++;
            }
        }

        void BeginLevelUp()
        {
            List<int> pool = new List<int>();
            for (int i = 0; i < UP_COUNT; i++) if (up[i] < UP_MAX[i]) pool.Add(i);
            for (int i = pool.Count - 1; i >= 1; i--)
            {
                int j = RInt(i + 1);
                int t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            levelupCount = Mathf.Min(3, pool.Count);
            for (int i = 0; i < 3; i++) levelupChoice[i] = i < levelupCount ? pool[i] : -1;
            if (levelupCount == 0)
            {
                pendingLevelUps = 0;
                return;
            }
            state = ST_LEVELUP;
            stateTime = 0f;
            blockPointer = pHeld;
            audio.Play("levelup", 0.7f);
        }

        void ChooseUpgrade(int slot)
        {
            int id = levelupChoice[slot];
            if (id < 0) return;
            up[id]++;
            if (id == UP_SHIELD) shields = Mathf.Min(MaxShieldsNow(), shields + 1);
            else if (id == UP_REGEN) regenTimer = 0f;
            pendingLevelUps--;
            audio.Play("shield", 0.85f);
            SpawnBurst(orbX, orbY, UP_COLOR[id], 26, 3.6f, 0.7f, true);
            AddText(UP_NAME[id] + " УР." + up[id], orbX, orbY + 0.9f, UP_COLOR[id], 40, 1.1f);
            if (pendingLevelUps > 0)
            {
                BeginLevelUp();
            }
            else
            {
                state = ST_PLAYING;
                blockPointer = true;
                lastTapTime = -10f;
                comboPop = 1f;
            }
        }

        // ================================================================ сбор и урон

        void CollectCharge(Entity e)
        {
            float px = e.x;
            float py = e.y;
            entities.Remove(e);
            combo++;
            if (combo > maxCombo) maxCombo = combo;
            int tier = 1 + Mathf.Min(COMBO_TIERS_MAX, combo / 5);
            float pts = 10f * tier * RageMultNow() * SuperMultNow();
            bool crit = false;
            float cc = CritChanceNow();
            if (cc > 0f && RFloat() < cc) { pts *= 2f; crit = true; }
            int ptsInt = (int)pts;
            score += ptsInt;
            comboTimer = COMBO_MAX;
            coresCollected++;
            if (superTimer <= 0f)
            {
                energy = Mathf.Min(100f, energy + (tier >= 3 ? 8f : 7f) * EnergyMultNow());
            }
            AddXp(tier >= 4 ? 2 : 1);
            comboPop = 1f;
            int clipIdx = Mathf.Clamp(combo - 1, 0, 11);
            audio.Play("pickup" + clipIdx, 0.85f);
            SpawnBurst(px, py, curMote, 9, 2.4f, 0.45f, false);
            Color col = crit ? UP_COLOR[UP_CRIT] : (tier >= 3 ? curAccent : curMote);
            AddText(crit ? "+" + ptsInt + " КРИТ" : "+" + ptsInt, px, py + 0.15f, col, (crit || tier >= 3) ? 40 : 34, 0.85f);
            if (energy >= 100f && superTimer <= 0f) StartSuper();
        }

        void CollectRing(Entity e)
        {
            int rt = e.ringType;
            float px = e.x;
            float py = e.y;
            entities.Remove(e);
            Color col = RING_COLOR[rt];
            string label = "";
            if (rt == RING_SHIELD) { shields = Mathf.Min(MaxShieldsNow(), shields + 1); label = "+1 ЩИТ"; }
            else if (rt == RING_TIME) { slowTimer = 4.5f; label = "ЗАМЕДЛЕНИЕ"; }
            else if (rt == RING_MAGNET) { magnetTimer = 8f; label = "МАГНИТ"; }
            else if (rt == RING_RAGE) { rageTimer = 7f; label = "ЯРОСТЬ ×2"; }
            else if (rt == RING_ENERGY)
            {
                energy = Mathf.Min(100f, energy + 35f);
                label = "+35 ЗАРЯД";
                if (energy >= 100f && superTimer <= 0f) StartSuper();
            }
            else { pulseCooldown = 0f; gravCooldown = 0f; salvoCooldown = 0f; label = "ПЕРЕЗАРЯДКА"; }
            score += 20;
            AddXp(1);
            comboPop = 1f;
            audio.Play("ring", 0.9f);
            SpawnBurst(px, py, col, 22, 3.2f, 0.7f, true);
            AddText(label, px, py + 0.3f, col, 42, 1.1f);
        }

        void StartSuper()
        {
            superTimer = SuperMaxNow();
            energy = 0f;
            pulseCooldown = 0f;
            gunFireTimer = 0.12f;
            announceText = "ГИПЕРЗВУК!";
            announceSub = "ТАРАН ×2 • ПУШКИ ОТКРЫТЫ";
            announceTimer = 1.8f;
            comboPop = 1f;
            shake = Mathf.Max(shake, 0.3f);
            audio.Play("over", 0.9f);
            SpawnBurst(orbX, orbY, curAccent, 34, 5f, 0.7f, true);
            SpawnBurst(orbX, orbY, curOrb, 18, 2.5f, 0.5f, false);
        }

        void ActivateGravity()
        {
            if (state != ST_PLAYING || gravCooldown > 0f) return;
            gravTimer = GravDurationNow();
            gravCooldown = GravCdNow();
            audio.Play("gravity", 0.85f);
            SpawnBurst(orbX, orbY, RING_COLOR[RING_MAGNET], 18, 3.0f, 0.6f, false);
            AddText("ПРИТЯЖЕНИЕ!", orbX, orbY + 0.9f, RING_COLOR[RING_MAGNET], 40, 0.9f);
            shake = Mathf.Max(shake, 0.15f);
        }

        void ActivateSalvo()
        {
            if (state != ST_PLAYING || salvoCooldown > 0f) return;
            salvoCooldown = SalvoCdNow();
            salvoAnim = 0f;
            salvoCx = orbX;
            salvoCy = orbY;
            salvoR = SalvoRadiusNow();
            gunVis = Mathf.Max(gunVis, 0.3f);
            FireSalvoRockets();
            int killed = AoeDamage(salvoCx, salvoCy, salvoR, 2, 20, true);
            shake = Mathf.Max(shake, 0.5f);
            audio.Play("salvo", 0.85f);
            SpawnBurst(salvoCx, salvoCy, curAccent, 26, 5.5f, 0.75f, true);
            AddText(killed > 0 ? "ЗАЛП! ЦЕЛЕЙ: " + killed : "ЗАЛП!", salvoCx, salvoCy + 1.0f, curAccent, 44, 1.0f);
            comboPop = 1f;
        }

        void TryPulse()
        {
            if (state != ST_PLAYING || pulseCooldown > 0f || hitStop > 0f) return;
            pulseCooldown = PulseCdNow();
            pulseAnim = 0f;
            pulseCx = orbX;
            pulseCy = orbY;
            pulseR = PulseRadiusNow();
            shake = Mathf.Max(shake, 0.30f);
            audio.Play("dash", 0.9f);
            int killed = AoeDamage(pulseCx, pulseCy, pulseR, PulseDmgNow(), 15, true);
            if (killed > 0)
            {
                AddText("ВСПЫШКА! +" + killed, orbX, orbY + 0.9f, curAccent, 44, 1.0f);
                comboPop = 1f;
            }
            else
            {
                AddText("Вспышка", orbX, orbY + 0.8f, curAccent, 32, 0.7f);
            }
        }

        int AoeDamage(float cx, float cy, float radius, int dmg, int basePts, bool allowShards)
        {
            int killed = 0;
            int i = entities.Count - 1;
            while (i >= 0)
            {
                if (i < entities.Count)
                {
                    Entity e = entities[i];
                    float dx = e.x - cx;
                    float dy = e.y - cy;
                    if (Hypot(dx, dy) <= radius + e.radius)
                    {
                        if (e.kind == K_BULLET)
                        {
                            SpawnBurst(e.x, e.y, DroneColor(e.dtype), 5, 1.8f, 0.4f, false);
                            entities.RemoveAt(i);
                        }
                        else if (e.kind == K_DRONE && !IsCloaked(e) && !(IsBossDtype(e.dtype) && !allowShards))
                        {
                            e.hp -= dmg;
                            if (e.hp <= 0)
                            {
                                KillDrone(e, basePts, allowShards);
                                killed++;
                            }
                            else
                            {
                                e.hitFlash = 1f;
                                if (IsBossDtype(e.dtype))
                                {
                                    SpawnBurst(e.x, e.y, DroneColor(e.dtype), 10, 2.4f, 0.5f, true);
                                    audio.Play("hit", 0.5f);
                                }
                                else
                                {
                                    SpawnBurst(e.x, e.y, curAccent, 8, 2.0f, 0.4f, false);
                                }
                            }
                        }
                    }
                }
                i--;
            }
            return killed;
        }

        int KillDrone(Entity e, int basePts, bool allowShards)
        {
            float ex = e.x;
            float ey = e.y;
            int dtype = e.dtype;
            entities.Remove(e);
            bool boss = IsBossDtype(dtype);
            SpawnBoom(ex, ey, boss ? 2.6f : 0.95f);
            if (boss)
            {
                for (int k = 0; k < 4; k++)
                    SpawnBoom(ex + RR(-1.1f, 1.1f), ey + RR(-1.1f, 1.1f), RR(0.9f, 1.5f), 0.10f + k * 0.13f);
            }
            float mult = RageMultNow() * SuperMultNow();
            int pts = (int)(basePts * mult);
            if (boss)
            {
                pts = (int)(400 * mult);
                energy = Mathf.Min(100f, energy + 40f * EnergyMultNow());
                announceText = DR_NAME[dtype] + " ПОВЕРЖЕН!";
                announceSub = "+" + pts;
                announceTimer = 2.0f;
                shake = Mathf.Max(shake, 1.0f);
                hitStop = 0.09f;
                audio.Play("bossdeath", 0.95f);
                SpawnBurst(ex, ey, DroneColor(dtype), 36, 6.5f, 0.75f, true);
                SpawnBurst(ex, ey, Color.white, 14, 4f, 0.45f, false);
                SpawnRing();
                if (energy >= 100f && superTimer <= 0f) StartSuper();
            }
            else
            {
                Color acc = LerpColor(DroneColor(dtype), Color.white, 0.55f);
                SpawnBurst(ex, ey, DroneColor(dtype), 8, 3.0f, 0.40f, true);
                SpawnBurst(ex, ey, acc, 5, 2.2f, 0.30f, false);
                AddText("+" + pts, ex, ey + 0.3f, acc, 34, 0.8f);
            }
            score += pts;
            AddXp(boss ? 6 : (IsHeavyDtype(dtype) ? 2 : 1));
            if (boss) AddRankPoints(RANK_BOSS_POINTS);
            else if (IsHeavyDtype(dtype)) AddRankPoints(RANK_HEAVY_POINTS);
            dronesCleared++;
            comboPop = 1f;
            float sr = ShardRadiusNow();
            if (allowShards && sr > 0f && !boss) AoeDamage(ex, ey, sr, 1, 10, false);
            return pts;
        }

        void HurtPlayer(float hx, float hy, Color col)
        {
            if (invuln > 0f || state != ST_PLAYING || superTimer > 0f) return;
            shields--;
            dirHits++;
            dirClean = 0f;
            combo = 0;
            comboTimer = 0f;
            invuln = 1.8f;
            shake = Mathf.Max(shake, 0.6f);
            hitStop = 0.07f;
            audio.Play("hit", 0.95f);
            Vibrate();
            SpawnBoom(hx, hy, 0.85f);
            SpawnBurst(hx, hy, col, 14, 3.8f, 0.45f, true);
            SpawnBurst(orbX, orbY, curOrb, 8, 2.2f, 0.35f, false);
            AddText("-1 ЩИТ", orbX, orbY + 0.7f, RING_COLOR[RING_RAGE], 36, 0.9f);
            if (shields <= 0) GameOver();
        }

        void HitPlayer(Entity e)
        {
            if (invuln > 0f || state != ST_PLAYING || superTimer > 0f) return;
            float hx = e.x;
            float hy = e.y;
            Color col = DroneColor(e.dtype);
            if (e.hp > 1)
            {
                e.hp -= 1;
                e.hitFlash = 1f;
                float dx = e.x - orbX;
                float dy = e.y - orbY;
                float dl = Hypot(dx, dy) + 0.001f;
                e.x += dx / dl * 0.3f;
                e.y += dy / dl * 0.3f;
                e.vx = dx / dl * 1.5f;
                e.vy = dy / dl * 1.5f;
            }
            else
            {
                entities.Remove(e);
                SpawnBoom(hx, hy, 0.9f);
                SpawnBurst(hx, hy, col, 10, 3.4f, 0.4f, true);
            }
            HurtPlayer(hx, hy, col);
        }

        // ================================================================ частицы и тексты
        // (взрывы — в OreshnikFx.cs: спрайт-лист 4×3, 12 кадров)

        void SpawnBurst(float x, float y, Color col, int count, float speed, float size, bool sparks)
        {
            for (int i = 0; i < count; i++)
            {
                Particle p = null;
                for (int q = 0; q < particles.Count; q++)
                {
                    if (!particles[q].active) { p = particles[q]; break; }
                }
                if (p == null)
                {
                    if (particles.Count >= 260) return;
                    p = new Particle();
                    particles.Add(p);
                }
                float ang = RR(0f, 6.2831853f);
                float sp = speed * RR(0.25f, 1f);
                p.active = true;
                p.spark = sparks && (i % 3 == 0);
                p.x = x + RR(-0.08f, 0.08f);
                p.y = y + RR(-0.08f, 0.08f);
                p.vx = Mathf.Cos(ang) * sp;
                p.vy = Mathf.Sin(ang) * sp;
                p.maxLife = RR(0.35f, 0.85f);
                p.life = p.maxLife;
                p.size = size * RR(0.55f, 1.35f);
                p.rot = RR(0f, 360f);
                p.rotSpeed = RR(-220f, 220f);
                p.drag = 2.4f;
                p.col = WithA(col, RR(165f, 255f) / 255f);
            }
        }

        void UpdateParticles(float dt)
        {
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                if (!p.active) continue;
                p.life -= dt;
                if (p.life <= 0f) { p.active = false; continue; }
                float damp = 1f / (1f + p.drag * dt);
                p.vx *= damp;
                p.vy *= damp;
                p.x += p.vx * dt;
                p.y += p.vy * dt;
                p.rot += p.rotSpeed * dt;
                p.size *= 1f - 0.35f * dt;
            }
            UpdateBooms(dt);
        }

        void AddText(string text, float x, float y, Color col, int size, float life)
        {
            if (texts.Count >= 30) texts.RemoveAt(0);
            FloatText t = new FloatText();
            t.text = text;
            t.x = x;
            t.y = y;
            t.col = col;
            t.size = size;
            t.life = life;
            t.maxLife = life;
            t.drift = RR(-14f, 14f);
            texts.Add(t);
        }

        void UpdateTexts(float dt)
        {
            int i = texts.Count - 1;
            while (i >= 0)
            {
                FloatText t = texts[i];
                t.life -= dt;
                if (t.life <= 0f) texts.RemoveAt(i);
                i--;
            }
        }

        // ================================================================ пушки героя

        const float GUN_LOCAL_Y = -40f;

        Vector2 GunMuzzleWorld(int side)
        {
            float lx = side * (40f + 12f * gunVis);
            float ly = GUN_LOCAL_Y;
            float rad = heroAngle * 3.14159265f / 180f;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            float ex = VxOf(orbX) + (lx * cs - ly * sn);
            float ey = VyOf(orbY) + (lx * sn + ly * cs);
            return new Vector2((ex - vw * 0.5f) / PXW, (960f - ey) / PXW);
        }

        Entity NearestDrone(float x, float y, float maxD, bool skipCloaked)
        {
            Entity best = null;
            float bestD = maxD;
            for (int i = 0; i < entities.Count; i++)
            {
                Entity e = entities[i];
                if (e.kind != K_DRONE) continue;
                if (skipCloaked && IsCloaked(e)) continue;
                float d = Hypot(e.x - x, e.y - y);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        void SpawnHeroRocket(float x, float y, float dx, float dy)
        {
            Entity e = new Entity();
            e.kind = K_ROCKET;
            e.x = x; e.y = y;
            float l = Hypot(dx, dy);
            float sp = 8.5f;
            e.vx = (l > 0.001f ? dx / l : 0f) * sp;
            e.vy = (l > 0.001f ? dy / l : 1f) * sp;
            e.radius = 0.16f;
            e.life = 1.7f;
            e.age = 0f;
            e.alpha = 0f;
            e.rot = Mathf.Atan2(e.vx, e.vy) * 180f / Mathf.PI;
            entities.Add(e);
        }

        void FireHeroRockets()
        {
            float noseRad = heroAngle * 3.14159265f / 180f;
            int[] sides = { -1, 1 };
            for (int s = 0; s < 2; s++)
            {
                int side = sides[s];
                Vector2 m = GunMuzzleWorld(side);
                Entity t = NearestDrone(m.x, m.y, 5.5f, true);
                float dx, dy;
                if (t != null)
                {
                    dx = t.x - m.x;
                    dy = t.y - m.y;
                }
                else
                {
                    dx = Mathf.Sin(noseRad + side * 0.28f);
                    dy = Mathf.Cos(noseRad + side * 0.28f);
                }
                SpawnHeroRocket(m.x, m.y, dx, dy);
                if (side < 0) gunFlashL = 1f; else gunFlashR = 1f;
                SpawnBurst(m.x, m.y, LerpColor(curAccent, Color.white, 0.4f), 5, 2.0f, 0.32f, false);
            }
        }

        void FireSalvoRockets()
        {
            int n = 4 + up[UP_SALVO];
            float noseRad = heroAngle * 3.14159265f / 180f;
            int[] sides = { -1, 1 };
            for (int s = 0; s < 2; s++)
            {
                int side = sides[s];
                Vector2 m = GunMuzzleWorld(side);
                for (int k = 0; k < n; k++)
                {
                    float spread = n == 1 ? 0f : ((float)k / (n - 1) - 0.5f) * 2.0f;
                    float ang = noseRad + spread + side * 0.22f;
                    SpawnHeroRocket(m.x, m.y, Mathf.Sin(ang), Mathf.Cos(ang));
                }
                if (side < 0) gunFlashL = 1f; else gunFlashR = 1f;
                SpawnBurst(m.x, m.y, LerpColor(curAccent, Color.white, 0.4f), 8, 2.6f, 0.4f, true);
            }
        }
    }
}
