using System;
using Dollcov.Core.Enemies;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 플레이어 대원. 이동, 조준, 사격, 근접 공격, 재장전, 의료품 사용, 상호작용을 맡는다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : Actor
    {
        public const float GunHeight = 1.12f;
        const float WalkSpeed = 3.6f;
        const float SprintSpeed = 5.9f;
        const float SlowSpeed = 1.7f;
        const float InteractRange = Dollcov.Core.Progress.NoteLogic.CrateReach;

        public Loadout Loadout { get; private set; }
        public TopDownCamera Cam;
        public EquipSlot ActiveSlot { get; private set; } = EquipSlot.Primary1;
        public Gun CurrentGun { get; private set; }
        /// <summary>든 총에 달린 하부 무기(유탄발사기·산탄총). 없으면 null.</summary>
        public Gun UnderGun { get; private set; }
        /// <summary>부착 무기 키로 하부 무기로 바꿔 쏘는 중.</summary>
        public bool UnderActive { get; private set; }
        /// <summary>지금 방아쇠를 당기면 쏘는 총 (하부 무기로 바꿨으면 하부 무기).</summary>
        public Gun ActiveGun => UnderActive && UnderGun != null ? UnderGun : CurrentGun;
        /// <summary>정조준에 들어간 정도 0~1 (총 무게와 부착물이 정한 시간에 걸쳐 오른다).</summary>
        public float AimAmount { get; private set; }
        /// <summary>양각대를 펼쳤다 (앉아서 멈춰 있음).</summary>
        public bool BipodDeployed { get; private set; }
        /// <summary>손에 든 근접 무기 (총을 들었으면 null).</summary>
        public ItemInstance CurrentMelee { get; private set; }
        /// <summary>근접 공격 키로 지금 할 수 있는 공격 (손에 든 근접 무기·총검, 또는 3번 칸의 보조무기 근접 무기). 없으면 null.</summary>
        public MeleeAttack MeleeReady => MeleeLogic.ForKey(m_GunItem, Loadout?.Get(EquipSlot.Melee));
        public Vector3 AimPoint { get; private set; }
        public bool InputBlocked;
        /// <summary>개발용 (화면 찍기 도구): 살아 있는 동안 마우스 대신 이 상대의 가슴을 겨눈다.</summary>
        public Actor TestAimTarget;
        int m_GunLook;
        float m_Weight, m_NextWeigh;
        /// <summary>들고 있는 무게(킬로그램). 0.5초마다 다시 잰다.</summary>
        public float CarriedWeight => m_Weight;
        public bool Overloaded => m_Weight > Loadout.HeavyLimit + m_CarryBonus;
        /// <summary>느려지기 시작하는 무게 (힘 능력치 반영).</summary>
        public float LightLimit => Loadout.LightLimit + m_CarryBonus;
        public bool IsSprinting { get; private set; }
        public const float MaxStamina = 100f;
        /// <summary>달리기 체력. 다 쓰면 25까지 회복될 때까지 달릴 수 없다.</summary>
        public float Stamina { get; private set; } = MaxStamina;
        public bool Exhausted { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool FlashlightOn { get; private set; }
        public int Kills;
        public int EliteKills;
        public int BossKills;
        public int KillXp;

        public ItemInstance UsingItem { get; private set; }
        /// <summary>이번 출격에서 총을 쏜 수와 치료를 마친 수 (길잡이가 본다).</summary>
        public int ShotsFired { get; private set; }
        public int TreatmentsDone { get; private set; }
        public float UseProgress => UsingItem == null ? 0f : Mathf.Clamp01(1f - (m_UseEnd - Time.time) / Mathf.Max(0.05f, m_UseDuration));
        float m_UseDuration;

        public PlayerProfile Profile { get; private set; }
        /// <summary>이번 출격에서 쌓은 능력치 경험치 (끝날 때 프로필에 더한다).</summary>
        public readonly float[] SkillGain = new float[Skills.Count];
        float m_StaminaMul = 1f, m_CarryBonus, m_MedicMul = 1f, m_SpreadMul = 1f;

        public LootContainer FocusContainer { get; private set; }

        public event Action<LootContainer> InteractRequested;
        public event Action<ShotHit> ShotLanded;
        public event Action Died;

        CharacterController m_Cc;
        ItemInstance m_GunItem;
        ItemInstance m_BackpackShown;
        Light m_Flashlight;
        float m_NextThrow;
        float m_VerticalVelocity;
        float m_UseEnd;
        float m_StepTimer;
        Vector3 m_Velocity;

        protected override ItemInstance ArmorFor(BodyPartType part)
        {
            if (Loadout == null) return null;
            return Loadout.ArmorFor(part);
        }

        float BodyScale => IsCrouching ? 0.68f : 1f;
        public float CurrentGunHeight => GunHeight * BodyScale;
        public override bool IsReloadingGun => ActiveGun != null && ActiveGun.IsReloading;
        /// <summary>먹고 마시는 것은 치료로 보지 않는다.</summary>
        public override bool IsTreating => UsingItem?.Def.Medical != null && UsingItem.Def.Medical.Energy <= 0f && UsingItem.Def.Medical.Hydration <= 0f;
        public override Vector3 EyePosition => transform.position + Vector3.up * 1.47f * BodyScale;
        public override Vector3 ChestPosition => transform.position + Vector3.up * 1.1f * BodyScale;

        /// <summary>적에게 보이는 정도: 웅크리면 덜 보이고, 어두울수록 덜 보이지만 손전등을 켜면 잘 보인다.</summary>
        public override float Visibility
        {
            get
            {
                float v = IsCrouching ? 0.7f : 1f;
                if (RaidWorld.Current != null) v *= Mathf.Lerp(1f, FlashlightOn ? 0.95f : 0.55f, RaidWorld.Current.Darkness);
                // 레이저 빛, 켠 전술 손전등은 눈에 더 띈다
                var w = CurrentGun?.Stats;
                if (w != null)
                {
                    v *= w.VisibilityMul;
                    if (w.HasLight && FlashlightOn) v *= 1.2f;
                }
                return Mathf.Min(v, 1.4f);
            }
        }

        public void RegisterKill(Actor victim)
        {
            Kills++;
            int xp = 100;
            if (victim is EnemyAI e)
            {
                if (e.Kind == EnemyKind.Boss) { BossKills++; EliteKills++; xp = 1500; Notice.Show("우두머리 인형사를 쓰러뜨렸습니다!", new Color(1f, 0.85f, 0.3f), 5f); }
                else if (e.Kind == EnemyKind.Elite) { EliteKills++; xp = 600; }
                else if (e.Kind == EnemyKind.Sniper) xp = 160;
                else if (e.Kind == EnemyKind.Rusher) xp = 80;
                else if (e.Kind == EnemyKind.Bomber) xp = 90;
            }
            KillXp += xp;
        }

        public static PlayerController Spawn(Vector3 position, float yaw, PlayerProfile profile)
        {
            var go = new GameObject("플레이어");
            go.layer = Layers.IgnoreRaycast;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0, 0.85f, 0);
            cc.height = 1.7f;
            cc.radius = 0.28f;
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            var pc = go.AddComponent<PlayerController>();
            pc.Init(profile);
            pc.m_LastGround = position;
            return pc;
        }

        void Init(PlayerProfile profile)
        {
            Team = Team.Player;
            Profile = profile;
            Sfx.Ears = transform;
            m_StaminaMul = Skills.StaminaDrainMul(profile);
            m_CarryBonus = Skills.ExtraCarry(profile);
            m_MedicMul = Skills.MedicTimeMul(profile);
            m_SpreadMul = Skills.SpreadMul(profile);
            Loadout = profile.Loadout;
            Health = new HealthModel { Metabolism = true };
            m_Cc = GetComponent<CharacterController>();
            Visual = DollVisual.Build(transform, this, profile.Body, DollVisual.PlayerPalette(profile.OutfitColorIndex, profile.Wear));
            ActiveSlot = Loadout.FirstWeaponSlot();
            SyncEquipment();
        }

        /// <summary>장비가 바뀌었으면 손에 든 총과 겉모습을 맞춘다.</summary>
        void SyncEquipment()
        {
            var want = Loadout.Get(ActiveSlot);
            if (want == null)
            {
                // 든 칸이 비었으면 1·2·3번 순서로 차 있는 다른 무기 칸을 든다
                var other = Loadout.FirstWeaponSlot();
                if (Loadout.Get(other) != null) { ActiveSlot = other; want = Loadout.Get(other); }
            }
            if (want != m_GunItem)
            {
                CurrentGun?.CancelReload();
                m_GunItem = want;
                CurrentGun = want != null && want.Def.Weapon != null ? new Gun(want) : null;
                CurrentMelee = want != null && want.Def.Melee != null ? want : null;
                if (!GrenadeInHand) ShowHeld();
                m_GunLook = want?.AttachVersion ?? 0;
                RefreshUnder();
                AimAmount = 0f;
            }
            else if (want != null && want.AttachVersion != m_GunLook)
            {
                m_GunLook = want.AttachVersion;
                if (!GrenadeInHand) ShowHeld();
                RefreshUnder();
            }
            // 투척물을 든 모습
            int nadeShow = GrenadeInHand ? ThrowKind : -1;
            if (nadeShow != m_NadeShown || GrenadeAiming != m_NadeAimShown)
            {
                if ((nadeShow >= 0) != (m_NadeShown >= 0))
                {
                    if (nadeShow >= 0) { Visual.SetWeapon(null, null); Visual.SetMelee(null); }
                    else ShowHeld();
                }
                m_NadeShown = nadeShow;
                m_NadeAimShown = GrenadeAiming;
                Visual.SetHeldThrowable(nadeShow >= 0 ? NadeColors[nadeShow] : (Color?)null, GrenadeAiming);
            }
            // 방어구(머리·몸통·신발)는 성능만 맡고 겉모습을 바꾸지 않는다 (겉모습은 의상 profile.Wear)
            var bag = Loadout.Get(EquipSlot.Backpack);
            if (bag != m_BackpackShown)
            {
                m_BackpackShown = bag;
                Visual.SetBackpack(bag != null, bag?.Def);
            }
        }

        /// <summary>손에 든 무기(총 또는 근접 무기)를 겉모습에 맞춘다.</summary>
        void ShowHeld()
        {
            Visual.SetWeapon(m_GunItem?.Def.Weapon != null ? m_GunItem.Def : null, m_GunItem);
            Visual.SetMelee(m_GunItem?.Def.Melee != null ? m_GunItem.Def : null);
        }

        /// <summary>든 총의 하부 무기를 다시 찾는다 (총이나 부착물이 바뀌었을 때).</summary>
        void RefreshUnder()
        {
            var att = WeaponRules.UnderOf(CurrentGun?.Item);
            if (att == null) { UnderGun?.CancelReload(); UnderGun = null; UnderActive = false; return; }
            if (UnderGun != null && UnderGun.Item == att) return;
            UnderGun?.CancelReload();
            UnderGun = new Gun(att, att.Def.Attachment.Under);
            UnderActive = false;
        }

        /// <summary>든 총과 하부 무기의 재장전을 그만둔다.</summary>
        public void CancelReloads()
        {
            CurrentGun?.CancelReload();
            UnderGun?.CancelReload();
        }

        public void SetActiveSlot(EquipSlot slot)
        {
            if (slot == ActiveSlot || Loadout.Get(slot) == null) return;
            ActiveSlot = slot;
            SyncEquipment();
            Sfx.Play(Sfx.Switch, transform.position, 0.7f);
        }

        void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;

            Health.Tick(dt);
            if (Health.IsDead)
            {
                CheckDeathFromTick();
                return;
            }

            SyncEquipment();
            if (m_Flashlight != null && m_FlashGfx != GameSettings.Graphics) FlashShadow();
            if (!InputBlocked)
            {
                if (GameInput.Crouch) SetCrouch(!IsCrouching);
                if (GameInput.Flashlight) SetFlashlight(!FlashlightOn);
                UpdateThrowSelect();
            }
            else m_ThrowHolding = false;
            UpdateMovement(dt);
            UpdateAim(dt);
            UpdateWeapon();
            UpdateMedical();
            UpdateInteraction();
        }

        void UpdateMovement(float dt)
        {
            Vector2 input = InputBlocked ? Vector2.zero : GameInput.Move;
            Vector3 fwd = Cam != null ? Cam.FlatForward : Vector3.forward;
            Vector3 right = Cam != null ? Cam.FlatRight : Vector3.right;
            Vector3 dir = fwd * input.y + right * input.x;

            if (Time.time >= m_NextWeigh)
            {
                m_NextWeigh = Time.time + 0.5f;
                m_Weight = Loadout.TotalWeight();
            }
            // 우클릭 정조준: 총을 들고 있을 때만. 느리게 걷지만 덜 퍼지고 시야가 조준 방향으로 넓어진다
            IsAiming = !InputBlocked && GameInput.AimHeld && CurrentGun != null && !GrenadeInHand && UsingItem == null;
            bool wantSprint = !IsAiming && !InputBlocked && GameInput.Sprint && input.sqrMagnitude > 0.01f && Health.CanSprint && UsingItem == null && !Exhausted && !Overloaded;
            if (wantSprint && IsCrouching)
            {
                SetCrouch(false);
                if (IsCrouching) wantSprint = false; // 머리 위가 막혀 일어서지 못하면 앉은 채로 달리지 않는다
            }
            if (wantSprint)
            {
                float heavy = 1f + Mathf.Max(0f, m_Weight - LightLimit) / 18f;
                Stamina = Mathf.Max(0f, Stamina - 15f * heavy * m_StaminaMul * dt);
                SkillGain[(int)SkillType.Endurance] += dt;
                if (Stamina <= 0f) { Exhausted = true; Sfx.Play2D(Sfx.Breath, 0.5f); }
            }
            else
            {
                float regen = input.sqrMagnitude > 0.01f ? 9f : 16f;
                if (Health.Weak) regen *= 0.45f;
                Stamina = Mathf.Min(MaxStamina, Stamina + regen * dt);
                if (Exhausted && Stamina >= 25f) Exhausted = false;
            }
            IsSprinting = wantSprint;
            bool slow = !InputBlocked && GameInput.Walk;
            float speed = wantSprint ? SprintSpeed : (IsCrouching ? 1.9f : slow ? SlowSpeed : WalkSpeed);
            // 정조준 중 걸음: 총이 무거울수록 느리다 (총과 부착물 무게 합)
            if (IsAiming && !wantSprint) speed *= CurrentGun?.Stats.AimMoveMul ?? 0.65f;
            speed *= Health.MovementMultiplier;
            speed *= Loadout.WeightSpeedFactor(m_Weight - m_CarryBonus);
            speed *= Loadout.MoveSpeedMul; // 신발
            if (m_Weight > LightLimit && input.sqrMagnitude > 0.01f) SkillGain[(int)SkillType.Strength] += dt * 0.6f;
            if (UsingItem != null) speed *= 0.5f;
            if (ActiveGun != null && ActiveGun.IsReloading) speed *= 0.85f;

            Vector3 target = dir * speed;
            m_Velocity = Vector3.MoveTowards(m_Velocity, target, dt * 30f);

            if (m_Cc.isGrounded && m_VerticalVelocity < 0) m_VerticalVelocity = -2f;
            m_VerticalVelocity += Physics.gravity.y * dt;
            m_Cc.Move((m_Velocity + Vector3.up * m_VerticalVelocity) * dt);
            // 바닥을 뚫고 떨어졌으면 마지막으로 서 있던 곳으로 되돌린다
            if (m_Cc.isGrounded) m_LastGround = transform.position;
            else if (transform.position.y < m_LastGround.y - 15f)
            {
                m_Cc.enabled = false;
                transform.position = m_LastGround + Vector3.up * 0.3f;
                m_Cc.enabled = true;
                m_VerticalVelocity = 0f;
            }

            float horizontal = new Vector3(m_Velocity.x, 0, m_Velocity.z).magnitude;
            Visual.SetMoveVelocity(m_Velocity);
            Visual.SetAiming(IsAiming);

            // 발소리
            if (horizontal > 0.5f)
            {
                m_StepTimer -= dt * (horizontal / 3.6f);
                if (m_StepTimer <= 0f)
                {
                    m_StepTimer = 0.38f;
                    bool quiet = !wantSprint && (GameInput.Walk || IsCrouching);
                    // 걸음 세기: 달리기 > 걷기 > 조용히 걷기 > 웅크리기 (조용한 걸음은 적에게 들리지 않는다)
                    // 신발이 발소리 크기와 적이 듣는 거리를 정한다
                    float stepMul = Loadout.StepNoiseMul;
                    float loud = (wantSprint ? 0.9f : IsCrouching ? 0.15f : quiet ? 0.25f : 0.5f) * stepMul;
                    Sfx.Footstep(transform.position, Mathf.Min(1f, loud), true);
                    if (!quiet) Noise.Emit(transform.position, (wantSprint ? 14f : 6f) * stepMul, this);
                }
            }
        }

        void UpdateAim(float dt)
        {
            if (Cam == null || Cam.Camera == null) return;
            bool test = TestAimTarget != null && !TestAimTarget.IsDead;
            // 정조준 시점으로 오가는 동안에는 화면이 움직이므로 마우스 자리로 겨누지 않는다
            if (!InputBlocked && !IsAiming && !Cam.AimMoving)
                AimPoint = test ? TestAimTarget.ChestPosition : ComputeAimPoint(Cam.Camera.ScreenPointToRay(GameInput.MousePosition));

            // 정조준은 총 무게와 부착물이 정한 시간에 걸쳐 들어간다 (풀 때는 빠르게)
            float aimTime = CurrentGun != null ? Mathf.Max(0.05f, CurrentGun.Stats.AimTime) : 0.25f;
            AimAmount = Mathf.MoveTowards(AimAmount, IsAiming ? 1f : 0f, dt / (IsAiming ? aimTime : 0.12f));
            // 정조준하면 1인칭으로 바뀌고 조준경 배율만큼 확대된다. 재장전 중이거나 하부 무기를 쓰면 1배
            bool busy = ActiveGun != null && ActiveGun.IsReloading;
            float zoom = CurrentGun != null && !busy && !UnderActive ? CurrentGun.Stats.Zoom : 1f;
            float eyeUp = 1.47f * BodyScale;
            Cam.UpdateAimView(IsAiming, AimAmount, zoom, transform.position, eyeUp, AimPoint - (transform.position + Vector3.up * eyeUp));
            if (Cam.AimOn)
            {
                if (test) Cam.LookToward(TestAimTarget.ChestPosition);
                AimPoint = FirstPersonAimPoint(Cam.AimRay);
            }
            UpdateFirstPersonLook(busy);
            // 양각대: 앉아서 거의 멈춰 있으면 펼친다
            BipodDeployed = CurrentGun != null && CurrentGun.Stats.HasBipod && !UnderActive && IsCrouching && m_Velocity.magnitude < 0.3f && UsingItem == null;
            UpdateGunLight(dt);
            UpdateLaser();

            // 카메라를 마우스 쪽으로 조금 밀어 앞을 더 보이게 한다
            Vector3 ahead = AimPoint - transform.position;
            ahead.y = 0f;
            Cam.LookAhead = IsAiming ? Vector3.zero : Vector3.ClampMagnitude(ahead * 0.22f, 2.5f);

            Vector3 look;
            if (IsSprinting && m_Velocity.sqrMagnitude > 0.1f) look = m_Velocity;
            else look = Cam.AimOn ? Cam.AimForward : AimPoint - transform.position;
            look.y = 0;
            if (look.sqrMagnitude > 0.01f)
            {
                var want = Quaternion.LookRotation(look);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, dt * 900f);
            }
        }

        FirstPersonGun m_FpGun;

        /// <summary>쓰러지면 곧바로 위에서 보는 화면으로 돌아간다 (그 뒤로는 Update 가 돌지 않는다).</summary>
        void LeaveFirstPerson()
        {
            IsAiming = false;
            AimAmount = 0f;
            if (Cam != null) Cam.CutAim();
            Visual.SetBodyHidden(false);
            if (m_FpGun != null) m_FpGun.gameObject.SetActive(false);
        }

        /// <summary>1인칭으로 정조준하는 중 (눈 자리로 다 내려왔다).</summary>
        public bool InFirstPerson => Cam != null && Cam.FirstPerson;

        /// <summary>내 몸을 감추고 눈앞에 총을 보인다. 손전등은 시선을 따라간다.</summary>
        void UpdateFirstPersonLook(bool reloading)
        {
            bool eye = Cam.AimBlend > 0.7f;
            Visual.SetBodyHidden(eye);
            if (eye && m_FpGun == null) m_FpGun = FirstPersonGun.Create(Cam.transform, Visual);
            if (m_FpGun != null)
                m_FpGun.Tick(eye && CurrentGun != null && Cam.ScopeBlend < 0.35f, reloading || Time.time < m_MeleeBusyUntil, m_Velocity.magnitude);
            if (m_Flashlight != null) m_Flashlight.transform.localRotation = Quaternion.Euler(Cam.AimOn ? Cam.AimPitch : 8f, 0f, 0f);
        }

        /// <summary>1인칭: 화면 한가운데에서 곧게 나아가 처음 닿는 곳(적의 몸이나 벽). 아무것도 없으면 먼 곳.</summary>
        Vector3 FirstPersonAimPoint(Ray ray)
        {
            int n = Physics.RaycastNonAlloc(ray, s_AimHits, 220f, Layers.ShotMask, QueryTriggerInteraction.Collide);
            float best = 220f;
            for (int i = 0; i < n; i++)
            {
                var h = s_AimHits[i];
                if (h.distance >= best) continue;
                var hb = h.collider.GetComponent<Hitbox>();
                if (hb != null ? hb.Owner == null || hb.Owner == this || hb.Owner.IsDead : h.collider.isTrigger) continue;
                best = h.distance;
            }
            return ray.GetPoint(Mathf.Max(best, 0.5f));
        }

        /// <summary>
        /// 마우스가 적의 몸을 가리키면 그 부위를 겨누고, 아니면 총 높이의 수평면을 겨눈다.
        /// </summary>
        static readonly RaycastHit[] s_AimHits = new RaycastHit[128];

        Vector3 ComputeAimPoint(Ray ray)
        {
            // 매 프레임 부르므로 미리 잡아 둔 배열에 받는다 (RaycastAll 은 부를 때마다 새 배열을 만든다)
            int n = Physics.RaycastNonAlloc(ray, s_AimHits, 200f, Layers.ShotMask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            Vector3 bestPoint = Vector3.zero;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = s_AimHits[i];
                var hb = h.collider.GetComponent<Hitbox>();
                if (hb == null || hb.Owner == this || hb.Owner.IsDead) continue;
                if (h.distance < best) { best = h.distance; bestPoint = h.point; found = true; }
            }
            if (found) return bestPoint;
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * CurrentGunHeight);
            if (plane.Raycast(ray, out float enter)) return ray.GetPoint(enter);
            return transform.position + transform.forward * 10f + Vector3.up * CurrentGunHeight;
        }

        Vector3 FireOrigin
        {
            get
            {
                // 벽에 붙어 있어도 벽을 뚫고 쏘지 않도록 몸 중심에서 쏜다.
                // 1인칭에서는 눈에서 쏜다: 화면 한가운데에 보이는 곳에 맞는다
                return InFirstPerson ? Cam.AimEye : transform.position + Vector3.up * CurrentGunHeight;
            }
        }

        Vector3? ShotShownFrom => InFirstPerson && m_FpGun != null ? m_FpGun.MuzzlePosition : (Vector3?)null;

        /// <summary>쏜 모습과 화면 반동. 1인칭이면 눈앞의 총과 시선이 튀고, 아니면 인형과 카메라가 흔들린다.</summary>
        void ShowShot(float power, float recoil, bool auto, float kick, float shake)
        {
            bool eye = InFirstPerson && m_FpGun != null;
            if (eye) Fx.FireFirstPerson(Visual, m_FpGun, Cam.AimForward, Cam.ScopeBlend > 0.35f);
            else Fx.FireWeapon(Visual, true);
            if (Cam == null) return;
            if (eye)
            {
                m_FpGun.Kick(power * Mathf.Lerp(0.5f, 1f, recoil));
                Cam.Recoil((auto ? 0.45f : 1f) * power * recoil * (IsCrouching ? 0.8f : 1f), auto);
            }
            else Cam.Kick(AimPoint - transform.position, kick);
            Cam.Shake(shake);
        }

        void UpdateWeapon()
        {
            if (!InputBlocked)
            {
                if (!m_ThrowHolding && GameInput.Slot1) { GrenadeInHand = false; SetActiveSlot(EquipSlot.Primary1); }
                if (!m_ThrowHolding && GameInput.Slot2) { GrenadeInHand = false; SetActiveSlot(EquipSlot.Primary2); }
                if (!m_ThrowHolding && GameInput.Slot3) { GrenadeInHand = false; SetActiveSlot(EquipSlot.Melee); }
            }
            UpdateGrenadeHand();
            UpdateMelee();
            Bloom *= Mathf.Exp(-Time.deltaTime * (GameInput.FireHeld && CurrentGun != null ? 2.5f : 5f)); // 근접 무기를 든 동안에도 가라앉는다
            var gun = CurrentGun; // 무기를 바꾼 뒤에 읽는다 (바꾼 장면에 앞의 총이 한 발 더 나가지 않게)
            if (gun == null) return;

            if (!InputBlocked && GameInput.Underbarrel)
            {
                if (UnderGun == null) Notice.Show("하부 무기가 달려 있지 않습니다", new Color(1f, 0.8f, 0.5f));
                else
                {
                    UnderActive = !UnderActive;
                    gun.CancelReload();
                    UnderGun.CancelReload();
                    Sfx.Play(Sfx.Switch, transform.position, 0.6f);
                    Notice.Show(UnderActive ? UnderGun.Item.Def.Name + "로 바꿈" : gun.Item.Def.ShortName + "로 되돌림");
                }
            }
            if (UnderActive && UnderGun != null) { UpdateUnder(UnderGun); return; }

            if (gun.Tick()) Sfx.ReloadDone(Visual, transform.position, true);

            if (InputBlocked) { gun.Trigger(false, false, out _); return; }

            if (GameInput.Reload)
            {
                if (gun.Jammed)
                {
                    gun.ClearJam();
                    Sfx.Play(Sfx.Charge, transform.position, 0.8f);
                    Notice.Show("고장을 손봤습니다", new Color(0.8f, 0.9f, 1f));
                }
                else TryReload();
            }
            if (GameInput.CycleAmmo && CurrentGun != null && !CurrentGun.IsReloading)
            {
                string next = AmmoLogic.NextType(CurrentGun.Item, Loadout.CountCarried);
                if (next == null) Notice.Show("바꿔 넣을 다른 탄이 없습니다", new Color(1f, 0.8f, 0.5f));
                else if (TryReload(next)) Notice.Show(ItemDatabase.Get(next).Name + "으로 바꿔 넣습니다");
            }

            if (m_HoldFireUntilRelease && !GameInput.FireHeld) m_HoldFireUntilRelease = false;
            // 근접 공격 직후에는 잠깐 쏘지 않는다 (휘두르는 동안)
            bool canShoot = !IsSprinting && UsingItem == null && !GrenadeInHand && !m_HoldFireUntilRelease && Time.time >= m_MeleeBusyUntil;
            bool fired = gun.Trigger(canShoot && GameInput.FireHeld, canShoot && GameInput.FirePressed, out bool clicked);
            if (clicked)
            {
                Sfx.Play(Sfx.Empty, transform.position, 0.6f);
                if (gun.Jammed) Notice.Show("총이 고장 났습니다! " + GameInput.KeyName(GameInput.Key(GameInput.Action.Reload)) + " 키로 손보세요", new Color(1f, 0.6f, 0.4f));
                else if (!TryReload()) Notice.Show("탄약이 없습니다", new Color(1f, 0.6f, 0.4f));
            }
            if (fired)
            {
                ShotsFired++;
                var s = gun.Stats;
                Ballistics.Fire(this, FireOrigin, AimPoint, s, CurrentSpreadMul, 1f, new Color(1f, 0.92f, 0.6f, 0.9f), OnShotHit, ShotShownFrom);
                var muzzle = Visual.Muzzle.position;
                Sfx.Gunshot(Visual, muzzle, true, s.FireInterval);
                Noise.Emit(transform.position, s.NoiseRadius, this, EnemyTactics.FlashGuessMul(s.FlashMul));
                float power = Visual.GunPower;
                // 반동: 개머리판·손잡이·제어기가 줄이고, 펼친 양각대가 크게 줄인다
                float recoil = s.RecoilMul * (BipodDeployed ? s.BipodRecoilMul : 1f);
                Visual.Kick(power * Mathf.Lerp(0.5f, 1f, recoil));
                // 연사하면 조준이 조금씩 벌어진다 (쏘지 않으면 금방 돌아온다)
                Bloom = Mathf.Min(0.9f, Bloom + 0.1f * power * recoil * (s.Automatic ? 1f : 1.6f));
                ShowShot(power, recoil, s.Automatic, 0.035f * power * recoil, Mathf.Clamp(0.12f + 0.12f * power, 0.15f, 0.32f));
                Repair.Wear(gun.Item, GunHeat.WearMul(gun.Heat)); // 달아오를수록 빨리 닳는다
                if (gun.Item.LoadedAmmo > 0 && UnityEngine.Random.value < Repair.JamChance(gun.Item))
                {
                    gun.Jammed = true;
                    Sfx.Play(Sfx.Empty, transform.position, 0.9f);
                    Notice.Show("총이 고장 났습니다! " + GameInput.KeyName(GameInput.Key(GameInput.Action.Reload)) + " 키로 손보세요", new Color(1f, 0.6f, 0.4f));
                }
            }
        }

        // ── 하부 무기·전술 손전등·레이저 ──────────────

        /// <summary>하부 유탄발사기·산탄총: 방아쇠, 재장전. 탄은 부착물 물건에 들어간다. 고장과 닳음은 없다.</summary>
        void UpdateUnder(Gun ug)
        {
            if (ug.Tick()) Sfx.ReloadDone(Visual, transform.position, true);
            if (InputBlocked) { ug.Trigger(false, false, out _); return; }
            if (GameInput.Reload) TryReloadUnder(ug);
            if (m_HoldFireUntilRelease && !GameInput.FireHeld) m_HoldFireUntilRelease = false;
            bool canShoot = !IsSprinting && UsingItem == null && !GrenadeInHand && !m_HoldFireUntilRelease && Time.time >= m_MeleeBusyUntil;
            bool fired = ug.Trigger(canShoot && GameInput.FireHeld, canShoot && GameInput.FirePressed, out bool clicked);
            if (clicked)
            {
                Sfx.Play(Sfx.Empty, transform.position, 0.6f);
                if (!TryReloadUnder(ug)) Notice.Show(ug.Item.Def.ShortName + "에 넣을 탄이 없습니다 (" + ItemDatabase.Get(ug.Stats.AmmoId)?.Name + ")", new Color(1f, 0.6f, 0.4f));
            }
            if (!fired) return;
            var s = ug.Stats;
            var st = ug.Item.Def.Attachment;
            var muzzle = Visual.Muzzle.position;
            if (st.Launcher)
                LauncherShell.Fire(this, FireOrigin, AimPoint, 38f, s.Damage, st.BlastRadius, st.ArmDistance, s.Spread * CurrentSpreadMul);
            else
                Ballistics.Fire(this, FireOrigin, AimPoint, s, CurrentSpreadMul, 1f, new Color(1f, 0.92f, 0.6f, 0.9f), OnShotHit, ShotShownFrom);
            ShowShot(1.3f, 1f, false, 0.05f, 0.3f);
            Sfx.Gunshot(Visual, muzzle, true, 0.6f);
            Noise.Emit(transform.position, s.NoiseRadius, this);
            Visual.Kick(1.3f);
            Bloom = Mathf.Min(0.9f, Bloom + 0.3f);
        }

        bool TryReloadUnder(Gun ug)
        {
            if (ug == null || UsingItem != null || GrenadeInHand || ug.IsReloading || ug.Item.LoadedAmmo >= ug.Stats.MagazineSize) return false;
            string ammo = ug.Stats.AmmoId;
            int available = Loadout.CountCarried(ammo);
            if (available <= 0) return false;
            if (ug.StartReload(n => Loadout.ConsumeCarried(ammo, n), available))
            {
                Sfx.Reload(ug, Visual, transform, true);
                return true;
            }
            return false;
        }

        float m_NextDazzle;
        bool m_LightTuned;

        /// <summary>
        /// 전술 손전등을 단 총을 들면 손전등이 총 방향으로 멀리·좁게 비추고, 14미터 안에서 빛을 받는 적은 눈이 부신다.
        /// </summary>
        void UpdateGunLight(float dt)
        {
            bool tactical = CurrentGun != null && CurrentGun.Stats.HasLight;
            if (m_Flashlight != null && tactical != m_LightTuned)
            {
                m_LightTuned = tactical;
                m_Flashlight.range = tactical ? 36f : 24f;
                m_Flashlight.spotAngle = tactical ? 34f : 55f;
                m_Flashlight.intensity = tactical ? 3.6f : 2.6f;
            }
            if (!tactical || !FlashlightOn || Time.time < m_NextDazzle) return;
            m_NextDazzle = Time.time + 0.2f;
            Vector3 eye = EyePosition;
            Vector3 fwd = AimPoint - transform.position;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            foreach (var a in Actor.All)
            {
                if (a == null || a == this || a.IsDead || a.Team == Team) continue;
                Vector3 to = a.EyePosition - eye;
                if (to.sqrMagnitude > 14f * 14f) continue;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (Vector3.Angle(fwd, flat) > 17f) continue;
                if (!Ballistics.ClearLine(eye, a.EyePosition) || SmokeCloud.Blocks(eye, a.EyePosition)) continue;
                a.DazzleUntil = Mathf.Max(a.DazzleUntil, Time.time + 0.5f);
            }
        }

        LineRenderer m_Laser;

        /// <summary>레이저 조준기를 단 총을 들고 있으면 총에서 조준점까지 붉은 빛줄기를 그린다.</summary>
        void UpdateLaser()
        {
            bool on = CurrentGun != null && CurrentGun.Stats.HasLaser && !GrenadeInHand && !IsSprinting && !UnderActive;
            if (!on)
            {
                if (m_Laser != null && m_Laser.enabled) m_Laser.enabled = false;
                return;
            }
            if (m_Laser == null)
            {
                var go = new GameObject("레이저");
                go.transform.SetParent(transform, false);
                m_Laser = go.AddComponent<LineRenderer>();
                m_Laser.positionCount = 2;
                m_Laser.useWorldSpace = true;
                m_Laser.startWidth = 0.012f;
                m_Laser.endWidth = 0.008f;
                m_Laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_Laser.receiveShadows = false;
                m_Laser.sharedMaterial = Mats.Unlit;
                m_Laser.startColor = new Color(1f, 0.12f, 0.1f, 0.85f);
                m_Laser.endColor = new Color(1f, 0.12f, 0.1f, 0.5f);
            }
            m_Laser.enabled = true;
            Vector3 from = Visual.LaserOrigin;
            Vector3 to = AimPoint;
            Vector3 dir = to - from;
            if (dir.sqrMagnitude > 0.01f && Physics.Raycast(from, dir.normalized, out var h, dir.magnitude, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                to = h.point;
            m_Laser.SetPosition(0, from);
            m_Laser.SetPosition(1, to);
        }

        // ── 근접 공격 ───────────────────────────

        float m_NextMelee, m_MeleeBusyUntil, m_NextMeleeWarn;

        /// <summary>
        /// 근접 무기를 손에 들었으면 사격 버튼(누르고 있으면 계속)이나 근접 공격 키로 휘두른다.
        /// 총을 들었으면 근접 공격 키로 총검(달려 있으면)이나 근접 무기 칸(3번)의 보조무기 근접 무기를 바로 휘두른다.
        /// </summary>
        void UpdateMelee()
        {
            if (m_HoldFireUntilRelease && !GameInput.FireHeld) m_HoldFireUntilRelease = false;
            if (InputBlocked || UsingItem != null || GrenadeInHand || m_ThrowHolding) return;
            bool key = GameInput.MeleeAttack;
            bool click = CurrentMelee != null && GameInput.FireHeld && !m_HoldFireUntilRelease;
            if (!key && !click) return;
            var atk = key ? MeleeLogic.ForKey(m_GunItem, Loadout.Get(EquipSlot.Melee)) : MeleeLogic.ForHeld(m_GunItem);
            if (atk == null)
            {
                if (key && Time.time >= m_NextMeleeWarn)
                {
                    m_NextMeleeWarn = Time.time + 1.5f;
                    var meleeSlot = Loadout.Get(EquipSlot.Melee);
                    Notice.Show(meleeSlot != null ? meleeSlot.Def.Name + ": 주무기 근접 무기는 손에 들어야 휘두릅니다 (" + GameInput.KeyName(GameInput.Key(GameInput.Action.Slot3)) + " 키로 들기)"
                        : "근접 공격할 무기가 없습니다", new Color(1f, 0.8f, 0.5f));
                }
                return;
            }
            if (Time.time < m_NextMelee) return;
            if (Exhausted) return;
            DoMelee(atk);
        }

        void DoMelee(MeleeAttack atk)
        {
            var st = atk.Stats;
            m_NextMelee = Time.time + st.AttackInterval;
            m_MeleeBusyUntil = Time.time + Mathf.Min(0.35f, st.AttackInterval * 0.8f);
            CancelReloads();
            Stamina = Mathf.Max(0f, Stamina - st.StaminaCost * m_StaminaMul);
            if (Stamina <= 0f) Exhausted = true;
            if (atk.Quick) Visual.FlashMelee(atk.Weapon.Def, Mathf.Clamp(st.AttackInterval * 0.8f, 0.25f, 0.45f));
            else Visual.Swing();
            Bloom = Mathf.Min(0.9f, Bloom + 0.2f);
            SkillGain[(int)SkillType.Strength] += 0.4f;
            Vector3 fwd = AimPoint - transform.position;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            if (MeleeStrike.Swing(this, fwd, atk, 1f, null, out var hit))
            {
                if (Cam != null) Cam.Shake(0.18f);
                ShotLanded?.Invoke(hit);
            }
        }

        /// <summary>연사로 벌어진 조준 (0이면 없음, 쏘는 동안 쌓이고 멈추면 줄어든다).</summary>
        public float Bloom { get; private set; }

        /// <summary>지금 쏘면 탄이 퍼지는 배수 (움직임·자세·정조준·부상·연사 반영). 조준점 크기에도 쓴다.</summary>
        public float CurrentSpreadMul
        {
            get
            {
                float moving = Mathf.Clamp01(m_Velocity.magnitude / WalkSpeed);
                var w = ActiveGun?.Stats;
                // 움직이며 쏠 때의 퍼짐은 총이 무거울수록 크다. 정조준은 들어간 만큼 줄이고, 허리 사격 퍼짐은 레이저·배율 조준경이 바꾼다
                float moveMax = w != null ? w.MoveSpreadMax : 1.7f;
                float hip = w != null ? w.HipSpreadMul : 1f;
                float aim = Mathf.Lerp(hip, WeaponRules.AimSpreadMul(w), AimAmount);
                float bipod = BipodDeployed && w != null ? w.BipodSpreadMul : 1f;
                float heat = ActiveGun != null ? ActiveGun.HeatSpreadMul : 1f; // 과열하면 명중률이 깎인다
                return m_SpreadMul * Health.AimPenalty * Mathf.Lerp(1f, moveMax, moving) * (GameInput.Walk ? 0.75f : 1f)
                    * (IsCrouching ? 0.7f : 1f) * aim * bipod * heat * (1f + Bloom);
            }
        }

        void OnShotHit(ShotHit hit)
        {
            if (hit.Victim != null) SkillGain[(int)SkillType.Marksman] += hit.Headshot ? 8f : 4f;
            ShotLanded?.Invoke(hit);
        }

        // ── 자세, 손전등, 투척 ──────────────────

        public void SetCrouch(bool on)
        {
            if (on == IsCrouching) return;
            if (!on && Physics.SphereCast(transform.position + Vector3.up * 0.5f, 0.25f, Vector3.up, out _, 1.1f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                return; // 머리 위가 막혀 있으면 못 일어남
            IsCrouching = on;
            m_Cc.height = on ? 1.2f : 1.7f;
            m_Cc.center = new Vector3(0, on ? 0.6f : 0.85f, 0);
            Visual.SetCrouch(on);
        }

        int m_FlashGfx = -1;

        /// <summary>
        /// 손전등 그림자는 화질 따라: 낮음은 없음, 보통은 딱딱하게, 높음은 부드럽게.
        /// 그림자를 내는 조명은 장면을 한 번 더 그려야 해서 브라우저판 낮음에서 가장 무겁다.
        /// </summary>
        void FlashShadow()
        {
            m_FlashGfx = GameSettings.Graphics;
            m_Flashlight.shadows = m_FlashGfx == 0 ? LightShadows.None : m_FlashGfx == 1 ? LightShadows.Hard : LightShadows.Soft;
        }

        public void SetFlashlight(bool on)
        {
            FlashlightOn = on;
            if (m_Flashlight == null)
            {
                var go = new GameObject("손전등");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.1f, 1.2f, 0.3f);
                go.transform.localRotation = Quaternion.Euler(8f, 0, 0);
                m_Flashlight = go.AddComponent<Light>();
                m_Flashlight.type = LightType.Spot;
                m_Flashlight.range = 24f;
                m_Flashlight.spotAngle = 55f;
                m_Flashlight.intensity = 2.6f;
                m_Flashlight.color = new Color(1f, 0.96f, 0.85f);
                FlashShadow();
                // 건물 전등이 많아도 손전등은 늘 화소 단위로 비춘다 (넓은 바닥·도로에서 빛이 끊기지 않게)
                m_Flashlight.renderMode = LightRenderMode.ForcePixel;
            }
            m_Flashlight.enabled = on;
            Sfx.Play(Sfx.Switch, transform.position, 0.45f);
        }

        /// <summary>고른 투척물: 0 수류탄, 1 연막탄, 2 섬광탄.</summary>
        public int ThrowKind { get; private set; }
        public static readonly string[] ThrowKindNames = { "수류탄", "연막탄", "섬광탄" };
        /// <summary>투척 키를 누르고 있는 중 (고르기 화면 표시용).</summary>
        public bool ThrowSelecting => m_ThrowHolding && (m_ThrowChanged || Time.time - m_ThrowPressedAt > 0.2f);
        bool m_ThrowHolding, m_ThrowChanged;
        float m_ThrowPressedAt;

        /// <summary>투척물을 손에 들고 있음 (좌클릭으로 던짐).</summary>
        public bool GrenadeInHand { get; private set; }
        /// <summary>우클릭으로 총을 정조준하는 중.</summary>
        public bool IsAiming { get; private set; }
        Vector3 m_LastGround;
        /// <summary>우클릭으로 투척 조준 중.</summary>
        public bool GrenadeAiming { get; private set; }
        static readonly Color[] NadeColors = { new Color(0.3f, 0.36f, 0.2f), new Color(0.45f, 0.48f, 0.48f), new Color(0.78f, 0.78f, 0.69f) };
        int m_NadeShown = -1;
        /// <summary>던진 클릭으로 총이 바로 쏘지 않게, 버튼을 뗄 때까지 사격을 막는다.</summary>
        bool m_HoldFireUntilRelease;
        bool m_NadeAimShown;
        LineRenderer m_ArcLine;
        GameObject m_ArcMark;
        readonly Vector3[] m_ArcPoints = new Vector3[90];

        ItemInstance FindThrowable(int kind) =>
            Loadout.FindCarried(i => i.Def.Throwable != null && (i.Def.Throwable.Smoke ? 1 : i.Def.Throwable.Flash ? 2 : 0) == kind);

        /// <summary>투척 키를 짧게 눌렀을 때: 들기 / 내려놓기.</summary>
        void ToggleGrenadeHand()
        {
            if (GrenadeInHand) { GrenadeInHand = false; return; }
            if (UsingItem != null) return;
            if (FindThrowable(ThrowKind) == null)
            {
                // 고른 종류가 없으면 가진 다른 종류로
                for (int k = 0; k < 3; k++)
                    if (FindThrowable(k) != null) { ThrowKind = k; break; }
                if (FindThrowable(ThrowKind) == null) { Notice.Show("던질 것이 없습니다", new Color(1f, 0.6f, 0.4f)); return; }
            }
            CancelReloads();
            GrenadeInHand = true;
            Sfx.Play(Sfx.Switch, transform.position, 0.45f);
        }

        Vector3 ThrowFrom => transform.position + Vector3.up * 1.5f + transform.forward * 0.4f;

        void UpdateGrenadeHand()
        {
            GrenadeAiming = false;
            if (GrenadeInHand && (InputBlocked || IsDead || UsingItem != null)) { if (UsingItem != null) GrenadeInHand = false; ShowArc(false, null); return; }
            if (!GrenadeInHand) { ShowArc(false, null); return; }
            var it = FindThrowable(ThrowKind);
            if (it == null) { GrenadeInHand = false; ShowArc(false, null); return; }
            GrenadeAiming = GameInput.AimHeld && !IsSprinting;
            ShowArc(GrenadeAiming, it.Def.Throwable);
            if (GameInput.FirePressed && Time.time >= m_NextThrow) ThrowNow(it, GrenadeAiming);
        }

        /// <summary>조준 중이면 날아갈 길과 떨어질 곳을 보여 준다.</summary>
        void ShowArc(bool on, ThrowableStats stats)
        {
            if (!on)
            {
                if (m_ArcLine != null) m_ArcLine.enabled = false;
                if (m_ArcMark != null) m_ArcMark.SetActive(false);
                return;
            }
            if (m_ArcLine == null)
            {
                var go = new GameObject("투척 궤적");
                go.transform.SetParent(transform.parent, false);
                m_ArcLine = go.AddComponent<LineRenderer>();
                m_ArcLine.sharedMaterial = new Material(Mats.Unlit);
                m_ArcLine.startColor = new Color(1f, 0.9f, 0.4f, 0.9f);
                m_ArcLine.endColor = new Color(1f, 0.6f, 0.3f, 0.5f);
                m_ArcLine.startWidth = 0.05f;
                m_ArcLine.endWidth = 0.05f;
                m_ArcLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_ArcMark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                UnityEngine.Object.DestroyImmediate(m_ArcMark.GetComponent<Collider>());
                m_ArcMark.name = "떨어질 곳";
                m_ArcMark.transform.SetParent(transform.parent, false);
                var mr = m_ArcMark.GetComponent<Renderer>();
                mr.sharedMaterial = new Material(Mats.Unlit) { color = new Color(1f, 0.5f, 0.2f, 0.28f) };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var target = AimPoint;
            target.y = transform.position.y;
            var v = Grenade.LaunchVelocity(ThrowFrom, target, stats.ThrowRange, transform.forward);
            int n = Grenade.Predict(ThrowFrom, v, m_ArcPoints);
            m_ArcLine.enabled = true;
            m_ArcLine.positionCount = n;
            m_ArcLine.SetPositions(m_ArcPoints);
            float r = stats.Smoke || stats.Flash ? Mathf.Min(stats.Radius, 5f) : stats.Radius;
            m_ArcMark.SetActive(true);
            m_ArcMark.transform.position = m_ArcPoints[n - 1] + Vector3.up * 0.03f;
            m_ArcMark.transform.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
        }

        /// <summary>던진다. 조준하지 않고 던지면 떨어지는 곳이 조금 흩어진다.</summary>
        void ThrowNow(ItemInstance it, bool aimed)
        {
            m_NextThrow = Time.time + 0.8f;
            var stats = it.Def.Throwable;
            if (it.Count > 1) { it.Count--; it.Owner?.MarkChanged(); }
            else it.Owner?.Remove(it);
            Vector3 target = AimPoint;
            target.y = transform.position.y;
            if (!aimed)
            {
                float d = Vector3.Distance(transform.position, target);
                var off = UnityEngine.Random.insideUnitCircle * (0.8f + d * 0.18f);
                target += new Vector3(off.x, 0, off.y);
            }
            Grenade.Throw(this, ThrowFrom, target, stats);
            Visual.Kick();
            GrenadeInHand = false;
            m_HoldFireUntilRelease = true;
            ShowArc(false, null);
        }

        void OnDestroy()
        {
            if (m_ArcLine != null) Destroy(m_ArcLine.gameObject);
            if (m_ArcMark != null) Destroy(m_ArcMark);
            if (m_FpGun != null) Destroy(m_FpGun.gameObject);
        }

        /// <summary>투척 키: 짧게 누르면 투척물을 들거나 내려놓고, 누른 채 휠이나 1·2·3으로 종류를 바꾼다.</summary>
        void UpdateThrowSelect()
        {
            if (GameInput.ThrowHeld)
            {
                if (!m_ThrowHolding) { m_ThrowHolding = true; m_ThrowChanged = false; m_ThrowPressedAt = Time.time; }
                int pick = -1;
                if (Input.GetKeyDown(KeyCode.Alpha1)) pick = 0;
                if (Input.GetKeyDown(KeyCode.Alpha2)) pick = 1;
                if (Input.GetKeyDown(KeyCode.Alpha3)) pick = 2;
                float sc = GameInput.Scroll;
                if (sc > 0.01f) pick = (ThrowKind + 2) % 3;
                else if (sc < -0.01f) pick = (ThrowKind + 1) % 3;
                if (pick >= 0)
                {
                    if (pick != ThrowKind) Sfx.Play2D(Sfx.UiClick, 0.6f);
                    ThrowKind = pick;
                    m_ThrowChanged = true;
                }
            }
            else if (m_ThrowHolding)
            {
                m_ThrowHolding = false;
                if (!m_ThrowChanged) ToggleGrenadeHand();
                else
                {
                    Notice.Show(ThrowKindNames[ThrowKind] + " 선택", new Color(0.8f, 0.9f, 1f), 1.2f);
                    if (GrenadeInHand && FindThrowable(ThrowKind) == null) GrenadeInHand = false;
                }
            }
        }

        public bool TryReload(string prefer = null)
        {
            if (UnderActive && UnderGun != null) return TryReloadUnder(UnderGun);
            var gun = CurrentGun;
            if (gun == null || UsingItem != null || GrenadeInHand || gun.IsReloading) return false;
            string ammo = AmmoLogic.ChooseReload(gun.Item, Loadout.CountCarried, prefer);
            if (ammo == null) return false;
            int available = Loadout.CountCarried(ammo);
            if (available <= 0) return false;
            bool switching = ammo != AmmoLogic.LoadedId(gun.Item) && gun.Item.LoadedAmmo > 0;
            if (!switching && gun.Item.LoadedAmmo >= gun.Stats.MagazineSize) return false;
            if (switching)
            {
                // 들어 있던 탄을 빼서 가방에 넣는다 (자리가 없으면 바꾸지 않는다)
                if (!AmmoLogic.UnloadInto(gun.Item, Loadout.TryAddCarried))
                {
                    Notice.Show("빼낸 탄을 넣을 자리가 없습니다", new Color(1f, 0.6f, 0.4f));
                    return false;
                }
            }
            AmmoLogic.SwapOut(gun.Item, ammo);
            if (gun.StartReload(n => Loadout.ConsumeCarried(ammo, n), available))
            {
                Sfx.Reload(gun, Visual, transform, true);
                return true;
            }
            return false;
        }

        // ── 의료품 ───────────────────────────────

        void UpdateMedical()
        {
            if (UsingItem != null)
            {
                // 물건이 가방에서 사라졌으면 취소
                if (UsingItem.Owner == null && Loadout.SlotOf(UsingItem) == null) { UsingItem = null; return; }
                if (Time.time >= m_UseEnd) FinishUsing();
                return;
            }
            if (InputBlocked || m_ThrowHolding) return;
            if (GameInput.UseBleed)
                StartUsingOrWarn(MedicalLogic.PickForBleeding(Health, Loadout.FindCarried), "지혈할 물건이 없습니다");
            if (GameInput.UseSplint) StartUsingOrWarn(FindMed(m => m.FixesFracture), "부목이 없습니다");
            if (GameInput.UseMedkit) StartUsingOrWarn(FindMedItem(i => i.Def.Medical.HealPool > 0 && i.Durability > 0), "구급상자가 없습니다");
            if (GameInput.UsePainkiller) StartUsingOrWarn(FindMed(m => m.PainkillerDuration > 0), "진통제가 없습니다");
            if (GameInput.UseSurgery) StartUsingOrWarn(FindMed(m => m.RestoresDestroyed), "수술 도구가 없습니다");
            if (GameInput.UseFood)
            {
                // 더 부족한 쪽부터 채운다
                bool thirsty = Health.Hydration <= Health.Energy;
                var drink = FindMed(m => m.Hydration > 0);
                var food = FindMed(m => m.Energy > 0 && m.Hydration <= 0);
                StartUsingOrWarn(thirsty ? drink ?? food : food ?? drink, "먹을 것이 없습니다");
            }
        }

        ItemInstance FindMed(Predicate<MedicalStats> match)
            => Loadout.FindCarried(i => i.Def.Medical != null && match(i.Def.Medical));

        ItemInstance FindMedItem(Predicate<ItemInstance> match)
            => Loadout.FindCarried(i => i.Def.Medical != null && match(i));

        void StartUsingOrWarn(ItemInstance it, string missing)
        {
            if (it == null) { Notice.Show(missing, new Color(1f, 0.6f, 0.4f)); return; }
            StartUsing(it);
        }

        /// <summary>의료품 사용을 시작한다 (가방 화면의 우클릭 메뉴에서도 호출).</summary>
        public bool StartUsing(ItemInstance it)
        {
            if (IsDead || it?.Def.Medical == null || UsingItem != null) return false;
            if (!MedicalLogic.IsUseful(Health, it, out string reason))
            {
                Notice.Show(reason, new Color(1f, 0.8f, 0.5f));
                return false;
            }
            CancelReloads();
            UsingItem = it;
            m_UseDuration = it.Def.Medical.UseTime * m_MedicMul;
            m_UseEnd = Time.time + m_UseDuration;
            Notice.Show(it.Def.Name + " 사용 중…", 1.2f);
            return true;
        }

        void FinishUsing()
        {
            var it = UsingItem;
            if (it != null && it.Def.Category == ItemCategory.Medical) { SkillGain[(int)SkillType.Medic] += 15f; TreatmentsDone++; }
            UsingItem = null;
            bool usedUp = MedicalLogic.Apply(Health, it);
            if (usedUp) it.Owner?.Remove(it);
            else it.Owner?.MarkChanged();
            Sfx.Play(Sfx.Heal, transform.position, 0.6f);
            Notice.Show(it.Def.Name + " 사용 완료", new Color(0.6f, 1f, 0.6f), 1.5f);
        }

        public void CancelUsing() => UsingItem = null;

        // ── 상호작용 ─────────────────────────────

        void UpdateInteraction()
        {
            FocusContainer = null;
            float best = InteractRange;
            foreach (var c in LootContainer.All)
            {
                if (c == null) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < best && c.VisibleFrom(ChestPosition))
                {
                    best = d;
                    FocusContainer = c;
                }
            }
            if (!InputBlocked && FocusContainer != null && GameInput.Interact)
                InteractRequested?.Invoke(FocusContainer);
        }

        protected override void OnDamaged(DamageResult r, Actor attacker, Vector3 hitPoint)
        {
            if (Cam != null) Cam.Shake(Mathf.Clamp(0.3f + r.Dealt / 60f, 0.3f, 0.65f));
            if (r.CausedFracture) Notice.Show("골절!", new Color(1f, 0.5f, 0.3f));
            else if (r.CausedBleeding) Notice.Show("출혈!", new Color(1f, 0.3f, 0.3f));
        }

        protected override void OnDeath(Actor killer)
        {
            UsingItem = null;
            CancelReloads();
            LeaveFirstPerson();
            // 이 뒤로는 Update 가 돌지 않으므로 켜져 있던 표시를 여기서 끈다
            GrenadeInHand = GrenadeAiming = false;
            ShowArc(false, null);
            if (m_Laser != null) m_Laser.enabled = false;
            m_Cc.enabled = false;
            Died?.Invoke();
        }
    }
}
