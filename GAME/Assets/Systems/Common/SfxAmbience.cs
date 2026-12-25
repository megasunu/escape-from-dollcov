using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 지도별 환경음. 길이가 서로 다른 반복 바탕 소리 두어 개를 천천히 크기를 흔들며 겹쳐 틀고,
    /// 새·갈매기·쇳소리 같은 짧은 소리를 들쭉날쭉한 간격으로 주인공 둘레 먼 곳에서 낸다.
    /// 그래서 같은 무늬가 되풀이되는 것이 잘 들키지 않는다.
    /// </summary>
    public sealed class SfxAmbience : MonoBehaviour
    {
        struct Bed
        {
            public AudioSource Src;
            public float Volume, Seed;
        }

        sealed class Ev
        {
            public Snd Snd;
            public float MinGap, MaxGap, Next;
        }

        readonly List<Bed> m_Beds = new List<Bed>();
        readonly List<Ev> m_Events = new List<Ev>();

        /// <summary>지도에 맞는 환경음을 붙인다.</summary>
        public static SfxAmbience Attach(GameObject host, MapLayout layout, bool night, Weather weather = Weather.Clear)
        {
            var a = host.AddComponent<SfxAmbience>();
            a.m_Rain = weather == Weather.Rain;
            a.Setup(layout, night);
            if (a.m_Rain)
            {
                a.AddBed("rain", 0.8f);
                a.AddEvent("thunder", 2, 22f, 60f, 0.6f);
            }
            else if (weather == Weather.Blizzard)
            {
                a.AddBed("wind", 0.75f);
                a.AddBed("breeze", 0.6f);
            }
            return a;
        }

        bool m_Rain;
        /// <summary>지붕 아래에 있으면 바깥 소리가 작아진다.</summary>
        public bool Sheltered;
        float m_Shelter = 1f;

        void Setup(MapLayout layout, bool night)
        {
            switch (layout)
            {
                case MapLayout.Port:
                    AddBed("waves", night ? 0.5f : 0.62f);
                    AddBed("wind", night ? 0.3f : 0.42f);
                    if (!night) AddEvent("gull", 2, 5f, 14f, 0.55f);
                    AddEvent("bell", 1, 20f, 45f, 0.4f);
                    AddEvent("clank", 2, 14f, 32f, 0.35f);
                    AddEvent("foghorn", 1, 45f, 95f, 0.45f);
                    break;
                case MapLayout.Woods:
                    AddBed("forest", night ? 0.42f : 0.62f);
                    if (!night)
                    {
                        AddEvent("bird", 3, 3.5f, 10f, 0.5f);
                        AddEvent("woodpecker", 1, 18f, 42f, 0.4f);
                        AddEvent("crow", 2, 14f, 36f, 0.38f);
                    }
                    AddEvent("twig", 2, 8f, 20f, 0.35f);
                    AddEvent("leaves", 1, 10f, 24f, 0.4f);
                    break;
                case MapLayout.Residential:
                    AddBed("breeze", night ? 0.38f : 0.55f);
                    if (!night)
                    {
                        AddEvent("bird", 3, 3f, 9f, 0.45f);
                        AddEvent("crow", 2, 18f, 42f, 0.35f);
                    }
                    AddEvent("dog", 1, 25f, 60f, 0.32f);
                    AddEvent("leaves", 1, 14f, 30f, 0.32f);
                    break;
                case MapLayout.Resort:
                    AddBed("wind", night ? 0.32f : 0.4f);
                    AddBed("forest", night ? 0.2f : 0.3f);
                    if (!night) AddEvent("bird", 3, 6f, 15f, 0.42f);
                    AddEvent("bell", 1, 35f, 80f, 0.25f);
                    AddEvent("leaves", 1, 10f, 24f, 0.35f);
                    break;
                case MapLayout.Downtown:
                    AddBed("wind", night ? 0.45f : 0.55f);
                    if (!night) AddEvent("crow", 2, 14f, 34f, 0.38f);
                    AddEvent("clank", 2, 14f, 34f, 0.32f);
                    AddEvent("bell", 1, 40f, 90f, 0.25f);
                    AddEvent("leaves", 1, 16f, 34f, 0.3f);
                    break;
                case MapLayout.Marsh:
                    // 늪지: 풀벌레와 개구리, 물새, 멀리서 우는 성당 종
                    AddBed("breeze", night ? 0.3f : 0.4f);
                    if (!night) AddBed("crickets", 0.22f);
                    AddEvent("frog", 3, 3f, 9f, night ? 0.5f : 0.36f);
                    if (!night) AddEvent("crow", 2, 18f, 44f, 0.34f);
                    AddEvent("twig", 2, 12f, 28f, 0.32f);
                    AddEvent("bell", 1, 45f, 100f, 0.28f);
                    break;
                case MapLayout.Snow:
                    // 눈보라 치는 고원: 거센 바람, 삐걱대는 쇠, 멀리서 우는 까마귀
                    AddBed("wind", night ? 0.6f : 0.68f);
                    if (!night) AddEvent("crow", 2, 26f, 60f, 0.28f);
                    AddEvent("clank", 2, 16f, 38f, 0.34f);
                    AddEvent("bell", 1, 50f, 110f, 0.2f);
                    break;
                case MapLayout.Hospital:
                    // 버려진 병원: 바람 소리 사이로 까마귀와 멀리서 우는 종, 이따금 삐걱대는 쇠
                    AddBed("wind", night ? 0.35f : 0.42f);
                    AddBed("breeze", night ? 0.25f : 0.35f);
                    if (!night) AddEvent("crow", 2, 10f, 26f, 0.4f);
                    AddEvent("bell", 1, 40f, 90f, 0.3f);
                    AddEvent("clank", 2, 22f, 48f, 0.28f);
                    AddEvent("leaves", 1, 12f, 28f, 0.35f);
                    break;
                default: // 공장
                    AddBed("wind", night ? 0.35f : 0.48f);
                    AddBed("machine", night ? 0.35f : 0.55f);
                    AddEvent("clank", 2, 8f, 18f, 0.48f);
                    AddEvent("hammer", 1, 20f, 42f, 0.42f);
                    if (!night)
                    {
                        AddEvent("bird", 3, 10f, 24f, 0.32f);
                        AddEvent("crow", 2, 25f, 50f, 0.32f);
                    }
                    break;
            }
            if (night && layout != MapLayout.Snow)
            {
                AddBed("crickets", 0.55f);
                AddEvent("owl", 1, 14f, 36f, 0.4f);
            }
        }

        void AddBed(string name, float volume)
        {
            if (m_Rain && name == "crickets") return;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = Sfx.Clip("amb." + name);
            src.loop = true;
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.volume = 0f;
            src.priority = 32;
            if (src.clip != null)
            {
                // 처음 자리를 흩어 둬서 여러 바탕이 늘 같은 박자로 겹치지 않게
                src.time = Random.Range(0f, src.clip.length * 0.9f);
                src.Play();
            }
            m_Beds.Add(new Bed { Src = src, Volume = volume, Seed = Random.Range(0f, 100f) });
        }

        void AddEvent(string name, int variants, float minGap, float maxGap, float volume)
        {
            // 비가 오면 새들은 숨는다
            if (m_Rain && (name == "bird" || name == "crow" || name == "gull" || name == "woodpecker" || name == "owl")) return;
            var keys = new string[variants];
            for (int i = 0; i < variants; i++)
            {
                keys[i] = "amb." + name + "." + i;
                Sfx.Clip(keys[i]); // 지도에 들어갈 때 미리 만든다
            }
            var snd = new Snd(keys) { Bus = SfxBus.Ambience, Volume = volume, Pitch = 0.08f, VolJitter = 0.25f, Ref = 60f, Max = 200f, Limit = 2, Priority = 0.2f };
            m_Events.Add(new Ev { Snd = snd, MinGap = minGap, MaxGap = maxGap, Next = Time.time + Random.Range(minGap * 0.3f, maxGap) });
        }

        float m_Level = 0f;
        bool m_Leaving;

        /// <summary>다른 구역으로 넘어갈 때: 천천히 줄어들다 사라진다.</summary>
        public void FadeOut() => m_Leaving = true;

        void OnDestroy()
        {
            foreach (var b in m_Beds) if (b.Src != null) Destroy(b.Src);
        }

        void Update()
        {
            m_Level = Mathf.MoveTowards(m_Level, m_Leaving ? 0f : 1f, Time.unscaledDeltaTime / 2.5f);
            if (m_Leaving && m_Level <= 0f) { Destroy(this); return; }
            m_Shelter = Mathf.MoveTowards(m_Shelter, Sheltered ? 0.5f : 1f, Time.unscaledDeltaTime);
            float bus = GameSettings.AmbienceVolume * m_Level * m_Shelter;
            float t = Time.unscaledTime;
            foreach (var b in m_Beds)
            {
                if (b.Src == null) continue;
                // 천천히 오르내리는 크기 (부드러운 잡음)
                float wobble = 0.72f + 0.28f * Mathf.PerlinNoise(t * 0.045f, b.Seed);
                b.Src.volume = b.Volume * wobble * bus;
            }
            if (Time.timeScale <= 0f || m_Leaving) return;
            Vector3 ear = Sfx.EarPos;
            foreach (var e in m_Events)
            {
                if (Time.time < e.Next) continue;
                e.Next = Time.time + Random.Range(e.MinGap, e.MaxGap);
                // 주인공 둘레 먼 곳 아무 데서나 (거리에 따라 작아진다)
                Vector2 dir = Random.insideUnitCircle.normalized;
                float dist = Random.Range(25f, 90f);
                Sfx.Play(e.Snd, ear + new Vector3(dir.x, 0f, dir.y) * dist, 1f);
            }
        }
    }
}
