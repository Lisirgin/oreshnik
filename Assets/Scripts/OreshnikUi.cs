using System.Text;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        string FormatScore(int v)
        {
            int x = v < 0 ? 0 : v;
            string s = x.ToString();
            if (s.Length <= 3) return s;
            StringBuilder sb = new StringBuilder();
            int first = s.Length % 3;
            if (first > 0) sb.Append(s, 0, first);
            for (int i = first; i < s.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(s, i, 3);
            }
            return sb.ToString();
        }

        string FormatTime(float seconds)
        {
            int total = seconds < 0f ? 0 : (int)seconds;
            int m = total / 60;
            int sec = total % 60;
            return m + ":" + (sec < 10 ? "0" : "") + sec;
        }

        void DrawButton(float l, float t, float r, float b, string text, float fontSize, Color accent, bool filled, float pulse = 0f)
        {
            if (filled)
            {
                Draw.TileCamo(l, t, r - l, b - t, new Color(0.75f, 1f, 0.82f, 0.28f + 0.10f * pulse), 120f);
                Draw.Rect(l, t, r, b, new Color(0.01f, 0.05f, 0.028f, Mathf.Max(0f, 0.55f - 0.14f * pulse)));
            }
            // рамка кнопки — зелёный неон
            NeonFrame(l, t, r, b, 3f, 0.62f + 0.38f * pulse);
            Draw.Text(text, (l + r) * 0.5f, (t + b) * 0.5f, fontSize, accent, true, true, 1);
        }

        // ================================================================ вступление

        void DrawIntro()
        {
            float cx = vw * 0.5f;
            int slide = Mathf.Clamp(introSlide, 0, STORY.Length - 1);
            float t = nowSec;
            Draw.Rect(0f, 0f, vw, REF_H, new Color(4f / 255f, 6f / 255f, 16f / 255f, 230f / 255f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.10f), 150f);
            Draw.Scanlines(0f, 0f, vw, REF_H, 0.04f);

            DrawHeroRocket(cx, 1440f, 0f, 1.1f, Hex(0xE6EEFF), curAccent, 0.65f + 0.15f * Mathf.Sin(t * 7f), t, false);

            Draw.Text("ОРЕШНИК", cx, 300f, 150f, curAccent, true, true, 1);
            Draw.Rect(cx - 140f, 420f, cx + 140f, 424f, WithA(curAccent, 170f / 255f));

            string[] lines = STORY[slide];
            float y = 660f;
            for (int i = 0; i < lines.Length; i++)
            {
                Draw.Text(lines[i], cx, y, 46f, WithA(Color.white, 235f / 255f), false, true, 1);
                y += 84f;
            }

            for (int i = 0; i < STORY.Length; i++)
            {
                Color dc = i == slide ? curAccent : WithA(Color.white, 60f / 255f);
                Draw.Circle(cx - 36f + i * 36f, 1200f, 10f, dc);
            }
            float pulse = 0.55f + 0.45f * Mathf.Sin(t * 3f);
            Draw.Text("ТАПНИ — ДАЛЬШЕ", cx, 1360f, 36f, WithA(curAccent, pulse), false, true, 1);
        }

        // ================================================================ пусковая установка

        void DrawLauncher()
        {
            float cx = vw * 0.5f;
            float baseY = 1900f;
            Color olive = Hex(0x3A4A32);
            Color oliveDark = Hex(0x242E1E);
            Color wheelInner = Hex(0x161D12);

            for (int k = -3; k <= 3; k++)
            {
                Draw.Circle(cx + k * 70f, baseY + 16f, 26f, oliveDark);
                Draw.Circle(cx + k * 70f, baseY + 16f, 10f, wheelInner);
            }
            Draw.Rect(cx - 300f, baseY - 60f, cx + 300f, baseY - 8f, olive);
            Draw.Rect(cx - 150f, baseY - 74f, cx + 150f, baseY - 58f, oliveDark);
            Draw.Rect(cx - 22f, baseY - 118f, cx + 22f, baseY - 58f, olive);
            Draw.Rect(cx - 300f, baseY - 12f, cx + 300f, baseY - 6f, WithA(curAccent, 130f / 255f));
        }

        // ================================================================ меню

        void DrawMenu()
        {
            float cx = vw * 0.5f;
            float t = nowSec;

            Draw.Text("ОРЕШНИК", cx + 3f, 360f, 170f, MulA(curOrb, 0.14f + 0.06f * Mathf.Sin(t * 2.2f)), true, false, 1);
            Draw.Text("ОРЕШНИК", cx, 352f, 150f, curOrb, true, true, 1);

            Draw.Rect(cx - 170f, 560f, cx + 170f, 564f, WithA(curAccent, 190f / 255f));
            Draw.Text("ЗАЩИТА НЕБА", cx, 620f, 46f, curAccent, false, true, 1);

            string[] lines = {
                "Веди палец — управляй ракетой",
                "Собирай ядра — качай уровень",
                "Двойной тап — вспышка, кнопки — умения",
                "Кольца дают бонусы, супер — ГИПЕРЗВУК",
                "Береги щиты: дроны растут с волнами"
            };
            float ly = 830f;
            for (int i = 0; i < lines.Length; i++)
            {
                Draw.Diamond(cx - 312f, ly, 15f, curAccent);
                Draw.Text(lines[i], cx - 280f, ly, 34f, WithA(Color.white, 205f / 255f), false, true, 0);
                ly += 56f;
            }

            // панель с рекордом и кнопками (военный пиксельный стиль)
            PixelPanel(70f, 1080f, 1010f, 1600f, curAccent, 0.55f, 0.50f);

            if (best > 0)
                Draw.Text("Рекорд: " + FormatScore(best), cx, 1122f, 40f, Hex(0xFFDB73), true, true, 1);
            else
                Draw.Text("Рекорда ещё нет — установи первый!", cx, 1122f, 32f, WithA(Color.white, 140f / 255f), false, true, 1);

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            RunSave save = ReadSave();
            Rect sb = MenuStartBtn();
            DrawButton(sb.xMin, sb.yMin, sb.xMax, sb.yMax, "В БОЙ", save != null ? 44f : 64f, curOrb, true, pulse);
            if (save != null)
            {
                Rect cb = MenuContinueBtn();
                Color gold = Hex(0xFFDB73);
                DrawButton(cb.xMin, cb.yMin, cb.xMax, cb.yMax, "ПРОДОЛЖИТЬ • ВОЛНА " + save.wave, 36f, gold, true, 0.5f + 0.5f * Mathf.Sin(t * 2.6f + 1f));
            }
            Rect pb = MenuProfileBtn();
            DrawButton(pb.xMin, pb.yMin, pb.xMax, pb.yMax, "ПРОФИЛЬ ПИЛОТА", 36f, curAccent, false, 0f);
            Rect stb = MenuSettingsBtn();
            DrawButton(stb.xMin, stb.yMin, stb.xMax, stb.yMax, "НАСТРОЙКИ", 36f, curAccent, false, 0f);
            Rect mb = MenuManualBtn();
            DrawButton(mb.xMin, mb.yMin, mb.xMax, mb.yMax, "МАНУАЛ", 36f, curAccent, false, 0f);
            if (save != null)
                Draw.Text("Продолжение — один второй шанс за забег", cx, 1640f, 26f, WithA(Color.white, 120f / 255f), false, true, 1);
            else
                Draw.Text("или коснись экрана", cx, 1640f, 28f, WithA(Color.white, 115f / 255f), false, true, 1);
            Draw.Text("Angry Cat Game Prod  •  v2.14", cx, 1856f, 28f, WithA(Color.white, 102f / 255f), false, true, 1);
        }

        // ================================================================ кнопка умения

        void DrawAbilityButton(Rect r, Color color, float cooldown, float cdMax, int iconType, float readyPulse)
        {
            float cx = (r.xMin + r.xMax) * 0.5f;
            float cy = (r.yMin + r.yMax) * 0.5f;
            float rr = (r.xMax - r.xMin) * 0.5f;
            Draw.Circle(cx, cy, rr, new Color(8f / 255f, 12f / 255f, 28f / 255f, 150f / 255f));

            bool onCd = cooldown > 0f;
            Draw.StrokeCircle(cx, cy, rr - 3f, onCd ? WithA(color, 110f / 255f) : MulA(color, readyPulse));

            if (onCd)
            {
                float frac = 1f - Mathf.Clamp01(cooldown / cdMax);
                Draw.StrokeCircle(cx, cy, rr * (0.35f + 0.6f * frac), WithA(color, 230f / 255f));
            }

            Color iconCol = onCd ? WithA(color, 90f / 255f) : color;
            if (iconType == 0)
            {
                for (int k = 1; k <= 3; k++)
                {
                    float rad = rr * 0.26f * k;
                    Draw.StrokeCircle(cx, cy, rad, WithA(iconCol, onCd ? 90f / 255f : (200 - k * 35) / 255f));
                }
                Draw.Circle(cx, cy, rr * 0.12f, iconCol);
            }
            else
            {
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4.0f;
                    float r1 = rr * 0.22f;
                    float r2 = rr * (k % 2 == 0 ? 0.58f : 0.42f);
                    Draw.Line(cx + Mathf.Cos(ang) * r1, cy + Mathf.Sin(ang) * r1,
                              cx + Mathf.Cos(ang) * r2, cy + Mathf.Sin(ang) * r2, 5f, iconCol);
                }
                Draw.Circle(cx, cy, rr * 0.12f, iconCol);
            }

            if (onCd)
            {
                Draw.Text(OneDec(cooldown), cx, cy, 40f, Color.white, true, true, 1);
            }
        }

        // ================================================================ HUD

        void DrawHud()
        {
            float t = nowSec;
            float cx = vw * 0.5f;

            Draw.Text(FormatScore(score), 34f, 74f, 92f, curOrb, true, true, 0);
            int bestLive = best > score ? best : score;
            Draw.Text("РЕКОРД " + FormatScore(bestLive), 38f, 148f, 28f, WithA(Color.white, 140f / 255f), false, true, 0);
            Draw.Text("УР. " + level, 440f, 148f, 30f, curAccent, true, true, 0);
            float xpW = 360f;
            Draw.Rect(38f, 180f, 38f + xpW, 188f, WithA(Color.white, 32f / 255f));
            Draw.Rect(38f, 180f, 38f + xpW * Mathf.Clamp01((float)xp / XpNeedFor(level)), 188f, curOrb);

            if (combo >= 2)
            {
                int tier = 1 + Mathf.Min(4, combo / 5);
                float pop = Mathf.Clamp01(comboPop);
                float size = 78f + 22f * pop;
                Color cc = LerpColor(curAccent, Color.white, 0.25f + 0.35f * pop);
                Draw.Text("×" + tier, cx, 94f - pop * 8f, size, cc, true, true, 1);
                Draw.Text("КОМБО " + combo, cx, 160f, 28f, WithA(Color.white, 204f / 255f), false, true, 1);
                float bw = 200f;
                float bx = cx - bw * 0.5f;
                float by = 184f;
                float k = Mathf.Clamp01(comboTimer / COMBO_MAX);
                Draw.Rect(bx, by, bx + bw, by + 7f, WithA(Color.white, 36f / 255f));
                Draw.Rect(bx, by, bx + bw * k, by + 7f, curAccent);
            }

            if (rankUpTimer > 0f)
            {
                float ra = Mathf.Clamp01(rankUpTimer / 0.5f);
                int ri = RankIndexFor(rankPoints);
                Color rc = RANK_COLOR[ri];
                Draw.Text("ЗВАНИЕ ПОВЫШЕНО", cx, 356f, 26f, WithA(rc, ra * 230f / 255f), false, true, 1);
                float rsize = 60f + 6f * Mathf.Sin(t * 6f);
                Draw.Text("★ " + rankUpText + " ★", cx, 414f, rsize, WithA(rc, ra), true, true, 1);
            }

            Rect pb = PauseBtn();
            Draw.Rect(pb.xMin, pb.yMin, pb.xMax, pb.yMax, WithA(Color.white, 16f / 255f));
            Draw.Rect(pb.xMin + 20f, pb.yMin + 20f, pb.xMin + 32f, pb.yMin + 56f, WithA(Color.white, 210f / 255f));
            Draw.Rect(pb.xMin + 44f, pb.yMin + 20f, pb.xMin + 56f, pb.yMin + 56f, WithA(Color.white, 210f / 255f));

            for (int i = 0; i < shields; i++)
                Draw.Diamond(vw - 46f - i * 44f, 156f, 24f, curOrb);

            float ebx = 32f, ebw = vw - 64f, eby = 236f, ebh = 13f;
            Draw.Rect(ebx, eby, ebx + ebw, eby + ebh, WithA(Color.white, 32f / 255f));
            if (superTimer > 0f)
            {
                float k = Mathf.Clamp01(superTimer / SuperMaxNow());
                Color sc = LerpColor(curAccent, Color.white, 0.35f + 0.30f * Mathf.Sin(t * 10f));
                Draw.Rect(ebx, eby, ebx + ebw * k, eby + ebh, sc);
                Draw.Text("ГИПЕРЗВУК  " + OneDec(superTimer) + " с", cx, eby - 22f, 28f, sc, true, true, 1);
            }
            else
            {
                Draw.Rect(ebx, eby, ebx + ebw * Mathf.Clamp01(energy / 100f), eby + ebh, curAccent);
                Draw.Text("СУПЕРОРУЖИЕ", ebx + ebw, eby - 22f, 22f, WithA(Color.white, 120f / 255f), false, true, 2);
            }

            float byy = 292f;
            if (slowTimer > 0f) { Draw.Text("ЗАМЕДЛЕНИЕ  " + OneDec(slowTimer), 38f, byy, 26f, RING_COLOR[RING_TIME], false, true, 0); byy += 34f; }
            if (magnetTimer > 0f) { Draw.Text("МАГНИТ  " + OneDec(magnetTimer), 38f, byy, 26f, RING_COLOR[RING_MAGNET], false, true, 0); byy += 34f; }
            if (rageTimer > 0f) { Draw.Text("ЯРОСТЬ ×2  " + OneDec(rageTimer), 38f, byy, 26f, RING_COLOR[RING_RAGE], false, true, 0); byy += 34f; }
            if (gravTimer > 0f) { Draw.Text("ПРИТЯЖЕНИЕ  " + OneDec(gravTimer), 38f, byy, 26f, RING_COLOR[RING_MAGNET], false, true, 0); }

            Rect gb = GravBtn();
            Rect sb = SalvoBtn();
            DrawAbilityButton(gb, RING_COLOR[RING_MAGNET], gravCooldown, GravCdNow(), 0, 0.65f + 0.35f * Mathf.Sin(t * 4f));
            DrawAbilityButton(sb, Hex(0xFF9B3D), salvoCooldown, SalvoCdNow(), 1, 0.65f + 0.35f * Mathf.Sin(t * 4f + 1f));
            Draw.Text("ПРИТЯЖЕНИЕ", (gb.xMin + gb.xMax) * 0.5f, 1824f, 22f, RING_COLOR[RING_MAGNET], false, true, 1);
            Draw.Text("ЗАЛП", (sb.xMin + sb.xMax) * 0.5f, 1824f, 22f, Hex(0xFF9B3D), false, true, 1);

            if (hintTimer > 0f)
            {
                float a = Mathf.Clamp01(hintTimer);
                Draw.Text("Веди палец по экрану — собирай ядра", cx, 1880f, 30f, WithA(Color.white, 190f * a / 255f), false, true, 1);
            }
            else if (pulseCooldown <= 0f)
            {
                Color c = LerpColor(curAccent, Color.white, 0.25f + 0.25f * Mathf.Sin(t * 5f));
                Draw.Text("Вспышка готова — двойной тап", cx, 1880f, 30f, c, false, true, 1);
            }
            else
            {
                Draw.Text("Вспышка через " + OneDec(pulseCooldown) + " с", cx, 1880f, 30f, WithA(Color.white, 108f / 255f), false, true, 1);
            }

            if (announceTimer > 0f)
            {
                float a = Mathf.Clamp01(announceTimer / 0.5f);
                float size = 84f + 6f * Mathf.Sin(t * 6f);
                Draw.Text(announceText, cx, 800f, size, WithA(curAccent, a), true, true, 1);
                if (announceSub.Length > 0)
                    Draw.Text(announceSub, cx, 872f, 38f, WithA(Color.white, a * 220f / 255f), true, true, 1);
            }
        }

        // ================================================================ пауза

        void DrawPaused()
        {
            Draw.Rect(0f, 0f, vw, REF_H, new Color(5f / 255f, 8f / 255f, 20f / 255f, 190f / 255f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.12f), 150f);
            float cx = vw * 0.5f;

            PixelPanel(80f, 360f, 1000f, 1490f, curAccent, 0.55f, 0.50f);

            Draw.Text("ПАУЗА", cx, 520f, 130f, curOrb, true, true, 1);
            Draw.Rect(cx - 150f, 650f, cx + 150f, 654f, WithA(curAccent, 178f / 255f));

            float pulse = 0.5f + 0.5f * Mathf.Sin(nowSec * 3f);
            Rect r1 = PauseResumeBtn();
            DrawButton(r1.xMin, r1.yMin, r1.xMax, r1.yMax, "ПРОДОЛЖИТЬ", 52f, curOrb, true, pulse);
            Rect rp = PauseProfileBtn();
            DrawButton(rp.xMin, rp.yMin, rp.xMax, rp.yMax, "ПРОФИЛЬ ПИЛОТА", 38f, curAccent, false, 0f);
            Rect rs = PauseSettingsBtn();
            DrawButton(rs.xMin, rs.yMin, rs.xMax, rs.yMax, "НАСТРОЙКИ", 38f, curAccent, false, 0f);
            Rect r2 = PauseRestartBtn();
            DrawButton(r2.xMin, r2.yMin, r2.xMax, r2.yMax, "ЗАНОВО", 40f, WithA(Color.white, 216f / 255f), false, 0f);
            Rect r3 = PauseMenuBtn();
            DrawButton(r3.xMin, r3.yMin, r3.xMax, r3.yMax, "В МЕНЮ", 36f, WithA(Color.white, 166f / 255f), false, 0f);

            Draw.Text("Волна " + wave + "  •  Уровень " + level + "  •  Рекорд: " + FormatScore(best), cx, 1420f, 30f, WithA(Hex(0xFFDB73), 230f / 255f), false, true, 1);
        }

        // ================================================================ иконки прокачки

        void DrawUpgradeIcon(int id, float cx, float cy, float r, Color col)
        {
            float t = nowSec;
            float shimmer = 0.7f + 0.3f * Mathf.Sin(t * 5f);
            Color white = WithA(Color.white, 235f * shimmer / 255f);

            Draw.Circle(cx, cy, r, WithA(col, 26f / 255f));
            Draw.StrokeCircle(cx, cy, r, WithA(col, 160f / 255f));
            Draw.StrokeCircle(cx, cy, r * 0.80f, WithA(Color.white, 40f / 255f));

            switch (id)
            {
                case UP_SPEED:
                    for (int k = 0; k < 3; k++)
                    {
                        float y = cy - r * 0.34f + k * r * 0.34f;
                        Draw.Line(cx - r * 0.56f, y, cx + r * 0.02f, y, r * 0.14f, white);
                    }
                    TriUp(cx + r * 0.22f, cy, r * 0.85f, white);
                    break;
                case UP_MAGNET:
                    Draw.Line(cx - r * 0.40f, cy - r * 0.40f, cx - r * 0.40f, cy + r * 0.18f, r * 0.14f, white);
                    Draw.Line(cx - r * 0.40f, cy + r * 0.26f, cx + r * 0.40f, cy + r * 0.26f, r * 0.14f, white);
                    Draw.Line(cx + r * 0.40f, cy + r * 0.18f, cx + r * 0.40f, cy - r * 0.40f, r * 0.14f, white);
                    Draw.Line(cx - r * 0.40f, cy - r * 0.46f, cx - r * 0.40f, cy - r * 0.64f, r * 0.14f, col);
                    Draw.Line(cx + r * 0.40f, cy - r * 0.46f, cx + r * 0.40f, cy - r * 0.64f, r * 0.14f, col);
                    break;
                case UP_SHIELD:
                    Draw.Diamond(cx, cy, r * 1.15f, white);
                    Draw.Circle(cx, cy, r * 0.24f, col);
                    break;
                case UP_PULSE:
                    for (int k = 1; k <= 3; k++)
                    {
                        float rr = r * (0.20f + 0.22f * k);
                        Draw.StrokeCircle(cx, cy, rr, WithA(white, white.a * (200f - 40f * k) / 200f));
                    }
                    Draw.Circle(cx, cy, r * 0.15f, white);
                    break;
                case UP_ENERGY:
                {
                    float[] px = { 0.12f, -0.36f, -0.02f, -0.14f, 0.36f, 0.02f };
                    float[] py = { -0.60f, 0.10f, 0.12f, 0.58f, -0.06f, -0.10f };
                    for (int k = 0; k < px.Length; k++)
                    {
                        int n = (k + 1) % px.Length;
                        Draw.Line(cx + px[k] * r, cy + py[k] * r, cx + px[n] * r, cy + py[n] * r, r * 0.12f, white);
                    }
                    break;
                }
                case UP_SUPER:
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4.0f;
                        Draw.Line(cx + r * 0.40f * Mathf.Cos(a), cy + r * 0.40f * Mathf.Sin(a),
                                  cx + r * 0.68f * Mathf.Cos(a), cy + r * 0.68f * Mathf.Sin(a), r * 0.11f, white);
                    }
                    Draw.Diamond(cx, cy, r * 0.85f, white);
                    Draw.Circle(cx, cy, r * 0.15f, col);
                    break;
                case UP_SHARD:
                    for (int k = -1; k <= 1; k++)
                    {
                        float a = -Mathf.PI / 2f + k * 0.95f;
                        float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                        Draw.Line(cx + dx * r * 0.05f, cy + dy * r * 0.05f, cx + dx * r * 0.62f, cy + dy * r * 0.62f, r * 0.13f, white);
                    }
                    break;
                case UP_PLASMA:
                    Draw.StrokeCircle(cx, cy, r * 0.55f, white);
                    Draw.Circle(cx, cy, r * 0.30f, white);
                    Draw.Circle(cx, cy, r * 0.14f, col);
                    break;
                case UP_GRAV:
                    Draw.Circle(cx, cy, r * 0.22f, white);
                    Draw.StrokeCircle(cx, cy, r * 0.48f, col);
                    Draw.Circle(cx, cy, r * 0.09f, col);
                    break;
                case UP_SALVO:
                    for (int k = -1; k <= 1; k++)
                    {
                        float a = -Mathf.PI / 2f + k * 0.50f;
                        float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                        Draw.Line(cx + dx * r * 0.06f, cy + dy * r * 0.06f, cx + dx * r * 0.62f, cy + dy * r * 0.62f, r * 0.13f, white);
                    }
                    Draw.StrokeCircle(cx, cy, r * 0.16f, col);
                    break;
                case UP_CRIT:
                    Draw.Diamond(cx, cy, r * 1.15f, col);
                    Draw.Diamond(cx, cy, r * 0.5f, white);
                    break;
                default: // UP_REGEN
                    Draw.Circle(cx, cy, r * 0.52f, WithA(col, 80f / 255f));
                    Draw.Rect(cx - r * 0.17f, cy - r * 0.55f, cx + r * 0.17f, cy + r * 0.55f, white);
                    Draw.Rect(cx - r * 0.55f, cy - r * 0.17f, cx + r * 0.55f, cy + r * 0.17f, white);
                    break;
            }
        }

        // ================================================================ прокачка

        void DrawLevelUp()
        {
            float cx = vw * 0.5f;
            Draw.Rect(0f, 0f, vw, REF_H, new Color(4f / 255f, 5f / 255f, 15f / 255f, 205f / 255f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.12f), 150f);
            Draw.Scanlines(0f, 0f, vw, REF_H, 0.04f);
            Draw.Text("ПРОКАЧКА", cx, 250f, 108f, curAccent, true, true, 1);
            Draw.Text("УРОВЕНЬ " + level + "  •  выбери улучшение", cx, 350f, 36f, WithA(Color.white, 180f / 255f), false, true, 1);

            for (int i = 0; i < levelupCount; i++)
            {
                int id = levelupChoice[i];
                if (id < 0) continue;
                Rect r = CardRect(i);
                Color col = UP_COLOR[id];
                PixelCell(r.xMin, r.yMin, r.xMax, r.yMax, col, 0.40f, 0.55f, 3f);

                DrawUpgradeIcon(id, r.xMax - 100f, r.yMin + 118f, 74f, col);
                Draw.Text(UP_NAME[id], r.xMin + 40f, r.yMin + 66f, 42f, col, true, true, 0);
                Draw.Text("УР. " + up[id] + "/" + UP_MAX[id], r.xMin + 40f, r.yMin + 100f, 26f, WithA(Color.white, 170f / 255f), false, true, 0);
                float pipW = 34f, pipGap = 8f;
                for (int k = 0; k < UP_MAX[id]; k++)
                {
                    Color pc = k < up[id] ? col : WithA(Color.white, 50f / 255f);
                    float px = r.xMin + 40f + k * (pipW + pipGap);
                    Draw.Rect(px, r.yMin + 150f, px + pipW, r.yMin + 164f, pc);
                }
                Draw.Text(UP_DESC[id], r.xMin + 40f, r.yMin + 206f, 28f, WithA(Color.white, 225f / 255f), false, true, 0);
            }
        }

        // ================================================================ финал

        void DrawStatRow(float cx, float cy, string cap, string value, float alpha)
        {
            Draw.Text(cap, cx - 30f, cy, 36f, WithA(Color.white, 158f * alpha / 255f), false, true, 2);
            Draw.Text(value, cx + 30f, cy, 40f, WithA(Color.white, 242f * alpha / 255f), true, true, 0);
        }

        void DrawGameOver()
        {
            float t = nowSec;
            float cx = vw * 0.5f;
            float appear = Mathf.Clamp01(gameOverTimer / 0.5f);
            Draw.Rect(0f, 0f, vw, REF_H, new Color(4f / 255f, 5f / 255f, 15f / 255f, 184f * appear / 255f));
            if (appear <= 0.05f) return;

            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.10f * appear), 150f);
            PixelPanel(70f, 300f, 1010f, 1620f, curAccent, 0.55f, 0.48f);

            Draw.Text("РАКЕТА СБИТА", cx, 340f, 100f, WithA(curAccent, appear), true, true, 1);

            if (newRecord)
            {
                Color gold = Hex(0xFFDB73);
                float a = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 3.4f));
                Draw.Text("НОВЫЙ РЕКОРД!", cx, 480f, 56f, MulA(gold, a), true, true, 1);
            }

            Draw.Text("СЧЁТ", cx, 590f, 40f, WithA(Color.white, 140f * appear / 255f), false, true, 1);
            Draw.Text(FormatScore(score), cx, 690f, 145f, WithA(curOrb, appear), true, true, 1);

            float sy = 860f;
            DrawStatRow(cx, sy, "Рекорд", FormatScore(Mathf.Max(best, score)), appear); sy += 54f;
            DrawStatRow(cx, sy, "Продержался", FormatTime(playTime), appear); sy += 54f;
            DrawStatRow(cx, sy, "Уровень", level.ToString(), appear); sy += 54f;
            DrawStatRow(cx, sy, "Ядер собрано", coresCollected.ToString(), appear); sy += 54f;
            DrawStatRow(cx, sy, "Макс. комбо", maxCombo.ToString(), appear); sy += 54f;
            DrawStatRow(cx, sy, "Дронов сбито", dronesCleared.ToString(), appear);

            if (gameOverTimer > 0.9f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                Rect r1 = RestartBtn();
                DrawButton(r1.xMin, r1.yMin, r1.xMax, r1.yMax, "В БОЙ СНОВА", 58f, curOrb, true, pulse);
                Rect r2 = ToMenuBtn();
                DrawButton(r2.xMin, r2.yMin, r2.xMax, r2.yMax, "В МЕНЮ", 40f, WithA(Color.white, 180f / 255f), false, 0f);
            }
        }
    }
}
