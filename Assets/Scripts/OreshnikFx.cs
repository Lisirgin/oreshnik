using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ взрывы: спрайт-лист 4×3 (12 кадров)
        // Кадры: вспышка → огненный шар → ударная волна → искры → дым → затухание.

        class BoomFx
        {
            public bool active;
            public float x, y, age, life, size, rot;
        }

        readonly List<BoomFx> booms = new List<BoomFx>();
        const int BOOM_COLS = 4;
        const int BOOM_ROWS = 3;
        const int BOOM_FRAMES = 12;

        void SpawnBoom(float x, float y, float size, float delay = 0f)
        {
            BoomFx b = null;
            for (int i = 0; i < booms.Count; i++) if (!booms[i].active) { b = booms[i]; break; }
            if (b == null)
            {
                if (booms.Count >= 28) return;
                b = new BoomFx();
                booms.Add(b);
            }
            b.active = true;
            b.x = x; b.y = y;
            b.size = size;
            b.life = Mathf.Lerp(0.50f, 0.95f, Mathf.Clamp01((size - 0.6f) / 2.2f));
            b.age = -delay;
            b.rot = RR(-16f, 16f);
        }

        void UpdateBooms(float dt)
        {
            for (int i = 0; i < booms.Count; i++)
            {
                BoomFx b = booms[i];
                if (!b.active) continue;
                b.age += dt;
                if (b.age >= b.life) b.active = false;
            }
        }

        void DrawBooms()
        {
            Texture2D sheet = ExplosionSheet();
            if (sheet == null) return;
            float sx = ShakeX(), sy = ShakeY();
            for (int i = 0; i < booms.Count; i++)
            {
                BoomFx b = booms[i];
                if (!b.active || b.age < 0f) continue;
                float k = Mathf.Clamp01(b.age / b.life);
                int frame = Mathf.Min(BOOM_FRAMES - 1, (int)(k * BOOM_FRAMES));
                int col = frame % BOOM_COLS, row = frame / BOOM_COLS;
                float u0 = col * (1f / BOOM_COLS);
                float v0 = 1f - (row + 1) * (1f / BOOM_ROWS);
                Rect uv = new Rect(u0, v0, 1f / BOOM_COLS, 1f / BOOM_ROWS);
                float cx = VxOf(b.x) + sx, cy = VyOf(b.y) + sy;
                float sz = b.size * PXW * 1.9f;
                float a = Mathf.Clamp01((1f - k) * 4.5f + 0.15f);
                Matrix4x4 m = GUI.matrix;
                Draw.RotateAround(b.rot * (1f - k * 0.3f), new Vector2(cx, cy));
                Draw.BlitUV(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz, sheet, uv, new Color(1f, 1f, 1f, a));
                GUI.matrix = m;
            }
        }
    }
}
