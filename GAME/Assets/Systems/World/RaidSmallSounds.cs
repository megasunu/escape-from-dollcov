using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    public partial class RaidWorld
    {
        SmallSounds m_Small;

        /// <summary>줄과 가로등의 자리로 작은 소리를 마련한다. 간판은 불빛을 지을 때, 큰 방은 안을 꾸밀 때 더한다.</summary>
        void HangSmallSounds()
        {
            if (Map.Plan == null || !Application.isPlaying) return;
            m_Small = new SmallSounds(Map.Plan);
            if (m_NightLines != null) foreach (var l in m_NightLines) m_Small.Line(l);
            foreach (var h in m_LampHeads) m_Small.Lamp(h.x, h.y, h.z);
            var v = gameObject.AddComponent<SmallSoundView>();
            v.World = this; v.Of = m_Small;
        }

        internal void NoteNeon(List<System.Numerics.Vector4> signs) { if (m_Small != null) foreach (var s in signs) m_Small.Sign(s); }

        void NoteHall(PlanBuilding b) { if (m_Small != null && !Snowy) m_Small.Hall(b, m_GroundPaint.RoomsOf(b)); }
    }

    /// <summary>
    /// 주인공 가까이의 작은 소리를 셋까지 낸다. 소리 자료는 처음 다가갈 때 틈틈이 만들고, 크기는 환경음 설정을 따른다.
    /// 무엇이 얼마나 들리는지는 <see cref="SmallSounds"/> 가 정하고, 적의 귀에는 들어가지 않는다.
    /// </summary>
    public sealed class SmallSoundView : MonoBehaviour
    {
        sealed class Slot
        {
            public int Index = -1;
            public float Want, Volume, Peak, Next;
            public Vector3 At;
            public AudioSource Src;
            public bool Kept;
        }

        internal RaidWorld World;
        internal SmallSounds Of;
        readonly Slot[] m_Slots = new Slot[SmallSounds.Most];
        readonly SmallSounds.Heard[] m_Heard = new SmallSounds.Heard[SmallSounds.Most];
        readonly Snd[] m_Snds = new Snd[SmallSounds.Names.Length];
        float m_NextLook, m_Gust;

        void Awake()
        {
            for (int i = 0; i < m_Slots.Length; i++) m_Slots[i] = new Slot();
            for (int k = 0; k < m_Snds.Length; k++)
            {
                int n = SmallSounds.Variants[k];
                if (n == 0) continue;
                var keys = new string[n];
                for (int i = 0; i < n; i++) keys[i] = "amb." + SmallSounds.Names[k] + "." + i;
                // 거리에 따른 크기는 SmallSounds 가 이미 셈했다
                m_Snds[k] = new Snd(keys) { Bus = SfxBus.Ambience, Pitch = 0.1f, VolJitter = 0.2f, Ref = 60f, Max = 200f, Limit = SmallSounds.Most, Priority = 0.2f };
            }
        }

        void OnDisable()
        {
            foreach (var s in m_Slots) Drop(s);
            Sfx.SmallLevel = 0f;
        }

        static void Drop(Slot s)
        {
            if (s.Src != null) Sfx.LetGo(s.Src, 0.25f);
            s.Src = null; s.Index = -1; s.Volume = 0f;
        }

        void Update()
        {
            if (World == null || World.Player == null) return;
            if (Time.unscaledTime >= m_NextLook) { m_NextLook = Time.unscaledTime + 0.2f; Look(); }
            float dt = Time.unscaledDeltaTime, bus = GameSettings.AmbienceVolume, sum = 0f;
            foreach (var s in m_Slots)
            {
                if (s.Index < 0) continue;
                var of = Of.All[s.Index];
                int k = (int)of.Kind;
                if (m_Snds[k] == null) sum += Hum(s, of, "amb." + SmallSounds.Names[k], dt, bus);
                else if (Time.timeScale > 0f && Time.time >= s.Next)
                {
                    bool ready = true;
                    foreach (var key in m_Snds[k].Keys) ready &= Sfx.Ready(key);
                    if (!ready) { s.Next = Time.time + 0.5f; continue; }
                    var (min, max) = SmallSounds.Gap(of.Kind, m_Gust, World.Weather);
                    s.Next = Time.time + Random.Range(min, max);
                    Sfx.Play(m_Snds[k], s.At, s.Want);
                }
            }
            Sfx.SmallLevel = sum;
        }

        /// <summary>되풀이하는 소리 (전선과 등)의 크기를 옮긴다.</summary>
        static float Hum(Slot s, SmallSounds.Source of, string name, float dt, float bus)
        {
            if (s.Src == null)
            {
                if (!Sfx.Ready(name)) return 0f;
                s.Src = Sfx.Loop(name);
                s.Peak = Sfx.PeakOf(s.Src.clip);
            }
            bool buzz = of.Kind == SmallSound.Buzz;
            // 셰이더의 깜박임과 같은 시계를 쓴다. 지직거림은 불빛만큼 빨리 끊기고, 전선은 천천히 오르내린다
            float want = buzz ? s.Want * SmallSounds.Crackle(Time.timeSinceLevelLoad, of.Seed) : s.Want;
            s.Volume = Mathf.MoveTowards(s.Volume, want, dt * (buzz ? 2f : 0.12f));
            s.Src.volume = s.Volume * bus;
            Sfx.Aim(s.Src, s.At, 0.75f);
            return s.Src.volume * s.Peak;
        }

        void Look()
        {
            // 천과 연기를 미는 바람(LivingMap)과 같은 때에 몰아친다
            m_Gust = LivingRules.Gust(World.Weather) * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 0.13f, 8.3f));
            var ear = Sfx.EarPos;
            int n = Of.Hear(ear.x, ear.z, m_Gust, World.Darkness, m_Heard);
            foreach (var s in m_Slots) s.Kept = false;
            for (int i = 0; i < n; i++) foreach (var s in m_Slots) if (s.Index == m_Heard[i].Index) { s.Kept = true; Put(s, m_Heard[i], ear); }
            foreach (var s in m_Slots) if (!s.Kept && s.Index >= 0) Drop(s);
            for (int i = 0; i < n; i++)
            {
                bool had = false;
                foreach (var s in m_Slots) had |= s.Index == m_Heard[i].Index;
                if (had) continue;
                foreach (var s in m_Slots)
                {
                    if (s.Index >= 0) continue;
                    s.Index = m_Heard[i].Index;
                    // 다가서자마자 한꺼번에 나지 않게 첫 소리를 흩어 둔다
                    s.Next = Time.time + Random.Range(0.1f, SmallSounds.Gap(Of.All[s.Index].Kind, m_Gust, World.Weather).max);
                    Put(s, m_Heard[i], ear);
                    break;
                }
            }
        }

        void Put(Slot s, SmallSounds.Heard h, Vector3 ear)
        {
            var p = Of.All[h.Index].Closest(ear.x, ear.z);
            s.Want = h.Volume;
            s.At = new Vector3(p.X, p.Y, p.Z);
        }
    }
}
