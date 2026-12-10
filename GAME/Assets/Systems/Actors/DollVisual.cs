using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 기본 도형으로 만든 임시 미소녀 인형 모델. 3단계(미술)에서 정식 모델로 교체한다.
    /// 이 파일: 뼈대(관절), 판정 충돌체 7개, 장비 겉모습, 동작.
    /// DollVisual.Body.cs: 뼈대에 육체 부위(BodyPreset)와 임시 의상을 붙인다.
    /// 판정 충돌체는 보이지 않고 크기가 고정이라 체형을 바꿔도 맞는 크기는 같다.
    /// </summary>
    public partial class DollVisual : MonoBehaviour
    {
        /// <summary>임시 의상 (의상·장신구 체계가 생기기 전까지). 육체는 BodyPreset 이 맡는다.</summary>
        public struct Palette
        {
            public Color Outfit, OutfitAccent, Legs, Shoes;
            /// <summary>깃·소맷단·치맛단 색.</summary>
            public Color Trim;
            /// <summary>장식 (AccessoryNames). 0은 없음.</summary>
            public int Accessory;
            /// <summary>의상 대신 기본 몸 덮개만 입힌다 (꾸미기 화면에서 몸 모양 확인용).</summary>
            public bool Bare;
        }

        public static readonly string[] AccessoryNames = { "없음", "큰 리본", "고양이 귀", "안경", "꽃 머리핀" };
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

        public static Palette PlayerPalette(int outfit, int accessory = 0)
        {
            var o = OutfitColors[Mathf.Abs(outfit) % OutfitColors.Length];
            return new Palette
            {
                Accessory = Mathf.Abs(accessory) % AccessoryNames.Length,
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
            return new Palette
            {
                Accessory = 1,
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
        GameObject m_Gun, m_Armor, m_Backpack, m_Helmet, m_Blade;
        float m_BackpackY;
        float m_Crouch;
        float m_CrouchTarget;
        float m_Phase;
        float m_Speed;
        bool m_Dead;
        bool m_Armed = true;
        bool m_ShowHands;
        float m_Recoil;
        /// <summary>맞았을 때 몸이 밀리는 기울기 (모델 기준 축과 각도).</summary>
        Vector3 m_FlinchAxis = Vector3.right;
        float m_Flinch;
        Vector3 m_DeathAxis = Vector3.right;
        float m_DeathT;
        Actor m_Owner;

        /// <summary>
        /// 인형을 만든다. detail 이 false 면 손가락·손톱·주근깨 같은 작은 부위를 생략한다 (멀리서만 보이는 적).
        /// </summary>
        public static DollVisual Build(Transform parent, Actor owner, BodyPreset body, Palette costume, bool detail = true)
        {
            var root = new GameObject("인형 모델");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<DollVisual>();
            v.Construct(owner, body ?? BodyPreset.PlayerDefault(), costume, detail);
            return v;
        }

        void Construct(Actor owner, BodyPreset body, Palette p, bool detail)
        {
            Model = transform;
            m_Owner = owner;
            var sk = Skeleton.From(body);

            // ── 뼈대 ─────────────────────────────
            m_LegL = Pivot("왼다리 관절", Model, new Vector3(-sk.HipX, sk.HipY, 0f));
            m_LegR = Pivot("오른다리 관절", Model, new Vector3(sk.HipX, sk.HipY, 0f));
            m_KneeL = Pivot("왼무릎", m_LegL, new Vector3(0, -sk.Thigh, 0));
            m_KneeR = Pivot("오른무릎", m_LegR, new Vector3(0, -sk.Thigh, 0));
            m_ArmL = Pivot("왼팔 관절", Model, new Vector3(-sk.ShoulderX, sk.T(1.26f), 0f));
            m_ArmR = Pivot("오른팔 관절", Model, new Vector3(sk.ShoulderX, sk.T(1.26f), 0f));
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

            // 총
            m_Gun = new GameObject("총");
            m_Gun.transform.SetParent(Model, false);
            var muzzle = new GameObject("총구");
            muzzle.transform.SetParent(m_Gun.transform, false);
            Muzzle = muzzle.transform;
            m_GunY = sk.T(1.12f);

            // 장비 겉모습
            m_Armor = Prim.Box(Model, new Vector3(0, sk.T(1.08f), 0), new Vector3(0.36f * sk.Width, 0.34f, 0.28f * sk.Width), new Color(0.3f, 0.36f, 0.28f), false, "방탄조끼");
            m_BackpackY = sk.T(1.1f);
            m_Backpack = Prim.Box(Model, new Vector3(0, m_BackpackY, -0.2f), new Vector3(0.3f, 0.34f, 0.16f), new Color(0.4f, 0.34f, 0.24f), false, "배낭");
            m_Helmet = Prim.Make(PrimitiveType.Sphere, m_Head, new Vector3(0, 0.09f, -0.01f), new Vector3(0.36f, 0.26f, 0.37f), new Color(0.3f, 0.34f, 0.28f), false, "방탄모");
            m_Armor.SetActive(false);
            m_Backpack.SetActive(false);
            m_Helmet.SetActive(false);

            SetWeapon(null);
            ApplyArmPose(0f);
            ToonPass(Model);
        }

        float m_GunY = 1.12f;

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

        /// <summary>들고 있는 총의 모양을 바꾼다.</summary>
        public void SetWeapon(ItemDefinition def) => SetWeapon(def, null);

        /// <summary>총을 든 모습. 물건을 주면 부착물도 그린다.</summary>
        public void SetWeapon(ItemDefinition def, ItemInstance inst)
        {
            for (int i = m_Gun.transform.childCount - 1; i >= 0; i--)
            {
                var c = m_Gun.transform.GetChild(i);
                if (c != Muzzle) Destroy(c.gameObject);
            }
            m_Armed = def != null && def.Weapon != null;
            m_Gun.SetActive(m_Armed);
            if (!m_Armed)
            {
                m_Gun.transform.localPosition = new Vector3(0.12f, m_GunY - 0.02f, 0.3f);
                Muzzle.localPosition = new Vector3(0, 0, 0.2f);
                ApplyArmPose(m_Recoil);
                return;
            }
            float length = 0.18f + def.Width * 0.13f;
            float thick = def.Height >= 2 ? 0.09f : 0.065f;
            var col = Mats.Hex(def.Color);
            m_Gun.transform.localPosition = new Vector3(0.1f, m_GunY, 0.3f);
            Prim.Box(m_Gun.transform, new Vector3(0, 0, length * 0.5f - 0.08f), new Vector3(0.05f, thick, length), col, false, "총몸");
            Prim.Box(m_Gun.transform, new Vector3(0, -thick * 0.9f, 0.02f), new Vector3(0.04f, 0.1f, 0.05f), col * 0.8f, false, "손잡이");
            if (def.Height >= 2)
                Prim.Box(m_Gun.transform, new Vector3(0, -thick, length * 0.35f), new Vector3(0.04f, 0.12f, 0.06f), col * 0.7f, false, "탄창");
            float muzzleZ = length - 0.06f;
            if (inst?.Attachments != null)
            {
                var dark = Mats.Hex(0x26262A);
                var muzzle = inst.GetAttachment(AttachmentSlot.Muzzle);
                if (muzzle != null)
                {
                    float ml = muzzle.Def.Id == "att_suppressor" ? 0.2f : 0.07f;
                    float mt = muzzle.Def.Id == "att_suppressor" ? 0.05f : 0.042f;
                    Prim.Box(m_Gun.transform, new Vector3(0, 0, muzzleZ + ml * 0.5f), new Vector3(mt, mt, ml), dark, false, "총구");
                    muzzleZ += ml;
                }
                var optic = inst.GetAttachment(AttachmentSlot.Optic);
                if (optic != null)
                {
                    float ol = optic.Def.Width >= 2 ? 0.16f : 0.07f;
                    Prim.Box(m_Gun.transform, new Vector3(0, thick * 0.5f + 0.03f, length * 0.3f), new Vector3(0.035f, 0.045f, ol), dark, false, "조준기");
                }
                var mag = inst.GetAttachment(AttachmentSlot.Magazine);
                if (mag != null)
                    Prim.Box(m_Gun.transform, new Vector3(0, -thick - 0.05f, length * 0.35f), new Vector3(0.042f, 0.2f, 0.065f), dark, false, "확장탄창");
            }
            Muzzle.localPosition = new Vector3(0, 0, muzzleZ);
            ApplyArmPose(m_Recoil);
            ToonPass(m_Gun.transform);
        }

        public void SetArmor(bool on, ItemDefinition def = null)
        {
            m_Armor.SetActive(on);
            if (on && def != null) m_Armor.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
            ToonPass(m_Armor.transform);
        }

        /// <summary>방탄모: 바보털을 숨기고 앞머리를 눌린 모양으로 바꾼다.</summary>
        public void SetHelmet(bool on, ItemDefinition def = null)
        {
            m_Helmet.SetActive(on);
            if (on && def != null) m_Helmet.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
            ToonPass(m_Helmet.transform);
            ApplyHatHiding(on);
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
        public void Swing() => m_Recoil = 1.6f;

        public void SetBackpack(bool on, ItemDefinition def = null)
        {
            m_Backpack.SetActive(on);
            if (!on) return;
            float s = def != null && def.Backpack != null && def.Backpack.GridWidth >= 5 ? 1.25f : 1f;
            m_Backpack.transform.localScale = new Vector3(0.3f * s, 0.34f * s, 0.16f * s);
            m_Backpack.transform.localPosition = new Vector3(0, m_BackpackY, -0.18f - 0.04f * s);
            if (def != null) m_Backpack.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
            ToonPass(m_Backpack.transform);
        }

        bool m_ShowAnatomy;
        readonly Dictionary<Renderer, Material[]> m_AnatomySaved = new Dictionary<Renderer, Material[]>();

        /// <summary>개발용: 세부 조각(Anatomy)마다 다른 색으로 칠해 나뉜 모양을 확인한다.</summary>
        public void ShowAnatomy(bool on)
        {
            if (on == m_ShowAnatomy) return;
            m_ShowAnatomy = on;
            Anatomy.Show(Model, on, m_AnatomySaved);
        }

        /// <summary>꾸미기 화면: 두 손을 얼굴 앞으로 들어 손등(손톱)을 보여 준다.</summary>
        public void ShowHands(bool on) => m_ShowHands = on;

        /// <summary>이동 속도(미터/초)를 알려 주면 걷기 동작을 한다.</summary>
        public void SetMoveSpeed(float speed) => m_Speed = speed;

        public void Kick() => m_Recoil = 1f;

        /// <summary>총알이 날아온 방향(세계 기준)으로 몸을 잠깐 젖힌다. 세게 맞을수록 크게.</summary>
        public void Flinch(Vector3 worldDir, float strength)
        {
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
            foreach (var hb in Hitboxes)
                if (hb != null) hb.GetComponent<Collider>().enabled = false;
        }

        void ApplyArmPose(float recoil)
        {
            Quaternion elbowL = Quaternion.identity, elbowR = Quaternion.identity;
            Quaternion wristL = Quaternion.identity, wristR = Quaternion.identity;
            if (m_ShowHands)
            {
                // 위팔은 앞아래로, 아래팔은 앞위로 접어 손이 가슴 앞에 오게 하고, 손등이 앞을 보게 손목을 돌린다
                float breathe = Mathf.Sin(Time.unscaledTime * 1.6f) * 2f;
                m_ArmL.localRotation = Quaternion.Euler(-45f + breathe, 40f, 0f);
                m_ArmR.localRotation = Quaternion.Euler(-45f + breathe, -40f, 0f);
                elbowL = elbowR = Quaternion.Euler(-95f, 0, 0);
            }
            else if (m_HeldNade != null && m_HeldNade.activeSelf)
            {
                // 조준: 팔을 머리 위 뒤로 / 그냥 들기: 앞으로 살짝
                m_ArmR.localRotation = m_NadeAiming ? Quaternion.Euler(-160f + recoil * 120f, 0, 8f) : Quaternion.Euler(-55f + recoil * 40f, -6f, 4f);
                m_ArmL.localRotation = Quaternion.Euler(m_NadeAiming ? -70f : -20f, 20f, -6f);
            }
            else if (m_Blade != null && m_Blade.activeSelf)
            {
                m_ArmR.localRotation = Quaternion.Euler(-30f - recoil * 50f, 0, 10f);
                float s2 = Mathf.Sin(m_Phase) * Mathf.Clamp01(m_Speed / 3f) * 28f;
                m_ArmL.localRotation = Quaternion.Euler(s2, 0, -6f);
            }
            else if (m_Armed)
            {
                m_ArmR.localRotation = Quaternion.Euler(-82f + recoil * 12f, -8f, 0f);
                m_ArmL.localRotation = Quaternion.Euler(-78f + recoil * 10f, 28f, 0f);
                m_Gun.transform.localRotation = Quaternion.Euler(-recoil * 8f, 0, 0);
            }
            else
            {
                float s = Mathf.Sin(m_Phase) * Mathf.Clamp01(m_Speed / 3f) * 28f;
                m_ArmR.localRotation = Quaternion.Euler(-s, 0, 6f);
                m_ArmL.localRotation = Quaternion.Euler(s, 0, -6f);
                // 걸을 때 팔꿈치를 살짝 굽힌다
                elbowL = elbowR = Quaternion.Euler(-8f - Mathf.Clamp01(m_Speed / 3f) * 14f, 0, 0);
            }
            m_ElbowL.localRotation = elbowL;
            m_ElbowR.localRotation = elbowR;
            m_WristL.localRotation = wristL;
            m_WristR.localRotation = wristR;
            if (m_ShowHands)
            {
                // 손가락은 위로, 손등(바깥쪽 면)은 몸 앞쪽(카메라)으로
                m_WristR.rotation = Quaternion.LookRotation(Model.right, -Model.up);
                m_WristL.rotation = Quaternion.LookRotation(-Model.right, -Model.up);
            }
        }

        Vector3 m_HeadBase;
        float m_NextBlink, m_BlinkEnd;

        /// <summary>살아 있는 느낌: 숨쉬기, 고개 살짝 기울이기, 깜빡임, 머리 다발 흔들림.</summary>
        void UpdateLife()
        {
            float t = Time.time;
            float move = Mathf.Clamp01(m_Speed / 3.5f);
            m_Head.localPosition = m_HeadBase + new Vector3(0, Mathf.Sin(t * 1.7f) * 0.0025f * (1f - move), 0);
            m_Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.6f) * 1.5f * (1f - move), Mathf.Sin(t * 0.37f) * 3f * (1f - move), Mathf.Sin(t * 0.45f) * 2.5f * (1f - move));
            if (t > m_NextBlink)
            {
                SetEyesClosed(true);
                m_BlinkEnd = t + 0.11f;
                m_NextBlink = t + Random.Range(2.2f, 5.5f);
            }
            else if (m_BlinkEnd > 0f && t > m_BlinkEnd)
            {
                SetEyesClosed(false);
                m_BlinkEnd = 0f;
            }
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
            if (!m_Dead) UpdateLife();
            if (m_Dead)
            {
                m_DeathT = Mathf.Min(1f, m_DeathT + Time.deltaTime * 2.5f);
                float e = 1f - (1f - m_DeathT) * (1f - m_DeathT);
                Model.localRotation = Quaternion.AngleAxis(Mathf.Lerp(0, 90f, e), m_DeathAxis);
                Model.localPosition = new Vector3(0, Mathf.Lerp(0, 0.16f, e), 0);
                return;
            }
            float amount = Mathf.Clamp01(m_Speed / 3.5f);
            m_Phase += Time.deltaTime * (4f + m_Speed * 2.2f);
            float swing = Mathf.Sin(m_Phase) * 32f * amount;
            m_LegL.localRotation = Quaternion.Euler(swing, 0, 0);
            m_LegR.localRotation = Quaternion.Euler(-swing, 0, 0);
            // 다리가 뒤로 갈 때 무릎을 굽힌다
            m_KneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(m_Phase - 1.2f)) * 38f * amount, 0, 0);
            m_KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(m_Phase - 1.2f)) * 38f * amount, 0, 0);
            float bob = Mathf.Abs(Mathf.Sin(m_Phase)) * 0.035f * amount;
            // 다리를 제외한 몸통을 살짝 들썩이게: 모델 전체를 올리면 발이 뜨므로 작게만
            Model.localPosition = new Vector3(0, bob * 0.5f, 0);
            m_Crouch = Mathf.MoveTowards(m_Crouch, m_CrouchTarget, Time.deltaTime * 6f);
            Model.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.68f, m_Crouch), 1f);
            m_Recoil = Mathf.MoveTowards(m_Recoil, 0f, Time.deltaTime * 9f);
            m_Flinch = Mathf.MoveTowards(m_Flinch, 0f, Time.deltaTime * 6f);
            Model.localRotation = Quaternion.AngleAxis(m_Flinch * 14f, m_FlinchAxis);
            ApplyArmPose(m_Recoil);
        }
    }
}
