using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 완성형 외형(무료 배포 모형)을 인형 관절에 입힌다. 관절과 동작은 자작 캐릭터와 똑같고,
    /// 뼈대 수치만 모형에 맞춘다 (<see cref="Skeleton.FromAvatar"/>). 육체·의상 조각은 만들지 않는다.
    /// </summary>
    public partial class DollVisual
    {
        AvatarLibrary.Model m_Avatar;
        SkinnedMeshRenderer m_AvatarSkin;
        float ArmOut => m_Avatar != null ? m_Avatar.ArmOut : 0f;

        /// <summary>관절을 모두 만든 뒤(BuildRig 다음)에 부른다.</summary>
        void AttachAvatar()
        {
            var a = m_Avatar;
            a.Users++;
            m_HandScale = a.HandScale;
            var bones = new Transform[a.Joints.Length];
            bones[AvatarLibrary.Hips] = m_Hips; bones[AvatarLibrary.Spine] = m_Spine; bones[AvatarLibrary.Head] = m_Head;
            bones[AvatarLibrary.ArmL] = m_ArmL; bones[AvatarLibrary.ElbowL] = m_ElbowL; bones[AvatarLibrary.WristL] = m_WristL;
            bones[AvatarLibrary.ArmR] = m_ArmR; bones[AvatarLibrary.ElbowR] = m_ElbowR; bones[AvatarLibrary.WristR] = m_WristR;
            bones[AvatarLibrary.LegL] = m_LegL; bones[AvatarLibrary.KneeL] = m_KneeL; bones[AvatarLibrary.AnkleL] = m_AnkleL;
            bones[AvatarLibrary.LegR] = m_LegR; bones[AvatarLibrary.KneeR] = m_KneeR; bones[AvatarLibrary.AnkleR] = m_AnkleR;

            // 긴 머리카락이 흔들리는 관절 (목덜미)
            var hair = Pivot("뒷머리 관절", m_Head, a.Joints[AvatarLibrary.Hair] - new Vector3(0, a.HeadY, 0));
            bones[AvatarLibrary.Hair] = hair;
            m_Sways.Add(new Sway { T = hair, Base = Quaternion.identity, Phase = Random.value * 6.28f, Amount = 0.5f, Side = 0 });

            for (int i = AvatarLibrary.Finger; i < bones.Length; i++)
            {
                int k = i - AvatarLibrary.Finger, seg = k % 3, side = k < 12 ? 0 : 1;
                int up = seg > 0 ? i - 1 : side == 0 ? AvatarLibrary.WristL : AvatarLibrary.WristR;
                bones[i] = Pivot("손가락 마디", bones[up], a.Joints[i] - a.Joints[up]);
                m_Fingers.Add(new FingerJoint { T = bones[i], Base = Quaternion.identity, Side = side, Seg = seg, Dir = side == 0 ? 1f : -1f });
            }

            var go = new GameObject("완성형 외형");
            go.transform.SetParent(Model, false);
            m_AvatarSkin = go.AddComponent<SkinnedMeshRenderer>();
            m_AvatarSkin.sharedMesh = a.Mesh;
            m_AvatarSkin.bones = bones;
            m_AvatarSkin.sharedMaterials = a.Materials;
            m_AvatarSkin.quality = SkinQuality.Bone4;
            // 자세를 취해도 화면 밖으로 잘못 걸러지지 않게 넉넉히
            m_AvatarSkin.localBounds = new Bounds(new Vector3(0, a.Top * 0.5f, 0), new Vector3(2.4f, a.Top + 1f, 2.4f));
        }

        void ReleaseAvatar()
        {
            if (m_Avatar != null && m_AvatarSkin != null) m_Avatar.Users--;
            m_Avatar = null;
        }
    }
}
