using System.Collections.Generic;
using UnityEngine;

namespace Oreshnik
{
    /// <summary>
    /// Простой процедурный звук для Unity: короткие тональные клипы и тихий эмбиент-фон.
    /// </summary>
    public class OreshnikAudio
    {
        const int SR = 44100;
        AudioSource sfxSource;
        AudioSource musicSource;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        float musicVol = 0.24f;
        float userMusic = 1f;
        float userSfx = 1f;
        bool wantMusic;
        readonly List<AudioClip> musicTracks = new List<AudioClip>();
        int musicTrackIdx = 0;

        public OreshnikAudio(GameObject host)
        {
            sfxSource = host.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            musicSource = host.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = musicVol;
        }

        public void Init()
        {
            clips["click"] = Tone("click", 900f, 0.05f, 0.5f);
            clips["start"] = Tone("start", 520f, 0.25f, 0.5f);
            clips["dash"] = Sweep("dash", 700f, 1300f, 0.18f, 0.5f);
            clips["hit"] = Sweep("hit", 220f, 90f, 0.22f, 0.7f);
            clips["shield"] = Tone("shield", 660f, 0.18f, 0.45f);
            clips["levelup"] = Sweep("levelup", 500f, 1000f, 0.35f, 0.5f);
            clips["over"] = Sweep("over", 300f, 900f, 0.45f, 0.55f);
            clips["gravity"] = Sweep("gravity", 150f, 420f, 0.4f, 0.5f);
            clips["salvo"] = Sweep("salvo", 480f, 180f, 0.3f, 0.6f);
            clips["ring"] = Sweep("ring", 600f, 1200f, 0.3f, 0.5f);
            clips["gameover"] = Sweep("gameover", 420f, 80f, 0.7f, 0.6f);
            clips["bossalert"] = Sweep("bossalert", 300f, 600f, 0.5f, 0.5f);
            clips["bossroar"] = Sweep("bossroar", 120f, 60f, 0.9f, 0.6f);
            clips["bossshot"] = Sweep("bossshot", 240f, 120f, 0.25f, 0.6f);
            clips["bossdeath"] = Sweep("bossdeath", 200f, 40f, 0.9f, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                clips["pickup" + i] = Tone("pickup" + i, 520f + i * 55f, 0.09f, 0.4f);
            }
            // фоновая музыка: три рендера MIDI из Assets/Resources —
            // oreshnik_music.wav (sound1.mid), oreshnik_music2.wav (sound2.mid, фортепиано)
            // и oreshnik_music3.wav (sound3.mid, фортепиано); если клипов нет — процедурный эмбиент.
            musicTracks.Clear();
            AudioClip bg1 = Resources.Load<AudioClip>("oreshnik_music");
            if (bg1 != null) musicTracks.Add(bg1);
            AudioClip bg2 = Resources.Load<AudioClip>("oreshnik_music2");
            if (bg2 != null) musicTracks.Add(bg2);
            AudioClip bg3 = Resources.Load<AudioClip>("oreshnik_music3");
            if (bg3 != null) musicTracks.Add(bg3);
            musicTrackIdx = 0;
            musicSource.clip = musicTracks.Count > 0 ? musicTracks[0] : BuildAmbient();
        }

        /// <summary>Переключает фоновую музыку на следующий трек (если их несколько) и перезапускает его.</summary>
        public void NextMusicTrack()
        {
            if (musicTracks.Count < 2) return;
            musicTrackIdx = (musicTrackIdx + 1) % musicTracks.Count;
            bool wasPlaying = musicSource.isPlaying;
            musicSource.clip = musicTracks[musicTrackIdx];
            musicSource.Stop();
            if (wasPlaying)
            {
                musicSource.volume = musicVol * userMusic;
                musicSource.Play();
            }
        }

        AudioClip Tone(string name, float freq, float dur, float amp)
        {
            int n = Mathf.Max(1, (int)(SR * dur));
            float[] data = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Min(1f, t * 60f) * Mathf.Exp(-6f * t);
                ph += 2f * Mathf.PI * freq / SR;
                data[i] = Mathf.Sin(ph) * amp * env;
            }
            AudioClip c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        AudioClip Sweep(string name, float f0, float f1, float dur, float amp)
        {
            int n = Mathf.Max(1, (int)(SR * dur));
            float[] data = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                float f = f0 + (f1 - f0) * k;
                float env = Mathf.Min(1f, ((float)i / SR) * 60f) * (1f - k);
                ph += 2f * Mathf.PI * f / SR;
                data[i] = Mathf.Sin(ph) * amp * env;
            }
            AudioClip c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        AudioClip BuildAmbient()
        {
            float dur = 6f;
            int n = (int)(SR * dur);
            float[] data = new float[n];
            float[] freqs = { 110f, 164.81f, 220f, 329.63f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float v = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (0.08f + 0.03f * k) * t);
                    v += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * 0.18f * trem;
                }
                data[i] = v * 0.35f;
            }
            AudioClip c = AudioClip.Create("ambient", n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        public void Play(string name, float volume)
        {
            AudioClip c;
            if (!clips.TryGetValue(name, out c) || c == null) return;
            sfxSource.PlayOneShot(c, Mathf.Clamp01(volume) * userSfx);
        }

        /// <summary>Пользовательская громкость музыки (0..1) из настроек.</summary>
        public void SetUserMusic(float v)
        {
            userMusic = Mathf.Clamp01(v);
            musicSource.volume = musicVol * userMusic;
        }

        /// <summary>Пользовательская громкость звуков (0..1) из настроек.</summary>
        public void SetUserSfx(float v)
        {
            userSfx = Mathf.Clamp01(v);
        }

        public void StartMusic()
        {
            wantMusic = true;
            if (musicSource.clip != null && !musicSource.isPlaying)
            {
                musicSource.volume = musicVol * userMusic;
                musicSource.Play();
            }
        }

        public void PauseMusic()
        {
            if (musicSource.isPlaying) musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (!wantMusic) return;
            if (musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
        }

        public void SetMusicVolume(float v)
        {
            musicVol = v;
            musicSource.volume = v * userMusic;
        }
    }
}
