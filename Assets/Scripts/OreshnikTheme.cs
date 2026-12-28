using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ «зелёный неон» для рамок меню и кнопок

        static readonly Color NeonGreen = new Color(0.30f, 1f, 0.50f, 1f);
        static readonly Color NeonGreenHot = new Color(0.82f, 1f, 0.88f, 1f);
        static readonly Color NeonGreenDeep = new Color(0.05f, 0.62f, 0.30f, 1f);

        /// <summary>Неоновая зелёная рамка: широкое свечение, яркий контур, светлое ядро и угловые узлы.</summary>
        void NeonFrame(float l, float t, float r, float b, float th = 3f, float glow = 1f)
        {
            float g1 = 6f, g2 = 2.5f;
            // внешнее свечение
            Draw.Rect(l - g1, t - g1, r + g1, t + 0.5f, WithA(NeonGreen, 0.08f * glow));
            Draw.Rect(l - g1, b - 0.5f, r + g1, b + g1, WithA(NeonGreen, 0.08f * glow));
            Draw.Rect(l - g1, t, l + 0.5f, b, WithA(NeonGreen, 0.08f * glow));
            Draw.Rect(r - 0.5f, t, r + g1, b, WithA(NeonGreen, 0.08f * glow));
            Draw.Rect(l - g2, t - g2, r + g2, t + 0.5f, WithA(NeonGreen, 0.18f * glow));
            Draw.Rect(l - g2, b - 0.5f, r + g2, b + g2, WithA(NeonGreen, 0.18f * glow));
            Draw.Rect(l - g2, t, l + 0.5f, b, WithA(NeonGreen, 0.18f * glow));
            Draw.Rect(r - 0.5f, t, r + g2, b, WithA(NeonGreen, 0.18f * glow));
            // основной контур
            Color nc = WithA(NeonGreen, Mathf.Clamp01(0.78f + 0.22f * glow));
            Draw.Rect(l, t, r, t + th, nc);
            Draw.Rect(l, b - th, r, b, nc);
            Draw.Rect(l, t, l + th, b, nc);
            Draw.Rect(r - th, t, r, b, nc);
            // светлое ядро линии
            float c = th * 0.36f, o = th * 0.32f;
            Color hc = WithA(NeonGreenHot, 0.85f);
            Draw.Rect(l + o, t + o, r - o, t + o + c, hc);
            Draw.Rect(l + o, b - o - c, r - o, b - o, hc);
            Draw.Rect(l + o, t + o, l + o + c, b - o, hc);
            Draw.Rect(r - o - c, t + o, r - o, b - o, hc);
            // угловые узлы с ореолом
            float nr = th * 2.2f;
            for (int i = 0; i < 4; i++)
            {
                float px = (i == 0 || i == 2) ? l : r;
                float py = (i < 2) ? t : b;
                Draw.Soft(px, py, nr * 3.6f, WithA(NeonGreen, 0.40f * glow));
                Draw.Circle(px, py, nr, WithA(NeonGreen, 0.95f));
                Draw.Circle(px, py, nr * 0.48f, WithA(NeonGreenHot, 0.95f));
            }
        }

        /// <summary>
        /// Панель окна в стиле «зелёный неон»: тёмное стекло с мягким камуфляжем и зелёный неоновый контур.
        /// </summary>
        void PixelPanel(float l, float t, float r, float b, Color accent, float camoAlpha = 0.55f, float veil = 0.42f)
        {
            float cx = (l + r) * 0.5f, cy = (t + b) * 0.5f;
            float rad = Mathf.Max(r - l, b - t) * 0.62f;
            Draw.Soft(cx, cy, rad, MulA(NeonGreen, 0.10f));
            Draw.Rect(l - 8f, t - 8f, r + 8f, b + 8f, new Color(0.008f, 0.022f, 0.016f, 0.92f));
            Draw.TileCamo(l, t, r - l, b - t, new Color(0.82f, 1f, 0.88f, camoAlpha * 0.70f));
            if (veil > 0f) Draw.Rect(l, t, r, b, new Color(0.012f, 0.04f, 0.026f, veil));
            Draw.VGrad(l, t, r, b, new Color(0.05f, 0.22f, 0.12f, 0.20f), new Color(0f, 0f, 0f, 0.20f));
            NeonFrame(l, t, r, b, 3.5f, 1f);
            Frame(l + 10f, t + 10f, r - 10f, b - 10f, 1.5f, WithA(NeonGreen, 0.28f));
        }

        /// <summary>Ячейка/карточка: тёмная подложка с лёгкой аурой цвета улучшения и зелёной неоновой рамкой.</summary>
        void PixelCell(float l, float t, float r, float b, Color accent, float camoAlpha = 0.32f, float veil = 0.45f, float border = 2.5f)
        {
            Draw.TileCamo(l, t, r - l, b - t, new Color(0.85f, 1f, 0.9f, camoAlpha), 120f);
            if (veil > 0f) Draw.Rect(l, t, r, b, new Color(0.012f, 0.035f, 0.024f, veil));
            Draw.Soft((l + r) * 0.5f, (t + b) * 0.5f, Mathf.Max(r - l, b - t) * 0.55f, MulA(accent, 0.09f));
            NeonFrame(l, t, r, b, border, 0.9f);
        }
    }
}
