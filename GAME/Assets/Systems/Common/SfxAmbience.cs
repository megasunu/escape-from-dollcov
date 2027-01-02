using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 자리에 맞는 환경음 (무엇을 얼마나 크게 틀지는 <see cref="AmbienceRules"/> 가 정한다).
    /// 길이가 서로 다른 반복 바탕 소리를 천천히 크기를 흔들며 겹쳐 틀고, 새·갈매기·쇳소리 같은 짧은 소리를
    /// 들쭉날쭉한 간격으로 주인공 둘레 먼 곳에서 내며, 물가와 모닥불에 다가가면 그쪽에서 소리가 난다.
    /// 소리 자료는 틈틈이 만들어지므로 준비된 것부터 천천히 커지며 들어온다.
    /// </summary>
    public sealed class SfxAmbience : MonoBehaviour
    {
        sealed class Bed
        {
            public string Name;
            public AudioSource Src;
            public float Open, Covered, Seed, Level, Peak;
        }

        sealed class Ev
        {
            public Snd Snd;
            public float MinGap, MaxGap, Next;
        }

        /// <summary>가까이 가면 들리는 자리의 소리.</summary>
        sealed class Near
        {
            public string Name;
            public AudioSource Src;
            public float Volume, Want;
            public Vector3 At;
            public float Peak;
        }

        const float FadeIn = 2.5f;

        static readonly List<SfxAmbience> s_All = new List<SfxAmbience>();

        readonly List<Bed> m_Beds = new List<Bed>();
        readonly List<Ev> m_Events = new List<Ev>();
        AmbienceMix m_Mix;

        /// <summary>출격한 지도의 환경음을 붙인다.</summary>
        public static SfxAmbience Attach(GameObject host, MapLayout layout, bool night, Weather weather = Weather.Clear)
        {
            var a = host.AddComponent<SfxAmbience>();
            a.Setup(AmbienceRules.Raid(layout, night, weather));
            var w = RaidWorld.Current;
            if (w != null && w.Map?.Plan != null)
            {
                a.m_Spots = SpotsOf(w.Map.Plan);
                a.m_Spots.OtherFires(w.DrumFires);
                if (a.m_Spots.HasWater) a.m_Water = new Near { Name = a.m_Spots.Sea ? "amb.waves" : "amb.lap" };
                if (a.m_Spots.Fires.Count > 0) a.m_Fire = new Near { Name = "amb.fire" };
            }
            return a;
        }

        /// <summary>은신처의 환경음을 붙인다 (층마다 다르다).</summary>
        public static SfxAmbience AttachHideout(GameObject host, Floor floor, float hour, Weather weather = Weather.Clear)
        {
            var a = host.AddComponent<SfxAmbience>();
            a.Setup(AmbienceRules.Hideout(floor, DayClock.IsNight(hour), weather));
            return a;
        }

        static MapPlan s_SpotPlan;
        static SoundSpots s_Spots;

        static SoundSpots SpotsOf(MapPlan plan)
        {
            if (s_SpotPlan != plan) { s_SpotPlan = plan; s_Spots = new SoundSpots(plan); }
            return s_Spots;
        }

        /// <summary>지붕 아래에 있으면 바깥 소리가 작아진다.</summary>
        public bool Sheltered;
        float m_Cover;
        bool m_Started;

        SoundSpots m_Spots;
        Near m_Water, m_Fire;
        float m_NextLook;

        void Setup(AmbienceMix mix)
        {
            m_Mix = mix;
            foreach (var b in mix.Beds) m_Beds.Add(new Bed { Name = "amb." + b.Name, Open = b.Open, Covered = b.Covered, Seed = Random.Range(0f, 100f) });
            foreach (var e in mix.Events)
            {
                var keys = new string[e.Variants];
                for (int i = 0; i < keys.Length; i++) keys[i] = "amb." + e.Name + "." + i;
                var snd = new Snd(keys) { Bus = SfxBus.Ambience, Volume = e.Volume, Pitch = 0.08f, VolJitter = 0.25f, Ref = 60f, Max = 200f, Limit = 2, Priority = 0.2f };
                m_Events.Add(new Ev { Snd = snd, MinGap = e.MinGap, MaxGap = e.MaxGap, Next = Time.time + Random.Range(e.MinGap * 0.3f, e.MaxGap) });
            }
        }

        float m_Leave = 0.5f;

        /// <summary>다른 구역으로 넘어갈 때: 천천히 줄어들다 사라진다.</summary>
        public void FadeOut()
        {
            m_Leave = FadeIn;
            Destroy(this);
        }

        void OnEnable() => s_All.Add(this);

        // 꺼지거나 사라질 때 바탕 소리를 뚝 끊지 않고 줄여 보낸다. 다시 켜지면 Update 가 새로 튼다
        void OnDisable()
        {
            s_All.Remove(this);
            foreach (var b in m_Beds) { Release(ref b.Src); b.Level = 0f; }
            if (m_Water != null) Release(ref m_Water.Src);
            if (m_Fire != null) Release(ref m_Fire.Src);
            if (s_All.Count == 0) Sfx.LoopLevel = 0f;
        }

        void Release(ref AudioSource src)
        {
            if (src != null) Sfx.LetGo(src, m_Leave);
            src = null;
        }

        void Update()
        {
            // 처음에는 지금 자리의 크기로 바로 시작하고, 드나들 때만 천천히 옮겨 간다
            float cover = Sheltered ? 1f : 0f, dt = Time.unscaledDeltaTime;
            if (!m_Started) { m_Started = true; m_Cover = cover; }
            m_Cover = Mathf.MoveTowards(m_Cover, cover, dt * 1.5f);
            float bus = GameSettings.AmbienceVolume, t = Time.unscaledTime, sum = 0f;
            foreach (var b in m_Beds)
            {
                float want = Mathf.Lerp(b.Open, b.Covered, m_Cover);
                if (b.Src == null)
                {
                    // 지금 들리지 않을 소리(밖에서의 지붕 빗소리)는 필요해질 때 만든다
                    if (want <= 0f || !Sfx.Ready(b.Name)) continue;
                    b.Src = Sfx.Loop(b.Name);
                    b.Peak = Sfx.PeakOf(b.Src.clip);
                }
                b.Level = Mathf.MoveTowards(b.Level, 1f, dt / FadeIn);
                // 천천히 오르내리는 크기 (부드러운 잡음)
                float wobble = 0.72f + 0.28f * Mathf.PerlinNoise(t * 0.045f, b.Seed);
                b.Src.volume = want * wobble * bus * b.Level;
                sum += b.Src.volume * b.Peak;
            }
            if (m_Spots != null)
            {
                if (t >= m_NextLook) { m_NextLook = t + 0.2f; LookAround(); }
                sum += Hear(m_Water, bus, dt) + Hear(m_Fire, bus, dt);
            }
            // 여러 바탕의 가장 큰 값이 한꺼번에 겹치는 일은 드물다
            Sfx.LoopLevel = sum * 0.6f;
            if (Time.timeScale <= 0f) return;
            Vector3 ear = Sfx.EarPos;
            foreach (var e in m_Events)
            {
                if (Time.time < e.Next) continue;
                bool ready = true;
                foreach (var k in e.Snd.Keys) ready &= Sfx.Ready(k);
                if (!ready) { e.Next = Time.time + 1f; continue; }
                e.Next = Time.time + Random.Range(e.MinGap, e.MaxGap);
                // 주인공 둘레 먼 곳 아무 데서나 (거리에 따라 작아진다)
                Vector2 dir = Random.insideUnitCircle.normalized;
                float dist = Random.Range(25f, 90f);
                Sfx.Play(e.Snd, ear + new Vector3(dir.x, 0f, dir.y) * dist, Mathf.Lerp(1f, m_Mix.CoveredEvents, m_Cover));
            }
        }

        void LookAround()
        {
            var w = RaidWorld.Current;
            if (w == null) return;
            Vector3 ear = Sfx.EarPos;
            float cover = Sheltered ? AmbienceRules.Covered : 1f;
            if (m_Water != null)
            {
                m_Water.Want = m_Spots.Water(ear.x, ear.z, out var at) * AmbienceRules.WaterNear * cover;
                m_Water.At = new Vector3(at.X, 0f, at.Z);
            }
            if (m_Fire != null)
            {
                // 모닥불은 지붕 아래에도 있으므로 줄이지 않는다 (가까이에서만 들린다)
                m_Fire.Want = m_Spots.Fire(ear.x, ear.z, out var at) * AmbienceRules.FireNear * SoundSpots.FireLevel(w.Darkness, w.Weather);
                m_Fire.At = new Vector3(at.X, 0f, at.Z);
            }
        }

        /// <summary>자리의 소리를 그쪽에서 들리게 하고 크기를 부드럽게 옮긴다. 돌려주는 값은 지금 크기.</summary>
        static float Hear(Near n, float bus, float dt)
        {
            if (n == null) return 0f;
            if (n.Src == null)
            {
                if (n.Want <= 0.004f || !Sfx.Ready(n.Name)) return 0f;
                n.Src = Sfx.Loop(n.Name);
                n.Peak = Sfx.PeakOf(n.Src.clip);
                n.Volume = 0f;
            }
            n.Volume = Mathf.MoveTowards(n.Volume, n.Want, dt * 0.35f);
            if (n.Volume <= 0f && n.Want <= 0.004f)
            {
                Sfx.LetGo(n.Src, 0.1f);
                n.Src = null;
                return 0f;
            }
            n.Src.volume = n.Volume * bus;
            Sfx.Aim(n.Src, n.At, 0.6f);
            return n.Src.volume * n.Peak;
        }
    }
}
