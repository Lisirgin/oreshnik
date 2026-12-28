using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame
    {
        // ================================================================ МАНУАЛ: руководство пилота
        // Сюда дописываются все изменения и новшества игры (раздел «Журнал изменений»).

        class ManualEntry
        {
            public int kind;   // 0 — заголовок раздела, 1 — подзаголовок, 2 — строка, 3 — цветная строка
            public string text;
            public Color col;
            public float gap;
            public float h;
            public float y;
        }

        readonly List<ManualEntry> manualEntries = new List<ManualEntry>();
        bool manualBuilt = false;
        float manualTotalH = 0f;

        float manualScroll = 0f;
        float manualScrollMax = 0f;
        float manualVel = 0f;
        float manualLastVy = 0f;
        bool manualHeld = false;

        const float MAN_VIEW_X = 78f;
        const float MAN_VIEW_TOP = 264f;
        const float MAN_VIEW_BOT = 1738f;

        Rect ManualBackBtn() { return RRct(vw * 0.5f - 220f, 1764f, vw * 0.5f + 220f, 1858f); }

        void OpenManual()
        {
            state = ST_MANUAL;
            stateTime = 0f;
            blockPointer = pHeld;
            manualHeld = false;
            manualVel = 0f;
            manualScroll = 0f;
            audio.Play("click", 0.6f);
        }

        void CloseManual()
        {
            state = ST_MENU;
            stateTime = 0f;
            blockPointer = pHeld;
            lastTapTime = -10f;
            menuCooldown = 0.45f;
            audio.Play("click", 0.6f);
        }

        void UpdateManual(float udt)
        {
            stateTime += udt;
            EnsureManualBuilt();
            float viewH = MAN_VIEW_BOT - MAN_VIEW_TOP;
            manualScrollMax = Mathf.Max(0f, manualTotalH - viewH);

            if (pDown)
            {
                if (Has(ManualBackBtn(), pDownVx, pDownVy)) { CloseManual(); return; }
                if (pVx >= 40f && pVx <= 1040f && pVy >= MAN_VIEW_TOP && pVy <= MAN_VIEW_BOT)
                {
                    manualHeld = true;
                    manualLastVy = pVy;
                    manualVel = 0f;
                }
            }
            if (manualHeld && pHeld)
            {
                float dy = manualLastVy - pVy; // тянем вверх — листаем вниз
                manualScroll = Mathf.Clamp(manualScroll + dy, 0f, manualScrollMax);
                if (udt > 0.0001f) manualVel = Mathf.Lerp(manualVel, dy / udt, 0.35f);
                manualLastVy = pVy;
            }
            else
            {
                if (manualHeld && !pHeld) manualHeld = false;
                manualScroll = Mathf.Clamp(manualScroll + manualVel * udt, 0f, manualScrollMax);
                manualVel *= Mathf.Exp(-udt * 4.5f);
                if (Mathf.Abs(manualVel) < 4f) manualVel = 0f;
            }
        }

        // ---------------- сборка текста

        void ManAdd(int kind, string text, Color col, float gap, float h)
        {
            ManualEntry e = new ManualEntry();
            e.kind = kind;
            e.text = text;
            e.col = col;
            e.gap = gap;
            e.h = h;
            manualEntries.Add(e);
        }
        void ManHead(string s) { ManAdd(0, s, Color.white, 28f, 58f); }
        void ManSub(string s) { ManAdd(1, s, Color.white, 14f, 44f); }
        void ManLine(string s) { ManAdd(2, s, Color.white, 0f, 36f); }
        void ManCol(string s, Color c) { ManAdd(3, s, c, 0f, 36f); }

        void EnsureManualBuilt()
        {
            if (manualBuilt) return;
            manualBuilt = true;
            manualEntries.Clear();
            AddManualContent();
            float y = 0f;
            for (int i = 0; i < manualEntries.Count; i++)
            {
                ManualEntry e = manualEntries[i];
                y += e.gap;
                e.y = y;
                y += e.h;
            }
            manualTotalH = y + 16f;
        }

        void AddManualContent()
        {
            // ---- ОБ ИГРЕ ----
            ManHead("ОБ ИГРЕ");
            ManLine("Ты — маленький, но очень гордый Орешник. Космические");
            ManLine("дроны украли звёзды над родной страной — верни им свет!");
            ManLine("Веди палец по экрану — ракета летит за ним. Собирай ядра,");
            ManLine("копи заряд, отбивай волны врагов и доживай до новых.");
            ManLine("Волна длится 20 секунд, каждая следующая — быстрее и злее.");
            ManLine("Каждая 5-я волна — БОСС: Буревестник, Тайфун, Цеппелин или");
            ManLine("Зелёный. Боссы толстеют с каждой волной.");

            // ---- УПРАВЛЕНИЕ ----
            ManHead("УПРАВЛЕНИЕ");
            ManLine("Коснись и веди — ракета летит за пальцем, носом вперёд");
            ManLine("и свободно разворачивается на 360° по направлению полёта.");
            ManLine("Все враги плавно доворачивают нос к твоей ракете.");
            ManLine("Двойной тап — ВСПЫШКА: сбивает дронов вокруг (откат 5 с).");
            ManLine("Кнопка ТЯГА (слева внизу) — притягивает ядра (откат 18 с).");
            ManLine("Кнопка ЗАЛП (справа внизу) — залп ракет по врагам (15 с).");
            ManLine("Полная шкала заряда — включается ГИПЕРЗВУК: выдвигаются");
            ManLine("пушки, огонь по дронам и двойные очки на 5 секунд.");
            ManLine("Пауза — кнопка в правом верхнем углу экрана.");

            // ---- ТТХ ----
            ManHead("ТТХ РАКЕТЫ «ОРЕШНИК»");
            ManLine("Открытые данные (РБК, портал «Объясняем.рф»):");
            ManLine("• тип: баллистическая ракета средней дальности, твёрдое топливо");
            ManLine("• дальность: до 5 500 км");
            ManLine("• скорость: до 10 Мах (около 3 км/с, ~12,4 тыс. км/ч)");
            ManLine("• боевая часть: до 1,5 т, разделяющиеся блоки наведения");
            ManLine("• в ядерном оснащении: суммарно до 900 кт");
            ManLine("• первый боевой пуск: 21 ноября 2024 года");
            ManLine("Игра — фантазия: здесь ракета-герой бьётся с дронами в небе.");

            // ---- ПРОКАЧКА ----
            ManHead("ПРОКАЧКА");
            ManSub("Опыт и уровни");
            ManLine("Опыт дают: ядра (1, при комбо 15+ — 2), кольца (1),");
            ManLine("дроны (1–3 за тяжёлых), босс (6).");
            ManLine("Порог уровня растёт быстрее прежнего: 38 → 56 → 74 → 94 → 114...");
            ManLine("За уровень даётся выбор из трёх карточек улучшений.");
            ManSub("Улучшения");
            for (int i = 0; i < UP_COUNT; i++)
                ManCol(UP_NAME[i] + " (до " + UP_MAX[i] + " ур.) — " + UP_DESC[i], UP_COLOR[i]);
            ManSub("Базовые параметры (с 2.13 — тяжелее)");
            ManLine("Вспышка: радиус 2,15 м, откат 5 с.");
            ManLine("Залп: радиус 2,6 м, откат 15 с; Тяга: 3 с, откат 18 с.");
            ManLine("Гиперзвук: 5 с, далее +1,5 с за уровень.");
            ManLine("Щиты: старт 3, максимум 4 + уровень «Щита».");

            // ---- БОНУСЫ ----
            ManHead("БОНУСЫ");
            ManSub("Кольца-БПЛА «Герань» (каждые 10–16 с)");
            ManLine("Бонусы-кольца выглядят как крылатые БПЛА с дельта-крылом;");
            ManLine("цвет и эмблема на фюзеляже подсказывают тип бонуса.");
            ManCol(RING_NAME[RING_SHIELD] + " — +1 щит", RING_COLOR[RING_SHIELD]);
            ManCol(RING_NAME[RING_TIME] + " — враги замедляются на 4,5 с", RING_COLOR[RING_TIME]);
            ManCol(RING_NAME[RING_MAGNET] + " — все ядра летят к ракете 8 с", RING_COLOR[RING_MAGNET]);
            ManCol(RING_NAME[RING_RAGE] + " — очки ×2 на 7 с", RING_COLOR[RING_RAGE]);
            ManCol(RING_NAME[RING_ENERGY] + " — +35 к суперзаряду", RING_COLOR[RING_ENERGY]);
            ManCol(RING_NAME[RING_COOLDOWN] + " — сброс откатов умений", RING_COLOR[RING_COOLDOWN]);
            ManSub("Комбо и звания");
            ManLine("Комбо: каждые 5 ядер подряд повышают множитель очков (до ×7);");
            ManLine("комбо тает за 3,2 с без подбора ядер.");
            ManLine("Звания: Курсант → Пилот → Лётчик → Ведущий → Ас → Мастер →");
            ManLine("Легенда неба. Очки звания дают тяжёлые враги (+1) и боссы (+8).");

            // ---- ВРАГИ ----
            ManHead("ВРАГИ");
            ManSub("Дроны (открываются по волнам)");
            ManLine("Стриж (1), Шершень (2), Коршун (3), Грач (4), Дротик (5),");
            ManLine("Зубр (6), Призрак (7), Овод (8), Планер (9), Веер (10),");
            ManLine("Пила (11), Мимик (12), Гроза (13).");
            ManLine("Призрак невидим, пока не атакует. Зубр и Гроза — крепкие.");
            ManLine("У всех дронов и боссов вращаются винты и пропеллеры,");
            ManLine("а нос всегда довёрнут к твоей ракете.");
            ManSub("Боссы (каждые 5 волн)");
            ManLine("Буревестник — летающее крыло, Тайфун — орудийная платформа,");
            ManLine("Цеппелин — дирижабль-флагман, Зелёный — низкоплан с винтом.");

            // ---- НАСТРОЙКИ ----
            ManHead("НАСТРОЙКИ");
            ManLine("Громкость музыки и звуков, вибрация и сброс прогресса —");
            ManLine("в разделе «НАСТРОЙКИ» главного меню.");
            ManLine("Фоновая музыка: три трека, чередуются от забега к забегу.");
            ManLine("Прогресс и рекорд при этом хранятся только на устройстве.");

            // ---- ЖУРНАЛ ИЗМЕНЕНИЙ ----
            ManHead("ЖУРНАЛ ИЗМЕНЕНИЙ");
            ManSub("2.14");
            ManLine("• Добавлены ещё два фоновых трека — фортепианные мелодии;");
            ManLine("  всего три темы, они идут по кругу от забега к забегу");
            ManLine("  (трек меняется при каждом новом старте «В БОЙ»).");
            ManLine("• Игровое поле растянуто на весь экран, кнопки и");
            ManLine("  информация раздвинуты по краям.");
            ManLine("• Живой фон: космическая туманность с дрейфом и дыханием,");
            ManLine("  звёзды мерцают лучами, летают кометы и космический мусор.");
            ManLine("• Реалистичные взрывы: кадровая анимация — вспышка, огненный");
            ManLine("  шар, ударная волна, искры, дым и затухающие угли.");
            ManLine("• Рамки меню и кнопок перерисованы в зелёный неон.");
            ManSub("2.13");
            ManLine("• Ракета перерисована по референсу: ржаво-оранжевый корпус");
            ManLine("  в жёлудях, стальные бандажи, стреловидные плавники,");
            ManLine("  песочный нос с тёмным наконечником, тёплое пламя.");
            ManLine("• Прокачка замедлена и утяжелена: новая кривая опыта и");
            ManLine("  меньшие прибавки (подробности — в разделе «Прокачка»).");
            ManLine("• Живой космос: кометы с хвостами, звёзды мерцают лучами,");
            ManLine("  через экран дрейфует космический мусор.");
            ManLine("• Новая вкладка «МАНУАЛ» в главном меню.");
            ManLine("• Кольца-бонусы перерисованы в крылатые БПЛА «Герань».");
            ManLine("• Враги стали умнее: доворачивают нос к ракете-герою.");
            ManLine("• У врагов-БПЛА и у всех боссов закрутились винты.");
            ManLine("• Ракета всегда летит носом вперёд (поворот на 360°),");
            ManLine("  убраны круги подсветки и шлейф вокруг героя.");
            ManLine("• Пламя за соплом: тёплое в обычном полёте и голубое");
            ManLine("  плазменное с другой анимацией на гиперзвуке.");
            ManSub("2.12");
            ManLine("• Иконка-ракета, исправлен переворот спрайтов.");
            ManSub("2.11");
            ManLine("• Автообновление игры через облако при запуске.");
            ManSub("2.10");
            ManLine("• Возвращены ярлык и запуск приложения на Android.");
            ManSub("2.9");
            ManLine("• Спрайтовая графика героя и дронов.");
        }

        void DrawManual()
        {
            float t = nowSec;
            float cx = vw * 0.5f;
            Draw.Rect(0f, 0f, vw, REF_H, new Color(0.008f, 0.012f, 0.03f, 0.72f));
            Draw.TileCamo(0f, 0f, vw, REF_H, new Color(1f, 1f, 1f, 0.10f), 150f);
            Draw.Scanlines(0f, 0f, vw, REF_H, 0.04f);

            PixelPanel(56f, 110f, 1024f, 1876f, curAccent, 0.55f, 0.52f);

            Draw.Text("МАНУАЛ", cx, 180f, 66f, curOrb, true, true, 1);
            Draw.Text("руководство пилота  •  листай пальцем", cx, 238f, 22f, WithA(Color.white, 140f / 255f), false, true, 1);
            Draw.Rect(cx - 160f, 258f, cx + 160f, 262f, WithA(curAccent, 0.55f));

            EnsureManualBuilt();
            float viewTop = MAN_VIEW_TOP, viewBot = MAN_VIEW_BOT;
            for (int i = 0; i < manualEntries.Count; i++)
            {
                ManualEntry e = manualEntries[i];
                float y = viewTop + 8f + e.y - manualScroll;
                if (y < viewTop || y + e.h > viewBot) continue;
                float ty = y + e.h * 0.5f;
                if (e.kind == 0)
                {
                    Draw.Text(e.text, MAN_VIEW_X + 24f, ty, 38f, curAccent, true, true, 0);
                    Draw.Rect(MAN_VIEW_X + 24f, y + e.h - 8f, MAN_VIEW_X + 250f, y + e.h - 5f, WithA(curAccent, 0.45f));
                }
                else if (e.kind == 1)
                {
                    Draw.Text(e.text, MAN_VIEW_X + 24f, ty, 29f, curOrb, true, true, 0);
                }
                else if (e.kind == 2)
                {
                    Draw.Text(e.text, MAN_VIEW_X + 24f, ty, 25f, WithA(Color.white, 222f / 255f), false, true, 0);
                }
                else
                {
                    Draw.Text(e.text, MAN_VIEW_X + 24f, ty, 25f, e.col, false, true, 0);
                }
            }

            // полоса прокрутки
            float viewH = viewBot - viewTop;
            if (manualTotalH > viewH)
            {
                float trackX = 986f;
                Draw.Rect(trackX, viewTop, trackX + 8f, viewBot, WithA(Color.white, 26f / 255f));
                float thumbH = Mathf.Max(60f, viewH * viewH / manualTotalH);
                float k = manualScrollMax > 0.001f ? manualScroll / manualScrollMax : 0f;
                float thumbY = viewTop + (viewH - thumbH) * k;
                Draw.Rect(trackX, thumbY, trackX + 8f, thumbY + thumbH, WithA(curAccent, 0.75f));
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            Rect bb = ManualBackBtn();
            DrawButton(bb.xMin, bb.yMin, bb.xMax, bb.yMax, "НАЗАД", 46f, curOrb, true, pulse);
        }
    }
}
