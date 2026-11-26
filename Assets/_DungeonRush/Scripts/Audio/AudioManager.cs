using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Systems;

namespace DungeonRush.Audio
{
    public enum Sfx
    {
        Swing, Hit, HeavyHit, Block, Roll, Hurt, PlayerDeath, EnemyDeath,
        BowDraw, BowShot, Fireball, Explosion, Nova, Pickup, Embers, Heal,
        UiClick, UiOpen, Door, Brazier, Rest, Parry, Dash, Roar, Telegraph,
        Slam, Shard, Unlock, Break, Hammer, Steam,
        FireballImpact, BowCreak, CoinDrop, Ignite, Cinematic,
    }

    public enum Music { None, Menu, Crownhall, Forge, Throne, Boss, Ending }

    /// <summary>
    /// Plays every sound in the game. All clips are synthesised in code on first use, so the game
    /// has full audio without any downloaded files. To use real clips later (e.g. Kenney RPG Audio),
    /// put them in Resources/Audio named like the enum (e.g. "Hit.wav"): they replace the synthesised ones.
    /// Separate Music and SFX volumes stand in for an AudioMixer and are driven by GameSettings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int Rate = 22050;

        private static AudioManager instance;

        private readonly Dictionary<Sfx, AudioClip> sfx = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<Music, AudioClip> music = new Dictionary<Music, AudioClip>();
        private AudioSource[] voices;
        private int nextVoice;
        private AudioSource musicA, musicB;
        private Music currentMusic = Music.None;
        private float fade = 1f;
        private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[AudioManager]");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake()
        {
            GameSettings.EnsureLoaded();
            voices = new AudioSource[24];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            musicA = gameObject.AddComponent<AudioSource>();
            musicB = gameObject.AddComponent<AudioSource>();
            foreach (var m in new[] { musicA, musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0f; }
        }

        // ---------------------------------------------------------------- public API

        public static void Play(Sfx id, float volume = 1f, float pitchJitter = 0.08f)
        {
            Instance.PlayInternal(id, volume, pitchJitter);
        }

        public static void PlayMusic(Music id) => Instance.SwitchMusic(id);

        private void PlayInternal(Sfx id, float volume, float pitchJitter)
        {
            // Avoid ten identical hits stacking in the same frame.
            if (lastPlayed.TryGetValue(id, out float last) && Time.unscaledTime - last < 0.03f) return;
            lastPlayed[id] = Time.unscaledTime;

            AudioClip clip = GetSfx(id);
            AudioSource v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.clip = clip;
            v.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            v.volume = Mathf.Clamp01(volume * GameSettings.SfxVolume * GameSettings.MasterVolume);
            v.Play();
        }

        private void SwitchMusic(Music id)
        {
            if (id == currentMusic) return;
            currentMusic = id;
            // Swap sources: B fades out, A fades in.
            (musicA, musicB) = (musicB, musicA);
            if (id == Music.None) { musicA.Stop(); }
            else
            {
                musicA.clip = GetMusic(id);
                musicA.volume = 0f;
                musicA.Play();
            }
            fade = 0f;
        }

        private void Update()
        {
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 1.5f);
            float target = GameSettings.MusicVolume * GameSettings.MasterVolume * 0.55f;
            musicA.volume = currentMusic == Music.None ? 0f : target * fade;
            musicB.volume = target * (1f - fade);
            if (fade >= 1f && musicB.isPlaying) musicB.Stop();
        }

        // ---------------------------------------------------------------- synthesis

        private AudioClip GetSfx(Sfx id)
        {
            if (sfx.TryGetValue(id, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + id);
            if (c != null) { sfx[id] = c; return c; }
            float[] data = SynthSfx(id);
            c = AudioClip.Create(id.ToString(), data.Length, 1, Rate, false);
            c.SetData(data, 0);
            sfx[id] = c;
            return c;
        }

        private AudioClip GetMusic(Music id)
        {
            if (music.TryGetValue(id, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>("Audio/Music_" + id);
            if (c != null) { music[id] = c; return c; }
            float[] data = SynthMusic(id);
            c = AudioClip.Create("Music_" + id, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            music[id] = c;
            return c;
        }

        private static float[] Buffer(float seconds) => new float[Mathf.Max(1, (int)(seconds * Rate))];

        private static float Env(float t, float attack, float decay)
        {
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / decay);
        }

        private static float[] Noise(float seconds, float attack, float decay, float lowpass, float gain, float sweepTo = -1f)
        {
            var b = Buffer(seconds);
            float y = 0f;
            var rng = new System.Random(seconds.GetHashCode());
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float cut = sweepTo > 0f ? Mathf.Lerp(lowpass, sweepTo, t / seconds) : lowpass;
                float a = Mathf.Clamp01(cut);
                y += a * ((float)rng.NextDouble() * 2f - 1f - y);
                b[i] = y * Env(t, attack, decay) * gain;
            }
            return b;
        }

        private static float[] Tone(float seconds, float f0, float f1, float attack, float decay, float gain, int shape = 0)
        {
            var b = Buffer(seconds);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float f = Mathf.Lerp(f0, f1, t / seconds);
                phase += f / Rate;
                float p = phase - Mathf.Floor(phase);
                float w = shape == 0 ? Mathf.Sin(p * Mathf.PI * 2f)
                    : shape == 1 ? (p < 0.5f ? 1f : -1f) * 0.6f
                    : (p * 2f - 1f) * 0.7f;
                b[i] = w * Env(t, attack, decay) * gain;
            }
            return b;
        }

        private static float[] Mix(params float[][] parts)
        {
            int len = 0;
            foreach (var p in parts) len = Mathf.Max(len, p.Length);
            var b = new float[len];
            foreach (var p in parts)
                for (int i = 0; i < p.Length; i++) b[i] += p[i];
            for (int i = 0; i < len; i++) b[i] = Mathf.Clamp(b[i], -1f, 1f);
            return b;
        }

        private static float[] Pluck(float freq, float seconds, float gain)
        {
            // Karplus-Strong string: a burst of noise in a feedback delay line.
            var b = Buffer(seconds);
            int n = Mathf.Max(2, (int)(Rate / freq));
            var line = new float[n];
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++) line[i] = (float)rng.NextDouble() * 2f - 1f;
            for (int i = 0; i < b.Length; i++)
            {
                int k = i % n;
                float v = line[k];
                line[k] = 0.5f * (v + line[(k + 1) % n]) * 0.996f;
                b[i] = v * gain;
            }
            return b;
        }

        private static float[] Chord(float seconds, float[] freqs, float attack, float decay, float gain)
        {
            var parts = new float[freqs.Length][];
            for (int i = 0; i < freqs.Length; i++) parts[i] = Tone(seconds, freqs[i], freqs[i], attack, decay, gain / freqs.Length);
            return Mix(parts);
        }

        private static float[] SynthSfx(Sfx id)
        {
            switch (id)
            {
                case Sfx.Swing: return Noise(0.18f, 0.04f, 0.05f, 0.08f, 0.5f, 0.35f);
                case Sfx.Hit: return Mix(Noise(0.15f, 0.001f, 0.03f, 0.5f, 0.7f), Tone(0.12f, 180f, 90f, 0.001f, 0.04f, 0.5f));
                case Sfx.HeavyHit: return Mix(Noise(0.35f, 0.001f, 0.08f, 0.35f, 0.9f), Tone(0.3f, 110f, 40f, 0.001f, 0.1f, 0.8f));
                case Sfx.Block: return Mix(Tone(0.3f, 1200f, 1150f, 0.001f, 0.06f, 0.35f), Tone(0.3f, 1730f, 1700f, 0.001f, 0.05f, 0.25f), Noise(0.05f, 0.001f, 0.01f, 0.9f, 0.4f));
                case Sfx.Roll: return Noise(0.3f, 0.06f, 0.08f, 0.06f, 0.6f, 0.15f);
                case Sfx.Hurt: return Mix(Tone(0.25f, 300f, 120f, 0.002f, 0.08f, 0.5f, 1), Noise(0.1f, 0.001f, 0.03f, 0.4f, 0.4f));
                case Sfx.PlayerDeath: return Mix(Tone(1.4f, 220f, 55f, 0.01f, 0.5f, 0.5f, 2), Noise(1.2f, 0.01f, 0.4f, 0.05f, 0.4f));
                case Sfx.EnemyDeath: return Mix(Noise(0.5f, 0.005f, 0.15f, 0.12f, 0.6f, 0.02f), Tone(0.4f, 160f, 50f, 0.005f, 0.12f, 0.35f, 2));
                case Sfx.BowDraw: return Noise(0.4f, 0.3f, 0.05f, 0.03f, 0.35f, 0.08f);
                case Sfx.BowShot: return Mix(Pluck(196f, 0.35f, 0.5f), Noise(0.12f, 0.005f, 0.04f, 0.3f, 0.3f));
                case Sfx.Fireball: return Mix(Noise(0.4f, 0.02f, 0.12f, 0.1f, 0.6f, 0.25f), Tone(0.3f, 140f, 220f, 0.01f, 0.1f, 0.3f));
                case Sfx.Explosion: return Mix(Noise(0.9f, 0.002f, 0.25f, 0.15f, 1f, 0.02f), Tone(0.7f, 90f, 30f, 0.002f, 0.2f, 0.8f));
                case Sfx.Nova: return Mix(Noise(0.8f, 0.01f, 0.25f, 0.3f, 0.6f, 0.04f), Tone(0.8f, 600f, 150f, 0.005f, 0.25f, 0.3f));
                case Sfx.Pickup: return Mix(Tone(0.12f, 880f, 880f, 0.002f, 0.05f, 0.3f), Tone(0.3f, 1320f, 1320f, 0.0f, 0.1f, 0.3f));
                case Sfx.Embers: return Mix(Tone(0.25f, 1568f, 1568f, 0.001f, 0.06f, 0.2f), Tone(0.3f, 2093f, 2093f, 0.03f, 0.08f, 0.2f));
                case Sfx.Heal: return Chord(0.9f, new[] { 523f, 659f, 784f }, 0.1f, 0.3f, 0.6f);
                case Sfx.UiClick: return Tone(0.06f, 900f, 700f, 0.001f, 0.02f, 0.35f);
                case Sfx.UiOpen: return Mix(Tone(0.15f, 440f, 660f, 0.005f, 0.06f, 0.3f), Noise(0.1f, 0.01f, 0.03f, 0.2f, 0.15f));
                case Sfx.Door: return Mix(Noise(1.2f, 0.05f, 0.5f, 0.02f, 0.9f), Tone(1.2f, 60f, 45f, 0.05f, 0.5f, 0.4f, 2));
                case Sfx.Brazier: return Mix(Noise(0.8f, 0.01f, 0.3f, 0.2f, 0.7f, 0.06f), Tone(0.5f, 200f, 320f, 0.02f, 0.2f, 0.2f));
                case Sfx.Rest: return Chord(2.2f, new[] { 196f, 247f, 294f, 392f }, 0.4f, 0.8f, 0.7f);
                case Sfx.Parry: return Mix(Tone(0.6f, 1600f, 1600f, 0.001f, 0.2f, 0.35f), Tone(0.6f, 2400f, 2380f, 0.001f, 0.15f, 0.25f), Tone(0.6f, 3150f, 3100f, 0.001f, 0.1f, 0.2f));
                case Sfx.Dash: return Mix(Noise(0.35f, 0.01f, 0.1f, 0.15f, 0.7f, 0.5f), Tone(0.3f, 300f, 700f, 0.005f, 0.1f, 0.2f));
                case Sfx.Roar: return Mix(Tone(1.6f, 70f, 50f, 0.15f, 0.6f, 0.7f, 2), Tone(1.6f, 73f, 52f, 0.15f, 0.6f, 0.5f, 2), Noise(1.6f, 0.2f, 0.6f, 0.04f, 0.5f));
                case Sfx.Telegraph: return Tone(0.35f, 500f, 900f, 0.01f, 0.15f, 0.25f, 1);
                case Sfx.Slam: return Mix(Noise(0.8f, 0.002f, 0.2f, 0.08f, 1f, 0.01f), Tone(0.6f, 70f, 28f, 0.002f, 0.2f, 0.9f));
                case Sfx.Shard: return Chord(2.5f, new[] { 659f, 830f, 988f, 1319f }, 0.6f, 0.9f, 0.6f);
                case Sfx.Unlock: return Mix(Chord(1.5f, new[] { 392f, 494f, 587f, 784f }, 0.02f, 0.5f, 0.7f), Noise(0.5f, 0.01f, 0.2f, 0.4f, 0.15f));
                case Sfx.Break: return Mix(Noise(0.6f, 0.001f, 0.15f, 0.4f, 0.9f, 0.05f), Tone(0.3f, 140f, 60f, 0.001f, 0.08f, 0.5f));
                case Sfx.Hammer: return Mix(Tone(0.5f, 1100f, 1080f, 0.001f, 0.12f, 0.3f), Noise(0.2f, 0.001f, 0.04f, 0.5f, 0.6f), Tone(0.3f, 90f, 50f, 0.001f, 0.08f, 0.6f));
                case Sfx.Steam: return Noise(1.0f, 0.05f, 0.4f, 0.6f, 0.4f, 0.2f);
                case Sfx.FireballImpact: return Mix(Noise(0.9f, 0.002f, 0.3f, 0.2f, 1f, 0.03f), Tone(0.6f, 120f, 35f, 0.002f, 0.2f, 0.7f));
                case Sfx.BowCreak: return Mix(Tone(0.35f, 140f, 180f, 0.05f, 0.15f, 0.15f, 2), Noise(0.35f, 0.05f, 0.12f, 0.04f, 0.2f));
                case Sfx.CoinDrop: return Mix(Tone(0.25f, 2637f, 2637f, 0.001f, 0.08f, 0.2f), Tone(0.3f, 3520f, 3520f, 0.02f, 0.1f, 0.15f));
                case Sfx.Ignite: return Mix(Noise(1.0f, 0.02f, 0.35f, 0.25f, 0.8f, 0.05f), Tone(0.6f, 90f, 160f, 0.03f, 0.25f, 0.3f));
                case Sfx.Cinematic: return Mix(Tone(2.5f, 55f, 52f, 0.01f, 0.9f, 0.9f, 2), Tone(2.5f, 82.4f, 80f, 0.01f, 0.9f, 0.5f), Noise(2f, 0.01f, 0.6f, 0.05f, 0.5f));
                default: return Tone(0.1f, 440f, 440f, 0.001f, 0.05f, 0.3f);
            }
        }

        private static float[] SynthMusic(Music id)
        {
            // Slow ambient loops. Every LFO completes whole cycles in the loop, so it loops seamlessly.
            const float length = 16f;
            var b = Buffer(length);
            float[] notes; float pulseHz; float pulseGain; float shimmer; float detune;
            switch (id)
            {
                case Music.Menu: notes = new[] { 110f, 164.8f, 220f, 261.6f }; pulseHz = 0f; pulseGain = 0f; shimmer = 0.12f; detune = 0.3f; break;
                case Music.Crownhall: notes = new[] { 110f, 130.8f, 164.8f, 246.9f }; pulseHz = 0f; pulseGain = 0f; shimmer = 0.18f; detune = 0.4f; break;
                case Music.Forge: notes = new[] { 73.4f, 110f, 146.8f, 174.6f }; pulseHz = 1f; pulseGain = 0.35f; shimmer = 0.05f; detune = 0.8f; break;
                case Music.Throne: notes = new[] { 61.7f, 92.5f, 130.8f, 185f }; pulseHz = 0.5f; pulseGain = 0.2f; shimmer = 0.08f; detune = 1.2f; break;
                case Music.Boss: notes = new[] { 55f, 82.4f, 110f, 116.5f }; pulseHz = 2f; pulseGain = 0.45f; shimmer = 0.06f; detune = 1.5f; break;
                case Music.Ending: notes = new[] { 130.8f, 196f, 261.6f, 329.6f }; pulseHz = 0f; pulseGain = 0f; shimmer = 0.2f; detune = 0.2f; break;
                default: return b;
            }

            float[] phases = new float[notes.Length * 2];
            float sparklePhase = 0f;
            var rng = new System.Random((int)id * 31);
            float noiseY = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    // Each voice swells in and out on its own whole-cycle LFO.
                    float lfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t * (n + 1) / length + n);
                    for (int d = 0; d < 2; d++)
                    {
                        int k = n * 2 + d;
                        float f = notes[n] + (d == 0 ? -detune : detune) * 0.5f;
                        phases[k] += f / Rate;
                        s += Mathf.Sin(2f * Mathf.PI * phases[k]) * lfo * 0.11f;
                    }
                }

                // Shimmer: a high note that fades in and out (frost in Act I, sparks elsewhere).
                float sp = notes[notes.Length - 1] * 4f;
                sparklePhase += sp / Rate;
                s += Mathf.Sin(2f * Mathf.PI * sparklePhase) * shimmer * 0.25f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * t * 4f / length)), 4f);

                // Pulse: a muffled drum/hammer beat for the forge and boss.
                if (pulseHz > 0f)
                {
                    float beatT = (t * pulseHz) % 1f / pulseHz;
                    float env = Mathf.Exp(-beatT * 14f);
                    noiseY += 0.08f * ((float)rng.NextDouble() * 2f - 1f - noiseY);
                    s += (Mathf.Sin(2f * Mathf.PI * 50f * beatT) * env * 0.8f + noiseY * env * 1.5f) * pulseGain;
                }

                // Gentle fade at the very ends hides any click at the loop point.
                float edge = Mathf.Clamp01(Mathf.Min(t, length - t) / 0.05f);
                b[i] = Mathf.Clamp(s * edge, -1f, 1f);
            }
            return b;
        }
    }
}
