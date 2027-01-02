using Dollcov.Core.Progress;
using Dollcov.Core.Enemies;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    /// <summary>
    /// 폭주한 인형. 순찰 → 소리 조사 → 교전 → 수색 순서로 행동한다. 순찰 중의 생활과 동료를 잃었을 때의 반응은 EnemyAI.Life.cs 에 있다.
    /// 교전 중 무엇을 할지(엄폐·재장전·후퇴·치료·옆돌기)는 규칙 쪽 <see cref="EnemyTactics"/> 가 고르고,
    /// 엄폐 자리 찾기와 그 행동은 EnemyAI.Tactics.cs 에 있다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class EnemyAI : Actor
    {
        public enum State
        {
            Patrol,
            Investigate,
            Combat,
            Search,
            /// <summary>동료가 보러 간 동안 자리를 지키며 그쪽을 겨눈다.</summary>
            Guard,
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
        /// <summary>근접 무기 칸(3번)에 찬 근접 무기 (총검으로 끼웠으면 null, 총에 붙어 있다).</summary>
        ItemInstance m_MeleeItem;
        float m_NextMelee;
        // 방어구 세 자리 (성능만, 겉모습은 바꾸지 않는다)
        ItemInstance m_Armor;
        ItemInstance m_Helmet;
        ItemInstance m_Boots;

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

        protected override ItemInstance ArmorFor(BodyPartType part)
        {
            var slot = ArmorLogic.SlotFor(part);
            return slot == ArmorSlot.Head ? m_Helmet : slot == ArmorSlot.Body ? m_Armor : null;
        }

        public static EnemyAI Spawn(Transform parent, Vector3 position, System.Random rng, EnemyKind kind)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas)) return null;
            string name = EnemyDatabase.Get(kind).Name;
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

            var def = EnemyDatabase.Get(kind);
            float hp = def.Health;
            m_ViewRange = def.ViewRange;
            m_DamageMul = def.DamageMul;
            m_Skill = def.Skill + (def.SkillRandom > 0f ? (float)rng.NextDouble() * def.SkillRandom : 0f);
            m_CombatSpeed = def.CombatSpeed;
            m_Grenades = def.Grenades;
            Health = new HealthModel(hp);
            m_DamageMul *= GameSettings.EnemyDamageMul;

            string weaponId = def.PickWeapon(rng.Next(100));
            if (ItemDatabase.Get(weaponId)?.Weapon != null)
            {
                m_Weapon = ItemDatabase.Create(weaponId);
                m_Weapon.Durability = Repair.GunMax * Random.Range(0.4f, 0.92f);
                // 정예와 저격수는 부착물을 단 총을 든다 (쓰러뜨리면 그대로 얻는다). 맞지 않는 부착물은 건너뛴다
                void Try(string id)
                {
                    var a = ItemDatabase.Create(id);
                    var at = a != null ? WeaponRules.FreeSlot(m_Weapon, a) : null;
                    if (at.HasValue) m_Weapon.AttachAt(a, at.Value);
                }
                if (kind == EnemyKind.Sniper) { { float sc = Random.value; Try(sc < 0.6f ? "att_scope" : sc < 0.92f ? "att_scope8" : "att_scope16"); } if (Random.value < 0.5f) Try("att_stock_cheek"); if (Random.value < 0.4f) Try("att_bipod"); }
                if (kind == EnemyKind.Elite)
                {
                    if (m_Weapon.Def.Weapon.Class == WeaponClass.SG) Try(Random.value < 0.5f ? "att_choke" : "att_duckbill");
                    else { float mz = Random.value; Try(mz < 0.4f ? "att_suppressor" : mz < 0.8f ? "att_comp" : "att_flash"); }
                    { float op = Random.value; Try(op < 0.45f ? "att_dot" : op < 0.75f ? "att_holo" : "att_scope2"); }
                    if (Random.value < 0.5f) Try(Random.value < 0.5f ? "att_stock_fixed" : "att_stock_fold");
                    if (Random.value < 0.4f)
                    {
                        Try(Random.value < 0.5f ? "att_hg_short" : "att_hg_std");
                        Try(Random.value < 0.5f ? "att_fg_vert" : "att_fg_angle");
                        Try(RaidWorld.Current != null && RaidWorld.Current.IsNight ? "att_light" : "att_laser");
                    }
                }
                else if (kind == EnemyKind.Boss)
                {
                    Try("att_comp");
                    Try("att_dot");
                    Try("att_mag");
                    Try("att_hg_long");
                    Try("att_fg_vert");
                    Try("att_light");
                }
                else if (kind == EnemyKind.Soldier && Random.value < 0.12f)
                    Try(m_Weapon.Def.Weapon.Class == WeaponClass.SG ? "att_choke" : Random.value < 0.6f ? "att_comp" : "att_flash");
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

            // 근접 무기 (지도 배치 난수를 건드리지 않도록 엔진 난수로). 총검이 되는 칼은 총검 자리가 있는 총에 끼우기도 한다
            if (def.MeleeChance > 0 && Random.Range(0, 100) < def.MeleeChance)
            {
                m_MeleeItem = ItemDatabase.Create(def.PickMelee(Random.Range(0, 100)));
                var bslot = m_MeleeItem != null && m_Weapon != null ? WeaponRules.FreeSlot(m_Weapon, m_MeleeItem) : null;
                if (bslot.HasValue && Random.Range(0, 100) < def.BayonetChance)
                {
                    m_Weapon.AttachAt(m_MeleeItem, bslot.Value);
                    m_Weapon.OverflowAmmo = 0;
                    m_MeleeItem = null;
                }
            }

            if (kind == EnemyKind.Elite || kind == EnemyKind.Boss)
            {
                m_Armor = ItemDatabase.Create(kind == EnemyKind.Boss ? "arm_body_t3" : "arm_body_t2");
                m_Helmet = ItemDatabase.Create("arm_head_t3");
                m_Boots = ItemDatabase.Create(kind == EnemyKind.Boss ? "arm_feet_t3" : "arm_feet_t2");
            }
            else if (kind == EnemyKind.Soldier)
            {
                if (rng.Next(100) < 22) m_Armor = ItemDatabase.Create("arm_body_t1");
                if (rng.Next(100) < 15) m_Helmet = ItemDatabase.Create("arm_head_t1");
                // 신발은 지도 배치 난수를 건드리지 않도록 엔진 난수로
                if (Random.value < 0.2f) m_Boots = ItemDatabase.Create("arm_feet_t1");
            }

            var palette = kind == EnemyKind.Boss ? DollVisual.BossPalette() : DollVisual.EnemyPalette(rng, kind == EnemyKind.Elite);
            // 차림은 난수를 쓰지 않고 선 자리와 실제로 지닌 것으로 정한다 (규칙의 EnemyWardrobe)
            palette.Dress = EnemyWardrobe.Pick(RaidWorld.Current != null ? RaidWorld.Current.Map?.Id : null, transform.position.x, transform.position.z,
                new EnemyKit { Kind = kind, Weapon = m_Weapon, Melee = m_MeleeItem, Body = m_Armor, Head = m_Helmet, Feet = m_Boots, Grenades = m_Grenades });
            // 육체는 적 종류의 규칙으로 뽑는다 (종류를 구분하는 모습은 고정). 멀리서 보이므로 작은 부위는 생략
            var body = EnemyDatabase.Get(kind).Body?.Roll(rng);
            Visual = DollVisual.Build(transform, this, body, palette, false);
            if (kind == EnemyKind.Boss) Visual.Model.localScale *= 1.12f;
            Visual.SetWeapon(m_Weapon?.Def, m_Weapon);
            Visual.SetBlade(kind == EnemyKind.Rusher);
            if (kind == EnemyKind.Bomber) BuildBombPack();

            // 응급 처치 도구 (지도 배치 난수를 건드리지 않도록 엔진 난수를 쓴다)
            m_Meds = kind == EnemyKind.Boss ? 2 : kind == EnemyKind.Elite ? 1
                : kind == EnemyKind.Soldier && Random.value < 0.4f ? 1 : 0;

            Noise.Emitted += OnNoise;
            Noise.Exposed += OnExposed;
            m_NextThink = Time.time + (float)rng.NextDouble() * 0.3f;
            EnterPatrol();
            if (kind == EnemyKind.Sniper) m_PatrolRadius = 5f;
            if (kind == EnemyKind.Boss) m_PatrolRadius = 7f;
        }

        void OnDestroy() { Noise.Emitted -= OnNoise; Noise.Exposed -= OnExposed; }

        /// <summary>예광탄 궤적을 봤다: 쏜 자리를 오차 없이 알고, 교전 중이 아니면 서둘러 그리로 간다.</summary>
        void OnExposed(Vector3 pos, float radius, Actor source)
        {
            if (IsDead || source == null || source.Team == Team || Blind) return;
            if (Vector3.Distance(pos, transform.position) > radius) return;
            if (Current == State.Combat)
            {
                if (!m_TargetVisible && source == m_Target) { m_LastKnown = pos; m_LastHeard = Time.time; }
                return;
            }
            Hear(pos, Mathf.Max(radius, 20f));
        }

        // ── 감각 ────────────────────────────────

        void OnNoise(Vector3 pos, float radius, Actor source, float guessErrorMul)
        {
            if (IsDead || source == null || source.Team == Team) return;
            if (RaidWorld.Current != null) radius *= WeatherRules.Hearing(RaidWorld.Current.Weather); // 비·바람 소리에 묻힌다
            float d = Vector3.Distance(pos, transform.position);
            if (d > radius) return;
            // 들은 자리는 멀고 작은 소리일수록 부정확하다 (소염기로 불꽃을 줄인 총은 더)
            var off = Random.insideUnitCircle * EnemyTactics.HearingError(d, radius) * guessErrorMul;
            Vector3 guess = pos + new Vector3(off.x, 0f, off.y);
            if (Current == State.Combat)
            {
                // 교전 중 상대가 안 보이면 소리로 자리를 짐작한다
                if (!m_TargetVisible && source == m_Target)
                {
                    m_LastKnown = guess;
                    m_LastHeard = Time.time;
                }
                return;
            }
            if (!GuardInstead(pos, guess, radius)) Hear(guess, radius);
        }

        /// <summary>소리를 들었다: 처음이면 멈춰 그쪽을 바라보며 귀 기울이다가 살피러 간다.</summary>
        void Hear(Vector3 guess, float radius)
        {
            bool loud = radius >= 20f;
            if (Current == State.Investigate && Time.time >= m_MoveAfter)
            {
                // 이미 살피러 가는 중이면 목적지만 고친다 (발소리마다 멈추지 않게)
                StopBodyCheck();
                m_LookAt = guess;
                m_LastKnown = guess;
                if (loud) m_Agent.speed = Mathf.Max(m_Agent.speed, HurrySpeed);
                MoveTo(guess);
                m_StateUntil = Mathf.Max(m_StateUntil, Time.time + 12f);
                return;
            }
            if (Current == State.Investigate) { StopBodyCheck(); m_LookAt = guess; m_LastKnown = guess; return; }
            Investigate(guess, EnemyTactics.ListenPause(radius, Random.value), loud);
        }

        Actor FindTarget()
        {
            if (TestCalm) return null;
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
            float clear = RaidWorld.Current != null ? WeatherRules.Sight(RaidWorld.Current.Weather) : 1f; // 안개·눈보라
            float range = m_ViewRange * a.Visibility * clear;
            if (Current == State.Combat) range = Mathf.Max(range, m_ViewRange * 0.8f * clear);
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
                    EnterCombat(EnemyTactics.ReactionTime(m_Skill, GameSettings.EnemyReactionMul, Random.value, false));
                    SpottedAt = Time.time;
                    AlertAllies(m_LastKnown);
                }
                else if (!wasVisible)
                {
                    m_ReactAt = Mathf.Max(m_ReactAt, Time.time + EnemyTactics.ReactionTime(m_Skill, GameSettings.EnemyReactionMul, Random.value, true));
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

        const float HurrySpeed = 3.1f;
        const float RunSpeed = 4.7f;

        void EnterPatrol()
        {
            Current = State.Patrol;
            m_Agent.speed = 1.6f;
            m_Agent.updateRotation = true;
            m_WantCrouch = false;
            m_WaitUntil = Time.time + Random.Range(0.5f, 3f);
        }

        /// <summary>그 자리를 살피러 간다 (동료의 알림이나 소리). 곧장 서둘러 간다.</summary>
        public void Investigate(Vector3 pos) => Investigate(pos, 0f, true);

        /// <summary>pause 초 동안 멈춰 그쪽을 바라본 뒤 살피러 간다. hurried 면 서둘러, 아니면 조심스레 걷는다.</summary>
        void Investigate(Vector3 pos, float pause, bool hurried)
        {
            if (IsDead || Current == State.Combat) return;
            Current = State.Investigate;
            bool melee = Kind == EnemyKind.Rusher || Kind == EnemyKind.Bomber;
            m_Agent.speed = melee ? 3.4f : hurried ? HurrySpeed : 1.9f;
            m_Agent.updateRotation = true;
            m_WantCrouch = false;
            StopBodyCheck();
            m_LookAt = pos;
            m_LastKnown = pos;
            m_MoveAfter = Time.time + pause;
            if (pause > 0f) StopMoving(); else MoveTo(pos);
            m_StateUntil = Time.time + 20f + pause;
        }

        void EnterCombat(float reaction)
        {
            Current = State.Combat;
            m_Agent.speed = m_CombatSpeed;
            m_Agent.updateRotation = Kind == EnemyKind.Rusher || Kind == EnemyKind.Bomber;
            m_ReactAt = Time.time + reaction;
            m_SightTime = 0f;
            m_NextStrafe = Time.time + Random.Range(0.5f, 1.5f);
            ResetTactics();
        }

        void EnterSearch()
        {
            Current = State.Search;
            m_Agent.speed = 2.2f;
            m_Agent.updateRotation = true;
            m_WantCrouch = false;
            m_StateUntil = Time.time + Random.Range(10f, 16f);
            m_WaitUntil = 0f;
            ReleaseCover();
            // 먼저 마지막으로 보거나 들은 자리를 확인하러 간다
            m_SearchFirst = (m_LastKnown - transform.position).sqrMagnitude > 2f * 2f && MoveTo(m_LastKnown);
        }

        bool SetDestination(Vector3 p)
        {
            if (!m_Agent.isOnNavMesh) return false;
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas))
            {
                m_Dest = hit.position;
                m_HasDest = true;
                return m_Agent.SetDestination(hit.position);
            }
            return false;
        }

        /// <summary>목적지가 거의 같으면 길을 다시 찾지 않는다 (제자리에서 떠는 일 방지).</summary>
        bool MoveTo(Vector3 p)
        {
            if (m_HasDest && (m_Agent.hasPath || m_Agent.pathPending))
            {
                Vector3 d = p - m_Dest;
                d.y = 0f;
                if (d.sqrMagnitude < 0.5f * 0.5f) return true;
            }
            return SetDestination(p);
        }

        void StopMoving()
        {
            if (m_Agent.isOnNavMesh && (m_Agent.hasPath || m_Agent.pathPending)) m_Agent.ResetPath();
            m_HasDest = false;
        }

        bool Arrived => !m_Agent.pathPending && m_Agent.remainingDistance <= m_Agent.stoppingDistance + 0.3f;

        /// <summary>몸을 그쪽으로 돌린다 (길찾기가 몸을 돌리지 않을 때).</summary>
        void FaceToward(Vector3 point, float dt, float degPerSec = 420f)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), dt * degPerSec);
        }

        // ── 매 프레임 ────────────────────────────

        /// <summary>개발용 (화면 찍기 도구): 싸우지 않고 그 자리에 웅크려 응급 처치 동작만 되풀이한다.</summary>
        public bool TestHealPose;

        void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            Health.Tick(dt);
            if (Health.IsDead) { CheckDeathFromTick(); return; }
            StickToGround(dt);
            if (TestHealPose)
            {
                if (m_Agent.isOnNavMesh) m_Agent.isStopped = true;
                Visual.SetMoveVelocity(Vector3.zero);
                Visual.SetCrouch(true);
                Visual.SetAiming(false);
                Visual.SetHealing(true);
                // 손과 붕대가 보이도록 주인공 쪽을 본다
                var who = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
                if (who != null)
                {
                    var to = who.transform.position - transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
                }
                return;
            }

            // 주인공에게서 아주 멀어졌고 싸우던 중도 아니면 쉰다 (큰 지도에서 보이지 않는 적의 계산을 아낀다)
            if (Resting()) return;

            if (Time.time >= m_NextThink)
            {
                m_NextThink = Time.time + 0.15f;
                Think();
            }
            LookForBodies();
            if (Kind == EnemyKind.Bomber) { UpdateBombFuse(); if (IsDead) return; }

            if (m_Gun != null && m_Gun.Tick()) Sfx.ReloadDone(Visual, transform.position, false);
            if (m_TargetVisible) m_SightTime += dt; else m_SightTime = 0f;
            DodgeGrenades();
            if (m_DodgeUntil > 0f && Time.time >= m_DodgeUntil)
            {
                // 피하느라 달리던 빠르기를 되돌린다 (저격수처럼 스스로 빠르기를 다시 정하지 않는 적이 계속 달리지 않게)
                m_DodgeUntil = 0f;
                if (Current == State.Combat) m_Agent.speed = m_CombatSpeed;
            }

            // 순찰이 아니게 되면 하던 일을 그 자리에서 놓는다
            if (Current != State.Patrol && m_Act != LifeAct.None) DropLife();
            m_Slide = Vector3.zero;
            switch (Current)
            {
                case State.Patrol: UpdatePatrol(dt); break;
                case State.Investigate: UpdateInvestigate(dt); break;
                case State.Combat: UpdateCombat(dt); break;
                case State.Search: UpdateSearch(dt); break;
                case State.Guard: UpdateGuard(dt); break;
            }

            KeepDistance(dt);
            CheckStuck(dt, new Vector3(m_Agent.velocity.x, 0f, m_Agent.velocity.z).magnitude);
            KeepApart(dt);
            var going = m_Agent.velocity + m_BackStep;
            float speed = new Vector3(going.x, 0f, going.z).magnitude;

            // 웅크리기는 멈춰 있을 때만 (움직이기 시작하면 일어선다)
            SetCrouched(m_WantCrouch && speed < 0.8f);
            UpdateRestPose(dt);
            Visual.SetMoveVelocity(going + m_Slide);
            Visual.SetHealing(Healing); // 숨으러 가는 동안에는 총을 든다
            Visual.SetAiming(Current == State.Combat && !m_Crouched && speed < RunSpeed - 0.6f
                && (m_TargetVisible || m_Hunting || m_Peeking)
                || (Current == State.Guard || (Current == State.Patrol && m_Act == LifeAct.Look && Wary)) && m_Gun != null && !m_Gun.IsReloading); // 지키거나 경계하며 둘러볼 때

            // 발소리 (빠를수록 크고 잦다)
            if (speed > 0.5f)
            {
                m_StepTimer -= dt * (speed / 3.2f);
                if (m_StepTimer <= 0f)
                {
                    m_StepTimer = 0.4f;
                    // 신발이 발소리 크기를 정한다 (조용한 신발을 신은 적은 덜 들린다)
                    float stepMul = m_Boots?.Def.Armor?.StepNoiseMul ?? 1f;
                    Sfx.Footstep(transform.position, Mathf.Min(1f, Mathf.Clamp(speed / 4f, 0.3f, 0.95f) * stepMul), false);
                }
            }
        }

        float m_StepTimer;
        const float RestRange = 190f;
        float m_NextRest;
        bool m_Resting;

        bool Resting()
        {
            if (Time.time < m_NextRest) return m_Resting;
            m_NextRest = Time.time + 0.5f;
            var world = RaidWorld.Current;
            var player = world != null ? world.Player : null;
            bool rest = player != null && Current == State.Patrol && (player.transform.position - transform.position).sqrMagnitude > RestRange * RestRange;
            if (rest != m_Resting)
            {
                m_Resting = rest;
                if (m_Agent.isOnNavMesh) m_Agent.isStopped = rest;
                Visual.SetMoveVelocity(Vector3.zero);
                Visual.gameObject.SetActive(!rest);
            }
            return rest;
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
                    m_WantCrouch = false;
                    DropLife();
                    StopBodyCheck(); // 쪼그려 살피던 자세 그대로 미끄러지지 않게
                    ReleaseCover();
                    m_DodgeUntil = Time.time + 1.6f;
                    if (Current == State.Combat) m_Agent.speed = Mathf.Max(m_Agent.speed, RunSpeed);
                    SetDestination(transform.position + d.normalized * 7f);
                    return;
                }
            }
        }

        void UpdatePatrol(float dt)
        {
            if (UpdateLife(dt)) return;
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
                // 가끔은 멈춘 곳에서 잠깐 쉬었다 간다
                if (!m_RoamRested && Random.value < 0.45f)
                {
                    m_RoamRested = true;
                    m_Home = transform.position;
                    if (StartLife()) return;
                }
                m_RoamRested = false;
                // 분대장: 잠깐 멈췄다가 지도 다른 곳으로 이동
                m_WaitUntil = Time.time + Random.Range(2f, 7f);
                // (큰 지도에서는 지금 자리에서 걸어갈 만한 곳. 끝없이 멀어지지 않게 담장 안으로)
                float lim = RaidWorld.HalfSize - 20f;
                m_Home = new Vector3(Mathf.Clamp(transform.position.x + Random.Range(-70f, 70f), -lim, lim), 0,
                    Mathf.Clamp(transform.position.z + Random.Range(-70f, 70f), -lim, lim));
                SetDestination(m_Home);
                return;
            }
            if (Arrived)
            {
                if (StartLife()) return;
                if (Random.value < 0.5f || Kind == EnemyKind.Sniper) { m_WaitUntil = Time.time + Random.Range(1.5f, 6f); }
                else SetDestination(m_Home + Random.insideUnitSphere * m_PatrolRadius);
                if (Kind == EnemyKind.Sniper && Arrived) transform.rotation *= Quaternion.Euler(0, Random.Range(-90f, 90f), 0);
            }
        }

        void UpdateInvestigate(float dt)
        {
            if (Time.time < m_MoveAfter)
            {
                // 멈춰서 소리 난 쪽을 바라본다
                FaceToward(m_LookAt, dt, 300f);
                return;
            }
            if (CheckBody(dt)) return;
            if (!m_HasDest) MoveTo(m_LookAt);
            if ((Arrived && !m_Agent.pathPending) || Time.time > m_StateUntil) EnterSearch();
        }

        void UpdateSearch(float dt)
        {
            if (Time.time > m_StateUntil) { CalmDown(); return; }
            if (Time.time < m_WaitUntil)
            {
                // 멈춘 동안 둘레를 둘러본다
                FaceToward(m_LookAt, dt, 160f);
                return;
            }
            if (m_SearchMove)
            {
                m_SearchMove = false;
                SetDestination(m_LastKnown + Random.insideUnitSphere * 9f);
                return;
            }
            if (Arrived)
            {
                // 멈춰 둘러본 뒤 근처 다른 곳으로. 마지막 자리에 닿으면 조금 더 오래 둘러본다
                m_WaitUntil = Time.time + (m_SearchFirst ? Random.Range(1.8f, 3f) : Random.Range(0.8f, 2.5f));
                m_SearchFirst = false;
                m_SearchMove = true;
                var look = Quaternion.Euler(0, Random.Range(-150f, 150f), 0) * transform.forward;
                m_LookAt = transform.position + look * 5f;
            }
        }

        void UpdateCombat(float dt)
        {
            if (m_Target == null || m_Target.IsDead)
            {
                EnterSearch();
                return;
            }

            // 총이 없는 적(모드에서 무기를 비웠거나 이름표가 틀림)은 달려들어 휘두른다
            if (Kind == EnemyKind.Rusher || (m_Gun == null && Kind != EnemyKind.Bomber))
            {
                UpdateRusher();
                return;
            }
            if (Kind == EnemyKind.Bomber)
            {
                UpdateBomber();
                return;
            }
            if (Kind == EnemyKind.Sniper)
            {
                UpdateSniper(dt);
                return;
            }
            UpdateTactics(dt);
        }

        /// <summary>저격수: 거의 움직이지 않고, 너무 가까우면 물러난다.</summary>
        void UpdateSniper(float dt)
        {
            Vector3 toTarget = m_Target.transform.position - transform.position;
            float dist = toTarget.magnitude;
            Vector3 flat = new Vector3(toTarget.x, 0, toTarget.z);
            if (m_TargetVisible)
            {
                FaceToward(m_Target.transform.position, dt);
                if (dist < 12f && Time.time >= m_NextStrafe)
                {
                    m_NextStrafe = Time.time + 2f;
                    SetDestination(transform.position - flat.normalized * 8f);
                }
                else if (Aside != 0 && Time.time >= m_NextStrafe)
                {
                    // 동료가 사선을 막고 서 있으면 옆으로 조금 비켜선다
                    m_NextStrafe = Time.time + 2f;
                    SetDestination(transform.position + Vector3.Cross(Vector3.up, flat.normalized) * (2.5f * Aside));
                }
                else if (dist >= 12f && m_Agent.hasPath && Arrived) StopMoving();
                TryShoot(dist);
                return;
            }
            if (Time.time - m_LastSeen > 12f) EnterSearch();
            if (m_Gun.Item.LoadedAmmo < m_Gun.Stats.MagazineSize / 2 && m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
        }

        /// <summary>목표와 몸이 겹치면 옆으로 밀려난다 (길찾기 일꾼끼리는 비켜 가지만 주인공은 피하지 않는다).</summary>
        void KeepApart(float dt)
        {
            if (m_Target == null || m_Target.IsDead || !m_Agent.isOnNavMesh) return;
            var off = transform.position - m_Target.transform.position;
            if (Mathf.Abs(off.y) > 1.2f) return;
            off.y = 0f;
            float d = off.magnitude;
            if (d >= 0.62f) return;
            var dir = d > 0.02f ? off / d : transform.right;
            m_Agent.Move(dir * Mathf.Min(0.62f - d, 2.5f * dt));
        }

        void UpdateRusher()
        {
            Vector3 to = m_Target.transform.position - transform.position;
            float dist = new Vector3(to.x, 0, to.z).magnitude;
            if (!m_TargetVisible && Time.time - m_LastSeen > 6f) { EnterSearch(); return; }
            // 때릴 수 있는 거리(1.6m)에 들면 멈춘다: 끝까지 걸어가면 몸이 겹친다
            if (m_TargetVisible && dist < 1.05f) StopMoving();
            else SetDestination(m_TargetVisible ? m_Target.transform.position : m_LastKnown);
            if (dist < 2.2f && m_TargetVisible)
            {
                var flat = new Vector3(to.x, 0, to.z);
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            }
            // 벽 너머로는 때리지 못한다 (근접 공격 판정 MeleeStrike 와 같은 규칙)
            if (dist < 1.6f && Time.time >= m_NextShot && Time.time >= m_ReactAt && Ballistics.ClearLine(ChestPosition, m_Target.ChestPosition))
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
            // 윗몸에 달아 숙이거나 쓰러질 때 함께 움직인다
            var back = Visual.Back;
            var pack = Prim.Box(back, new Vector3(0, 1.1f, -0.26f) - back.localPosition, new Vector3(0.36f, 0.42f, 0.18f), new Color(0.55f, 0.15f, 0.12f), false, "폭탄");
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
            if (Time.time >= m_NextBeep) { m_NextBeep = Time.time + 0.18f; Sfx.Play(Sfx.BombBeep, transform.position, 1f); }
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

        /// <summary>
        /// 가까이 붙은 대상을 근접 공격한다 (총검, 또는 근접 무기 칸의 보조무기 근접 무기). 휘둘렀으면 true.
        /// 주무기 근접 무기는 손에 들어야 휘두르므로 적은 쓰지 않는다 (쓰러뜨리면 얻는다).
        /// </summary>
        bool TryMelee(float dist)
        {
            if (m_Target == null || !m_TargetVisible || Time.time < m_ReactAt || Time.time < m_NextMelee) return false;
            var atk = MeleeLogic.ForKey(m_Weapon, m_MeleeItem);
            if (atk == null || dist > atk.Range + 0.25f) return false;
            m_NextMelee = Time.time + atk.Interval * Random.Range(1.3f, 1.8f);
            m_NextShot = Mathf.Max(m_NextShot, Time.time + 0.35f);
            m_Gun?.CancelReload();
            if (atk.Quick) Visual.FlashMelee(atk.Weapon.Def, 0.35f);
            else Visual.Swing();
            Vector3 fwd = m_Target.transform.position - transform.position;
            MeleeStrike.Swing(this, fwd, atk, m_DamageMul, m_Target, out _);
            return true;
        }

        void TryShoot(float dist)
        {
            if (TryMelee(dist)) return;
            if (Time.time < m_ReactAt || Time.time < m_NextShot) return;
            if (m_Crouched) return; // 웅크려 숨은 동안은 쏘지 않는다 (일어서서 쏜다)
            if (m_Gun.IsReloading) return;
            if (m_Gun.Item.LoadedAmmo <= 0)
            {
                if (m_Gun.StartReload(n => n, 999)) Sfx.Reload(m_Gun, Visual, transform, false);
                return;
            }
            if (HoldForMate()) return; // 동료가 사선에 있다
            if (!m_Gun.Trigger(true, true, out _)) return;
            m_Gun.Trigger(false, false, out _);

            var s = m_Gun.Stats;
            bool moving = m_Agent.velocity.sqrMagnitude > 1f;
            float errDeg = EnemyTactics.AimError(m_SightTime, m_Skill, Kind == EnemyKind.Sniper, GameSettings.EnemyAimErrorMul, moving);
            var targetActor = m_Target;
            Vector3 aim = Random.value < 0.08f * m_Skill ? targetActor.EyePosition : targetActor.ChestPosition;
            if (targetActor is PlayerController pc)
            {
                if (pc.IsSprinting) errDeg *= 1.4f;
                if (pc.IsCrouching) errDeg *= 1.15f;
            }
            if (RaidWorld.Current != null) errDeg *= Mathf.Lerp(1f, 1.3f, RaidWorld.Current.Darkness);
            if (Dazzled) errDeg *= 2.2f; // 전술 손전등에 눈이 부심
            float errMeters = Mathf.Tan(errDeg * Mathf.Deg2Rad) * dist;
            aim += Random.insideUnitSphere * errMeters;

            Vector3 origin = transform.position + Vector3.up * PlayerController.GunHeight;
            Ballistics.Fire(this, origin, aim, s, m_Gun.HeatSpreadMul, m_DamageMul, new Color(1f, 0.5f, 0.4f, 0.9f), null);
            Fx.FireWeapon(Visual, false);
            Sfx.Gunshot(Visual, Visual.Muzzle.position, false, s.FireInterval);
            Visual.Kick(Visual.GunPower);

            if (s.Automatic)
            {
                if (m_BurstLeft <= 0) m_BurstLeft = Random.Range(3, 7);
                m_BurstLeft--;
                m_NextShot = m_BurstLeft > 0 ? FireClock.Next(m_NextShot, Time.time, Time.deltaTime, s.FireInterval * 1.15f) : Time.time + Random.Range(0.45f, 1f);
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
            // 같은 편의 폭발에 다쳤다고 같은 편을 쫓지 않는다
            if (attacker.Team == Team) return;
            m_LastKnown = attacker.transform.position;
            m_LastSeen = Time.time;
            m_LastHurt = Time.time;
            if (Current == State.Combat && !r.Killed) OnHurtInCombat(); // 쓰러졌으면 하던 치료를 그대로 둔다 (잔해에서 뜯은 도구를 뺀다)
            if (Current != State.Combat)
            {
                EnterCombat(EnemyTactics.ReactionTime(m_Skill, GameSettings.EnemyReactionMul, Random.value, true));
                Vector3 flat = attacker.transform.position - transform.position;
                flat.y = 0;
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
                AlertAllies(m_LastKnown);
            }
        }

        protected override void OnDeath(Actor killer)
        {
            Noise.Emitted -= OnNoise;
            bool healing = Healing;
            DropLife();
            TellMatesOfDeath();
            ReleaseCover();
            if (Kind == EnemyKind.Bomber && !m_Exploded) Detonate();
            if (m_Agent.isOnNavMesh) m_Agent.isStopped = true;
            m_Agent.enabled = false;
            var body = GetComponent<CapsuleCollider>();
            if (body != null) body.enabled = false;

            var loot = gameObject.AddComponent<LootContainer>();
            var rng = new System.Random(GetInstanceID() ^ (int)(Time.time * 1000));
            var def = EnemyDatabase.Get(Kind);
            string lootName = def.CorpseName;
            float richness = def.LootRichness;
            if (RaidWorld.Current != null) richness *= RaidWorld.Current.Map.LootRichness;
            // 꼭 나와야 하는 것 → 지니고 있던 장비 → 무작위 전리품 순서로 넣는다 (무작위 전리품이 자리를 먼저 차지하지 않게)
            loot.Init(ContainerKind.EnemyBody, rng, richness, false, lootName);
            if (Kind == EnemyKind.Boss) LootTable.PlaceInCorner(loot.Grid, ItemDatabase.Create("val_crown"));
            int cores = Kind == EnemyKind.Boss ? 2 : Kind == EnemyKind.Elite ? 1 : 0;
            for (int i = 0; i < cores; i++) LootTable.PlaceInCorner(loot.Grid, ItemDatabase.Create("val_core"));
            if (m_Gun != null)
            {
                m_Gun.CancelReload();
                loot.Grid.TryAdd(m_Weapon);
                loot.Grid.TryAdd(ItemDatabase.Create(AmmoLogic.LoadedId(m_Weapon), Random.Range(8, 36)));
            }
            if (Kind == EnemyKind.Rusher) loot.Grid.TryAdd(ItemDatabase.Create("mat_joint", Random.Range(1, 3)));
            if (Kind == EnemyKind.Bomber) loot.Grid.TryAdd(ItemDatabase.Create("mat_powder", Random.Range(1, 3)));
            if (m_MeleeItem != null) loot.Grid.TryAdd(m_MeleeItem);
            if (m_Armor != null) loot.Grid.TryAdd(m_Armor);
            if (m_Helmet != null) loot.Grid.TryAdd(m_Helmet);
            if (m_Boots != null) loot.Grid.TryAdd(m_Boots);
            if (m_Grenades > 0) loot.Grid.TryAdd(ItemDatabase.Create("thr_frag", m_Grenades));
            // 쓰지 못한 응급 처치 도구 (치료하던 중이면 뜯은 하나는 빠진다)
            int meds = EnemyTactics.CorpseMeds(m_Meds, healing);
            for (int i = 0; i < meds; i++) loot.Grid.TryAdd(ItemDatabase.Create(EnemyTactics.MedItem));
            LootTable.Fill(loot.Grid, ContainerKind.EnemyBody, rng, richness);
        }
    }
}
