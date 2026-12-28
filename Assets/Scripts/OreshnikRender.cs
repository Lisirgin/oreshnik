using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        float VxOf(float wx) { return vw * 0.5f + wx * PXW; }
        float VyOf(float wy) { return 960f - wy * PXW; }
        float ShakeX() { return (Mathf.Sin(nowSec * 41f) * 0.6f + Mathf.Sin(nowSec * 73f) * 0.4f) * shake * 60f; }
        float ShakeY() { return (Mathf.Cos(nowSec * 37f) * 0.6f + Mathf.Cos(nowSec * 67f) * 0.4f) * shake * 60f; }

        void OnGUI()
        {
            if (Event.current == null) return;
            RefreshLayout();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

            DrawBackground();
            DrawEntities();
            DrawBooms();
            DrawPulse();
            DrawSalvo();
            if (state == ST_PLAYING && launchT >= 0f) DrawLauncher();
            if (orbVisible) DrawPlayer();
            DrawParticles();
            DrawFloatingTexts();
            switch (state)
            {
                case ST_MENU:
                    if (introSlide >= 0) DrawIntro(); else DrawMenu();
                    break;
                case ST_PLAYING:
                    DrawHud();
                    break;
                case ST_PAUSED:
                    DrawHud();
                    DrawPaused();
                    break;
                case ST_GAMEOVER:
                    DrawGameOver();
                    break;
                case ST_LEVELUP:
                    DrawHud();
                    DrawLevelUp();
                    break;
                case ST_PROFILE:
                    DrawProfile();
                    break;
                case ST_SETTINGS:
                    DrawSettings();
                    break;
                case ST_MANUAL:
                    DrawManual();
                    break;
                case ST_WHATSNEW:
                    DrawWhatsNew();
                    break;
            }

            GUI.matrix = old;
            if (fade > 0f)
            {
                Draw.Rect(0f, 0f, Screen.width, Screen.height, new Color(0f, 0f, 0f, Mathf.Clamp01(fade)));
            }
        }

        void DrawBackground()
        {
            float t = nowSec;
            float left = -offsetX / scale;
            float top = -offsetY / scale;
            float right = (Screen.width - offsetX) / scale;
            float bottom = (Screen.height - offsetY) / scale;
            Draw.Rect(left, top, right, bottom, curBg);
            float drift = 0.5f + 0.5f * Mathf.Sin(t * 0.11f);
            Color topColor = LerpColor(curBg, curAccent, 0.10f + 0.11f * drift);
            Color botColor = LerpColor(curBg, Color.black, 0.62f);

            // живой космос в духе референса bg5: бирюзовая туманность с оранжевой колонной,
            // медленный дрейф, «дыхание» масштаба и лёгкий поворот
            Texture2D neb = NebulaTex();
            float cw = right - left, chh = bottom - top;
            float ccx = (left + right) * 0.5f, ccy = (top + bottom) * 0.5f;
            if (neb != null)
            {
                float zoomK = 1.14f + 0.035f * Mathf.Sin(t * 0.071f);
                float nw = cw * zoomK, nh = chh * zoomK;
                float nx = ccx - nw * 0.5f + Mathf.Sin(t * 0.043f) * 18f + Mathf.Sin(t * 0.017f + 1.3f) * 9f;
                float ny = ccy - nh * 0.5f + Mathf.Cos(t * 0.037f) * 16f + Mathf.Sin(t * 0.021f + 0.4f) * 8f;
                Matrix4x4 mn = GUI.matrix;
                Draw.RotateAround(Mathf.Sin(t * 0.031f) * 2.0f, new Vector2(ccx, ccy));
                Draw.Blit(nx, ny, nw, nh, neb, new Color(1f, 1f, 1f, 0.95f));
                GUI.matrix = mn;
                // лёгкая тонировка темы волны поверх туманности
                Color tintTop = MulA(LerpColor(curBg, curAccent, 0.10f + 0.08f * drift), 0.30f);
                Draw.VGrad(left, top, right, bottom, tintTop, new Color(0f, 0f, 0f, 0.24f));
            }
            else
            {
                Draw.VGrad(left, top, right, bottom, topColor, botColor);
            }

            for (int i = 0; i < 5; i++)
            {
                float ph = i * 1.71f;
                float bx = ccx + (i - 2) * vw * 0.19f + Mathf.Sin(t * (0.05f + 0.011f * i) + ph) * 90f;
                float by = ccy + (i - 2) * 300f + Mathf.Cos(t * (0.043f + 0.009f * i) + ph * 1.25f) * 120f;
                float br = 250f + 95f * Mathf.Sin(t * (0.07f + 0.013f * i) + ph) + 55f * i;
                float ba = 0.045f + 0.045f * (0.5f + 0.5f * Mathf.Sin(t * 0.19f + ph));
                Draw.Soft(bx, by, br, MulA(i % 2 == 0 ? Hex(0x4DFF9A) : Hex(0xFF9A4A), ba));
            }

            for (int i = 0; i < starCount; i++)
            {
                int layer = i < 20 ? 2 : (i < 55 ? 1 : 0);
                float speed = layer == 2 ? 0.014f : layer == 1 ? 0.0085f : 0.0045f;
                float x = Mathf.Repeat(starX[i] + t * speed * 0.07f, 1f) * vw;
                float y = Mathf.Repeat(starY[i] - t * speed * 0.10f, 1f) * 1990f - 35f;
                float tw = 0.55f + 0.45f * Mathf.Sin(t * (0.9f + 0.23f * (i % 3)) + starP[i]);
                float baseA = layer == 2 ? 0.95f : layer == 1 ? 0.70f : 0.48f;
                float a = Mathf.Clamp01(baseA * tw);
                float sr = starR[i] * (layer == 2 ? 1.4f : layer == 1 ? 1.0f : 0.72f);
                Color sc = i % 5 == 0 ? new Color(1f, 0.92f, 0.78f, a) : (i % 5 == 2 ? new Color(0.80f, 0.90f, 1f, a) : new Color(1f, 1f, 1f, a));
                Draw.Circle(x, y, sr, sc);
                // мерцание: у крупных звёзд на пике вспышки — лучики-крест и ореол
                if (layer == 2)
                {
                    float sp = Mathf.Max(0f, Mathf.Sin(t * (1.15f + 0.19f * (i % 4)) + starP[i] * 1.7f));
                    if (sp > 0.62f)
                    {
                        float sa = (sp - 0.62f) / 0.38f * a;
                        float sl = sr * (5.5f + 2.5f * sp);
                        Draw.Line(x - sl, y, x + sl, y, 1.6f, new Color(1f, 1f, 1f, sa * 0.8f));
                        Draw.Line(x, y - sl, x, y + sl, 1.6f, new Color(1f, 1f, 1f, sa * 0.8f));
                        Draw.Soft(x, y, sr * 7f, new Color(1f, 1f, 1f, sa * 0.30f));
                    }
                }
            }

            // живые кометы и дрейфующий космический мусор
            DrawComets(t, left, top, right, bottom);
            DrawSpaceDebris(t, left, top, right, bottom);

            // едва заметные скан-линии (без камуфляжа — фон должен оставаться космосом)
            Draw.Scanlines(left, top, right - left, bottom - top, 0.035f);
        }

        void DrawEntities()
        {
            float sx = ShakeX(), sy = ShakeY();
            for (int i = 0; i < entities.Count; i++)
            {
                Entity e = entities[i];
                float cx = VxOf(e.x) + sx;
                float cy = VyOf(e.y) + sy;
                float a = Mathf.Clamp01(e.alpha);
                if (a <= 0.01f) continue;
                if (e.kind == K_CHARGE)
                {
                    float breath = 1f + 0.16f * Mathf.Sin(e.age * 3.4f + e.phase);
                    float r = 0.21f * PXW * breath;
                    Draw.Soft(cx, cy, r * 2.6f, MulA(curMote, 0.20f * a * (0.8f + 0.2f * Mathf.Sin(nowSec * 3f + e.phase))));
                    Draw.Circle(cx, cy, r * 1.5f, MulA(curMote, 0.30f * a));
                    Draw.Diamond(cx, cy, r * 2.7f, MulA(LerpColor(curMote, Color.white, 0.35f), a));
                    Draw.Circle(cx, cy, r * 0.42f, new Color(1f, 1f, 1f, 0.92f * a));
                }
                else if (e.kind == K_RING)
                {
                    Color col = RING_COLOR[e.ringType];
                    float r = 0.50f * PXW * (1f + 0.08f * Mathf.Sin(e.age * 5.2f + e.phase));
                    Draw.Soft(cx, cy, r * 1.9f, MulA(col, 0.22f * a));
                    DrawRingArt(e.ringType, cx, cy, r, col, a, e.rot);
                }
                else if (e.kind == K_BULLET)
                {
                    Color col = DroneColor(e.dtype);
                    float r = 0.17f * PXW;
                    Draw.Soft(cx, cy, r * 2.2f, MulA(col, 0.30f * a));
                    Draw.Circle(cx, cy, r, MulA(col, a));
                    Draw.Circle(cx, cy, r * 0.45f, new Color(1f, 1f, 1f, 0.9f * a));
                }
                else if (e.kind == K_ROCKET)
                {
                    Color col = LerpColor(curAccent, Color.white, 0.35f);
                    float rpx = 0.18f * PXW;
                    Draw.Soft(cx, cy, rpx * 2.4f, MulA(col, 0.22f * a));
                    DrawAllyRocket(cx, cy, e.rot, LerpColor(col, curOrb, 0.35f), a, nowSec);
                }
                else
                {
                    Color col = DR_COLOR[e.dtype];
                    Color acc = LerpColor(col, Color.white, 0.55f);
                    float rpx = e.radius * PXW;
                    Draw.Soft(cx, cy, rpx * 1.7f, MulA(col, 0.20f * a));
                    DrawDroneArt(e.dtype, cx, cy, rpx, e.rot, col, acc, a, nowSec, e.phase, e.hitFlash);
                    if (IsBossDtype(e.dtype))
                    {
                        float bw = rpx * 1.8f;
                        float by = cy - rpx * 1.55f;
                        Draw.Rect(cx - bw * 0.5f, by, cx + bw * 0.5f, by + 11f, new Color(0f, 0f, 0f, 0.59f));
                        float k = Mathf.Clamp01((float)e.hp / e.maxHp);
                        Draw.Rect(cx - bw * 0.5f, by, cx - bw * 0.5f + bw * k, by + 11f, col);
                    }
                }
            }
        }

        void DrawPulse()
        {
            if (pulseAnim < 0f) return;
            float t = Mathf.Clamp01(pulseAnim / 0.5f);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            float rW = 0.5f + (pulseR - 0.5f) * ease;
            Draw.StrokeCircle(VxOf(pulseCx) + ShakeX(), VyOf(pulseCy) + ShakeY(), rW * PXW,
                MulA(LerpColor(curAccent, Color.white, 0.3f), 1f - t));
        }

        void DrawSalvo()
        {
            if (salvoAnim < 0f) return;
            float t = Mathf.Clamp01(salvoAnim / 0.55f);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            float cx = VxOf(salvoCx) + ShakeX();
            float cy = VyOf(salvoCy) + ShakeY();
            float r = salvoR * PXW * ease;
            Draw.StrokeCircle(cx, cy, r, MulA(LerpColor(curAccent, Color.white, 0.4f), 1f - t));
            Draw.StrokeCircle(cx, cy, r * 0.72f, MulA(curOrb, (1f - t) * 0.6f));
        }

        void DrawPlayer()
        {
            float sx = ShakeX(), sy = ShakeY();
            bool sup = superTimer > 0f;
            bool blink = invuln > 0f && Mathf.Sin(nowSec * 30f) > 0f;
            float cx = VxOf(orbX) + sx;
            float cy = VyOf(orbY) + sy;

            // без кругов подсветки и шлейфа — только сама ракета с пламенем
            Color bodyCol = LerpColor(Hex(0xE6EEFF), curOrb, sup ? 0.35f : 0.12f);
            Color glowCol = sup ? LerpColor(curAccent, Color.white, 0.35f) : curAccent;
            DrawHeroRocket(cx, cy, heroAngle, 1f, bodyCol, glowCol, sup ? 1f : heroFlame, nowSec, blink, gunVis, Mathf.Max(gunFlashL, gunFlashR), sup);
        }

        void DrawParticles()
        {
            float sx = ShakeX(), sy = ShakeY();
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                if (!p.active) continue;
                float cx = VxOf(p.x) + sx;
                float cy = VyOf(p.y) + sy;
                float k = Mathf.Clamp01(p.life / p.maxLife);
                float a = p.col.a * Mathf.Clamp01(k * 1.7f) * Mathf.Clamp01((1f - k) * 8f + 0.1f);
                Color col = new Color(p.col.r, p.col.g, p.col.b, Mathf.Clamp01(a));
                if (p.spark)
                {
                    float r = p.size * PXW;
                    Draw.Line(cx - r, cy, cx + r, cy, r * 0.30f + 2f, col);
                    Draw.Line(cx, cy - r, cx, cy + r, r * 0.30f + 2f, col);
                    Draw.Circle(cx, cy, r * 0.34f, col);
                }
                else
                {
                    Draw.Circle(cx, cy, p.size * PXW, col);
                }
            }
        }

        void DrawFloatingTexts()
        {
            for (int i = 0; i < texts.Count; i++)
            {
                FloatText ft = texts[i];
                float k = 1f - Mathf.Clamp01(ft.life / ft.maxLife);
                float cx = VxOf(ft.x) + ft.drift * k;
                float cy = VyOf(ft.y) - 30f - 62f * k;
                float a = Mathf.Clamp01(ft.life / (ft.maxLife * 0.45f));
                Draw.Text(ft.text, cx, cy, ft.size, MulA(ft.col, a), true, true, 1);
            }
        }
    }
}
