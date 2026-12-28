using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ «Что нового» после обновления

        class ChangelogEntry
        {
            public string ver;
            public string[] lines;
        }

        /// <summary>Журнал изменений по версиям (Application.version). Новые версии добавлять сверху.</summary>
        static readonly ChangelogEntry[] CHANGELOG = {
            new ChangelogEntry { ver = "2.14", lines = new[] {
                "Три фоновых трека — чередуются между забегами",
                "Игровое поле растянуто на весь экран",
                "Кнопки и информация раздвинуты по краям",
                "Живой фон: туманность, звёзды с лучами, кометы",
                "Реалистичные взрывы: кадровая анимация с дымом",
                "Рамки меню — зелёный неон",
            } },
            new ChangelogEntry { ver = "2.13", lines = new[] {
                "Ракета перерисована: жёлуди, стальные бандажи, плавники",
                "Тяжёлая прокачка: медленнее уровни, меньше прибавки",
                "Живой космос: кометы, лучи звёзд, дрейфующий мусор",
                "Новая вкладка «МАНУАЛ»: руководство, ТТХ, журнал",
                "Кольца-бонусы теперь — крылатые БПЛА «Герань»",
                "Враги и боссы доворачивают нос к ракете",
                "У врагов и боссов крутятся винты и пропеллеры",
                "Ракета летит носом вперёд, без кругов подсветки",
                "Пламя: тёплое в полёте и голубое на гиперзвуке",
            } },
            new ChangelogEntry { ver = "2.12", lines = new[] {
                "Новая иконка приложения — ракета «Орешник»",
                "Исправлена ориентация спрайтов героя и дронов",
            } },
            new ChangelogEntry { ver = "2.10", lines = new[] {
                "Возвращён ярлык и запуск приложения",
                "Автообновление снова работает",
            } },
            new ChangelogEntry { ver = "2.9", lines = new[] {
                "Реалистичнее герой и все 18 дронов",
                "Векторные спрайты: обводки, градиенты, блики",
                "5 тем оформления героя и пламени",
            } },
            new ChangelogEntry { ver = "2.8", lines = new[] {
                "Новая фоновая музыка",
                "Автообновление из облака",
            } }
        };

        string[] whatsNewLines = null;
        string whatsNewVer = "";

        static string[] ChangelogFor(string ver)
        {
            for (int i = 0; i < CHANGELOG.Length; i++)
                if (CHANGELOG[i].ver == ver) return CHANGELOG[i].lines;
            return null;
        }

        /// <summary>
        /// Показывает окно «Что нового» один раз после обновления:
        /// - если видели прошлую версию (сохранён oreshnik_seen_ver) — показываем при её смене;
        /// - если записи нет, но в PlayerPrefs уже есть данные игры (обновление со старой версии,
        ///   где счётчика ещё не было) — тоже показываем;
        /// - на чистой установке окно не показываем, просто запоминаем версию.
        /// </summary>
        void MaybeShowWhatsNew()
        {
            string cur = Application.version;
            string seen = PlayerPrefs.GetString("oreshnik_seen_ver", "");
            bool returning = PlayerPrefs.HasKey("oreshnik_runs") || PlayerPrefs.HasKey("oreshnik_best")
                || PlayerPrefs.HasKey("oreshnik_best_wave") || PlayerPrefs.HasKey("oreshnik_last_score")
                || PlayerPrefs.HasKey("oreshnik_total_time") || PlayerPrefs.HasKey("oreshnik_save")
                || PlayerPrefs.HasKey("oreshnik_rank_points");
            string[] lines = ChangelogFor(cur);
            if (lines != null && lines.Length > 0 && seen != cur && (seen.Length > 0 || returning))
            {
                whatsNewLines = lines;
                whatsNewVer = cur;
                introSlide = -1; // после окна попадаем сразу в меню (вступление уже видели)
                state = ST_WHATSNEW;
                stateTime = 0f;
                blockPointer = pHeld;
                audio.Play("levelup", 0.75f);
            }
            PlayerPrefs.SetString("oreshnik_seen_ver", cur);
            PlayerPrefs.Save();
        }

        void UpdateWhatsNew(float udt)
        {
            stateTime += udt;
            if (stateTime > 0.25f && pDown) CloseWhatsNew();
        }

        void CloseWhatsNew()
        {
            state = ST_MENU;
            stateTime = 0f;
            menuCooldown = 0.45f;
            blockPointer = pHeld;
            audio.Play("click", 0.6f);
        }

        Rect WhatsNewBtn(float cardBottom)
        {
            float cx = vw * 0.5f;
            float top = cardBottom + 44f;
            return RRct(cx - 220f, top, cx + 220f, top + 110f);
        }

        void DrawWhatsNew()
        {
            float t = nowSec;
            float cx = vw * 0.5f;
            int cnt = whatsNewLines != null ? whatsNewLines.Length : 0;
            float lh = cnt > 12 ? 40f : 54f;
            float fs = cnt > 12 ? 26f : 31f;

            // затемнение и «звёздная пыль» с мерцанием
            Draw.Rect(0f, 0f, vw, REF_H, new Color(0.008f, 0.012f, 0.035f, 0.86f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.10f), 150f);
            Draw.Soft(cx, 620f, 640f, MulA(curAccent, 0.10f + 0.03f * Mathf.Sin(t * 1.8f)));
            for (int i = 0; i < 18; i++)
            {
                float sx = 60f + ((i * 173 + 41) % 960);
                float sy = 120f + ((i * 317 + 97) % 1680);
                float tw = 0.25f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * (1.1f + 0.13f * (i % 5)) + i * 1.7f));
                float sr = 5f + (i % 3) * 2.5f;
                Draw.Diamond(sx, sy, sr * 2f, WithA(curOrb, tw * 0.8f));
            }

            // ---- карточка ----
            float w = Mathf.Min(940f, vw - 80f);
            float l = cx - w * 0.5f, r = cx + w * 0.5f;
            float top = 330f;
            float linesTop = top + 320f;
            float bottom = linesTop + cnt * lh + 66f;

            PixelPanel(l, top, r, bottom, curAccent, 0.55f, 0.64f);

            // медальон с ракетой на верхнем краю карточки
            Draw.Soft(cx, top, 130f, MulA(curOrb, 0.30f + 0.08f * Mathf.Sin(t * 2.6f)));
            Draw.Circle(cx, top, 64f, new Color(0.03f, 0.05f, 0.12f, 1f));
            Draw.StrokeCircle(cx, top, 64f, WithA(curAccent, 0.95f));
            Draw.StrokeCircle(cx, top, 55f, WithA(curAccent, 0.35f));
            EnsureHeroSprites(curThemeIdx);
            int ti = ((curThemeIdx % 5) + 5) % 5;
            Texture2D rocket = _heroSprN[ti];
            if (rocket != null)
            {
                float sway = Mathf.Sin(t * 1.6f) * 4f;
                Draw.ImageRect(rocket, cx - 32f, top - 48f + sway, 64f, 92f, cx, top, 0f, Color.white);
            }

            // заголовок со свечением
            Draw.Text("ЧТО НОВОГО", cx + 3f, top + 134f, 68f, MulA(curAccent, 0.22f), true, false, 1);
            Draw.Text("ЧТО НОВОГО", cx, top + 131f, 66f, curOrb, true, true, 1);

            // чип версии
            string verTxt = "ВЕРСИЯ " + whatsNewVer;
            float chipW = 260f;
            Draw.Rect(cx - chipW * 0.5f, top + 188f, cx + chipW * 0.5f, top + 232f, WithA(curAccent, 0.16f));
            Frame(cx - chipW * 0.5f, top + 188f, cx + chipW * 0.5f, top + 232f, 2f, WithA(curAccent, 0.55f));
            Draw.Text(verTxt, cx, top + 210f, 26f, curAccent, true, true, 1);

            // разделитель
            Draw.Rect(cx - 210f, top + 266f, cx - 34f, top + 269f, WithA(curAccent, 0.45f));
            Draw.Rect(cx + 34f, top + 266f, cx + 210f, top + 269f, WithA(curAccent, 0.45f));
            Draw.Diamond(cx, top + 268f, 16f, curAccent);

            // список новинок
            float y = linesTop;
            for (int i = 0; i < cnt; i++)
            {
                string line = whatsNewLines[i];
                if (string.IsNullOrEmpty(line)) { y += 22f; continue; }
                Draw.Circle(l + 66f, y, 17f, WithA(curAccent, 0.15f));
                Draw.StrokeCircle(l + 66f, y, 17f, WithA(curAccent, 0.45f));
                Draw.Diamond(l + 66f, y, 13f, curAccent);
                Draw.Text(line, l + 98f, y, fs, WithA(Color.white, 232f / 255f), false, true, 0);
                y += lh;
            }

            // кнопка и подсказка
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            Rect bb = WhatsNewBtn(bottom);
            DrawButton(bb.xMin, bb.yMin, bb.xMax, bb.yMax, "ПОНЯТНО", 48f, curOrb, true, pulse);
            Draw.Text("коснись экрана, чтобы продолжить", cx, bb.yMax + 46f, 26f, WithA(Color.white, 140f / 255f), false, true, 1);
        }
    }
}
