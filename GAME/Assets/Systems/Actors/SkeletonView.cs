using System.Collections.Generic;
using Dollcov.Core.Anatomy;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 사람 뼈대 206개를 하나씩 만들어 관절로 이어 붙인다 (HumanSkeleton 자료).
    /// 뼈마다 물체가 하나씩 있고, 자식 뼈는 부모 뼈의 관절 자리에 매달려 함께 움직인다.
    /// 관절은 종류별 색 구슬로 표시한다. 개발용 보기 (꾸미기 화면의 "뼈대 보기").
    /// </summary>
    public class SkeletonView : MonoBehaviour
    {
        public static readonly Color BoneColor = new Color(0.94f, 0.91f, 0.82f);
        static readonly Color[] s_KindColor =
        {
            new Color(0.95f, 0.3f, 0.3f),   // 절구
            new Color(0.3f, 0.55f, 1f),     // 경첩
            new Color(0.3f, 0.85f, 0.45f),  // 중쇠
            new Color(1f, 0.85f, 0.25f),    // 안장
            new Color(0.75f, 0.45f, 1f),    // 타원
            new Color(0.6f, 0.6f, 0.65f),   // 평면
            new Color(0.35f, 0.85f, 0.9f),  // 연골
            new Color(0.45f, 0.4f, 0.35f),  // 봉합
        };

        readonly Dictionary<string, Transform> m_Bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, Quaternion> m_Rest = new Dictionary<string, Quaternion>();

        public int BoneCount => m_Bones.Count;
        public int JointCount { get; private set; }

        static Vector3 U(V3 v) => new Vector3(v.X, v.Y, v.Z);

        public static SkeletonView Build(Transform parent)
        {
            var root = new GameObject("뼈대");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<SkeletonView>();
            v.Construct();
            return v;
        }

        void Construct()
        {
            // 1) 뼈마다 관절 자리(Head)에 물체를 두고 부모 뼈 아래에 매단다
            foreach (var b in HumanSkeleton.Bones)
            {
                var t = new GameObject(b.Name).transform;
                t.SetParent(transform, false);
                t.localPosition = U(b.Head);
                m_Bones[b.Id] = t;
            }
            foreach (var b in HumanSkeleton.Bones)
            {
                if (b.Parent == null) continue;
                m_Bones[b.Id].SetParent(m_Bones[b.Parent], true);
            }
            foreach (var kv in m_Bones) m_Rest[kv.Key] = kv.Value.localRotation;

            // 2) 뼈 모양
            foreach (var b in HumanSkeleton.Bones) BuildBone(b, m_Bones[b.Id]);

            // 3) 관절 구슬 (봉합은 생략)
            int n = 0;
            foreach (var j in HumanSkeleton.Joints)
            {
                n++;
                if (j.Kind == JointKind.Suture) continue;
                var child = HumanSkeleton.Get(j.ChildBone);
                float size = Mathf.Clamp(child.Width * (j.Kind == JointKind.Ball ? 2.6f : 1.9f), 0.004f, 0.03f);
                if (child.Shape == BoneShape.Vertebra) size = child.Width * 1.6f;
                var g = Prim.Make(PrimitiveType.Sphere, m_Bones[j.ChildBone], Vector3.zero, Vector3.one * size, s_KindColor[(int)j.Kind], false, j.Name);
                g.transform.position = transform.TransformPoint(U(j.Position));
                if (child.Shape == BoneShape.Vertebra) g.transform.localScale = new Vector3(size * 1.1f, size * 0.35f, size);
                g.GetComponent<Renderer>().sharedMaterial = Mats.Toon(s_KindColor[(int)j.Kind], 0f);
            }
            JointCount = n;
        }

        Material BoneMat(float size) => Mats.Toon(BoneColor, size > 0.02f ? 0.0018f : 0f, 0f, false, false, false, 0.25f);

        /// <summary>조각 하나 (뼈 물체 기준 위치 = 세계 기준 위치 - 관절 자리).</summary>
        GameObject Part(PrimitiveType type, Transform bone, Vector3 world, Vector3 scale, Quaternion rot, string name)
        {
            var g = Prim.Make(type, bone, Vector3.zero, scale, BoneColor, false, name);
            g.transform.position = transform.TransformPoint(world);
            g.transform.rotation = transform.rotation * rot;
            g.GetComponent<Renderer>().sharedMaterial = BoneMat(Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));
            return g;
        }

        void Surf(Mesh mesh, Transform bone, float size, string name)
        {
            var g = MeshKit.Make(mesh, bone, Vector3.zero, Quaternion.identity, BoneMat(size), name);
            g.transform.position = transform.position;
            g.transform.rotation = transform.rotation;
            // 메쉬는 뼈대 기준 좌표로 만들었으므로, 뼈 물체의 위치를 되돌린다
            g.transform.localPosition = bone.InverseTransformPoint(transform.position);
        }

        void BuildBone(BoneDef b, Transform t)
        {
            var head = U(b.Head);
            var tail = U(b.Tail);
            var dir = tail - head;
            float len = Mathf.Max(0.001f, dir.magnitude);
            var align = Quaternion.FromToRotation(Vector3.up, dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.up);
            var center = (head + tail) * 0.5f;
            switch (b.Shape)
            {
                case BoneShape.Long:
                    {
                        // 양 끝(뼈끝)이 굵고 가운데(뼈몸통)가 가는 막대
                        var pts = new Vector3[5];
                        var rad = new Vector2[5];
                        float[] prof = { 1.5f, 1.05f, 0.85f, 1.0f, 1.45f };
                        for (int i = 0; i < 5; i++)
                        {
                            pts[i] = Vector3.Lerp(head, tail, i / 4f);
                            rad[i] = new Vector2(b.Width * prof[i], b.Width * prof[i] * 0.92f);
                        }
                        Surf(MeshKit.Loft(pts, rad, 10), t, len, b.Name);
                        break;
                    }
                case BoneShape.Curve:
                    {
                        var m = MeshKit.Strand(head, U(b.C1), U(b.C2), tail, b.Width * 2f, b.Thick * 2f, Vector3.up, BoneColor, BoneColor, 12, 0.85f);
                        Surf(m, t, 0.05f, b.Name);
                        break;
                    }
                case BoneShape.Flat:
                    Part(PrimitiveType.Sphere, t, center, new Vector3(b.Width * 2f, len + b.Width * 0.5f, b.Thick * 2f), align, b.Name);
                    if (b.Id.StartsWith("scapula"))
                    {
                        // 어깨뼈 가시와 봉우리
                        float m = b.Side == Side.Right ? 1f : -1f;
                        var a = new Vector3(0.07f * m, 1.21f, -0.085f);
                        var c = new Vector3(0.165f * m, 1.255f, -0.03f);
                        Part(PrimitiveType.Capsule, t, (a + c) * 0.5f, new Vector3(0.012f, (c - a).magnitude * 0.5f, 0.012f), Quaternion.FromToRotation(Vector3.up, (c - a).normalized), "어깨뼈 가시");
                        Part(PrimitiveType.Sphere, t, head + new Vector3(0, -0.02f, 0.012f), new Vector3(0.02f, 0.028f, 0.016f), Quaternion.identity, "접시오목");
                    }
                    break;
                case BoneShape.Short:
                    Part(PrimitiveType.Sphere, t, center, new Vector3(b.Width * 2f, b.Width * 1.7f, Mathf.Max(b.Width * 2.2f, len)), align, b.Name);
                    break;
                case BoneShape.Sesamoid:
                    Part(PrimitiveType.Sphere, t, center, new Vector3(b.Width * 2f, Mathf.Max(len, b.Width * 1.6f), b.Thick * 2f), Quaternion.identity, b.Name);
                    break;
                case BoneShape.Vertebra:
                    {
                        float w = b.Width;
                        if (b.Id != "c1") Part(PrimitiveType.Cylinder, t, center, new Vector3(w * 2f, len * 0.36f, w * 1.8f), Quaternion.identity, "척추뼈 몸통");
                        else
                        {
                            // 고리뼈: 몸통 없이 고리 모양
                            for (int s = -1; s <= 1; s += 2)
                                Part(PrimitiveType.Capsule, t, center + new Vector3(s * w * 0.9f, 0, -w * 0.6f), new Vector3(w * 0.5f, w * 1.2f, w * 0.5f), Quaternion.Euler(90f, s * 30f, 0), "고리뼈 고리");
                        }
                        // 가시돌기 (뒤아래), 가로돌기 (양옆)
                        var back = center + new Vector3(0, -len * 0.15f, -w * 1.9f);
                        Part(PrimitiveType.Capsule, t, back, new Vector3(w * 0.45f, w * 1.1f, w * 0.45f), Quaternion.Euler(-58f, 0, 0), "가시돌기");
                        for (int s = -1; s <= 1; s += 2)
                            Part(PrimitiveType.Capsule, t, center + new Vector3(s * w * 1.35f, 0, -w * 0.7f), new Vector3(w * 0.36f, w * 0.75f, w * 0.36f), Quaternion.Euler(0, s * 20f, 90f), "가로돌기");
                        break;
                    }
                case BoneShape.Cranial:
                    Surf(CranialPatch(b), t, 0.1f, b.Name);
                    break;
                default:
                    BuildIrregular(b, t, head, tail, center, align, len);
                    break;
            }
        }

        void BuildIrregular(BoneDef b, Transform t, Vector3 head, Vector3 tail, Vector3 center, Quaternion align, float len)
        {
            if (b.Id.StartsWith("hipbone"))
            {
                float m = b.Side == Side.Right ? 1f : -1f;
                // 엉덩뼈 날개
                Part(PrimitiveType.Sphere, t, new Vector3(0.085f * m, 0.865f, -0.012f), new Vector3(0.1f, 0.1f, 0.028f), Quaternion.Euler(0, m * 38f, m * -12f), "엉덩뼈 날개");
                // 절구 (넙다리뼈 머리가 들어가는 오목)
                Part(PrimitiveType.Sphere, t, tail, Vector3.one * 0.034f, Quaternion.identity, "절구");
                // 두덩뼈 가지 / 궁둥뼈
                var pub = new Vector3(0.012f * m, 0.765f, 0.055f);
                var isc = new Vector3(0.06f * m, 0.735f, -0.025f);
                Surf(MeshKit.Strand(tail, tail + new Vector3(-0.03f * m, -0.005f, 0.03f), pub + new Vector3(0.02f * m, 0, 0), pub, 0.022f, 0.012f, Vector3.up, BoneColor, BoneColor, 8, 0.9f), t, 0.05f, "두덩뼈");
                Surf(MeshKit.Strand(tail, tail + new Vector3(0, -0.03f, -0.02f), isc + new Vector3(0, 0.01f, 0), isc, 0.02f, 0.014f, Vector3.right, BoneColor, BoneColor, 8, 0.9f), t, 0.05f, "궁둥뼈");
                Surf(MeshKit.Strand(isc, isc + new Vector3(-0.02f * m, -0.01f, 0.03f), pub + new Vector3(0.02f * m, -0.02f, -0.01f), pub, 0.016f, 0.01f, Vector3.up, BoneColor, BoneColor, 8, 0.9f), t, 0.05f, "궁둥두덩가지");
                return;
            }
            if (b.Id == "sacrum")
            {
                Part(PrimitiveType.Sphere, t, center, new Vector3(0.09f, 0.1f, 0.035f), Quaternion.Euler(-20f, 0, 0), b.Name);
                return;
            }
            // 그 밖의 얼굴뼈·나비뼈·벌집뼈: 머리–끝 방향으로 늘인 덩어리
            Part(PrimitiveType.Sphere, t, center, new Vector3(b.Width * 2f, len + b.Width, b.Thick * 2f), align, b.Name);
        }

        /// <summary>머리덮개뼈 한 조각: 머리뼈 구의 일부 (봉합 자리는 조금 띄움).</summary>
        static Mesh CranialPatch(BoneDef b)
        {
            const int n = 14;
            float gap = 1.2f;
            float p0 = (b.PolarMin + gap) * Mathf.Deg2Rad, p1 = (b.PolarMax - gap) * Mathf.Deg2Rad;
            float a0 = (b.AzMin + gap) * Mathf.Deg2Rad, a1 = (b.AzMax - gap) * Mathf.Deg2Rad;
            var c = U(HumanSkeleton.CraniumCenter);
            float r = HumanSkeleton.CraniumRadius;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float th = Mathf.Lerp(p0, p1, i / (float)n);
                for (int j = 0; j <= n; j++)
                {
                    float ph = Mathf.Lerp(a0, a1, j / (float)n);
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph));
                    verts.Add(c + d * r);
                }
            }
            // 안쪽 면 (두께)
            int off = verts.Count;
            for (int i = 0; i < off; i++) verts.Add(c + (verts[i] - c) * 0.93f);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int a = i * (n + 1) + j, bb = a + n + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(bb);
                    tris.Add(a + 1); tris.Add(bb + 1); tris.Add(bb);
                    tris.Add(off + a); tris.Add(off + bb); tris.Add(off + a + 1);
                    tris.Add(off + a + 1); tris.Add(off + bb); tris.Add(off + bb + 1);
                }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            // 바깥면이 바깥을 보도록
            if (Vector3.Dot(m.normals[(n / 2) * (n + 1) + n / 2], verts[(n / 2) * (n + 1) + n / 2] - c) < 0)
            {
                for (int i = 0; i < tris.Count; i += 3) { int x = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = x; }
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
            }
            m.RecalculateBounds();
            return m;
        }

        // ── 관절이 실제로 움직이는지 보여 주는 작은 동작 ─────────────────────────────

        void Rot(string id, Vector3 euler)
        {
            if (m_Bones.TryGetValue(id, out var t)) t.localRotation = m_Rest[id] * Quaternion.Euler(euler);
        }

        void Update()
        {
            float s = Time.unscaledTime;
            float a = Mathf.Sin(s * 1.3f);
            Rot("occipital", new Vector3(a * 6f, Mathf.Sin(s * 0.7f) * 10f, 0));       // 고개 (고리뒤통수·고리중쇠)
            Rot("mandible", new Vector3(Mathf.Max(0f, Mathf.Sin(s * 2.1f)) * 9f, 0, 0)); // 입 벌리기 (턱관절)
            for (int side = 0; side < 2; side++)
            {
                string x = side == 0 ? "_l" : "_r";
                float m = side == 0 ? -1f : 1f;
                Rot("humerus" + x, new Vector3(-a * 14f, 0, m * (8f + a * 4f)));        // 어깨관절
                float elbow = 25f + Mathf.Sin(s * 1.3f + side) * 20f;
                Rot("ulna" + x, new Vector3(-elbow, 0, 0));                               // 팔꿈치
                Rot("radius" + x, new Vector3(-elbow, 0, 0));
                float curl = (Mathf.Sin(s * 1.7f + side * 1.3f) * 0.5f + 0.5f) * 40f;   // 손가락 쥐었다 펴기
                for (int f = 2; f <= 5; f++)
                    for (int i = 1; i <= 3; i++)
                        Rot("phalanx" + f + "_" + i + x, new Vector3(0, 0, -m * curl * (i == 1 ? 0.8f : 1f)));
                Rot("femur" + x, new Vector3(Mathf.Sin(s * 1.3f + side * Mathf.PI) * 10f, 0, 0)); // 엉덩관절
                Rot("tibia" + x, new Vector3(Mathf.Max(0f, Mathf.Sin(s * 1.3f + side * Mathf.PI + 1f)) * 18f, 0, 0)); // 무릎
            }
        }
    }
}
