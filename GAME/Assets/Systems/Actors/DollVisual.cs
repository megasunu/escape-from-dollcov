using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 기본 도형으로 만든 임시 미소녀 인형 모델. 3단계(미술)에서 정식 모델로 교체한다.
    /// 부위별 판정 충돌체와 걷기 동작, 장비 겉모습을 담당한다.
    /// </summary>
    public class DollVisual : MonoBehaviour
    {
        public struct Palette
        {
            public Color Skin, Hair, Outfit, OutfitAccent, Legs, Eyes, Shoes;
            /// <summary>머리 모양 (HairStyleNames). -1이면 Build의 양갈래 여부를 따른다.</summary>
            public int HairStyle;
            /// <summary>장식 (AccessoryNames). 0은 없음.</summary>
            public int Accessory;
        }

        public static readonly string[] HairStyleNames = { "양갈래", "포니테일", "단발", "긴 생머리", "똥머리" };
        public static readonly string[] AccessoryNames = { "없음", "큰 리본", "고양이 귀", "안경", "꽃 머리핀" };
        // 색 목록은 Data/Appearance 에 있다 (모드로 더할 수 있음). 화면에서 자주 읽으므로 바뀔 때만 다시 만든다.
        static int s_LookVersion = -1;
        static Color[] s_Eye, s_Hair, s_Outfit;
        static string[] s_EyeN, s_HairN, s_OutfitN;

        static void EnsureLooks()
        {
            if (s_LookVersion == LookDatabase.Version && s_Hair != null) return;
            s_LookVersion = LookDatabase.Version;
            Load(LookSlot.Eyes, out s_Eye, out s_EyeN, 0x4C8CF2);
            Load(LookSlot.Hair, out s_Hair, out s_HairN, 0xFAA8C7);
            Load(LookSlot.Outfit, out s_Outfit, out s_OutfitN, 0x384061);
        }

        static void Load(LookSlot slot, out Color[] colors, out string[] names, int fallback)
        {
            var list = LookDatabase.Colors(slot);
            if (list.Count == 0) { colors = new[] { Mats.Hex(fallback) }; names = new[] { "기본" }; return; }
            colors = new Color[list.Count];
            names = new string[list.Count];
            for (int i = 0; i < list.Count; i++) { colors[i] = Mats.Hex(list[i].Rgb); names[i] = list[i].Name; }
        }

        public static Color[] EyeColors { get { EnsureLooks(); return s_Eye; } }
        public static string[] EyeColorNames { get { EnsureLooks(); return s_EyeN; } }
        public static Color[] HairColors { get { EnsureLooks(); return s_Hair; } }
        public static string[] HairColorNames { get { EnsureLooks(); return s_HairN; } }
        public static Color[] OutfitColors { get { EnsureLooks(); return s_Outfit; } }
        public static string[] OutfitColorNames { get { EnsureLooks(); return s_OutfitN; } }

        public static Palette PlayerPalette(int hair, int outfit, int style = 0, int eyes = 0, int accessory = 0)
        {
            var o = OutfitColors[Mathf.Abs(outfit) % OutfitColors.Length];
            return new Palette
            {
                HairStyle = Mathf.Abs(style) % HairStyleNames.Length,
                Accessory = Mathf.Abs(accessory) % AccessoryNames.Length,
                Skin = new Color(1f, 0.89f, 0.82f),
                Hair = HairColors[Mathf.Abs(hair) % HairColors.Length],
                Outfit = o,
                OutfitAccent = Color.Lerp(o, Color.black, 0.35f),
                Legs = new Color(0.12f, 0.12f, 0.14f),
                Eyes = EyeColors[Mathf.Abs(eyes) % EyeColors.Length],
                Shoes = new Color(0.2f, 0.12f, 0.1f),
            };
        }

        /// <summary>우두머리 인형사: 검은 드레스, 금발, 보랏빛 눈.</summary>
        public static Palette BossPalette()
        {
            var outfit = new Color(0.12f, 0.08f, 0.16f);
            return new Palette
            {
                HairStyle = 4,
                Accessory = 1,
                Skin = new Color(0.95f, 0.93f, 0.92f),
                Hair = new Color(0.95f, 0.8f, 0.35f),
                Outfit = outfit,
                OutfitAccent = new Color(0.75f, 0.6f, 0.2f),
                Legs = new Color(0.08f, 0.08f, 0.1f),
                Eyes = new Color(0.75f, 0.3f, 1f),
                Shoes = new Color(0.05f, 0.05f, 0.05f),
            };
        }

        public static Palette EnemyPalette(System.Random rng, bool elite)
        {
            float g = 0.75f + (float)rng.NextDouble() * 0.2f;
            var outfit = elite ? new Color(0.35f, 0.08f, 0.1f) : new Color(0.3f + (float)rng.NextDouble() * 0.2f, 0.3f, 0.3f);
            return new Palette
            {
                HairStyle = -1,
                Skin = new Color(g, g * 0.97f, g * 0.95f), // 도자기 피부
                Hair = elite ? new Color(0.9f, 0.9f, 0.92f) : new Color(0.25f + (float)rng.NextDouble() * 0.3f, 0.2f, 0.2f),
                Outfit = outfit,
                OutfitAccent = Color.Lerp(outfit, Color.black, 0.4f),
                Legs = new Color(0.2f, 0.2f, 0.2f),
                Eyes = new Color(1f, 0.15f, 0.1f), // 붉은 눈
                Shoes = new Color(0.1f, 0.1f, 0.1f),
            };
        }

        public Transform Model { get; private set; }
        public Transform Muzzle { get; private set; }
        public readonly List<Hitbox> Hitboxes = new List<Hitbox>();

        Transform m_LegL, m_LegR, m_ArmL, m_ArmR;
        GameObject m_Gun, m_Armor, m_Backpack, m_Helmet, m_Blade;
        float m_Crouch;
        float m_CrouchTarget;
        float m_Phase;
        float m_Speed;
        bool m_Dead;
        bool m_Armed = true;
        float m_Recoil;
        /// <summary>맞았을 때 몸이 밀리는 기울기 (모델 기준 축과 각도).</summary>
        Vector3 m_FlinchAxis = Vector3.right;
        float m_Flinch;
        Vector3 m_DeathAxis = Vector3.right;
        float m_DeathT;

        public static DollVisual Build(Transform parent, Actor owner, Palette p, bool twinTails)
        {
            var root = new GameObject("인형 모델");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<DollVisual>();
            v.Construct(owner, p, twinTails);
            return v;
        }

        void Construct(Actor owner, Palette p, bool twinTails)
        {
            Model = transform;

            // 다리 (엉덩이 관절 기준으로 흔들림)
            m_LegL = Pivot("왼다리 관절", new Vector3(-0.09f, 0.78f, 0f));
            m_LegR = Pivot("오른다리 관절", new Vector3(0.09f, 0.78f, 0f));
            Part(PrimitiveType.Capsule, m_LegL, new Vector3(0, -0.38f, 0), new Vector3(0.12f, 0.36f, 0.12f), p.Legs, owner, BodyPartType.LeftLeg);
            Part(PrimitiveType.Capsule, m_LegR, new Vector3(0, -0.38f, 0), new Vector3(0.12f, 0.36f, 0.12f), p.Legs, owner, BodyPartType.RightLeg);
            Prim.Box(m_LegL, new Vector3(0, -0.74f, 0.03f), new Vector3(0.11f, 0.07f, 0.18f), p.Shoes, false);
            Prim.Box(m_LegR, new Vector3(0, -0.74f, 0.03f), new Vector3(0.11f, 0.07f, 0.18f), p.Shoes, false);

            // 치마 (배 판정)
            Part(PrimitiveType.Cylinder, Model, new Vector3(0, 0.77f, 0), new Vector3(0.42f, 0.09f, 0.36f), p.OutfitAccent, owner, BodyPartType.Stomach);
            Prim.Make(PrimitiveType.Cylinder, Model, new Vector3(0, 0.71f, 0), new Vector3(0.46f, 0.03f, 0.4f), p.OutfitAccent, false);

            // 몸통 (가슴 판정)
            Part(PrimitiveType.Capsule, Model, new Vector3(0, 1.07f, 0), new Vector3(0.3f, 0.24f, 0.22f), p.Outfit, owner, BodyPartType.Chest);
            // 리본
            Prim.Box(Model, new Vector3(0, 1.24f, 0.11f), new Vector3(0.12f, 0.06f, 0.03f), new Color(0.85f, 0.15f, 0.25f), false);

            // 머리 (머리 판정)
            Part(PrimitiveType.Sphere, Model, new Vector3(0, 1.47f, 0), new Vector3(0.3f, 0.3f, 0.3f), p.Skin, owner, BodyPartType.Head);
            Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0, 1.505f, -0.035f), new Vector3(0.335f, 0.335f, 0.335f), p.Hair, false, "머리카락");
            Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0, 1.565f, 0.03f), new Vector3(0.31f, 0.18f, 0.28f), p.Hair, false, "앞머리");
            int style = p.HairStyle >= 0 ? p.HairStyle : (twinTails ? 0 : 2);
            BuildHair(style, p.Hair);
            BuildAccessory(p.Accessory, p.Hair);
            // 눈
            Prim.Make(PrimitiveType.Sphere, Model, new Vector3(-0.055f, 1.465f, 0.138f), new Vector3(0.05f, 0.07f, 0.03f), p.Eyes, false, "눈");
            Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0.055f, 1.465f, 0.138f), new Vector3(0.05f, 0.07f, 0.03f), p.Eyes, false, "눈");

            // 팔 (총을 겨누는 자세)
            m_ArmL = Pivot("왼팔 관절", new Vector3(-0.19f, 1.26f, 0f));
            m_ArmR = Pivot("오른팔 관절", new Vector3(0.19f, 1.26f, 0f));
            Part(PrimitiveType.Capsule, m_ArmL, new Vector3(0, -0.21f, 0), new Vector3(0.085f, 0.21f, 0.085f), p.Outfit, owner, BodyPartType.LeftArm);
            Part(PrimitiveType.Capsule, m_ArmR, new Vector3(0, -0.21f, 0), new Vector3(0.085f, 0.21f, 0.085f), p.Outfit, owner, BodyPartType.RightArm);
            Prim.Make(PrimitiveType.Sphere, m_ArmL, new Vector3(0, -0.42f, 0), Vector3.one * 0.08f, p.Skin, false, "손");
            Prim.Make(PrimitiveType.Sphere, m_ArmR, new Vector3(0, -0.42f, 0), Vector3.one * 0.08f, p.Skin, false, "손");

            // 총
            m_Gun = new GameObject("총");
            m_Gun.transform.SetParent(Model, false);
            var muzzle = new GameObject("총구");
            muzzle.transform.SetParent(m_Gun.transform, false);
            Muzzle = muzzle.transform;

            // 장비 겉모습
            m_Armor = Prim.Box(Model, new Vector3(0, 1.08f, 0), new Vector3(0.36f, 0.34f, 0.28f), new Color(0.3f, 0.36f, 0.28f), false, "방탄조끼");
            m_Backpack = Prim.Box(Model, new Vector3(0, 1.1f, -0.2f), new Vector3(0.3f, 0.34f, 0.16f), new Color(0.4f, 0.34f, 0.24f), false, "배낭");
            m_Helmet = Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0, 1.56f, -0.01f), new Vector3(0.36f, 0.26f, 0.37f), new Color(0.3f, 0.34f, 0.28f), false, "방탄모");
            m_Armor.SetActive(false);
            m_Backpack.SetActive(false);
            m_Helmet.SetActive(false);

            SetWeapon(null);
            ApplyArmPose(0f);
        }

        void BuildHair(int style, Color hair)
        {
            switch (style)
            {
                case 0: // 양갈래
                    Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0, 1.3f, -0.11f), new Vector3(0.26f, 0.2f, 0.1f), hair, false, "뒷머리");
                    var tl = Prim.Make(PrimitiveType.Capsule, Model, new Vector3(-0.19f, 1.36f, -0.06f), new Vector3(0.09f, 0.21f, 0.09f), hair, false, "양갈래");
                    tl.transform.localRotation = Quaternion.Euler(0, 0, -14f);
                    var tr = Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0.19f, 1.36f, -0.06f), new Vector3(0.09f, 0.21f, 0.09f), hair, false, "양갈래");
                    tr.transform.localRotation = Quaternion.Euler(0, 0, 14f);
                    break;
                case 1: // 포니테일
                    Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0, 1.58f, -0.17f), new Vector3(0.09f, 0.09f, 0.09f), hair * 0.85f, false, "묶음");
                    var pony = Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0, 1.38f, -0.22f), new Vector3(0.1f, 0.2f, 0.1f), hair, false, "포니테일");
                    pony.transform.localRotation = Quaternion.Euler(18f, 0, 0);
                    break;
                case 2: // 단발
                    Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0, 1.42f, -0.04f), new Vector3(0.35f, 0.22f, 0.33f), hair, false, "단발");
                    break;
                case 3: // 긴 생머리
                    Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0, 1.22f, -0.12f), new Vector3(0.3f, 0.3f, 0.1f), hair, false, "긴 머리");
                    break;
                default: // 똥머리 (위로 둥글게 묶음)
                    Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0, 1.32f, -0.11f), new Vector3(0.24f, 0.16f, 0.09f), hair, false, "뒷머리");
                    Prim.Make(PrimitiveType.Sphere, Model, new Vector3(-0.1f, 1.67f, -0.04f), new Vector3(0.12f, 0.12f, 0.12f), hair, false, "똥머리");
                    Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0.1f, 1.67f, -0.04f), new Vector3(0.12f, 0.12f, 0.12f), hair, false, "똥머리");
                    break;
            }
        }

        void BuildAccessory(int acc, Color hair)
        {
            switch (acc)
            {
                case 1: // 큰 리본
                    var red = new Color(0.9f, 0.2f, 0.3f);
                    var l = Prim.Box(Model, new Vector3(-0.07f, 1.66f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    l.transform.localRotation = Quaternion.Euler(0, 0, 20f);
                    var r = Prim.Box(Model, new Vector3(0.07f, 1.66f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    r.transform.localRotation = Quaternion.Euler(0, 0, -20f);
                    Prim.Box(Model, new Vector3(0, 1.66f, -0.06f), new Vector3(0.04f, 0.05f, 0.04f), red * 0.8f, false, "리본 매듭");
                    break;
                case 2: // 고양이 귀
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = Prim.Box(Model, new Vector3(0.1f * s, 1.66f, 0f), new Vector3(0.07f, 0.09f, 0.03f), hair, false, "고양이 귀");
                        ear.transform.localRotation = Quaternion.Euler(0, 0, -25f * s + 45f);
                        var inner = Prim.Box(ear.transform, new Vector3(0, -0.05f, 0.55f), new Vector3(0.6f, 0.6f, 0.2f), new Color(1f, 0.75f, 0.8f), false, "귀 안쪽");
                        _ = inner;
                    }
                    break;
                case 3: // 안경
                    var frame = new Color(0.15f, 0.12f, 0.12f);
                    for (int s = -1; s <= 1; s += 2)
                        Prim.Make(PrimitiveType.Cylinder, Model, new Vector3(0.055f * s, 1.465f, 0.152f), new Vector3(0.075f, 0.004f, 0.075f), frame, false, "안경알")
                            .transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Prim.Box(Model, new Vector3(0, 1.47f, 0.153f), new Vector3(0.04f, 0.008f, 0.008f), frame, false, "안경 다리");
                    break;
                case 4: // 꽃 머리핀
                    var petal = new Color(1f, 0.85f, 0.4f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0.13f + Mathf.Cos(a) * 0.025f, 1.6f + Mathf.Sin(a) * 0.025f, 0.08f), Vector3.one * 0.03f, petal, false, "꽃잎");
                    }
                    Prim.Make(PrimitiveType.Sphere, Model, new Vector3(0.13f, 1.6f, 0.085f), Vector3.one * 0.025f, new Color(0.95f, 0.5f, 0.2f), false, "꽃술");
                    break;
            }
        }

        Transform Pivot(string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Model, false);
            t.localPosition = pos;
            return t;
        }

        void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Actor owner, BodyPartType part)
        {
            var go = Prim.Make(type, parent, pos, scale, c, true, HealthModel.PartNames[(int)part]);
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
                m_Gun.transform.localPosition = new Vector3(0.12f, 1.1f, 0.3f);
                Muzzle.localPosition = new Vector3(0, 0, 0.2f);
                ApplyArmPose(m_Recoil);
                return;
            }
            float length = 0.18f + def.Width * 0.13f;
            float thick = def.Height >= 2 ? 0.09f : 0.065f;
            var col = Mats.Hex(def.Color);
            m_Gun.transform.localPosition = new Vector3(0.1f, 1.12f, 0.3f);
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
        }

        public void SetArmor(bool on, ItemDefinition def = null)
        {
            m_Armor.SetActive(on);
            if (on && def != null) m_Armor.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
        }

        public void SetHelmet(bool on, ItemDefinition def = null)
        {
            m_Helmet.SetActive(on);
            if (on && def != null) m_Helmet.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
        }

        GameObject m_HeldNade;
        bool m_NadeAiming;

        /// <summary>투척물을 손에 든 모습 (null이면 내려놓음). 조준 중이면 팔을 뒤로 젖힌다.</summary>
        public void SetHeldThrowable(Color? color, bool aiming)
        {
            if (color.HasValue && m_HeldNade == null)
            {
                m_HeldNade = Prim.Make(PrimitiveType.Sphere, m_ArmR, new Vector3(0, -0.47f, 0.03f), Vector3.one * 0.12f, color.Value, false, "든 투척물");
            }
            if (m_HeldNade != null)
            {
                m_HeldNade.SetActive(color.HasValue);
                if (color.HasValue) m_HeldNade.GetComponent<Renderer>().sharedMaterial = Mats.Get(color.Value);
            }
            m_NadeAiming = aiming;
        }

        /// <summary>근접 무기(큰 가위)를 든 모습.</summary>
        public void SetBlade(bool on)
        {
            if (on && m_Blade == null)
            {
                m_Blade = new GameObject("가위");
                m_Blade.transform.SetParent(m_ArmR, false);
                m_Blade.transform.localPosition = new Vector3(0, -0.45f, 0.05f);
                var a = Prim.Box(m_Blade.transform, new Vector3(0.02f, -0.22f, 0), new Vector3(0.03f, 0.45f, 0.06f), new Color(0.75f, 0.75f, 0.8f), false, "날");
                a.transform.localRotation = Quaternion.Euler(0, 0, 6f);
                var b = Prim.Box(m_Blade.transform, new Vector3(-0.02f, -0.22f, 0), new Vector3(0.03f, 0.45f, 0.06f), new Color(0.7f, 0.7f, 0.75f), false, "날");
                b.transform.localRotation = Quaternion.Euler(0, 0, -6f);
                Prim.Make(PrimitiveType.Cylinder, m_Blade.transform, Vector3.zero, new Vector3(0.1f, 0.02f, 0.1f), new Color(0.6f, 0.1f, 0.15f), false, "손잡이");
            }
            if (m_Blade != null) m_Blade.SetActive(on);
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
            m_Backpack.transform.localPosition = new Vector3(0, 1.1f, -0.18f - 0.04f * s);
            if (def != null) m_Backpack.GetComponent<Renderer>().sharedMaterial = Mats.Get(def.Color);
        }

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
            if (m_HeldNade != null && m_HeldNade.activeSelf)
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
            }
        }

        void Update()
        {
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
