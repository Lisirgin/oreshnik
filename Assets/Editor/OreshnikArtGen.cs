using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Oreshnik.EditorTools
{
    /// <summary>
    /// Генератор векторных спрайтов героя, дронов и пламени.
    /// Растеризует фигуры (полигоны, квадратичные Безье, круги, скруглённые прямоугольники,
    /// обводки) с суперсэмплингом 3x3 в PNG-байты: Assets/Resources/sprites/*.bytes.
    /// Запуск: Unity.exe -batchmode -quit -projectPath ... -executeMethod Oreshnik.EditorTools.OreshnikArtGen.Generate
    /// </summary>
    public static class OreshnikArtGen
    {
        const int SS = 3;

        public static readonly Color[] THEME_ORB = { Hex(0x7DF9FF), Hex(0xFFD27D), Hex(0xA8E06A), Hex(0xE8C97E), Hex(0x8AB4FF) };
        public static readonly Color[] THEME_ACCENT = { Hex(0x7DF9FF), Hex(0xFFD27D), Hex(0xA8E06A), Hex(0xE8C97E), Hex(0x8AB4FF) };
        public static readonly Color[] DR_COLOR = {
            Hex(0xFF4D8D), Hex(0xFF9B3D), Hex(0x9D6BFF), Hex(0xFF6B3D), Hex(0xFFD23D), Hex(0x5D8BFF),
            Hex(0xB8A8FF), Hex(0xFF5D7A), Hex(0x38E0D0), Hex(0xA0E04D), Hex(0xE05DE0), Hex(0x4DE0FF),
            Hex(0xB4FF5D), Hex(0x7A8CFF), Hex(0xFF3B4E), Hex(0xFF8A1F), Hex(0xE04DFF), Hex(0x5CE04E)
        };

        // ================================================================ утилиты цвета

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
        public static Color ACol(Color c, float a) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }
        public static Color Darken(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }
        public static Color Lighten(Color c, float k) { return new Color(c.r + (1f - c.r) * k, c.g + (1f - c.g) * k, c.b + (1f - c.b) * k, 1f); }
        public static Color Mix(Color a, Color b, float k) { k = Mathf.Clamp01(k); return new Color(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, 1f); }

        // ================================================================ путь

        public class VPath
        {
            public readonly List<Vector2> pts = new List<Vector2>();
            float cx, cy;
            public void MoveTo(float x, float y) { pts.Clear(); pts.Add(new Vector2(x, y)); cx = x; cy = y; }
            public void LineTo(float x, float y) { pts.Add(new Vector2(x, y)); cx = x; cy = y; }
            public void QuadTo(float qx, float qy, float x, float y)
            {
                Vector2 p0 = new Vector2(cx, cy);
                const int n = 14;
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n, mt = 1f - t;
                    pts.Add(new Vector2(mt * mt * p0.x + 2f * mt * t * qx + t * t * x,
                                        mt * mt * p0.y + 2f * mt * t * qy + t * t * y));
                }
                cx = x; cy = y;
            }
            public void Close() { }
            public void AddPoint(float x, float y) { pts.Add(new Vector2(x, y)); }
        }

        // ================================================================ растеризатор

        public class VCanvas
        {
            public int W, H;
            readonly float scale, ax0, ay0, yMax;
            readonly bool flipY;
            public Color[] buf;

            public VCanvas(int w, int h, float ax0_, float ay0_, bool flip_, float yMax_, float scale_)
            {
                W = w; H = h; ax0 = ax0_; ay0 = ay0_; flipY = flip_; yMax = yMax_; scale = scale_;
                buf = new Color[w * h];
            }

            float Xp(float x) { return (x - ax0) * scale; }
            float Yp(float y) { return flipY ? (yMax - y) * scale : (y - ay0) * scale; }
            Vector2 Art(float px, float py) { return new Vector2(ax0 + px / scale, flipY ? yMax - py / scale : ay0 + py / scale); }

            Color At(int x, int y)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return new Color(0f, 0f, 0f, 0f);
                return buf[y * W + x];
            }

            /// <summary>Билинейная выборка цвета по координатам арта.</summary>
            public Color SampleArt(float artX, float artY)
            {
                float fx = Xp(artX) - 0.5f, fy = Yp(artY) - 0.5f;
                int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                float tx = fx - x0, ty = fy - y0;
                Color c00 = At(x0, y0), c10 = At(x0 + 1, y0), c01 = At(x0, y0 + 1), c11 = At(x0 + 1, y0 + 1);
                Color top = Color.Lerp(c00, c10, tx);
                Color bot = Color.Lerp(c01, c11, tx);
                return Color.Lerp(top, bot, ty);
            }

            void Blend(int ix, int iy, Color c, float cov)
            {
                if (cov <= 0f) return;
                float a = c.a * cov;
                if (a <= 0.0004f) return;
                int idx = iy * W + ix;
                Color d = buf[idx];
                float outA = a + d.a * (1f - a);
                if (outA <= 0.0001f) { buf[idx] = new Color(0, 0, 0, 0); return; }
                float inv = 1f / outA;
                float wd = d.a * (1f - a);
                buf[idx] = new Color((c.r * a + d.r * wd) * inv, (c.g * a + d.g * wd) * inv, (c.b * a + d.b * wd) * inv, outA);
            }

            static bool InPoly(List<Vector2> p, float x, float y)
            {
                bool inside = false;
                int n = p.Count;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    if (((p[i].y > y) != (p[j].y > y)) &&
                        (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                        inside = !inside;
                }
                return inside;
            }

            static float DistSeg(float px, float py, float ax, float ay, float bx, float by)
            {
                float vx = bx - ax, vy = by - ay;
                float wx = px - ax, wy = py - ay;
                float l2 = vx * vx + vy * vy;
                float t = l2 > 1e-9f ? Mathf.Clamp01((wx * vx + wy * vy) / l2) : 0f;
                float dx = px - (ax + vx * t), dy = py - (ay + vy * t);
                return Mathf.Sqrt(dx * dx + dy * dy);
            }

            static void BBoxArt(List<Vector2> pts, float pad, out float minX, out float maxX, out float minY, out float maxY)
            {
                minX = float.MaxValue; maxX = float.MinValue; minY = float.MaxValue; maxY = float.MinValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 q = pts[i];
                    if (q.x < minX) minX = q.x;
                    if (q.x > maxX) maxX = q.x;
                    if (q.y < minY) minY = q.y;
                    if (q.y > maxY) maxY = q.y;
                }
                minX -= pad; maxX += pad; minY -= pad; maxY += pad;
            }

            void PixelRange(float minX, float maxX, float minY, float maxY, out int px0, out int px1, out int py0, out int py1)
            {
                float xa = Mathf.Min(Xp(minX), Xp(maxX)), xb = Mathf.Max(Xp(minX), Xp(maxX));
                float ya = Mathf.Min(Yp(minY), Yp(maxY)), yb = Mathf.Max(Yp(minY), Yp(maxY));
                px0 = Mathf.Clamp(Mathf.FloorToInt(xa) - 1, 0, W - 1);
                px1 = Mathf.Clamp(Mathf.CeilToInt(xb) + 1, 0, W - 1);
                py0 = Mathf.Clamp(Mathf.FloorToInt(ya) - 1, 0, H - 1);
                py1 = Mathf.Clamp(Mathf.CeilToInt(yb) + 1, 0, H - 1);
            }

            // ---------------- заливка полигона (сплошная или вертикальный градиент)

            public void Fill(VPath p, Color c) { FillGrad(p, c, c, 0f, 1f); }

            public void FillGrad(VPath p, Color cTop, Color cBot, float yTop, float yBot)
            {
                List<Vector2> pts = p.pts;
                if (pts.Count < 3) return;
                float minX, maxX, minY, maxY;
                BBoxArt(pts, 0.5f / scale, out minX, out maxX, out minY, out maxY);
                int px0, px1, py0, py1;
                PixelRange(minX, maxX, minY, maxY, out px0, out px1, out py0, out py1);
                bool grad = cTop != cBot;
                float inv = 1f / (SS * SS);
                for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < SS; sy++)
                            for (int sx = 0; sx < SS; sx++)
                            {
                                Vector2 a = Art(px + (sx + 0.5f) / SS, py + (sy + 0.5f) / SS);
                                if (InPoly(pts, a.x, a.y)) hits++;
                            }
                        if (hits == 0) continue;
                        Color col = cTop;
                        if (grad)
                        {
                            Vector2 mid = Art(px + 0.5f, py + 0.5f);
                            float k = Mathf.Clamp01((mid.y - yTop) / (yBot - yTop));
                            col = Color.Lerp(cTop, cBot, k);
                        }
                        Blend(px, py, col, hits * inv);
                    }
            }

            // ---------------- обводка ломаной (ширина в единицах арта, концы скруглённые)

            public void Stroke(VPath p, Color c, float width, bool closed = false)
            {
                List<Vector2> pts = p.pts;
                int n = pts.Count;
                if (n < 2) return;
                float hw = width * 0.5f;
                float minX, maxX, minY, maxY;
                BBoxArt(pts, hw + 1f / scale, out minX, out maxX, out minY, out maxY);
                int px0, px1, py0, py1;
                PixelRange(minX, maxX, minY, maxY, out px0, out px1, out py0, out py1);
                int segs = closed ? n : n - 1;
                float inv = 1f / (SS * SS);
                for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < SS; sy++)
                            for (int sx = 0; sx < SS; sx++)
                            {
                                Vector2 a = Art(px + (sx + 0.5f) / SS, py + (sy + 0.5f) / SS);
                                float dmin = float.MaxValue;
                                for (int i = 0; i < segs; i++)
                                {
                                    Vector2 pa = pts[i], pb = pts[(i + 1) % n];
                                    float d = DistSeg(a.x, a.y, pa.x, pa.y, pb.x, pb.y);
                                    if (d < dmin) { dmin = d; if (dmin <= hw) break; }
                                }
                                if (dmin <= hw) hits++;
                            }
                        if (hits == 0) continue;
                        Blend(px, py, c, hits * inv);
                    }
            }

            public void Line(float x0, float y0, float x1, float y1, Color c, float width)
            {
                VPath p = new VPath();
                p.MoveTo(x0, y0); p.LineTo(x1, y1);
                Stroke(p, c, width, false);
            }

            // ---------------- круг (диск)

            public void Circle(float cx, float cy, float r, Color c)
            {
                float r2 = r * r;
                int px0, px1, py0, py1;
                PixelRange(cx - r, cx + r, cy - r, cy + r, out px0, out px1, out py0, out py1);
                float inv = 1f / (SS * SS);
                for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < SS; sy++)
                            for (int sx = 0; sx < SS; sx++)
                            {
                                Vector2 a = Art(px + (sx + 0.5f) / SS, py + (sy + 0.5f) / SS);
                                float dx = a.x - cx, dy = a.y - cy;
                                if (dx * dx + dy * dy <= r2) hits++;
                            }
                        if (hits > 0) Blend(px, py, c, hits * inv);
                    }
            }

            // ---------------- кольцо (обводка круга)

            public void CircleStroke(float cx, float cy, float r, Color c, float width)
            {
                float ro = r + width * 0.5f, ri = Mathf.Max(0f, r - width * 0.5f);
                float ro2 = ro * ro, ri2 = ri * ri;
                int px0, px1, py0, py1;
                PixelRange(cx - ro, cx + ro, cy - ro, cy + ro, out px0, out px1, out py0, out py1);
                float inv = 1f / (SS * SS);
                for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < SS; sy++)
                            for (int sx = 0; sx < SS; sx++)
                            {
                                Vector2 a = Art(px + (sx + 0.5f) / SS, py + (sy + 0.5f) / SS);
                                float dx = a.x - cx, dy = a.y - cy;
                                float d2 = dx * dx + dy * dy;
                                if (d2 <= ro2 && d2 >= ri2) hits++;
                            }
                        if (hits > 0) Blend(px, py, c, hits * inv);
                    }
            }

            // ---------------- скруглённый прямоугольник (заливка или обводка)

            public void RoundRect(float x0, float y0, float x1, float y1, float rad, Color c, bool fill, float sw = 0f)
            {
                if (x1 < x0) { float t = x0; x0 = x1; x1 = t; }
                if (y1 < y0) { float t = y0; y0 = y1; y1 = t; }
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hw = (x1 - x0) * 0.5f, hh = (y1 - y0) * 0.5f;
                float rr = Mathf.Min(rad, Mathf.Min(hw, hh));
                float pad = fill ? 0f : sw * 0.5f + 0.5f / scale;
                int px0, px1, py0, py1;
                PixelRange(x0 - pad, x1 + pad, y0 - pad, y1 + pad, out px0, out px1, out py0, out py1);
                float inv = 1f / (SS * SS);
                float halfSw = sw * 0.5f;
                for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < SS; sy++)
                            for (int sx = 0; sx < SS; sx++)
                            {
                                Vector2 a = Art(px + (sx + 0.5f) / SS, py + (sy + 0.5f) / SS);
                                float dx = Mathf.Abs(a.x - cx) - (hw - rr);
                                float dy = Mathf.Abs(a.y - cy) - (hh - rr);
                                float sd;
                                if (dx > 0f && dy > 0f) sd = Mathf.Sqrt(dx * dx + dy * dy) - rr;
                                else sd = Mathf.Max(dx, dy) - rr;
                                bool inside = fill ? (sd <= 0f) : (sd >= -halfSw && sd <= halfSw);
                                if (inside) hits++;
                            }
                        if (hits > 0) Blend(px, py, c, hits * inv);
                    }
            }

            // ---------------- тёмная обводка по силуэту (расширяет непрозрачную маску на radiusPx)

            public void Outline(Color col, float radiusPx)
            {
                Color[] src = (Color[])buf.Clone();
                int rad = Mathf.Max(1, Mathf.CeilToInt(radiusPx));
                float r2 = radiusPx * radiusPx;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        if (src[y * W + x].a > 0.35f) continue;
                        float best = 0f;
                        for (int dy = -rad; dy <= rad; dy++)
                        {
                            int yy = y + dy;
                            if (yy < 0 || yy >= H) continue;
                            for (int dx = -rad; dx <= rad; dx++)
                            {
                                if (dx * dx + dy * dy > r2) continue;
                                int xx = x + dx;
                                if (xx < 0 || xx >= W) continue;
                                float a = src[yy * W + xx].a;
                                if (a > best) best = a;
                            }
                        }
                        if (best > 0.20f) Blend(x, y, col, Mathf.Clamp01(best * 1.15f));
                    }
                }
            }
        }

        // ================================================================ ГЕРОЙ: ракета «Орешник» в жёлудях
        // (референс: ржаво-оранжевый корпус, песочный нос с тёмным наконечником, стальные бандажи,
        //  стреловидные плавники; нос — вверх, ось Y вниз)

        static Color AcornBase(int i)
        {
            switch (((i % 5) + 5) % 5)
            {
                case 0: return Hex(0xD98A3A);
                case 1: return Hex(0xC97A2E);
                case 2: return Hex(0xE09A4A);
                case 3: return Hex(0xB86A28);
                default: return Hex(0xA85C22);
            }
        }

        // один жёлудь: продолговатый орех с тёмной шляпкой и черешком
        static void Acorn(VCanvas c, float x, float y, float r, int seed)
        {
            float sx = x + 0.35f * r * Mathf.Sin(seed * 2.3f);
            float sy = y + 0.25f * r * Mathf.Cos(seed * 1.7f);
            float rot = ((seed % 7) - 3) * 3.5f; // лёгкий наклон
            float rad = rot * Mathf.Deg2Rad;
            float ox = Mathf.Sin(rad) * r * 0.55f;
            float oy = -Mathf.Cos(rad) * r * 0.55f;
            Color baseCol = AcornBase(seed);
            // контур
            c.Circle(sx, sy, r + 1.15f, ACol(Hex(0x2E1A0C), 0.95f));
            // тело (вытянутое)
            c.Circle(sx, sy + r * 0.22f, r * 0.92f, ACol(baseCol, 1f));
            c.Circle(sx, sy - r * 0.12f, r * 0.80f, ACol(baseCol, 1f));
            // тень снизу-справа
            c.Circle(sx + r * 0.30f, sy + r * 0.42f, r * 0.50f, ACol(Darken(baseCol, 0.62f), 0.85f));
            // блик сверху-слева
            c.Circle(sx - r * 0.32f, sy - r * 0.22f, r * 0.30f, ACol(Lighten(baseCol, 0.55f), 0.80f));
            // шляпка
            c.Circle(sx + ox, sy + oy, r * 0.62f, ACol(Hex(0x4E2E14), 1f));
            c.Circle(sx + ox, sy + oy - r * 0.10f, r * 0.46f, ACol(Hex(0x7A4C22), 1f));
            c.Circle(sx + ox - r * 0.14f, sy + oy - r * 0.22f, r * 0.20f, ACol(Hex(0xA06C36), 0.9f));
            // черешок
            c.Line(sx + ox, sy + oy - r * 0.5f, sx + ox - rot * 0.12f, sy + oy - r * 1.25f, ACol(Hex(0x3A2210), 1f), r * 0.24f);
        }

        public static void DrawHero(VCanvas c, Color body, Color glow, bool super)
        {
            Color rustTop = Hex(0xC96A2A), rustBot = Hex(0x8A3F18);
            Color noseTop = Hex(0xEBD3A4), noseBot = Hex(0xB98550);
            Color dark = Hex(0x24160E);
            Color warm = Hex(0xFFA040);

            // ---- задние стабилизаторы (большие стреловидные плавники) ----
            for (int s = -1; s <= 1; s += 2)
            {
                VPath fin = new VPath();
                fin.MoveTo(s * 21f, 28f);
                fin.LineTo(s * 52f, 62f);
                fin.LineTo(s * 53f, 86f);
                fin.LineTo(s * 24f, 72f);
                fin.Close();
                c.FillGrad(fin, ACol(Hex(0xD08E50), 1f), ACol(Hex(0x7A4422), 1f), 28f, 86f);
                c.Stroke(fin, ACol(dark, 0.95f), 3f, true);
                // накладка-панель
                VPath finIn = new VPath();
                finIn.MoveTo(s * 27f, 40f);
                finIn.LineTo(s * 46f, 64f);
                finIn.LineTo(s * 47f, 79f);
                finIn.LineTo(s * 28f, 69f);
                finIn.Close();
                c.Fill(finIn, ACol(Hex(0x8A5630), 0.85f));
                c.Stroke(finIn, ACol(Hex(0x3A2412), 0.8f), 1.5f, true);
                // заклёпки
                c.Circle(s * 32f, 52f, 1.3f, ACol(Hex(0x2E1A0C), 0.9f));
                c.Circle(s * 40f, 66f, 1.3f, ACol(Hex(0x2E1A0C), 0.9f));
            }
            // центральный гребень
            {
                VPath ridge = new VPath();
                ridge.MoveTo(-4f, 46f); ridge.LineTo(0f, 84f); ridge.LineTo(4f, 46f); ridge.Close();
                c.FillGrad(ridge, ACol(Hex(0xB8703A), 1f), ACol(Hex(0x6E3A1C), 1f), 46f, 84f);
                c.Stroke(ridge, ACol(dark, 0.9f), 2f, true);
            }

            // ---- сопло ----
            c.RoundRect(-14f, 60f, 14f, 74f, 4f, ACol(Hex(0x5A5048), 1f), true);
            c.RoundRect(-14f, 60f, 14f, 74f, 4f, ACol(dark, 0.9f), false, 2f);
            c.RoundRect(-11f, 66f, 11f, 74f, 3f, ACol(Hex(0x2A2018), 1f), true);
            for (int k = -1; k <= 1; k++) c.Line(k * 5f, 61f, k * 5f, 73f, ACol(Hex(0x2E2722), 0.8f), 1.5f);
            c.Circle(0f, 73f, 4.5f, ACol(warm, 0.75f));

            // ---- кормовое кольцо ----
            c.RoundRect(-18f, 52f, 18f, 61f, 3f, ACol(Hex(0x8A6A44), 1f), true);
            c.RoundRect(-18f, 52f, 18f, 61f, 3f, ACol(dark, 0.9f), false, 2f);
            for (int k = -2; k <= 2; k++) c.Circle(k * 7f, 56.5f, 1.3f, ACol(Hex(0x3A2412), 0.9f));

            // ---- основной корпус (ржаво-оранжевый) ----
            VPath bodyP = new VPath();
            bodyP.MoveTo(-24f, -40f);
            bodyP.LineTo(24f, -40f);
            bodyP.LineTo(24f, 50f);
            bodyP.LineTo(18f, 58f);
            bodyP.LineTo(-18f, 58f);
            bodyP.LineTo(-24f, 50f);
            bodyP.Close();
            c.FillGrad(bodyP, ACol(rustTop, 1f), ACol(rustBot, 1f), -40f, 58f);
            c.Stroke(bodyP, ACol(dark, 0.95f), 3f, true);
            // светотень по бокам
            c.RoundRect(-22f, -36f, -15f, 52f, 3f, ACol(Color.white, 0.13f), true);
            c.RoundRect(16f, -36f, 23f, 52f, 3f, ACol(Color.black, 0.20f), true);

            // ---- жёлуди: плотные ряды по всему корпусу ----
            for (int row = 0; row < 9; row++)
            {
                float cy = -29f + row * 9.7f;
                bool even = (row % 2) == 0;
                int cnt = even ? 5 : 4;
                for (int j = 0; j < cnt; j++)
                {
                    float cx = (even ? -18.4f : -13.8f) + j * 9.2f;
                    float jx = 0.9f * Mathf.Sin(row * 12.9898f + j * 78.233f);
                    float jy = 0.8f * Mathf.Cos(row * 39.3467f + j * 11.135f);
                    float rr = 5.15f + 0.35f * Mathf.Sin(row * 3.1f + j * 5.7f);
                    Acorn(c, cx + jx, cy + jy, rr, row * 31 + j);
                }
            }

            // ---- стальные бандажи поверх жёлудей ----
            float[] strapY = { -35f, 4f, 40f };
            for (int sI = 0; sI < strapY.Length; sI++)
            {
                float y0 = strapY[sI];
                c.RoundRect(-26f, y0, 26f, y0 + 6f, 2.5f, ACol(Hex(0x8E8478), 1f), true);
                c.RoundRect(-26f, y0, 26f, y0 + 6f, 2.5f, ACol(dark, 0.95f), false, 2f);
                c.RoundRect(-25f, y0 + 1.4f, 25f, y0 + 2.6f, 0.8f, ACol(Color.white, 0.25f), true);
                for (int k = -3; k <= 3; k++) c.Circle(k * 7.6f, y0 + 3.4f, 1.15f, ACol(Hex(0x3A3028), 0.95f));
            }

            // ---- тёмный ребристый переходник под носом ----
            c.RoundRect(-19f, -52f, 19f, -41f, 3f, ACol(Hex(0x6A635A), 1f), true);
            c.RoundRect(-19f, -52f, 19f, -41f, 3f, ACol(dark, 0.95f), false, 2f);
            for (int k = -4; k <= 4; k++) c.Line(k * 4.1f, -51f, k * 4.1f, -42f, ACol(Hex(0x2A2522), 0.9f), 1.6f);
            for (int k = -3; k <= 3; k++) c.Circle(k * 5.2f, -46.5f, 1.1f, ACol(Hex(0xA29888), 0.9f));

            // ---- нос-обтекатель: песочная медь, заострённый ----
            VPath nose = new VPath();
            nose.MoveTo(0f, -90f);
            nose.QuadTo(7f, -74f, 17f, -52f);
            nose.LineTo(-17f, -52f);
            nose.QuadTo(-7f, -74f, 0f, -90f);
            nose.Close();
            c.FillGrad(nose, ACol(noseTop, 1f), ACol(noseBot, 1f), -90f, -52f);
            c.Stroke(nose, ACol(dark, 0.95f), 2.5f, true);
            // блик и тень на носу
            c.RoundRect(-8f, -72f, -4f, -56f, 2f, ACol(Color.white, 0.30f), true);
            c.RoundRect(6f, -68f, 12f, -55f, 2f, ACol(Hex(0x3A2412), 0.28f), true);
            // кольцо-стык у основания носа
            c.RoundRect(-19f, -55f, 19f, -51f, 2f, ACol(Hex(0x5A4A3A), 1f), true);
            c.RoundRect(-19f, -55f, 19f, -51f, 2f, ACol(dark, 0.9f), false, 1.6f);
            // тёмный наконечник с кольцом (как на референсе)
            VPath cap = new VPath();
            cap.MoveTo(0f, -92f);
            cap.QuadTo(4.5f, -88f, 5.2f, -82f);
            cap.LineTo(-5.2f, -82f);
            cap.QuadTo(-4.5f, -88f, 0f, -92f);
            cap.Close();
            c.FillGrad(cap, ACol(Hex(0x3E3A36), 1f), ACol(Hex(0x171412), 1f), -92f, -82f);
            c.Stroke(cap, ACol(Hex(0x0E0C0A), 0.95f), 2f, true);
            c.Line(-6.5f, -82f, 6.5f, -82f, ACol(Hex(0x9A9288), 0.95f), 2.2f);
            c.Circle(0f, -90.5f, 2.0f, ACol(Hex(0xB8B0A4), 0.95f));

            // ---- выдвижные пушки (супер-режим) ----
            if (super)
            {
                float gx = 52f; // 40 + 12 * gunVis(1)
                for (int s = -1; s <= 1; s += 2)
                {
                    c.RoundRect(s * 22f, s * (gx - 4f), -4f, 22f, 5f, ACol(Hex(0x4E4A46), 1f), true);
                    c.RoundRect(s * 22f, s * (gx - 4f), -4f, 22f, 5f, ACol(warm, 0.85f), false, 2f);
                    c.RoundRect(s * (gx - 7f), s * (gx + 7f), -34f, 22f, 5f, ACol(Hex(0x3A3632), 1f), true);
                    c.RoundRect(s * (gx - 7f), s * (gx + 7f), -34f, 22f, 5f, ACol(warm, 0.95f), false, 2.5f);
                    c.RoundRect(s * (gx - 9f), s * (gx + 9f), -38f, -30f, 3f, ACol(Hex(0xFFB347), 0.95f), true);
                    c.RoundRect(s * (gx - 3.5f), s * (gx - 1.5f), -26f, 14f, 1.5f, ACol(Color.white, 0.35f), true);
                }
                // боевые полосы на корпусе
                c.RoundRect(-26f, -20f, 26f, -15f, 2f, ACol(Hex(0xFFA040), 0.85f), true);
                c.RoundRect(-26f, 24f, 26f, 29f, 2f, ACol(Hex(0xFFA040), 0.85f), true);
            }
        }

        // ================================================================ ПЛАМЯ (канон: len=104 от y=62)

        public static void DrawFlame(VCanvas c, Color glow)
        {
            float y0 = 62f, len = 104f;
            VPath outer = new VPath();
            outer.MoveTo(-15f, y0);
            outer.QuadTo(-20f, y0 + len * 0.45f, 0f, y0 + len);
            outer.QuadTo(20f, y0 + len * 0.45f, 15f, y0);
            outer.Close();
            c.Fill(outer, ACol(glow, 0.50f));

            VPath mid = new VPath();
            mid.MoveTo(-10f, y0);
            mid.QuadTo(-13f, y0 + len * 0.30f, 0f, y0 + len * 0.68f);
            mid.QuadTo(13f, y0 + len * 0.30f, 10f, y0);
            mid.Close();
            c.Fill(mid, ACol(Hex(0xFFC84A), 0.85f));

            VPath core = new VPath();
            core.MoveTo(-6f, y0);
            core.QuadTo(-7f, y0 + len * 0.18f, 0f, y0 + len * 0.42f);
            core.QuadTo(7f, y0 + len * 0.18f, 6f, y0);
            core.Close();
            c.Fill(core, ACol(Color.white, 0.9f));
        }

        // Гиперзвуковое пламя: вытянутое, плазменно-голубое с белым ядром (включается в суперрежиме)
        public static void DrawHyperFlame(VCanvas c)
        {
            float y0 = 62f, len = 104f;
            VPath outer = new VPath();
            outer.MoveTo(-17f, y0);
            outer.QuadTo(-24f, y0 + len * 0.50f, 0f, y0 + len);
            outer.QuadTo(24f, y0 + len * 0.50f, 17f, y0);
            outer.Close();
            c.Fill(outer, ACol(Hex(0x3FA8FF), 0.55f));

            VPath mid = new VPath();
            mid.MoveTo(-12f, y0);
            mid.QuadTo(-16f, y0 + len * 0.40f, 0f, y0 + len * 0.82f);
            mid.QuadTo(16f, y0 + len * 0.40f, 12f, y0);
            mid.Close();
            c.Fill(mid, ACol(Hex(0x7FE0FF), 0.88f));

            VPath inner = new VPath();
            inner.MoveTo(-7.5f, y0);
            inner.QuadTo(-9f, y0 + len * 0.26f, 0f, y0 + len * 0.56f);
            inner.QuadTo(9f, y0 + len * 0.26f, 7.5f, y0);
            inner.Close();
            c.Fill(inner, ACol(Hex(0xD8F6FF), 0.95f));

            VPath core = new VPath();
            core.MoveTo(-4f, y0);
            core.QuadTo(-4.8f, y0 + len * 0.14f, 0f, y0 + len * 0.34f);
            core.QuadTo(4.8f, y0 + len * 0.14f, 4f, y0);
            core.Close();
            c.Fill(core, ACol(Color.white, 0.96f));

            // плазмоиды-искры по бокам струи
            c.Circle(-12f, y0 + len * 0.46f, 3.2f, ACol(Hex(0x9FE8FF), 0.8f));
            c.Circle(13f, y0 + len * 0.60f, 2.6f, ACol(Hex(0x6FC8FF), 0.7f));
            c.Circle(0f, y0 + len * 0.90f, 3.0f, ACol(Hex(0xBFF2FF), 0.6f));
        }

        // ================================================================ ДРОНЫ (18 типов; координаты как в Android-арте, ось +Y — нос)

        static void RP(VCanvas c, float cx, float cy, float angDeg, float x, float y, out float ox, out float oy)
        {
            float a = angDeg * Mathf.Deg2Rad;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            ox = cx + x * ca - y * sa;
            oy = cy + x * sa + y * ca;
        }

        static void Poly(VCanvas c, Color col, Color stroke, float sw, bool closedStroke, params float[] xy)
        {
            VPath p = new VPath();
            for (int i = 0; i + 1 < xy.Length; i += 2)
            {
                if (i == 0) p.MoveTo(xy[i], xy[i + 1]); else p.LineTo(xy[i], xy[i + 1]);
            }
            if (col.a > 0f) c.Fill(p, col);
            if (stroke.a > 0f) c.Stroke(p, stroke, sw, closedStroke);
        }

        static void RegPoly(VCanvas c, int n, float ang0, float r, Color col, Color stroke, float sw)
        {
            VPath p = new VPath();
            for (int k = 0; k < n; k++)
            {
                float ang = ang0 + k * (Mathf.PI * 2f / n);
                float x = Mathf.Cos(ang) * r, y = Mathf.Sin(ang) * r;
                if (k == 0) p.MoveTo(x, y); else p.LineTo(x, y);
            }
            if (col.a > 0f) c.Fill(p, col);
            if (stroke.a > 0f) c.Stroke(p, stroke, sw, true);
        }

        public static void DrawDrone(VCanvas c, int type, float R, Color color, Color accent)
        {
            Color A = ACol(color, 1f);
            Color Ac = ACol(accent, 1f);
            Color W = Color.white;

            switch (type)
            {
                case 0: // СТРИЖ — быстрый перехватчик-дельта
                {
                    float w = 0.92f;
                    Poly(c, A, Ac, 2.5f, true,
                        0f, R * 1.02f,
                        R * 0.95f * w, -R * 0.72f,
                        R * 0.28f, -R * 0.50f,
                        0f, -R * 0.88f,
                        -R * 0.28f, -R * 0.50f,
                        -R * 0.95f * w, -R * 0.72f);
                    Poly(c, Darken(color, 0.55f), ACol(Ac, 0f), 0f, false,
                        0f, R * 0.92f,
                        R * 0.24f, -R * 0.38f,
                        R * 0.15f, -R * 0.80f,
                        -R * 0.15f, -R * 0.80f,
                        -R * 0.24f, -R * 0.38f);
                    c.Circle(0f, R * 0.42f, R * 0.13f, W);
                    c.Circle(0f, -R * 0.84f, R * 0.12f, ACol(accent, 0.9f));
                    break;
                }
                case 1: // ШЕРШЕНЬ — мини-оса с машущими крыльями
                {
                    float flap = 0.82f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Poly(c, ACol(color, 0.85f), ACol(Ac, 0f), 0f, false,
                            s * R * 0.18f, -R * 0.10f,
                            s * R * 1.25f, -R * 0.70f * flap,
                            s * R * 0.52f, R * 0.42f);
                    }
                    Poly(c, A, Ac, 2f, true,
                        0f, R * 1.02f,
                        R * 0.46f, -R * 0.50f,
                        -R * 0.46f, -R * 0.50f);
                    c.Circle(0f, R * 0.50f, R * 0.16f, Ac);
                    c.Circle(0f, R * 0.50f, R * 0.07f, W);
                    break;
                }
                case 2: // КОРШУН — винтокрылый разведчик
                {
                    VPath ring = new VPath();
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        float rr = (k % 2 == 0) ? R * 1.12f : R * 0.96f;
                        if (k == 0) ring.MoveTo(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr);
                        else ring.LineTo(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr);
                    }
                    c.Stroke(ring, A, R * 0.20f, true);
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * 2.094f;
                        c.Line(0f, 0f, Mathf.Cos(ang) * R * 0.92f, Mathf.Sin(ang) * R * 0.92f, ACol(accent, 0.55f), 3f);
                    }
                    c.Circle(0f, 0f, R * 0.42f, A);
                    c.CircleStroke(0f, 0f, R * 0.42f, Ac, 3f);
                    c.Circle(0f, 0f, R * 0.18f, W);
                    break;
                }
                case 3: // ГРАЧ — тяжёлый двухбалочный носитель
                {
                    Poly(c, Darken(color, 0.65f), ACol(Ac, 0f), 0f, false,
                        -R * 0.95f, R * 0.12f,
                        R * 0.95f, R * 0.12f,
                        R * 0.80f, -R * 0.24f,
                        -R * 0.80f, -R * 0.24f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        c.RoundRect(s * R * 0.62f - R * 0.10f, -R * 0.70f, s * R * 0.62f + R * 0.10f, R * 0.55f, 4f, A, true);
                        c.RoundRect(s * R * 0.62f - R * 0.22f, R * 0.15f, s * R * 0.62f + R * 0.22f, R * 0.62f, 5f, ACol(accent, 0.85f), true);
                    }
                    VPath hull = new VPath();
                    hull.MoveTo(0f, R * 0.95f);
                    hull.QuadTo(R * 0.34f, R * 0.55f, R * 0.36f, -R * 0.10f);
                    hull.LineTo(R * 0.30f, -R * 0.86f);
                    hull.LineTo(-R * 0.30f, -R * 0.86f);
                    hull.LineTo(-R * 0.36f, -R * 0.10f);
                    hull.QuadTo(-R * 0.34f, R * 0.55f, 0f, R * 0.95f);
                    hull.Close();
                    c.Fill(hull, A);
                    c.Stroke(hull, Ac, 2.5f, true);
                    c.Circle(0f, R * 0.40f, R * 0.16f * 0.8f, Ac);
                    c.Circle(0f, R * 0.40f, R * 0.07f, W);
                    break;
                }
                case 4: // ДРОТИК — барражирующий боеприпас
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = Mathf.PI / 4f + k * Mathf.PI / 2f;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        Poly(c, Darken(color, 0.7f), ACol(Ac, 0f), 0f, false,
                            dx * R * 0.25f, dy * R * 0.25f,
                            dx * R * 1.05f, dy * R * 1.05f,
                            dx * R * 0.25f - dy * R * 0.30f, dy * R * 0.25f + dx * R * 0.30f);
                    }
                    Poly(c, A, Ac, 2.5f, true,
                        0f, R * 1.30f,
                        R * 0.24f, R * 0.20f,
                        R * 0.18f, -R * 0.75f,
                        -R * 0.18f, -R * 0.75f,
                        -R * 0.24f, R * 0.20f);
                    for (int k = 0; k < 2; k++)
                    {
                        float y = -R * 0.10f - k * R * 0.28f;
                        c.Line(-R * 0.14f, y, R * 0.14f, y, ACol(accent, 0.8f), 2.5f);
                    }
                    c.Circle(0f, R * 0.62f, R * 0.12f, W);
                    break;
                }
                case 5: // ЗУБР — бронированный
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Poly(c, Darken(color, 0.6f), ACol(accent, 0.7f), 2f, true,
                            s * R * 0.55f, R * 0.55f,
                            s * R * 1.05f, R * 0.10f,
                            s * R * 1.05f, -R * 0.45f,
                            s * R * 0.55f, -R * 0.75f);
                    }
                    RegPoly(c, 8, Mathf.PI / 8f, R * 0.72f, A, Ac, 6f);
                    c.Circle(0f, 0f, R * 0.28f, Ac);
                    c.Circle(0f, 0f, R * 0.12f, W);
                    break;
                }
                case 6: // ПРИЗРАК — гранёный стелс-ромб
                {
                    float flick = 0.55f;
                    Poly(c, ACol(color, 0.32f), ACol(accent, 0.55f + 0.45f * flick), 2.5f, true,
                        0f, R * 1.05f,
                        R * 0.72f, R * 0.10f,
                        R * 0.45f, -R * 0.85f,
                        -R * 0.45f, -R * 0.85f,
                        -R * 0.72f, R * 0.10f);
                    c.Line(0f, R * 1.05f, 0f, -R * 0.85f, ACol(accent, 0.4f), 1.5f);
                    c.Line(-R * 0.72f, R * 0.10f, R * 0.72f, R * 0.10f, ACol(accent, 0.35f), 1.5f);
                    Poly(c, ACol(accent, 0.50f + 0.50f * flick), ACol(Ac, 0f), 0f, false,
                        0f, R * 0.50f,
                        R * 0.26f, R * 0.05f,
                        0f, -R * 0.42f,
                        -R * 0.26f, R * 0.05f);
                    c.Circle(0f, R * 0.05f, R * 0.09f, W);
                    break;
                }
                case 7: // ЖАЛО — мина
                {
                    float pulse = 0.8f;
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        c.Line(dx * R * 0.55f, dy * R * 0.55f, dx * R * 1.25f, dy * R * 1.25f, A, 4f);
                    }
                    c.Circle(0f, 0f, R * 0.66f * pulse, A);
                    c.CircleStroke(0f, 0f, R * 0.66f * pulse, Ac, 2.5f);
                    c.Circle(0f, 0f, R * 0.26f, Ac);
                    break;
                }
                case 8: // ОВОД — компактный мультироторный
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float sx = (k % 2 == 0) ? -1f : 1f;
                        float sy = (k < 2) ? -1f : 1f;
                        float rx = sx * R * 0.72f, ry = sy * R * 0.72f;
                        c.Line(0f, 0f, rx, ry, ACol(color, 0.6f), R * 0.12f);
                        c.CircleStroke(rx, ry, R * 0.40f, ACol(color, 0.85f), 2.5f);
                        float ang = k * 40f;
                        float x0, y0, x1, y1, x2, y2, x3, y3;
                        RP(c, rx, ry, ang, -R * 0.36f, 0f, out x0, out y0);
                        RP(c, rx, ry, ang, R * 0.36f, 0f, out x1, out y1);
                        c.Line(x0, y0, x1, y1, ACol(accent, 0.8f), 2f);
                        RP(c, rx, ry, ang, 0f, -R * 0.36f, out x0, out y0);
                        RP(c, rx, ry, ang, 0f, R * 0.36f, out x2, out y2);
                        c.Line(x0, y0, x2, y2, ACol(accent, 0.55f), 2f);
                    }
                    c.Circle(0f, 0f, R * 0.44f, A);
                    c.CircleStroke(0f, 0f, R * 0.44f, Ac, 2.5f);
                    c.Circle(0f, R * 0.14f, R * 0.16f, W);
                    break;
                }
                case 9: // ПЛАНЕР — крылатый
                {
                    float wob = 0.94f;
                    Poly(c, A, Ac, 2.5f, true,
                        0f, R * 1.05f,
                        R * 1.35f * wob, -R * 0.35f,
                        R * 0.35f, -R * 0.55f,
                        0f, -R * 0.95f,
                        -R * 0.35f, -R * 0.55f,
                        -R * 1.35f * wob, -R * 0.35f);
                    c.Line(0f, -R * 0.55f, 0f, -R * 1.15f, ACol(accent, 0.75f), 3f);
                    c.Circle(0f, R * 0.22f, R * 0.20f, Ac);
                    c.Circle(0f, R * 0.22f, R * 0.09f, W);
                    break;
                }
                case 10: // ВЕЕР — платформа с тремя стволами
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        float a1 = k * 0.42f;
                        float bx = Mathf.Sin(a1) * R * 0.95f, by = Mathf.Cos(a1) * R * 0.95f;
                        c.Line(0f, R * 0.20f, bx, by, Ac, R * 0.14f);
                        c.Circle(bx, by, R * 0.10f, A);
                    }
                    c.RoundRect(-R * 0.52f, -R * 0.78f, R * 0.52f, R * 0.38f, R * 0.16f, A, true);
                    c.RoundRect(-R * 0.52f, -R * 0.72f, R * 0.52f, R * 0.38f, R * 0.16f, Ac, false, 2.5f);
                    c.Line(-R * 0.50f, -R * 0.30f, -R * 0.95f, -R * 0.62f, ACol(accent, 0.75f), 3f);
                    c.Line(R * 0.50f, -R * 0.30f, R * 0.95f, -R * 0.62f, ACol(accent, 0.75f), 3f);
                    float pulse = 0.75f;
                    c.Circle(0f, R * 0.02f, R * 0.20f * pulse, Ac);
                    c.Circle(0f, R * 0.02f, R * 0.08f, W);
                    break;
                }
                case 11: // ПИЛА — дисковый перехватчик с зубьями
                {
                    VPath blade = new VPath();
                    int n = 10;
                    for (int k = 0; k < n * 2; k++)
                    {
                        float ang = k * Mathf.PI / n;
                        float rr = (k % 2 == 0) ? R * 1.05f : R * 0.74f;
                        float x = Mathf.Cos(ang) * rr, y = Mathf.Sin(ang) * rr;
                        if (k == 0) blade.MoveTo(x, y); else blade.LineTo(x, y);
                    }
                    c.Fill(blade, ACol(color, 0.9f));
                    c.Stroke(blade, Ac, 2.5f, true);
                    c.Circle(0f, 0f, R * 0.56f, Darken(color, 0.5f));
                    c.CircleStroke(0f, 0f, R * 0.56f, ACol(accent, 0.8f), 2f);
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * 2.094f;
                        c.Line(0f, 0f, Mathf.Cos(ang) * R * 0.48f, Mathf.Sin(ang) * R * 0.48f, ACol(accent, 0.6f), 3f);
                    }
                    c.Circle(0f, 0f, R * 0.20f, Ac);
                    c.Circle(0f, 0f, R * 0.09f, W);
                    break;
                }
                case 12: // МИМИК — обратная стреловидность
                {
                    float wob = 0.93f;
                    Poly(c, A, Ac, 2.5f, true,
                        0f, R * 1.05f,
                        R * 0.42f, R * 0.20f,
                        R * 1.15f * wob, -R * 0.55f,
                        R * 0.30f, -R * 0.40f,
                        0f, -R * 0.95f,
                        -R * 0.30f, -R * 0.40f,
                        -R * 1.15f * wob, -R * 0.55f,
                        -R * 0.42f, R * 0.20f);
                    float scan = 0.6f;
                    c.Circle(0f, R * 0.30f, R * 0.22f, ACol(accent, scan));
                    c.Circle(0f, R * 0.30f, R * 0.09f, W);
                    c.Line(0f, -R * 0.20f, 0f, -R * 0.85f, ACol(accent, 0.6f), 2.5f);
                    break;
                }
                case 13: // ГРОЗА — тяжёлая платформа с шестью разрядниками
                {
                    float pulse = 0.75f;
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * Mathf.PI / 3f;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        c.Line(dx * R * 0.55f, dy * R * 0.55f, dx * R * 0.92f, dy * R * 0.92f, A, R * 0.16f);
                        c.Circle(dx * R * 0.92f, dy * R * 0.92f, R * 0.13f, ACol(accent, 0.6f + 0.4f * pulse));
                    }
                    RegPoly(c, 6, Mathf.PI / 6f, R * 0.70f, Darken(color, 0.7f), Ac, 3.5f);
                    c.Circle(0f, 0f, R * 0.34f * pulse, Ac);
                    c.Circle(0f, 0f, R * 0.15f, W);
                    break;
                }
                case 14: // БУРЕВЕСТНИК — летающее крыло-авианосец
                {
                    float pulse = 0.9f;
                    Poly(c, A, Ac, 8f, true,
                        0f, R * 0.98f,
                        R * 0.42f, R * 0.35f,
                        R * 1.18f, -R * 0.20f,
                        R * 0.86f, -R * 0.78f,
                        R * 0.20f, -R * 0.60f,
                        0f, -R * 0.92f,
                        -R * 0.20f, -R * 0.60f,
                        -R * 0.86f, -R * 0.78f,
                        -R * 1.18f, -R * 0.20f,
                        -R * 0.42f, R * 0.35f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        c.RoundRect(s * R * 0.55f - R * 0.16f, -R * 0.30f, s * R * 0.55f + R * 0.16f, R * 0.55f, 8f, Darken(color, 0.5f), true);
                        c.RoundRect(s * R * 0.55f - R * 0.16f, -R * 0.30f, s * R * 0.55f + R * 0.16f, R * 0.55f, 8f, ACol(accent, 0.85f), false, 3f);
                        c.Circle(s * R * 0.55f, R * 0.42f, R * 0.14f * pulse, Ac);
                    }
                    c.RoundRect(-R * 0.26f, -R * 0.30f, R * 0.26f, R * 0.48f, 8f, Darken(color, 0.45f), true);
                    c.RoundRect(-R * 0.26f, -R * 0.30f, R * 0.26f, R * 0.48f, 8f, Ac, false, 3f);
                    c.Circle(0f, R * 0.10f, R * 0.22f * pulse, Ac);
                    c.Circle(0f, R * 0.10f, R * 0.10f * pulse, W);
                    break;
                }
                case 15: // ТАЙФУН — восьмиугольная орудийная платформа
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * Mathf.PI / 2f;
                        float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                        c.Line(dx * R * 0.40f, dy * R * 0.40f, dx * R * 0.86f, dy * R * 0.86f, Darken(color, 0.55f), R * 0.26f);
                        c.Circle(dx * R * 0.86f, dy * R * 0.86f, R * 0.14f, Ac);
                    }
                    RegPoly(c, 8, 0f, R * 0.86f, A, Ac, 9f);
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * 2.094f;
                        c.Circle(Mathf.Cos(ang) * R * 0.50f, Mathf.Sin(ang) * R * 0.50f, R * 0.15f, ACol(accent, 0.85f));
                    }
                    c.Circle(0f, 0f, R * 0.30f, Darken(color, 0.5f));
                    c.Circle(0f, 0f, R * 0.18f, W);
                    break;
                }
                case 16: // ЦЕППЕЛИН — тяжёлый дирижабль-флагман
                {
                    float pulse = 0.88f;
                    VPath hull = new VPath();
                    hull.MoveTo(0f, R * 1.10f);
                    hull.QuadTo(R * 0.62f, R * 0.62f, R * 0.58f, 0f);
                    hull.QuadTo(R * 0.52f, -R * 0.78f, 0f, -R * 1.02f);
                    hull.QuadTo(-R * 0.52f, -R * 0.78f, -R * 0.58f, 0f);
                    hull.QuadTo(-R * 0.62f, R * 0.62f, 0f, R * 1.10f);
                    hull.Close();
                    c.Fill(hull, A);
                    c.Stroke(hull, Ac, 8f, true);
                    for (int k = -2; k <= 2; k++)
                    {
                        float y = k * R * 0.32f;
                        float w = R * 0.56f * (1f - 0.18f * Mathf.Abs(k) * 0.5f);
                        c.Line(-w, y, w, y, ACol(Darken(color, 0.55f), 0.9f), 4f);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int yy = -1; yy <= 1; yy += 2)
                        {
                            float rx = s * R * 0.72f, ry = yy * R * 0.42f;
                            c.Line(s * R * 0.52f, ry, rx, ry, ACol(accent, 0.7f), 3f);
                            c.Circle(rx, ry, R * 0.26f, Darken(color, 0.6f));
                            c.CircleStroke(rx, ry, R * 0.26f, ACol(accent, 0.8f), 2.5f);
                            c.Line(rx - R * 0.24f, ry, rx + R * 0.24f, ry, Ac, 3f);
                        }
                    }
                    c.Circle(0f, R * 0.10f, R * 0.30f * pulse, Darken(color, 0.45f));
                    c.Circle(0f, R * 0.10f, R * 0.20f * pulse, Ac);
                    c.Circle(0f, R * 0.10f, R * 0.09f * pulse, W);
                    break;
                }
                default: // 17 — ЗЕЛЁНЫЙ: низкоплан с толкающим винтом
                {
                    float pulse = 0.9f;
                    Poly(c, A, Ac, 6f, true,
                        -R * 1.30f, -R * 0.18f,
                        -R * 0.30f, R * 0.10f,
                        R * 0.30f, R * 0.10f,
                        R * 1.30f, -R * 0.18f,
                        R * 1.30f, -R * 0.36f,
                        R * 0.30f, -R * 0.10f,
                        -R * 0.30f, -R * 0.10f,
                        -R * 1.30f, -R * 0.36f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        c.Line(s * R * 1.30f, -R * 0.18f, s * R * 1.30f, -R * 0.36f, Darken(color, 0.5f), 8f);
                        c.RoundRect(s * R * 0.52f - R * 0.07f, -R * 0.08f, s * R * 0.52f + R * 0.07f, R * 0.26f, 4f, Darken(color, 0.4f), true);
                    }
                    VPath hull = new VPath();
                    hull.MoveTo(0f, R * 1.12f);
                    hull.QuadTo(R * 0.26f, R * 0.70f, R * 0.28f, R * 0.05f);
                    hull.QuadTo(R * 0.26f, -R * 0.62f, R * 0.14f, -R * 0.92f);
                    hull.LineTo(-R * 0.14f, -R * 0.92f);
                    hull.QuadTo(-R * 0.26f, -R * 0.62f, -R * 0.28f, R * 0.05f);
                    hull.QuadTo(-R * 0.26f, R * 0.70f, 0f, R * 1.12f);
                    hull.Close();
                    c.Fill(hull, A);
                    c.Stroke(hull, Ac, 6f, true);
                    c.RoundRect(-R * 0.16f, R * 0.34f, R * 0.16f, R * 0.66f, 6f, Darken(color, 0.55f), true);
                    c.Circle(0f, R * 0.50f, R * 0.10f * pulse, Ac);
                    for (int s = -1; s <= 1; s += 2)
                        c.Line(s * R * 0.18f, -R * 0.55f, s * R * 0.62f, -R * 1.02f, Darken(color, 0.45f), R * 0.14f);
                    // толкающий винт
                    c.Line(-R * 0.52f, -R * 0.98f, R * 0.52f, -R * 0.98f, ACol(accent, 0.85f), R * 0.10f);
                    c.Line(0f, -R * 0.98f - R * 0.52f, 0f, -R * 0.98f + R * 0.52f, ACol(accent, 0.5f), R * 0.08f);
                    c.Circle(0f, -R * 0.98f, R * 0.12f, W);
                    break;
                }
            }
        }

        // ================================================================ ГЕНЕРАЦИЯ

        public static void Generate()
        {
            string dir = Path.Combine(Application.dataPath, "Resources/sprites");
            Directory.CreateDirectory(dir);
            List<Texture2D> preview = new List<Texture2D>();

            // дроны: канвас 3R x 3R (нос вверх), R=96 для обычных, 160 для боссов
            for (int t = 0; t < 18; t++)
            {
                float R = t >= 14 ? 160f : 96f;
                float half = R * 1.5f;
                int size = Mathf.RoundToInt(2f * half);
                VCanvas c = new VCanvas(size, size, -half, 0f, true, half, 1f);
                Color col = DR_COLOR[t];
                DrawDrone(c, t, R, col, Mix(col, Color.white, 0.55f));
                // тёмная обводка силуэта — дроны и боссы читаются на любом фоне
                c.Outline(ACol(Hex(0x0B1016), 0.95f), Mathf.Max(2.5f, R * 0.032f));
                Texture2D tex = SaveSprite(c, "drone_" + t.ToString("00"), dir);
                preview.Add(tex);
            }

            // герой: сетка x[-64..64], y[-92..92], масштаб 2x -> 256x368
            for (int i = 0; i < 5; i++)
            {
                for (int sup = 0; sup < 2; sup++)
                {
                    Color body = Mix(Hex(0xE6EEFF), THEME_ORB[i], sup == 1 ? 0.35f : 0.12f);
                    Color glow = sup == 1 ? Mix(THEME_ACCENT[i], Color.white, 0.35f) : THEME_ACCENT[i];
                    VCanvas c = new VCanvas(256, 368, -64f, -92f, false, 0f, 2f);
                    DrawHero(c, body, glow, sup == 1);
                    Texture2D tex = SaveSprite(c, sup == 1 ? ("hero_" + i + "_sup") : ("hero_" + i), dir);
                    if (sup == 0) preview.Add(tex);
                }
            }

            // пламя: сетка x[-20..20], y[62..166], масштаб 2x -> 80x208
            for (int i = 0; i < 5; i++)
            {
                VCanvas c = new VCanvas(80, 208, -20f, 62f, false, 0f, 2f);
                DrawFlame(c, Hex(0xFF9A3C));
                SaveSprite(c, "flame_" + i, dir);
                VCanvas c2 = new VCanvas(80, 208, -20f, 62f, false, 0f, 2f);
                DrawHyperFlame(c2);
                SaveSprite(c2, "flame_s" + i, dir);
            }

            AssetDatabaseRefresh();
            SavePreviewSheet(preview);
            Debug.Log("ORESHNIK_ARTGEN: done, sprites=" + preview.Count);
        }

        static void AssetDatabaseRefresh()
        {
#if UNITY_EDITOR
            UnityEditor.AssetDatabase.Refresh();
#endif
        }

        static Texture2D SaveSprite(VCanvas c, string name, string dir)
        {
            // Вертикальный переворот: буфер строится в координатах арта (Y вниз),
            // а текстура Unity хранит строку 0 снизу. После флипа спрайт отображается
            // «как задумано»: нос — вверх при угле поворота 0.
            for (int y = 0; y < c.H / 2; y++)
            {
                int y2 = c.H - 1 - y;
                for (int x = 0; x < c.W; x++)
                {
                    int a = y * c.W + x, b = y2 * c.W + x;
                    Color tmp = c.buf[a];
                    c.buf[a] = c.buf[b];
                    c.buf[b] = tmp;
                }
            }
            Texture2D t = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false);
            t.SetPixels(c.buf);
            t.Apply();
            byte[] png = t.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(dir, name + ".bytes"), png);
            return t;
        }

        // Контактный лист для визуальной проверки
        static void SavePreviewSheet(List<Texture2D> preview)
        {
            const int cell = 220, cols = 9;
            int rows = Mathf.CeilToInt(preview.Count / (float)cols);
            int sw = cols * cell, sh = rows * cell;
            Color[] sheet = new Color[sw * sh];
            Color bg = new Color(0.05f, 0.07f, 0.12f, 1f);
            for (int i = 0; i < sheet.Length; i++) sheet[i] = bg;
            for (int i = 0; i < preview.Count; i++)
            {
                int cx = (i % cols) * cell, cy = (i / cols) * cell;
                BlitScaled(sheet, sw, sh, cx, cy, cell, cell, preview[i]);
            }
            Texture2D t = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
            t.SetPixels(sheet);
            t.Apply();
            string pdir = "C:/Users/4918~1/AppData/Local/Temp/gigatool/sprites_preview";
            Directory.CreateDirectory(pdir);
            File.WriteAllBytes(Path.Combine(pdir, "sheet.png"), t.EncodeToPNG());
            for (int i = 0; i < preview.Count; i++)
                File.WriteAllBytes(Path.Combine(pdir, "p_" + i.ToString("00") + ".png"), preview[i].EncodeToPNG());
        }

        static void BlitScaled(Color[] sheet, int SW, int SH, int x0, int y0, int cw, int ch, Texture2D src)
        {
            Color[] sp = src.GetPixels();
            int w = src.width, h = src.height;
            float k = Mathf.Min((cw - 10f) / w, (ch - 10f) / h);
            int dw = Mathf.Max(1, Mathf.RoundToInt(w * k)), dh = Mathf.Max(1, Mathf.RoundToInt(h * k));
            int ox = x0 + (cw - dw) / 2, oy = y0 + (ch - dh) / 2;
            for (int y = 0; y < dh; y++)
                for (int x = 0; x < dw; x++)
                {
                    float u = (x + 0.5f) / dw * w - 0.5f, v = (y + 0.5f) / dh * h - 0.5f;
                    int ix = Mathf.Clamp(Mathf.RoundToInt(u), 0, w - 1), iy = Mathf.Clamp(Mathf.RoundToInt(v), 0, h - 1);
                    Color c = sp[iy * w + ix];
                    int sx = ox + x, sy = oy + y;
                    if (sx < 0 || sy < 0 || sx >= SW || sy >= SH) continue;
                    Color d = sheet[sy * SW + sx];
                    float a = c.a;
                    sheet[sy * SW + sx] = new Color(d.r + (c.r - d.r) * a, d.g + (c.g - d.g) * a, d.b + (c.b - d.b) * a, 1f);
                }
        }
    }
}
