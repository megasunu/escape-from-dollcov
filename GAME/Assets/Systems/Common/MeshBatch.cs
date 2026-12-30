using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 기본 도형(상자·원기둥·공)을 색별로 모아 그물 하나로 합친다. 물체 수천 개 대신 색 수만큼만 그리므로
    /// 브라우저판에서도 가볍다. 충돌은 따로 상자 충돌체만 둔다.
    /// </summary>
    public sealed class MeshBatch
    {
        sealed class Part
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<int> T = new List<int>();
        }

        readonly Dictionary<Color32, Part> m_Parts = new Dictionary<Color32, Part>();
        readonly List<(Vector3 c, Vector3 s, Quaternion r)> m_Colliders = new List<(Vector3, Vector3, Quaternion)>();

        static Mesh s_Cube, s_Cyl, s_Sphere;
        static readonly Dictionary<Mesh, (Vector3[] v, Vector3[] n, int[] t)> s_Shapes = new Dictionary<Mesh, (Vector3[], Vector3[], int[])>();

        public int Count { get; private set; }

        static Mesh Cube
        {
            get
            {
                if (s_Cube != null) return s_Cube;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var d in dirs)
                {
                    var a = d.y != 0 ? Vector3.forward : Vector3.up;
                    var b = Vector3.Cross(d, a);
                    int i = v.Count;
                    v.Add((d - a - b) * 0.5f); v.Add((d + a - b) * 0.5f); v.Add((d + a + b) * 0.5f); v.Add((d - a + b) * 0.5f);
                    for (int k = 0; k < 4; k++) n.Add(d);
                    t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
                }
                s_Cube = Make(v, n, t, "상자");
                return s_Cube;
            }
        }

        /// <summary>높이 1, 지름 1 인 원기둥 (가운데가 원점).</summary>
        static Mesh Cylinder
        {
            get
            {
                if (s_Cyl != null) return s_Cyl;
                const int S = 12;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i <= S; i++)
                {
                    float a = i * Mathf.PI * 2f / S;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    v.Add(d * 0.5f + Vector3.up * 0.5f); n.Add(d);
                    v.Add(d * 0.5f - Vector3.up * 0.5f); n.Add(d);
                }
                for (int i = 0; i < S; i++)
                {
                    int a = i * 2;
                    t.Add(a); t.Add(a + 2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                }
                for (int cap = 0; cap < 2; cap++)
                {
                    float y = cap == 0 ? 0.5f : -0.5f;
                    var up = cap == 0 ? Vector3.up : Vector3.down;
                    int c = v.Count;
                    v.Add(new Vector3(0, y, 0)); n.Add(up);
                    for (int i = 0; i <= S; i++)
                    {
                        float a = i * Mathf.PI * 2f / S;
                        v.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f)); n.Add(up);
                    }
                    for (int i = 0; i < S; i++)
                    {
                        if (cap == 0) { t.Add(c); t.Add(c + 2 + i); t.Add(c + 1 + i); }
                        else { t.Add(c); t.Add(c + 1 + i); t.Add(c + 2 + i); }
                    }
                }
                s_Cyl = Make(v, n, t, "원기둥");
                return s_Cyl;
            }
        }

        /// <summary>지름 1 인 공.</summary>
        static Mesh Sphere
        {
            get
            {
                if (s_Sphere != null) return s_Sphere;
                const int Lat = 6, Lon = 10;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int y = 0; y <= Lat; y++)
                {
                    float th = y * Mathf.PI / Lat;
                    for (int x = 0; x <= Lon; x++)
                    {
                        float ph = x * Mathf.PI * 2f / Lon;
                        var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        v.Add(d * 0.5f); n.Add(d);
                    }
                }
                for (int y = 0; y < Lat; y++)
                    for (int x = 0; x < Lon; x++)
                    {
                        int a = y * (Lon + 1) + x, b = a + Lon + 1;
                        t.Add(a); t.Add(a + 1); t.Add(b);
                        t.Add(a + 1); t.Add(b + 1); t.Add(b);
                    }
                s_Sphere = Make(v, n, t, "공");
                return s_Sphere;
            }
        }

        static Mesh Make(List<Vector3> v, List<Vector3> n, List<int> t, string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        void Add(Mesh mesh, Vector3 center, Vector3 size, Quaternion rot, Color color)
        {
            Color32 key = color;
            key.a = 255;
            if (!m_Parts.TryGetValue(key, out var p)) m_Parts[key] = p = new Part();
            // vertices 등은 읽을 때마다 통째로 베끼므로 도형마다 한 번만 읽는다
            if (!s_Shapes.TryGetValue(mesh, out var shape)) s_Shapes[mesh] = shape = (mesh.vertices, mesh.normals, mesh.triangles);
            var (mv, mn, mt) = shape;
            int b = p.V.Count;
            var inv = new Vector3(1f / Mathf.Max(1e-4f, size.x), 1f / Mathf.Max(1e-4f, size.y), 1f / Mathf.Max(1e-4f, size.z));
            for (int i = 0; i < mv.Length; i++)
            {
                p.V.Add(center + rot * Vector3.Scale(mv[i], size));
                p.N.Add((rot * Vector3.Scale(mn[i], inv)).normalized);
            }
            for (int i = 0; i < mt.Length; i++) p.T.Add(b + mt[i]);
            Count++;
        }

        /// <summary>상자. collider 면 같은 크기의 충돌체도 둔다.</summary>
        public void Box(Vector3 center, Vector3 size, Color color, bool collider = false) => Box(center, size, Quaternion.identity, color, collider);

        public void Box(Vector3 center, Vector3 size, Quaternion rot, Color color, bool collider = false)
        {
            Add(Cube, center, size, rot, color);
            if (collider) m_Colliders.Add((center, size, rot));
        }

        /// <summary>세운 원기둥: 지름 d, 높이 h, 바닥 가운데가 아니라 몸 가운데가 center.</summary>
        public void Cyl(Vector3 center, float d, float h, Color color, bool collider = false) => Cyl(center, new Vector3(d, h, d), Quaternion.identity, color, collider);

        public void Cyl(Vector3 center, Vector3 size, Quaternion rot, Color color, bool collider = false)
        {
            Add(Cylinder, center, size, rot, color);
            if (collider) m_Colliders.Add((center, size, rot));
        }

        public void Ball(Vector3 center, Vector3 size, Color color) => Add(Sphere, center, size, Quaternion.identity, color);

        /// <summary>그리지 않는 충돌체만.</summary>
        public void Solid(Vector3 center, Vector3 size) => m_Colliders.Add((center, size, Quaternion.identity));

        /// <summary>그리지 않는 돌린 충돌체만.</summary>
        public void Solid(Vector3 center, Vector3 size, Quaternion rot) => m_Colliders.Add((center, size, rot));

        /// <summary>모은 도형을 색별 그물로 굽는다. 돌려주는 물체 아래에 그물과 충돌체가 달린다.</summary>
        public GameObject Bake(Transform parent, string name, bool shadows = true)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            foreach (var kv in m_Parts)
            {
                var p = kv.Value;
                if (p.V.Count == 0) continue;
                var go = new GameObject("그물");
                go.transform.SetParent(root.transform, false);
                var mesh = new Mesh { name = name };
                if (p.V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(p.V);
                mesh.SetNormals(p.N);
                mesh.SetTriangles(p.T, 0);
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mats.Get((Color)kv.Key);
                mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (m_Colliders.Count > 0)
            {
                var cols = new GameObject("충돌");
                cols.transform.SetParent(root.transform, false);
                foreach (var (c, s, r) in m_Colliders)
                {
                    if (r == Quaternion.identity)
                    {
                        var bc = cols.AddComponent<BoxCollider>();
                        bc.center = c;
                        bc.size = s;
                    }
                    else
                    {
                        var go = new GameObject("충돌");
                        go.transform.SetParent(cols.transform, false);
                        go.transform.SetPositionAndRotation(cols.transform.TransformPoint(c), cols.transform.rotation * r);
                        go.AddComponent<BoxCollider>().size = s;
                    }
                }
            }
            m_Parts.Clear();
            m_Colliders.Clear();
            Count = 0;
            return root;
        }

        /// <summary>
        /// 구운 그물을 모두 지운다 (만든 그물은 물체와 함께 사라지지 않으므로). 인형의 그물은 모든 인형이 함께 쓰므로 건드리지 않는다
        /// (지우면 주인공과 다음에 짓는 동료의 몸까지 사라진다).
        /// </summary>
        public static void DestroyMeshes(GameObject root)
        {
            if (root == null) return;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.GetComponentInParent<DollVisual>(true) == null && mf.sharedMesh != s_Cube && mf.sharedMesh != s_Cyl && mf.sharedMesh != s_Sphere) Object.Destroy(mf.sharedMesh);
        }
    }
}
