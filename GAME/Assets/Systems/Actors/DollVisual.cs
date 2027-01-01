using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;
using OutfitSet = Dollcov.Core.Appearance.Outfit;

namespace Dollcov.Game
{
    /// <summary>
    /// 기본 도형으로 만든 임시 미소녀 인형 모델. 3단계(미술)에서 정식 모델로 교체한다.
    /// 이 파일: 뼈대(관절), 판정 충돌체 7개, 장비 겉모습(총·배낭. 방어구는 겉모습이 없다), 동작.
    /// DollVisual.Body.cs: 뼈대에 육체 부위(BodyPreset)와 의상(Palette.Wear, 자리 10개)을 붙인다.
    /// 판정 충돌체는 보이지 않고 크기가 고정이라 체형을 바꿔도 맞는 크기는 같다.
    /// </summary>
    public partial class DollVisual : MonoBehaviour
    {
        /// <summary>
        /// 의상: 어떤 조각을 입었는지(Wear, 자리 10개)와 색을 따르는 조각이 쓸 색. 육체는 BodyPreset 이 맡는다.
        /// 방어구는 겉모습을 바꾸지 않는다 (방어구는 성능만, 겉모습은 의상).
        /// </summary>
        public struct Palette
        {
            public Color Outfit, OutfitAccent, Legs, Shoes;
            /// <summary>깃·소맷단·치맛단 색.</summary>
            public Color Trim;
            /// <summary>입은 의상 (Core.Appearance.Outfit). null 이면 기본 의상.</summary>
            public OutfitSet Wear;
            /// <summary>의상 대신 기본 몸 덮개만 입힌다 (꾸미기 화면에서 몸 모양 확인용).</summary>
            public bool Bare;
        }
        // 색 목록은 Data/Appearance 에 있다 (모드로 더할 수 있음). 화면에서 자주 읽으므로 바뀔 때만 다시 만든다.
        static int s_LookVersion = -1;
        static Color[] s_Outfit;
        static string[] s_OutfitN;

        static void EnsureLooks()
        {
            if (s_LookVersion == LookDatabase.Version && s_Outfit != null) return;
            s_LookVersion = LookDatabase.Version;
            var list = LookDatabase.Colors(LookSlot.Outfit);
            if (list.Count == 0) { s_Outfit = new[] { Mats.Hex(0x384061) }; s_OutfitN = new[] { "기본" }; return; }
            s_Outfit = new Color[list.Count];
            s_OutfitN = new string[list.Count];
            for (int i = 0; i < list.Count; i++) { s_Outfit[i] = Mats.Hex(list[i].Rgb); s_OutfitN[i] = list[i].Name; }
        }

        public static Color[] OutfitColors { get { EnsureLooks(); return s_Outfit; } }
        public static string[] OutfitColorNames { get { EnsureLooks(); return s_OutfitN; } }

        /// <summary>주인공·동료: 고른 옷 색과 입은 의상.</summary>
        public static Palette PlayerPalette(int outfit, OutfitSet wear)
        {
            var o = OutfitColors[Mathf.Abs(outfit) % OutfitColors.Length];
            return new Palette
            {
                Wear = wear ?? OutfitSet.Default(),
                Outfit = o,
                OutfitAccent = Color.Lerp(o, Color.black, 0.35f),
                Legs = new Color(0.12f, 0.12f, 0.14f),
                Shoes = new Color(0.2f, 0.12f, 0.1f),
                Trim = o.grayscale > 0.7f ? new Color(0.2f, 0.24f, 0.4f) : new Color(0.96f, 0.95f, 0.93f),
            };
        }

        /// <summary>우두머리 인형사: 검은 드레스에 금빛 장식, 큰 리본.</summary>
        public static Palette BossPalette()
        {
            var wear = OutfitSet.Default();
            wear.Set(OutfitSlot.Head, "head_ribbon");
            return new Palette
            {
                Wear = wear,
                Outfit = new Color(0.12f, 0.08f, 0.16f),
                OutfitAccent = new Color(0.75f, 0.6f, 0.2f),
                Legs = new Color(0.08f, 0.08f, 0.1f),
                Shoes = new Color(0.05f, 0.05f, 0.05f),
                Trim = new Color(0.85f, 0.7f, 0.3f),
            };
        }

        public static Palette EnemyPalette(System.Random rng, bool elite)
        {
            var outfit = elite ? new Color(0.35f, 0.08f, 0.1f) : new Color(0.3f + (float)rng.NextDouble() * 0.2f, 0.3f, 0.3f);
            return new Palette
            {
                Wear = OutfitSet.Default(),
                Outfit = outfit,
                OutfitAccent = Color.Lerp(outfit, Color.black, 0.4f),
                Legs = new Color(0.2f, 0.2f, 0.2f),
                Shoes = new Color(0.1f, 0.1f, 0.1f),
                Trim = Color.Lerp(outfit, Color.white, 0.55f),
            };
        }

        public Transform Model { get; private set; }
        public Transform Muzzle { get; private set; }
        /// <summary>머리 뼈 (꾸미기 화면 카메라가 얼굴을 비출 때 쓴다).</summary>
        public Transform Head => m_Head;
        public Transform HandLeft => m_WristL;
        public Transform HandRight => m_WristR;
        public readonly List<Hitbox> Hitboxes = new List<Hitbox>();

        Transform m_LegL, m_LegR, m_KneeL, m_KneeR, m_ArmL, m_ArmR, m_ElbowL, m_ElbowR, m_WristL, m_WristR, m_Head;
        GameObject m_Gun, m_Backpack, m_Blade;
        float m_BackpackY;
        float m_Crouch;
        float m_CrouchTarget;
        float m_Phase;
        float m_Speed;
        bool m_Dead;
        bool m_Armed = true;
        bool m_ShowHands;
        float m_Recoil, m_RecoilYaw;
        /// <summary>맞았을 때 몸이 밀리는 기울기 (모델 기준 축과 각도).</summary>
        Vector3 m_FlinchAxis = Vector3.right;
        float m_Flinch;
        Vector3 m_DeathAxis = Vector3.right;
        float m_DeathT, m_DeathTwist;
        bool m_DeathLanded;
        Actor m_Owner;

        /// <summary>
        /// 인형을 만든다. detail 이 false 면 손가락·손톱·주근깨 같은 작은 부위를 생략한다 (멀리서만 보이는 적).
        /// pieces 면 몸을 합치지 않고 조각마다 따로 그린다 (개발용 세부 조각 보기).
        /// </summary>
        public static DollVisual Build(Transform parent, Actor owner, BodyPreset body, Palette costume, bool detail = true, bool pieces = false)
        {
            var root = new GameObject("인형 모델");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<DollVisual>();
            v.Construct(owner, body ?? BodyPreset.PlayerDefault(), costume, detail, pieces);
            return v;
        }

        void Construct(Actor owner, BodyPreset body, Palette p, bool detail, bool pieces)
        {
            Model = transform;
            m_Owner = owner;
            m_Avatar = AvatarLibrary.For(body); // 완성형 외형을 골랐으면 (DollVisual.Avatar.cs)
            var sk = m_Avatar != null ? Skeleton.FromAvatar(m_Avatar) : Skeleton.From(body);

            // ── 뼈대 ─────────────────────────────
            m_LegL = Pivot("왼다리 관절", Model, new Vector3(-sk.HipX, sk.HipY, 0f));
            m_LegR = Pivot("오른다리 관절", Model, new Vector3(sk.HipX, sk.HipY, 0f));
            m_KneeL = Pivot("왼무릎", m_LegL, new Vector3(0, -sk.Thigh, 0));
            m_KneeR = Pivot("오른무릎", m_LegR, new Vector3(0, -sk.Thigh, 0));
            m_ArmL = Pivot("왼팔 관절", Model, new Vector3(-sk.ShoulderX, sk.T(1.26f), sk.ShoulderZ));
            m_ArmR = Pivot("오른팔 관절", Model, new Vector3(sk.ShoulderX, sk.T(1.26f), sk.ShoulderZ));
            m_ElbowL = Pivot("왼팔꿈치", m_ArmL, new Vector3(0, -sk.UpperArm, 0));
            m_ElbowR = Pivot("오른팔꿈치", m_ArmR, new Vector3(0, -sk.UpperArm, 0));
            m_WristL = Pivot("왼손목", m_ElbowL, new Vector3(0, -sk.Forearm, 0));
            m_WristR = Pivot("오른손목", m_ElbowR, new Vector3(0, -sk.Forearm, 0));
            m_Head = Pivot("머리", Model, new Vector3(0, sk.HeadY, 0));
            m_Head.localScale = Vector3.one * sk.HeadScale;
            m_HeadBase = m_Head.localPosition;
            m_NextBlink = Time.time + Random.Range(1.5f, 4f);

            // ── 판정 (보이지 않음, 크기 고정) ─────────────────────────────
            Part(PrimitiveType.Capsule, m_LegL, new Vector3(0, -0.38f, 0), new Vector3(0.12f, 0.36f, 0.12f), owner, BodyPartType.LeftLeg);
            Part(PrimitiveType.Capsule, m_LegR, new Vector3(0, -0.38f, 0), new Vector3(0.12f, 0.36f, 0.12f), owner, BodyPartType.RightLeg);
            Part(PrimitiveType.Cylinder, Model, new Vector3(0, sk.T(0.77f), 0), new Vector3(0.42f, 0.09f, 0.36f), owner, BodyPartType.Stomach);
            Part(PrimitiveType.Capsule, Model, new Vector3(0, sk.T(1.07f), 0), new Vector3(0.3f, 0.24f, 0.22f), owner, BodyPartType.Chest);
            Part(PrimitiveType.Sphere, Model, new Vector3(0, sk.HeadY, 0), new Vector3(0.3f, 0.3f, 0.3f), owner, BodyPartType.Head);
            Part(PrimitiveType.Capsule, m_ArmL, new Vector3(0, -0.21f, 0), new Vector3(0.085f, 0.21f, 0.085f), owner, BodyPartType.LeftArm);
            Part(PrimitiveType.Capsule, m_ArmR, new Vector3(0, -0.21f, 0), new Vector3(0.085f, 0.21f, 0.085f), owner, BodyPartType.RightArm);

            // ── 육체와 임시 의상 ─────────────────────────────
            BuildBody(body, p, sk, detail);
            PrepareFace();

            // 총
            m_Gun = new GameObject("총");
            m_Gun.transform.SetParent(Model, false);
            var muzzle = new GameObject("총구");
            muzzle.transform.SetParent(m_Gun.transform, false);
            Muzzle = muzzle.transform;

            // 장비 겉모습: 배낭만 보인다. 방어구(머리·몸통·신발)는 성능만 맡고 겉모습은 의상이 정한다
            m_BackpackY = sk.T(1.1f);
            m_Backpack = Prim.Box(Model, new Vector3(0, m_BackpackY, -0.2f), new Vector3(0.3f, 0.34f, 0.16f), new Color(0.4f, 0.34f, 0.24f), false, "배낭");
            m_Backpack.SetActive(false);

            // 아래몸·윗몸으로 나누고 발목 관절을 만든다 (자세와 동작은 DollVisual.Pose.cs)
            BuildRig(sk);
            ToonPass(Model);
            if (m_Avatar != null) AttachAvatar();
            else if (!pieces) MergeBody(); // 조각들을 그물 하나로 (DollVisual.Merge.cs)
            SetWeapon(null);
        }

        /// <summary>기본 재질로 만든 조각(장식·장비·총)을 만화풍 재질로 바꾼다.</summary>
        static void ToonPass(Transform root)
        {
            if (root == null || !Mats.HasToon) return;
            foreach (var rd in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!rd.enabled) continue;
                var m = rd.sharedMaterial;
                if (m == null || m.shader == null) continue;
                string sh = m.shader.name;
                if (sh.StartsWith("Dollcov/") || sh.StartsWith("Sprites/")) continue;
                var ls = rd.transform.lossyScale;
                float size = Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                rd.sharedMaterial = Mats.Toon(m.color, Outline(size), 0f);
            }
        }

        static Transform Pivot(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Actor owner, BodyPartType part)
        {
            var go = Prim.Make(type, parent, pos, scale, Color.white, true, "판정 " + HealthModel.PartNames[(int)part]);
            go.GetComponent<Renderer>().enabled = false;
            var col = go.GetComponent<Collider>();
            col.isTrigger = true;
            var hb = go.AddComponent<Hitbox>();
            hb.Owner = owner;
            hb.Part = part;
            Hitboxes.Add(hb);
        }

        GameObject m_HeldNade;
        bool m_NadeAiming;

        /// <summary>투척물을 손에 든 모습 (null이면 내려놓음). 조준 중이면 팔을 뒤로 젖힌다.</summary>
        public void SetHeldThrowable(Color? color, bool aiming)
        {
            if (color.HasValue && m_HeldNade == null)
            {
                m_HeldNade = Prim.Make(PrimitiveType.Sphere, m_WristR, new Vector3(0, -0.06f, 0.03f), Vector3.one * 0.12f, color.Value, false, "든 투척물");
            }
            if (m_HeldNade != null)
            {
                m_HeldNade.SetActive(color.HasValue);
                if (color.HasValue) m_HeldNade.GetComponent<Renderer>().sharedMaterial = Mats.Get(color.Value);
                ToonPass(m_HeldNade.transform);
            }
            m_NadeAiming = aiming;
        }

        /// <summary>근접 무기(큰 가위)를 든 모습.</summary>
        public void SetBlade(bool on)
        {
            if (on && m_Blade == null)
            {
                m_Blade = new GameObject("가위");
                m_Blade.transform.SetParent(m_WristR, false);
                m_Blade.transform.localPosition = new Vector3(0, -0.04f, 0.05f);
                var a = Prim.Box(m_Blade.transform, new Vector3(0.02f, -0.22f, 0), new Vector3(0.03f, 0.45f, 0.06f), new Color(0.75f, 0.75f, 0.8f), false, "날");
                a.transform.localRotation = Quaternion.Euler(0, 0, 6f);
                var b = Prim.Box(m_Blade.transform, new Vector3(-0.02f, -0.22f, 0), new Vector3(0.03f, 0.45f, 0.06f), new Color(0.7f, 0.7f, 0.75f), false, "날");
                b.transform.localRotation = Quaternion.Euler(0, 0, -6f);
                Prim.Make(PrimitiveType.Cylinder, m_Blade.transform, Vector3.zero, new Vector3(0.1f, 0.02f, 0.1f), new Color(0.6f, 0.1f, 0.15f), false, "손잡이");
            }
            if (m_Blade != null) { m_Blade.SetActive(on); ToonPass(m_Blade.transform); }
        }

        /// <summary>웅크리기 자세.</summary>
        public void SetCrouch(bool on) => m_CrouchTarget = on ? 1f : 0f;

        /// <summary>근접 공격 동작.</summary>
        public void Swing()
        {
            m_Recoil = 1.6f;
            m_EffortUntil = Time.time + 0.5f;
        }

        public void SetBackpack(bool on, ItemDefinition def = null)
        {
            m_Backpack.SetActive(on);
            if (!on) return;
            float s = def != null && def.Backpack != null && def.Backpack.GridWidth >= 5 ? 1.25f : 1f;
            m_Backpack.transform.localScale = new Vector3(0.3f * s, 0.34f * s, 0.16f * s);
            m_Backpack.transform.localPosition = new Vector3(0, m_BackpackY - m_SpineY, -0.18f - 0.04f * s);
            if (def != null) m_Backpack.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
            ToonPass(m_Backpack.transform);
        }

        bool m_ShowAnatomy;
        readonly Dictionary<Renderer, Material[]> m_AnatomySaved = new Dictionary<Renderer, Material[]>();

        /// <summary>개발용: 세부 조각(Anatomy)마다 다른 색으로 칠해 나뉜 모양을 확인한다 (Build 의 pieces 로 지은 인형만).</summary>
        public void ShowAnatomy(bool on)
        {
            if (on == m_ShowAnatomy) return;
            m_ShowAnatomy = on;
            Anatomy.Show(Model, on, m_AnatomySaved);
        }

        /// <summary>꾸미기 화면: 두 손을 얼굴 앞으로 들어 손등(손톱)을 보여 준다.</summary>
        public void ShowHands(bool on) => m_ShowHands = on;

        /// <summary>이동 속도(미터/초)를 알려 주면 걷기 동작을 한다 (몸이 향한 쪽으로 걷는다고 본다).</summary>
        public void SetMoveSpeed(float speed)
        {
            m_Speed = speed;
            m_MoveDir = Vector3.forward;
        }

        /// <summary>
        /// 이동 속도(세계 기준)를 알려 준다. 몸이 향한 쪽과 다르면 다리가 걷는 쪽으로 돌아가고
        /// (옆걸음·뒷걸음), 윗몸은 그대로 겨눈 쪽을 본다.
        /// </summary>
        public void SetMoveVelocity(Vector3 worldVelocity)
        {
            worldVelocity.y = 0f;
            m_Speed = worldVelocity.magnitude;
            var parent = Model.parent != null ? Model.parent : Model;
            var d = parent.InverseTransformDirection(worldVelocity);
            d.y = 0f;
            m_MoveDir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        /// <summary>총을 겨누는 중 (긴 총은 어깨에 견착, 권총은 두 손으로 앞으로).</summary>
        public void SetAiming(bool on) => m_AimTarget = on;

        /// <summary>
        /// 쏘는 순간 낮춰 든 총을 곧바로 겨눈 자세로 올린다. 첫 발의 총구 불꽃·탄피가
        /// 아직 들리는 중인 총에서 아래를 향해 나오지 않게 한다 (총알은 원래 조준 방향으로 날아감).
        /// </summary>
        public void SnapReady()
        {
            m_ReadyUntil = Time.time + 1.3f;
            if (!m_Armed || m_Dead || (m_AimW >= 0.999f && m_HealW <= 0f)) return;
            EndHealPose();
            m_AimW = 1f;
            Pose(0f);
        }

        static readonly List<Renderer> s_BodyRenderers = new List<Renderer>();
        bool m_BodyHidden;

        /// <summary>1인칭 정조준 동안 내 몸을 그리지 않는다 (장비를 바꿔 새로 생긴 조각도 매번 찾아 감춘다).</summary>
        public void SetBodyHidden(bool hidden)
        {
            if (!hidden && !m_BodyHidden) return;
            m_BodyHidden = hidden;
            GetComponentsInChildren(true, s_BodyRenderers);
            foreach (var r in s_BodyRenderers) r.forceRenderingOff = hidden;
            s_BodyRenderers.Clear();
        }

        /// <summary>쏜 반동: 총이 위로 튀고 뒤로 밀린다 (strength 는 총의 세기, 연사하면 조금씩 쌓인다).</summary>
        public void Kick(float strength = 1f)
        {
            m_Recoil = Mathf.Min(1.8f, m_Recoil * 0.4f + strength);
            m_RecoilYaw = Random.Range(-1f, 1f);
            // 쏘면 잠깐 총을 들어 겨눈다
            m_ReadyUntil = Time.time + 1.3f;
        }

        /// <summary>총알이 날아온 방향(세계 기준)으로 몸을 잠깐 젖힌다. 세게 맞을수록 크게.</summary>
        public void Flinch(Vector3 worldDir, float strength)
        {
            m_PainUntil = Mathf.Max(m_PainUntil, Time.time + Expressions.PainTime(strength));
            var parent = Model.parent != null ? Model.parent : Model;
            var d = parent.InverseTransformDirection(worldDir);
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            // 맞은 쪽으로 넘어지도록 축을 정한다 (죽을 때도 이 방향으로 쓰러진다)
            m_FlinchAxis = Vector3.Cross(Vector3.up, d.normalized);
            m_DeathAxis = m_FlinchAxis;
            m_Flinch = Mathf.Max(m_Flinch, Mathf.Clamp(strength, 0.2f, 1f));
        }

        public void SetDead()
        {
            if (m_Dead) return;
            m_Dead = true;
            m_DeathT = 0f;
            m_DeathTwist = Random.Range(-25f, 25f);
            m_DeathLanded = false;
            EndHealPose();
            m_NextFaceCheck = 0f; // 눈을 감는 것은 기다리지 않는다
            foreach (var hb in Hitboxes)
                if (hb != null) hb.GetComponent<Collider>().enabled = false;
            DropGun();
        }

        Vector3 m_HeadBase;

        /// <summary>살아 있는 느낌: 숨쉬기, 고개 살짝 기울이기, 머리 다발 흔들림 (깜빡임과 표정은 DollVisual.Face.cs).</summary>
        void UpdateLife()
        {
            float t = Time.time;
            float move = Mathf.Clamp01(m_Speed / 3.5f);
            m_Head.localPosition = m_HeadBase + new Vector3(0, Mathf.Sin(t * 1.7f) * 0.0025f * (1f - move), 0);
            // 윗몸이 숙이거나 비틀린 만큼 고개는 되돌려 겨눈 쪽을 본다 (치료 중에는 감는 팔을 내려다본다)
            m_Head.localRotation = Quaternion.Euler(-m_Lean * 0.75f + 16f * m_HealW, -m_Twist * 0.85f, 0f)
                * Quaternion.Euler(Mathf.Sin(t * 0.6f) * 1.5f * (1f - move), Mathf.Sin(t * 0.37f) * 3f * (1f - move), Mathf.Sin(t * 0.45f) * 2.5f * (1f - move));
            foreach (var sw in m_Sways)
            {
                if (sw.T == null) continue;
                float idle = Mathf.Sin(t * 1.9f + sw.Phase) * 2.5f;
                float walk = Mathf.Sin(m_Phase * 2f + sw.Phase) * 9f * move;
                float lean = move * 8f + m_Flinch * 10f;
                sw.T.localRotation = sw.Base * Quaternion.Euler((idle + walk) * sw.Amount * 0.6f + lean * sw.Amount, 0, (idle - walk * 0.5f) * sw.Amount * (sw.Side == 0 ? 0.6f : sw.Side));
            }
        }

        void Update()
        {
            UpdateWounds();
            UpdateFace(Time.deltaTime);
            if (m_Dead)
            {
                UpdateDeath(Time.deltaTime);
                return;
            }
            UpdateLife();
            TickMeleeFlash();
            m_Recoil = Mathf.MoveTowards(m_Recoil, 0f, Time.deltaTime * (5f + 8f * m_Recoil));
            m_Flinch = Mathf.MoveTowards(m_Flinch, 0f, Time.deltaTime * 6f);
            Model.localRotation = Quaternion.AngleAxis(m_Flinch * 14f, m_FlinchAxis);
            Pose(Time.deltaTime);
        }
    }
}
