using System.Text;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ профиль пилота: загрузка/сохранение

        void LoadProfile()
        {
            bestWave = PlayerPrefs.GetInt("oreshnik_best_wave", 0);
            bestLevel = PlayerPrefs.GetInt("oreshnik_best_level", 0);
            totalDrones = PlayerPrefs.GetInt("oreshnik_total_drones", 0);
            totalCores = PlayerPrefs.GetInt("oreshnik_total_cores", 0);
            totalTime = PlayerPrefs.GetFloat("oreshnik_total_time", 0f);
            lastLevel = PlayerPrefs.GetInt("oreshnik_last_level", 0);
            lastScore = PlayerPrefs.GetInt("oreshnik_last_score", 0);
            rankPoints = PlayerPrefs.GetInt("oreshnik_rank_points", 0);
            for (int i = 0; i < UP_COUNT; i++) lastUp[i] = 0;
            string raw = PlayerPrefs.GetString("oreshnik_last_up", "");
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split(',');
                for (int i = 0; i < UP_COUNT; i++)
                {
                    int v = 0;
                    if (i < parts.Length) int.TryParse(parts[i], out v);
                    lastUp[i] = Mathf.Clamp(v, 0, UP_MAX[i]);
                }
            }
        }

        void SaveProfileStats()
        {
            if (wave > bestWave) bestWave = wave;
            if (level > bestLevel) bestLevel = level;
            totalDrones += dronesCleared;
            totalCores += coresCollected;
            totalTime += playTime;
            lastLevel = level;
            lastScore = score;
            for (int i = 0; i < UP_COUNT; i++) lastUp[i] = up[i];
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < UP_COUNT; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(up[i]);
            }
            PlayerPrefs.SetInt("oreshnik_best_wave", bestWave);
            PlayerPrefs.SetInt("oreshnik_best_level", bestLevel);
            PlayerPrefs.SetInt("oreshnik_total_drones", totalDrones);
            PlayerPrefs.SetInt("oreshnik_total_cores", totalCores);
            PlayerPrefs.SetFloat("oreshnik_total_time", totalTime);
            PlayerPrefs.SetInt("oreshnik_last_level", lastLevel);
            PlayerPrefs.SetInt("oreshnik_last_score", lastScore);
            PlayerPrefs.SetInt("oreshnik_rank_points", rankPoints);
            PlayerPrefs.SetString("oreshnik_last_up", sb.ToString());
            PlayerPrefs.Save();
        }

        void AddRankPoints(int n)
        {
            if (n <= 0) return;
            int before = RankIndexFor(rankPoints);
            rankPoints += n;
            PlayerPrefs.SetInt("oreshnik_rank_points", rankPoints);
            PlayerPrefs.Save();
            int after = RankIndexFor(rankPoints);
            if (after > before)
            {
                string name = RANK_NAME[after];
                rankUpText = name;
                rankUpTimer = 2.4f;
                audio.Play("levelup", 0.85f);
                SpawnBurst(orbX, orbY, RANK_COLOR[after], 28, 3.8f, 0.7f, true);
                AddText("ЗВАНИЕ: " + name, orbX, orbY + 1.0f, RANK_COLOR[after], 44, 1.6f);
                comboPop = 1f;
            }
        }

        // ================================================================ сохранение забега

        const string SAVE_KEY = "oreshnik_save";
        const string SAVE_SALT = "Oreshnik-2026-save-v1";
        const int SAVE_VER = 2;

        static int SaveHash(string s)
        {
            unchecked
            {
                int h = (int)0x811C9DC5;
                byte[] data = Encoding.UTF8.GetBytes(s + SAVE_SALT);
                for (int i = 0; i < data.Length; i++)
                {
                    h = h ^ (data[i] & 0xFF);
                    h *= 16777619;
                }
                return h;
            }
        }

        void WriteSave()
        {
            if (state != ST_PLAYING) return;
            if (continuesLeft <= 0) return;
            if (wave < 1) return;
            StringBuilder sb = new StringBuilder();
            sb.Append(SAVE_VER).Append('|');
            sb.Append(wave).Append('|');
            sb.Append(score).Append('|');
            sb.Append(shields).Append('|');
            sb.Append(level).Append('|');
            sb.Append(xp).Append('|');
            sb.Append((int)playTime).Append('|');
            sb.Append(coresCollected).Append('|');
            sb.Append(dronesCleared).Append('|');
            sb.Append(maxCombo).Append('|');
            sb.Append(continuesLeft).Append('|');
            sb.Append(rankPoints).Append('|');
            for (int i = 0; i < UP_COUNT; i++)
            {
                sb.Append(Mathf.Clamp(up[i], 0, UP_MAX[i]));
                if (i < UP_COUNT - 1) sb.Append(',');
            }
            string payload = sb.ToString();
            string full = payload + "#" + SaveHash(payload);
            PlayerPrefs.SetString(SAVE_KEY, full);
            PlayerPrefs.Save();
        }

        void ClearSave()
        {
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();
        }

        static bool TryParseInt(string s, out int v)
        {
            return int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out v);
        }

        RunSave ReadSave()
        {
            string raw = PlayerPrefs.GetString(SAVE_KEY, "");
            if (string.IsNullOrEmpty(raw)) return null;
            int cut = raw.LastIndexOf('#');
            if (cut <= 0) return null;
            string payload = raw.Substring(0, cut);
            int hash;
            if (!TryParseInt(raw.Substring(cut + 1), out hash)) return null;
            if (hash != SaveHash(payload)) return null;
            string[] f = payload.Split('|');
            if (f.Length < 13) return null;
            int ver;
            if (!TryParseInt(f[0], out ver) || ver != SAVE_VER) return null;
            RunSave s = new RunSave();
            if (!TryParseInt(f[1], out s.wave)) return null;
            if (!TryParseInt(f[2], out s.score)) return null;
            if (!TryParseInt(f[3], out s.shields)) return null;
            if (!TryParseInt(f[4], out s.level)) return null;
            if (!TryParseInt(f[5], out s.xp)) return null;
            float pt;
            if (!float.TryParse(f[6], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pt)) return null;
            s.playTime = pt;
            if (!TryParseInt(f[7], out s.cores)) return null;
            if (!TryParseInt(f[8], out s.drones)) return null;
            if (!TryParseInt(f[9], out s.maxCombo)) return null;
            if (!TryParseInt(f[10], out s.continues)) return null;
            if (!TryParseInt(f[11], out s.rankPoints)) return null;
            string[] parts = f[12].Split(',');
            if (parts.Length != UP_COUNT) return null;
            for (int i = 0; i < UP_COUNT; i++)
            {
                int v;
                if (!TryParseInt(parts[i], out v)) return null;
                if (v < 0 || v > UP_MAX[i]) return null;
                s.up[i] = v;
            }
            if (s.continues != 1) return null;
            if (s.rankPoints < 0 || s.rankPoints > 10000000) return null;
            if (s.wave < 1 || s.wave > 999) return null;
            if (s.score < 0 || s.score > 99999999) return null;
            if (s.shields < 1 || s.shields > 32) return null;
            if (s.level < 1 || s.level > 200) return null;
            if (s.xp < 0 || s.xp > 100000) return null;
            if (s.playTime < 0f || s.playTime > 10000000f) return null;
            if (s.cores < 0 || s.cores > 1000000000 || s.drones < 0 || s.drones > 1000000000) return null;
            if (s.maxCombo < 0 || s.maxCombo > 10000000) return null;
            int maxSh = 4 + s.up[UP_SHIELD];
            if (s.shields > maxSh) s.shields = maxSh;
            return s;
        }

        bool HasSave() { return ReadSave() != null; }

        void ContinueRun()
        {
            RunSave s = ReadSave();
            if (s == null) return;
            state = ST_PLAYING;
            stateTime = 0f;
            blockPointer = pHeld;

            ClearEntities();
            texts.Clear();

            wave = s.wave;
            waveTime = 0f;
            playTime = s.playTime;
            score = s.score;
            level = s.level;
            xp = s.xp;
            for (int i = 0; i < UP_COUNT; i++) up[i] = s.up[i];
            maxCombo = s.maxCombo;
            coresCollected = s.cores;
            dronesCleared = s.drones;
            rankPoints = s.rankPoints;
            continuesLeft = 0;
            ClearSave();
            rankUpTimer = 0f;
            shields = Mathf.Max(1, Mathf.Min(s.shields - 1, MaxShieldsNow()));

            energy = 0f; superTimer = 0f;
            combo = 0; comboTimer = 0f; comboPop = 0f;
            newRecord = false;
            hitStop = 0f; shake = 0f; gameOverTimer = 0f;

            orbX = 0f; orbY = -5.0f; orbVx = 0f; orbVy = 0f;
            launchT = 0f;
            heroAngle = 0f;
            heroFlame = 1f;
            blockPointer = true;
            invuln = 1.6f;
            pulseCooldown = 0f; pulseAnim = -1f;
            gravCooldown = 0f; gravTimer = 0f;
            salvoCooldown = 0f; salvoAnim = -1f;
            slowTimer = 0f; magnetTimer = 0f; rageTimer = 0f;
            regenTimer = 0f;
            chargeTimer = 0.4f; droneTimer = 3.2f; ringTimer = 10f;
            DirectorReset();
            wavePlan.Clear();
            for (int i = 0; i < patternCd.Length; i++) patternCd[i] = 0;
            patternLast = -1;
            hintTimer = 0f;
            announceText = "ВОЛНА " + wave;
            announceSub = "ПРОДОЛЖЕНИЕ • ЩИТ −1";
            announceTimer = 2.0f;
            lastTapTime = -10f;
            gunVis = 0f; gunFireTimer = 0f; gunFlashL = 0f; gunFlashR = 0f;

            ApplyThemeInstant(wave - 1);
            ShowOrbVisuals(true);
            audio.SetMusicVolume(0.34f);
            audio.StartMusic();
            audio.ResumeMusic();
            audio.Play("start", 0.9f);
            SpawnBurst(orbX, orbY, curOrb, 20, 3.2f, 0.6f, true);
            SpawnBurst(orbX, orbY, curAccent, 10, 2.0f, 0.45f, false);
        }

        // ================================================================ экран профиля пилота

        void OpenProfile(int from, bool fromMenu)
        {
            profileFrom = from;
            profileFromMenu = fromMenu;
            state = ST_PROFILE;
            stateTime = 0f;
            blockPointer = pHeld;
            audio.Play("click", 0.6f);
        }

        void CloseProfile()
        {
            state = profileFrom;
            stateTime = 0f;
            blockPointer = pHeld;
            lastTapTime = -10f;
            if (profileFrom == ST_MENU) menuCooldown = 0.45f;
            audio.Play("click", 0.6f);
        }

        void UpdateProfile(float udt)
        {
            stateTime += udt;
            if (pDown && stateTime > 0.2f)
            {
                if (Has(ProfileBackBtn(), pDownVx, pDownVy)) CloseProfile();
            }
        }

        static string FmtNum(float v)
        {
            return ((int)(v * 10f) / 10f).ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }

        static string UpValueText(int id, int lvl)
        {
            switch (id)
            {
                case UP_SPEED: return "+" + (8 * lvl) + "% к скорости";
                case UP_MAGNET: return "+" + (18 * lvl) + "% к радиусу сбора";
                case UP_SHIELD: return "макс. щитов: " + (4 + lvl);
                case UP_PULSE: return "радиус +" + (8 * lvl) + "%, откат −" + (8 * lvl) + "%";
                case UP_ENERGY: return "заряд супера +" + (12 * lvl) + "%";
                case UP_SUPER: return "гиперзвук: " + FmtNum(5f + 1.5f * lvl) + " с";
                case UP_SHARD: return lvl <= 0 ? "нет" : "осколки: " + FmtNum(0.7f + 0.15f * (lvl - 1)) + " м";
                case UP_PLASMA: return "урон вспышки: " + (1 + lvl);
                case UP_GRAV: return "тянет " + FmtNum(3.0f + 0.8f * lvl) + " с, откат " + FmtNum(18f * (1f - 0.15f * lvl)) + " с";
                case UP_SALVO: return "радиус +" + (10 * lvl) + "%, откат −" + (10 * lvl) + "%";
                case UP_CRIT: return "шанс крита: " + (8 * lvl) + "%";
                default: return lvl <= 0 ? "нет" : "щит раз в " + (30 - 8 * (lvl - 1)) + " с";
            }
        }

        void Frame(float l, float t, float r, float b, float th, Color c)
        {
            Draw.Rect(l, t, r, t + th, c);
            Draw.Rect(l, b - th, r, b, c);
            Draw.Rect(l, t, l + th, b, c);
            Draw.Rect(r - th, t, r, b, c);
        }

        void DrawProfile()
        {
            float t = nowSec;
            float cx = vw * 0.5f;
            Draw.Rect(0f, 0f, vw, REF_H, new Color(5f / 255f, 8f / 255f, 20f / 255f, 242f / 255f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.12f), 150f);
            Draw.Scanlines(0f, 0f, vw, REF_H, 0.04f);

            // мягкое свечение под аватаром
            Draw.Soft(240f, 410f, 220f, MulA(curAccent, 0.10f + 0.04f * Mathf.Sin(t * 2f)));

            Draw.Text("ПРОФИЛЬ ПИЛОТА", cx, 110f, 62f, curAccent, true, true, 1);

            bool cur = !profileFromMenu;
            int[] ups = cur ? up : lastUp;
            int lv = cur ? level : lastLevel;
            int runWave = cur ? wave : 0;
            int runScore = cur ? score : lastScore;

            // ---- карточка героя ----
            PixelPanel(60f, 170f, 1020f, 650f, curAccent, 0.50f, 0.50f);

            // аватар: та же ракета-Орешник, крупно
            Draw.StrokeCircle(240f, 400f, 150f, WithA(curOrb, 190f / 255f));
            Draw.Circle(240f, 400f, 146f, WithA(curOrb, 18f / 255f));
            Color bodyCol = LerpColor(Hex(0xE6EEFF), curOrb, 0.12f);
            DrawHeroRocket(240f, 405f, 0f, 1.75f, bodyCol, curAccent, 0.75f + 0.15f * Mathf.Sin(t * 7f), t, false);
            Draw.Text("ОРЕШНИК", 240f, 600f, 34f, curOrb, true, true, 1);

            // ---- текстовая часть карточки ----
            float tx = 420f;
            int ri = RankIndexFor(rankPoints);
            Color rc = RANK_COLOR[ri];
            Draw.Text("ЗВАНИЕ", tx, 216f, 22f, WithA(Color.white, 130f / 255f), false, true, 0);
            Draw.Text(RANK_NAME[ri], tx, 260f, 42f, rc, true, true, 0);
            bool hasNext = ri < RANK_NAME.Length - 1;
            int rpFrom = RANK_POINTS[ri];
            int rpTo = hasNext ? RANK_POINTS[ri + 1] : rpFrom + 1;
            float kr = Mathf.Clamp01((float)(rankPoints - rpFrom) / (rpTo - rpFrom));
            Draw.Rect(tx, 294f, 980f, 308f, WithA(Color.white, 30f / 255f));
            Draw.Rect(tx, 294f, tx + (980f - tx) * kr, 308f, rc);
            string rankLine = hasNext
                ? "ОЧКИ ЗВАНИЯ " + rankPoints + " / " + rpTo + "  →  «" + RANK_NAME[ri + 1] + "»"
                : "ОЧКИ ЗВАНИЯ " + rankPoints + "  •  ВЫСШЕЕ ЗВАНИЕ";
            Draw.Text(rankLine, 980f, 332f, 21f, WithA(Color.white, 155f / 255f), false, true, 2);

            string lvText = lv <= 0 ? "УРОВЕНЬ —" : "УРОВЕНЬ " + lv;
            Draw.Text(lvText, tx, 384f, 34f, curAccent, true, true, 0);

            if (cur)
            {
                int need = XpNeedFor(level);
                float k = Mathf.Clamp01((float)xp / need);
                Draw.Rect(tx, 410f, 980f, 424f, WithA(Color.white, 34f / 255f));
                Draw.Rect(tx, 410f, tx + (980f - tx) * k, 424f, curOrb);
                Draw.Text("ОПЫТ " + xp + " / " + need, 980f, 448f, 22f, WithA(Color.white, 140f / 255f), false, true, 2);
                Draw.Text("ВОЛНА " + runWave + "  •  СЧЁТ " + FormatScore(runScore), tx, 494f, 30f, WithA(Color.white, 220f / 255f), true, true, 0);
                Draw.Text("ТЕКУЩИЙ ЗАБЕГ", tx, 540f, 22f, WithA(curAccent, 190f / 255f), false, true, 0);
            }
            else if (lastLevel <= 0)
            {
                Draw.Text("Забегов ещё не было", tx, 442f, 28f, WithA(Color.white, 150f / 255f), false, true, 0);
                Draw.Text("Нажми «В БОЙ» и собери первый опыт", tx, 482f, 24f, WithA(Color.white, 115f / 255f), false, true, 0);
            }
            else
            {
                Draw.Text("ПОСЛЕДНИЙ ЗАБЕГ", tx, 436f, 22f, WithA(curAccent, 190f / 255f), false, true, 0);
                Draw.Text("СЧЁТ " + FormatScore(runScore), tx, 480f, 30f, WithA(Color.white, 220f / 255f), true, true, 0);
            }
            Draw.Text("★ звание растёт за тяжёлых врагов и боссов", 980f, 612f, 20f, WithA(Color.white, 120f / 255f), false, true, 2);

            // ---- постоянная статистика: 2 колонки × 3 строки ----
            string[] statCap = { "РЕКОРД", "ЗАБЕГОВ", "ЛУЧШАЯ ВОЛНА", "СБИТО ДРОНОВ", "СОБРАНО ЯДЕР", "В НЕБЕ" };
            string[] statVal = { FormatScore(best), runs.ToString(), bestWave.ToString(), FormatScore(totalDrones), FormatScore(totalCores), FormatTime(totalTime) };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float l = 60f + col * 470f;
                float r = l + 450f;
                float y = 680f + row * 78f;
                Draw.TileCamo(l, y, r - l, 66f, new Color(1f, 1f, 1f, 0.28f), 120f);
                Draw.Rect(l, y, r, y + 66f, new Color(0.025f, 0.04f, 0.06f, 0.50f));
                Frame(l, y, r, y + 66f, 2f, WithA(curAccent, 0.35f));
                Draw.Text(statCap[i], l + 18f, y + 33f, 21f, WithA(Color.white, 150f / 255f), false, true, 0);
                Draw.Text(statVal[i], r - 18f, y + 33f, 30f, Color.white, true, true, 2);
            }

            // ---- прокачка: 2 колонки × 6 строк ----
            Draw.Text("ХАРАКТЕРИСТИКИ ПРОКАЧКИ", cx, 960f, 38f, curAccent, true, true, 1);
            for (int i = 0; i < UP_COUNT; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float l = 60f + col * 475f;
                float r = l + 455f;
                float y = 1005f + row * 112f;
                int lvl = Mathf.Clamp(ups[i], 0, UP_MAX[i]);
                Color colU = UP_COLOR[i];
                Draw.TileCamo(l, y, r - l, 100f, new Color(1f, 1f, 1f, 0.28f), 120f);
                Draw.Rect(l, y, r, y + 100f, new Color(0.025f, 0.04f, 0.06f, 0.50f));
                bool maxed = lvl >= UP_MAX[i] && lvl > 0;
                Frame(l, y, r, y + 100f, maxed ? 3f : 2f, WithA(colU, (maxed ? 210f : 90f) / 255f));

                Draw.Text(UP_NAME[i], l + 16f, y + 24f, 24f, colU, true, true, 0);
                Draw.Text(lvl + "/" + UP_MAX[i], r - 16f, y + 24f, 22f, WithA(Color.white, 165f / 255f), false, true, 2);

                int maxLv = UP_MAX[i];
                float gap = 6f;
                float pipW = ((r - l - 32f) - gap * (maxLv - 1)) / maxLv;
                for (int k = 0; k < maxLv; k++)
                {
                    Color pc = k < lvl ? colU : WithA(Color.white, 44f / 255f);
                    float px = l + 16f + k * (pipW + gap);
                    Draw.Rect(px, y + 42f, px + pipW, y + 52f, pc);
                }
                Draw.Text(UpValueText(i, lvl), l + 16f, y + 76f, 21f, WithA(Color.white, 225f / 255f), false, true, 0);
            }

            Rect rb = ProfileBackBtn();
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
            DrawButton(rb.xMin, rb.yMin, rb.xMax, rb.yMax, "НАЗАД", 44f, curOrb, true, pulse);
        }
    }
}
