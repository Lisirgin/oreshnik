using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        static Color Darken(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }
        static Color Lighten(Color c, float k) { return new Color(c.r + (1f - c.r) * k, c.g + (1f - c.g) * k, c.b + (1f - c.b) * k, 1f); }

        static void TriUp(float cx, float cy, float size, Color c)
        {
            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(180f, new Vector2(cx, cy));
            Draw.Tri(cx, cy, size, c);
            GUI.matrix = m;
        }

        // ---- спрайты героя/дронов: Assets/Resources/sprites/*.bytes (генератор OreshnikArtGen) ----
        static readonly Texture2D[] _droneSpr = new Texture2D[DR_COUNT];
        static readonly bool[] _droneSprTried = new bool[DR_COUNT];
        static readonly Texture2D[] _heroSprN = new Texture2D[5];
        static readonly Texture2D[] _heroSprS = new Texture2D[5];
        static readonly Texture2D[] _flameSpr = new Texture2D[5];
        static readonly Texture2D[] _flameSprS = new Texture2D[5]; // гиперзвуковое пламя (плазма)
        static readonly bool[] _heroSprTried = new bool[5];

        static Texture2D LoadSpriteTex(string name)
        {
            TextAsset ta = Resources.Load<TextAsset>("sprites/" + name);
            if (ta == null || ta.bytes == null || ta.bytes.Length == 0) return null;
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t.LoadImage(ta.bytes, false))
            {
                Object.Destroy(t);
                return null;
            }
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        Texture2D DroneSprite(int type)
        {
            if (type < 0 || type >= DR_COUNT) return null;
            if (!_droneSprTried[type])
            {
                _droneSprTried[type] = true;
                _droneSpr[type] = LoadSpriteTex("drone_" + type.ToString("00"));
            }
            return _droneSpr[type];
        }

        void EnsureHeroSprites(int idx)
        {
            idx = ((idx % 5) + 5) % 5;
            if (_heroSprTried[idx]) return;
            _heroSprTried[idx] = true;
            _heroSprN[idx] = LoadSpriteTex("hero_" + idx);
            _heroSprS[idx] = LoadSpriteTex("hero_" + idx + "_sup");
            _flameSpr[idx] = LoadSpriteTex("flame_" + idx);
            _flameSprS[idx] = LoadSpriteTex("flame_s" + idx);
        }

        // фоновая туманность (референс bg5) и спрайт-лист взрывов 4×3
        static Texture2D _nebulaTex;
        static bool _nebulaTried;
        static Texture2D _boomSheetTex;
        static bool _boomTried;

        Texture2D NebulaTex()
        {
            if (!_nebulaTried) { _nebulaTried = true; _nebulaTex = LoadSpriteTex("nebula"); }
            return _nebulaTex;
        }

        Texture2D ExplosionSheet()
        {
            if (!_boomTried) { _boomTried = true; _boomSheetTex = LoadSpriteTex("explosion_sheet"); }
            return _boomSheetTex;
        }

        // ================================================================ РАКЕТА-ГЕРОЙ
        void DrawHeroRocket(float cx, float cy, float angleDeg, float sc, Color body, Color glow, float flame, float time, bool blink, float guns = 0f, float gunFlash = 0f, bool hyper = false)
        {
            float mul = blink ? 0.35f : 1f;

            // ---- спрайтовый вариант (векторный арт из Resources/sprites) ----
            int ti = ((curThemeIdx % 5) + 5) % 5;
            EnsureHeroSprites(ti);
            Texture2D heroSpr = (guns > 0.5f || hyper) ? _heroSprS[ti] : _heroSprN[ti];
            if (heroSpr != null)
            {
                Matrix4x4 ms = GUI.matrix;
                Draw.RotateAround(angleDeg, new Vector2(cx, cy));

                float fls = Mathf.Clamp01(flame);
                if (fls > 0.02f)
                {
                    if (hyper)
                    {
                        // гиперзвук: длинное голубое плазменное пламя, быстрое дрожание и боковое мерцание
                        Texture2D ftH = _flameSprS[ti];
                        float flickH = 0.78f + 0.22f * Mathf.Sin(time * 37f);
                        float lenH = (54f + 86f * fls) * flickH;
                        float wob = Mathf.Sin(time * 52f) * 3.2f * sc;
                        if (ftH != null)
                        {
                            Draw.Soft(cx, cy + (64f + lenH * 0.40f) * sc, (30f + lenH * 0.34f) * sc, WithA(Hex(0x5FC8FF), 0.42f * mul));
                            Draw.Blit(cx - 24f * sc + wob, cy + 60f * sc, 48f * sc, lenH * sc, ftH, new Color(1f, 1f, 1f, mul));
                            Draw.Blit(cx - 16f * sc - wob, cy + 62f * sc, 32f * sc, lenH * 0.80f * sc, ftH, new Color(1f, 1f, 1f, 0.55f * mul));
                        }
                        else
                        {
                            Draw.Soft(cx, cy + (62f + lenH * 0.45f) * sc, 30f * sc + lenH * 0.35f, WithA(Hex(0x5FC8FF), 0.5f * mul));
                            Draw.Tri(cx, cy + (62f + lenH * 0.42f) * sc, (32f + lenH * 0.55f) * sc, WithA(Hex(0x7FE0FF), 0.9f * mul));
                            Draw.Tri(cx, cy + (62f + lenH * 0.26f) * sc, (18f + lenH * 0.3f) * sc, WithA(Color.white, 0.92f * mul));
                        }
                    }
                    else
                    {
                        float flick = 0.85f + 0.15f * Mathf.Sin(time * 23f);
                        float len = (34f + 70f * fls) * flick;
                        Texture2D ft = _flameSpr[ti];
                        if (ft != null)
                        {
                            Draw.Blit(cx - 20f * sc, cy + 62f * sc, 40f * sc, len * sc, ft, new Color(1f, 1f, 1f, mul));
                        }
                        else
                        {
                            Draw.Soft(cx, cy + (62f + len * 0.45f) * sc, 26f * sc + len * 0.35f, WithA(glow, 0.45f * mul));
                            Draw.Tri(cx, cy + (62f + len * 0.42f) * sc, (30f + len * 0.55f) * sc, WithA(Hex(0xFFC84A), 0.85f * mul));
                            Draw.Tri(cx, cy + (62f + len * 0.26f) * sc, (18f + len * 0.3f) * sc, WithA(Color.white, 0.9f * mul));
                        }
                    }
                }

                // холст героя: x[-64..64], y[-92..92] (2x)
                Draw.Blit(cx - 64f * sc, cy - 92f * sc, 128f * sc, 184f * sc, heroSpr, new Color(1f, 1f, 1f, mul));

                // динамическая вспышка выстрела у дул
                float gvS = Mathf.Clamp01(guns);
                float gfS = Mathf.Clamp01(gunFlash);
                if (gvS > 0.01f && gfS > 0.01f)
                {
                    float gxS = 40f + 12f * gvS;
                    float frS = 9f + 16f * gfS;
                    for (int siS = 0; siS < 2; siS++)
                    {
                        float sdS = siS == 0 ? -1f : 1f;
                        Draw.Soft(cx + sdS * gxS * sc, cy - 43f * sc, frS * 1.6f * sc, WithA(Lighten(glow, 0.5f), 0.55f * gfS * mul));
                        Draw.Circle(cx + sdS * gxS * sc, cy - 43f * sc, frS * 0.5f * sc, WithA(Color.white, 0.9f * gfS * mul));
                    }
                }

                GUI.matrix = ms;
                return;
            }

            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(angleDeg, new Vector2(cx, cy));

            float fl = Mathf.Clamp01(flame);
            if (fl > 0.02f)
            {
                float flick = 0.85f + 0.15f * Mathf.Sin(time * 23f);
                float len = (34f + 70f * fl) * flick;
                Draw.Soft(cx, cy + (62f + len * 0.45f) * sc, 26f * sc + len * 0.35f, WithA(glow, 0.45f * mul));
                Draw.Tri(cx, cy + (62f + len * 0.42f) * sc, (30f + len * 0.55f) * sc, WithA(Hex(0xFFC84A), 0.85f * mul));
                Draw.Tri(cx, cy + (62f + len * 0.26f) * sc, (18f + len * 0.3f) * sc, WithA(Color.white, 0.9f * mul));
            }

            // стабилизаторы
            Color finCol = WithA(Darken(glow, 0.6f), mul);
            Draw.Line(cx - 18f * sc, cy + 26f * sc, cx - 40f * sc, cy + 78f * sc, 9f * sc, finCol);
            Draw.Line(cx + 18f * sc, cy + 26f * sc, cx + 40f * sc, cy + 78f * sc, 9f * sc, finCol);

            // сопло
            Draw.Rect(cx - 13f * sc, cy + 58f * sc, cx + 13f * sc, cy + 70f * sc, WithA(Darken(glow, 0.45f), mul));

            // корпус
            Color bodyCol = WithA(body, mul);
            Draw.Circle(cx, cy - 36f * sc, 22f * sc, bodyCol);
            Draw.Rect(cx - 22f * sc, cy - 36f * sc, cx + 22f * sc, cy + 44f * sc, bodyCol);
            Draw.Circle(cx, cy + 44f * sc, 21f * sc, bodyCol);

            // нос
            TriUp(cx, cy - 68f * sc, 46f * sc, WithA(glow, 0.9f * mul));

            // полосы
            Draw.Rect(cx - 22f * sc, cy - 22f * sc, cx + 22f * sc, cy - 10f * sc, WithA(glow, 0.85f * mul));
            Draw.Rect(cx - 22f * sc, cy + 8f * sc, cx + 22f * sc, cy + 16f * sc, WithA(Darken(glow, 0.5f), 0.8f * mul));

            // блик
            Draw.Rect(cx - 14f * sc, cy - 38f * sc, cx - 7f * sc, cy + 34f * sc, WithA(Color.white, 0.35f * mul));

            // выдвижные пушки
            float gv = Mathf.Clamp01(guns);
            if (gv > 0.01f)
            {
                float gx = 40f + 12f * gv;
                float gf = Mathf.Clamp01(gunFlash);
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    float sd = sideIdx == 0 ? -1f : 1f;
                    Draw.Rect(cx + sd * 22f * sc, cy - 4f * sc, cx + sd * (gx - 4f) * sc, cy + 22f * sc, WithA(Darken(glow, 0.5f), mul));
                    Draw.Rect(cx + sd * (gx - 7f) * sc, cy - 34f * sc, cx + sd * (gx + 7f) * sc, cy + 22f * sc, WithA(Darken(glow, 0.35f), mul));
                    Draw.Rect(cx + sd * (gx - 9f) * sc, cy - 38f * sc, cx + sd * (gx + 9f) * sc, cy - 30f * sc, WithA(glow, 0.95f * mul));
                    if (gf > 0.01f)
                    {
                        float fr = 9f + 16f * gf;
                        Draw.Soft(cx + sd * gx * sc, cy - 43f * sc, fr * 1.6f * sc, WithA(Lighten(glow, 0.5f), 0.55f * gf * mul));
                        Draw.Circle(cx + sd * gx * sc, cy - 43f * sc, fr * 0.5f * sc, WithA(Color.white, 0.9f * gf * mul));
                    }
                }
            }

            // иллюминатор
            Draw.Circle(cx, cy + 34f * sc, 6.5f * sc, WithA(Lighten(glow, 0.5f), mul));
            Draw.Circle(cx, cy + 34f * sc, 3.2f * sc, WithA(Darken(glow, 0.4f), mul));

            GUI.matrix = m;
        }

        // ================================================================ ВИНТЫ ВРАГОВ И БОССОВ (анимация поверх спрайта)
        // Точки крепления: x (вправо), y (к носу), радиус винта — в долях радиуса R.
        // Координаты — в системе арта спрайта (+y — к носу).

        static readonly float[][] PROP_HUBS = {
            new float[] { 0f, -0.80f, 0.30f },                                                                    // 0 Стриж
            new float[] { 0f, -0.56f, 0.30f },                                                                    // 1 Шершень
            new float[] { 0f, 0f, 1.00f },                                                                        // 2 Коршун — несущий винт
            new float[] { -0.62f, -0.74f, 0.26f,  0.62f, -0.74f, 0.26f },                                        // 3 Грач
            new float[] { 0f, -0.80f, 0.28f },                                                                    // 4 Дротик
            new float[] { -0.82f, -0.08f, 0.30f,  0.82f, -0.08f, 0.30f },                                        // 5 Зубр
            new float[] { 0f, -0.64f, 0.26f },                                                                    // 6 Призрак
            new float[] { 0f, 0f, 0.50f },                                                                        // 7 Жало
            new float[] { -0.72f, -0.72f, 0.38f,  0.72f, -0.72f, 0.38f, -0.72f, 0.72f, 0.38f,  0.72f, 0.72f, 0.38f }, // 8 Овод — 4 ротора
            new float[] { 0f, -1.02f, 0.30f },                                                                    // 9 Планер
            new float[] { -0.72f, -0.52f, 0.30f,  0.72f, -0.52f, 0.30f },                                        // 10 Веер
            new float[] { 0f, 0f, 0.68f },                                                                        // 11 Пила
            new float[] { 0f, -0.98f, 0.28f },                                                                    // 12 Мимик
            new float[] { -0.45f, -0.76f, 0.28f,  0.45f, -0.76f, 0.28f },                                        // 13 Гроза
            new float[] { -0.55f, -0.38f, 0.44f,  0.55f, -0.38f, 0.44f,  0f, -0.40f, 0.32f },                    // 14 Буревестник
            new float[] { -0.62f, -0.62f, 0.30f,  0.62f, -0.62f, 0.30f, -0.62f, 0.62f, 0.30f,  0.62f, 0.62f, 0.30f }, // 15 Тайфун — 4
            new float[] { -0.72f, -0.42f, 0.36f,  0.72f, -0.42f, 0.36f, -0.72f, 0.42f, 0.36f,  0.72f, 0.42f, 0.36f }, // 16 Цеппелин — 4
            new float[] { 0f, -0.98f, 0.50f },                                                                    // 17 Зелёный
        };
        static readonly int[] PROP_BLADES = { 2, 2, 3, 2, 2, 2, 2, 2, 2, 2, 2, 4, 2, 2, 3, 4, 3, 3 };
        static readonly float[] PROP_SPIN = { 22f, 24f, 28f, 20f, 24f, 18f, 18f, 12f, 36f, 22f, 20f, 42f, 24f, 18f, 15f, 17f, 13f, 30f };

        void DrawDronePropellers(int type, float cx, float cy, float R, float angleDeg, Color color, float alpha, float time, float phase)
        {
            if (type < 0 || type >= PROP_HUBS.Length) return;
            float a = Mathf.Clamp01(alpha);
            if (a <= 0.01f) return;
            float[] hubs = PROP_HUBS[type];
            int blades = PROP_BLADES[type];
            float spinRate = PROP_SPIN[type];
            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(angleDeg, new Vector2(cx, cy));
            Color bladeCol = WithA(LerpColor(color, Color.white, 0.55f), 0.82f * a);
            Color blurCol = WithA(LerpColor(color, Color.white, 0.25f), 0.20f * a);
            Color ringCol = WithA(LerpColor(color, Color.white, 0.35f), 0.32f * a);
            Color hubCol = WithA(Darken(color, 0.5f), 0.95f * a);
            int count = hubs.Length / 3;
            for (int h = 0; h < count; h++)
            {
                float hx = cx + hubs[h * 3] * R;
                float hy = cy - hubs[h * 3 + 1] * R; // +y арта (к носу) — это вверх экрана
                float rad = hubs[h * 3 + 2] * R;
                float dir = ((h + type) % 2 == 0) ? 1f : -1f;
                float spin = time * spinRate * dir + phase * 0.7f + h * 1.37f + type * 0.91f;
                // размытый диск вращения
                Draw.Soft(hx, hy, rad * 1.18f, blurCol);
                Draw.StrokeCircle(hx, hy, rad * 0.86f, ringCol);
                for (int k = 0; k < blades; k++)
                {
                    float ang = spin + k * (Mathf.PI * 2f / blades);
                    float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                    Draw.Line(hx, hy, hx + dx * rad * 0.92f, hy + dy * rad * 0.92f, rad * 0.20f, bladeCol);
                    // лёгкий «смаз» — полупрозрачный след позади лопасти
                    float ang2 = ang - dir * 0.28f;
                    Draw.Line(hx, hy, hx + Mathf.Cos(ang2) * rad * 0.90f, hy + Mathf.Sin(ang2) * rad * 0.90f, rad * 0.12f, WithA(bladeCol, 0.35f * a));
                }
                Draw.Circle(hx, hy, rad * 0.17f, hubCol);
                Draw.Circle(hx, hy, rad * 0.07f, WithA(Color.white, 0.7f * a));
            }
            GUI.matrix = m;
        }

        // ================================================================ ДРОНЫ (18 типов: 0..13 — враги, 14..17 — боссы)
        // Нос аппарата смотрит вверх (-y) при rot = 0.
        void DrawDroneArt(int type, float cx, float cy, float R, float angleDeg, Color color, Color accent, float alpha, float time, float phase, float flash)
        {
            float a = Mathf.Clamp01(alpha);
            if (a <= 0.01f) return;

            // ---- спрайтовый вариант (канвас 3R x 3R, нос вверх) ----
            Texture2D spr = DroneSprite(type);
            if (spr != null)
            {
                float sz = 3f * R;
                Draw.ImageRect(spr, cx - sz * 0.5f, cy - sz * 0.5f, sz, sz, cx, cy, angleDeg, new Color(1f, 1f, 1f, a));
                DrawDronePropellers(type, cx, cy, R, angleDeg, color, a, time, phase);
                if (flash > 0.01f) Draw.StrokeCircle(cx, cy, R * 1.05f, WithA(Color.white, 0.55f * flash * a));
                return;
            }

            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(angleDeg, new Vector2(cx, cy));
            Color body = WithA(color, a);
            Color acc = WithA(accent, a);
            Color dark = WithA(Darken(color, 0.55f), a);
            Color white = WithA(Color.white, a);

            switch (type)
            {
                case DR_STRIZH: // 0 — скоростной перехватчик-дельта
                {
                    TriUp(cx, cy + R * 0.15f, R * 2.0f, body);
                    Draw.Line(cx, cy - R * 0.85f, cx - R * 0.98f, cy + R * 0.15f, R * 0.07f, acc);
                    Draw.Line(cx, cy - R * 0.85f, cx + R * 0.98f, cy + R * 0.15f, R * 0.07f, acc);
                    Draw.Diamond(cx, cy + R * 0.15f, R * 1.15f, dark);
                    Draw.Circle(cx, cy - R * 0.30f, R * 0.13f, white);
                    Draw.Circle(cx, cy + R * 0.78f, R * 0.12f, WithA(accent, 0.9f * a));
                    break;
                }
                case DR_SHERSHEN: // 1 — мини-оса с машущими крыльями
                {
                    float flap = 0.82f + 0.18f * Mathf.Sin(time * 22f + phase);
                    Draw.Line(cx - R * 0.18f, cy - R * 0.10f, cx - R * 1.22f, cy + R * 0.62f * flap, R * 0.32f, WithA(color, 0.85f * a));
                    Draw.Line(cx + R * 0.18f, cy - R * 0.10f, cx + R * 1.22f, cy + R * 0.62f * flap, R * 0.32f, WithA(color, 0.85f * a));
                    TriUp(cx, cy + R * 0.05f, R * 1.55f, body);
                    Draw.Circle(cx, cy - R * 0.50f, R * 0.16f, acc);
                    Draw.Circle(cx, cy - R * 0.50f, R * 0.07f, white);
                    break;
                }
                case DR_KORSHUN: // 2 — винтокрылый разведчик
                {
                    Matrix4x4 m1 = GUI.matrix;
                    Draw.RotateAround((time * 40f + phase * 57.29578f), new Vector2(cx, cy));
                    Draw.StrokeCircle(cx, cy, R * 1.18f, WithA(color, a));
                    GUI.matrix = m1;

                    Matrix4x4 m2 = GUI.matrix;
                    Draw.RotateAround((time * 7f + phase) * 57.29578f, new Vector2(cx, cy));
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * 2.094f;
                        Draw.Line(cx, cy, cx + Mathf.Cos(ang) * R * 0.92f, cy + Mathf.Sin(ang) * R * 0.92f, 3f, WithA(accent, 0.55f * a));
                    }
                    GUI.matrix = m2;

                    Draw.Circle(cx, cy, R * 0.42f, body);
                    Draw.StrokeCircle(cx, cy, R * 0.50f, acc);
                    Draw.Circle(cx, cy, R * 0.18f, white);
                    break;
                }
                case DR_GRACH: // 3 — тяжёлый двухбалочный носитель
                {
                    Draw.Rect(cx - R * 0.95f, cy - R * 0.12f, cx + R * 0.95f, cy + R * 0.24f, WithA(Darken(color, 0.65f), a));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float bx = cx + s * R * 0.62f;
                        Draw.Rect(bx - R * 0.10f, cy - R * 0.70f, bx + R * 0.10f, cy + R * 0.55f, body);
                        Draw.Rect(bx - R * 0.22f, cy + R * 0.15f, bx + R * 0.22f, cy + R * 0.62f, WithA(accent, 0.85f * a));
                    }
                    Draw.Rect(cx - R * 0.32f, cy - R * 0.88f, cx + R * 0.32f, cy + R * 0.40f, body);
                    TriUp(cx, cy - R * 0.40f, R * 0.80f, body);
                    float pulse = 0.8f + 0.2f * Mathf.Sin(time * 4f + phase);
                    Draw.Circle(cx, cy - R * 0.38f, R * 0.16f * pulse, acc);
                    Draw.Circle(cx, cy - R * 0.38f, R * 0.07f, white);
                    break;
                }
                case DR_DROTIK: // 4 — барражирующий боеприпас: веретено и Х-рули
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = (45f + k * 90f) * Mathf.Deg2Rad;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Draw.Line(cx + dx * R * 0.25f, cy + dy * R * 0.25f, cx + dx * R * 1.05f, cy + dy * R * 1.05f, R * 0.20f, WithA(Darken(color, 0.7f), a));
                    }
                    TriUp(cx, cy - R * 0.25f, R * 1.55f, body);
                    Draw.Tri(cx, cy + R * 0.32f, R * 1.15f, body);
                    Draw.Line(cx - R * 0.16f, cy - R * 0.10f, cx + R * 0.16f, cy - R * 0.10f, 2.5f, WithA(accent, 0.8f * a));
                    Draw.Line(cx - R * 0.16f, cy + R * 0.14f, cx + R * 0.16f, cy + R * 0.14f, 2.5f, WithA(accent, 0.8f * a));
                    Draw.Circle(cx, cy - R * 0.62f, R * 0.12f, white);
                    break;
                }
                case DR_ZUBR: // 5 — бронированный
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Draw.Diamond(cx + s * R * 0.78f, cy + R * 0.05f, R * 0.95f, WithA(Darken(color, 0.6f), a));
                        Draw.Diamond(cx + s * R * 0.78f, cy + R * 0.05f, R * 0.62f, WithA(accent, 0.7f * a));
                    }
                    Draw.Diamond(cx, cy, R * 1.55f, body);
                    Draw.StrokeCircle(cx, cy, R * 0.72f, acc);
                    Draw.Circle(cx, cy, R * 0.28f, acc);
                    Draw.Circle(cx, cy, R * 0.12f, white);
                    break;
                }
                case DR_PRIZRAK: // 6 — гранёный стелс-ромб
                {
                    float flick = 0.55f + 0.45f * Mathf.Sin(time * 9f + phase);
                    Draw.Diamond(cx, cy, R * 1.85f, WithA(color, 0.32f * a));
                    Draw.Line(cx, cy - R * 1.05f, cx + R * 0.72f, cy - R * 0.10f, 2.5f, WithA(accent, (0.55f + 0.45f * flick) * a));
                    Draw.Line(cx + R * 0.72f, cy - R * 0.10f, cx + R * 0.45f, cy + R * 0.85f, 2.5f, WithA(accent, (0.55f + 0.45f * flick) * a));
                    Draw.Line(cx - R * 0.72f, cy - R * 0.10f, cx - R * 0.45f, cy + R * 0.85f, 2.5f, WithA(accent, (0.55f + 0.45f * flick) * a));
                    Draw.Line(cx - R * 0.45f, cy + R * 0.85f, cx + R * 0.45f, cy + R * 0.85f, 2.5f, WithA(accent, (0.55f + 0.45f * flick) * a));
                    Draw.Line(cx, cy - R * 1.05f, cx, cy + R * 0.85f, 1.5f, WithA(accent, 0.4f * a));
                    Draw.Diamond(cx, cy, R * 0.70f, WithA(accent, (0.5f + 0.5f * flick) * a));
                    Draw.Circle(cx, cy, R * 0.09f, white);
                    break;
                }
                case DR_ZBALO: // 7 — мина «Жало»
                {
                    float pulse = 0.8f + 0.2f * Mathf.Sin(time * 6f + phase);
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 45f * Mathf.Deg2Rad;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Draw.Line(cx + dx * R * 0.55f, cy + dy * R * 0.55f, cx + dx * R * 1.25f, cy + dy * R * 1.25f, 4f, body);
                        Draw.Line(cx - dx * R * 0.55f, cy - dy * R * 0.55f, cx - dx * R * 1.25f, cy - dy * R * 1.25f, 4f, body);
                    }
                    Draw.Circle(cx, cy, R * 0.66f * pulse, body);
                    Draw.StrokeCircle(cx, cy, R * 0.62f * pulse, acc);
                    Draw.Circle(cx, cy, R * 0.26f, acc);
                    Draw.Circle(cx, cy, R * 0.09f, white);
                    break;
                }
                case DR_OVOD: // 8 — компактный мультироторный
                {
                    float spin = time * 26f + phase;
                    for (int k = 0; k < 4; k++)
                    {
                        float sx = (k % 2 == 0) ? -1f : 1f;
                        float sy = (k < 2) ? -1f : 1f;
                        float rx = cx + sx * R * 0.72f;
                        float ry = cy + sy * R * 0.72f;
                        Draw.Line(cx, cy, rx, ry, R * 0.12f, WithA(color, 0.6f * a));
                        Draw.StrokeCircle(rx, ry, R * 0.40f, WithA(color, 0.85f * a));
                        Matrix4x4 mb = GUI.matrix;
                        Draw.RotateAround((spin * (k % 2 == 0 ? 1f : -1f) + k * 40f) * 57.29578f, new Vector2(rx, ry));
                        Draw.Line(rx - R * 0.36f, ry, rx + R * 0.36f, ry, 2f, WithA(accent, 0.8f * a));
                        Draw.Line(rx, ry - R * 0.36f, rx, ry + R * 0.36f, 2f, WithA(accent, 0.55f * a));
                        GUI.matrix = mb;
                    }
                    Draw.Circle(cx, cy, R * 0.44f, body);
                    Draw.StrokeCircle(cx, cy, R * 0.50f, acc);
                    Draw.Circle(cx, cy - R * 0.14f, R * 0.16f, white);
                    break;
                }
                case DR_PLANER: // 9 — крылатый планер
                {
                    float wob = 0.94f + 0.06f * Mathf.Sin(time * 6f + phase);
                    Draw.Line(cx - R * 1.35f * wob, cy + R * 0.35f, cx + R * 1.35f * wob, cy + R * 0.35f, R * 0.34f, body);
                    Draw.Line(cx - R * 1.35f * wob, cy + R * 0.35f, cx + R * 1.35f * wob, cy + R * 0.35f, R * 0.08f, acc);
                    TriUp(cx, cy - R * 0.25f, R * 1.55f, body);
                    Draw.Circle(cx, cy - R * 0.22f, R * 0.20f, acc);
                    Draw.Circle(cx, cy - R * 0.22f, R * 0.09f, white);
                    Draw.Line(cx, cy + R * 0.55f, cx, cy + R * 1.15f, 3f, WithA(accent, 0.75f * a));
                    break;
                }
                case DR_VEYER: // 10 — платформа с тремя стволами
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        float a1 = k * 0.42f;
                        float bx = cx + Mathf.Sin(a1) * R * 0.95f;
                        float by = cy - Mathf.Cos(a1) * R * 0.95f;
                        Draw.Line(cx, cy - R * 0.20f, bx, by, R * 0.14f, acc);
                        Draw.Circle(bx, by, R * 0.10f, body);
                    }
                    Draw.Rect(cx - R * 0.52f, cy - R * 0.38f, cx + R * 0.52f, cy + R * 0.78f, body);
                    Draw.StrokeCircle(cx, cy + R * 0.10f, R * 0.62f, acc);
                    Draw.Line(cx - R * 0.50f, cy + R * 0.30f, cx - R * 0.95f, cy + R * 0.62f, 3f, WithA(accent, 0.75f * a));
                    Draw.Line(cx + R * 0.50f, cy + R * 0.30f, cx + R * 0.95f, cy + R * 0.62f, 3f, WithA(accent, 0.75f * a));
                    float pulse = 0.75f + 0.25f * Mathf.Sin(time * 6f + phase);
                    Draw.Circle(cx, cy + R * 0.02f, R * 0.20f * pulse, acc);
                    Draw.Circle(cx, cy + R * 0.02f, R * 0.08f, white);
                    break;
                }
                case DR_PILA: // 11 — дисковый перехватчик с зубьями
                {
                    Draw.Circle(cx, cy, R * 0.95f, WithA(color, 0.9f * a));
                    for (int k = 0; k < 10; k++)
                    {
                        float ang = k * 36f * Mathf.Deg2Rad;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Draw.Line(cx + dx * R * 0.74f, cy + dy * R * 0.74f, cx + dx * R * 1.05f, cy + dy * R * 1.05f, R * 0.16f, WithA(color, 0.9f * a));
                    }
                    Draw.StrokeCircle(cx, cy, R * 0.95f, acc);
                    Draw.Circle(cx, cy, R * 0.56f, WithA(Darken(color, 0.5f), a));
                    Draw.StrokeCircle(cx, cy, R * 0.56f, WithA(accent, 0.8f * a));
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * 2.094f;
                        Draw.Line(cx, cy, cx + Mathf.Cos(ang) * R * 0.48f, cy + Mathf.Sin(ang) * R * 0.48f, 3f, WithA(accent, 0.6f * a));
                    }
                    Draw.Circle(cx, cy, R * 0.20f, acc);
                    Draw.Circle(cx, cy, R * 0.09f, white);
                    break;
                }
                case DR_MIMIK: // 12 — охотник с обратной стреловидностью
                {
                    float wob = 0.93f + 0.07f * Mathf.Sin(time * 8f + phase);
                    Draw.Line(cx + R * 0.30f, cy + R * 0.20f, cx + R * 1.15f * wob, cy + R * 0.55f, R * 0.30f, body);
                    Draw.Line(cx - R * 0.30f, cy + R * 0.20f, cx - R * 1.15f * wob, cy + R * 0.55f, R * 0.30f, body);
                    TriUp(cx, cy, R * 1.55f, body);
                    Draw.StrokeCircle(cx, cy, R * 0.72f, acc);
                    float scan = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * 5f + phase));
                    Draw.Circle(cx, cy - R * 0.30f, R * 0.22f, WithA(accent, scan * a));
                    Draw.Circle(cx, cy - R * 0.30f, R * 0.09f, white);
                    Draw.Line(cx, cy + R * 0.20f, cx, cy + R * 0.85f, 2.5f, WithA(accent, 0.6f * a));
                    break;
                }
                case DR_GROZA: // 13 — тяжёлая платформа с шестью разрядниками
                {
                    float pulse = 0.75f + 0.25f * Mathf.Sin(time * 5f + phase);
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 60f * Mathf.Deg2Rad;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Draw.Line(cx + dx * R * 0.55f, cy + dy * R * 0.55f, cx + dx * R * 0.92f, cy + dy * R * 0.92f, R * 0.16f, body);
                        Draw.Circle(cx + dx * R * 0.92f, cy + dy * R * 0.92f, R * 0.13f, WithA(accent, (0.6f + 0.4f * pulse) * a));
                    }
                    Draw.Circle(cx, cy, R * 0.66f, WithA(Darken(color, 0.7f), a));
                    Draw.StrokeCircle(cx, cy, R * 0.72f, acc);
                    Draw.Circle(cx, cy, R * 0.34f * pulse, acc);
                    Draw.Circle(cx, cy, R * 0.15f, white);
                    break;
                }
                case DR_BOSS1: // 14 — БУРЕВЕСТНИК: летающее крыло-авианосец
                {
                    float pulse = 0.9f + 0.1f * Mathf.Sin(time * 3.2f + phase);
                    TriUp(cx, cy, R * 2.35f, body);
                    Draw.StrokeCircle(cx, cy, R * 1.05f, acc);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float gx = cx + s * R * 0.55f;
                        Draw.Rect(gx - R * 0.16f, cy - R * 0.30f, gx + R * 0.16f, cy + R * 0.55f, WithA(Darken(color, 0.5f), a));
                        Draw.Circle(gx, cy + R * 0.42f, R * 0.14f * pulse, acc);
                    }
                    Draw.Rect(cx - R * 0.26f, cy - R * 0.30f, cx + R * 0.26f, cy + R * 0.48f, WithA(Darken(color, 0.45f), a));
                    Draw.Circle(cx, cy + R * 0.10f, R * 0.22f * pulse, acc);
                    Draw.Circle(cx, cy + R * 0.10f, R * 0.10f * pulse, white);
                    break;
                }
                case DR_BOSS2: // 15 — ТАЙФУН: восьмиугольная орудийная платформа
                {
                    Matrix4x4 mb = GUI.matrix;
                    Draw.RotateAround((time * 0.8f + phase) * 57.29578f, new Vector2(cx, cy));
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 90f * Mathf.Deg2Rad;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Draw.Line(cx + dx * R * 0.40f, cy + dy * R * 0.40f, cx + dx * R * 0.86f, cy + dy * R * 0.86f, R * 0.26f, WithA(Darken(color, 0.55f), a));
                        Draw.Circle(cx + dx * R * 0.86f, cy + dy * R * 0.86f, R * 0.14f, acc);
                    }
                    GUI.matrix = mb;
                    Draw.Circle(cx, cy, R * 0.88f, body);
                    Draw.StrokeCircle(cx, cy, R * 0.95f, acc);
                    float spin2 = -time * 1.6f + phase;
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = spin2 + k * 2.094f;
                        Draw.Circle(cx + Mathf.Cos(ang) * R * 0.50f, cy + Mathf.Sin(ang) * R * 0.50f, R * 0.15f, WithA(accent, 0.85f * a));
                    }
                    Draw.Circle(cx, cy, R * 0.30f, WithA(Darken(color, 0.5f), a));
                    Draw.Circle(cx, cy, R * 0.18f, white);
                    break;
                }
                case DR_BOSS3: // 16 — ЦЕППЕЛИН: тяжёлый дирижабль-флагман
                {
                    float pulse = 0.88f + 0.12f * Mathf.Sin(time * 2.8f + phase);
                    Draw.Circle(cx, cy, R * 0.62f, body);
                    Draw.Rect(cx - R * 0.56f, cy - R * 0.60f, cx + R * 0.56f, cy + R * 0.60f, body);
                    Draw.StrokeCircle(cx, cy, R * 1.0f, acc);
                    for (int k = -2; k <= 2; k++)
                    {
                        float y = cy + k * R * 0.32f;
                        float w = R * 0.56f * (1f - 0.18f * Mathf.Abs(k) * 0.5f);
                        Draw.Line(cx - w, y, cx + w, y, 4f, WithA(Darken(color, 0.55f), 0.9f * a));
                    }
                    float spin = time * 9f + phase;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int yy = -1; yy <= 1; yy += 2)
                        {
                            float rx = cx + s * R * 0.72f;
                            float ry = cy + yy * R * 0.42f;
                            Draw.Line(cx + s * R * 0.52f, ry, rx, ry, 3f, WithA(accent, 0.7f * a));
                            Draw.Circle(rx, ry, R * 0.26f, WithA(Darken(color, 0.6f), a));
                            Draw.StrokeCircle(rx, ry, R * 0.26f, WithA(accent, 0.8f * a));
                            Matrix4x4 mb = GUI.matrix;
                            Draw.RotateAround(spin * s * 57.29578f, new Vector2(rx, ry));
                            Draw.Line(rx - R * 0.24f, ry, rx + R * 0.24f, ry, 3f, acc);
                            GUI.matrix = mb;
                        }
                    }
                    Draw.Circle(cx, cy, R * 0.30f * pulse, WithA(Darken(color, 0.45f), a));
                    Draw.Circle(cx, cy, R * 0.20f * pulse, acc);
                    Draw.Circle(cx, cy, R * 0.09f * pulse, white);
                    break;
                }
                default: // 17 — ЗЕЛЁНЫЙ: низкоплан с толкающим винтом
                {
                    float spin = time * 24f + phase;
                    float pulse = 0.9f + 0.1f * Mathf.Sin(time * 3f + phase);
                    Draw.Rect(cx - R * 1.30f, cy - R * 0.12f, cx + R * 1.30f, cy + R * 0.24f, body);
                    Draw.Line(cx - R * 1.30f, cy + R * 0.18f, cx - R * 0.30f, cy - R * 0.10f, 6f, acc);
                    Draw.Line(cx + R * 1.30f, cy + R * 0.18f, cx + R * 0.30f, cy - R * 0.10f, 6f, acc);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float tx = cx + s * R * 1.30f;
                        Draw.Line(tx, cy - R * 0.18f, tx, cy + R * 0.18f, 8f, WithA(Darken(color, 0.5f), a));
                        float px = cx + s * R * 0.52f;
                        Draw.Rect(px - R * 0.07f, cy - R * 0.08f, px + R * 0.07f, cy + R * 0.26f, WithA(Darken(color, 0.4f), a));
                    }
                    Draw.Circle(cx, cy, R * 0.28f, body);
                    Draw.Rect(cx - R * 0.26f, cy - R * 0.85f, cx + R * 0.26f, cy + R * 0.85f, body);
                    Draw.Diamond(cx, cy - R * 0.88f, R * 0.62f, body);
                    Draw.Rect(cx - R * 0.16f, cy - R * 0.66f, cx + R * 0.16f, cy - R * 0.34f, WithA(Darken(color, 0.55f), a));
                    Draw.Circle(cx, cy - R * 0.50f, R * 0.10f * pulse, acc);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Draw.Line(cx + s * R * 0.18f, cy + R * 0.55f, cx + s * R * 0.62f, cy + R * 1.02f, R * 0.14f, WithA(Darken(color, 0.45f), a));
                    }
                    float py0 = cy + R * 0.98f;
                    Matrix4x4 mb = GUI.matrix;
                    Draw.RotateAround(spin * 57.29578f, new Vector2(cx, py0));
                    Draw.Line(cx - R * 0.52f, py0, cx + R * 0.52f, py0, R * 0.10f, WithA(accent, 0.85f * a));
                    Draw.Line(cx, py0 - R * 0.52f, cx, py0 + R * 0.52f, R * 0.08f, WithA(accent, 0.5f * a));
                    GUI.matrix = mb;
                    Draw.Circle(cx, py0, R * 0.12f, white);
                    break;
                }
            }

            GUI.matrix = m;
            DrawDronePropellers(type, cx, cy, R, angleDeg, color, a, time, phase);
            if (flash > 0.01f)
            {
                Draw.StrokeCircle(cx, cy, R * 1.05f, WithA(Color.white, 0.55f * flash * a));
            }
        }

        // ================================================================ КОЛЬЦА-БОНУСЫ: крылатые БПЛА в духе «Герани»
        // Дельта-крыло, вытянутый фюзеляж с тёмным кантом, хвостовое оперение и толкающий винт;
        // цвет корпуса — цвет типа кольца, на фюзеляже — эмблема бонуса.

        void DrawRingArt(int ringType, float cx, float cy, float r, Color col, float alpha, float rotDeg)
        {
            float a = Mathf.Clamp01(alpha);
            if (a <= 0.01f) return;
            float rad = rotDeg * Mathf.Deg2Rad;
            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(Mathf.Sin(rad * 0.7f) * 9f, new Vector2(cx, cy)); // лёгкое покачивание корпуса

            Color body = WithA(col, a);
            Color wing = WithA(Darken(col, 0.72f), a);
            Color darkB = WithA(Darken(col, 0.42f), a);
            Color lightB = WithA(Lighten(col, 0.55f), a);
            float s = r;

            // крылья-«дельта»: нос вверху, широкий треугольник
            TriUp(cx, cy + 0.02f * s, 2.30f * s, wing);
            Draw.Line(cx, cy - 1.10f * s, cx - 1.12f * s, cy + 1.00f * s, 2.5f, lightB);
            Draw.Line(cx, cy - 1.10f * s, cx + 1.12f * s, cy + 1.00f * s, 2.5f, lightB);
            // законцовки-кили
            Draw.Circle(cx - 1.10f * s, cy + 0.98f * s, 0.075f * s, lightB);
            Draw.Circle(cx + 1.10f * s, cy + 0.98f * s, 0.075f * s, lightB);

            // фюзеляж
            Draw.Line(cx, cy - 1.00f * s, cx, cy + 0.90f * s, 0.36f * s, darkB);
            Draw.Line(cx, cy - 0.98f * s, cx, cy + 0.88f * s, 0.25f * s, body);
            Draw.Line(cx, cy - 0.92f * s, cx, cy - 0.55f * s, 0.10f * s, lightB);

            // хвостовое оперение
            Draw.Line(cx - 0.10f * s, cy + 0.42f * s, cx - 0.34f * s, cy + 0.84f * s, 0.07f * s, darkB);
            Draw.Line(cx + 0.10f * s, cy + 0.42f * s, cx + 0.34f * s, cy + 0.84f * s, 0.07f * s, darkB);

            // толкающий винт сзади (вращается)
            float spin = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(rad * 2.3f));
            Draw.Line(cx - 0.44f * s * spin, cy + 1.00f * s, cx + 0.44f * s * spin, cy + 1.00f * s, 0.075f * s, lightB);
            Draw.Circle(cx, cy + 1.00f * s, 0.09f * s, darkB);

            // эмблема типа кольца на фюзеляже
            float gy = cy + 0.08f * s;
            Draw.Circle(cx, gy, 0.30f * s, new Color(0f, 0f, 0f, 0.55f * a));
            Draw.StrokeCircle(cx, gy, 0.30f * s, WithA(Lighten(col, 0.35f), 0.9f * a));
            Color ic = WithA(Lighten(col, 0.35f), a);
            float gs = 0.17f * s;
            switch (ringType)
            {
                case RING_SHIELD:
                    Draw.Diamond(cx, gy, gs * 1.8f, ic);
                    break;
                case RING_TIME:
                    Draw.Line(cx, gy, cx, gy - gs, 3f, ic);
                    Draw.Line(cx, gy, cx + gs * 0.7f, gy + gs * 0.25f, 3f, ic);
                    break;
                case RING_MAGNET:
                    Draw.Arc(cx, gy + gs * 0.1f, gs * 0.8f, 180f, 180f, 4f, ic);
                    Draw.Rect(cx - gs * 0.9f, gy + gs * 0.1f, cx - gs * 0.55f, gy + gs * 0.65f, ic);
                    Draw.Rect(cx + gs * 0.55f, gy + gs * 0.1f, cx + gs * 0.9f, gy + gs * 0.65f, ic);
                    break;
                case RING_RAGE:
                    Draw.Line(cx - gs * 0.7f, gy + gs * 0.2f, cx, gy - gs * 0.2f, 4f, ic);
                    Draw.Line(cx, gy - gs * 0.2f, cx + gs * 0.7f, gy + gs * 0.2f, 4f, ic);
                    break;
                case RING_ENERGY:
                    Draw.Line(cx + gs * 0.2f, gy - gs * 0.25f, cx - gs * 0.45f, gy + gs * 0.05f, 4f, ic);
                    Draw.Line(cx - gs * 0.45f, gy + gs * 0.05f, cx + gs * 0.02f, gy + gs * 0.05f, 4f, ic);
                    Draw.Line(cx + gs * 0.02f, gy + gs * 0.05f, cx - gs * 0.2f, gy + gs * 0.35f, 4f, ic);
                    break;
                default:
                    Draw.Arc(cx, gy, gs * 0.75f, -60f, 280f, 3.5f, ic);
                    break;
            }

            GUI.matrix = m;
        }

        void DrawAllyRocket(float cx, float cy, float angleDeg, Color col, float alpha, float time)
        {
            float a = Mathf.Clamp01(alpha);
            if (a <= 0.01f) return;
            Color c = WithA(col, a);
            Matrix4x4 m = GUI.matrix;
            Draw.RotateAround(angleDeg, new Vector2(cx, cy));
            float fl = 0.78f + 0.22f * Mathf.Sin(time * 32f);
            Draw.Soft(cx, cy + 16f + 11f * fl, 10f + 8f * fl, WithA(Hex(0xFFC84A), 0.8f * a));
            Draw.Rect(cx - 5f, cy - 16f, cx + 5f, cy + 16f, c);
            TriUp(cx, cy - 16f, 14f, c);
            Draw.Circle(cx, cy - 20f, 3f, WithA(Color.white, a));
            GUI.matrix = m;
        }
    }
}
