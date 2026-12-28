using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ живой космос
        // Всё детерминировано от nowSec — без хранения состояния и лишних аллокаций.

        // ---- кометы: яркое ядро, мягкий хвост, пролетают по диагонали ----
        void DrawComets(float t, float left, float top, float right, float bottom)
        {
            float w = right - left;
            float h = bottom - top;
            for (int i = 0; i < 3; i++)
            {
                float period = 7.5f + i * 3.4f;
                float cyc = Mathf.Repeat(t / period + i * 0.37f, 1f);
                float k = cyc / 0.42f; // комета видна 42% цикла
                if (k > 1f) continue;
                float dir = (i % 2 == 0) ? 1f : -1f;
                float x = dir > 0 ? left - 140f + k * (w + 280f) : right + 140f - k * (w + 280f);
                float y = top - 60f + (0.14f + 0.10f * i) * h + k * h * 0.46f;
                float fade = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); // плавное появление и угасание
                DrawComet(x, y, dir, fade, i);
            }
        }

        void DrawComet(float x, float y, float dir, float fade, int seed)
        {
            Color headCol = seed == 0 ? Hex(0xFFF2C8) : (seed == 1 ? Hex(0xCFE8FF) : Hex(0xFFE0B0));
            Color tailCol = seed == 0 ? Hex(0xFFC46A) : (seed == 1 ? Hex(0x8FC8FF) : Hex(0xFF9A5A));
            float dx = dir, dy = 0.72f;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            dx /= len; dy /= len;

            // хвост: мягкие круги с затуханием к концу
            for (int k = 10; k >= 1; k--)
            {
                float d = k * 21f;
                float kk = 1f - k / 11f;
                Draw.Soft(x - dx * d, y - dy * d, (9f + 16f * kk) * (0.7f + 0.5f * kk), WithA(tailCol, 0.34f * kk * kk * fade));
            }
            Draw.Line(x, y, x - dx * 150f, y - dy * 105f, 3.5f, WithA(tailCol, 0.42f * fade));
            Draw.Soft(x, y, 36f, WithA(tailCol, 0.55f * fade));
            Draw.Circle(x, y, 6.5f, WithA(Color.white, 0.95f * fade));
            Draw.Circle(x, y, 3.2f, WithA(headCol, fade));
        }

        // ---- космический мусор: обломки панелей, гаек, ферм и пластин медленно дрейфуют ----
        void DrawSpaceDebris(float t, float left, float top, float right, float bottom)
        {
            float w = right - left;
            float h = bottom - top;
            for (int i = 0; i < 7; i++)
            {
                float period = 17f + i * 4.6f;
                float cyc = Mathf.Repeat(t / period + i * 0.173f, 1f);
                bool toRight = (i % 2 == 0);
                float x = toRight ? left - 100f + cyc * (w + 200f) : right + 100f - cyc * (w + 200f);
                float baseY = top + (0.10f + 0.115f * i) * h;
                float y = baseY + Mathf.Sin(cyc * 6.2832f * 2f + i * 1.9f) * 64f;
                float rot = t * (11f + i * 4.5f) * (toRight ? 1f : -1f) + i * 53f;
                float sc = 0.7f + 0.15f * (i % 3);
                float fade = Mathf.Clamp01(Mathf.Min(cyc, 1f - cyc) * 10f);
                if (fade <= 0.01f) continue;

                Matrix4x4 m = GUI.matrix;
                Draw.RotateAround(rot, new Vector2(x, y));
                DrawDebrisPiece(x, y, sc, i % 4, fade);
                GUI.matrix = m;
            }
        }

        void DrawDebrisPiece(float x, float y, float s, int kind, float fade)
        {
            Color steel = Hex(0x77848C);
            Color steelD = Hex(0x39444C);
            Color steelL = Hex(0xB6C2CA);
            Color panel = Hex(0x27405E);
            Color rust = Hex(0x8A5A34);

            if (kind == 0)
            {
                // обломок солнечной панели
                Draw.Line(x - 14f * s, y, x + 10f * s, y, 3f * s, WithA(steelD, fade));
                Draw.Rect(x - 48f * s, y - 16f * s, x + 48f * s, y + 16f * s, WithA(panel, 0.85f * fade));
                Draw.Rect(x - 48f * s, y - 16f * s, x + 48f * s, y - 14f * s, WithA(steel, 0.8f * fade));
                Draw.Rect(x - 48f * s, y + 14f * s, x + 48f * s, y + 16f * s, WithA(steel, 0.8f * fade));
                for (int k = -2; k <= 2; k++) Draw.Rect(x + k * 18f * s - 0.8f * s, y - 15f * s, x + k * 18f * s + 0.8f * s, y + 15f * s, WithA(steelD, 0.7f * fade));
                // оторванный угол
                Draw.Line(x + 48f * s, y - 16f * s, x + 34f * s, y, 2f * s, WithA(steelL, 0.6f * fade));
            }
            else if (kind == 1)
            {
                // гайка-крепёж
                Draw.Circle(x, y, 17f * s, WithA(steel, 0.9f * fade));
                Draw.StrokeCircle(x, y, 17f * s, WithA(steelL, 0.7f * fade));
                Draw.Circle(x, y, 7.5f * s, WithA(steelD, 0.95f * fade));
                Draw.Line(x - 26f * s, y + 4f * s, x - 9f * s, y + 1f * s, 4f * s, WithA(steelD, 0.85f * fade));
            }
            else if (kind == 2)
            {
                // ферма-обломок
                Draw.Line(x - 52f * s, y, x + 52f * s, y, 5.5f * s, WithA(steelD, 0.9f * fade));
                Draw.Line(x - 46f * s, y - 14f * s, x + 46f * s, y - 14f * s, 3.5f * s, WithA(steel, 0.85f * fade));
                for (int k = -2; k <= 2; k++)
                    Draw.Line(x + k * 22f * s, y - 14f * s, x + k * 22f * s + 10f * s, y, 2.5f * s, WithA(steelL, 0.55f * fade));
                Draw.Circle(x + 52f * s, y, 5f * s, WithA(rust, 0.85f * fade));
            }
            else
            {
                // пластина обшивки
                Draw.Rect(x - 36f * s, y - 22f * s, x + 26f * s, y + 20f * s, WithA(steelD, 0.82f * fade));
                Draw.Rect(x - 32f * s, y - 18f * s, x + 22f * s, y - 13f * s, WithA(steelL, 0.5f * fade));
                Draw.Tri(x + 26f * s, y - 22f * s, 30f * s, WithA(steel, 0.8f * fade));
                Draw.Circle(x - 22f * s, y + 12f * s, 2.2f * s, WithA(steelL, 0.8f * fade));
                Draw.Circle(x - 6f * s, y + 12f * s, 2.2f * s, WithA(steelL, 0.8f * fade));
            }
        }
    }
}
