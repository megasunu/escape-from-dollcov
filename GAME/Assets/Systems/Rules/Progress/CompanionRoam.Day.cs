using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>은신처의 하루. Any 는 때를 가리지 않는 예전의 움직임이다.</summary>
    public enum DayPart
    {
        Any,
        /// <summary>아침: 차를 마신다</summary>
        Morning,
        /// <summary>낮: 맡은 시설을 손본다</summary>
        Day,
        /// <summary>저녁: 모여 이야기한다</summary>
        Evening,
        /// <summary>밤: 침대에 눕거나, 앉거나 벽에 기대어 잔다</summary>
        Night,
    }

    public static class CompanionDay
    {
        /// <summary>낮과 저녁에 제 방을 나와 작업 마당에서 지내는 동료의 수 (작업 마당에 그릴 인형이 한꺼번에 늘지 않게).</summary>
        public const int MostInHall = 3;

        public static DayPart PartOf(float hour)
        {
            hour = DayClock.Wrap(hour);
            return hour >= HideoutSky.BedTime || hour < HideoutSky.WakeTime ? DayPart.Night : hour < 10f ? DayPart.Morning : hour < 17.5f ? DayPart.Day : DayPart.Evening;
        }

        /// <summary>제 방이 있는 동료가 지금 시설에 나와 있을 차례인지. 출격을 다녀올 때마다 차례가 바뀐다.</summary>
        public static bool OnDuty(DayPart part, string id, int raids, int stationLevel)
            => (part == DayPart.Day || part == DayPart.Evening) && stationLevel > 0 && LivingRules.Pick(HideoutDecor.StableHash(id) % 997, raids, 91, 3) != 0;
    }

    public sealed partial class RoamArea
    {
        /// <summary>둘러서서 이야기하는 자리 (한 무리는 넷까지), 벽에 기대는 자리.</summary>
        public readonly List<RoamStop> Talks = new List<RoamStop>(), Leans = new List<RoamStop>();
        /// <summary>무리의 가운데에서 서는 자리까지. 이웃한 자리끼리 늘 <see cref="Separation"/> 넘게 떨어진다.</summary>
        public const float RingRadius = 1.4f;
        /// <summary>같은 무리로 치는 거리.</summary>
        public const float TalkRange = 2.9f;

        void AddAct(List<RoamStop> to, RoamAct act, float x, float z, float yaw, float within)
        {
            float wx = x, wz = z;
            if (!Snap(ref x, ref z, within)) return;
            to.Add(new RoamStop { X = x, Z = z, AtX = x, AtZ = z, Yaw = yaw, AtYaw = yaw, Act = act, Weight = 1f, Reach = (float)Math.Sqrt(Sq(x - wx, z - wz)) });
        }

        void AddRing(float x, float z, int seats, float turn)
        {
            for (int i = 0; i < seats; i++)
            {
                double a = (turn + i * 360.0 / seats) * Math.PI / 180.0;
                float dx = (float)Math.Sin(a), dz = (float)Math.Cos(a);
                AddAct(Talks, RoamAct.Talk, x + dx * RingRadius, z + dz * RingRadius, YawTo(-dx, -dz), 0.08f);
            }
        }

        /// <summary>벽 앞 (x, z) 에 등을 대고 (dx, dz) 쪽을 본다.</summary>
        void AddLean(float x, float z, float dx, float dz) => AddAct(Leans, RoamAct.Lean, x + dx * (Body + 0.04f), z + dz * (Body + 0.04f), YawTo(dx, dz), 0.09f);

        /// <summary>작업 마당의 이야기 자리와 기댈 벽.</summary>
        void AddHallDay(FloorPlan p)
        {
            int n = 0;
            // 무리의 가운데를 북쪽과 남쪽으로 번갈아 비켜, 모두가 마당 한가운데의 한 줄에 서지 않게 한다
            for (float x = p.HallX0 + 3.2f; x < p.HallX1 - 1.9f; x += 3.3f) AddRing(x, n++ % 2 == 0 ? 0.75f : -0.75f, 4, 45f);
            foreach (float z in new[] { -1.7f, 0f, 1.7f }) AddLean(p.HallX1, z, -1f, 0f);
            foreach (float s in new[] { 2.04f, -2.04f }) AddLean(p.HallX0, s, 1f, 0f);
        }

        /// <summary>방의 기댈 벽: 앉거나 누울 데가 없을 때 쓴다.</summary>
        void AddRoomDay(RoomPlot r)
        {
            foreach (float k in new[] { 0.55f, 0.35f, 0.75f })
            {
                float z = r.DoorZ + r.Inward * r.D * k;
                AddLean(r.X + RoomWall, z, 1f, 0f); AddLean(r.X + r.W - RoomWall, z, -1f, 0f);
            }
        }

        /// <summary>복도에서 마주 서는 자리: 둘이 서도 사이로 지나갈 수 있다.</summary>
        void AddCorridorDay(FloorPlan p)
        {
            for (float x = p.CorridorX0 + 2.6f; x < p.CorridorX1 - 1.2f; x += 1.8f)
            {
                bool door = false;
                foreach (var r in p.Rooms) door |= Math.Abs(r.DoorX - x) < 1.15f;
                if (door) continue;
                AddAct(Talks, RoamAct.Talk, x, 0.9f, 180f, 0.08f); AddAct(Talks, RoamAct.Talk, x, -0.9f, 0f, 0.08f);
            }
        }
    }

    public sealed partial class CompanionRoamer
    {
        /// <summary>지금이 하루의 어느 때인지. 때마다 고르는 일이 다르다.</summary>
        public DayPart Part { get; private set; }
        float m_Sleep, m_Tea, m_Talk, m_Say, m_SayLeft, m_SayWait;

        public void SetPart(DayPart part) => Part = part;

        /// <summary>잠들어서 누가 다가와도 깨지 않는지.</summary>
        public bool Asleep => Part == DayPart.Night && m_Phase == Phase.Hold && !m_MustLeave && (m_Act.Act == RoamAct.Sit || m_Act.Act == RoamAct.Lean);
        /// <summary>침대에 누운 정도, 앉아서 조는 정도, 벽에 기댄 정도 (0~1).</summary>
        public float LieWeight => m_Act.Bed ? m_Sleep : 0f;
        public float DozeWeight => m_Act.Bed ? 0f : m_Sleep;
        public float LeanWeight => Act == RoamAct.Lean ? m_W : 0f;
        /// <summary>찻잔을 든 정도, 마주 서서 이야기하는 정도와 지금 말하는 정도.</summary>
        public float TeaWeight => m_Tea;
        public float TalkWeight => m_Talk;
        public float Saying => m_Say;

        /// <summary>때에 맞는 일을 고른다. 거짓이면 여느 때처럼 돌아다닌다.</summary>
        bool ChooseDay(IReadOnlyList<CompanionRoamer> others)
        {
            if (Part == DayPart.Any) return false;
            double r = m_Rng.NextDouble();
            if (Away) return Part == DayPart.Evening && r < 0.75 && Gather(others);
            switch (Part)
            {
                case DayPart.Morning: return r < 0.7 && (Area.Seats.Count > 0 ? GoAct(Area.Seats, others) : Gather(others));
                case DayPart.Day: return m_ActWait <= 0f && r < 0.8 && m_Station != null && GoAct(Area.Works, others);
                case DayPart.Evening:
                    if (m_Station != null) return r < 0.85 && Gather(others);
                    // 방에 있던 동료는 복도로 나가 이웃과 이야기하거나, 앉아서 쉰다
                    if (m_Door != null && r < 0.55 && m_OutWait <= 20f && GoDoor(others)) return true;
                    return r < 0.9 && GoAct(Area.Seats, others);
                default: return GoSleep(others);
            }
        }

        bool GoSleep(IReadOnlyList<CompanionRoamer> others) => GoAct(Beds(true), others) || GoAct(Beds(false), others) || GoAct(Area.Leans, others);

        List<RoamStop> Beds(bool bed) => Area.Seats.FindAll(s => s.Bed == bed);

        /// <summary>이야기하는 무리를 찾아간다: 셋이 안 되는 무리를 고르고, 없으면 빈자리에서 기다린다. 셋이 모인 곳은 맨 나중이다.</summary>
        bool Gather(IReadOnlyList<CompanionRoamer> others)
        {
            var l = new List<RoamStop>(Area.Talks);
            for (int i = l.Count - 1; i > 0; i--) { int k = m_Rng.Next(i + 1); (l[i], l[k]) = (l[k], l[i]); }
            l.Sort((a, b) => Welcome(b, others).CompareTo(Welcome(a, others)));
            foreach (var s in l)
            {
                m_One.Clear(); m_One.Add(s);
                if (GoAct(m_One, others)) return true;
            }
            return false;
        }

        readonly List<RoamStop> m_One = new List<RoamStop>();

        /// <summary>이만큼 모인 무리에는 웬만하면 끼지 않고 새 무리를 이룬다 (한곳에 몰려 이름이 겹치지 않게).</summary>
        public const int FullRing = 3;

        int Welcome(RoamStop s, IReadOnlyList<CompanionRoamer> others) { int n = Company(s, others); return n >= FullRing ? -1 : n; }

        /// <summary>마주 보는 가운데: 같은 무리의 자리는 모두 같은 곳이 나온다.</summary>
        static void Middle(RoamStop s, out float x, out float z)
        {
            double a = s.AtYaw * Math.PI / 180.0;
            x = s.AtX + (float)Math.Sin(a) * RoamArea.RingRadius; z = s.AtZ + (float)Math.Cos(a) * RoamArea.RingRadius;
        }

        /// <summary>그 자리의 무리에 이미 있거나 오고 있는 동료의 수.</summary>
        int Company(RoamStop s, IReadOnlyList<CompanionRoamer> others)
        {
            int n = 0; Middle(s, out float mx, out float mz);
            if (others != null)
                foreach (var o in others)
                    if (Shares(o) && (o.m_Phase != Phase.None || o.m_Goal == Goal.Act) && o.m_Act.Act == RoamAct.Talk) { Middle(o.m_Act, out float ox, out float oz); if (Sq(ox - mx, oz - mz) < 0.9f * 0.9f) n++; }
            return n;
        }

        float HoldTime()
        {
            float r = (float)m_Rng.NextDouble();
            if (Part == DayPart.Night && m_Act.Act != RoamAct.Work) return 150f + 200f * r;
            switch (m_Act.Act)
            {
                case RoamAct.Sit: return (Part == DayPart.Any ? 14f : 26f) + 16f * r;
                case RoamAct.Talk: return 24f + 22f * r;
                case RoamAct.Lean: return 14f + 14f * r;
                default: return (Part == DayPart.Day ? 12f : 6f) + 8f * r;
            }
        }

        static float Toward(float v, float to, float step) => v < to ? Math.Min(to, v + step) : Math.Max(to, v - step);

        /// <summary>잠, 찻잔, 이야기의 정도를 한 틀 옮긴다.</summary>
        void TickDay(float dt, IReadOnlyList<CompanionRoamer> others)
        {
            if (Part == DayPart.Any) return;
            bool hold = m_Phase == Phase.Hold && !m_MustLeave;
            bool sleep = Asleep && m_Wait > 0f;
            m_Sleep = Toward(m_Sleep, sleep ? 1f : 0f, dt * (m_MustLeave || m_Phase == Phase.Out ? 2.5f : 0.55f));
            bool sip = hold && Part == DayPart.Morning && m_Wait > 0.8f && (m_Act.Act == RoamAct.Sit || m_Act.Act == RoamAct.Talk);
            m_Tea = Toward(m_Tea, sip ? 1f : 0f, dt * 1.6f);
            // 마주 선 상대가 있을 때만 이야기한다. 한 무리에서 한 번에 하나만 말한다
            bool mate = false, heard = false;
            if (hold && m_Act.Act == RoamAct.Talk && !Watching && others != null)
                foreach (var o in others)
                {
                    if (!Shares(o) || o.m_Phase != Phase.Hold || o.m_Act.Act != RoamAct.Talk || Sq(o.X - X, o.Z - Z) > RoamArea.TalkRange * RoamArea.TalkRange) continue;
                    mate = true;
                    heard |= o.m_SayLeft > 0f;
                }
            m_Talk = Toward(m_Talk, mate ? 1f : 0f, dt * 1.5f);
            if (!mate) m_SayLeft = 0f;
            else if (m_SayLeft > 0f) m_SayLeft -= dt;
            else if ((m_SayWait -= dt) <= 0f && !heard) { m_SayLeft = 2f + 3f * (float)m_Rng.NextDouble(); m_SayWait = 2f + 5f * (float)m_Rng.NextDouble(); }
            m_Say = Toward(m_Say, m_SayLeft > 0f ? 1f : 0f, dt * 3f);
        }

        /// <summary>
        /// 층에 들어섰을 때 이미 그 시각의 일을 하고 있게 한다 (모두가 문 앞에 서 있다가 움직이기 시작하지 않게).
        /// 자리가 없거나 이번에는 돌아다닐 차례면 거짓이고, 선 자리는 그대로다.
        /// </summary>
        public bool Settle(IReadOnlyList<CompanionRoamer> others)
        {
            if (Part == DayPart.Any || !m_CanWalk || Crossing || m_Phase != Phase.None) return false;
            double r = m_Rng.NextDouble();
            bool night = Part == DayPart.Night;
            var tries = new List<List<RoamStop>>();
            if (night) { tries.Add(Beds(true)); tries.Add(Beds(false)); tries.Add(Area.Leans); }
            else if (r > 0.75) return false;
            else if (Part == DayPart.Day) tries.Add(m_Station != null ? Area.Works : Area.Seats);
            else if (Area.Seats.Count > 0) tries.Add(Area.Seats);
            else tries.Add(Area.Talks);
            foreach (var acts in tries)
            {
                int first = acts.Count > 0 ? m_Rng.Next(acts.Count) : 0, best = -1, most = -2;
                for (int i = 0; i < acts.Count; i++)
                {
                    int k = (first + i) % acts.Count;
                    var s = acts[k];
                    if (s.Act == RoamAct.Work && s.Station != m_Station || Taken(s, others) || NearOthers(s.AtX, s.AtZ, others)) continue;
                    int n = s.Act == RoamAct.Talk ? Welcome(s, others) : 0;
                    if (n > most) { most = n; best = k; }
                }
                if (best < 0) continue;
                DropPath();
                m_Act = acts[best];
                X = m_M1X = m_Act.AtX; Z = m_M1Z = m_Act.AtZ;
                m_M0X = m_Act.X; m_M0Z = m_Act.Z;
                Yaw = m_RestYaw = m_Act.AtYaw;
                m_W = m_W0 = m_W1 = 1f; m_T = 1f;
                m_Phase = Phase.Hold;
                m_Wait = HoldTime() * (0.3f + 0.7f * (float)m_Rng.NextDouble());
                if (night) m_Sleep = 1f;
                if (Part == DayPart.Morning && m_Act.Act != RoamAct.Work) m_Tea = 1f;
                return true;
            }
            return false;
        }
    }
}
