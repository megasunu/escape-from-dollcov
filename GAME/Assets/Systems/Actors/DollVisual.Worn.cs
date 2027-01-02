using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Gear;
using Dollcov.Core.Items;
using UnityEngine;
using R = Dollcov.Core.Appearance.BodyRegions;

namespace Dollcov.Game
{
    /// <summary>
    /// 몸에 걸친 장비의 겉모습: 배낭, 몸통 방어구, 머리 방어구, 신발. 모양은 규칙(<see cref="WornShape"/>)이 몸의 치수에 맞춰 만들고,
    /// 여기서는 그것을 관절을 따라 움직이는 그물 하나로 이어 한 번에 그린다 (배낭 하나를 그리던 횟수 그대로다).
    /// 판정 충돌체와 성능은 건드리지 않는다. 적의 차림새는 DollVisual.Dress.cs 가 따로 맡는다.
    /// </summary>
    public partial class DollVisual
    {
        WornSet m_Worn;
        Mesh m_WornMesh;
        SkinnedMeshRenderer m_WornSkin;
        WornFit m_Fit;
        /// <summary>머리 방어구를 쓰면 감추는 것들 (위로 솟은 머리카락과 머리 장식).</summary>
        Transform m_UnderHat;

        /// <summary>흔들리는 머리카락 다발의 본디 자리와, 배낭에 닿는지 볼 점들 (관절 기준).</summary>
        struct HairRest { public Vector3 Pos; public Quaternion Base; public Vector3[] Points; }
        readonly List<HairRest> m_HairRest = new List<HairRest>();

        /// <summary>입은 장비를 바꾼다. 벗은 자리는 null. 겉모습이 그대로면 아무것도 하지 않는다.</summary>
        public void SetWorn(ItemDefinition pack, ItemDefinition vest = null, ItemDefinition helmet = null, ItemDefinition boots = null)
        {
            var want = WornSet.Of(pack, vest, helmet, boots);
            if (want.Equals(m_Worn)) return;
            m_Worn = want;
            var shape = want.Any ? new WornShape(want, m_Fit ?? (m_Fit = MeasureFit()), m_FineGun) : null;
            m_ChestGear = shape != null ? shape.ChestDepth : 0f;
            FitHair(shape);
            if (m_WornMesh != null) Destroy(m_WornMesh);
            m_WornMesh = null;
            if (shape == null)
            {
                if (m_WornSkin != null) m_WornSkin.gameObject.SetActive(false);
                return;
            }
            if (m_WornSkin == null)
            {
                var go = new GameObject("걸친 장비");
                go.transform.SetParent(Model, false);
                m_WornSkin = go.AddComponent<SkinnedMeshRenderer>();
                m_WornSkin.sharedMaterial = GearView.Material(false);
                m_WornSkin.quality = SkinQuality.Bone1;
                m_WornSkin.skinnedMotionVectors = false;
                m_WornSkin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                m_WornSkin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                m_WornSkin.forceRenderingOff = m_BodyHidden;
                // 자세를 취해도 화면 밖으로 잘못 걸러지지 않게 넉넉히 (몸과 같다)
                float top = m_Sk.HeadY + 0.35f;
                m_WornSkin.localBounds = new Bounds(new Vector3(0, top * 0.5f, 0), new Vector3(2.4f, top + 1f, 2.4f));
            }
            m_WornMesh = JoinWorn(shape, out var bones);
            m_WornSkin.sharedMesh = m_WornMesh;
            m_WornSkin.bones = bones;
            m_WornSkin.gameObject.SetActive(true);
        }

        Transform JointOf(WornJoint j)
        {
            switch (j)
            {
                case WornJoint.Head: return m_Head;
                case WornJoint.ArmL: return m_ArmL;
                case WornJoint.ArmR: return m_ArmR;
                case WornJoint.KneeL: return m_KneeL;
                case WornJoint.KneeR: return m_KneeR;
                case WornJoint.AnkleL: return m_AnkleL;
                case WornJoint.AnkleR: return m_AnkleR;
                default: return m_Spine;
            }
        }

        /// <summary>관절마다 나뉜 그물을 하나로 잇는다. 점은 이미 관절 기준이다.</summary>
        Mesh JoinWorn(WornShape shape, out Transform[] bones)
        {
            int nv = 0, nt = 0;
            foreach (var p in shape.Parts) { nv += p.Mesh.V.Length; nt += p.Mesh.T.Length; }
            var v = new Vector3[nv]; var n = new Vector3[nv]; var c = new Color[nv]; var s = new Vector4[nv]; var w = new BoneWeight[nv]; var t = new int[nt];
            bones = new Transform[shape.Parts.Count];
            int at = 0, ti = 0;
            for (int b = 0; b < bones.Length; b++)
            {
                var (joint, g) = shape.Parts[b];
                bones[b] = JointOf(joint);
                foreach (int i in g.T) t[ti++] = at + i;
                for (int i = 0; i < g.V.Length; i++, at++)
                {
                    v[at] = GearView.To(g.V[i]); n[at] = GearView.To(g.N[i]);
                    var k = g.C[i]; c[at] = new Color(k.X, k.Y, k.Z, k.W);
                    var m = g.S[i]; s[at] = new Vector4(m.X, m.Y, m.Z, m.W);
                    w[at] = new BoneWeight { boneIndex0 = b, weight0 = 1f };
                }
            }
            var mesh = new Mesh { name = "걸친 장비" };
            if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetUVs(0, s);
            mesh.boneWeights = w;
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity;
            mesh.bindposes = bind;
            mesh.SetTriangles(t, 0);
            return mesh;
        }

        WornFit MeasureFit()
        {
            var sk = m_Sk;
            if (m_Avatar != null) return AvatarFit(m_Avatar, sk);
            var b = m_Body;
            return WornFit.Custom(sk.HipY, sk.Height, sk.Width,
                b.Param("waist.width") * (b.Shape(R.Waist) == "waist_narrow" ? 0.9f : 1f),
                b.Param("chest.size") * (b.Shape(R.Chest) == "chest_flat" ? 0.92f : 1f),
                new System.Numerics.Vector3(sk.ShoulderX, sk.T(1.26f), sk.ShoulderZ), b.Param("upper_arm.width") * (b.Shape(R.UpperArm) == "uarm_muscle" ? 1.15f : 1f),
                sk.HeadY, sk.Calf, sk.HipY - sk.Thigh - sk.Calf, b.Param("calf.width"), b.Param("feet.size") * (b.Shape(R.Feet) == "feet_small" ? 0.88f : 1f));
        }

        // ── 머리카락과 머리 장식 ─────────────────────────────

        static readonly HashSet<string> s_HatHides = new HashSet<string> { "바보털", "똥머리", "똥머리 결", "리본", "리본 매듭", "고양이 귀", "꽃잎", "꽃술" };

        /// <summary>
        /// 몸을 합치기 전에 한 번: 머리 방어구를 쓰면 감출 것을 관절 하나에 모으고, 묶은 자리의 머리끈을 그 다발에 딸려 보낸다.
        /// 합친 뒤에도 몸 그물을 다시 만들지 않고 감추거나 옮길 수 있다.
        /// </summary>
        void GatherHair()
        {
            if (m_Costume.Dress != null) return;
            var kids = new List<Transform>();
            foreach (Transform c in m_Head) kids.Add(c);
            foreach (var c in kids)
            {
                if (s_HatHides.Contains(c.name))
                {
                    if (m_UnderHat == null) m_UnderHat = Pivot("모자 속", m_Head, Vector3.zero);
                    c.SetParent(m_UnderHat, false);
                }
                else if (c.name == "머리끈")
                    foreach (var s in m_Sways)
                        if (s.T.parent == m_Head && (s.T.localPosition - c.localPosition).sqrMagnitude < 1e-6f) { c.SetParent(s.T, false); c.localPosition = Vector3.zero; break; }
            }
            foreach (var s in m_Sways)
            {
                var rest = new HairRest { Pos = s.T.localPosition, Base = s.Base };
                if (s.T.name != "바보털") rest.Points = HairPoints(s.T);
                m_HairRest.Add(rest);
            }
        }

        static Vector3[] HairPoints(Transform joint)
        {
            var o = new List<Vector3>();
            var v = new List<Vector3>();
            foreach (Transform c in joint)
            {
                if (!c.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                mf.sharedMesh.GetVertices(v);
                for (int i = 0; i < v.Count; i += 7) o.Add(c.localPosition + Vector3.Scale(v[i], c.localScale));
            }
            return o.ToArray();
        }

        /// <summary>모자에 맞춰 묶은 머리를 내리고 솟은 것을 감춘다. 등 뒤로 늘어진 머리카락은 배낭 위로 넘긴다.</summary>
        void FitHair(WornShape shape)
        {
            int hat = shape != null ? shape.Set.Helmet : 0;
            if (m_UnderHat != null) m_UnderHat.localScale = Vector3.one * (hat > 0 ? 0.001f : 1f);
            for (int i = 0; i < m_Sways.Count && i < m_HairRest.Count; i++)
            {
                var s = m_Sways[i];
                var rest = m_HairRest[i];
                if (s.T == null || rest.Points == null) continue;
                var pos = rest.Pos;
                if (hat > 0 && s.T.name == "포니테일 흔들림") pos += new Vector3(0, hat == 1 ? -0.13f : -0.19f, -0.012f);
                else if (hat > 0 && s.T.name == "양갈래 흔들림") pos += new Vector3(0, hat == 1 ? -0.1f : -0.15f, 0);
                s.T.localPosition = pos;
                s.Base = rest.Base * Quaternion.Euler(shape != null && shape.Set.HasPack ? OverPack(shape, pos, rest.Points) : 0f, 0f, 0f);
                m_Sways[i] = s;
            }
            if (m_Avatar != null) PressHair(shape);
        }

        /// <summary>다발이 배낭 속으로 들어가지 않을 만큼 뒤로 넘기는 각도.</summary>
        float OverPack(WornShape shape, Vector3 joint, Vector3[] points)
        {
            const float Most = 33f; // 더 젖히면 바람에 날리는 것처럼 보인다
            float k = m_Sk.HeadScale;
            int few = points.Length / 40;
            for (float a = 0f; a < Most; a += 3f)
            {
                var turn = Quaternion.Euler(a, 0f, 0f);
                int inside = 0;
                foreach (var p in points)
                {
                    var q = new Vector3(0, m_Sk.HeadY, 0) + (joint + turn * p) * k;
                    if (q.y > shape.PackTopY || Mathf.Abs(q.x) > shape.PackHalf || q.z > -0.05f) continue;
                    // 윗면은 앞이 낮은 비탈이다
                    float back = Mathf.Lerp(shape.PackBackZ * 0.72f, shape.PackBackZ, (shape.PackTopY - q.y) / 0.07f);
                    if (q.z > back) inside++;
                }
                if (inside <= few) return a;
            }
            return Most;
        }

        void ReleaseWorn()
        {
            if (m_WornMesh != null) Destroy(m_WornMesh);
            ReleasePressed();
        }
    }
}
