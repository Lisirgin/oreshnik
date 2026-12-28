using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    public partial class OreshnikGame : MonoBehaviour
    {
        public OreshnikAudio audio;

        // ---- раскладка ----
        float scale = 1f;
        float vw = 1080f;
        float offsetX = 0f;
        float offsetY = 0f;
        float halfW = 3.09f;
        float fieldL = -2.5f;
        float fieldR = 2.5f;
        const float fieldB = BOTTOM_EDGE;
        const float fieldT = TOP_EDGE;

        // ---- палитры волн ----
        // военная кибер-палитра: тёмная олива/сталь в фоне, неоновые акценты — циан, янтарь, лайм, песок
        Color[] themeBg = { Hex(0x0A1008), Hex(0x0C0E0A), Hex(0x08110E), Hex(0x101208), Hex(0x090C10) };
        Color[] themeOrb = { Hex(0x7DF9FF), Hex(0xFFD27D), Hex(0xA8E06A), Hex(0xE8C97E), Hex(0x8AB4FF) };
        Color[] themeMote = { Hex(0xFFE27A), Hex(0xC8F07A), Hex(0x7DF9FF), Hex(0xF2D08A), Hex(0xE8E8E8) };
        Color[] themeShadow = { Hex(0xFF6B4A), Hex(0xB0C060), Hex(0xFF8A3D), Hex(0xD0A050), Hex(0x6A9A8A) };
        Color[] themeAccent = { Hex(0x7DF9FF), Hex(0xFFD27D), Hex(0xA8E06A), Hex(0xE8C97E), Hex(0x8AB4FF) };

        // ---- состояние ----
        int state = ST_MENU;
        float stateTime = 0f;
        float menuCooldown = 0f;
        float menuTime = 0f;
        float fade = 1f;
        float playTime = 0f;
        int wave = 1;
        float waveTime = 0f;
        int score = 0;
        int best = 0;
        int runs = 0;
        bool newRecord = false;
        int combo = 0;
        float comboTimer = 0f;
        int maxCombo = 0;
        float energy = 0f;
        float superTimer = 0f;
        int shields = 3;
        int coresCollected = 0;
        int dronesCleared = 0;
        float comboPop = 0f;
        float hintTimer = 0f;
        float announceTimer = 0f;
        string announceText = "";
        string announceSub = "";
        float gameOverTimer = 0f;
        int xp = 0;
        int level = 1;
        int pendingLevelUps = 0;
        int[] levelupChoice = { -1, -1, -1 };
        int levelupCount = 0;
        int[] up = new int[UP_COUNT];

        // ---- ракета ----
        float orbX = 0f;
        float orbY = 1.15f;
        float orbVx = 0f;
        float orbVy = 0f;
        bool orbVisible = true;
        float invuln = 0f;
        float pulseCooldown = 0f;
        float pulseAnim = -1f;
        float pulseCx = 0f;
        float pulseCy = 0f;
        float pulseR = PULSE_RADIUS;
        float heroAngle = 0f;
        float heroFlame = 0.5f;
        int introSlide = -1;
        float launchT = -1f;

        // ---- пушки ----
        float gunVis = 0f;
        float gunFireTimer = 0f;
        float gunFlashL = 0f;
        float gunFlashR = 0f;

        // ---- умения ----
        float gravCooldown = 0f;
        float gravTimer = 0f;
        float salvoCooldown = 0f;
        float salvoAnim = -1f;
        float salvoCx = 0f;
        float salvoCy = 0f;
        float salvoR = 2.6f;

        // ---- бонусы-таймеры ----
        float slowTimer = 0f;
        float magnetTimer = 0f;
        float rageTimer = 0f;
        float ringTimer = 10f;
        float regenTimer = 0f;

        // ---- спавн ----
        float chargeTimer = 0.3f;
        float droneTimer = 3.2f;

        // ---- ИИ: директор забега и композитор волн ----
        float dirPressure = 1f;
        float dirWindowT = 0f;
        int dirHits = 0;
        float dirClean = 0f;
        List<int> wavePlan = new List<int>();
        int[] patternCd = new int[PATTERN_MAX];
        int patternLast = -1;

        // ---- профиль пилота и сохранение забега ----
        int continuesLeft = 1;
        int profileFrom = ST_MENU;
        bool profileFromMenu = true;
        int bestWave = 0;
        int bestLevel = 0;
        int totalDrones = 0;
        int totalCores = 0;
        float totalTime = 0f;
        int[] lastUp = new int[UP_COUNT];
        int lastLevel = 0;
        int lastScore = 0;
        int rankPoints = 0;
        float rankUpTimer = 0f;
        string rankUpText = "";

        // ---- эффекты ----
        float shake = 0f;
        float hitStop = 0f;

        // ---- цвета ----
        Color curBg, curOrb, curMote, curShadow, curAccent;
        Color tgtBg, tgtOrb, tgtMote, tgtShadow, tgtAccent;
        int curThemeIdx = 0;

        // ---- коллекции ----
        List<Entity> entities = new List<Entity>();
        List<Particle> particles = new List<Particle>();
        List<FloatText> texts = new List<FloatText>();
        System.Random rng = new System.Random(20261225);

        // ---- указатель ----
        bool pDown, pHeld, pUp, pMoved;
        float pVx, pVy, pDownVx, pDownVy;
        float pWorldX, pWorldY;
        float pDownTime;
        float pScreenX, pScreenY, pScreenDownX, pScreenDownY;
        bool blockPointer;
        float lastTapTime = -10f;
        float lastTapVx, lastTapVy;
        float nowSec;
        bool pointerActive = false;

        // ---- след ----
        const int trailMax = 22;
        float[] trailX = new float[trailMax];
        float[] trailY = new float[trailMax];
        int trailCount = 0;

        // ---- звёзды ----
        const int starCount = 90;
        float[] starX = new float[starCount];
        float[] starY = new float[starCount];
        float[] starR = new float[starCount];
        float[] starP = new float[starCount];

        // ================================================================

        void Awake()
        {
            audio = new OreshnikAudio(gameObject);
            audio.Init();
            LoadSettings();
            ApplySettings();
            for (int i = 0; i < starCount; i++)
            {
                starX[i] = (float)rng.NextDouble();
                starY[i] = (float)rng.NextDouble();
                starR[i] = 0.9f + (float)rng.NextDouble() * 2.6f;
                starP[i] = (float)rng.NextDouble() * 6.28f;
            }
            RefreshLayout();
            InitGame();
            MaybeShowWhatsNew();
            AndroidUpdater.CheckOnStart();
        }

        void RefreshLayout()
        {
            float w = Screen.width, h = Screen.height;
            float sW = w > 0 ? w / REF_W : 1f;
            float sH = h > 0 ? h / REF_H : 1f;
            scale = Mathf.Min(sW, sH);
            vw = REF_W;
            offsetX = (w - REF_W * scale) * 0.5f;
            offsetY = (h - REF_H * scale) * 0.5f;
            halfW = vw * 0.5f / PXW;
            fieldL = -halfW + SIDE_INSET;
            fieldR = halfW - SIDE_INSET;
        }

        void InitGame()
        {
            best = PlayerPrefs.GetInt("oreshnik_best", 0);
            runs = PlayerPrefs.GetInt("oreshnik_runs", 0);
            LoadProfile();
            ApplyThemeInstant(0);
            EnterMenu(true);
            fade = 1f;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) OnPaused();
            else OnResumed();
        }

        void OnResumed()
        {
            AndroidUpdater.OnHostResume();
            if (state == ST_MENU)
            {
                audio.StartMusic();
                audio.SetMusicVolume(0.24f);
            }
            else if (state != ST_PAUSED)
            {
                audio.ResumeMusic();
            }
        }

        void OnPaused()
        {
            audio.PauseMusic();
            if (state == ST_PLAYING) PauseGame();
        }

        bool HandleBack()
        {
            switch (state)
            {
                case ST_PLAYING: PauseGame(); return true;
                case ST_PAUSED: ResumeGame(); return true;
                case ST_GAMEOVER: EnterMenu(false); return true;
                case ST_PROFILE: CloseProfile(); return true;
                case ST_SETTINGS: CloseSettings(); return true;
                case ST_MANUAL: CloseManual(); return true;
                case ST_LEVELUP: return true;
            }
            return false;
        }

        // ================================================================ ввод

        void HandleInput()
        {
            float sx = Input.mousePosition.x;
            float sy = Screen.height - Input.mousePosition.y;

            if (Input.GetMouseButtonDown(0))
            {
                float vx = (sx - offsetX) / Mathf.Max(scale, 0.001f);
                float vy = (sy - offsetY) / Mathf.Max(scale, 0.001f);
                if (TryAbilityTap(vx, vy))
                {
                    pointerActive = false;
                }
                else
                {
                    pointerActive = true;
                    pScreenX = sx;
                    pScreenY = sy;
                    pScreenDownX = sx;
                    pScreenDownY = sy;
                    pDown = true;
                    pHeld = true;
                    pMoved = false;
                }
            }
            else if (Input.GetMouseButton(0))
            {
                if (pointerActive)
                {
                    pScreenX = sx;
                    pScreenY = sy;
                    pHeld = true;
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (pointerActive)
                {
                    pScreenX = sx;
                    pScreenY = sy;
                    pUp = true;
                    pHeld = false;
                    pointerActive = false;
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBack();
            }
        }

        bool TryAbilityTap(float vx, float vy)
        {
            if (state != ST_PLAYING) return false;
            if (Has(GravBtn(), vx, vy)) { ActivateGravity(); return true; }
            if (Has(SalvoBtn(), vx, vy)) { ActivateSalvo(); return true; }
            return false;
        }

        void Update()
        {
            HandleInput();
            float dt = Time.deltaTime;
            if (dt < 0f) dt = 0f;
            if (dt > 0.05f) dt = 0.05f;
            Step(dt);
        }

        // ================================================================ шаг

        void Step(float dt)
        {
            nowSec = Time.time;
            RefreshLayout();

            if (scale > 0.001f)
            {
                pVx = (pScreenX - offsetX) / scale;
                pVy = (pScreenY - offsetY) / scale;
                pWorldX = (pVx - vw * 0.5f) / PXW;
                pWorldY = (960f - pVy) / PXW;
                if (pDown)
                {
                    pDownVx = pVx;
                    pDownVy = pVy;
                    pDownTime = nowSec;
                    pMoved = false;
                    blockPointer = false;
                }
                else if (pHeld && !pMoved)
                {
                    if (Hypot(pScreenX - pScreenDownX, pScreenY - pScreenDownY) > 26f * scale) pMoved = true;
                }
            }

            if (state == ST_MENU && introSlide >= 0)
            {
                stateTime += dt;
                if (pDown && stateTime > 0.25f)
                {
                    introSlide++;
                    if (introSlide >= 3) introSlide = -1;
                    audio.Play("click", 0.6f);
                    pDown = false;
                }
            }
            else
            {
                switch (state)
                {
                    case ST_MENU: UpdateMenu(dt); break;
                    case ST_PLAYING: UpdatePlaying(dt); break;
                    case ST_PAUSED: UpdatePaused(dt); break;
                    case ST_GAMEOVER: UpdateGameOver(dt); break;
                    case ST_LEVELUP: UpdateLevelUp(dt); break;
                    case ST_PROFILE: UpdateProfile(dt); break;
                    case ST_SETTINGS: UpdateSettings(dt); break;
                    case ST_MANUAL: UpdateManual(dt); break;
                    case ST_WHATSNEW: UpdateWhatsNew(dt); break;
                }
            }

            UpdateVisuals(dt);
            if (fade > 0f) fade = Mathf.Max(0f, fade - dt * 1.15f);
            if (pUp) blockPointer = false;
            pDown = false;
            pUp = false;
        }

        // ================================================================ меню

        void UpdateMenu(float udt)
        {
            menuTime += udt;
            if (menuCooldown > 0f) menuCooldown -= udt;
            float t = menuTime;
            float nx = Mathf.Sin(t * 0.62f) * (halfW * 0.42f);
            float ny = 1.15f + Mathf.Sin(t * 1.07f) * 0.62f;
            orbVx = (nx - orbX) / Mathf.Max(udt, 0.0001f);
            orbVy = (ny - orbY) / Mathf.Max(udt, 0.0001f);
            orbX = nx;
            orbY = ny;
            invuln = 0f;
            superTimer = 0f;
            combo = 0;
            comboTimer = 0f;
            pulseCooldown = 0f;
            if (Hypot(orbVx, orbVy) > 0.35f)
            {
                float target = Mathf.Atan2(orbVx, orbVy) * 180f / Mathf.PI;
                heroAngle = AngleLerp(heroAngle, target, 1f - Mathf.Exp(-udt * 8f));
            }
            heroFlame = 0.55f + 0.15f * Mathf.Sin(t * 9f);

            chargeTimer -= udt;
            if (chargeTimer <= 0f && CountKind(K_CHARGE) < 7)
            {
                chargeTimer = RR(0.55f, 1.1f);
                Entity e = SpawnCharge(RR(fieldL + 0.4f, fieldR - 0.4f), RR(fieldB + 0.6f, fieldT - 0.8f));
                e.life = RR(5f, 9f);
                e.vx = RR(-0.25f, 0.25f);
                e.vy = RR(0.08f, 0.35f);
            }

            UpdateEntities(udt);
            UpdateParticles(udt);

            if (pDown && menuCooldown <= 0f)
            {
                if (Has(MenuManualBtn(), pDownVx, pDownVy)) { OpenManual(); return; }
                if (Has(MenuSettingsBtn(), pDownVx, pDownVy)) { OpenSettings(ST_MENU); return; }
                if (Has(MenuProfileBtn(), pDownVx, pDownVy)) { OpenProfile(ST_MENU, true); return; }
                if (HasSave())
                {
                    if (Has(MenuContinueBtn(), pDownVx, pDownVy)) { ContinueRun(); return; }
                    if (Has(MenuStartBtn(), pDownVx, pDownVy)) { StartGame(); return; }
                }
                else
                {
                    if (Has(MenuStartBtn(), pDownVx, pDownVy)) { StartGame(); return; }
                    StartGame();
                }
            }
        }

        // ================================================================ игра

        void UpdatePlaying(float udt)
        {
            stateTime += udt;

            if (pDown && Has(PauseBtn(), pDownVx, pDownVy))
            {
                PauseGame();
                return;
            }

            if (hitStop > 0f)
            {
                hitStop -= udt;
                UpdateParticles(udt);
                UpdateTexts(udt);
                return;
            }

            if (launchT >= 0f)
            {
                launchT += udt;
                orbY = Mathf.Min(orbY + 4.8f * udt, -1.2f);
                heroAngle = 0f;
                heroFlame = 1f;
                blockPointer = true;
                if (launchT >= 1.25f)
                {
                    launchT = -1f;
                    blockPointer = false;
                    lastTapTime = -10f;
                    SpawnBurst(orbX, orbY - 0.3f, Hex(0xFFC84A), 18, 3.5f, 0.7f, true);
                    audio.Play("dash", 0.6f);
                }
                else if (((int)(launchT * 12f)) % 2 == 0)
                {
                    SpawnBurst(orbX, orbY - 0.45f, Hex(0xFFC84A), 5, 2.0f, 0.5f, false);
                }
                UpdateEntities(udt);
                UpdateParticles(udt);
                UpdateTexts(udt);
                return;
            }

            float dt = udt;
            if (dt > 0.05f) dt = 0.05f;

            playTime += dt;
            DirectorUpdate(dt);
            hintTimer -= dt;
            announceTimer -= dt;
            if (comboPop > 0f) comboPop -= dt * 3.5f;
            if (rankUpTimer > 0f) rankUpTimer -= dt;
            if (invuln > 0f) invuln -= dt;
            if (pulseCooldown > 0f) pulseCooldown -= dt;
            if (gravCooldown > 0f) gravCooldown -= dt;
            if (salvoCooldown > 0f) salvoCooldown -= dt;
            if (gravTimer > 0f) gravTimer -= dt;
            if (slowTimer > 0f) slowTimer -= dt;
            if (magnetTimer > 0f) magnetTimer -= dt;
            if (rageTimer > 0f) rageTimer -= dt;
            if (superTimer > 0f)
            {
                superTimer -= dt;
                if (superTimer < 0f) superTimer = 0f;
            }

            bool gunsOn = superTimer > 0f || salvoAnim >= 0f;
            gunVis += ((gunsOn ? 1f : 0f) - gunVis) * Mathf.Min(1f, dt * 9f);
            if (gunFlashL > 0f) gunFlashL = Mathf.Max(0f, gunFlashL - dt * 7f);
            if (gunFlashR > 0f) gunFlashR = Mathf.Max(0f, gunFlashR - dt * 7f);
            if (superTimer > 0f)
            {
                gunFireTimer -= dt;
                if (gunFireTimer <= 0f)
                {
                    gunFireTimer = 0.42f;
                    FireHeroRockets();
                }
            }

            float regenInt = RegenIntervalNow();
            if (regenInt > 0f)
            {
                regenTimer -= dt;
                if (regenTimer <= 0f)
                {
                    regenTimer = regenInt;
                    if (shields < MaxShieldsNow())
                    {
                        shields++;
                        audio.Play("shield", 0.55f);
                        SpawnBurst(orbX, orbY, RING_COLOR[RING_SHIELD], 12, 2.2f, 0.5f, false);
                        AddText("+1 ЩИТ", orbX, orbY + 0.7f, RING_COLOR[RING_SHIELD], 34, 0.9f);
                    }
                }
            }

            if (combo > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f)
                {
                    if (combo >= 5) AddText("Комбо прервано", orbX, orbY + 0.6f, WithA(Color.white, 150f / 255f), 30, 0.9f);
                    combo = 0;
                    comboTimer = 0f;
                }
            }

            waveTime += dt;
            if (waveTime >= WAVE_TIME)
            {
                waveTime -= WAVE_TIME;
                wave++;
                OnWaveChanged();
                SetTheme(wave - 1);
                announceSub = "";
                if (wave % BOSS_EVERY == 0 && !BossAlive())
                {
                    int bd = BossForWave(wave);
                    SpawnBoss(bd);
                    announceText = "БОСС: " + DR_NAME[bd];
                    announceSub = "ВОЛНА " + wave;
                    audio.Play("bossalert", 0.85f);
                    audio.Play("bossroar", 0.9f);
                    shake = Mathf.Max(shake, 0.5f);
                }
                else
                {
                    announceText = "ВОЛНА " + wave;
                    for (int tt = 0; tt < DR_COUNT; tt++)
                    {
                        if (DR_UNLOCK_WAVE[tt] == wave) announceSub = "НОВЫЙ ВРАГ: " + DR_NAME[tt];
                    }
                    audio.Play("start", 0.5f);
                }
                announceTimer = 2.2f;
                WriteSave();
            }

            // ---- движение ракеты за пальцем ----
            float speedCap = SpeedCapNow();
            float tx = orbX;
            float ty = orbY;
            if (pHeld && !blockPointer)
            {
                tx = Mathf.Clamp(pWorldX, fieldL, fieldR);
                ty = Mathf.Clamp(pWorldY, fieldB, fieldT);
            }
            float dx = tx - orbX;
            float dy = ty - orbY;
            float dist = Hypot(dx, dy);
            float wx = 0f, wy = 0f;
            if (dist > 0.02f)
            {
                float sp = Mathf.Min(speedCap, dist * 16f);
                wx = dx / dist * sp;
                wy = dy / dist * sp;
            }
            float mx = wx - orbVx;
            float my = wy - orbVy;
            float ml = Hypot(mx, my);
            float maxStep = 70f * dt;
            if (ml <= maxStep || ml < 0.0001f)
            {
                orbVx = wx;
                orbVy = wy;
            }
            else
            {
                orbVx += mx / ml * maxStep;
                orbVy += my / ml * maxStep;
            }
            orbX = Mathf.Clamp(orbX + orbVx * dt, fieldL, fieldR);
            orbY = Mathf.Clamp(orbY + orbVy * dt, fieldB, fieldT);

            float spd = Hypot(orbVx, orbVy);
            // нос ракеты всегда летит вперёд — угол следует за вектором скорости (свободный разворот на 360°)
            if (spd > 0.35f)
            {
                float target = Mathf.Atan2(orbVx, orbVy) * 180f / Mathf.PI;
                heroAngle = AngleLerp(heroAngle, target, 1f - Mathf.Exp(-dt * 11f));
            }
            float flameTarget = 0.35f + 0.55f * Mathf.Clamp01(spd / speedCap) + (superTimer > 0f ? 0.35f : 0f);
            heroFlame += (Mathf.Min(1f, flameTarget) - heroFlame) * Mathf.Min(1f, dt * 10f);

            // ---- двойной тап ----
            if (pUp)
            {
                float held = nowSec - pDownTime;
                if (held < 0.24f && !pMoved)
                {
                    if (nowSec - lastTapTime < 0.40f && Hypot(pDownVx - lastTapVx, pDownVy - lastTapVy) < 420f)
                    {
                        lastTapTime = -10f;
                        TryPulse();
                    }
                    else
                    {
                        lastTapTime = nowSec;
                        lastTapVx = pDownVx;
                        lastTapVy = pDownVy;
                    }
                }
            }

            if (pulseAnim >= 0f)
            {
                pulseAnim += dt;
                if (pulseAnim > 0.5f)
                {
                    pulseAnim = -1f;
                    pulseR = PULSE_RADIUS;
                }
            }
            if (salvoAnim >= 0f)
            {
                salvoAnim += dt;
                if (salvoAnim > 0.55f) salvoAnim = -1f;
            }

            // ---- спавн ----
            chargeTimer -= dt;
            if (chargeTimer <= 0f)
            {
                chargeTimer = Mathf.Max(0.40f, 1.02f - wave * 0.045f) * RR(0.78f, 1.22f) * (superTimer > 0f ? 0.72f : 1f) * dirPressure;
                if (CountKind(K_CHARGE) < 12)
                {
                    Vector2? p = FindFreeSpot(1.15f, 0.7f);
                    if (p.HasValue)
                    {
                        Entity e = SpawnCharge(p.Value.x, p.Value.y);
                        e.life = 10f;
                    }
                }
            }
            droneTimer -= dt;
            if (droneTimer <= 0f)
            {
                float baseInt = Mathf.Max(0.8f, 3.0f - wave * 0.16f);
                droneTimer = baseInt * RR(0.82f, 1.2f) * (superTimer > 0f ? 1.2f : 1f) / dirPressure;
                int cap = Mathf.Min(26, Mathf.Max(4, (int)((4 + wave * 2) * dirPressure)));
                if (CountKind(K_DRONE) < cap) SpawnDroneWave();
            }
            ringTimer -= dt;
            if (ringTimer <= 0f)
            {
                if (CountKind(K_RING) < 2)
                {
                    ringTimer = RR(10f, 16f) * dirPressure;
                    SpawnRing();
                }
                else
                {
                    ringTimer = 4f;
                }
            }

            UpdateEntities(dt);
            UpdateParticles(dt);
            UpdateTexts(dt);
            if (pendingLevelUps > 0 && state == ST_PLAYING) BeginLevelUp();
        }

        // ================================================================ пауза / прокачка / финал

        void UpdatePaused(float udt)
        {
            stateTime += udt;
            if (pDown)
            {
                if (Has(PauseResumeBtn(), pDownVx, pDownVy)) { ResumeGame(); return; }
                if (Has(PauseProfileBtn(), pDownVx, pDownVy)) { OpenProfile(ST_PAUSED, false); return; }
                if (Has(PauseSettingsBtn(), pDownVx, pDownVy)) { OpenSettings(ST_PAUSED); return; }
                if (Has(PauseRestartBtn(), pDownVx, pDownVy)) { StartGame(); return; }
                if (Has(PauseMenuBtn(), pDownVx, pDownVy)) EnterMenu(false);
            }
        }

        void UpdateLevelUp(float udt)
        {
            stateTime += udt;
            if (stateTime > 0.22f && pDown)
            {
                for (int i = 0; i < levelupCount; i++)
                {
                    if (Has(CardRect(i), pDownVx, pDownVy))
                    {
                        ChooseUpgrade(i);
                        return;
                    }
                }
            }
        }

        void UpdateGameOver(float udt)
        {
            stateTime += udt;
            gameOverTimer += udt;
            UpdateParticles(udt);
            UpdateTexts(udt);
            if (gameOverTimer > 0.9f && pDown)
            {
                if (Has(RestartBtn(), pDownVx, pDownVy)) { StartGame(); return; }
                if (Has(ToMenuBtn(), pDownVx, pDownVy)) { EnterMenu(false); return; }
            }
        }

        // ================================================================ визуал

        void UpdateVisuals(float dd)
        {
            float k = 1f - Mathf.Exp(-dd * 1.6f);
            curBg = LerpColor(curBg, tgtBg, k);
            curOrb = LerpColor(curOrb, tgtOrb, k);
            curMote = LerpColor(curMote, tgtMote, k);
            curShadow = LerpColor(curShadow, tgtShadow, k);
            curAccent = LerpColor(curAccent, tgtAccent, k);

            if ((state == ST_MENU || state == ST_PLAYING || state == ST_GAMEOVER) && orbVisible)
            {
                for (int i = trailMax - 1; i >= 1; i--)
                {
                    trailX[i] = trailX[i - 1];
                    trailY[i] = trailY[i - 1];
                }
                trailX[0] = orbX;
                trailY[0] = orbY;
                if (trailCount < trailMax) trailCount++;
            }
            if (shake > 0f)
            {
                shake -= dd * 2.4f;
                if (shake < 0f) shake = 0f;
            }
        }

        void SetTheme(int idx)
        {
            int i = ((idx % 5) + 5) % 5;
            curThemeIdx = i;
            tgtBg = themeBg[i];
            tgtOrb = themeOrb[i];
            tgtMote = themeMote[i];
            tgtShadow = themeShadow[i];
            tgtAccent = themeAccent[i];
        }

        void ApplyThemeInstant(int idx)
        {
            SetTheme(idx);
            curBg = tgtBg;
            curOrb = tgtOrb;
            curMote = tgtMote;
            curShadow = tgtShadow;
            curAccent = tgtAccent;
        }

        void ShowOrbVisuals(bool show)
        {
            orbVisible = show;
            if (show) trailCount = 0;
        }

        // ================================================================ переходы

        void EnterMenu(bool first)
        {
            state = ST_MENU;
            stateTime = 0f;
            menuTime = 0f;
            menuCooldown = first ? 0.35f : 0.6f;
            introSlide = first ? 0 : -1;
            blockPointer = pHeld;

            ClearEntities();
            texts.Clear();
            ApplyThemeInstant(0);

            orbX = 0f; orbY = 1.15f; orbVx = 0f; orbVy = 0f;
            invuln = 0f; superTimer = 0f; energy = 0f;
            combo = 0; comboTimer = 0f; comboPop = 0f;
            pulseCooldown = 0f; pulseAnim = -1f;
            gravCooldown = 0f; gravTimer = 0f; salvoCooldown = 0f; salvoAnim = -1f;
            slowTimer = 0f; magnetTimer = 0f; rageTimer = 0f;
            level = 1; xp = 0; pendingLevelUps = 0;
            for (int i = 0; i < UP_COUNT; i++) up[i] = 0;
            chargeTimer = 0.1f;
            announceTimer = 0f; announceSub = "";
            rankUpTimer = 0f; rankUpText = "";
            gameOverTimer = 0f;
            shake = 0f; hitStop = 0f; hintTimer = 0f;
            lastTapTime = -10f;
            heroAngle = 0f; heroFlame = 0.5f;
            gunVis = 0f; gunFireTimer = 0f; gunFlashL = 0f; gunFlashR = 0f;

            ShowOrbVisuals(true);
            audio.SetMusicVolume(0.24f);
            audio.StartMusic();
        }

        void StartGame()
        {
            state = ST_PLAYING;
            stateTime = 0f;
            blockPointer = pHeld;

            ClearEntities();
            texts.Clear();

            score = 0; combo = 0; comboTimer = 0f; maxCombo = 0;
            energy = 0f; superTimer = 0f;
            shields = 3; coresCollected = 0; dronesCleared = 0;
            xp = 0; level = 1; pendingLevelUps = 0;
            for (int i = 0; i < UP_COUNT; i++) up[i] = 0;
            wave = 1; waveTime = 0f; playTime = 0f;
            newRecord = false;
            hitStop = 0f; shake = 0f; gameOverTimer = 0f;

            orbX = 0f; orbY = -5.0f; orbVx = 0f; orbVy = 0f;
            launchT = 0f;
            heroAngle = 0f;
            heroFlame = 1f;
            blockPointer = true;
            invuln = 1.3f;
            pulseCooldown = 0f; pulseAnim = -1f;
            gravCooldown = 0f; gravTimer = 0f;
            salvoCooldown = 0f; salvoAnim = -1f;
            slowTimer = 0f; magnetTimer = 0f; rageTimer = 0f;
            regenTimer = 0f;

            chargeTimer = 0.3f; droneTimer = 3.2f; ringTimer = 10f;
            DirectorReset();
            hintTimer = 9f;
            announceText = "ВОЛНА 1";
            announceSub = "";
            announceTimer = 1.6f;
            comboPop = 0f;
            lastTapTime = -10f;
            heroAngle = 0f; heroFlame = 0.5f;
            gunVis = 0f; gunFireTimer = 0f; gunFlashL = 0f; gunFlashR = 0f;

            SetTheme(0);
            ShowOrbVisuals(true);
            audio.NextMusicTrack();
            audio.SetMusicVolume(0.34f);
            audio.StartMusic();
            audio.ResumeMusic();
            audio.Play("start", 0.9f);
            SpawnBurst(orbX, orbY, curOrb, 20, 3.2f, 0.6f, true);
            SpawnBurst(orbX, orbY, curAccent, 10, 2.0f, 0.45f, false);
            continuesLeft = 1;
            ClearSave();
        }

        void PauseGame()
        {
            if (state != ST_PLAYING) return;
            state = ST_PAUSED;
            stateTime = 0f;
            blockPointer = pHeld;
            audio.PauseMusic();
            audio.Play("click", 0.6f);
        }

        void ResumeGame()
        {
            if (state != ST_PAUSED) return;
            state = ST_PLAYING;
            stateTime = 0f;
            blockPointer = pHeld;
            lastTapTime = -10f;
            audio.ResumeMusic();
            audio.Play("click", 0.6f);
        }

        void GameOver()
        {
            shields = 0;
            state = ST_GAMEOVER;
            stateTime = 0f;
            gameOverTimer = 0f;
            blockPointer = pHeld;
            newRecord = score > best;
            if (newRecord)
            {
                best = score;
                PlayerPrefs.SetInt("oreshnik_best", best);
            }
            runs++;
            PlayerPrefs.SetInt("oreshnik_runs", runs);
            PlayerPrefs.Save();
            ClearSave();
            SaveProfileStats();

            audio.Play("gameover", 0.95f);
            shake = Mathf.Max(shake, 0.85f);
            SpawnBoom(orbX, orbY, 2.4f);
            for (int k = 0; k < 3; k++)
                SpawnBoom(orbX + RR(-0.9f, 0.9f), orbY + RR(-0.9f, 0.9f), RR(0.8f, 1.3f), 0.12f + k * 0.14f);
            SpawnBurst(orbX, orbY, curOrb, 30, 6f, 0.6f, true);
            SpawnBurst(orbX, orbY, curAccent, 16, 3.4f, 0.5f, false);
            SpawnBurst(orbX, orbY, RING_COLOR[RING_RAGE], 10, 4.5f, 0.4f, false);
            pulseAnim = -1f;
            salvoAnim = -1f;
            superTimer = 0f;
            gunVis = 0f; gunFireTimer = 0f; gunFlashL = 0f; gunFlashR = 0f;
            ShowOrbVisuals(false);
            audio.SetMusicVolume(0.14f);
            lastTapTime = -10f;
        }

        // ================================================================ кнопки

        static Rect RRct(float l, float t, float r, float b) { return Rect.MinMaxRect(l, t, r, b); }
        static bool Has(Rect rc, float x, float y) { return x >= rc.xMin && x <= rc.xMax && y >= rc.yMin && y <= rc.yMax; }

        Rect PauseBtn() { return RRct(vw - 104f, 26f, vw - 26f, 104f); }
        Rect RestartBtn() { return RRct(vw * 0.5f - 280f, 1290f, vw * 0.5f + 280f, 1440f); }
        Rect ToMenuBtn() { return RRct(vw * 0.5f - 190f, 1480f, vw * 0.5f + 190f, 1576f); }
        Rect PauseResumeBtn() { return RRct(vw * 0.5f - 280f, 790f, vw * 0.5f + 280f, 905f); }
        Rect PauseProfileBtn() { return RRct(vw * 0.5f - 280f, 925f, vw * 0.5f + 280f, 1010f); }
        Rect PauseSettingsBtn() { return RRct(vw * 0.5f - 280f, 1030f, vw * 0.5f + 280f, 1115f); }
        Rect PauseRestartBtn() { return RRct(vw * 0.5f - 280f, 1135f, vw * 0.5f + 280f, 1220f); }
        Rect PauseMenuBtn() { return RRct(vw * 0.5f - 190f, 1240f, vw * 0.5f + 190f, 1320f); }
        Rect GravBtn() { return RRct(22f, 1626f, 182f, 1786f); }
        Rect SalvoBtn() { return RRct(vw - 182f, 1626f, vw - 22f, 1786f); }

        Rect MenuStartBtn()
        {
            float cx = vw * 0.5f;
            if (HasSave()) return RRct(cx - 270f, 1152f, cx + 270f, 1236f);
            return RRct(cx - 270f, 1152f, cx + 270f, 1284f);
        }
        Rect MenuContinueBtn() { float cx = vw * 0.5f; return RRct(cx - 270f, 1244f, cx + 270f, 1318f); }
        Rect MenuProfileBtn() { float cx = vw * 0.5f; return HasSave() ? RRct(cx - 270f, 1326f, cx + 270f, 1398f) : RRct(cx - 270f, 1296f, cx + 270f, 1368f); }
        Rect MenuSettingsBtn() { float cx = vw * 0.5f; return HasSave() ? RRct(cx - 270f, 1406f, cx + 270f, 1478f) : RRct(cx - 270f, 1376f, cx + 270f, 1448f); }
        Rect MenuManualBtn() { float cx = vw * 0.5f; return HasSave() ? RRct(cx - 270f, 1486f, cx + 270f, 1558f) : RRct(cx - 270f, 1456f, cx + 270f, 1528f); }
        Rect ProfileBackBtn() { float cx = vw * 0.5f; return RRct(cx - 240f, 1740f, cx + 240f, 1860f); }

        Rect CardRect(int i)
        {
            float w = Mathf.Min(900f, vw - 100f);
            float cx = vw * 0.5f;
            float top = 470f + i * 286f;
            return RRct(cx - w * 0.5f, top, cx + w * 0.5f, top + 250f);
        }

        // ================================================================ утилиты

        static float Hypot(float x, float y) { return Mathf.Sqrt(x * x + y * y); }

        float AngleLerp(float a, float b, float k)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return a + d * k;
        }
    }
}
