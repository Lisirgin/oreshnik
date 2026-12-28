using UnityEngine;

namespace Oreshnik
{
    public class Entity
    {
        public int kind = 0;
        public int dtype = 0;
        public float x = 0f, y = 0f, vx = 0f, vy = 0f;
        public float radius = 0.22f;
        public float age = 0f, life = 10f;
        public float phase = 0f, alpha = 0f;
        public float rot = 0f, rotSpeed = 0f;
        public int hp = 1, maxHp = 1;
        public int state = 0;
        public float stateTimer = 0f;
        public float dirX = 0f, dirY = 0f;
        public float orbitR = 2.2f, orbitDir = 1f;
        public int ringType = 0;
        public float sizeScale = 1f;
        public bool nearMissed = false;
        public float hitFlash = 0f;
        public float wing = 0f;
        public int burst = 0;
        public int prevState = -1;
    }

    public class Particle
    {
        public bool active = false;
        public float x = 0f, y = 0f, vx = 0f, vy = 0f;
        public float life = 0f, maxLife = 1f;
        public float size = 0.2f, rot = 0f, rotSpeed = 0f;
        public Color col = Color.white;
        public bool spark = false;
        public float drag = 2.4f;
    }

    public class FloatText
    {
        public string text = "";
        public float x = 0f, y = 0f;
        public Color col = Color.white;
        public int size = 36;
        public float life = 0.9f, maxLife = 0.9f;
        public float drift = 0f;
    }

    public class RunSave
    {
        public int wave = 1;
        public int score = 0;
        public int shields = 3;
        public int level = 1;
        public int xp = 0;
        public float playTime = 0f;
        public int cores = 0;
        public int drones = 0;
        public int maxCombo = 0;
        public int rankPoints = 0;
        public int[] up = new int[12];
        public int continues = 1;
    }

    public partial class OreshnikGame
    {
        // ---------- Состояния ----------
        public const int ST_MENU = 0;
        public const int ST_PLAYING = 1;
        public const int ST_PAUSED = 2;
        public const int ST_GAMEOVER = 3;
        public const int ST_LEVELUP = 4;
        public const int ST_PROFILE = 5;
        public const int ST_WHATSNEW = 6;
        public const int ST_SETTINGS = 7;
        public const int ST_MANUAL = 8;

        // ---------- Виды сущностей ----------
        public const int K_CHARGE = 0;
        public const int K_DRONE = 1;
        public const int K_RING = 2;
        public const int K_BULLET = 3;
        public const int K_ROCKET = 4;

        // ---------- Типы дронов (2.5) ----------
        public const int DR_STRIZH = 0;
        public const int DR_SHERSHEN = 1;
        public const int DR_KORSHUN = 2;
        public const int DR_GRACH = 3;
        public const int DR_DROTIK = 4;
        public const int DR_ZUBR = 5;
        public const int DR_PRIZRAK = 6;
        public const int DR_ZBALO = 7;
        public const int DR_OVOD = 8;
        public const int DR_PLANER = 9;
        public const int DR_VEYER = 10;
        public const int DR_PILA = 11;
        public const int DR_MIMIK = 12;
        public const int DR_GROZA = 13;
        public const int DR_BOSS1 = 14;
        public const int DR_BOSS2 = 15;
        public const int DR_BOSS3 = 16;
        public const int DR_BOSS4 = 17;
        public const int DR_COUNT = 18;
        public const int BOSS_COUNT = 4;

        public static bool IsBossDtype(int d) { return d >= DR_BOSS1 && d < DR_COUNT; }
        public bool IsCloaked(Entity e) { return e.dtype == DR_PRIZRAK && e.state == 1; }

        // ---------- Кольца-бонусы ----------
        public const int RING_SHIELD = 0;
        public const int RING_TIME = 1;
        public const int RING_MAGNET = 2;
        public const int RING_RAGE = 3;
        public const int RING_ENERGY = 4;
        public const int RING_COOLDOWN = 5;
        public const int RING_COUNT = 6;

        // ---------- Улучшения ----------
        public const int UP_SPEED = 0;
        public const int UP_MAGNET = 1;
        public const int UP_SHIELD = 2;
        public const int UP_PULSE = 3;
        public const int UP_ENERGY = 4;
        public const int UP_SUPER = 5;
        public const int UP_SHARD = 6;
        public const int UP_PLASMA = 7;
        public const int UP_GRAV = 8;
        public const int UP_SALVO = 9;
        public const int UP_CRIT = 10;
        public const int UP_REGEN = 11;
        public const int UP_COUNT = 12;

        // ---------- Виртуальное пространство ----------
        public const float REF_W = 1080f;
        public const float REF_H = 1920f;
        public const float PXW = REF_H / 11f;
        public const float TOP_EDGE = 5.30f;
        public const float BOTTOM_EDGE = -5.30f;
        public const float SIDE_INSET = 0.10f;
        public const float HERO_RADIUS = 0.30f;
        public const float BASE_SPEED = 9.6f;
        public const float COMBO_MAX = 3.2f;
        public const float PULSE_CD_MAX = 5.0f;
        public const float PULSE_RADIUS = 2.15f;
        public const int COMBO_TIERS_MAX = 6;
        public const float WAVE_TIME = 20f;
        public const int BOSS_EVERY = 5;

        // ---------- Цвета ----------
        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
        public static Color WithA(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
        public static Color MulA(Color c, float k) { c.a = c.a * Mathf.Clamp01(k); return c; }
        public static Color LerpColor(Color a, Color b, float k)
        {
            k = Mathf.Clamp01(k);
            return new Color(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, a.a + (b.a - a.a) * k);
        }

        public static readonly string[] UP_NAME = { "СКОРОСТЬ", "МАГНИТ", "ЩИТ", "ВСПЫШКА", "ЗАРЯД", "ГИПЕРЗВУК", "ОСКОЛКИ", "ПЛАЗМА", "ТЯГА", "ЗАЛП+", "КРИТ", "РЕГЕН" };
        public static readonly string[] UP_DESC = {
            "Скорость полёта +8%",
            "Радиус сбора зарядов +18%",
            "+1 к максимуму щитов и щит сейчас",
            "Вспышка: радиус +8%, откат −8%",
            "Заряд супероружия +12%",
            "Гиперзвук длится +1,5 с",
            "Сбитые дроны взрываются рядом",
            "Вспышка наносит 2 урона",
            "Притяжение: откат −15%, +0,8 с",
            "Залп: радиус +10%, откат −10%",
            "Шанс двойных очков +8%",
            "+1 щит раз в 30 с (22 с на ур. 2)"
        };
        public static readonly int[] UP_MAX = { 5, 5, 3, 4, 4, 3, 3, 1, 3, 3, 3, 2 };
        public static readonly Color[] UP_COLOR = {
            Hex(0x7DF9FF), Hex(0xFFD27D), Hex(0x7AFFC8), Hex(0xFF9BD2),
            Hex(0xC7A6FF), Hex(0xFFE27A), Hex(0xFF8A4D), Hex(0x7DF9FF),
            Hex(0x8AB4FF), Hex(0xFF9B5D), Hex(0xFFE27A), Hex(0x7AFFA8)
        };

        public static readonly string[] DR_NAME = {
            "СТРИЖ", "ШЕРШЕНЬ", "КОРШУН", "ГРАЧ", "ДРОТИК", "ЗУБР", "ПРИЗРАК", "ЖАЛО",
            "ОВОД", "ПЛАНЕР", "ВЕЕР", "ПИЛА", "МИМИК", "ГРОЗА",
            "БУРЕВЕСТНИК", "ТАЙФУН", "ЦЕППЕЛИН", "ЗЕЛЁНЫЙ"
        };
        public static readonly Color[] DR_COLOR = {
            Hex(0xFF4D8D), Hex(0xFF9B3D), Hex(0x9D6BFF), Hex(0xFF6B3D), Hex(0xFFD23D), Hex(0x5D8BFF),
            Hex(0xB8A8FF), Hex(0xFF5D7A), Hex(0x38E0D0), Hex(0xA0E04D), Hex(0xE05DE0), Hex(0x4DE0FF),
            Hex(0xB4FF5D), Hex(0x7A8CFF), Hex(0xFF3B4E), Hex(0xFF8A1F), Hex(0xE04DFF), Hex(0x5CE04E)
        };
        public static readonly float[] DR_RADIUS = {
            0.32f, 0.24f, 0.34f, 0.44f, 0.30f, 0.50f, 0.32f, 0.20f, 0.30f, 0.36f,
            0.40f, 0.34f, 0.32f, 0.46f, 1.05f, 1.15f, 1.25f, 1.30f
        };
        public static readonly int[] DR_HP = { 1, 1, 1, 2, 1, 3, 1, 1, 1, 1, 2, 1, 1, 3, 12, 20, 28, 36 };
        public static readonly int[] DR_UNLOCK_WAVE = { 1, 2, 3, 4, 5, 6, 7, 99, 8, 9, 10, 11, 12, 13, 999, 999, 999, 999 };
        public static readonly int[] DR_WEIGHT = { 5, 3, 3, 2, 3, 2, 2, 0, 3, 2, 2, 2, 2, 1, 0, 0, 0, 0 };
        public static readonly int[] BOSS_HP = { 12, 20, 28, 36 };
        public static readonly float[] BOSS_HP_PER_WAVE = { 1.8f, 1.9f, 2.0f, 2.05f };

        public static int BossForWave(int w)
        {
            int n = (w / BOSS_EVERY) - 1;
            if (n <= 0) return DR_BOSS1;
            return DR_BOSS1 + (n % BOSS_COUNT);
        }

        public static bool IsHeavyDtype(int d) { return d == DR_ZUBR || d == DR_GRACH || d == DR_VEYER || d == DR_GROZA; }

        // ---------- Звания пилота ----------
        public const int RANK_HEAVY_POINTS = 1;
        public const int RANK_BOSS_POINTS = 8;
        public static readonly string[] RANK_NAME = { "КУРСАНТ", "ПИЛОТ", "ЛЁТЧИК", "ВЕДУЩИЙ", "АС", "МАСТЕР", "ЛЕГЕНДА НЕБА" };
        public static readonly int[] RANK_POINTS = { 0, 10, 25, 50, 90, 140, 200 };
        public static readonly Color[] RANK_COLOR = {
            Hex(0xA0B4C8), Hex(0x7DF9FF), Hex(0x7AFFC8), Hex(0xFFD27D),
            Hex(0xFF9B5D), Hex(0xC7A6FF), Hex(0xFFE27A)
        };

        public static int RankIndexFor(int points)
        {
            int idx = 0;
            for (int i = 0; i < RANK_POINTS.Length; i++) if (points >= RANK_POINTS[i]) idx = i;
            return idx;
        }

        public static readonly string[] RING_NAME = { "КОЛЬЦО ЩИТА", "КОЛЬЦО ВРЕМЕНИ", "КОЛЬЦО МАГНИТА", "КОЛЬЦО ЯРОСТИ", "КОЛЬЦО ЗАРЯДА", "КОЛЬЦО ПЕРЕЗАРЯДКИ" };
        public static readonly Color[] RING_COLOR = {
            Hex(0x7AFFC8), Hex(0x6FB6FF), Hex(0xFFD24A), Hex(0xFF5D7A), Hex(0xB78CFF), Hex(0x7AFFB0)
        };

        public static int XpNeedFor(int level) { return 22 + level * 16 + (level * level) / 2; }
        public static string OneDec(float v) { return (Mathf.FloorToInt(v * 10f) / 10f).ToString(System.Globalization.CultureInfo.InvariantCulture); }

        public static readonly string[][] STORY = {
            new[] { "Далеко-далеко, на краю большой страны,", "жил маленький, но очень смелый Орешник." },
            new[] { "Однажды с неба пришли космические враги —", "стальные дроны, что крадут звёзды", "и гасят свет городов." },
            new[] { "И тогда Орешник разжёг свои двигатели", "и поднялся в небо —", "спасать родную Россию." }
        };
    }
}
