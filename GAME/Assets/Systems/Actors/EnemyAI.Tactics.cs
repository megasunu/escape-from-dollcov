using Dollcov.Core.Enemies;
using Dollcov.Core.Health;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    /// <summary>
    /// 교전 중 행동: 엄폐 자리 찾기, 엄폐물 뒤에서 숨었다 쏘기, 숨어서 재장전, 다치면 물러나 치료, 분대 옆돌기,
    /// 상대를 놓치면 마지막 자리 확인. 무엇을 할지는 <see cref="EnemyTactics.Choose"/> 가 정한다.
    /// </summary>
    public partial class EnemyAI
    {
        /// <summary>개발용 (화면 찍기 도구): 적 머리 위에 지금 행동을 글자로 보여 준다.</summary>
        public static bool ShowTacticLabels;

        // 엄폐 자리 찾기는 무거우므로 한 프레임에 이만큼만 (모든 적 합쳐서)
        const int CoverSearchesPerFrame = 2;
        const float CoverSearchRadius = 12f;
        const int MaxCoverCandidates = 12;
        static readonly Collider[] s_Cols = new Collider[48];
        static int s_SearchFrame = -1, s_SearchesThisFrame;
        static NavMeshPath s_Path;

        Tactic m_Tactic;
        float m_NextTactic;
        float m_CombatSince;
        // 엄폐
        bool m_HasCover;
        Vector3 m_CoverPos;
        bool m_HasPeek;
        Vector3 m_PeekPos;
        /// <summary>낮은 엄폐 (웅크리면 숨고 일어서면 쏠 수 있다).</summary>
        bool m_CoverLow;
        bool m_CoverCanFire;
        float m_NextCoverSearch;
        float m_NextCoverCheck;
        bool m_Peeking;
        float m_PhaseUntil;
        /// <summary>마지막으로 닿은 자리 (닿은 뒤 조금 밀려나도 다시 걸어가지 않게, 제자리 떨림 방지).</summary>
        Vector3 m_ReachedSpot;
        bool m_HasReached;
        // 옆돌기
        int m_FlankSide;
        bool m_FlankDone;
        float m_FlankUntil;
        Vector3 m_FlankPos;
        // 후퇴·치료
        int m_Meds;
        float m_HealUntil;
        float m_LastHurt = -99f;
        float m_RetreatTotal;
        // 놓친 상대 찾기
        bool m_Hunting;
        float m_Lost;
        float m_LastHeard = -99f;
        bool m_SearchFirst, m_SearchMove;
        // 이동·자세
        Vector3 m_Dest;
        bool m_HasDest;
        float m_StuckTime;
        bool m_WantCrouch, m_Crouched;
        Vector3 m_LookAt;
        float m_MoveAfter;
        float m_DodgeUntil;

        public override Vector3 EyePosition => transform.position + Vector3.up * (m_Crouched ? 1.0f : 1.47f);
        public override Vector3 ChestPosition => transform.position + Vector3.up * (m_Crouched ? 0.78f : 1.1f);

        void SetCrouched(bool on)
        {
            if (on == m_Crouched) return;
            m_Crouched = on;
            Visual.SetCrouch(on);
        }

        float HealthFrac => Health.TotalMax > 0f ? Health.Total / Health.TotalMax : 1f;
        float AmmoFrac => m_Gun == null || m_Gun.Stats.MagazineSize <= 0 ? 1f : m_Gun.Item.LoadedAmmo / (float)m_Gun.Stats.MagazineSize;
        bool InCover => m_HasCover && (FlatDist(transform.position, m_CoverPos) < 1.1f || (m_HasPeek && FlatDist(transform.position, m_PeekPos) < 1.1f));
        /// <summary>일부러 숨어 있는 중 (이때는 상대가 안 보여도 놓쳤다고 보지 않는다).</summary>
        bool DeliberatelyHidden => m_Tactic == Tactic.Reload || m_Tactic == Tactic.Retreat || m_Tactic == Tactic.Heal
            || (m_Tactic == Tactic.Cover && InCover && !m_Peeking);

        static float FlatDist(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        /// <summary>머리 위에 보일 지금 행동 (개발용).</summary>
        public string TacticLabel
        {
            get
            {
                switch (Current)
                {
                    case State.Patrol: return "순찰";
                    case State.Investigate: return Time.time < m_MoveAfter ? "귀 기울임" : "살피러 감";
                    case State.Search: return "수색";
                }
                if (Kind == EnemyKind.Rusher || Kind == EnemyKind.Bomber) return "돌진";
                if (Kind == EnemyKind.Sniper) return "저격";
                if (m_Hunting) return "마지막 자리 확인";
                switch (m_Tactic)
                {
                    case Tactic.Cover: return !InCover ? "엄폐로 이동" : m_Peeking ? "엄폐 사격" : "엄폐";
                    case Tactic.Reload: return "숨어서 재장전";
                    case Tactic.Retreat: return "후퇴";
                    case Tactic.Heal: return "치료";
                    case Tactic.Flank: return m_FlankSide < 0 ? "왼쪽으로 돌기" : "오른쪽으로 돌기";
                }
                return "교전";
            }
        }

        /// <summary>개발용 (화면 찍기 도구): 방금 크게 다친 상태로 만든다 (후퇴·치료 확인용).</summary>
        public void TestWound()
        {
            foreach (var part in Health.Parts) part.Current = Mathf.Min(part.Current, part.Max * 0.25f);
            m_LastHurt = Time.time;
            if (m_Meds == 0) m_Meds = 1;
        }

        void ResetTactics()
        {
            m_Tactic = Tactic.Fight;
            m_NextTactic = Time.time + 0.2f;
            m_CombatSince = Time.time;
            m_FlankSide = 0;
            m_FlankDone = false;
            m_Hunting = false;
            m_Lost = 0f;
            m_RetreatTotal = 0f;
            m_WantCrouch = false;
            ReleaseCover();
        }

        void ReleaseCover()
        {
            m_HasCover = false;
            m_HasPeek = false;
            m_Peeking = false;
            m_HasReached = false;
        }

        void OnHurtInCombat()
        {
            if (m_Tactic == Tactic.Heal) m_HealUntil = 0f; // 치료가 끊긴다
            // 숨어 있는데 맞았으면 그 엄폐는 소용이 없다
            if (m_HasCover && InCover && !m_Peeking) { ReleaseCover(); m_NextCoverSearch = 0f; }
            m_Hunting = false;
            m_Lost = 0f;
            m_NextTactic = 0f;
        }

        /// <summary>길이 막혀 한자리에서 움직이지 못하면 지금 계획을 버린다 (벽에 끼어 떠는 일 방지).</summary>
        void CheckStuck(float dt, float speed)
        {
            if (!m_Agent.isOnNavMesh) return;
            bool moving = m_Agent.hasPath && !m_Agent.pathPending && !m_Agent.isStopped;
            if (moving && m_Agent.pathStatus == NavMeshPathStatus.PathInvalid) m_StuckTime = 99f;
            else if (moving && m_Agent.remainingDistance > 0.9f && speed < 0.15f) m_StuckTime += dt;
            else m_StuckTime = 0f;
            if (m_StuckTime < 1.2f) return;
            m_StuckTime = 0f;
            StopMoving();
            switch (Current)
            {
                case State.Combat:
                    ReleaseCover();
                    m_NextCoverSearch = Time.time + 1.5f;
                    if (m_Tactic == Tactic.Flank) m_FlankDone = true;
                    m_NextTactic = 0f;
                    m_NextStrafe = 0f;
                    if (m_Hunting) { m_Hunting = false; EnterSearch(); }
                    break;
                case State.Investigate:
                    EnterSearch();
                    break;
                default:
                    m_WaitUntil = Time.time + 0.5f;
                    m_SearchMove = false;
                    break;
            }
        }

        // ── 교전 ─────────────────────────────

        void UpdateTactics(float dt)
        {
            float now = Time.time;
            float dist = Vector3.Distance(transform.position, m_Target.transform.position);
            if (m_TargetVisible)
            {
                m_Lost = 0f;
                if (m_Hunting) { m_Hunting = false; m_NextTactic = 0f; }
            }
            else if (!DeliberatelyHidden) m_Lost += dt;
            if (m_Tactic == Tactic.Retreat) m_RetreatTotal += dt;

            if (now < m_DodgeUntil) { m_WantCrouch = false; return; } // 수류탄을 피하는 중

            if (m_Hunting)
            {
                UpdateHunt(dt);
                ThrowAtHidden();
                return;
            }

            if (now >= m_NextTactic) ChooseTactic(dist);
            if (m_HasCover && now >= m_NextCoverCheck)
            {
                // 상대가 움직여 엄폐가 더는 가려 주지 않으면 버린다
                m_NextCoverCheck = now + 0.6f;
                if (Ballistics.ClearLine(ThreatPoint, m_CoverPos + Vector3.up * 0.95f))
                {
                    ReleaseCover();
                    m_NextTactic = 0f;
                    m_NextCoverSearch = Mathf.Min(m_NextCoverSearch, now + 0.3f);
                }
            }

            switch (m_Tactic)
            {
                case Tactic.Flank: UpdateFlank(dt, dist); break;
                case Tactic.Fight: UpdateFight(dt, dist); break;
                default: UpdateCoverTactic(dt, dist); break;
            }

            if (!m_TargetVisible)
            {
                ThrowAtHidden();
                // 엄폐 뒤에서 기다려도 안 나타나면 마지막으로 본 자리를 확인하러 간다
                float patience = m_Tactic == Tactic.Cover ? 3.2f : 1.6f;
                if (m_Tactic != Tactic.Flank && !DeliberatelyHidden && m_Lost > patience) StartHunt();
                if (now - m_LastSeen > 30f && now - m_LastHeard > 10f) { EnterSearch(); return; }
                if (!m_Gun.IsReloading && AmmoFrac < 0.5f && m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
            }
        }

        Vector3 ThreatPoint => m_TargetVisible && m_Target != null ? m_Target.ChestPosition : m_LastKnown + Vector3.up * 1.15f;

        void ChooseTactic(float dist)
        {
            float now = Time.time;
            m_NextTactic = now + Random.Range(0.4f, 0.7f);
            float hp = HealthFrac;
            float ammo = AmmoFrac;
            bool reloading = m_Gun.IsReloading;

            // 분대 안에서 옆으로 돌 차례인지 (교전 초반에만 정한다)
            if (!m_FlankDone && m_FlankSide == 0 && now - m_CombatSince < 5f && dist > 8f
                && (Kind == EnemyKind.Soldier || Kind == EnemyKind.Elite))
                m_FlankSide = SquadFlankSide();
            bool flanker = m_FlankSide != 0 && !m_FlankDone && hp >= EnemyTactics.CautiousHealth;

            bool needHide = hp < EnemyTactics.CautiousHealth || reloading || ammo <= 0f;
            if (!flanker && now >= m_NextCoverSearch && (!m_HasCover || (!needHide && !m_CoverCanFire)) && CoverBudget())
                FindCover(needHide);

            var input = new TacticInput
            {
                Health = hp,
                Ammo = ammo,
                Reloading = reloading,
                CoverNear = m_HasCover,
                InCover = InCover,
                TargetVisible = m_TargetVisible,
                Meds = m_Meds,
                SinceHurt = now - m_LastHurt,
                Flanker = flanker,
                RetreatedFor = m_RetreatTotal,
            };
            var t = EnemyTactics.Choose(input);
            // 숨기만 할 수 있는 엄폐로는 싸울 수 없다
            if (t == Tactic.Cover && !m_CoverCanFire) t = Tactic.Fight;
            if (t != m_Tactic) EnterTactic(t);
        }

        void EnterTactic(Tactic t)
        {
            m_Tactic = t;
            switch (t)
            {
                case Tactic.Reload:
                    if (!m_Gun.IsReloading && AmmoFrac < 1f && m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
                    break;
                case Tactic.Heal:
                    m_HealUntil = Time.time + EnemyTactics.HealTime;
                    break;
                case Tactic.Flank:
                    ReleaseCover();
                    if (!PickFlankPoint()) { m_FlankDone = true; m_Tactic = Tactic.Fight; }
                    else m_FlankUntil = Time.time + 9f;
                    break;
                case Tactic.Fight:
                    ReleaseCover();
                    break;
                case Tactic.Cover:
                    m_Peeking = false;
                    m_PhaseUntil = Time.time + Random.Range(0.3f, 0.9f);
                    break;
            }
        }

        /// <summary>같은 상대와 싸우는 가까운 동료 사이에서 내 차례를 보고 옆돌기 방향을 정한다.</summary>
        int SquadFlankSide()
        {
            int count = 0, rank = 0;
            Vector3 t = m_Target.transform.position;
            float mine = (transform.position - t).sqrMagnitude;
            foreach (var a in All)
            {
                if (!(a is EnemyAI e) || e.IsDead || e.Current != State.Combat || e.m_Target != m_Target) continue;
                if (e.Kind != EnemyKind.Soldier && e.Kind != EnemyKind.Elite && e.Kind != EnemyKind.Boss) continue;
                if ((e.transform.position - transform.position).sqrMagnitude > 30f * 30f) continue;
                count++;
                if (e == this) continue;
                float d = (e.transform.position - t).sqrMagnitude;
                if (d < mine || (d == mine && e.GetInstanceID() < GetInstanceID())) rank++;
            }
            return EnemyTactics.FlankSide(rank, count);
        }

        bool PickFlankPoint()
        {
            Vector3 t = m_LastKnown;
            Vector3 d = transform.position - t;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = -transform.forward;
            float r = Mathf.Clamp(d.magnitude, 9f, 16f);
            d.Normalize();
            if (s_Path == null) s_Path = new NavMeshPath();
            foreach (float ang in new[] { 80f, 60f, 100f })
            {
                Vector3 p = t + Quaternion.Euler(0, m_FlankSide * ang, 0) * d * r;
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) continue;
                if (!m_Agent.CalculatePath(hit.position, s_Path) || s_Path.status != NavMeshPathStatus.PathComplete) continue;
                m_FlankPos = hit.position;
                return true;
            }
            return false;
        }

        static bool CoverBudget()
        {
            if (Time.frameCount != s_SearchFrame) { s_SearchFrame = Time.frameCount; s_SearchesThisFrame = 0; }
            if (s_SearchesThisFrame >= CoverSearchesPerFrame) return false;
            s_SearchesThisFrame++;
            return true;
        }

        static Vector3 ClosestOn(Collider c, Vector3 p)
        {
            if (c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mc && mc.convex)) return c.ClosestPoint(p);
            return c.bounds.ClosestPoint(p);
        }

        /// <summary>
        /// 둘레의 부딪힘 상자(벽·차·상자·바위 등) 뒤에서 상대에게 가려지는 자리를 찾는다.
        /// 웅크리면 가려지는 자리만 쓰고, 일어서도 가려지면 옆으로 한 걸음 나가 쏠 자리도 찾는다.
        /// </summary>
        void FindCover(bool wantHide)
        {
            float now = Time.time;
            Vector3 me = transform.position;
            Vector3 threat = ThreatPoint;
            float preferred = Mathf.Clamp(m_Gun.Stats.Range * 0.4f, 7f, 22f);
            int n = Physics.OverlapSphereNonAlloc(me + Vector3.up, CoverSearchRadius, s_Cols, Layers.ShotMask, QueryTriggerInteraction.Ignore);

            float bestScore = float.MaxValue;
            Vector3 bestPos = default, bestPeek = default;
            bool bestHasPeek = false, bestLow = false, bestFire = false;
            int tried = 0;
            for (int i = 0; i < n && tried < MaxCoverCandidates; i++)
            {
                var col = s_Cols[i];
                if (col == null || col.isTrigger) continue;
                var b = col.bounds;
                // 바닥·지붕·너무 큰 것(땅)은 빼고, 웅크린 몸을 가릴 만큼 높은 것만
                if (b.max.y - me.y < 0.95f || b.min.y - me.y > 0.5f) continue;
                float ext = Mathf.Max(b.extents.x, b.extents.z);
                if (ext > 30f || ext < 0.3f) continue; // 땅, 그리고 몸보다 가는 기둥은 엄폐가 아니다
                bool big = ext > 2.5f;
                Vector3 anchor = big ? ClosestOn(col, me + Vector3.up * 0.6f) : b.center;
                Vector3 away = anchor - threat;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) continue;
                away.Normalize();
                var perp = new Vector3(-away.z, 0f, away.x);
                int variants = big ? 3 : 1;
                for (int v = 0; v < variants && tried < MaxCoverCandidates; v++)
                {
                    tried++;
                    float lateral = v == 0 ? 0f : v == 1 ? -1.8f : 1.8f;
                    Vector3 probe = anchor + perp * lateral + away * (Mathf.Min(ext, 2.5f) + 2f);
                    probe.y = Mathf.Clamp(b.center.y, b.min.y + 0.1f, me.y + 0.9f);
                    Vector3 cp = ClosestOn(col, probe);
                    Vector3 cand = new Vector3(cp.x, me.y, cp.z) + away * 0.7f;
                    if (!NavMesh.SamplePosition(cand, out var hit, 1f, NavMesh.AllAreas)) continue;
                    Vector3 p = hit.position;
                    if (FlatDist(p, cand) > 0.6f || Mathf.Abs(p.y - me.y) > 1.5f) continue;
                    float fromSelf = FlatDist(p, me);
                    float toThreat = FlatDist(p, threat);
                    // 웅크린 머리가 가려져야 엄폐다
                    if (Ballistics.ClearLine(threat, p + Vector3.up * 0.95f)) continue;
                    bool hidesStanding = !Ballistics.ClearLine(threat, p + Vector3.up * 1.45f);
                    bool canFire = !hidesStanding;
                    bool hasPeek = false;
                    Vector3 peek = default;
                    if (hidesStanding)
                    {
                        // 높은 엄폐: 옆으로 한 걸음 나가면 쏠 수 있는지
                        for (int side = -1; side <= 1 && !hasPeek; side += 2)
                        {
                            Vector3 q = p + perp * (1.15f * side);
                            if (NavMesh.Raycast(p, q, out _, NavMesh.AllAreas)) continue;
                            if (!Ballistics.ClearLine(q + Vector3.up * 1.45f, threat)) continue;
                            hasPeek = true;
                            peek = q;
                        }
                        canFire = hasPeek;
                    }
                    float score = EnemyTactics.CoverScore(fromSelf, toThreat, preferred, hidesStanding, canFire, wantHide, Crowd(p));
                    // 숨으러 갈 때 상대 쪽으로 다가가는 자리는 싫다
                    if (wantHide && toThreat < FlatDist(me, threat) - 2f) score += 4f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPos = p; bestPeek = peek; bestHasPeek = hasPeek; bestLow = !hidesStanding; bestFire = canFire;
                    }
                }
            }

            if (bestScore == float.MaxValue)
            {
                m_NextCoverSearch = now + Random.Range(1.6f, 2.4f);
                return;
            }
            m_HasCover = true;
            m_CoverPos = bestPos;
            m_HasPeek = bestHasPeek;
            m_PeekPos = bestPeek;
            m_CoverLow = bestLow;
            m_CoverCanFire = bestFire;
            m_Peeking = false;
            m_NextCoverCheck = now + 0.6f;
            m_NextCoverSearch = now + Random.Range(2.5f, 3.5f);
        }

        /// <summary>다른 적이 이미 차지한 엄폐 자리와 얼마나 겹치는지 (0~1).</summary>
        float Crowd(Vector3 p)
        {
            float crowd = 0f;
            foreach (var a in All)
            {
                if (!(a is EnemyAI e) || e == this || e.IsDead) continue;
                Vector3 other = e.m_HasCover ? e.m_CoverPos : e.transform.position;
                float d = FlatDist(other, p);
                if (d < 1.8f) crowd = Mathf.Max(crowd, 1f - d / 1.8f);
            }
            return crowd;
        }

        /// <summary>엄폐물이 없을 때: 옆걸음으로 움직이며 쏜다.</summary>
        void UpdateFight(float dt, float dist)
        {
            m_WantCrouch = false;
            m_Agent.speed = m_CombatSpeed;
            m_Agent.updateRotation = false;
            Vector3 toTarget = m_Target.transform.position - transform.position;
            Vector3 flat = new Vector3(toTarget.x, 0, toTarget.z);
            FaceToward(m_TargetVisible ? m_Target.transform.position : m_LastKnown, dt);
            if (!m_TargetVisible)
            {
                if (m_HasDest && Arrived) StopMoving();
                return;
            }
            if (Time.time >= m_NextStrafe && flat.sqrMagnitude > 0.01f)
            {
                float preferred = Mathf.Clamp(m_Gun.Stats.Range * 0.4f, 6f, 24f);
                m_NextStrafe = Time.time + Random.Range(1.2f, 2.8f);
                Vector3 side = Vector3.Cross(Vector3.up, flat.normalized) * (Random.value < 0.5f ? -1f : 1f);
                Vector3 dest;
                bool reloading = m_Gun.IsReloading || m_Gun.Item.LoadedAmmo == 0;
                if (reloading) dest = transform.position - flat.normalized * 3f + side * 2.5f; // 갈면서 물러난다
                else if (dist > preferred + 5f) dest = transform.position + flat.normalized * 5f + side * 2f;
                else if (dist < 4f) dest = transform.position - flat.normalized * 4f + side * 2f;
                else dest = transform.position + side * Random.Range(2f, 4.5f);
                SetDestination(dest);
            }
            TryShoot(dist);
        }

        /// <summary>엄폐·재장전·후퇴·치료: 엄폐 자리로 가서 숨었다 일어서 쏘기를 되풀이한다.</summary>
        void UpdateCoverTactic(float dt, float dist)
        {
            float now = Time.time;
            if (!m_HasCover)
            {
                if (m_Tactic == Tactic.Retreat) { UpdateRetreatOpen(dt, dist); return; }
                if (m_Tactic == Tactic.Heal && !m_TargetVisible)
                {
                    // 숨을 데는 없지만 상대가 안 보이면 그 자리에 웅크려 치료한다
                    if (m_HasDest) StopMoving();
                    m_Agent.updateRotation = false;
                    FaceToward(m_LastKnown, dt);
                    m_WantCrouch = true;
                    if (m_HealUntil <= 0f) m_HealUntil = now + EnemyTactics.HealTime;
                    if (now >= m_HealUntil) FinishHeal();
                    return;
                }
                if (m_Tactic == Tactic.Heal) m_HealUntil = 0f;
                UpdateFight(dt, dist);
                return;
            }
            bool reloading = m_Gun.IsReloading;
            if (m_Tactic == Tactic.Cover && reloading) m_Peeking = false; // 갈 때는 숨는다
            Vector3 spot = m_Tactic == Tactic.Cover && m_Peeking && m_HasPeek ? m_PeekPos : m_CoverPos;
            float far = FlatDist(transform.position, spot);
            bool reached = m_HasReached && FlatDist(m_ReachedSpot, spot) < 0.1f && far < 1.3f;
            if (!reached && (far < 0.45f || (far < 1.3f && m_HasDest && FlatDist(m_Dest, spot) < 0.5f && Arrived)))
            {
                reached = true;
                m_ReachedSpot = spot;
                m_HasReached = true;
            }
            if (!reached)
            {
                // 자리로 간다. 숨으러 가거나 멀면 달린다 (달리는 동안은 쏘지 않는다)
                bool run = m_Tactic != Tactic.Cover || far > 6f;
                m_Agent.speed = run && far > 1.5f ? RunSpeed : m_CombatSpeed;
                m_WantCrouch = false;
                MoveTo(spot);
                bool running = m_Agent.speed > 4f;
                m_Agent.updateRotation = running && !m_TargetVisible;
                if (m_TargetVisible)
                {
                    FaceToward(m_Target.transform.position, dt);
                    if (!running) TryShoot(dist);
                }
                else if (!m_Agent.updateRotation) FaceToward(m_LastKnown, dt);
                // 다친 채 숨으러 가는 중에도 치료 시계는 멈춘다
                if (m_Tactic == Tactic.Heal) m_HealUntil = now + EnemyTactics.HealTime;
                return;
            }

            // 자리에 닿았다: 멈춰서 상대 쪽을 본다
            if (m_HasDest) StopMoving();
            m_Agent.updateRotation = false;
            FaceToward(m_TargetVisible ? m_Target.transform.position : m_LastKnown, dt);
            switch (m_Tactic)
            {
                case Tactic.Reload:
                case Tactic.Retreat:
                    m_WantCrouch = true;
                    if (!reloading && AmmoFrac < 1f && m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
                    break;
                case Tactic.Heal:
                    m_WantCrouch = true;
                    if (m_HealUntil <= 0f) m_HealUntil = now + EnemyTactics.HealTime;
                    if (now >= m_HealUntil) FinishHeal();
                    break;
                default:
                    if (now >= m_PhaseUntil)
                    {
                        // 숨었다(웅크림) 일어서 쏘기를 번갈아 한다
                        m_Peeking = !m_Peeking && !reloading;
                        m_PhaseUntil = now + (m_Peeking ? Random.Range(1.6f, 3.4f) : Random.Range(0.7f, 1.6f));
                        if (!m_Peeking && !reloading && AmmoFrac < 0.35f && m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
                    }
                    m_WantCrouch = !m_Peeking;
                    if (m_Peeking && m_TargetVisible) TryShoot(dist);
                    break;
            }
        }

        /// <summary>숨을 데가 없을 때 후퇴: 상대 반대쪽으로 달린다.</summary>
        void UpdateRetreatOpen(float dt, float dist)
        {
            m_WantCrouch = false;
            m_Agent.speed = RunSpeed;
            m_Agent.updateRotation = true;
            if (m_HasDest && !Arrived) return;
            Vector3 away = transform.position - m_Target.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            away = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * away.normalized;
            if (!SetDestination(transform.position + away * 8f)) m_RetreatTotal += 2f; // 갈 데가 없으면 곧 다시 싸운다
        }

        void FinishHeal()
        {
            m_Meds--;
            m_HealUntil = 0f;
            m_RetreatTotal = 0f;
            Health.Heal(Health.TotalMax * EnemyTactics.HealAmount);
            foreach (var p in Health.Parts) p.Bleeding = BleedLevel.None;
            Sfx.Play(Sfx.Heal, transform.position, 0.5f);
            m_NextTactic = 0f;
        }

        /// <summary>옆으로 돌아 들어간다. 달려가다 상대가 보이면 걸으며 쏜다.</summary>
        void UpdateFlank(float dt, float dist)
        {
            m_WantCrouch = false;
            MoveTo(m_FlankPos);
            if (m_TargetVisible)
            {
                m_Agent.speed = m_CombatSpeed;
                m_Agent.updateRotation = false;
                FaceToward(m_Target.transform.position, dt);
                TryShoot(dist);
            }
            else
            {
                m_Agent.speed = RunSpeed;
                m_Agent.updateRotation = true;
            }
            bool done = FlatDist(transform.position, m_FlankPos) < 1.2f || (m_TargetVisible && dist < 8f) || Time.time > m_FlankUntil;
            if (done)
            {
                m_FlankDone = true;
                m_NextTactic = 0f;
                m_NextCoverSearch = 0f;
            }
        }

        /// <summary>상대를 놓쳤다: 총을 겨눈 채 마지막으로 보거나 들은 자리로 조심스레 다가간다.</summary>
        void StartHunt()
        {
            m_Hunting = true;
            ReleaseCover();
            m_WantCrouch = false;
            MoveTo(m_LastKnown);
        }

        void UpdateHunt(float dt)
        {
            m_Agent.speed = 2.6f;
            m_Agent.updateRotation = false;
            MoveTo(m_LastKnown);
            Vector3 look = m_Agent.hasPath && m_Agent.remainingDistance > 3f ? m_Agent.steeringTarget : m_LastKnown;
            FaceToward(look, dt, 360f);
            if ((m_HasDest && Arrived) || !m_HasDest || m_Lost > 16f)
            {
                m_Hunting = false;
                EnterSearch();
            }
        }

        /// <summary>정예는 숨은 상대에게 수류탄을 던진다.</summary>
        void ThrowAtHidden()
        {
            float lost = Time.time - m_LastSeen;
            if (m_Grenades <= 0 || lost < 1.5f || lost > 8f || Time.time < m_NextGrenade) return;
            float gd = Vector3.Distance(transform.position, m_LastKnown);
            if (gd <= 6f || gd >= 18f) return;
            m_Grenades--;
            m_NextGrenade = Time.time + 8f;
            var stats = Dollcov.Core.Items.ItemDatabase.Get("thr_frag").Throwable;
            SetCrouched(false);
            Grenade.Throw(this, transform.position + Vector3.up * 1.5f + transform.forward * 0.4f, m_LastKnown, stats);
            Visual.Kick();
        }
    }
}
