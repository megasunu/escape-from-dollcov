using System.Collections.Generic;
using Dollcov.Core.Enemies;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    /// <summary>
    /// 싸우기 전의 생활(모닥불, 의자, 책상, 이야기, 상자, 비 피하기)과 수상할 때의 반응(한 명만 보러 가고 나머지는 지키기,
    /// 쓰러진 동료 알아보기, 돌아온 뒤의 경계). 무엇을 할지는 <see cref="EnemyLife"/>, 어디서 할지는 <see cref="LifeSpots"/> 가 정한다.
    /// 생활 중에도 보고 듣는 셈은 그대로 돌고, 순찰이 아닌 상태로 바뀌면 그 프레임에 하던 일을 놓는다.
    /// </summary>
    public partial class EnemyAI
    {
        /// <summary>주인공이 이보다 멀면 새 일을 고르지 않는다 (찾기와 길 셈을 아낀다). 화면에 보이는 거리보다 넉넉하다.</summary>
        const float LifeRange = 85f;
        /// <summary>우두머리와 이보다 벌어지면 하던 일을 두고 따라간다.</summary>
        const float Leash = 14f;

        enum LifeStep { Go, Settle, Do }

        LifeAct m_Act, m_LastAct;
        LifeStep m_Step;
        LifeSpot m_Spot;
        Vector3 m_ActPos, m_ActShift;
        float m_ActYaw, m_ActHeight, m_ActReach, m_ActUntil, m_ActFor;
        EnemyAI m_TalkWith;
        /// <summary>자리에 맞춰 서느라 옆으로 미끄러지는 빠르기 (걷는 동작에 더한다).</summary>
        Vector3 m_Slide;
        // 앉기·만지기의 세기는 일이 끝난 뒤에도 서서히 준다
        float m_RestW, m_TalkWeight, m_RestHeight, m_RestReach;
        bool m_RestSit;
        Vector3 m_RestShift;
        bool m_RoamRested;
        // 경계
        float m_WaryUntil;
        EnemyAI m_Scout;
        float m_GuardSince;
        bool m_BodyCheck;
        float m_KneelUntil;
        float m_NextBodyLook;
        List<Actor> m_KnownBodies;

        /// <summary>개발용 (화면 찍기 도구): 모든 적이 상대를 알아보지 못한다 (생활을 가까이서 찍으려고).</summary>
        public static bool TestCalm;

        static List<LifeSpot> s_LifeSpots;
        static RaidWorld s_LifeWorld;
        static int s_LifeFrame = -1;
        static readonly System.Random s_LifeRng = new System.Random();

        bool Wary => Time.time < m_WaryUntil;
        EnemyAI Root => Leader != null ? Leader : this;

        /// <summary>이 판의 자리들. 판이 바뀌면 새로 만든다 (쓰는 이와 막힌 자리 표시가 남지 않게).</summary>
        static List<LifeSpot> SpotsNow()
        {
            var world = RaidWorld.Current;
            if (s_LifeSpots == null || s_LifeWorld != world)
            {
                s_LifeWorld = world;
                s_LifeSpots = LifeSpots.Of(world != null ? world.Map.Plan : null);
            }
            return s_LifeSpots;
        }

        static bool Taken(LifeSpot s) => s.User is EnemyAI u && u != null && !u.IsDead && u.m_Spot == s;

        static bool CoveredAt(Vector3 p)
        {
            var world = RaidWorld.Current;
            return world != null && world.Map.Plan != null && LifeSpots.Covered(world.Map.Plan, p.x, p.z);
        }

        string LifeLabel
        {
            get
            {
                if (m_Act != LifeAct.None && m_Step == LifeStep.Go && m_Act != LifeAct.Look) return "쉬러 감";
                switch (m_Act)
                {
                    case LifeAct.Look: return Wary ? "경계" : "둘러보기";
                    case LifeAct.Talk: return "이야기";
                    case LifeAct.Warm: return "불 쬐기";
                    case LifeAct.Sit: return "앉아 쉼";
                    case LifeAct.Work: return "만지작거림";
                    case LifeAct.Check: return "상자 살피기";
                    case LifeAct.Shelter: return "비 피하기";
                }
                return Wary ? "경계하며 순찰" : "순찰";
            }
        }

        // ── 고르기 ─────────────────────────────

        /// <summary>우두머리가 자리를 잡았는지 (지도를 떠도는 우두머리가 걷는 동안은 따라 걷는다).</summary>
        bool LeaderSettled => Leader == null || Leader.IsDead || (Leader.m_Act != LifeAct.None ? Leader.m_Step != LifeStep.Go : !Leader.Roamer);

        /// <summary>제자리에 이르러 한가할 때: 할 일을 골라 시작한다. 예전처럼 걸으면 되면 false.</summary>
        bool StartLife()
        {
            if (Kind == EnemyKind.Sniper || !LeaderSettled) return false;
            var world = RaidWorld.Current;
            var player = world != null ? world.Player : null;
            if (player == null) return false;
            var me = transform.position;
            if ((player.transform.position - me).sqrMagnitude > LifeRange * LifeRange)
            {
                // 멀리 있는 적은 걷는 일도 줄여 길 셈을 아낀다
                if (Random.value < 0.35f) return false;
                m_WaitUntil = Time.time + Random.Range(4f, 9f);
                return true;
            }
            if (m_TestWish != LifeAct.None) return TestStart();
            // 한 프레임에 한 명만 고른다
            if (s_LifeFrame == Time.frameCount) { m_WaitUntil = Time.time + Random.Range(0.05f, 0.25f); return true; }
            s_LifeFrame = Time.frameCount;

            bool night = world.IsNight, wet = world.Weather == Weather.Rain || world.Weather == Weather.Blizzard;
            var plan = world.Map.Plan;
            var center = Leader != null && !Leader.IsDead ? Leader.transform.position : m_Home;
            var s = new LifeInput { Kind = Kind, Night = night, Wet = wet, Covered = wet && CoveredAt(me), Wary = Wary, Last = m_LastAct };
            LifeSpot fire = null, seat = null, desk = null;
            LootContainer crate = null;
            EnemyAI mate = null;
            Vector3 roof = default;
            if (!s.Wary)
            {
                float fireR = Within(LifeAct.Warm, night), seatR = Within(LifeAct.Sit, night), deskR = Within(LifeAct.Work, night);
                int fires = 0, seats = 0, desks = 0;
                foreach (var q in SpotsNow())
                {
                    float dx = q.X - center.x, dz = q.Z - center.z, d2 = dx * dx + dz * dz;
                    if (d2 > fireR * fireR && d2 > seatR * seatR) continue;
                    if (q.Bad || (wet && !q.Covered) || Taken(q)) continue;
                    // 여럿이면 고루 섞어 고르되, 밤에는 켜진 불 곁이 먼저다
                    if (q.Act == LifeAct.Warm)
                    {
                        if (d2 > fireR * fireR || Better(night, q, fire, ref fires) == false) continue;
                        fire = q;
                    }
                    else if (q.Act == LifeAct.Sit)
                    {
                        if (d2 > seatR * seatR || Better(night, q, seat, ref seats) == false) continue;
                        seat = q;
                    }
                    else if (d2 <= deskR * deskR && Random.Range(0, ++desks) == 0) desk = q;
                }
                crate = PickCrate(center, wet);
                mate = PickMate();
                if (wet && !s.Covered && plan != null)
                    s.Roof = LifeSpots.Shelter(plan, me.x, me.z, Within(LifeAct.Shelter, night), s_LifeRng, out roof.x, out roof.z);
                s.Fire = fire != null; s.LitFire = fire != null && fire.Lit;
                s.Seat = seat != null; s.FireSeat = seat != null && seat.Lit;
                s.Desk = desk != null; s.Crate = crate != null; s.Mate = mate != null;
            }
            var act = EnemyLife.Choose(s, Random.value);
            m_ActFor = EnemyLife.Duration(act, night, Random.value);
            m_LastAct = act;
            switch (act)
            {
                case LifeAct.Look:
                    Begin(act, me, transform.eulerAngles.y);
                    m_Step = LifeStep.Do;
                    m_ActUntil = Time.time + m_ActFor;
                    m_NextGaze = 0f;
                    return true;
                case LifeAct.Warm: return GoTo(fire);
                case LifeAct.Sit: return GoTo(seat);
                case LifeAct.Work: return GoTo(desk);
                case LifeAct.Shelter: return Head(act, new Vector3(roof.x, me.y, roof.z), Random.Range(0f, 360f), 1f);
                case LifeAct.Check: return GoToCrate(crate);
                case LifeAct.Talk: return GoToMate(mate);
            }
            return false; // 걷기는 예전 순찰이 한다
        }

        float Within(LifeAct act, bool night) => Leader != null && !Leader.IsDead ? 8f : EnemyLife.Reach(Kind, act, night);

        static bool Better(bool night, LifeSpot q, LifeSpot now, ref int seen)
        {
            if (night && now != null && q.Lit != now.Lit)
            {
                if (!q.Lit) return false;
                seen = 1;
                return true;
            }
            return Random.Range(0, ++seen) == 0;
        }

        LootContainer PickCrate(Vector3 center, bool wet)
        {
            LootContainer best = null;
            int seen = 0;
            float r = Within(LifeAct.Check, false);
            foreach (var c in LootContainer.All)
            {
                if (c == null || c.RemoveWhenEmpty || c.Kind == ContainerKind.EnemyBody) continue;
                var d = c.transform.position - center;
                if (Mathf.Abs(d.y) > 1.5f || d.x * d.x + d.z * d.z > r * r) continue;
                if (wet && !CoveredAt(c.transform.position)) continue;
                if (Random.Range(0, ++seen) == 0) best = c;
            }
            return best;
        }

        /// <summary>곁에 한가한 동료 (서서 쉬고 있고, 이야기할 줄 아는).</summary>
        EnemyAI PickMate()
        {
            if (!EnemyLife.Knows(Kind, LifeAct.Talk)) return null;
            foreach (var a in All)
                if (a is EnemyAI e && e != this && !e.IsDead && e.Current == State.Patrol && e.m_Act == LifeAct.None && !e.Wary && !e.m_HasDestNow
                    && !e.TestHealPose && EnemyLife.Knows(e.Kind, LifeAct.Talk) && Vector3.Distance(e.transform.position, transform.position) < 9f) return e;
            return null;
        }

        bool m_HasDestNow => m_Agent.pathPending || (m_Agent.hasPath && m_Agent.remainingDistance > 1f);

        void Begin(LifeAct act, Vector3 pos, float yaw)
        {
            m_Act = act;
            m_Step = LifeStep.Go;
            m_ActPos = pos;
            m_ActShift = Vector3.zero;
            m_ActYaw = yaw;
            m_Spot = null;
            m_TalkWith = null;
        }

        /// <summary>그 자리까지 걸어갈 수 있으면 나선다. 길이 없거나 너무 돌아가면 false.</summary>
        bool Head(LifeAct act, Vector3 pos, float yaw, float slack)
        {
            m_NoGround = !NavMesh.SamplePosition(pos, out var hit, 1f, NavMesh.AllAreas) || FlatDist(hit.position, pos) > slack;
            if (m_NoGround || !m_Agent.isOnNavMesh) return false;
            s_Path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, s_Path) || s_Path.status != NavMeshPathStatus.PathComplete) return false;
            int n = s_Path.GetCornersNonAlloc(s_Corners);
            float len = 0f;
            for (int i = 1; i < n; i++) len += Vector3.Distance(s_Corners[i - 1], s_Corners[i]);
            if (len > 14f + FlatDist(transform.position, hit.position) * 2f) return false;
            Begin(act, hit.position, yaw);
            m_ActUntil = Time.time + 4f + len / 1.1f; // 가는 동안은 이때까지 닿아야 한다
            return SetDestination(hit.position) || Cancel();
        }

        /// <summary>바로 앞의 Head 가 설 땅이 없어 그만두었는지 (누구에게도 쓸 수 없는 자리).</summary>
        bool m_NoGround;

        bool Cancel() { DropLife(); return false; }

        bool GoTo(LifeSpot q)
        {
            if (!Head(q.Act, new Vector3(q.X, transform.position.y, q.Z), q.Yaw, 0.4f)) { if (m_NoGround) q.Bad = true; return false; }
            m_Spot = q;
            q.User = this;
            m_ActHeight = q.Height;
            m_ActReach = q.Reach;
            // 몸은 길 위에 서고, 앉을 때는 모형만 의자로 옮긴다
            if (q.Act == LifeAct.Sit) m_ActShift = new Vector3(q.AtX - m_ActPos.x, 0f, q.AtZ - m_ActPos.z);
            // 불은 쪼그려 쬐기도 하고 서서 쬐기도 한다
            if (q.Act == LifeAct.Warm && Random.value < 0.45f) m_ActHeight = 0.9f;
            return true;
        }

        bool GoToCrate(LootContainer c)
        {
            var size = LootContainer.BodySize(c.Kind);
            // 가까운 면부터 네 면을 본다
            var me = c.transform.InverseTransformPoint(transform.position);
            bool side = Mathf.Abs(me.x) > Mathf.Abs(me.z);
            for (int k = 0; k < 4; k++)
            {
                bool x = k < 2 ? side : !side;
                float sign = ((x ? me.x : me.z) >= 0f ? 1f : -1f) * (k % 2 == 0 ? 1f : -1f);
                var at = c.transform.TransformPoint(x ? new Vector3(sign * (size.x * 0.5f + LifeSpots.Stand), 0f, 0f) : new Vector3(0f, 0f, sign * (size.z * 0.5f + LifeSpots.Stand)));
                var to = c.transform.position - at;
                if (!Head(LifeAct.Check, at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0.25f)) continue;
                m_ActHeight = Mathf.Min(size.y, 0.68f); // 몸을 낮춰 들여다본다
                m_ActReach = LifeSpots.Stand;
                return true;
            }
            return false;
        }

        bool GoToMate(EnemyAI mate)
        {
            var off = transform.position - mate.transform.position;
            off.y = 0f;
            var dir = off.sqrMagnitude > 0.01f ? off.normalized : transform.forward;
            if (!Head(LifeAct.Talk, mate.transform.position + dir * 1.25f, Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg, 0.5f)) return false;
            m_TalkWith = mate;
            // 상대는 제자리에서 기다리며 다가오는 쪽을 본다
            mate.StopMoving();
            mate.Begin(LifeAct.Talk, mate.transform.position, mate.transform.eulerAngles.y);
            mate.m_Step = LifeStep.Do;
            mate.m_TalkWith = this;
            mate.m_LastAct = LifeAct.Talk;
            mate.m_ActUntil = m_ActUntil + 3f + m_ActFor;
            return true;
        }

        // ── 확인용 장면 ─────────────────────────────

        LifeAct m_TestWish;
        LifeSpot m_TestSpot;

        bool TestStart()
        {
            m_ActFor = 180f;
            bool ok = m_TestWish == LifeAct.Check ? PickCrate(transform.position, false) is LootContainer c && GoToCrate(c)
                : m_TestWish == LifeAct.Talk ? PickMate() is EnemyAI mate && GoToMate(mate)
                : m_TestSpot != null && GoTo(m_TestSpot);
            if (ok) m_TestWish = LifeAct.None;
            else m_WaitUntil = Time.time + 0.5f;
            return true;
        }

        static EnemyAI TestSpawn(Vector3 at, EnemyAI leader = null)
        {
            var e = Spawn(RaidWorld.Current.transform, at, new System.Random(), EnemyKind.Soldier);
            if (e == null) return null;
            e.Leader = leader;
            e.m_WaitUntil = 0f;
            RaidWorld.Current.Enemies.Add(e);
            return e;
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): 적의 생활 장면을 만든다. 모든 적이 주인공을 못 알아보게 하고 머리 위에 하는 일을 적는다.
        /// 앉기·불·책상·상자는 가장 가까운 그 자리로 주인공을 옮겨 병사를 보내고(돌려주는 값이 주인공이 설 곳), 이야기는 둘, 평소는 셋을
        /// 곁에 세운다. 소리는 셋을 세워 발소리를 들려주고, 시체는 셋의 눈앞에서 넷째를 쓰러뜨린다.
        /// </summary>
        public static Vector3? TestScene(string what)
        {
            TestFacing = 0f;
            var player = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
            if (player == null) return null;
            TestCalm = ShowTacticLabels = player.TestInvulnerable = true;
            var me = player.transform.position;
            Vector3 stand = me;
            var wish = what == "앉기" ? LifeAct.Sit : what == "불" ? LifeAct.Warm : what == "책상" ? LifeAct.Work : LifeAct.None;
            if (wish != LifeAct.None)
            {
                // 가까운 자리부터, 걸어 나올 빈터(병사와 주인공이 설 곳)가 있는 것
                var near = SpotsNow().FindAll(q => q.Act == wish && !q.Bad && !Taken(q));
                near.Sort((a, b) => FlatDist(new Vector3(a.X, 0f, a.Z), me).CompareTo(FlatDist(new Vector3(b.X, 0f, b.Z), me)));
                foreach (var q in near)
                {
                    var at = new Vector3(q.X, me.y, q.Z);
                    if (!NavMesh.SamplePosition(at, out var on, 1f, NavMesh.AllAreas) || FlatDist(on.position, at) > 0.4f) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        // 앉으면 앞에서, 나머지는 옆에서 본다
                        var dir = Quaternion.Euler(0f, q.Yaw + (wish == LifeAct.Sit ? 0f : 90f) + k * 45f, 0f) * Vector3.forward;
                        if (NavMesh.Raycast(on.position, on.position + dir * 3f, out _, NavMesh.AllAreas)) continue;
                        var e = TestSpawn(on.position + dir * 1.8f);
                        if (e == null) continue;
                        e.m_TestWish = wish;
                        e.m_TestSpot = q;
                        TestFacing = Quaternion.LookRotation(-dir).eulerAngles.y;
                        return on.position + dir * 3f;
                    }
                }
                return null;
            }
            if (what == "차림") { TestLineup(me); return stand; }
            if (what == "상자")
            {
                LootContainer best = null;
                float d = float.MaxValue;
                foreach (var c in LootContainer.All)
                {
                    if (c == null || c.RemoveWhenEmpty || c.Kind == ContainerKind.EnemyBody || Mathf.Abs(c.transform.position.y - me.y) > 1f) continue;
                    float f = FlatDist(c.transform.position, me);
                    if (f < d) { d = f; best = c; }
                }
                if (best == null) return null;
                var e = TestSpawn(best.transform.position + best.transform.forward * 1.6f);
                if (e != null) e.m_TestWish = LifeAct.Check;
                TestFacing = best.transform.eulerAngles.y + 180f;
                return best.transform.position + best.transform.forward * 3f;
            }
            var fwd = Vector3.forward;
            var first = TestSpawn(me + fwd * 3f);
            if (first == null) return null;
            var second = TestSpawn(me + fwd * 3f + Vector3.right * 3f, first);
            if (what == "이야기") { first.m_TestWish = LifeAct.Talk; if (second != null) second.m_WaitUntil = Time.time + 8f; return stand; }
            TestSpawn(me + fwd * 3f - Vector3.right * 3f, first);
            if (what == "소리") Noise.Emit(me + fwd * 11f, 14f, player);
            else if (what == "시체")
            {
                var body = TestSpawn(me + fwd * 7f);
                if (body != null) body.TakeHit(Dollcov.Core.Health.BodyPartType.Head, 9999f, 1f, null, body.ChestPosition, fwd);
                foreach (var a in All) if (a is EnemyAI e && !e.IsDead && FlatDist(e.transform.position, me) < 8f) e.transform.rotation = Quaternion.LookRotation(fwd);
            }
            return stand;
        }

        /// <summary>방금 만든 장면이 화면 위쪽에 오는 카메라 방향 (도).</summary>
        public static float TestFacing { get; private set; }

        // ── 하기 ─────────────────────────────

        float m_NextGaze;

        /// <summary>순찰 중에 하는 일. 하는 일이 없으면 false.</summary>
        bool UpdateLife(float dt)
        {
            if (m_Act == LifeAct.None) return false;
            if (Leader != null && !Leader.IsDead && (Leader.Current == State.Combat || FlatDist(Leader.transform.position, transform.position) > Leash))
            {
                bool follow = Leader.Current != State.Combat;
                DropLife();
                if (!follow || m_RestW <= 0f) return false;
                // 앉은 자세 그대로 미끄러지지 않게, 일어선 다음에 따라간다
                StopMoving();
                m_WaitUntil = Time.time + m_RestW / StandRate;
                return true;
            }
            if (m_Act == LifeAct.Talk && (m_TalkWith == null || m_TalkWith.IsDead || m_TalkWith.m_Act != LifeAct.Talk || m_TalkWith.m_TalkWith != this)) { EndLife(); return true; }
            switch (m_Step)
            {
                case LifeStep.Go:
                    // 막혀서 멈췄거나(CheckStuck 이 길을 버린다) 너무 오래 걸리면 그만둔다
                    if (!m_HasDest || Time.time > m_ActUntil) { if (m_Spot != null) m_Spot.Bad = true; EndLife(); return true; }
                    if (!Arrived) return true;
                    StopMoving();
                    m_Step = LifeStep.Settle;
                    m_ActUntil = Time.time + 2.2f;
                    return true;
                case LifeStep.Settle:
                {
                    var d = m_ActPos - transform.position;
                    d.y = 0f;
                    float far = d.magnitude;
                    if (m_Act == LifeAct.Shelter) far = 0f; // 지붕 밑이면 어디든 된다
                    if (far > 0.05f)
                    {
                        float v = Mathf.Min(1f, far / Mathf.Max(dt, 0.001f));
                        m_Slide = d / far * v;
                        m_Agent.Move(m_Slide * dt);
                    }
                    var want = Quaternion.Euler(0f, m_ActYaw, 0f);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, dt * 220f);
                    bool there = far <= 0.06f && Quaternion.Angle(transform.rotation, want) < 3f;
                    if (!there && Time.time < m_ActUntil) return true;
                    // 누가 막고 서 있거나 자리가 어긋나면 허공에 앉지 않게 그만둔다
                    if (far > (m_Act == LifeAct.Sit ? 0.15f : 0.4f)) { EndLife(); return true; }
                    if (m_Act != LifeAct.Shelter) transform.rotation = want;
                    m_Step = LifeStep.Do;
                    m_ActUntil = Time.time + m_ActFor;
                    m_NextGaze = Time.time + Random.Range(1f, 3f);
                    m_LookAt = transform.position + transform.forward * 5f; // 첫 눈길이 예전에 보던 자리로 돌아가지 않게
                    if (m_Act == LifeAct.Talk) m_TalkWith.m_ActUntil = m_ActUntil;
                    if (m_Act == LifeAct.Sit || m_Act == LifeAct.Warm || m_Act == LifeAct.Work || m_Act == LifeAct.Check) StartRest(m_Act == LifeAct.Sit, m_ActHeight, m_ActReach, m_ActShift);
                    return true;
                }
            }
            if (Time.time > m_ActUntil) { EndLife(); return true; }
            switch (m_Act)
            {
                case LifeAct.Look:
                case LifeAct.Shelter:
                    if (Time.time >= m_NextGaze)
                    {
                        m_NextGaze = Time.time + (Wary ? Random.Range(0.9f, 1.9f) : Random.Range(1.8f, 4.5f));
                        m_LookAt = transform.position + Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * transform.forward * 5f;
                    }
                    FaceToward(m_LookAt, dt, Wary ? 200f : 100f);
                    break;
                case LifeAct.Talk:
                    if (FlatDist(m_TalkWith.transform.position, transform.position) < 5f) FaceToward(m_TalkWith.transform.position, dt, 160f);
                    break;
                default:
                    // 다른 이에게 밀려 자리를 벗어났으면 일어난다
                    if (FlatDist(transform.position, m_ActPos) > 0.5f) EndLife();
                    break;
            }
            return true;
        }

        /// <summary>하던 일을 마치고 잠깐 서 있는다 (일어서는 동안 걷지 않게).</summary>
        void EndLife()
        {
            DropLife();
            StopMoving();
            m_WaitUntil = Time.time + Random.Range(1f, 2.5f);
        }

        /// <summary>하던 일을 곧바로 놓는다. 가던 길은 건드리지 않는다 (새 상태가 이미 정했을 수 있다).</summary>
        void DropLife()
        {
            if (m_Spot != null && ReferenceEquals(m_Spot.User, this)) m_Spot.User = null;
            m_Spot = null;
            m_TalkWith = null;
            m_Act = LifeAct.None;
        }

        void StartRest(bool sit, float height, float reach, Vector3 shift)
        {
            m_RestSit = sit;
            m_RestHeight = height;
            m_RestReach = reach;
            m_RestShift = shift;
            if (!sit) return;
            // 앉은 의자: 총알이 의자의 네모난 충돌체에 먼저 막히지 않게 알아 둔다
            var at = transform.position + shift + Vector3.up * (height * 0.5f);
            int n = Physics.OverlapSphereNonAlloc(at, 0.05f, s_Cols, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            SitsOn = n > 0 ? s_Cols[0] : null;
        }

        /// <summary>평소에 일어서는 빠르기 (1초에 줄어드는 몫).</summary>
        const float StandRate = 1.9f;

        /// <summary>앉고 일어서고 손을 대는 자세를 서서히 잇는다. 싸움이 나거나 수류탄을 피할 때는 0.2초 만에 일어선다.</summary>
        void UpdateRestPose(float dt)
        {
            bool doing = Current == State.Patrol && m_Step == LifeStep.Do;
            bool on = (doing && (m_Act == LifeAct.Sit || m_Act == LifeAct.Warm || m_Act == LifeAct.Work || m_Act == LifeAct.Check))
                || (Current == State.Investigate && Time.time < m_KneelUntil);
            if (on || m_RestW > 0f)
            {
                m_RestW = Mathf.MoveTowards(m_RestW, on ? 1f : 0f, dt * (on ? 1.5f : Current == State.Patrol && m_DodgeUntil <= 0f ? StandRate : 5f));
                if (m_RestSit)
                {
                    Visual.SetSitting(m_RestW, m_RestHeight, m_RestReach, Mathf.Sin(Time.time * 0.23f + m_RestHeight * 40f + m_Home.x) * 40f);
                    Visual.SetRestShift(transform.InverseTransformDirection(m_RestShift) * Mathf.SmoothStep(0f, 1f, m_RestW));
                    if (m_RestW <= 0f) SitsOn = null;
                }
                else
                {
                    Visual.SetWorking(m_RestW, m_RestHeight, m_RestReach);
                    if (!on) Visual.SetCrouch(m_Crouched); // SetWorking 이 바꾼 웅크리기를 되돌린다
                }
            }
            bool talk = doing && m_Act == LifeAct.Talk && m_TalkWith != null && m_TalkWith.m_Step == LifeStep.Do;
            if (!talk && m_TalkWeight <= 0f) return;
            m_TalkWeight = Mathf.MoveTowards(m_TalkWeight, talk ? 1f : 0f, dt * (Current == State.Patrol ? 2f : 6f));
            // 몇 초씩 번갈아 말한다
            bool first = m_TalkWith == null || GetInstanceID() < m_TalkWith.GetInstanceID();
            Visual.SetTalking(m_TalkWeight, Mathf.Clamp01(Mathf.Sin(Time.time * 0.8f) * (first ? 2.5f : -2.5f)));
        }

        // ── 수상할 때 ─────────────────────────────

        static readonly float[] s_HearDist = new float[16];
        static readonly bool[] s_HearFit = new bool[16];
        static readonly EnemyAI[] s_Hearers = new EnemyAI[16];

        /// <summary>작은 소리를 함께 들은 분대 가운데 보러 갈 이. 혼자면 자신.</summary>
        EnemyAI PickScout(Vector3 noise, float radius)
        {
            int n = 0, already = -1;
            foreach (var a in All)
            {
                if (n >= s_Hearers.Length) break;
                if (!(a is EnemyAI e) || e.IsDead || e.Root != Root || e.Current == State.Combat || e.TestHealPose) continue;
                float d = Vector3.Distance(noise, e.transform.position);
                if (e != this && (d > radius || FlatDist(e.transform.position, transform.position) > 30f)) continue;
                if (e != this && (e.Current == State.Investigate || e.Current == State.Search)) already = n;
                s_Hearers[n] = e;
                s_HearDist[n] = d;
                s_HearFit[n++] = e.Kind != EnemyKind.Sniper && !e.IsBoss && !e.Blind;
            }
            int i = EnemyLife.Scout(s_HearDist, s_HearFit, n, already);
            return i < 0 ? this : s_Hearers[i];
        }

        /// <summary>작은 소리: 남이 보러 가면 자리를 지키며 그쪽을 겨눈다. 내가 갈 차례면 false.</summary>
        bool GuardInstead(Vector3 noise, Vector3 guess, float radius)
        {
            if (EnemyLife.AllGo(radius) || (Current != State.Patrol && Current != State.Guard)) return false;
            var scout = PickScout(noise, radius);
            if (scout == this) return false;
            EnterGuard(guess, scout);
            return true;
        }

        void EnterGuard(Vector3 look, EnemyAI scout)
        {
            if (IsDead || Current == State.Combat) return;
            if (Current != State.Guard) { m_GuardSince = Time.time; StopMoving(); }
            Current = State.Guard;
            m_Scout = scout;
            m_LookAt = m_LastKnown = look;
            m_WantCrouch = false;
            m_StateUntil = Time.time + EnemyLife.GuardTime(Random.value);
        }

        void UpdateGuard(float dt)
        {
            if (Leader != null && !Leader.IsDead && Leader.Current == State.Combat) { Investigate(Leader.m_LastKnown + Random.insideUnitSphere * 3f); return; }
            // 소리 난 쪽을 가운데 두고 좌우를 훑는다
            var to = m_LookAt - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f) to = transform.forward;
            FaceToward(transform.position + Quaternion.Euler(0f, Mathf.Sin((Time.time - m_GuardSince) * 1.1f) * 32f, 0f) * to, dt, 240f);
            if (Time.time < m_StateUntil) return;
            bool lost = !ReferenceEquals(m_Scout, null) && (m_Scout == null || m_Scout.IsDead);
            if (lost)
            {
                // 보러 간 동료가 돌아오지 않는다: 남은 이 가운데 하나가 다시 간다
                var next = PickScout(m_LastKnown, 999f);
                if (next != this)
                {
                    if (next.Current == State.Patrol || next.Current == State.Guard) next.Investigate(m_LastKnown, 0f, false);
                    m_Scout = next;
                    m_StateUntil = Time.time + 3f;
                    return;
                }
                m_Scout = null;
                Investigate(m_LastKnown, 0f, false);
                return;
            }
            bool still = m_Scout != null && (m_Scout.Current == State.Investigate || m_Scout.Current == State.Search || m_Scout.Current == State.Combat);
            if (still && Time.time - m_GuardSince < EnemyLife.GuardMost) return;
            m_Scout = null;
            CalmDown();
        }

        /// <summary>찾기를 그만두고 제자리로 돌아간다. 한동안은 쉬지 않고 경계한다.</summary>
        void CalmDown()
        {
            m_WaryUntil = Time.time + EnemyLife.WaryTime(Random.value);
            EnterPatrol();
            SetDestination(m_Home);
        }

        // ── 쓰러진 동료 ─────────────────────────────

        bool Knows(Actor body) => m_KnownBodies != null && m_KnownBodies.Contains(body);
        void Know(Actor body) { if (!Knows(body)) (m_KnownBodies ??= new List<Actor>()).Add(body); }

        /// <summary>순찰하거나 지키다가 쓰러진 동료를 보면 놀라 살피러 가고, 곁의 동료는 바깥을 지킨다.</summary>
        void LookForBodies()
        {
            if (Time.time < m_NextBodyLook) return;
            m_NextBodyLook = Time.time + Random.Range(0.4f, 0.6f);
            if (Blind || (Current != State.Patrol && Current != State.Guard)) return;
            var world = RaidWorld.Current;
            float range = EnemyLife.BodySight(world != null ? WeatherRules.Sight(world.Weather) : 1f, world != null && world.IsNight);
            foreach (var a in All)
            {
                if (!(a is EnemyAI b) || !b.IsDead || b == this || Knows(b)) continue;
                var to = b.transform.position - transform.position;
                to.y = 0f;
                float d = to.magnitude;
                if (d > range || (d > 2.5f && Vector3.Angle(transform.forward, to) > 65f)) continue;
                var chest = b.transform.position + Vector3.up * 0.45f;
                if (SmokeCloud.Blocks(EyePosition, chest) || !Ballistics.ClearLine(EyePosition, chest)) continue; // 연막 너머도 보이지 않는다
                FindBody(b, d > 0.1f ? to / d : transform.forward);
                return;
            }
        }

        void FindBody(EnemyAI body, Vector3 dir)
        {
            Know(body);
            var at = body.transform.position;
            foreach (var a in All)
            {
                if (!(a is EnemyAI e) || e == this || e.IsDead || e.Knows(body) || Vector3.Distance(e.transform.position, transform.position) > 18f) continue;
                if (e.Current != State.Patrol && e.Current != State.Guard) continue;
                e.Know(body);
                // 저마다 쓰러진 자리의 바깥쪽을 본다
                var away = e.transform.position - at;
                away.y = 0f;
                e.EnterGuard(e.transform.position + (away.sqrMagnitude > 0.25f ? away.normalized : e.transform.forward) * 8f, this);
            }
            Visual.Flinch(dir, 0.3f); // 흠칫 물러선다
            if (Kind == EnemyKind.Sniper) { EnterGuard(at, null); return; }
            Investigate(at, EnemyLife.Startle(Random.value), true);
            m_BodyCheck = Kind != EnemyKind.Rusher && Kind != EnemyKind.Bomber;
        }

        /// <summary>쓰러진 동료 곁에 이르면 몸을 낮춰 살핀다. 살피는 동안 true.</summary>
        bool CheckBody(float dt)
        {
            if (!m_BodyCheck) return false;
            if (m_KneelUntil <= 0f)
            {
                if (FlatDist(transform.position, m_LastKnown) > 1f && !Arrived) return false;
                StopMoving();
                m_KneelUntil = Time.time + EnemyLife.BodyCheck(Random.value);
                m_StateUntil = Mathf.Max(m_StateUntil, m_KneelUntil + 1f);
                if (m_RestW <= 0f) StartRest(false, 0.3f, 0.35f, Vector3.zero);
            }
            FaceToward(m_LastKnown, dt, 200f);
            if (Time.time < m_KneelUntil) return true;
            StopBodyCheck();
            EnterSearch(); // 그 둘레를 살핀다
            return true;
        }

        void StopBodyCheck() { m_BodyCheck = false; m_KneelUntil = 0f; }

        /// <summary>쓰러지는 순간 함께 싸우거나 찾고 있던 동료는 이미 안다 (나중에 새삼 놀라지 않게).</summary>
        void TellMatesOfDeath()
        {
            foreach (var a in All)
                if (a is EnemyAI e && e != this && !e.IsDead && e.Current != State.Patrol && e.Current != State.Guard
                    && Vector3.Distance(e.transform.position, transform.position) < 30f) e.Know(this);
        }
    }
}
