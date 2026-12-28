using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ ИИ: директор забега, композитор волн, мозги дронов

        const float DIR_MIN = 0.78f;
        const float DIR_MAX = 1.28f;
        const float DIR_WINDOW = 12f;
        const int PATTERN_CD = 2;
        const int PATTERN_MAX = 32;

        static readonly int[][] PATTERNS = {
            new[] { DR_STRIZH, DR_STRIZH },
            new[] { DR_STRIZH, DR_SHERSHEN },
            new[] { DR_SHERSHEN, DR_STRIZH, DR_STRIZH },
            new[] { DR_KORSHUN, DR_STRIZH },
            new[] { DR_STRIZH, DR_KORSHUN, DR_SHERSHEN },
            new[] { DR_DROTIK, DR_STRIZH },
            new[] { DR_DROTIK, DR_DROTIK },
            new[] { DR_GRACH, DR_STRIZH },
            new[] { DR_ZUBR, DR_STRIZH, DR_STRIZH },
            new[] { DR_ZUBR, DR_KORSHUN },
            new[] { DR_PRIZRAK, DR_STRIZH },
            new[] { DR_PRIZRAK, DR_KORSHUN },
            new[] { DR_OVOD, DR_STRIZH },
            new[] { DR_OVOD, DR_OVOD },
            new[] { DR_OVOD, DR_SHERSHEN },
            new[] { DR_PLANER, DR_STRIZH },
            new[] { DR_PLANER, DR_PLANER },
            new[] { DR_PLANER, DR_OVOD },
            // связки с новыми врагами (2.3)
            new[] { DR_VEYER, DR_ZUBR },
            new[] { DR_VEYER, DR_STRIZH, DR_STRIZH },
            new[] { DR_VEYER, DR_MIMIK },
            new[] { DR_PILA, DR_MIMIK },
            new[] { DR_PILA, DR_DROTIK },
            new[] { DR_PILA, DR_PLANER },
            new[] { DR_MIMIK, DR_OVOD },
            new[] { DR_MIMIK, DR_MIMIK },
            new[] { DR_GROZA, DR_KORSHUN },
            new[] { DR_GROZA, DR_GRACH }
        };

        bool PatternAvailable(int wave, int[] p)
        {
            for (int i = 0; i < p.Length; i++)
            {
                int d = p[i];
                if (d == DR_ZBALO || IsBossDtype(d)) return false;
                if (wave < DR_UNLOCK_WAVE[d]) return false;
            }
            return true;
        }

        void DirectorReset()
        {
            dirPressure = 1f;
            dirWindowT = 0f;
            dirHits = 0;
            dirClean = 0f;
            wavePlan.Clear();
            patternLast = -1;
            for (int i = 0; i < patternCd.Length; i++) patternCd[i] = 0;
        }

        void DirectorUpdate(float dt)
        {
            dirWindowT += dt;
            dirClean += dt;
            if (dirWindowT >= DIR_WINDOW)
            {
                float target;
                if (dirHits >= 3) target = 0.80f;
                else if (dirHits == 2) target = 0.90f;
                else if (dirHits == 1) target = 1.00f;
                else if (dirClean >= 30f) target = 1.24f;
                else target = 1.10f;
                dirPressure += (target - dirPressure) * 0.5f;
                if (dirPressure < DIR_MIN) dirPressure = DIR_MIN;
                if (dirPressure > DIR_MAX) dirPressure = DIR_MAX;
                dirHits = 0;
                dirWindowT = 0f;
            }
        }

        int PickPattern()
        {
            int[] weights = new int[PATTERNS.Length];
            int total = 0;
            for (int i = 0; i < PATTERNS.Length; i++)
            {
                if (!PatternAvailable(wave, PATTERNS[i])) continue;
                if (i == patternLast) continue;
                if (i < patternCd.Length && patternCd[i] > 0) continue;
                int w = 3;
                if (PATTERNS[i].Length >= 3) w += 1;
                weights[i] = w;
                total += w;
            }
            if (total <= 0) return -1;
            int r = RInt(total);
            for (int i = 0; i < PATTERNS.Length; i++)
            {
                if (weights[i] <= 0) continue;
                r -= weights[i];
                if (r < 0) return i;
            }
            return -1;
        }

        int NextWaveDroneType()
        {
            if (wavePlan.Count == 0)
            {
                int p = PickPattern();
                if (p >= 0)
                {
                    int[] pat = PATTERNS[p];
                    for (int i = 0; i < pat.Length; i++) wavePlan.Add(pat[i]);
                    patternLast = p;
                    patternCd[p] = PATTERN_CD;
                }
                else
                {
                    wavePlan.Add(PickDroneType());
                }
            }
            int res = wavePlan[0];
            wavePlan.RemoveAt(0);
            return res;
        }

        void OnWaveChanged()
        {
            wavePlan.Clear();
            for (int i = 0; i < patternCd.Length; i++) if (patternCd[i] > 0) patternCd[i]--;
        }

        // Общий догон с расталкиванием соседей
        void ChaseDroneTo(Entity e, float dt, float tx, float ty, float speed, float acc, float wobble, float wobFreq)
        {
            float dx = tx - e.x;
            float dy = ty - e.y;
            float d = Hypot(dx, dy);
            float ux = d > 0.001f ? dx / d : 0f;
            float uy = d > 0.001f ? dy / d : 0f;
            float wob = Mathf.Sin(e.age * wobFreq + e.phase) * wobble;
            float wx = ux * speed - uy * wob;
            float wy = uy * speed + ux * wob;

            float sx = 0f, sy = 0f;
            for (int i = 0; i < entities.Count; i++)
            {
                Entity o = entities[i];
                if (o == e || o.kind != K_DRONE) continue;
                float ox = e.x - o.x;
                float oy = e.y - o.y;
                float od = Hypot(ox, oy);
                float minD = (e.radius + o.radius) * 1.8f;
                if (od > 0.001f && od < minD)
                {
                    float k = (minD - od) / minD;
                    sx += ox / od * k;
                    sy += oy / od * k;
                }
            }
            wx += sx * speed * 1.6f;
            wy += sy * speed * 1.6f;

            float step = acc * dt;
            float mx = wx - e.vx;
            float my = wy - e.vy;
            float ml = Hypot(mx, my);
            if (ml <= step || ml < 0.0001f) { e.vx = wx; e.vy = wy; }
            else { e.vx += mx / ml * step; e.vy += my / ml * step; }
            e.x += e.vx * dt;
            e.y += e.vy * dt;
        }

        void ChaseDrone(Entity e, float dt, float speed, float acc, float wobble, float wobFreq)
        {
            ChaseDroneTo(e, dt, orbX, orbY, speed, acc, wobble, wobFreq);
        }

        // Крылатый догон: идём к точке на кольце вокруг игрока со своей стороны
        void ChaseDroneWing(Entity e, float dt, float speed, float acc, float wobble, float wobFreq, float wingR)
        {
            float px = orbX + Mathf.Cos(e.wing) * wingR;
            float py = orbY + Mathf.Sin(e.wing) * wingR;
            float tx = orbX;
            float ty = orbY;
            if (Hypot(e.x - px, e.y - py) > 0.50f) { tx = px; ty = py; }
            ChaseDroneTo(e, dt, tx, ty, speed, acc, wobble, wobFreq);
        }

        void AssignWing(Entity e)
        {
            int t = e.dtype;
            if (t == DR_STRIZH || t == DR_SHERSHEN || t == DR_ZUBR || t == DR_OVOD ||
                t == DR_VEYER || t == DR_MIMIK || t == DR_GROZA)
            {
                float a0 = Mathf.Atan2(e.y - orbY, e.x - orbX);
                float side = RBool() ? 1f : -1f;
                e.wing = a0 + side * RR(0.45f, 1.0f);
            }
        }
    }
}
