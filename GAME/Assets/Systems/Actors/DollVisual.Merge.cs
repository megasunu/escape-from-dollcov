using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 다 지은 몸의 조각들을 그물 하나로 합친다 (<see cref="DollMesh"/>).
    /// 합친 뒤에도 따로 그리는 것: 얼굴 그림(눈·눈썹·입·홍조), 빛나는 눈, 총, 걸친 장비, 손에 든 것, 붕대, 다친 자국.
    /// 관절과 판정 충돌체는 그대로다.
    /// </summary>
    public partial class DollVisual
    {
        DollMesh m_Merged;
        SkinnedMeshRenderer m_BodySkin;

        static readonly List<DollMesh.Piece> s_Pieces = new List<DollMesh.Piece>();
        static readonly List<MeshRenderer> s_Found = new List<MeshRenderer>();
        static readonly List<Material> s_Mats = new List<Material>();

        /// <summary>자세와 동작이 움직이는 모든 관절. 이 사이에 있는 물체는 붙은 관절에 대해 움직이지 않는다.</summary>
        List<Transform> Joints()
        {
            var j = new List<Transform>
            {
                m_Hips, m_Spine, m_Head, m_LegL, m_KneeL, m_AnkleL, m_LegR, m_KneeR, m_AnkleR,
                m_ArmL, m_ElbowL, m_WristL, m_ArmR, m_ElbowR, m_WristR,
            };
            foreach (var f in m_Fingers) j.Add(f.T);
            foreach (var s in m_Sways) j.Add(s.T);
            if (m_UnderHat != null) j.Add(m_UnderHat);
            foreach (Transform c in m_Hips) if (IsSkirt(c)) j.Add(c); // 앉으면 눕히고 누른다 (TuckSkirt)
            return j;
        }

        static bool IsSkirt(Transform t) => t.name == "치마" || t.name == "치맛단";

        /// <summary>만화풍 재질을 입힌 뒤(ToonPass 다음), 총을 만들기 전에 부른다.</summary>
        void MergeBody()
        {
            var mat = DollMesh.Material;
            if (mat == null) return;
            var joints = Joints();
            var index = new Dictionary<Transform, int>(joints.Count);
            for (int i = 0; i < joints.Count; i++) index[joints[i]] = i;

            s_Pieces.Clear();
            GetComponentsInChildren(true, s_Found);
            var gone = new List<MeshRenderer>(s_Found.Count);
            foreach (var r in s_Found)
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var mf)) continue;
                r.GetSharedMaterials(s_Mats);
                if (mf.sharedMesh == null || s_Mats.Count == 0 || s_Mats[0] == null || s_Mats[0].shader.name != "Dollcov/Toon") continue;
                if (!AtJoint(r.transform, index, out int bone, out var at)) continue;
                s_Pieces.Add(new DollMesh.Piece { Mesh = mf.sharedMesh, Material = s_Mats[0], Bone = bone, At = at });
                gone.Add(r);
            }
            s_Found.Clear();
            s_Mats.Clear();
            if (s_Pieces.Count == 0) return;

            m_Merged = DollMesh.Get(s_Pieces, joints.Count);
            s_Pieces.Clear();
            var go = new GameObject("몸");
            go.transform.SetParent(Model, false);
            m_BodySkin = go.AddComponent<SkinnedMeshRenderer>();
            m_BodySkin.sharedMesh = m_Merged.Mesh;
            m_BodySkin.bones = joints.ToArray();
            m_BodySkin.sharedMaterial = mat;
            m_BodySkin.quality = SkinQuality.Bone1;
            m_BodySkin.skinnedMotionVectors = false;
            // 자세를 취해도 화면 밖으로 잘못 걸러지지 않게 넉넉히 (쓰러지면 누운 몸이 옆으로 길게 나간다)
            float top = m_Sk.HeadY + 0.35f;
            m_BodySkin.localBounds = new Bounds(new Vector3(0, top * 0.5f, 0), new Vector3(2.4f, top + 1f, 2.4f));

            foreach (var r in gone) RemovePiece(r, index);
            DropSewing();
        }

        /// <summary>조각이 붙은 관절과, 그 관절 기준의 자리. 세계 좌표를 거치지 않아 선 자리가 달라도 값이 같다.</summary>
        static bool AtJoint(Transform t, Dictionary<Transform, int> joints, out int bone, out Matrix4x4 at)
        {
            at = Matrix4x4.identity;
            for (; t != null; t = t.parent)
            {
                if (joints.TryGetValue(t, out bone)) return true;
                at = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * at;
            }
            bone = -1;
            return false;
        }

        /// <summary>합친 조각의 물체를 지운다. 관절을 겸하는 것(치마)은 그리는 부분만 떼고, 비게 된 묶음 물체도 지운다.</summary>
        static void RemovePiece(MeshRenderer r, Dictionary<Transform, int> joints)
        {
            var t = r.transform;
            r.enabled = false; // 지우는 것은 이 장면이 끝날 때라, 그 전에 그려지지 않게
            if (joints.ContainsKey(t))
            {
                Destroy(r);
                Destroy(t.GetComponent<MeshFilter>());
                return;
            }
            var parent = t.parent;
            t.SetParent(null, false);
            Destroy(t.gameObject);
            while (parent != null && parent.childCount == 0 && !joints.ContainsKey(parent) && parent.GetComponents<Component>().Length == 1)
            {
                var up = parent.parent;
                parent.SetParent(null, false);
                Destroy(parent.gameObject);
                parent = up;
            }
        }

        void ReleaseBody()
        {
            m_Merged?.Release();
            m_Merged = null;
        }
    }
}
