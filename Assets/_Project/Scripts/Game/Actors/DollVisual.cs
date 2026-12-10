using System.Collections.Generic;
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
        }

        public static readonly Color[] HairColors =
        {
            new Color(0.98f, 0.66f, 0.78f), // 분홍
            new Color(0.95f, 0.88f, 0.62f), // 금발
            new Color(0.55f, 0.75f, 0.98f), // 하늘
            new Color(0.92f, 0.92f, 0.95f), // 은발
            new Color(0.25f, 0.2f, 0.22f),  // 흑발
            new Color(0.62f, 0.38f, 0.26f), // 갈색
            new Color(0.75f, 0.55f, 0.95f), // 보라
        };

        public static readonly string[] HairColorNames = { "벚꽃 분홍", "금발", "하늘색", "은발", "흑발", "밤색", "라벤더" };

        public static readonly Color[] OutfitColors =
        {
            new Color(0.22f, 0.25f, 0.38f), // 남색 교복
            new Color(0.95f, 0.95f, 0.97f), // 흰색
            new Color(0.15f, 0.15f, 0.17f), // 검정
            new Color(0.42f, 0.48f, 0.32f), // 국방색
            new Color(0.62f, 0.18f, 0.22f), // 자주
        };

        public static readonly string[] OutfitColorNames = { "남색 제복", "흰 제복", "검은 제복", "국방색 전투복", "자주 제복" };

        public static Palette PlayerPalette(int hair, int outfit)
        {
            var o = OutfitColors[Mathf.Abs(outfit) % OutfitColors.Length];
            return new Palette
            {
                Skin = new Color(1f, 0.89f, 0.82f),
                Hair = HairColors[Mathf.Abs(hair) % HairColors.Length],
                Outfit = o,
                OutfitAccent = Color.Lerp(o, Color.black, 0.35f),
                Legs = new Color(0.12f, 0.12f, 0.14f),
                Eyes = new Color(0.3f, 0.55f, 0.95f),
                Shoes = new Color(0.2f, 0.12f, 0.1f),
            };
        }

        /// <summary>우두머리 인형사: 검은 드레스, 금발, 보랏빛 눈.</summary>
        public static Palette BossPalette()
        {
            var outfit = new Color(0.12f, 0.08f, 0.16f);
            return new Palette
            {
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
            Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0, 1.3f, -0.11f), new Vector3(0.26f, 0.2f, 0.1f), p.Hair, false, "뒷머리");
            if (twinTails)
            {
                var tl = Prim.Make(PrimitiveType.Capsule, Model, new Vector3(-0.19f, 1.36f, -0.06f), new Vector3(0.09f, 0.21f, 0.09f), p.Hair, false, "양갈래");
                tl.transform.localRotation = Quaternion.Euler(0, 0, -14f);
                var tr = Prim.Make(PrimitiveType.Capsule, Model, new Vector3(0.19f, 1.36f, -0.06f), new Vector3(0.09f, 0.21f, 0.09f), p.Hair, false, "양갈래");
                tr.transform.localRotation = Quaternion.Euler(0, 0, 14f);
            }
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
            if (m_Blade != null && m_Blade.activeSelf)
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
                Model.localRotation = Quaternion.Euler(Mathf.Lerp(0, -90f, e), 0, Mathf.Lerp(0, 12f, e));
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
            ApplyArmPose(m_Recoil);
        }
    }
}
