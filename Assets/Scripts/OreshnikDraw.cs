using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    /// <summary>
    /// Примитивы немедленной отрисовки (OnGUI) в виртуальных пикселях 1080x1920.
    /// GUI-координаты имеют Y вниз — как в Android Canvas.
    /// </summary>
    public static class Draw
    {
        static Texture2D _white, _circle, _soft, _ring, _diamond, _tri, _grad;
        static readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();

        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    _white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    _white.Apply();
                    _white.wrapMode = TextureWrapMode.Clamp;
                }
                return _white;
            }
        }

        static Texture2D Make(int n, System.Func<float, float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f;
                    float v = (y + 0.5f) / n * 2f - 1f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f(u, v)));
                }
            }
            t.SetPixels(px);
            t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static Texture2D CircleTex
        {
            get
            {
                if (_circle == null) _circle = Make(64, (u, v) => (1f - Mathf.Sqrt(u * u + v * v)) / 0.07f);
                return _circle;
            }
        }
        static Texture2D SoftTex
        {
            get
            {
                if (_soft == null) _soft = Make(64, (u, v) => { float a = 1f - Mathf.Sqrt(u * u + v * v); return a <= 0f ? 0f : a * a; });
                return _soft;
            }
        }
        static Texture2D RingTex
        {
            get
            {
                if (_ring == null) _ring = Make(64, (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return (0.15f - Mathf.Abs(r - 0.85f)) / 0.08f; });
                return _ring;
            }
        }
        static Texture2D DiamondTex
        {
            get
            {
                if (_diamond == null) _diamond = Make(64, (u, v) => (1f - (Mathf.Abs(u) + Mathf.Abs(v))) / 0.08f);
                return _diamond;
            }
        }
        static Texture2D TriTex
        {
            get
            {
                if (_tri == null) _tri = Make(64, (u, v) => ((v + 1f) * 0.5f - Mathf.Abs(u)) / 0.08f);
                return _tri;
            }
        }

        // ---------------- заливки ----------------

        public static void Blit(float x, float y, float w, float h, Texture2D tex, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), tex);
            GUI.color = old;
        }

        /// <summary>Рисует часть текстуры (uv в долях 0..1) в прямоугольник (x, y, w, h).</summary>
        public static void BlitUV(float x, float y, float w, float h, Texture2D tex, Rect uv, Color c)
        {
            if (tex == null) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), tex, uv);
            GUI.color = old;
        }

        /// <summary>Рисует текстуру прямоугольником (left, top, w, h), повёрнутую вокруг (pivotX, pivotY) на angleDeg.</summary>
        public static void ImageRect(Texture2D tex, float left, float top, float w, float h, float pivotX, float pivotY, float angleDeg, Color tint)
        {
            if (tex == null) return;
            Matrix4x4 m = GUI.matrix;
            if (angleDeg != 0f) RotateAround(angleDeg, pivotX, pivotY);
            Blit(left, top, w, h, tex, tint);
            GUI.matrix = m;
        }

        public static void Rect(float x0, float y0, float x1, float y1, Color c)
        {
            if (x1 < x0) { float t = x0; x0 = x1; x1 = t; }
            if (y1 < y0) { float t = y0; y0 = y1; y1 = t; }
            if (x1 - x0 <= 0f || y1 - y0 <= 0f) return;
            Blit(x0, y0, x1 - x0, y1 - y0, White, c);
        }

        public static void Circle(float cx, float cy, float r, Color c)
        {
            if (r <= 0f) return;
            Blit(cx - r, cy - r, r * 2f, r * 2f, CircleTex, c);
        }

        public static void Soft(float cx, float cy, float r, Color c)
        {
            if (r <= 0f) return;
            Blit(cx - r, cy - r, r * 2f, r * 2f, SoftTex, c);
        }

        /// <summary>Кольцо-обводка: внешний радиус r.</summary>
        public static void StrokeCircle(float cx, float cy, float r, Color c)
        {
            if (r <= 0f) return;
            float rr = r / 0.85f;
            Blit(cx - rr, cy - rr, rr * 2f, rr * 2f, RingTex, c);
        }

        /// <summary>Дуга: углы в градусах, 0 — вправо, по часовой (Y вниз). Рисуется отрезками.</summary>
        public static void Arc(float cx, float cy, float r, float startDeg, float sweepDeg, float width, Color c)
        {
            if (r <= 0f || Mathf.Abs(sweepDeg) < 0.5f) return;
            int steps = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(sweepDeg) / 7f));
            float step = sweepDeg / steps;
            float a0 = startDeg * Mathf.Deg2Rad;
            float px = cx + Mathf.Cos(a0) * r, py = cy + Mathf.Sin(a0) * r;
            for (int i = 1; i <= steps; i++)
            {
                float a = (startDeg + step * i) * Mathf.Deg2Rad;
                float qx = cx + Mathf.Cos(a) * r, qy = cy + Mathf.Sin(a) * r;
                Line(px, py, qx, qy, width, c);
                px = qx; py = qy;
            }
        }

        public static void Diamond(float cx, float cy, float diag, Color c)
        {
            float h = diag * 0.5f;
            Blit(cx - h, cy - h, diag, diag, DiamondTex, c);
        }

        public static void Tri(float cx, float cy, float size, Color c)
        {
            Blit(cx - size * 0.5f, cy - size * 0.5f, size, size, TriTex, c);
        }

        /// <summary>
        /// Поворот GUI вокруг точки в ВИРТУАЛЬНЫХ координатах (1080x1920).
        /// GUIUtility.RotateAroundPivot работает в экранных координатах, поэтому пивот
        /// пересчитывается через текущую GUI.matrix (учитывает letterbox-смещение и масштаб).
        /// </summary>
        public static void RotateAround(float angleDeg, float px, float py)
        {
            Vector3 sp = GUI.matrix.MultiplyPoint3x4(new Vector3(px, py, 0f));
            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(sp.x, sp.y));
        }

        public static void RotateAround(float angleDeg, Vector2 localPivot)
        {
            RotateAround(angleDeg, localPivot.x, localPivot.y);
        }

        public static void Line(float x0, float y0, float x1, float y1, float w, Color c)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            Matrix4x4 m = GUI.matrix;
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            RotateAround(ang, x0, y0);
            Rect(x0, y0 - w * 0.5f, x0 + len, y0 + w * 0.5f, c);
            GUI.matrix = m;
        }

        static Texture2D _g2;

        public static void VGrad(float x0, float y0, float x1, float y1, Color top, Color bottom)
        {
            if (_g2 == null)
            {
                _g2 = new Texture2D(1, 32, TextureFormat.RGBA32, false);
                _g2.wrapMode = TextureWrapMode.Clamp;
            }
            int h = _g2.height;
            var px = new Color[h];
            for (int i = 0; i < h; i++) px[i] = Color.Lerp(bottom, top, i / (h - 1f));
            _g2.SetPixels(px);
            _g2.Apply();
            Blit(x0, y0, x1 - x0, y1 - y0, _g2, Color.white);
        }

        // ---------------- мягкий пиксельный камуфляж и скан-линии (кибер-военный стиль) ----------------

        static Texture2D _camo;

        static Texture2D CamoTex
        {
            get
            {
                if (_camo != null) return _camo;
                const int cells = 8, cs = 12;
                int size = cells * cs;
                // Приглушённая военная палитра (олива, хаки, бурый, тёмно-зелёный)
                Color[] pal = {
                    new Color(0.24f, 0.29f, 0.17f, 1f),
                    new Color(0.35f, 0.42f, 0.22f, 1f),
                    new Color(0.45f, 0.52f, 0.27f, 1f),
                    new Color(0.64f, 0.56f, 0.32f, 1f),
                    new Color(0.30f, 0.24f, 0.15f, 1f),
                };
                int[,] cid = new int[cells, cells];
                System.Random rnd = new System.Random(7331);
                for (int y = 0; y < cells; y++)
                {
                    for (int x = 0; x < cells; x++)
                    {
                        int r = rnd.Next(100);
                        int c = r < 24 ? 4 : (r < 48 ? 0 : (r < 70 ? 1 : (r < 88 ? 3 : 2)));
                        if ((x > 0 || y > 0) && rnd.Next(100) < 40)
                        {
                            if (y > 0 && (x == 0 || rnd.Next(2) == 0)) c = cid[x, y - 1];
                            else c = cid[Mathf.Max(0, x - 1), y];
                        }
                        cid[x, y] = c;
                    }
                }
                _camo = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] px = new Color[size * size];
                for (int py = 0; py < size; py++)
                    for (int px_ = 0; px_ < size; px_++)
                        px[py * size + px_] = pal[cid[px_ / cs, py / cs]];
                _camo.SetPixels(px);
                _camo.Apply();
                _camo.wrapMode = TextureWrapMode.Repeat;
                _camo.filterMode = FilterMode.Bilinear;
                return _camo;
            }
        }

        /// <summary>Тайлит мягкий пиксельный камуфляж (низкий контраст, билинейное сглаживание).</summary>
        public static void TileCamo(float x, float y, float w, float h, Color tint, float tilePx = 132f)
        {
            if (w <= 0f || h <= 0f) return;
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), CamoTex, new Rect(0f, 0f, w / tilePx, h / tilePx));
            GUI.color = old;
        }

        static Texture2D _scan;

        /// <summary>Тонкие горизонтальные скан-линии (кибер-эффект), тайлится текстурой.</summary>
        public static void Scanlines(float x, float y, float w, float h, float alpha)
        {
            if (alpha <= 0f || w <= 0f || h <= 0f) return;
            if (_scan == null)
            {
                _scan = new Texture2D(2, 8, TextureFormat.RGBA32, false);
                Color[] px = new Color[16];
                for (int i = 0; i < 16; i++)
                {
                    int row = i / 2;
                    px[i] = new Color(1f, 1f, 1f, row >= 6 ? 1f : 0f);
                }
                _scan.SetPixels(px);
                _scan.Apply();
                _scan.wrapMode = TextureWrapMode.Repeat;
                _scan.filterMode = FilterMode.Bilinear;
            }
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), _scan, new Rect(0f, 0f, 1f, h / 8f));
            GUI.color = old;
        }

        // ---------------- текст ----------------

        static GUIStyle Style(float size, bool bold, int align)
        {
            int key = ((int)(size * 10f) << 4) | (bold ? 2 : 0) | align;
            GUIStyle st;
            if (!_styles.TryGetValue(key, out st))
            {
                st = new GUIStyle(GUI.skin.label);
                st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size));
                st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                st.alignment = align == 0 ? TextAnchor.MiddleLeft : (align == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
                st.wordWrap = false;
                st.clipping = TextClipping.Overflow;
                st.richText = false;
                _styles[key] = st;
            }
            return st;
        }

        /// <summary>align: 0 — слева (x = левый край), 1 — центр (x = центр), 2 — справа (x = правый край); cy — середина.</summary>
        public static void Text(string text, float x, float cy, float size, Color c, bool bold = true, bool shadow = true, int align = 1)
        {
            if (string.IsNullOrEmpty(text)) return;
            GUIStyle st = Style(size, bold, align);
            float w = 1600f;
            Rect r;
            if (align == 0) r = new Rect(x, cy - size * 1.5f, w, size * 3f);
            else if (align == 2) r = new Rect(x - w, cy - size * 1.5f, w, size * 3f);
            else r = new Rect(x - w * 0.5f, cy - size * 1.5f, w, size * 3f);

            if (shadow)
            {
                st.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.70f);
                GUI.Label(new Rect(r.x + size * 0.045f + 2f, r.y + size * 0.055f + 2f, r.width, r.height), text, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, text, st);
        }
    }
}
