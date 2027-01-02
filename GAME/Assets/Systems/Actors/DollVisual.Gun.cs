using Dollcov.Core.Gear;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손에 든 총. 생김새와 자리(총구, 조준선, 두 손)는 규칙의 <see cref="GunShape"/> 가 만들고 여기서는 몸에 단다.
    /// 부착물까지 그물 하나라 총 하나를 한 번에 그린다. 노리쇠와 탄창의 움직임은 DollVisual.GunMotion.cs.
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
        Material m_GunMat;
        /// <summary>작은 부품까지 만드는가 (주인공과 꾸미기 화면). 멀리서만 보이는 적의 총은 간단하게 만든다.</summary>
        bool m_FineGun;
        /// <summary>총 모양이 바뀔 때마다 오른다.</summary>
        public int GunVersion { get; private set; }
        public Mesh GunMesh => m_GunMesh;
        public Material GunMaterial => m_GunMat;
        /// <summary>눈이 놓일 조준선의 높이와 조준기의 앞뒤 자리 (총 기준).</summary>
        public float SightY { get; private set; }
        public float SightZ { get; private set; }
        public bool LongGun => m_LongGun;
        public Vector3 EjectLocal => m_EjectLocal;

        void OnDestroy()
        {
            ReleaseAvatar();
            ReleaseBody();
            DropSewing();
            ReleaseWorn();
            if (m_GunMesh != null) Destroy(m_GunMesh);
        }

        /// <summary>성능으로 총 종류를 고른다 (모드로 더한 총도 비슷한 모양이 된다).</summary>
        public static GunKind Classify(ItemDefinition def) => (GunKind)(int)GunShape.FormOf(def);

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
            m_GunMotion = null;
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
            var shape = GunShape.Build(def, inst, m_FineGun);
            var at = shape.Place;
            m_LongGun = shape.Long;
            m_StockLen = at.StockLen;
            m_GripR = GearView.To(GunShape.GripR);
            m_GripL = GearView.To(at.GripL);
            m_EjectLocal = GearView.To(at.Eject);
            GunCasing = at.Casing;
            GunSuppressed = shape.Suppressed;
            GunFlash = Mathf.Clamp01(inst?.Weapon?.FlashMul ?? 1f);
            SightY = shape.SightY;
            SightZ = at.OpticZ;
            m_LaserLocal = GearView.To(shape.Laser);

            m_GunMesh = GearView.ToMesh(shape.Mesh, "총");
            m_GunMesh.MarkDynamic();
            m_GunShape = GearView.Put(m_Gun.transform, "총 모양", m_GunMesh, false);
            m_GunMat = GearView.Material(false);
            StartGunMotion(shape, def, inst);

            Muzzle.localPosition = new Vector3(0, at.MuzzleY, shape.MuzzleZ);
            Muzzle.localRotation = Quaternion.identity;
            Pose(0f);
        }

        /// <summary>레이저가 나오는 자리 (총 기준). 레이저가 없으면 총구.</summary>
        Vector3 m_LaserLocal;
        public Vector3 LaserOrigin => m_Gun.transform.TransformPoint(m_LaserLocal);
    }
}
