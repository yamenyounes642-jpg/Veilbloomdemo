using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    // All sound effects and both music loops are synthesized at startup.
    public static class Sfx
    {
        const int SR = 22050;
        static AudioSource[] pool;
        static int next;
        static AudioSource music;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioClip ambientLoop, bossLoop;
        static uint rng = 2463534242u;
        static string currentMusic = "";

        static float Rand()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }

        public static void Init(GameObject host)
        {
            pool = new AudioSource[8];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = host.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            music = host.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = 0.32f;

            // name, duration, f0, f1, wave(0 sin,1 square,2 saw,3 tri), volume, noise mix, decay power
            Add(Tone("jump", 0.12f, 260, 520, 1, 0.16f, 0.1f, 2f));
            Add(Tone("land", 0.08f, 140, 60, 0, 0.35f, 0.6f, 3f));
            Add(Tone("slash", 0.13f, 900, 300, 2, 0.22f, 0.85f, 2.5f));
            Add(Tone("hit", 0.16f, 220, 70, 1, 0.3f, 0.55f, 2f));
            Add(Tone("dash", 0.2f, 500, 140, 2, 0.22f, 0.9f, 1.5f));
            Add(Tone("hurt", 0.32f, 420, 110, 2, 0.32f, 0.35f, 1.6f));
            Add(Tone("throw", 0.16f, 1400, 500, 3, 0.2f, 0.5f, 2f));
            Add(Tone("die", 0.3f, 300, 40, 1, 0.3f, 0.7f, 1.8f));
            Add(Tone("pogo", 0.1f, 300, 700, 3, 0.25f, 0.2f, 2f));
            Add(Tone("wall", 0.06f, 200, 120, 0, 0.25f, 0.8f, 3f));
            Add(Tone("gate", 0.7f, 90, 50, 2, 0.35f, 0.6f, 1.2f));
            Add(Tone("roar", 1.1f, 110, 60, 2, 0.4f, 0.45f, 1.1f));
            Add(Tone("slam", 0.45f, 120, 30, 0, 0.6f, 0.7f, 1.6f));
            Add(Tone("tele", 0.25f, 1200, 1600, 0, 0.08f, 0f, 1f));
            Add(Arp("heal", new float[] { 523, 659, 784, 1047 }, 0.09f, 0.18f));
            Add(Arp("pickup", new float[] { 392, 523, 659, 784, 1047, 1319 }, 0.08f, 0.2f));
            Add(Arp("rest", new float[] { 330, 415, 494, 659 }, 0.16f, 0.16f));
            Add(Arp("victory", new float[] { 262, 330, 392, 523, 659, 784, 1047 }, 0.14f, 0.2f));

            ambientLoop = BuildAmbient();
            bossLoop = BuildBossLoop();
        }

        static void Add(AudioClip c) { clips[c.name] = c; }

        public static void Play(string name, float vol = 1f, float pitchVar = 0.06f)
        {
            AudioClip c;
            if (pool == null || !clips.TryGetValue(name, out c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            s.PlayOneShot(c, vol);
        }

        public static void Music(string which)
        {
            if (music == null || which == currentMusic) return;
            currentMusic = which;
            music.clip = which == "boss" ? bossLoop : (which == "none" ? null : ambientLoop);
            music.volume = which == "boss" ? 0.38f : 0.3f;
            if (music.clip != null) music.Play(); else music.Stop();
        }

        static AudioClip Tone(string name, float dur, float f0, float f1, int wave, float vol, float noise, float decay)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            double phase = 0;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float f = Mathf.Lerp(f0, f1, u);
                phase += f / SR;
                float p = (float)(phase - System.Math.Floor(phase));
                float s;
                switch (wave)
                {
                    case 0: s = Mathf.Sin(p * Mathf.PI * 2f); break;
                    case 1: s = p < 0.5f ? 0.8f : -0.8f; break;
                    case 2: s = 2f * p - 1f; break;
                    default: s = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
                }
                lp += ((Rand() * 2f - 1f) - lp) * 0.3f;
                s = Mathf.Lerp(s, lp * 2f, noise);
                float env = Mathf.Pow(1f - u, decay) * Mathf.Clamp01(i / (SR * 0.004f));
                d[i] = s * env * vol;
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }

        static AudioClip Arp(string name, float[] notes, float step, float vol)
        {
            float dur = step * notes.Length + 0.4f;
            int n = (int)(dur * SR);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * step * SR);
                int len = (int)(0.45f * SR);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = i / (float)SR;
                    float env = Mathf.Exp(-t * 7f) * Mathf.Clamp01(t / 0.005f);
                    float s = Mathf.Sin(2f * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[k] * t);
                    d[start + i] += s * env * vol;
                }
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }

        static float Snap(float f, float loopSeconds) { return Mathf.Round(f * loopSeconds) / loopSeconds; }

        // 16 s seamless ambient pad in A minor with soft twinkles.
        static AudioClip BuildAmbient()
        {
            const float L = 16f;
            int n = (int)(L * SR);
            var d = new float[n];
            float[][] chords =
            {
                new float[] { 110f, 164.81f, 220f, 261.63f },
                new float[] { 87.31f, 130.81f, 174.61f, 261.63f },
                new float[] { 98f, 146.83f, 196f, 246.94f },
                new float[] { 82.41f, 123.47f, 164.81f, 246.94f },
            };
            for (int c = 0; c < 4; c++) for (int v = 0; v < 4; v++) chords[c][v] = Snap(chords[c][v], L);
            float seg = L / 4f, xf = 1.2f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                int ci = (int)(t / seg) % 4;
                float u = t - ci * seg;
                float wNext = Mathf.Clamp01((u - (seg - xf)) / xf);
                float s = 0f;
                for (int v = 0; v < 4; v++)
                {
                    float a = chords[ci][v], b = chords[(ci + 1) % 4][v];
                    s += (1f - wNext) * Mathf.Sin(2f * Mathf.PI * a * t) + wNext * Mathf.Sin(2f * Mathf.PI * b * t);
                    s += 0.25f * ((1f - wNext) * Mathf.Sin(4f * Mathf.PI * a * t) + wNext * Mathf.Sin(4f * Mathf.PI * b * t));
                }
                float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                d[i] = s * 0.05f * lfo;
            }
            float[] tw = { 880f, 1046.5f, 1318.5f, 987.8f, 1174.7f, 784f };
            var r = new System.Random(5);
            for (int k = 0; k < 22; k++)
            {
                int start = r.Next(0, n);
                float f = tw[r.Next(tw.Length)];
                int len = (int)(1.6f * SR);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)SR;
                    d[(start + i) % n] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 3f) * 0.035f;
                }
            }
            var clip = AudioClip.Create("ambient", n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }

        // 8 s driving boss loop: kick + pulsing bass + tension stabs.
        static AudioClip BuildBossLoop()
        {
            const float L = 8f;
            int n = (int)(L * SR);
            var d = new float[n];
            float beat = 60f / 150f;
            float[] bass = { 55f, 55f, 65.41f, 49f };
            int beats = Mathf.RoundToInt(L / beat);
            for (int b = 0; b < beats; b++)
            {
                int start = (int)(b * beat * SR);
                // kick
                for (int i = 0; i < (int)(0.25f * SR) && start + i < n; i++)
                {
                    float t = i / (float)SR;
                    float f = 50f + 90f * Mathf.Exp(-t * 30f);
                    d[start + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 12f) * 0.45f;
                }
                // two bass eighths per beat
                for (int e = 0; e < 2; e++)
                {
                    int s0 = start + (int)(e * beat * 0.5f * SR);
                    float f = bass[(b / 4) % bass.Length] * (e == 1 ? 2f : 1f);
                    for (int i = 0; i < (int)(beat * 0.45f * SR) && s0 + i < n; i++)
                    {
                        float t = i / (float)SR;
                        float p = (f * t) % 1f;
                        d[s0 + i] += (2f * p - 1f) * Mathf.Exp(-t * 6f) * 0.12f;
                    }
                }
                // tension stab every 4 beats
                if (b % 4 == 2)
                {
                    float[] st = { 220f, 233.08f, 329.63f };
                    for (int i = 0; i < (int)(0.5f * SR) && start + i < n; i++)
                    {
                        float t = i / (float)SR;
                        float s = 0f;
                        foreach (float f in st) s += Mathf.Sin(2f * Mathf.PI * f * t);
                        d[start + i] += s * Mathf.Exp(-t * 5f) * 0.05f;
                    }
                }
            }
            var clip = AudioClip.Create("boss", n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
