using System.Collections.Generic;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손에 든 총의 모양. 무기 성능(산탄 수·연사·탄창·너비)으로 종류를 나눠
    /// 권총·기관권총·기관단총·카빈·돌격소총·지정사수소총·볼트액션·산탄총·경기관총의 실루엣을 다르게 만든다.
    /// 부착물(조준경·개머리판·탄창·손잡이·총열·총구·총열 덮개·부착물 1~4·총검)도 보이게 그린다.
    /// 조각들은 정점 색을 쓰는 그물 하나로 합쳐 총 하나를 한 번에 그린다.
    /// 총의 원점은 오른손이 쥐는 손잡이 윗부분이고 +z 가 총구 쪽이다.
    /// </summary>
    public partial class DollVisual
    {
        public enum GunKind { Pistol, MachinePistol, Smg, Carbine, Rifle, Dmr, Bolt, Shotgun, Lmg }

        /// <summary>들고 있는 총의 종류.</summary>
        public GunKind Kind { get; private set; }
        /// <summary>총의 세기 (총구 불꽃·반동 크기). 권총 0.7 ~ 산탄총 1.45.</summary>
        public float GunPower { get; private set; } = 1f;
        /// <summary>소음기를 달았는가.</summary>
        public bool GunSuppressed { get; private set; }
        /// <summary>총구 불꽃 크기 배율 (소염기).</summary>
        public float GunFlash { get; private set; } = 1f;
        /// <summary>탄피 종류 (0: 권총탄, 1: 소총탄, 2: 산탄). -1 이면 튀지 않음.</summary>
        public int GunCasing { get; private set; }

        Vector3 m_EjectLocal;
        Mesh m_GunMesh;
        GameObject m_GunShape;

        // ── 1인칭 정조준에서 카메라 앞에 놓을 총 (FirstPersonGun 이 쓴다) ──
        Mesh m_BareSight;
        Material[] m_GunMats, m_BareSightMats;
        /// <summary>총 모양이 바뀔 때마다 오른다.</summary>
        public int GunVersion { get; private set; }
        public Mesh GunMesh => m_GunMesh;
        public Material[] GunMaterials => m_GunMats;
        public Mesh BareSightMesh => m_BareSight;
        public Material[] BareSightMaterials => m_BareSightMats;
        /// <summary>눈이 놓일 조준선의 높이와 조준기의 앞뒤 자리 (총 기준).</summary>
        public float SightY { get; private set; }
        public float SightZ { get; private set; }
        public bool LongGun => m_LongGun;
        public Vector3 EjectLocal => m_EjectLocal;

        void OnDestroy()
        {
            ReleaseAvatar();
            ReleaseBody();
            if (m_GunMesh != null) Destroy(m_GunMesh);
            if (m_BareSight != null) Destroy(m_BareSight);
        }

        /// <summary>성능으로 총 종류를 고른다 (모드로 더한 총도 비슷한 모양이 된다).</summary>
        public static GunKind Classify(ItemDefinition def)
        {
            var w = def.Weapon;
            if (w == null) return GunKind.Rifle;
            if (w.Pellets > 1) return GunKind.Shotgun;
            if (def.Width < 3) return w.Automatic ? GunKind.MachinePistol : GunKind.Pistol;
            if (w.MagazineSize >= 50) return GunKind.Lmg;
            if (!w.Automatic && w.FireInterval >= 0.9f) return GunKind.Bolt;
            if (!w.Automatic && def.Width >= 5) return GunKind.Dmr;
            if (def.Width <= 3) return w.Damage < 28f ? GunKind.Smg : GunKind.Carbine;
            return GunKind.Rifle;
        }

        static float PowerOf(GunKind k)
        {
            switch (k)
            {
                case GunKind.Pistol: return 0.7f;
                case GunKind.MachinePistol: return 0.65f;
                case GunKind.Smg: return 0.75f;
                case GunKind.Carbine: return 0.95f;
                case GunKind.Dmr: return 1.2f;
                case GunKind.Bolt: return 1.4f;
                case GunKind.Shotgun: return 1.45f;
                case GunKind.Lmg: return 1.1f;
                default: return 1f;
            }
        }

        /// <summary>탄피가 튀어나오는 자리와 튀는 쪽 (세계 기준).</summary>
        public void EjectPort(out Vector3 pos, out Vector3 right)
        {
            var gt = m_Gun.transform;
            pos = gt.TransformPoint(m_EjectLocal);
            right = (gt.right * 0.9f + gt.up * 0.3f - gt.forward * 0.15f).normalized;
        }

        /// <summary>들고 있는 총의 모양을 바꾼다.</summary>
        public void SetWeapon(ItemDefinition def) => SetWeapon(def, null);

        /// <summary>
        /// 총을 든 모습. 물건을 주면 부착물도 그린다.
        /// 너비 3칸 이상은 긴 총(개머리·앞손잡이), 그보다 작으면 권총으로 만든다.
        /// </summary>
        public void SetWeapon(ItemDefinition def, ItemInstance inst)
        {
            if (m_Dead) return; // 쓰러질 때 떨어뜨린 총은 그대로 둔다
            for (int i = m_Gun.transform.childCount - 1; i >= 0; i--)
            {
                var c = m_Gun.transform.GetChild(i);
                if (c != Muzzle) Destroy(c.gameObject);
            }
            if (m_GunMesh != null) { Destroy(m_GunMesh); m_GunMesh = null; }
            if (m_BareSight != null) { Destroy(m_BareSight); m_BareSight = null; }
            GunVersion++;
            m_Armed = def != null && def.Weapon != null;
            m_Gun.SetActive(m_Armed && m_FlashUntil <= 0f); // 근접 무기를 잠깐 꺼낸 동안에는 감춘 채로 둔다
            if (!m_Armed)
            {
                Muzzle.localPosition = new Vector3(0, 0, 0.2f);
                Pose(0f);
                return;
            }

            Kind = Classify(def);
            GunPower = PowerOf(Kind);
            var b = new GunBuilder();
            var col = Mats.Hex(def.Color);
            var dark = Color.Lerp(col, new Color(0.08f, 0.08f, 0.09f), 0.55f);
            var black = Mats.Hex(0x26262A);
            var wood = Color.Lerp(Mats.Hex(0x7A5232), col, 0.25f);
            m_GripR = new Vector3(0.03f, -0.032f, -0.014f);
            m_LongGun = Kind != GunKind.Pistol && Kind != GunKind.MachinePistol;

            m_LaserLocal = Vector3.zero;
            var muzzleAtt = inst?.GetAttachment(AttachmentSlot.Muzzle);
            var opticAtt = inst?.GetAttachment(AttachmentSlot.Optic);
            bool bigMag = inst?.GetAttachment(AttachmentSlot.Magazine) != null;
            GunSuppressed = muzzleAtt != null && muzzleAtt.Def.Attachment != null && muzzleAtt.Def.Attachment.NoiseMul < 0.6f;
            GunFlash = Mathf.Clamp01(inst?.Weapon?.FlashMul ?? 1f);

            float muzzleZ, muzzleY, opticY, opticZ;
            GunCasing = 1;
            if (!m_LongGun)
            {
                // ── 권총: 슬라이드, 몸체, 기운 손잡이, 방아쇠울, 가늠자 ──
                m_StockLen = 0f;
                b.Box(new Vector3(0, 0.03f, 0.05f), new Vector3(0.03f, 0.032f, 0.17f), col);
                b.Box(new Vector3(0, 0.044f, 0.0f), new Vector3(0.031f, 0.004f, 0.05f), dark, 0.5f);           // 슬라이드 홈
                b.Box(new Vector3(0, 0.007f, 0.045f), new Vector3(0.027f, 0.02f, 0.13f), dark);
                b.Box(new Vector3(0, -0.034f, -0.016f), new Vector3(0.028f, 0.085f, 0.038f), dark, 1f, 15f);
                TriggerGuard(b, dark, 0.03f, -0.002f);
                b.Box(new Vector3(0, 0.05f, -0.025f), new Vector3(0.014f, 0.008f, 0.006f), black, 0.4f);
                b.Box(new Vector3(0, 0.05f, 0.125f), new Vector3(0.006f, 0.008f, 0.006f), black, 0.4f);
                float magLen = Kind == GunKind.MachinePistol ? 0.08f : 0f;
                if (bigMag) magLen += 0.05f;
                if (magLen > 0f)
                    b.Box(new Vector3(0, -0.078f - magLen * 0.5f, -0.03f - magLen * 0.13f), new Vector3(0.024f, magLen + 0.01f, 0.032f), bigMag ? black : dark, 1f, 15f);
                else
                    b.Box(new Vector3(0, -0.08f, -0.029f), new Vector3(0.03f, 0.01f, 0.042f), black, 0.5f, 15f);
                muzzleZ = 0.135f;
                muzzleY = 0.03f;
                if (Kind == GunKind.MachinePistol)
                {
                    // 기관권총: 총구 앞 반동 제어 덩어리와 앞손잡이
                    b.Box(new Vector3(0, 0.03f, 0.15f), new Vector3(0.034f, 0.036f, 0.03f), dark);
                    b.Box(new Vector3(0, -0.02f, 0.09f), new Vector3(0.02f, 0.05f, 0.022f), dark, 0.6f, -5f);
                    muzzleZ = 0.165f;
                }
                m_GripL = new Vector3(-0.028f, -0.05f, -0.004f);
                opticY = 0.055f;
                opticZ = 0.03f;
                m_EjectLocal = new Vector3(0.018f, 0.045f, 0.04f);
                GunCasing = 0;
            }
            else
            {
                BuildLongGun(b, col, dark, black, wood, bigMag, out muzzleZ, out muzzleY, out opticY, out opticZ);
            }

            // ── 부착물 ──
            // 총열: 긴 총열은 총구 앞으로 더 뻗고, 짧은 총열은 총구 끝에 짧은 띠만 보인다
            var barrelAtt = inst?.GetAttachment(AttachmentSlot.Barrel)?.Def.Attachment;
            if (barrelAtt != null)
            {
                if (barrelAtt.Kind == AttachmentKind.LongBarrel)
                {
                    float ext = m_LongGun ? 0.11f : 0.05f;
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + ext * 0.5f), m_LongGun ? 0.024f : 0.018f, ext, black);
                    muzzleZ += ext;
                }
                else b.Tube(new Vector3(0, muzzleY, muzzleZ - 0.01f), m_LongGun ? 0.03f : 0.022f, 0.02f, Mats.Hex(0x4A4A50), 0.4f);
            }
            float sightFront = muzzleZ - 0.03f;
            AttachmentShapes(b, inst, black, dark, muzzleY, muzzleZ, opticY);
            // 총검: 소음기·제어기 길이를 더하기 전의 맨 총구 아래에 단다 (소음기가 있으면 겹치지 않게 더 내려 단다)
            var bayonet = WeaponRules.BayonetOf(inst);
            if (bayonet != null) BayonetShape(b, bayonet.Def, muzzleY, muzzleZ, GunSuppressed);
            if (muzzleAtt != null)
            {
                if (GunSuppressed)
                {
                    float len = m_LongGun ? 0.19f : 0.13f, dia = m_LongGun ? 0.046f : 0.036f;
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + len * 0.5f), dia, len, black);
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + len - 0.006f), dia * 0.75f, 0.014f, Mats.Hex(0x3A3A40), 0.4f);
                    muzzleZ += len;
                }
                else if (muzzleAtt.Def.AttachKindOf == AttachmentKind.FlashHider)
                {
                    // 소염기: 가는 목과 앞으로 갈라진 네 갈래 살
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + 0.012f), 0.026f, 0.024f, black);
                    for (int i = 0; i < 4; i++)
                        b.Box(new Vector3(i < 2 ? (i * 2 - 1) * 0.01f : 0f, muzzleY + (i < 2 ? 0f : (i * 2 - 5) * 0.01f), muzzleZ + 0.045f), new Vector3(0.006f, 0.006f, 0.045f), black, 0.4f);
                    muzzleZ += 0.067f;
                }
                else if (muzzleAtt.Def.AttachKindOf == AttachmentKind.Choke)
                {
                    // 초크: 총열 끝을 감싼 매끈한 통과 홈 난 테
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + 0.022f), 0.036f, 0.044f, black);
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + 0.048f), 0.03f, 0.01f, Mats.Hex(0x6A6A70), 0.4f);
                    muzzleZ += 0.053f;
                }
                else if (muzzleAtt.Def.AttachKindOf == AttachmentKind.Duckbill)
                {
                    // 덕빌: 옆으로 넓어지는 납작한 부리
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + 0.012f), 0.036f, 0.024f, black);
                    b.Box(new Vector3(0, muzzleY, muzzleZ + 0.036f), new Vector3(0.05f, 0.026f, 0.03f), black, 0.6f);
                    b.Box(new Vector3(0, muzzleY, muzzleZ + 0.062f), new Vector3(0.07f, 0.02f, 0.03f), black, 0.6f);
                    b.Box(new Vector3(0, muzzleY, muzzleZ + 0.0775f), new Vector3(0.058f, 0.009f, 0.002f), new Color(0.05f, 0.05f, 0.05f), 0f);
                    muzzleZ += 0.079f;
                }
                else
                {
                    // 반동 제어기: 짧은 통과 위로 뚫린 구멍
                    b.Tube(new Vector3(0, muzzleY, muzzleZ + 0.03f), 0.03f, 0.06f, black);
                    b.Box(new Vector3(0, muzzleY + 0.014f, muzzleZ + 0.02f), new Vector3(0.012f, 0.006f, 0.008f), new Color(0.05f, 0.05f, 0.05f), 0.3f);
                    b.Box(new Vector3(0, muzzleY + 0.014f, muzzleZ + 0.04f), new Vector3(0.012f, 0.006f, 0.008f), new Color(0.05f, 0.05f, 0.05f), 0.3f);
                    muzzleZ += 0.06f;
                }
            }
            SightZ = opticZ;
            SightY = OpticShape(b, opticAtt?.Def.Attachment, black, muzzleY, opticY, opticZ, sightFront);
            // 조준경이 없으면 총에 달린 기본 가늠자로 겨눈다. 1인칭에서만 보이는 따로 된 그물로 둔다
            if (opticAtt == null)
            {
                var ib = new GunBuilder();
                NotchSight(ib, black, muzzleY, opticY, opticZ, sightFront, SightY);
                m_BareSight = ib.Bake(out m_BareSightMats);
            }

            m_GunMesh = b.Bake(out var mats);
            m_GunShape = new GameObject("총 모양");
            m_GunShape.transform.SetParent(m_Gun.transform, false);
            m_GunShape.AddComponent<MeshFilter>().sharedMesh = m_GunMesh;
            var mr = m_GunShape.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            m_GunMats = mats;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            Muzzle.localPosition = new Vector3(0, muzzleY, muzzleZ);
            Muzzle.localRotation = Quaternion.identity;
            if (!(inst != null && inst.Weapon.HasLaser)) m_LaserLocal = Muzzle.localPosition;
            Pose(0f);
        }

        /// <summary>
        /// 개머리판·손잡이·총열 덮개·부착물 1~4(아래·왼쪽·오른쪽·위)를 그린다. 총검은 따로 (BayonetShape).
        /// 왼손 자리(m_GripL)를 총열 아래의 기준으로 삼는다.
        /// </summary>
        void AttachmentShapes(GunBuilder b, ItemInstance inst, Color black, Color dark, float muzzleY, float muzzleZ, float opticY)
        {
            if (inst?.Attachments == null) return;
            float frontZ = m_LongGun ? Mathf.Max(0.12f, m_GripL.z) : 0.09f;
            float underY = m_LongGun ? Mathf.Min(m_GripL.y + 0.01f, muzzleY - 0.035f) : -0.006f;
            var stock = inst.GetAttachment(AttachmentSlot.Stock)?.Def.Attachment;
            if (stock != null)
            {
                bool heavy = stock.RecoilMul < 0.8f || stock.SpreadMul < 1f;
                float z0 = m_LongGun ? -Mathf.Max(0.12f, m_StockLen) : -0.05f;
                if (heavy) b.Box(new Vector3(0, 0.0f, z0 - 0.06f), new Vector3(0.036f, 0.075f, 0.16f), dark, 1f, -3f);
                else
                {
                    b.Box(new Vector3(0, 0.03f, z0 - 0.06f), new Vector3(0.01f, 0.01f, 0.16f), black, 0.5f);
                    b.Box(new Vector3(0, -0.01f, z0 - 0.06f), new Vector3(0.01f, 0.01f, 0.16f), black, 0.5f);
                }
                b.Box(new Vector3(0, 0.0f, z0 - 0.145f), new Vector3(0.038f, 0.085f, 0.014f), black, 0.6f);
                if (stock.SpreadMul < 1f) b.Box(new Vector3(0, 0.045f, z0 - 0.07f), new Vector3(0.03f, 0.016f, 0.08f), black, 0.5f); // 뺨받침
            }
            if (inst.GetAttachment(AttachmentSlot.Grip) != null)
                b.Box(new Vector3(0, -0.04f, -0.016f), new Vector3(0.038f, 0.07f, 0.044f), black, 0.8f, 15f);
            var hg = inst.GetAttachment(AttachmentSlot.Handguard)?.Def.Attachment;
            if (hg != null && m_LongGun)
            {
                float len = 0.1f + 0.045f * hg.RailSlots;
                b.Box(new Vector3(0, muzzleY - 0.005f, frontZ + 0.01f), new Vector3(0.05f, 0.05f, len), dark);
                b.Box(new Vector3(0, muzzleY + 0.022f, frontZ + 0.01f), new Vector3(0.022f, 0.006f, len), black, 0.4f); // 위 홈
            }
            for (int i = 0; i < AttachmentSlots.RailMax; i++)
            {
                var slot = AttachmentSlot.Rail1 + i;
                var it = inst.GetAttachment(slot);
                var st = it?.Def.Attachment;
                if (st == null) continue; // 총검은 BayonetShape
                var col = Mats.Hex(it.Def.Color);
                Vector3 c;
                switch (slot)
                {
                    case AttachmentSlot.Rail1: c = new Vector3(0, underY, frontZ); break;
                    case AttachmentSlot.Rail2: c = new Vector3(-0.034f, muzzleY, frontZ + 0.04f); break;
                    case AttachmentSlot.Rail3: c = new Vector3(0.034f, muzzleY, frontZ + 0.04f); break;
                    default: c = new Vector3(0, Mathf.Max(muzzleY + 0.035f, opticY - 0.01f), frontZ + 0.06f); break;
                }
                switch (st.Kind)
                {
                    case AttachmentKind.Foregrip:
                        b.Box(c + new Vector3(0, -0.035f, 0), new Vector3(0.024f, st.AimTimeMul < 1f ? 0.03f : 0.07f, 0.026f), col, 0.8f, st.AimTimeMul < 1f ? -35f : 0f);
                        break;
                    case AttachmentKind.Bipod:
                        b.Box(c + new Vector3(0, -0.006f, 0.02f), new Vector3(0.03f, 0.012f, 0.03f), col, 0.6f);
                        b.Box(c + new Vector3(-0.012f, -0.01f, 0.1f), new Vector3(0.008f, 0.008f, 0.16f), col, 0.4f);
                        b.Box(c + new Vector3(0.012f, -0.01f, 0.1f), new Vector3(0.008f, 0.008f, 0.16f), col, 0.4f);
                        break;
                    case AttachmentKind.GrenadeLauncher:
                        b.Tube(c + new Vector3(0, -0.03f, 0.04f), 0.05f, 0.2f, col);
                        b.Box(c + new Vector3(0, -0.07f, -0.03f), new Vector3(0.02f, 0.05f, 0.022f), black, 0.6f, 10f);
                        break;
                    case AttachmentKind.UnderShotgun:
                        b.Tube(c + new Vector3(0, -0.025f, 0.06f), 0.034f, 0.24f, col);
                        b.Box(c + new Vector3(0, -0.025f, -0.05f), new Vector3(0.036f, 0.04f, 0.06f), black);
                        break;
                    case AttachmentKind.Flashlight:
                        b.Tube(c + new Vector3(0, 0, 0.02f), 0.028f, 0.07f, col);
                        b.Tube(c + new Vector3(0, 0, 0.056f), 0.024f, 0.004f, new Color(1f, 0.97f, 0.8f), 0f);
                        break;
                    case AttachmentKind.Laser:
                        b.Box(c + new Vector3(0, 0, 0.01f), new Vector3(0.022f, 0.022f, 0.045f), col, 0.6f);
                        b.Box(c + new Vector3(0, 0, 0.034f), new Vector3(0.008f, 0.008f, 0.003f), new Color(1f, 0.2f, 0.2f), 0f);
                        break;
                    default:
                        b.Box(c, new Vector3(0.02f, 0.02f, 0.04f), col, 0.6f);
                        break;
                }
                if (st.Laser) m_LaserLocal = c + new Vector3(0, 0, 0.04f);
            }
        }

        /// <summary>레이저가 나오는 자리 (총 기준). 레이저가 없으면 총구.</summary>
        Vector3 m_LaserLocal;
        public Vector3 LaserOrigin => m_Gun.transform.TransformPoint(m_LaserLocal);

        /// <summary>조준기를 그리고 조준선 높이를 돌려준다. 무배율 조준기는 1인칭에서 들여다볼 수 있게 가운데가 뚫려 있다.</summary>
        static float OpticShape(GunBuilder b, AttachmentStats st, Color black, float muzzleY, float opticY, float opticZ, float frontZ)
        {
            if (st == null) return opticY + 0.022f;
            float y = opticY + 0.03f;
            float zoom = WeaponRules.ZoomOf(st);
            if (st.Kind == AttachmentKind.IronSight)
            {
                y = opticY + 0.024f;
                b.Box(new Vector3(0, opticY + 0.004f, opticZ), new Vector3(0.018f, 0.012f, 0.024f), black, 0.5f);
                b.Ring(new Vector3(0, y, opticZ), 0.0075f, 0.0115f, 0.006f, black, 0.4f);
                float baseY = Mathf.Min(muzzleY + 0.008f, y - 0.012f);
                b.Box(new Vector3(0, (baseY + y - 0.006f) * 0.5f, frontZ), new Vector3(0.012f, y - 0.006f - baseY, 0.012f), black, 0.5f);
                b.Box(new Vector3(0, y - 0.004f, frontZ), new Vector3(0.0026f, 0.008f, 0.003f), black, 0.15f);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new Vector3(s * 0.012f, y - 0.002f, frontZ), new Vector3(0.0025f, 0.018f, 0.01f), black, 0.3f);
                return y;
            }
            if (zoom > 1f)
            {
                // 배율 조준경: 배율이 높을수록 길고 앞알이 굵다
                float big = Mathf.Clamp01(Mathf.Log(zoom, 2f) / 4f);
                float len = Mathf.Lerp(0.05f, 0.17f, big), front = Mathf.Lerp(0.038f, 0.056f, big);
                b.Box(new Vector3(0, opticY + 0.006f, opticZ), new Vector3(0.02f, 0.012f, len * 0.75f), black, 0.5f);
                b.Tube(new Vector3(0, y, opticZ), 0.032f, len, black);
                b.Tube(new Vector3(0, y, opticZ + len * 0.5f + 0.015f), front, 0.04f, black);
                b.Tube(new Vector3(0, y, opticZ - len * 0.5f - 0.012f), 0.04f, 0.035f, black);
                b.Tube(new Vector3(0, y, opticZ + len * 0.5f + 0.036f), front * 0.82f, 0.004f, new Color(0.35f, 0.55f, 0.8f), 0f);   // 앞 유리
                b.Box(new Vector3(0, y + 0.02f, opticZ), new Vector3(0.012f, 0.012f, 0.016f), black, 0.4f);                           // 조절 손잡이
                if (zoom >= 8f) b.Box(new Vector3(0.02f, y, opticZ), new Vector3(0.012f, 0.012f, 0.016f), black, 0.4f);
                return y;
            }
            if (st.Kind == AttachmentKind.Holo)
            {
                // 홀로그램: 넓은 몸통 위에 네모난 창틀
                b.Box(new Vector3(0, opticY + 0.006f, opticZ), new Vector3(0.036f, 0.014f, 0.075f), black, 0.6f);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new Vector3(s * 0.0205f, y, opticZ + 0.012f), new Vector3(0.004f, 0.036f, 0.03f), black, 0.4f);
                b.Box(new Vector3(0, y + 0.0185f, opticZ + 0.012f), new Vector3(0.045f, 0.004f, 0.034f), black, 0.4f);
                return y;
            }
            // 레드닷: 받침 위의 짧고 뚫린 둥근 통
            b.Box(new Vector3(0, opticY + 0.005f, opticZ), new Vector3(0.02f, 0.014f, 0.036f), black, 0.5f);
            b.Ring(new Vector3(0, y, opticZ), 0.0155f, 0.0185f, 0.04f, black, 0.4f);
            return y;
        }

        /// <summary>총에 본디 달린 가늠자: 뒤는 홈 파인 가늠자, 앞은 가늠쇠 하나.</summary>
        static void NotchSight(GunBuilder b, Color black, float muzzleY, float opticY, float opticZ, float frontZ, float y)
        {
            b.Box(new Vector3(0, opticY + 0.003f, opticZ), new Vector3(0.024f, 0.016f, 0.008f), black, 0.3f);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * 0.0085f, y - 0.005f, opticZ), new Vector3(0.007f, 0.011f, 0.006f), black, 0.2f);
            float baseY = Mathf.Min(muzzleY + 0.006f, y - 0.01f);
            b.Box(new Vector3(0, (baseY + y) * 0.5f, frontZ), new Vector3(0.004f, y - baseY, 0.008f), black, 0.2f);
        }

        static void TriggerGuard(GunBuilder b, Color c, float z, float y)
        {
            b.Box(new Vector3(0, y - 0.03f, z), new Vector3(0.008f, 0.006f, 0.04f), c, 0.4f);
            b.Box(new Vector3(0, y - 0.017f, z + 0.019f), new Vector3(0.008f, 0.028f, 0.006f), c, 0.4f);
        }

        /// <summary>긴 총의 모양. 왼손 자리·개머리 길이·탄피 튀는 자리도 정한다.</summary>
        void BuildLongGun(GunBuilder b, Color col, Color dark, Color black, Color wood, bool bigMag,
            out float muzzleZ, out float muzzleY, out float opticY, out float opticZ)
        {
            var k = Kind;
            float hgBottom;
            // 손잡이 (볼트액션·산탄총은 개머리 목을 쥔다)
            if (k != GunKind.Bolt && k != GunKind.Shotgun)
                b.Box(new Vector3(0, -0.035f, -0.012f), new Vector3(0.034f, 0.085f, 0.04f), dark, 1f, 15f);
            TriggerGuard(b, dark, 0.03f, 0f);
            m_EjectLocal = new Vector3(0.026f, 0.045f, 0.07f);

            switch (k)
            {
                case GunKind.Smg:
                {
                    // 기관단총: 짧은 몸통, 곧은 탄창, 철사 개머리
                    m_StockLen = 0.22f;
                    b.Box(new Vector3(0, 0.03f, 0.05f), new Vector3(0.046f, 0.064f, 0.22f), col);
                    b.Box(new Vector3(0, 0.03f, 0.21f), new Vector3(0.04f, 0.048f, 0.1f), Color.Lerp(col, dark, 0.3f));
                    b.Tube(new Vector3(0, 0.035f, 0.32f), 0.02f, 0.14f, black);
                    b.Box(new Vector3(0, 0.05f, -0.13f), new Vector3(0.01f, 0.01f, 0.18f), black, 0.5f);
                    b.Box(new Vector3(0, 0.0f, -0.13f), new Vector3(0.01f, 0.01f, 0.18f), black, 0.5f);
                    b.Box(new Vector3(0, 0.022f, -0.225f), new Vector3(0.034f, 0.075f, 0.014f), black, 0.6f);
                    float ml = bigMag ? 0.17f : 0.12f;
                    b.Box(new Vector3(0, -0.01f - ml * 0.5f, 0.085f), new Vector3(0.026f, ml, 0.034f), bigMag ? black : dark, 1f, -6f);
                    b.Box(new Vector3(0, 0.072f, 0.24f), new Vector3(0.008f, 0.02f, 0.008f), black, 0.4f);
                    b.Box(new Vector3(0, 0.068f, -0.03f), new Vector3(0.02f, 0.014f, 0.012f), black, 0.4f);
                    muzzleZ = 0.39f; muzzleY = 0.035f;
                    hgBottom = 0.03f - 0.024f;
                    m_GripL = new Vector3(0, hgBottom - 0.016f, 0.21f);
                    opticY = 0.062f; opticZ = 0.06f;
                    GunCasing = 0;
                    break;
                }
                case GunKind.Shotgun:
                {
                    // 펌프식 산탄총: 나무 개머리, 굵은 총열, 아래 대롱 탄창, 펌프 손잡이
                    m_StockLen = 0.24f;
                    b.Box(new Vector3(0, 0.005f, -0.14f), new Vector3(0.04f, 0.085f, 0.2f), wood, 1f, -4f);
                    b.Box(new Vector3(0, 0.012f, -0.02f), new Vector3(0.034f, 0.05f, 0.07f), wood, 1f, 10f);
                    b.Box(new Vector3(0, -0.04f, -0.245f), new Vector3(0.042f, 0.09f, 0.012f), black, 0.5f);
                    b.Box(new Vector3(0, 0.035f, 0.06f), new Vector3(0.046f, 0.066f, 0.16f), col);
                    b.Tube(new Vector3(0, 0.054f, 0.37f), 0.032f, 0.46f, dark);
                    b.Tube(new Vector3(0, 0.022f, 0.32f), 0.026f, 0.36f, black);
                    b.Box(new Vector3(0, 0.022f, 0.29f), new Vector3(0.05f, 0.044f, 0.13f), wood);
                    b.Box(new Vector3(0, 0.074f, 0.58f), new Vector3(0.008f, 0.008f, 0.008f), new Color(0.9f, 0.85f, 0.6f), 0f);
                    muzzleZ = 0.6f; muzzleY = 0.054f;
                    hgBottom = 0.022f - 0.022f;
                    m_GripL = new Vector3(0, hgBottom - 0.016f, 0.29f);
                    opticY = 0.068f; opticZ = 0.06f;
                    m_EjectLocal = new Vector3(0.026f, 0.04f, 0.07f);
                    GunCasing = 2;
                    break;
                }
                case GunKind.Bolt:
                {
                    // 볼트액션: 나무 몸통 하나, 둥근 기관부, 가는 긴 총열, 옆으로 나온 노리쇠 손잡이
                    m_StockLen = 0.24f;
                    b.Box(new Vector3(0, 0.0f, -0.14f), new Vector3(0.04f, 0.09f, 0.2f), wood, 1f, -5f);
                    b.Box(new Vector3(0, 0.012f, -0.02f), new Vector3(0.032f, 0.05f, 0.07f), wood, 1f, 12f);
                    b.Box(new Vector3(0, 0.03f, 0.2f), new Vector3(0.04f, 0.04f, 0.34f), wood);
                    b.Box(new Vector3(0, -0.045f, -0.245f), new Vector3(0.042f, 0.09f, 0.012f), black, 0.5f);
                    b.Tube(new Vector3(0, 0.056f, 0.05f), 0.034f, 0.17f, dark);
                    b.Tube(new Vector3(0, 0.056f, 0.4f), 0.02f, 0.56f, dark);
                    b.Box(new Vector3(0.03f, 0.056f, 0.0f), new Vector3(0.04f, 0.007f, 0.007f), black, 0.4f);
                    b.Box(new Vector3(0.052f, 0.052f, 0.0f), new Vector3(0.014f, 0.014f, 0.014f), black, 0.4f);
                    if (bigMag) b.Box(new Vector3(0, -0.03f, 0.08f), new Vector3(0.028f, 0.07f, 0.05f), black);
                    muzzleZ = 0.68f; muzzleY = 0.056f;
                    hgBottom = 0.03f - 0.02f;
                    m_GripL = new Vector3(0, hgBottom - 0.016f, 0.22f);
                    opticY = 0.072f; opticZ = 0.06f;
                    m_EjectLocal = new Vector3(0.02f, 0.06f, 0.06f);
                    break;
                }
                case GunKind.Lmg:
                {
                    // 경기관총: 큰 기관부와 덮개, 굵은 총열과 구멍 뚫린 덮개, 상자 탄창, 접힌 양각대, 운반 손잡이
                    m_StockLen = 0.22f;
                    b.Box(new Vector3(0, 0.025f, -0.12f), new Vector3(0.042f, 0.085f, 0.2f), Color.Lerp(col, dark, 0.4f), 1f, -3f);
                    b.Box(new Vector3(0, 0.035f, 0.06f), new Vector3(0.056f, 0.08f, 0.24f), col);
                    b.Box(new Vector3(0, 0.082f, 0.06f), new Vector3(0.05f, 0.014f, 0.17f), dark);
                    b.Box(new Vector3(0, 0.035f, 0.26f), new Vector3(0.05f, 0.054f, 0.16f), Color.Lerp(col, dark, 0.5f));
                    for (int i = 0; i < 3; i++)
                        b.Box(new Vector3(0.026f, 0.04f, 0.21f + i * 0.045f), new Vector3(0.002f, 0.016f, 0.022f), black, 0f);
                    b.Tube(new Vector3(0, 0.038f, 0.49f), 0.03f, 0.3f, black);
                    b.Box(new Vector3(0, 0.082f, 0.3f), new Vector3(0.012f, 0.03f, 0.08f), black, 0.6f);
                    b.Box(new Vector3(-0.012f, 0.01f, 0.5f), new Vector3(0.008f, 0.008f, 0.18f), black, 0.4f);
                    b.Box(new Vector3(0.012f, 0.01f, 0.5f), new Vector3(0.008f, 0.008f, 0.18f), black, 0.4f);
                    float mh = bigMag ? 0.12f : 0.09f;
                    b.Box(new Vector3(-0.012f, -0.012f - mh * 0.5f, 0.09f), new Vector3(0.066f, mh, 0.085f), Color.Lerp(col, new Color(0.3f, 0.32f, 0.22f), 0.6f));
                    muzzleZ = 0.64f; muzzleY = 0.038f;
                    hgBottom = 0.035f - 0.027f;
                    m_GripL = new Vector3(0, hgBottom - 0.016f, 0.25f);
                    opticY = 0.089f; opticZ = 0.05f;
                    m_EjectLocal = new Vector3(0.03f, 0.035f, 0.08f);
                    break;
                }
                default:
                {
                    // 카빈·돌격소총·지정사수소총: 몸통, 윗면 레일, 총열 덮개, 총열과 소염기, 개머리, 탄창
                    bool carbine = k == GunKind.Carbine, dmr = k == GunKind.Dmr;
                    float hgEnd = carbine ? 0.31f : dmr ? 0.42f : 0.38f;
                    float front = carbine ? 0.48f : dmr ? 0.66f : 0.57f;
                    m_StockLen = 0.22f;
                    b.Box(new Vector3(0, 0.032f, 0.06f), new Vector3(0.046f, 0.066f, 0.22f), col);
                    b.Box(new Vector3(0, 0.07f, 0.1f), new Vector3(0.022f, 0.01f, dmr ? 0.28f : 0.24f), black, 0.5f);
                    b.Box(new Vector3(0, 0.032f, (0.17f + hgEnd) * 0.5f), new Vector3(dmr ? 0.044f : 0.05f, dmr ? 0.05f : 0.056f, hgEnd - 0.17f), Color.Lerp(col, dark, 0.25f));
                    b.Tube(new Vector3(0, 0.036f, (hgEnd + front) * 0.5f), dmr ? 0.022f : 0.02f, front - hgEnd, black);
                    b.Tube(new Vector3(0, 0.036f, front - 0.02f), 0.028f, 0.04f, black, 0.6f);
                    if (!dmr)
                        b.Box(new Vector3(0, 0.072f, hgEnd - 0.02f), new Vector3(0.008f, 0.04f, 0.012f), black, 0.4f); // 가늠쇠
                    if (carbine)
                    {
                        // 접이식 개머리: 대롱과 짧은 받침
                        b.Tube(new Vector3(0, 0.045f, -0.09f), 0.028f, 0.14f, black);
                        b.Box(new Vector3(0, 0.025f, -0.18f), new Vector3(0.04f, 0.075f, 0.08f), dark);
                    }
                    else
                    {
                        b.Box(new Vector3(0, 0.026f, -0.12f), new Vector3(0.04f, 0.078f, 0.2f), Color.Lerp(col, dark, 0.4f), 1f, -3f);
                        if (dmr) b.Box(new Vector3(0, 0.07f, -0.13f), new Vector3(0.03f, 0.02f, 0.1f), dark, 0.6f); // 뺨 받침
                        b.Box(new Vector3(0, -0.01f, -0.215f), new Vector3(0.042f, 0.1f, 0.012f), black, 0.5f);
                    }
                    if (dmr)
                    {
                        // 곧은 짧은 탄창과 접힌 양각대
                        float ml = bigMag ? 0.11f : 0.07f;
                        b.Box(new Vector3(0, -0.005f - ml * 0.5f, 0.09f), new Vector3(0.028f, ml, 0.05f), bigMag ? black : dark);
                        b.Box(new Vector3(-0.01f, 0.0f, 0.36f), new Vector3(0.007f, 0.007f, 0.12f), black, 0.4f);
                        b.Box(new Vector3(0.01f, 0.0f, 0.36f), new Vector3(0.007f, 0.007f, 0.12f), black, 0.4f);
                    }
                    else
                    {
                        // 휜 탄창 (두 토막)
                        float s = bigMag ? 1.45f : carbine ? 0.9f : 1f;
                        var mc = bigMag ? black : dark;
                        b.Box(new Vector3(0, -0.035f * s - 0.005f, 0.09f), new Vector3(0.028f, 0.07f * s, 0.045f), mc, 1f, -8f);
                        b.Box(new Vector3(0, -0.07f * s - 0.03f, 0.09f + 0.02f * s), new Vector3(0.028f, 0.06f * s, 0.042f), mc, 1f, -24f);
                    }
                    muzzleZ = front; muzzleY = 0.036f;
                    hgBottom = 0.032f - (dmr ? 0.025f : 0.028f);
                    m_GripL = new Vector3(0, hgBottom - 0.016f, 0.17f + (hgEnd - 0.17f) * 0.3f);
                    opticY = 0.075f; opticZ = 0.07f;
                    break;
                }
            }
        }

        /// <summary>총 조각을 정점 색 그물 하나로 모은다.</summary>
        sealed class GunBuilder
        {
            readonly List<Vector3> m_V = new List<Vector3>();
            readonly List<Vector3> m_N = new List<Vector3>();
            readonly List<Color> m_C = new List<Color>();
            readonly Dictionary<Color32, List<int>> m_T = new Dictionary<Color32, List<int>>();

            List<int> Tris(Color c)
            {
                Color32 key = c; key.a = 255;
                if (!m_T.TryGetValue(key, out var t)) m_T[key] = t = new List<int>();
                return t;
            }

            /// <summary>상자. outline 은 외곽선 굵기 비율 (작은 부품은 얇게), pitch 는 x 축으로 기울인 각도.</summary>
            public void Box(Vector3 c, Vector3 size, Color col, float outline = 1f, float pitch = 0f)
            {
                var rot = Quaternion.Euler(pitch, 0, 0);
                var t = Tris(col);
                col.a = outline;
                Vector3 h = size * 0.5f;
                for (int f = 0; f < 6; f++)
                {
                    Vector3 n = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.up : f == 3 ? Vector3.down : f == 4 ? Vector3.forward : Vector3.back;
                    Vector3 a = n.y != 0 ? Vector3.forward : Vector3.up;
                    Vector3 bb = Vector3.Cross(n, a);
                    int i = m_V.Count;
                    Vector3 p0 = n - a - bb, p1 = n + a - bb, p2 = n + a + bb, p3 = n - a + bb;
                    m_V.Add(c + rot * Vector3.Scale(p0, h)); m_V.Add(c + rot * Vector3.Scale(p1, h));
                    m_V.Add(c + rot * Vector3.Scale(p2, h)); m_V.Add(c + rot * Vector3.Scale(p3, h));
                    var wn = rot * n;
                    for (int k = 0; k < 4; k++) { m_N.Add(wn); m_C.Add(col); }
                    t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
                }
            }

            /// <summary>앞(+z)으로 누운 원기둥 (8각).</summary>
            public void Tube(Vector3 c, float dia, float len, Color col, float outline = 1f)
            {
                const int S = 8;
                var t = Tris(col);
                col.a = outline;
                float r = dia * 0.5f, hz = len * 0.5f;
                int b0 = m_V.Count;
                for (int i = 0; i <= S; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / S;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    m_V.Add(c + d * r + Vector3.back * hz); m_N.Add(d); m_C.Add(col);
                    m_V.Add(c + d * r + Vector3.forward * hz); m_N.Add(d); m_C.Add(col);
                }
                for (int i = 0; i < S; i++)
                {
                    int a = b0 + i * 2;
                    t.Add(a); t.Add(a + 2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                }
                for (int cap = 0; cap < 2; cap++)
                {
                    var n = cap == 0 ? Vector3.forward : Vector3.back;
                    int ci = m_V.Count;
                    m_V.Add(c + n * hz); m_N.Add(n); m_C.Add(col);
                    for (int i = 0; i <= S; i++)
                    {
                        float a = (i + 0.5f) * Mathf.PI * 2f / S;
                        m_V.Add(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r + n * hz); m_N.Add(n); m_C.Add(col);
                    }
                    for (int i = 0; i < S; i++)
                    {
                        if (cap == 0) { t.Add(ci); t.Add(ci + 1 + i); t.Add(ci + 2 + i); }
                        else { t.Add(ci); t.Add(ci + 2 + i); t.Add(ci + 1 + i); }
                    }
                }
            }

            /// <summary>앞(+z)으로 뚫린 고리. ri 안쪽 반지름, ro 바깥 반지름, depth 앞뒤 길이.</summary>
            public void Ring(Vector3 c, float ri, float ro, float depth, Color col, float outline = 1f)
            {
                const int S = 16;
                var t = Tris(col);
                col.a = outline;
                float hz = depth * 0.5f;
                // 바깥 면, 안쪽 면, 앞면, 뒷면
                for (int f = 0; f < 4; f++)
                {
                    int b0 = m_V.Count;
                    for (int i = 0; i <= S; i++)
                    {
                        float a = i * Mathf.PI * 2f / S;
                        var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        Vector3 p0, p1, n;
                        if (f == 0) { p0 = d * ro + Vector3.back * hz; p1 = d * ro + Vector3.forward * hz; n = d; }
                        else if (f == 1) { p0 = d * ri + Vector3.forward * hz; p1 = d * ri + Vector3.back * hz; n = -d; }
                        else if (f == 2) { p0 = d * ro + Vector3.forward * hz; p1 = d * ri + Vector3.forward * hz; n = Vector3.forward; }
                        else { p0 = d * ri + Vector3.back * hz; p1 = d * ro + Vector3.back * hz; n = Vector3.back; }
                        m_V.Add(c + p0); m_N.Add(n); m_C.Add(col);
                        m_V.Add(c + p1); m_N.Add(n); m_C.Add(col);
                    }
                    for (int i = 0; i < S; i++)
                    {
                        int a = b0 + i * 2;
                        t.Add(a); t.Add(a + 2); t.Add(a + 1);
                        t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                    }
                }
            }

            /// <summary>그물로 굽는다. 만화풍 재질이 있으면 한 재질(정점 색), 없으면 색마다 나눈 재질.</summary>
            public Mesh Bake(out Material[] mats)
            {
                var m = new Mesh { name = "총" };
                m.SetVertices(m_V);
                m.SetNormals(m_N);
                m.SetColors(m_C);
                if (Mats.HasToon)
                {
                    var all = new List<int>();
                    foreach (var kv in m_T) all.AddRange(kv.Value);
                    m.SetTriangles(all, 0);
                    mats = new[] { Mats.Toon(Color.white, 0.0024f, 0.15f, vcolor: true, line: new Color(0.07f, 0.07f, 0.08f)) };
                }
                else
                {
                    m.subMeshCount = m_T.Count;
                    mats = new Material[m_T.Count];
                    int i = 0;
                    foreach (var kv in m_T)
                    {
                        m.SetTriangles(kv.Value, i);
                        mats[i++] = Mats.Get((Color)kv.Key, 0.3f);
                    }
                }
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
