using Dollcov.Core.Gear;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 든 총의 움직이는 부분: 쏠 때 노리쇠(미끄럼쇠, 펌프)가 오가고, 다 쏘면 물러난 채 걸리고, 재장전하면 탄창이 빠졌다 들어간다.
    /// 물체를 나누지 않고 그물 하나의 꼭짓점만 옮긴다 (움직이는 동안에만). 그래서 그리는 횟수가 늘지 않고,
    /// 같은 그물을 쓰는 1인칭 총(FirstPersonGun)도 함께 움직인다.
    /// </summary>
    public partial class DollVisual
    {
        GunMotion m_GunMotion;
        GearMesh m_Gear;
        ItemInstance m_GunItem;
        Gun m_ReloadGun;
        float m_ShotInterval, m_ShotAt;
        int m_LastLoaded;
        readonly PartPose[] m_Parts = new PartPose[GearMesh.Parts], m_PartsShown = new PartPose[GearMesh.Parts];
        System.Numerics.Vector3[] m_MoveV, m_MoveN;
        Vector3[] m_GunV, m_GunN;
        MeshRenderer m_GunRenderer;

        void StartGunMotion(GunShape shape, ItemDefinition def, ItemInstance inst)
        {
            bool same = inst != null && inst == m_GunItem; // 부착물만 바꾼 것이면 쏜 때를 잊지 않는다
            m_GunMotion = shape.Motion;
            m_Gear = shape.Mesh;
            m_GunItem = inst;
            // 재장전하다 총을 바꾸면, 새 총을 앞 총의 재장전 자세로 그리지 않는다 (물건 없이 모습만 든 총이면 오류가 났다)
            if (m_ReloadGun != null && m_ReloadGun.Item != inst) m_ReloadGun = null;
            m_ShotInterval = (inst?.Weapon ?? def.Weapon).FireInterval;
            m_LastLoaded = inst != null ? inst.LoadedAmmo : 0;
            if (!same) m_ShotAt = -99f;
            int n = m_Gear.V.Length;
            m_MoveV = (System.Numerics.Vector3[])m_Gear.V.Clone();
            m_MoveN = (System.Numerics.Vector3[])m_Gear.N.Clone();
            m_GunV = new Vector3[n]; m_GunN = new Vector3[n];
            for (int i = 0; i < n; i++) { m_GunV[i] = GearView.To(m_MoveV[i]); m_GunN[i] = GearView.To(m_MoveN[i]); }
            for (int i = 0; i < GearMesh.Parts; i++) m_PartsShown[i] = default;
            // 열린 덮개와 빠지는 탄창까지 들어가게 넉넉히 (움직일 때마다 다시 재지 않는다)
            var b = m_GunMesh.bounds;
            b.Encapsulate(b.min + new Vector3(-0.03f, -0.1f, -0.06f));
            b.Encapsulate(b.max + new Vector3(0.03f, 0.12f, 0f));
            m_GunMesh.bounds = b;
            m_GunRenderer = m_GunShape.GetComponent<MeshRenderer>();
            MoveGunParts(true);
        }

        /// <summary>재장전을 시작했다. 끝나거나 그만두면 총의 상태를 보고 저절로 되돌아간다.</summary>
        public void WatchReload(Gun gun)
        {
            if (gun != null && !gun.IsUnder) m_ReloadGun = gun;
        }

        /// <summary>매 프레임: 탄 수가 줄면 쏜 것으로 보고, 부분들의 자리를 맞춘다.</summary>
        void TickGunMotion()
        {
            if (m_GunMotion == null || m_GunMesh == null) return;
            if (m_ReloadGun != null && (!m_ReloadGun.IsReloading || m_ReloadGun.Item != m_GunItem)) m_ReloadGun = null;
            if (m_GunItem != null)
            {
                int now = m_GunItem.LoadedAmmo;
                if (now < m_LastLoaded && now >= m_LastLoaded - 4 && m_ReloadGun == null) m_ShotAt = Time.time;
                m_LastLoaded = now;
            }
            // 화면 밖의 총은 그대로 둔다 (다시 보일 때 맞춰진다). 1인칭일 때는 몸을 감춰 두었으므로 늘 맞춘다
            if (!m_BodyHidden && !m_GunRenderer.isVisible) return;
            MoveGunParts(false);
        }

        void MoveGunParts(bool force)
        {
            // 은신처에서 들고 선 총은 탄이 없어도 닫아 둔다
            bool empty = m_Owner != null && m_GunItem != null && m_GunItem.LoadedAmmo <= 0;
            float reload = -1f;
            int rounds = 0;
            if (m_ReloadGun != null)
            {
                reload = m_ReloadGun.ReloadProgress;
                rounds = m_ReloadGun.Stats.MagazineSize - m_GunItem.LoadedAmmo;
            }
            m_GunMotion.Pose(Time.time - m_ShotAt, m_ShotInterval, empty, reload, rounds, m_BodyHidden, m_Parts);
            bool moved = false, turned = false;
            for (int p = 1; p < GearMesh.Parts; p++)
            {
                int a = m_Gear.Start[p], z = m_Gear.Start[p + 1];
                if (a == z || !force && m_Parts[p].Equals(m_PartsShown[p])) continue;
                bool turn = m_Parts[p].Pitch != m_PartsShown[p].Pitch || m_Parts[p].Roll != m_PartsShown[p].Roll;
                m_PartsShown[p] = m_Parts[p];
                GunMotion.Apply(m_Gear, p, m_Parts[p], m_MoveV, m_MoveN);
                for (int i = a; i < z; i++) m_GunV[i] = GearView.To(m_MoveV[i]);
                if (turn) for (int i = a; i < z; i++) m_GunN[i] = GearView.To(m_MoveN[i]);
                moved = true;
                turned |= turn;
            }
            if (!moved) return;
            const UnityEngine.Rendering.MeshUpdateFlags Keep = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
            m_GunMesh.SetVertices(m_GunV, 0, m_GunV.Length, Keep);
            if (turned) m_GunMesh.SetNormals(m_GunN, 0, m_GunN.Length, Keep);
        }
    }
}
