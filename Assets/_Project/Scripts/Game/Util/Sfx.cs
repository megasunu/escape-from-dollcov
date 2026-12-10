using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 소리 파일 없이 코드로 효과음을 만든다. 정식 효과음이 생기면 교체한다.
    /// </summary>
    public static class Sfx
    {
        public static AudioClip Pistol, Smg, Shotgun, Rifle, Dmr, Hit, Ricochet, Empty, ReloadStart, ReloadEnd,
            Step, Beep, Pickup, Death, Heal, UiClick, Explosion, Swish, Throw, Breath;

        static readonly List<AudioSource> s_Pool = new List<AudioSource>();
        static Transform s_Root;
        static bool s_Built;
        const int Rate = 44100;

        public static void EnsureBuilt()
        {
            if (s_Built) return;
            s_Built = true;
            var rng = new System.Random(1234);
            float N() => (float)(rng.NextDouble() * 2 - 1);

            Pistol = Make("pistol", 0.35f, t => Shot(t, N(), 34f, 140f, 0.9f));
            Smg = Make("smg", 0.25f, t => Shot(t, N(), 45f, 170f, 0.8f));
            Rifle = Make("rifle", 0.5f, t => Shot(t, N(), 22f, 95f, 1f));
            Dmr = Make("dmr", 0.8f, t => Shot(t, N(), 12f, 70f, 1f));
            Shotgun = Make("shotgun", 0.7f, t => Shot(t, N(), 14f, 60f, 1f));
            Hit = Make("hit", 0.12f, t => (N() * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 180f)) * Mathf.Exp(-t * 40f) * 0.7f);
            Ricochet = Make("ricochet", 0.18f, t => Mathf.Sin(t * 2 * Mathf.PI * (2400f - t * 6000f)) * Mathf.Exp(-t * 25f) * 0.25f + N() * Mathf.Exp(-t * 80f) * 0.3f);
            Empty = Make("empty", 0.06f, t => (t < 0.005f ? N() : 0f) * 0.6f + Mathf.Sin(t * 2 * Mathf.PI * 3200f) * Mathf.Exp(-t * 120f) * 0.3f);
            ReloadStart = Make("reload1", 0.15f, t => Click(t, N(), 0f) + Click(t, N(), 0.07f));
            ReloadEnd = Make("reload2", 0.2f, t => Click(t, N(), 0f) * 1.3f + Click(t, N(), 0.1f));
            Step = Make("step", 0.08f, t => N() * Mathf.Exp(-t * 60f) * 0.25f);
            Beep = Make("beep", 0.15f, t => Mathf.Sin(t * 2 * Mathf.PI * 880f) * (t < 0.12f ? 0.3f : 0f));
            Pickup = Make("pickup", 0.12f, t => Mathf.Sin(t * 2 * Mathf.PI * (600f + t * 3000f)) * Mathf.Exp(-t * 18f) * 0.3f);
            Death = Make("death", 0.6f, t => (Mathf.Sin(t * 2 * Mathf.PI * (300f - t * 380f)) * 0.4f + N() * 0.15f) * Mathf.Exp(-t * 5f));
            Heal = Make("heal", 0.4f, t => Mathf.Sin(t * 2 * Mathf.PI * (440f + 220f * Mathf.Floor(t * 8f))) * Mathf.Exp(-t * 4f) * 0.2f);
            Explosion = Make("explosion", 1.4f, t => Mathf.Clamp((N() * Mathf.Exp(-t * 4f) + Mathf.Sin(t * 2 * Mathf.PI * 45f * (1f - t * 0.4f)) * Mathf.Exp(-t * 3f)) * 1.1f, -1f, 1f));
            Swish = Make("swish", 0.2f, t => N() * Mathf.Sin(Mathf.PI * t / 0.2f) * 0.35f);
            Throw = Make("throw", 0.15f, t => N() * Mathf.Exp(-t * 20f) * 0.3f + Click(t, N(), 0.02f));
            // 숨찬 소리: 들숨 날숨 두 번
            Breath = Make("breath", 1.3f, t =>
            {
                float env = Mathf.Max(0f, Mathf.Sin(Mathf.PI * (t % 0.65f) / 0.65f));
                return N() * env * env * 0.18f;
            });
            UiClick = Make("ui", 0.04f, t => Mathf.Sin(t * 2 * Mathf.PI * 1500f) * Mathf.Exp(-t * 90f) * 0.25f);
        }

        static float Shot(float t, float noise, float decay, float thumpHz, float vol)
        {
            float crack = noise * Mathf.Exp(-t * decay);
            float thump = Mathf.Sin(t * 2 * Mathf.PI * thumpHz * (1f - t * 0.6f)) * Mathf.Exp(-t * decay * 0.6f);
            return Mathf.Clamp((crack * 0.7f + thump * 0.6f) * vol, -1f, 1f);
        }

        static float Click(float t, float noise, float at)
        {
            float d = t - at;
            if (d < 0) return 0;
            return (noise * 0.6f + Mathf.Sin(d * 2 * Mathf.PI * 2000f) * 0.4f) * Mathf.Exp(-d * 150f) * 0.6f;
        }

        static AudioClip s_Wind, s_Night, s_Waves;

        /// <summary>배경 소리 (처음 쓸 때 만든다). kind: 0 바람, 1 밤 풀벌레, 2 파도</summary>
        public static AudioClip Ambience(int kind)
        {
            var rng = new System.Random(77 + kind);
            float N() => (float)(rng.NextDouble() * 2 - 1);
            switch (kind)
            {
                case 1:
                    if (s_Night == null)
                    {
                        float brown = 0;
                        s_Night = MakeLoop("night", 6f, t =>
                        {
                            brown = Mathf.Clamp(brown + N() * 0.02f, -1f, 1f) * 0.995f;
                            // 풀벌레: 빠르게 떨리는 고음이 끊어졌다 이어진다
                            float gate = Mathf.Sin(t * 2 * Mathf.PI * 1.6f) > 0.2f ? 1f : 0f;
                            float trill = Mathf.Sin(t * 2 * Mathf.PI * 30f) > 0f ? 1f : 0f;
                            float chirp = Mathf.Sin(t * 2 * Mathf.PI * 4300f) * gate * trill * 0.05f;
                            float chirp2 = Mathf.Sin(t * 2 * Mathf.PI * 3700f) * (Mathf.Sin(t * 2 * Mathf.PI * 0.9f + 1f) > 0.5f ? 1f : 0f) * trill * 0.03f;
                            return brown * 0.15f + chirp + chirp2;
                        });
                    }
                    return s_Night;
                case 2:
                    if (s_Waves == null)
                    {
                        float lp = 0;
                        s_Waves = MakeLoop("waves", 8f, t =>
                        {
                            lp += (N() - lp) * 0.04f;
                            float swell = 0.35f + 0.65f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2 * Mathf.PI / 4f)), 2f);
                            return Mathf.Clamp(lp * swell * 4f, -1f, 1f);
                        });
                    }
                    return s_Waves;
                default:
                    if (s_Wind == null)
                    {
                        float lp = 0;
                        s_Wind = MakeLoop("wind", 8f, t =>
                        {
                            lp += (N() - lp) * 0.015f;
                            float gust = 0.55f + 0.45f * Mathf.Sin(t * 2 * Mathf.PI / 8f) * Mathf.Sin(t * 2 * Mathf.PI / 2.6f + 0.7f);
                            return Mathf.Clamp(lp * gust * 6f, -1f, 1f);
                        });
                    }
                    return s_Wind;
            }
        }

        /// <summary>끝과 처음이 자연스럽게 이어지는 반복 소리.</summary>
        static AudioClip MakeLoop(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            int fade = Rate / 2;
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = raw[i];
            // 끝부분을 처음에 겹쳐 이음매를 없앤다
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = raw[i] * k + raw[n + i] * (1f - k);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float s = f(i / (float)Rate);
                lp += (s - lp) * 0.5f; // 거친 고음을 조금 깎는다
                data[i] = lp;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip ForWeapon(Core.Items.ItemDefinition def)
        {
            EnsureBuilt();
            if (def == null || def.Weapon == null) return Pistol;
            switch (def.Id)
            {
                case "wpn_mk": case "wpn_mp": return Smg;
                case "wpn_carbine": case "wpn_lmg": return Rifle;
                case "wpn_bolt": return Dmr;
                case "wpn_sg": return Shotgun;
                case "wpn_ar": return Rifle;
                case "wpn_dmr": return Dmr;
                default: return Pistol;
            }
        }

        /// <summary>3차원 위치에서 소리를 낸다.</summary>
        public static void Play(AudioClip clip, Vector3 pos, float volume = 1f, float pitchJitter = 0.06f, float maxDistance = 70f)
        {
            if (clip == null) return;
            var src = Get();
            src.transform.position = pos;
            src.clip = clip;
            src.volume = volume;
            src.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            src.spatialBlend = 1f;
            src.maxDistance = maxDistance;
            src.Play();
        }

        /// <summary>화면 효과음 (위치 없음).</summary>
        public static void Play2D(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            var src = Get();
            src.clip = clip;
            src.volume = volume;
            src.pitch = 1f;
            src.spatialBlend = 0f;
            src.Play();
        }

        static AudioSource Get()
        {
            EnsureBuilt();
            if (s_Root == null)
            {
                s_Root = new GameObject("효과음").transform;
                UnityEngine.Object.DontDestroyOnLoad(s_Root.gameObject);
                s_Pool.Clear();
            }
            foreach (var s in s_Pool)
                if (s != null && !s.isPlaying) return s;
            var go = new GameObject("소리");
            go.transform.SetParent(s_Root, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 4f;
            a.dopplerLevel = 0f;
            s_Pool.Add(a);
            return a;
        }
    }
}
