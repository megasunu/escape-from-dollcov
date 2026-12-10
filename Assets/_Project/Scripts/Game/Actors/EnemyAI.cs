using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    public enum EnemyKind
    {
        /// <summary>총을 든 일반 인형 병사</summary>
        Soldier,
        /// <summary>큰 가위를 들고 돌진하는 인형</summary>
        Rusher,
        /// <summary>멀리서 쏘는 저격 인형</summary>
        Sniper,
        /// <summary>방탄 장비를 갖춘 정예 인형 (수류탄 사용)</summary>
        Elite,
        /// <summary>우두머리 "인형사". 정예 호위를 거느린다.</summary>
        Boss,
        /// <summary>등에 폭탄을 메고 달려와 터지는 인형. 쓰러뜨려도 터진다.</summary>
        Bomber,
    }

    /// <summary>
    /// 폭주한 인형. 순찰 → 소리 조사 → 교전 → 수색 순서로 행동한다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : Actor
    {
        public enum State
        {
            Patrol,
            Investigate,
            Combat,
            Search,
        }

        public EnemyKind Kind { get; private set; }
        public bool Elite => Kind == EnemyKind.Elite || Kind == EnemyKind.Boss;
        public bool IsBoss => Kind == EnemyKind.Boss;
        /// <summary>호위 대상. 살아 있으면 그 곁을 맴돈다.</summary>
        public EnemyAI Leader;
        /// <summary>지도를 넓게 돌아다니는 분대장.</summary>
        public bool Roamer;
        public State Current { get; private set; }
        /// <summary>대상을 처음 발견한 시각 (머리 위 느낌표 표시용).</summary>
        public float SpottedAt { get; private set; } = -10f;

        NavMeshAgent m_Agent;
        Gun m_Gun;
        ItemInstance m_Weapon;
        ItemInstance m_Armor;
        ItemInstance m_Helmet;

        Vector3 m_Home;
        float m_PatrolRadius = 14f;
        float m_NextThink;
        float m_StateUntil;
        float m_WaitUntil;
        Actor m_Target;
        bool m_TargetVisible;
        Vector3 m_LastKnown;
        float m_LastSeen = -999f;
        float m_SightTime;
        float m_ReactAt;
        float m_NextStrafe;
        int m_BurstLeft;
        float m_NextShot;
        float m_ViewRange;
        float m_DamageMul;
        float m_Skill;
        float m_CombatSpeed;
        int m_Grenades;
        float m_NextGrenade;
        float m_NextDodge;
        float m_CoverUntil;
        float m_NextCover;

        protected override ItemInstance ArmorFor(BodyPartType part)
        {
            if (part == BodyPartType.Head) return m_Helmet;
            if (part == BodyPartType.Chest || part == BodyPartType.Stomach) return m_Armor;
            return null;
        }

        public static EnemyAI Spawn(Transform parent, Vector3 position, System.Random rng, EnemyKind kind)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas)) return null;
            string name;
            switch (kind)
            {
                case EnemyKind.Elite: name = "정예 인형"; break;
                case EnemyKind.Boss: name = "인형사"; break;
                case EnemyKind.Rusher: name = "가위 인형"; break;
                case EnemyKind.Bomber: name = "폭탄 인형"; break;
                case EnemyKind.Sniper: name = "저격 인형"; break;
                default: name = "인형 병사"; break;
            }
            var go = new GameObject(name);
            go.layer = Layers.IgnoreRaycast;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(hit.position, Quaternion.Euler(0, rng.Next(360), 0));

            var body = go.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0, 0.85f, 0);
            body.height = 1.7f;
            body.radius = 0.28f;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.7f;
            agent.speed = 1.6f;
            agent.acceleration = 14f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 0.4f;
            agent.autoBraking = true;

            var ai = go.AddComponent<EnemyAI>();
            ai.Init(rng, kind);
            return ai;
        }

        void Init(System.Random rng, EnemyKind kind)
        {
            Team = Team.Enemy;
            Kind = kind;
            m_Agent = GetComponent<NavMeshAgent>();
            m_Home = transform.position;

            float hp;
            switch (kind)
            {
                case EnemyKind.Boss: hp = 2.4f; m_ViewRange = 50f; m_DamageMul = 0.9f; m_Skill = 1.1f; m_CombatSpeed = 3.0f; m_Grenades = 3; break;
                case EnemyKind.Elite: hp = 1.25f; m_ViewRange = 46f; m_DamageMul = 0.85f; m_Skill = 1f; m_CombatSpeed = 3.2f; m_Grenades = 2; break;
                case EnemyKind.Rusher: hp = 0.6f; m_ViewRange = 30f; m_DamageMul = 1f; m_Skill = 0.8f; m_CombatSpeed = 4.9f; break;
                case EnemyKind.Bomber: hp = 0.5f; m_ViewRange = 32f; m_DamageMul = 1f; m_Skill = 0.8f; m_CombatSpeed = 4.4f; break;
                case EnemyKind.Sniper: hp = 0.7f; m_ViewRange = 62f; m_DamageMul = 0.75f; m_Skill = 0.9f; m_CombatSpeed = 2.4f; break;
                default: hp = 0.75f; m_ViewRange = 36f; m_DamageMul = 0.65f; m_Skill = 0.55f + (float)rng.NextDouble() * 0.25f; m_CombatSpeed = 3.2f; break;
            }
            Health = new HealthModel(hp);
            m_DamageMul *= GameSettings.EnemyDamageMul;

            string weaponId = null;
            int roll = rng.Next(100);
            switch (kind)
            {
                case EnemyKind.Elite: weaponId = roll < 55 ? "wpn_ar" : roll < 80 ? "wpn_dmr" : "wpn_lmg"; break;
                case EnemyKind.Boss: weaponId = roll < 70 ? "wpn_ar" : "wpn_sg"; break;
                case EnemyKind.Sniper: weaponId = roll < 60 ? "wpn_dmr" : "wpn_bolt"; break;
                case EnemyKind.Rusher: weaponId = null; break;
                case EnemyKind.Bomber: weaponId = null; break;
                default:
                    if (roll < 32) weaponId = "wpn_p9";
                    else if (roll < 44) weaponId = "wpn_mp";
                    else if (roll < 64) weaponId = "wpn_mk";
                    else if (roll < 80) weaponId = "wpn_sg";
                    else if (roll < 90) weaponId = "wpn_carbine";
                    else weaponId = "wpn_ar";
                    break;
            }
            if (weaponId != null)
            {
                m_Weapon = ItemDatabase.Create(weaponId);
                if (m_Weapon != null) m_Weapon.Durability = Repair.GunMax * Random.Range(0.4f, 0.92f);
                // 정예와 저격수는 부착물을 단 총을 든다 (쓰러뜨리면 그대로 얻는다)
                if (kind == EnemyKind.Sniper) m_Weapon.Attach(ItemDatabase.Create("att_scope"));
                if (kind == EnemyKind.Elite)
                {
                    m_Weapon.Attach(ItemDatabase.Create(Random.value < 0.5f ? "att_suppressor" : "att_comp"));
                    m_Weapon.Attach(ItemDatabase.Create("att_dot"));
                }
                else if (kind == EnemyKind.Boss)
                {
                    m_Weapon.Attach(ItemDatabase.Create("att_comp"));
                    m_Weapon.Attach(ItemDatabase.Create("att_dot"));
                    m_Weapon.Attach(ItemDatabase.Create("att_mag"));
                }
                else if (kind == EnemyKind.Soldier && Random.value < 0.12f)
                    m_Weapon.Attach(ItemDatabase.Create("att_comp"));
                m_Weapon.OverflowAmmo = 0;
                // 정예와 우두머리는 철갑탄을 쓴다
                if (kind == EnemyKind.Elite || kind == EnemyKind.Boss)
                {
                    ItemDefinition best = null;
                    foreach (var ad in AmmoLogic.FittingAmmo(m_Weapon.Def))
                        if (best == null || ad.Ammo.Penetration > best.Ammo.Penetration) best = ad;
                    if (best != null) AmmoLogic.SwapOut(m_Weapon, best.Id);
                    m_Weapon.LoadedAmmo = m_Weapon.Weapon.MagazineSize;
                }
                m_Gun = new Gun(m_Weapon);
            }

            if (kind == EnemyKind.Elite || kind == EnemyKind.Boss)
            {
                m_Armor = ItemDatabase.Create(kind == EnemyKind.Boss ? "arm_heavy" : "arm_tactical");
                m_Helmet = ItemDatabase.Create("hel_heavy");
            }
            else if (kind == EnemyKind.Soldier)
            {
                if (rng.Next(100) < 22) m_Armor = ItemDatabase.Create("arm_light");
                if (rng.Next(100) < 15) m_Helmet = ItemDatabase.Create("hel_light");
            }

            var palette = kind == EnemyKind.Boss ? DollVisual.BossPalette() : DollVisual.EnemyPalette(rng, kind == EnemyKind.Elite);
            Visual = DollVisual.Build(transform, this, palette, kind == EnemyKind.Elite || kind == EnemyKind.Boss || rng.Next(2) == 0);
            if (kind == EnemyKind.Boss) Visual.Model.localScale *= 1.12f;
            Visual.SetWeapon(m_Weapon?.Def, m_Weapon);
            Visual.SetBlade(kind == EnemyKind.Rusher);
            if (kind == EnemyKind.Bomber) BuildBombPack();
            Visual.SetArmor(m_Armor != null, m_Armor?.Def);
            Visual.SetHelmet(m_Helmet != null, m_Helmet?.Def);

            Noise.Emitted += OnNoise;
            m_NextThink = Time.time + (float)rng.NextDouble() * 0.3f;
            EnterPatrol();
            if (kind == EnemyKind.Sniper) m_PatrolRadius = 5f;
            if (kind == EnemyKind.Boss) m_PatrolRadius = 7f;
        }

        void OnDestroy() => Noise.Emitted -= OnNoise;

        // ── 감각 ────────────────────────────────

        void OnNoise(Vector3 pos, float radius, Actor source)
        {
            if (IsDead || source == null || source.Team == Team) return;
            if (Vector3.Distance(pos, transform.position) > radius) return;
            if (Current == State.Combat) return;
            Investigate(pos + Random.insideUnitSphere * 3f);
        }

        Actor FindTarget()
        {
            Actor best = null;
            float bestD = float.MaxValue;
            foreach (var a in All)
            {
                if (a == null || a.Team == Team || a.IsDead) continue;
                float d = (a.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = a; }
            }
            return best;
        }

        bool CanSee(Actor a)
        {
            if (Blind) return false;
            Vector3 to = a.ChestPosition - EyePosition;
            float d = to.magnitude;
            float range = m_ViewRange * a.Visibility;
            if (Current == State.Combat) range = Mathf.Max(range, m_ViewRange * 0.8f);
            if (d > range) return false;
            float angle = Vector3.Angle(transform.forward, new Vector3(to.x, 0, to.z));
            bool inCone = angle < 65f || d < 4.5f || (Current == State.Combat && angle < 120f);
            if (!inCone) return false;
            if (SmokeCloud.Blocks(EyePosition, a.ChestPosition) && SmokeCloud.Blocks(EyePosition, a.EyePosition)) return false;
            return Ballistics.ClearLine(EyePosition, a.ChestPosition) || Ballistics.ClearLine(EyePosition, a.EyePosition);
        }

        void Think()
        {
            m_Target = FindTarget();
            bool wasVisible = m_TargetVisible;
            m_TargetVisible = m_Target != null && CanSee(m_Target);
            if (m_TargetVisible)
            {
                m_LastKnown = m_Target.transform.position;
                m_LastSeen = Time.time;
                if (Current != State.Combat)
                {
                    EnterCombat(Random.Range(0.45f, 0.95f) / Mathf.Max(0.5f, m_Skill));
                    SpottedAt = Time.time;
                    AlertAllies(m_LastKnown);
                }
                else if (!wasVisible)
                {
                    m_ReactAt = Mathf.Max(m_ReactAt, Time.time + Random.Range(0.2f, 0.45f));
                }
            }
        }

        void AlertAllies(Vector3 pos)
        {
            foreach (var a in All)
            {
                if (a is EnemyAI e && e != this && !e.IsDead && e.Current != State.Combat
                    && Vector3.Distance(e.transform.position, transform.position) < 18f)
                    e.Investigate(pos + Random.insideUnitSphere * 4f);
            }
        }

        // ── 상태 전환 ────────────────────────────

        void EnterPatrol()
        {
            Current = State.Patrol;
            m_Agent.speed = 1.6f;
            m_Agent.updateRotation = true;
            m_WaitUntil = Time.time + Random.Range(0.5f, 3f);
        }

        public void Investigate(Vector3 pos)
        {
            if (IsDead || Current == State.Combat) return;
            Current = State.Investigate;
            m_Agent.speed = Kind == EnemyKind.Rusher || Kind == EnemyKind.Bomber ? 3.4f : 2.6f;
            m_Agent.updateRotation = true;
            SetDestination(pos);
            m_StateUntil = Time.time + 20f;
        }

        void EnterCombat(float reaction)
        {
            Current = State.Combat;
            m_Agent.speed = m_CombatSpeed;
            m_Agent.updateRotation = Kind == EnemyKind.Rusher || Kind == EnemyKind.Bomber;
            m_ReactAt = Time.time + reaction * GameSettings.EnemyReactionMul;
            m_SightTime = 0f;
            m_NextStrafe = Time.time + Random.Range(0.5f, 1.5f);
        }

        void EnterSearch()
        {
            Current = State.Search;
            m_Agent.speed = 2.2f;
            m_Agent.updateRotation = true;
            m_StateUntil = Time.time + Random.Range(10f, 16f);
            m_WaitUntil = 0f;
        }

        bool SetDestination(Vector3 p)
        {
            if (!m_Agent.isOnNavMesh) return false;
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas))
                return m_Agent.SetDestination(hit.position);
            return false;
        }

        bool Arrived => !m_Agent.pathPending && m_Agent.remainingDistance <= m_Agent.stoppingDistance + 0.3f;

        // ── 매 프레임 ────────────────────────────

        void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            Health.Tick(dt);
            if (Health.IsDead) { CheckDeathFromTick(); return; }

            if (Time.time >= m_NextThink)
            {
                m_NextThink = Time.time + 0.15f;
                Think();
            }
            if (Kind == EnemyKind.Bomber) { UpdateBombFuse(); if (IsDead) return; }

            m_Gun?.Tick();
            if (m_TargetVisible) m_SightTime += dt; else m_SightTime = 0f;
            DodgeGrenades();

            switch (Current)
            {
                case State.Patrol: UpdatePatrol(); break;
                case State.Investigate: UpdateInvestigate(); break;
                case State.Combat: UpdateCombat(dt); break;
                case State.Search: UpdateSearch(); break;
            }

            Visual.SetMoveSpeed(m_Agent.velocity.magnitude);
        }

        /// <summary>가까이 떨어진 수류탄에서 도망친다.</summary>
        void DodgeGrenades()
        {
            if (Time.time < m_NextDodge) return;
            foreach (var g in Grenade.Live)
            {
                if (g == null) continue;
                Vector3 d = transform.position - g.transform.position;
                d.y = 0;
                if (d.magnitude < 6f)
                {
                    m_NextDodge = Time.time + 1.5f;
                    if (Random.value < 0.25f * m_Skill + 0.2f) return; // 늦게 알아챔
                    if (d.sqrMagnitude < 0.01f) d = transform.right;
                    SetDestination(transform.position + d.normalized * 7f);
                    return;
                }
            }
        }

        void UpdatePatrol()
        {
            if (Time.time < m_WaitUntil) return;
            if (Leader != null && !Leader.IsDead)
            {
                // 호위: 우두머리 곁을 지킨다
                // 우두머리가 싸우기 시작하면 그쪽으로 달려간다
                if (Leader.Current == State.Combat) { Investigate(Leader.m_LastKnown + Random.insideUnitSphere * 3f); return; }
                m_Home = Leader.transform.position;
                m_PatrolRadius = 4.5f;
                if ((transform.position - m_Home).sqrMagnitude > 7f * 7f) { SetDestination(m_Home + Random.insideUnitSphere * 3f); return; }
            }
            if (Roamer && Arrived)
            {
                // 분대장: 잠깐 멈췄다가 지도 다른 곳으로 이동
                m_WaitUntil = Time.time + Random.Range(2f, 7f);
                m_Home = new Vector3(Random.Range(-55f, 55f), 0, Random.Range(-55f, 55f));
                SetDestination(m_Home);
                return;
            }
            if (Arrived)
            {
                if (Random.value < 0.5f || Kind == EnemyKind.Sniper) { m_WaitUntil = Time.time + Random.Range(1.5f, 6f); }
                else SetDestination(m_Home + Random.insideUnitSphere * m_PatrolRadius);
                if (Kind == EnemyKind.Sniper && Arrived) transform.rotation *= Quaternion.Euler(0, Random.Range(-90f, 90f), 0);
            }
        }

        void UpdateInvestigate()
        {
            if (Arrived || Time.time > m_StateUntil) EnterSearch();
        }

        void UpdateSearch()
        {
            if (Time.time > m_StateUntil) { EnterPatrol(); SetDestination(m_Home); return; }
            if (Time.time < m_WaitUntil) return;
            if (Arrived)
            {
                m_WaitUntil = Time.time + Random.Range(0.8f, 2.5f);
                SetDestination(m_LastKnown + Random.insideUnitSphere * 9f);
            }
        }

        void UpdateCombat(float dt)
        {
            if (m_Target == null || m_Target.IsDead)
            {
                EnterSearch();
                return;
            }

            if (Kind == EnemyKind.Rusher)
            {
                UpdateRusher();
                return;
            }
            if (Kind == EnemyKind.Bomber)
            {
                UpdateBomber();
                return;
            }

            Vector3 toTarget = m_Target.transform.position - transform.position;
            float dist = toTarget.magnitude;

            if (m_TargetVisible)
            {
                Vector3 flat = new Vector3(toTarget.x, 0, toTarget.z);
                if (flat.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), dt * 420f);

                if (Kind == EnemyKind.Sniper)
                {
                    // 저격수는 거의 움직이지 않고, 너무 가까우면 물러난다
                    if (dist < 12f && Time.time >= m_NextStrafe)
                    {
                        m_NextStrafe = Time.time + 2f;
                        SetDestination(transform.position - flat.normalized * 8f);
                    }
                    else if (dist >= 12f && m_Agent.hasPath && Arrived) m_Agent.ResetPath();
                }
                else if (Time.time < m_CoverUntil)
                {
                    // 엄폐 중: 자리를 지킨다
                }
                else if (Time.time >= m_NextCover && (m_Gun.IsReloading || m_Gun.Item.LoadedAmmo == 0
                         || Health.Total < Health.TotalMax * 0.45f) && TryTakeCover(m_Target.ChestPosition))
                {
                    m_CoverUntil = Time.time + Random.Range(2.5f, 4.5f);
                    m_NextCover = Time.time + Random.Range(6f, 10f);
                }
                else if (Time.time >= m_NextStrafe)
                {
                    float preferred = Mathf.Clamp(m_Gun.Stats.Range * 0.4f, 6f, 24f);
                    m_NextStrafe = Time.time + Random.Range(1.2f, 2.8f);
                    Vector3 side = Vector3.Cross(Vector3.up, flat.normalized) * (Random.value < 0.5f ? -1f : 1f);
                    Vector3 dest;
                    if (dist > preferred + 5f) dest = transform.position + flat.normalized * 5f + side * 2f;
                    else if (dist < 4f) dest = transform.position - flat.normalized * 4f + side * 2f;
                    else dest = transform.position + side * Random.Range(2f, 4.5f);
                    SetDestination(dest);
                }

                TryShoot(dist);
            }
            else
            {
                float lost = Time.time - m_LastSeen;
                // 정예는 숨은 상대에게 수류탄을 던진다
                if (m_Grenades > 0 && lost > 1.5f && lost < 8f && Time.time >= m_NextGrenade)
                {
                    float gd = Vector3.Distance(transform.position, m_LastKnown);
                    if (gd > 6f && gd < 18f)
                    {
                        m_Grenades--;
                        m_NextGrenade = Time.time + 8f;
                        var stats = ItemDatabase.Get("thr_frag").Throwable;
                        Grenade.Throw(this, transform.position + Vector3.up * 1.5f + transform.forward * 0.4f, m_LastKnown, stats);
                        Visual.Kick();
                    }
                }
                if (lost > 1.2f && Kind != EnemyKind.Sniper && Time.time >= m_CoverUntil)
                {
                    m_Agent.updateRotation = true;
                    SetDestination(m_LastKnown);
                    if (Arrived || lost > 9f) EnterSearch();
                }
                else if (lost > 12f) EnterSearch();
                if (m_Gun.Item.LoadedAmmo < m_Gun.Stats.MagazineSize / 2) m_Gun.StartReload(n => n, 999);
            }
        }

        /// <summary>상대에게서 보이지 않는 가까운 자리로 옮긴다. 찾았으면 true.</summary>
        bool TryTakeCover(Vector3 threat)
        {
            Vector3 best = Vector3.zero;
            float bestD = float.MaxValue;
            for (int i = 0; i < 14; i++)
            {
                float ang = Random.Range(0f, 360f);
                float r = Random.Range(3.5f, 10f);
                var p = transform.position + Quaternion.Euler(0, ang, 0) * Vector3.forward * r;
                if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) continue;
                var eye = hit.position + Vector3.up * 1.35f;
                if (Ballistics.ClearLine(eye, threat)) continue;
                // 상대 쪽으로 다가가는 자리는 피한다
                float d = Vector3.Distance(hit.position, transform.position) + Mathf.Max(0f, 8f - Vector3.Distance(hit.position, threat)) * 2f;
                if (d < bestD) { bestD = d; best = hit.position; }
            }
            if (bestD == float.MaxValue) return false;
            m_Agent.updateRotation = false;
            SetDestination(best);
            return true;
        }

        void UpdateRusher()
        {
            Vector3 to = m_Target.transform.position - transform.position;
            float dist = new Vector3(to.x, 0, to.z).magnitude;
            if (!m_TargetVisible && Time.time - m_LastSeen > 6f) { EnterSearch(); return; }
            SetDestination(m_TargetVisible ? m_Target.transform.position : m_LastKnown);
            if (dist < 2.2f && m_TargetVisible)
            {
                var flat = new Vector3(to.x, 0, to.z);
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            }
            if (dist < 1.6f && Time.time >= m_NextShot && Time.time >= m_ReactAt)
            {
                m_NextShot = Time.time + 0.95f;
                Visual.Swing();
                Sfx.Play(Sfx.Swish, transform.position, 0.8f);
                BodyPartType[] parts = { BodyPartType.Chest, BodyPartType.Stomach, BodyPartType.LeftArm, BodyPartType.RightArm, BodyPartType.LeftLeg, BodyPartType.RightLeg };
                var part = parts[Random.Range(0, parts.Length)];
                m_Target.TakeHit(part, 20f * m_DamageMul, 0.3f, this, m_Target.ChestPosition, to.normalized);
            }
        }

        // ── 폭탄 인형 ────────────────────────────
        float m_FuseAt = -1f;
        float m_NextBeep;
        bool m_Exploded;
        Light m_BombLight;

        void BuildBombPack()
        {
            var pack = Prim.Box(transform, new Vector3(0, 1.1f, -0.26f), new Vector3(0.36f, 0.42f, 0.18f), new Color(0.55f, 0.15f, 0.12f), false, "폭탄");
            Prim.Box(pack.transform, new Vector3(0, 0.62f, 0), new Vector3(0.3f, 0.12f, 0.3f), new Color(0.2f, 0.2f, 0.2f), false, "기폭 장치");
            var lg = new GameObject("깜빡이");
            lg.transform.SetParent(pack.transform, false);
            lg.transform.localPosition = new Vector3(0, 0.8f, 0);
            m_BombLight = lg.AddComponent<Light>();
            m_BombLight.type = LightType.Point;
            m_BombLight.color = new Color(1f, 0.15f, 0.1f);
            m_BombLight.range = 3f;
            m_BombLight.intensity = 0f;
        }

        void UpdateBomber()
        {
            Vector3 to = m_Target.transform.position - transform.position;
            float dist = new Vector3(to.x, 0, to.z).magnitude;
            if (m_FuseAt < 0f)
            {
                if (!m_TargetVisible && Time.time - m_LastSeen > 6f) { EnterSearch(); return; }
                SetDestination(m_TargetVisible ? m_Target.transform.position : m_LastKnown);
                if (dist < 2.6f && m_TargetVisible && Time.time >= m_ReactAt)
                {
                    m_FuseAt = Time.time + 0.9f;
                    m_NextBeep = 0f;
                }
            }
        }

        void UpdateBombFuse()
        {
            if (m_Exploded || IsDead) return;
            if (m_BombLight != null)
                m_BombLight.intensity = m_FuseAt > 0f ? (Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? 3f : 0f)
                    : Current == State.Combat ? (Mathf.Repeat(Time.time * 2f, 1f) < 0.3f ? 1.5f : 0f) : 0f;
            if (m_FuseAt < 0f) return;
            if (Time.time >= m_NextBeep) { m_NextBeep = Time.time + 0.18f; Sfx.Play(Sfx.Beep, transform.position, 0.9f, 0f, 30f); }
            if (Time.time >= m_FuseAt) Detonate();
        }

        void Detonate()
        {
            if (m_Exploded) return;
            m_Exploded = true;
            if (m_BombLight != null) m_BombLight.intensity = 0f;
            Grenade.Blast(this, transform.position + Vector3.up * 0.9f, 115f, 4.8f);
            if (!IsDead) TakeHit(BodyPartType.Head, 9999f, 1f, this, ChestPosition, Vector3.up);
        }

        void TryShoot(float dist)
        {
            if (Time.time < m_ReactAt || Time.time < m_NextShot) return;
            if (m_Gun.IsReloading) return;
            if (m_Gun.Item.LoadedAmmo <= 0)
            {
                m_Gun.StartReload(n => n, 999);
                Sfx.Play(Sfx.ReloadStart, transform.position, 0.5f);
                return;
            }
            if (!m_Gun.Trigger(true, true, out _)) return;
            m_Gun.Trigger(false, false, out _);

            var s = m_Gun.Stats;
            float errDeg = Mathf.Lerp(8f, 1.8f, Mathf.Clamp01(m_SightTime / 2.5f)) / Mathf.Max(0.4f, m_Skill);
            if (Kind == EnemyKind.Sniper) errDeg *= Mathf.Lerp(1.2f, 0.35f, Mathf.Clamp01(m_SightTime / 3f));
            var targetActor = m_Target;
            Vector3 aim = Random.value < 0.08f * m_Skill ? targetActor.EyePosition : targetActor.ChestPosition;
            if (targetActor is PlayerController pc)
            {
                if (pc.IsSprinting) errDeg *= 1.4f;
                if (pc.IsCrouching) errDeg *= 1.15f;
            }
            if (RaidWorld.Current != null && RaidWorld.Current.IsNight) errDeg *= 1.3f;
            errDeg *= GameSettings.EnemyAimErrorMul;
            float errMeters = Mathf.Tan(errDeg * Mathf.Deg2Rad) * dist;
            aim += Random.insideUnitSphere * errMeters;

            Vector3 origin = transform.position + Vector3.up * PlayerController.GunHeight;
            Ballistics.Fire(this, origin, aim, s, 1f, m_DamageMul, new Color(1f, 0.5f, 0.4f, 0.9f), null);
            Fx.MuzzleFlash(Visual.Muzzle.position);
            Sfx.Play(Sfx.ForWeapon(m_Weapon.Def), Visual.Muzzle.position, 0.85f, 0.08f, 120f);
            Visual.Kick();

            if (s.Automatic)
            {
                if (m_BurstLeft <= 0) m_BurstLeft = Random.Range(3, 7);
                m_BurstLeft--;
                m_NextShot = Time.time + (m_BurstLeft > 0 ? s.FireInterval * 1.15f : Random.Range(0.45f, 1f));
            }
            else
            {
                float slow = Kind == EnemyKind.Sniper ? Random.Range(1.6f, 2.6f) : 1f;
                m_NextShot = Time.time + s.FireInterval * Random.Range(1.6f, 2.8f) * slow / Mathf.Max(0.5f, m_Skill);
            }
        }

        protected override void OnDamaged(DamageResult r, Actor attacker, Vector3 hitPoint)
        {
            if (attacker == null || attacker == this) return;
            m_LastKnown = attacker.transform.position;
            m_LastSeen = Time.time;
            if (Current != State.Combat)
            {
                EnterCombat(Random.Range(0.25f, 0.6f));
                Vector3 flat = attacker.transform.position - transform.position;
                flat.y = 0;
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
                AlertAllies(m_LastKnown);
            }
        }

        protected override void OnDeath(Actor killer)
        {
            Noise.Emitted -= OnNoise;
            if (Kind == EnemyKind.Bomber && !m_Exploded) Detonate();
            if (m_Agent.isOnNavMesh) m_Agent.isStopped = true;
            m_Agent.enabled = false;
            var body = GetComponent<CapsuleCollider>();
            if (body != null) body.enabled = false;

            var loot = gameObject.AddComponent<LootContainer>();
            var rng = new System.Random(GetInstanceID() ^ (int)(Time.time * 1000));
            string lootName = Kind == EnemyKind.Boss ? "인형사의 잔해" : Kind == EnemyKind.Elite ? "정예 인형 잔해" : Kind == EnemyKind.Rusher ? "가위 인형 잔해" : Kind == EnemyKind.Bomber ? "폭탄 인형 잔해" : Kind == EnemyKind.Sniper ? "저격 인형 잔해" : "인형 잔해";
            float richness = Kind == EnemyKind.Boss ? 3f : Kind == EnemyKind.Elite ? 2f : Kind == EnemyKind.Sniper ? 1.3f : 1f;
            if (RaidWorld.Current != null) richness *= RaidWorld.Current.Map.LootRichness;
            loot.Init(ContainerKind.EnemyBody, rng, richness, true, lootName);
            if (m_Gun != null)
            {
                m_Gun.CancelReload();
                loot.Grid.TryAdd(m_Weapon);
                loot.Grid.TryAdd(ItemDatabase.Create(AmmoLogic.LoadedId(m_Weapon), Random.Range(8, 36)));
            }
            if (Kind == EnemyKind.Rusher) loot.Grid.TryAdd(ItemDatabase.Create("mat_joint", Random.Range(1, 3)));
            if (Kind == EnemyKind.Bomber) loot.Grid.TryAdd(ItemDatabase.Create("mat_powder", Random.Range(1, 3)));
            if (m_Armor != null) loot.Grid.TryAdd(m_Armor);
            if (m_Helmet != null) loot.Grid.TryAdd(m_Helmet);
            if (m_Grenades > 0) loot.Grid.TryAdd(ItemDatabase.Create("thr_frag", m_Grenades));
            if (Kind == EnemyKind.Elite) loot.Grid.TryAdd(ItemDatabase.Create("val_core"));
            if (Kind == EnemyKind.Boss)
            {
                loot.Grid.TryAdd(ItemDatabase.Create("val_crown"));
                loot.Grid.TryAdd(ItemDatabase.Create("val_core", 2));
            }
        }
    }
}
