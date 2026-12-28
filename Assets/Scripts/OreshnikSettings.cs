using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ настройки игры

        int settingsFrom = ST_MENU;
        int settingsDrag = -1; // 0 — музыка, 1 — звуки
        float musicUser = 1f;
        float sfxUser = 1f;
        bool vibroOn = true;
        float resetConfirmTimer = 0f;
        float settingsMsgTimer = 0f;
        string settingsMsg = "";

        void LoadSettings()
        {
            musicUser = Mathf.Clamp01(PlayerPrefs.GetFloat("oreshnik_vol_music", 1f));
            sfxUser = Mathf.Clamp01(PlayerPrefs.GetFloat("oreshnik_vol_sfx", 1f));
            vibroOn = PlayerPrefs.GetInt("oreshnik_vibro", 1) != 0;
        }

        void SaveSettings()
        {
            PlayerPrefs.SetFloat("oreshnik_vol_music", musicUser);
            PlayerPrefs.SetFloat("oreshnik_vol_sfx", sfxUser);
            PlayerPrefs.SetInt("oreshnik_vibro", vibroOn ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ApplySettings()
        {
            if (audio != null)
            {
                audio.SetUserMusic(musicUser);
                audio.SetUserSfx(sfxUser);
            }
        }

        void Vibrate()
        {
            if (!vibroOn) return;
            Handheld.Vibrate();
        }

        Rect MusicSlider() { return RRct(150f, 640f, 930f, 664f); }
        Rect SfxSlider() { return RRct(150f, 810f, 930f, 834f); }
        Rect VibroBtn() { return RRct(150f, 900f, 930f, 1006f); }
        Rect ResetBtn() { return RRct(150f, 1090f, 930f, 1196f); }
        Rect SettingsBackBtn() { return RRct(vw * 0.5f - 220f, 1440f, vw * 0.5f + 220f, 1550f); }

        void OpenSettings(int from)
        {
            settingsFrom = from;
            state = ST_SETTINGS;
            stateTime = 0f;
            blockPointer = pHeld;
            settingsDrag = -1;
            resetConfirmTimer = 0f;
            audio.Play("click", 0.6f);
        }

        void CloseSettings()
        {
            state = settingsFrom;
            stateTime = 0f;
            blockPointer = pHeld;
            lastTapTime = -10f;
            settingsDrag = -1;
            if (settingsFrom == ST_MENU) menuCooldown = 0.45f;
            SaveSettings();
            audio.Play("click", 0.6f);
        }

        bool SliderHit(Rect rc, float x, float y)
        {
            return x >= rc.xMin - 24f && x <= rc.xMax + 24f && y >= rc.yMin - 44f && y <= rc.yMax + 44f;
        }

        void ApplyDragValue()
        {
            Rect rc = settingsDrag == 0 ? MusicSlider() : SfxSlider();
            float v = Mathf.Clamp01((pVx - rc.xMin) / (rc.xMax - rc.xMin));
            v = Mathf.Round(v * 20f) / 20f; // шаг 5%
            if (settingsDrag == 0)
            {
                if (musicUser != v) { musicUser = v; audio.SetUserMusic(musicUser); }
            }
            else
            {
                if (sfxUser != v) { sfxUser = v; audio.SetUserSfx(sfxUser); }
            }
        }

        void DoResetProgress()
        {
            string[] keys = {
                "oreshnik_best", "oreshnik_runs", "oreshnik_best_wave", "oreshnik_best_level",
                "oreshnik_total_drones", "oreshnik_total_cores", "oreshnik_total_time",
                "oreshnik_last_level", "oreshnik_last_score", "oreshnik_rank_points",
                "oreshnik_last_up", "oreshnik_save"
            };
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
            best = 0;
            runs = 0;
            LoadProfile();
            settingsMsg = "ПРОГРЕСС СБРОШЕН";
            settingsMsgTimer = 2.0f;
            audio.Play("levelup", 0.7f);
        }

        void UpdateSettings(float udt)
        {
            stateTime += udt;
            if (resetConfirmTimer > 0f) resetConfirmTimer -= udt;
            if (settingsMsgTimer > 0f) settingsMsgTimer -= udt;

            if (pDown)
            {
                if (SliderHit(MusicSlider(), pDownVx, pDownVy)) { settingsDrag = 0; ApplyDragValue(); }
                else if (SliderHit(SfxSlider(), pDownVx, pDownVy)) { settingsDrag = 1; ApplyDragValue(); }
                else if (Has(VibroBtn(), pDownVx, pDownVy))
                {
                    vibroOn = !vibroOn;
                    SaveSettings();
                    audio.Play("click", 0.7f);
                }
                else if (Has(ResetBtn(), pDownVx, pDownVy))
                {
                    if (resetConfirmTimer > 0f) { DoResetProgress(); resetConfirmTimer = 0f; }
                    else resetConfirmTimer = 3.0f;
                    audio.Play("click", 0.6f);
                }
                else if (Has(SettingsBackBtn(), pDownVx, pDownVy))
                {
                    CloseSettings();
                    return;
                }
            }

            if (settingsDrag >= 0)
            {
                if (pHeld)
                {
                    ApplyDragValue();
                }
                else
                {
                    if (settingsDrag == 1) audio.Play("click", Mathf.Max(0.3f, sfxUser));
                    settingsDrag = -1;
                    SaveSettings();
                }
            }
        }

        void DrawSlider(Rect rc, float val, Color col)
        {
            float cy = (rc.yMin + rc.yMax) * 0.5f;
            float h = 16f;
            Draw.Rect(rc.xMin, cy - h * 0.5f, rc.xMax, cy + h * 0.5f, new Color(0.02f, 0.03f, 0.05f, 0.85f));
            Frame(rc.xMin, cy - h * 0.5f, rc.xMax, cy + h * 0.5f, 2f, WithA(col, 0.45f));
            float kx = rc.xMin + (rc.xMax - rc.xMin) * Mathf.Clamp01(val);
            if (kx > rc.xMin) Draw.Rect(rc.xMin, cy - h * 0.5f, kx, cy + h * 0.5f, WithA(col, 0.85f));
            Draw.Soft(kx, cy, 34f, WithA(col, 0.35f));
            Draw.Circle(kx, cy, 20f, new Color(0.03f, 0.05f, 0.07f, 1f));
            Draw.StrokeCircle(kx, cy, 20f, WithA(col, 0.95f));
            Draw.Circle(kx, cy, 7f, col);
        }

        void DrawSettings()
        {
            float t = nowSec;
            float cx = vw * 0.5f;
            Draw.Rect(0f, 0f, vw, REF_H, new Color(0.008f, 0.012f, 0.03f, 0.72f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.10f), 150f);

            PixelPanel(90f, 300f, 990f, 1620f, curAccent, 0.55f, 0.52f);

            Draw.Text("НАСТРОЙКИ", cx, 430f, 76f, curOrb, true, true, 1);
            Draw.Rect(cx - 150f, 498f, cx + 150f, 502f, WithA(curAccent, 0.6f));
            Draw.Diamond(cx, 500f, 14f, curAccent);

            // Музыка
            Draw.Text("МУЗЫКА", 150f, 566f, 34f, WithA(Color.white, 225f / 255f), true, true, 0);
            Draw.Text(Mathf.RoundToInt(musicUser * 100f) + "%", 930f, 566f, 34f, curAccent, true, true, 2);
            DrawSlider(MusicSlider(), musicUser, curAccent);

            // Звуки
            Draw.Text("ЗВУКИ", 150f, 736f, 34f, WithA(Color.white, 225f / 255f), true, true, 0);
            Draw.Text(Mathf.RoundToInt(sfxUser * 100f) + "%", 930f, 736f, 34f, curOrb, true, true, 2);
            DrawSlider(SfxSlider(), sfxUser, curOrb);

            // Вибрация
            Rect vb = VibroBtn();
            Draw.TileCamo(vb.xMin, vb.yMin, vb.xMax - vb.xMin, vb.yMax - vb.yMin, new Color(1f, 1f, 1f, 0.28f), 120f);
            Draw.Rect(vb.xMin, vb.yMin, vb.xMax, vb.yMax, new Color(0.025f, 0.04f, 0.06f, 0.50f));
            Frame(vb.xMin, vb.yMin, vb.xMax, vb.yMax, 2.5f, WithA(curAccent, 0.55f));
            float vcy = (vb.yMin + vb.yMax) * 0.5f;
            Draw.Text("ВИБРАЦИЯ", 180f, vcy, 34f, WithA(Color.white, 225f / 255f), true, true, 0);
            float tx = vb.xMax - 200f, tw = 140f;
            bool on = vibroOn;
            Draw.Rect(tx, vcy - 24f, tx + tw, vcy + 24f, WithA(on ? curAccent : Color.white, on ? 0.28f : 0.10f));
            Frame(tx, vcy - 24f, tx + tw, vcy + 24f, 3f, WithA(on ? curAccent : Color.white, 0.6f));
            Draw.Circle(tx + (on ? tw - 26f : 26f), vcy, 18f, on ? curAccent : WithA(Color.white, 0.7f));
            Draw.Text(on ? "ВКЛ" : "ВЫКЛ", tx - 18f, vcy, 30f, on ? curAccent : WithA(Color.white, 170f / 255f), true, true, 2);

            // Сброс прогресса
            Rect rb = ResetBtn();
            bool confirm = resetConfirmTimer > 0f;
            DrawButton(rb.xMin, rb.yMin, rb.xMax, rb.yMax,
                confirm ? "ТОЧНО СБРОСИТЬ?" : "СБРОСИТЬ ПРОГРЕСС",
                confirm ? 44f : 36f,
                confirm ? Hex(0xFF6B4A) : WithA(Color.white, 200f / 255f),
                false,
                confirm ? (0.5f + 0.5f * Mathf.Sin(t * 8f)) : 0f);

            if (settingsMsgTimer > 0f)
                Draw.Text(settingsMsg, cx, 1290f, 32f, WithA(curAccent, Mathf.Clamp01(settingsMsgTimer / 0.4f)), true, true, 1);

            Draw.Text("Громкость и вибрация сохраняются автоматически", cx, 1360f, 24f, WithA(Color.white, 140f / 255f), false, true, 1);

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            Rect bb = SettingsBackBtn();
            DrawButton(bb.xMin, bb.yMin, bb.xMax, bb.yMax, "НАЗАД", 48f, curOrb, true, pulse);
        }
    }
}
