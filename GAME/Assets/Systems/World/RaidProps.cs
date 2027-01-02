using System.Collections.Generic;
using UnityEngine;
using Dollcov.Core.Progress;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 출격 지역 소품을 모아 그리는 도구. 소품은 지역을 50m 칸으로 나눠 칸마다·겉면 종류마다 그물 하나로 합친다
    /// (물체 수백 개 대신 칸 수 × 겉면 수만큼만 그린다). 충돌체는 따로 둔다.
    /// 질감 셰이더가 없으면 색별로 합치는 MeshBatch 로 그린다.
    /// </summary>
    public sealed partial class PropKit
    {
        public const float Cell = 50f;
        /// <summary>한 변의 칸 수 (홀수라야 가운데 칸이 원점을 감싸 작은 방이 한 칸에 들어간다). 15칸이면 750m.</summary>
        public const int Cells = 15, CellCount = Cells * Cells;

        readonly Dictionary<int, SurfMesh> m_Parts = new Dictionary<int, SurfMesh>();
        readonly MeshBatch m_Fallback;
        readonly Transform m_Root, m_Cols;
        int m_Cell;
        /// <summary>그림자를 드리우는지 (풀 포기·전선은 끈다).</summary>
        public bool Shadow = true;

        public bool Textured => m_Fallback == null;
        public Transform Root => m_Root;

        public PropKit(Transform parent)
        {
            m_Root = new GameObject("소품").transform;
            m_Root.SetParent(parent, false);
            m_Cols = new GameObject("소품 충돌").transform;
            m_Cols.SetParent(m_Root, false);
            if (!Surfaces.Available) m_Fallback = new MeshBatch();
        }

        /// <summary>이제부터 그릴 소품이 놓일 자리 (어느 칸 그물에 담을지 정한다).</summary>
        public void At(Vector3 p) => m_Cell = CellAt(p);

        /// <summary>그 자리가 드는 칸.</summary>
        public static int CellAt(Vector3 p)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt((p.x + Cell * Cells * 0.5f) / Cell), 0, Cells - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((p.z + Cell * Cells * 0.5f) / Cell), 0, Cells - 1);
            return cx * Cells + cz;
        }

        /// <summary>칸이 차지하는 네모 (높이는 0).</summary>
        public static Bounds CellBounds(int cell)
            => new Bounds(new Vector3((cell / Cells + 0.5f - Cells * 0.5f) * Cell, 0f, (cell % Cells + 0.5f - Cells * 0.5f) * Cell), new Vector3(Cell, 0f, Cell));

        /// <summary>
        /// 이보다 작은 조각(가장 긴 변, m)은 그림자를 드리우지 않는다. 잔해·병·벽돌·등 머리 같은 작은 조각의 그림자는
        /// 거의 보이지 않지만 해 그림자 지도에 매번 다시 그려져 브라우저판 프레임을 잡아먹는다.
        /// 출격 지역은 0.4m, 은신처 방(가까이서 보는 등불 그림자)은 0 으로 모두 그림자를 드리운다.
        /// </summary>
        public float SmallCaster;

        SurfMesh Part(Surf s, float extent = float.MaxValue)
        {
            bool shadow = Shadow && extent >= SmallCaster;
            int key = (m_Cell * 32 + (int)s) * 2 + (shadow ? 1 : 0);
            // 한 물건의 조각들은 대개 같은 그물에 잇달아 담긴다
            if (key == m_LastKey) return m_Last;
            if (!m_Parts.TryGetValue(key, out var m)) { m_Parts[key] = m = m_Spare ?? new SurfMesh(); m_Spare = null; }
            m_LastKey = key;
            return m_Last = m;
        }

        int m_LastKey = -1;
        SurfMesh m_Last;
        /// <summary>다 구운 뒤 비워 둔 자리 (<see cref="BakeLater"/> 를 되풀이할 때 다시 쓴다).</summary>
        SurfMesh m_Spare;

        public void Box(Vector3 c, Vector3 size, Quaternion r, Color col, Surf s, float tex = 1f)
        {
            if (m_Fallback != null) m_Fallback.Box(c, size, r, col);
            else Part(s, Mathf.Max(size.x, Mathf.Max(size.y, size.z))).Box(c, size, r, col, tex);
        }

        public void Cyl(Vector3 c, Quaternion r, float h, float r0, float r1, int sides, Color col, Surf s, float tex = 1f, Color? top = null, bool bottom = false)
        {
            if (m_Fallback != null) m_Fallback.Cyl(c, new Vector3(r0 + r1, h, r0 + r1), r, col);
            else Part(s, Mathf.Max(h, 2f * Mathf.Max(r0, r1))).Cyl(c, r, h, r0, r1, sides, col, tex, top, bottom);
        }

        public void Blob(Vector3 c, Vector3 size, Quaternion r, Color col, Surf s, float tex, int seed, float jitter, bool flat, Color? under = null)
        {
            if (m_Fallback != null) m_Fallback.Ball(c, size, col);
            else Part(s, Mathf.Max(size.x, Mathf.Max(size.y, size.z))).Blob(c, size, r, col, tex, seed, jitter, flat, under);
        }

        public void Blade(Vector3 root, Vector3 tip, Vector3 side, Color rootCol, Color tipCol, Surf s, float tex)
        {
            if (m_Fallback == null) Part(s).Blade(root, tip, side, rootCol, tipCol, tex);
        }

        /// <summary>바닥에 깔린 얼룩 (윗면만, 그림자 없음).</summary>
        public void Patch(Vector3 c, float rx, float rz, float yaw, int sides, float jitter, Color col, Surf s, float tex, int seed)
        {
            if (m_Fallback == null) Part(s, 0f).Patch(c, rx, rz, yaw, sides, jitter, col, tex, seed);
        }

        /// <summary>꼭짓점마다 색이 다른 세모 (<see cref="SurfMesh.Shade"/>). 질감 셰이더가 있을 때만 쓴다.</summary>
        public void Shade(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color ca, Color cb, Color cc, Surf s) => Part(s).Shade(a, b, c, n, ca, cb, cc);

        /// <summary>그리지 않는 상자 충돌체 (총알·길찾기 그물 장애물). surf 는 맞은 자리 소리의 겉면.</summary>
        public void Solid(Vector3 c, Vector3 size, Quaternion r, Surf surf = Surf.Concrete)
        {
            var go = new GameObject("충돌");
            go.transform.SetParent(m_Cols, false);
            go.transform.SetPositionAndRotation(c, r);
            go.AddComponent<BoxCollider>().size = size;
            // 총알 맞은 소리용 겉면 (콘크리트는 기본값이라 붙이지 않는다)
            if (surf != Surf.Concrete) go.AddComponent<SurfaceTag>().Surf = surf;
        }

        /// <summary>모은 소품을 그물로 굽는다. 만든 그물은 meshes 에 넣는다 (전장이 사라질 때 지우도록).</summary>
        public void Bake(List<Mesh> meshes)
        {
            foreach (float _ in BakeSteps(meshes)) { }
        }

        /// <summary><see cref="Bake"/> 를 그물 하나씩 나눠 한다 (진행 정도 0~1).</summary>
        public IEnumerable<float> BakeSteps(List<Mesh> meshes)
        {
            if (m_Fallback != null)
            {
                var root = m_Fallback.Bake(m_Root, "소품 그물");
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) meshes.Add(mf.sharedMesh);
                yield break;
            }
            int done = 0;
            foreach (var kv in m_Parts)
            {
                yield return done++ / (float)m_Parts.Count;
                if (kv.Value.VertexCount == 0) continue;
                var mesh = kv.Value.Bake("소품 " + SurfOf(kv.Key));
                kv.Value.Drop();
                meshes.Add(mesh);
                Hang(mesh, m_Root, SurfOf(kv.Key), kv.Key % 2 == 1);
            }
            Forget();
        }

        /// <summary>
        /// 놀이 중에 칸을 하나씩 더 만들 때: 그물을 굽는 일을 잘게 끊고, 정점을 모으던 자리는 다음 칸에서 다시 쓴다.
        /// 질감 셰이더가 있을 때만 쓴다.
        /// </summary>
        public IEnumerable<float> BakeLater(List<Mesh> meshes, Transform under)
        {
            foreach (var kv in m_Parts)
            {
                if (kv.Value.VertexCount == 0) continue;
                var mesh = new Mesh();
                meshes.Add(mesh);   // 굽는 도중에 판이 끝나도 지워지게 먼저 적는다
                foreach (float k in kv.Value.BakeInto(mesh, "소품 " + SurfOf(kv.Key))) yield return k;
                kv.Value.Empty();
                m_Spare = kv.Value;
                Hang(mesh, under, SurfOf(kv.Key), kv.Key % 2 == 1);
            }
            Forget();
        }

        static Surf SurfOf(int key) => (Surf)((key / 2) % 32);

        void Forget()
        {
            m_Parts.Clear();
            m_LastKey = -1;
            m_Last = null;
        }

        /// <summary>구운 그물을 under 밑에 단다.</summary>
        public static void Hang(Mesh mesh, Transform under, Surf surf, bool shadow)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Surfaces.Painted(surf);
            mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // 그래픽 장치에 지금 올려 둔다. 첫 장면에서 한꺼번에 올리면 그때 멈춘다 (다시 고칠 일이 없어 원본은 버린다)
            mesh.UploadMeshData(true);
        }
    }

    /// <summary>출격 지역 소품: 나무·바위·차량 잔해·방호벽과 가로등·전봇대·울타리·드럼통·상자 더미·덤불·풀 포기 등.</summary>
    public partial class RaidWorld
    {
        PropKit m_Kit;
        /// <summary>건물 (가운데, 너비, 깊이) — 벽 옆 소품 자리와 풀 포기를 피할 자리.</summary>
        readonly List<Vector4> m_Buildings = new List<Vector4>();
        /// <summary>문 가운데 (문 앞은 비운다).</summary>
        readonly List<Vector3> m_Doors = new List<Vector3>();
        /// <summary>화물 컨테이너 (가운데, 방향) — 주변 화물 자리.</summary>
        readonly List<Vector4> m_Containers = new List<Vector4>();
        /// <summary>숲 흙길 자리 (숲이 아니면 NaN).</summary>
        float m_PathX = float.NaN, m_PathZ = float.NaN;
        /// <summary>비워 둘 자리 (x, z, 반지름): 상자·탈출 지점·출발점·적 자리.</summary>
        readonly List<Vector3> m_Keep = new List<Vector3>();
        /// <summary>놓은 소품 (x, z, 반지름).</summary>
        readonly List<Vector3> m_Props = new List<Vector3>();
        /// <summary>가로등 전구 자리 (밤 지도의 불빛용).</summary>
        readonly List<Vector3> m_LampHeads = new List<Vector3>();
        /// <summary>어두워지면 켜지는 건물 안 전등 (자리, 닿는 거리).</summary>
        readonly List<Vector4> m_RoomLamps = new List<Vector4>();

        // 겉모습 전용 난수 (지도 배치 난수와 따로)
        float D(float a, float b) => a + (float)m_Deco.NextDouble() * (b - a);
        int DI(int a, int bExclusive) => m_Deco.Next(a, bExclusive);
        bool DC(float p) => m_Deco.NextDouble() < p;
        Color Vary(Color c, float k) { float f = 1f + D(-k, k); return new Color(c.r * f, c.g * f, c.b * f, 1f); }
        Color PickD(Color[] cols) => cols[m_Deco.Next(cols.Length)];

        struct Fr
        {
            public Vector3 P;
            public Quaternion R;
            public Fr(Vector3 p, float yaw) { P = p; R = Quaternion.Euler(0, yaw, 0); }
            public Vector3 W(float x, float y, float z) => P + R * new Vector3(x, y, z);
        }

        // ── 색 ─────────────────────────────

        Color[] LeafColors(MapLayout layout)
        {
            switch (layout)
            {
                case MapLayout.Residential:
                case MapLayout.Downtown:
                    return new[] { new Color(0.3f, 0.45f, 0.2f), new Color(0.36f, 0.46f, 0.18f), new Color(0.27f, 0.41f, 0.22f), new Color(0.5f, 0.48f, 0.2f), new Color(0.56f, 0.34f, 0.18f) };
                case MapLayout.Woods:
                    return new[] { new Color(0.22f, 0.36f, 0.18f), new Color(0.27f, 0.39f, 0.17f), new Color(0.2f, 0.33f, 0.2f) };
                case MapLayout.Marsh:
                    return new[] { new Color(0.27f, 0.35f, 0.17f), new Color(0.33f, 0.36f, 0.17f), new Color(0.24f, 0.31f, 0.2f), new Color(0.4f, 0.38f, 0.2f) };
                case MapLayout.Port:
                    return new[] { new Color(0.3f, 0.38f, 0.22f), new Color(0.34f, 0.4f, 0.24f) };
                default:
                    return new[] { new Color(0.24f, 0.36f, 0.19f), new Color(0.29f, 0.38f, 0.19f), new Color(0.22f, 0.34f, 0.2f) };
            }
        }

        static readonly Color Bark = new Color(0.36f, 0.28f, 0.21f);
        static readonly Color EndGrain = new Color(0.66f, 0.53f, 0.37f);
        static readonly Color Rubber = new Color(0.08f, 0.08f, 0.09f);

        // ── 나무 ─────────────────────────────

        void BuildTree(Vector3 p)
        {
            float s = R(2.6f, 3.6f); // 지도 배치 난수: 예전과 같은 횟수만 뽑는다
            var root = new GameObject("나무").transform;
            root.SetParent(transform, false);
            root.position = p;
            var cap = root.gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 1.5f, 0);
            cap.height = 3f;
            cap.radius = 0.2f;
            root.gameObject.AddComponent<SurfaceTag>().Surf = Surf.Bark;
            root.gameObject.AddComponent<Occluder>();

            var layout = LayoutAt(p);
            float coniferChance = layout == MapLayout.Woods ? 0.6f : layout == MapLayout.Snow ? 0.88f : layout == MapLayout.Residential || layout == MapLayout.Downtown || layout == MapLayout.Marsh ? 0.08f : 0.18f;
            bool conifer = DC(coniferChance);
            // 큰 지도는 나무가 수천 그루라 그루마다 그물을 새로 굽지 않고, 구워 둔 모양을 돌려 가며 쓴다
            if (HalfSize > 100f && m_Kit.Textured) { StampTree(root, p, s, conifer, layout); return; }
            m_Kit.At(p);
            var bark = Vary(Bark, 0.12f);
            float yaw = D(0, 360);
            var crown = m_Kit.Textured ? new SurfMesh() : null;
            int seed = DI(1, 100000);

            if (conifer)
            {
                var green = Vary(PickD(new[] { new Color(0.15f, 0.28f, 0.18f), new Color(0.18f, 0.31f, 0.19f), new Color(0.2f, 0.3f, 0.17f) }), 0.1f);
                float H = s * D(1.7f, 2.2f);
                float trunkH = H * 0.4f;
                m_Kit.Cyl(p + Vector3.up * trunkH * 0.5f, Quaternion.identity, trunkH, 0.2f, 0.12f, 7, bark, Surf.Bark);
                int tiers = DI(3, 5);
                for (int i = 0; i < tiers; i++)
                {
                    float t = i / (float)tiers;
                    float rad = s * 0.58f * (1f - t * 0.72f) * D(0.92f, 1.08f);
                    float h = H * (0.42f - t * 0.08f);
                    float y = H * 0.22f + (H * 0.62f) * t + h * 0.5f;
                    var rot = Quaternion.Euler(D(-4, 4), yaw + i * 23f, D(-4, 4));
                    var col = Color.Lerp(green, green * 1.25f, t);
                    if (crown != null) crown.Cyl(p + Vector3.up * y, rot, h, rad, 0f, 9, col, 0.9f, null, true);
                    else m_Kit.Cyl(p + Vector3.up * y, rot, h, rad, 0f, 9, col, Surf.Leaf);
                }
            }
            else
            {
                var leaves = LeafColors(layout);
                var green = Vary(PickD(leaves), 0.08f);
                float k = s / 3.1f;
                float trunkH = D(2.2f, 2.9f) * k;
                var lean = Quaternion.Euler(D(-5, 5), 0, D(-5, 5));
                var top = p + lean * Vector3.up * trunkH;
                m_Kit.Cyl(p + Vector3.up * 0.16f, Quaternion.identity, 0.32f, 0.3f * k, 0.2f * k, 7, bark * 0.9f, Surf.Bark);
                m_Kit.Cyl((p + top) * 0.5f, lean, trunkH, 0.2f * k, 0.13f * k, 7, bark, Surf.Bark);
                int branches = DI(2, 4);
                for (int i = 0; i < branches; i++)
                {
                    var br = Quaternion.Euler(0, yaw + i * 360f / branches + D(-20, 20), -D(35, 55));
                    float len = s * D(0.35f, 0.5f);
                    var from = p + lean * Vector3.up * trunkH * D(0.7f, 0.95f);
                    m_Kit.Cyl(from + br * Vector3.up * len * 0.5f, br, len, 0.08f * k, 0.04f, 5, bark, Surf.Bark);
                }
                float ch = trunkH + s * 0.3f;
                var under = Color.Lerp(green, Color.black, 0.45f);
                void Clump(Vector3 c, Vector3 size, Color col)
                {
                    if (crown != null) crown.Blob(c, size, Quaternion.Euler(0, D(0, 360), 0), col, 0.65f, seed++, 0.18f, false, Color.Lerp(col, Color.black, 0.5f), 5, 9);
                    else m_Kit.Blob(c, size, Quaternion.identity, col, Surf.Leaf, 1f, seed++, 0.2f, false, under);
                }
                var mid = new Vector3(top.x, p.y + ch, top.z);
                Clump(mid, new Vector3(s * 0.95f, s * 0.72f, s * 0.95f), green);
                int n = DI(4, 7);
                for (int i = 0; i < n; i++)
                {
                    float a = (yaw + i * 360f / n + D(-25, 25)) * Mathf.Deg2Rad;
                    float r = s * D(0.3f, 0.45f);
                    var c = mid + new Vector3(Mathf.Cos(a) * r, s * D(-0.22f, 0.25f), Mathf.Sin(a) * r);
                    float sz = s * D(0.5f, 0.72f);
                    Clump(c, new Vector3(sz, sz * D(0.7f, 0.85f), sz), Vary(Color.Lerp(green, PickD(leaves), 0.3f), 0.1f));
                }
                Clump(mid + Vector3.up * s * 0.34f, new Vector3(s * 0.6f, s * 0.48f, s * 0.6f), green * 1.12f);
            }

            if (crown != null)
            {
                // 잎은 나무마다 따로 그린다 (사람을 가릴 때 이 나무만 숨기도록)
                var local = crown.Bake("나무 잎");
                // 세계 좌표로 만들었으므로 뿌리 자리를 빼서 지역 좌표로 옮긴다
                var v = local.vertices;
                for (int i = 0; i < v.Length; i++) v[i] -= p;
                local.vertices = v;
                local.RecalculateBounds();
                m_Meshes.Add(local);
                root.gameObject.AddComponent<MeshFilter>().sharedMesh = local;
                var mr = root.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Surfaces.Painted(Surf.Leaf);
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        struct TreeShape
        {
            public Mesh Crown;
            public float Size;
        }

        const int TreeShapes = 10;
        readonly Dictionary<int, TreeShape[]> m_TreeShapes = new Dictionary<int, TreeShape[]>();

        /// <summary>구워 둔 잎 그물 하나를 골라 세운다. 줄기는 소품 그물에 합친다.</summary>
        void StampTree(Transform root, Vector3 p, float s, bool conifer, MapLayout layout)
        {
            int key = (int)layout * 2 + (conifer ? 1 : 0);
            if (!m_TreeShapes.TryGetValue(key, out var shapes))
            {
                m_TreeShapes[key] = shapes = new TreeShape[TreeShapes];
                for (int i = 0; i < TreeShapes; i++) shapes[i] = BakeCrown(conifer, layout);
            }
            var shape = shapes[DI(0, TreeShapes)];
            float k = s / shape.Size;
            var bark = Vary(Bark, 0.12f);
            m_Kit.At(p);
            float trunk = conifer ? s * 0.8f : s * 0.95f;
            m_Kit.Cyl(p + Vector3.up * trunk * 0.5f, Quaternion.identity, trunk, conifer ? 0.2f : 0.23f, 0.12f, 6, bark, Surf.Bark);
            var crown = new GameObject("잎");
            crown.transform.SetParent(root, false);
            crown.transform.localRotation = Quaternion.Euler(0, D(0, 360), 0);
            crown.transform.localScale = Vector3.one * k;
            crown.AddComponent<MeshFilter>().sharedMesh = shape.Crown;
            var mr = crown.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Surfaces.Painted(Surf.Leaf);
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        TreeShape BakeCrown(bool conifer, MapLayout layout)
        {
            float s = D(2.8f, 3.4f);
            var crown = new SurfMesh();
            if (conifer)
            {
                var green = Vary(PickD(new[] { new Color(0.15f, 0.28f, 0.18f), new Color(0.18f, 0.31f, 0.19f), new Color(0.2f, 0.3f, 0.17f) }), 0.1f);
                float H = s * D(1.7f, 2.2f);
                int tiers = DI(3, 5);
                for (int i = 0; i < tiers; i++)
                {
                    float t = i / (float)tiers;
                    float h = H * (0.42f - t * 0.08f);
                    crown.Cyl(Vector3.up * (H * 0.22f + H * 0.62f * t + h * 0.5f), Quaternion.Euler(D(-4, 4), i * 23f, D(-4, 4)), h,
                        s * 0.58f * (1f - t * 0.72f) * D(0.92f, 1.08f), 0f, 9, Color.Lerp(green, green * 1.25f, t), 0.9f, null, true);
                }
            }
            else
            {
                var leaves = LeafColors(layout);
                var green = Vary(PickD(leaves), 0.08f);
                int seed = DI(1, 100000);
                var mid = Vector3.up * (s * 0.82f + s * 0.3f);
                void Clump(Vector3 c, Vector3 size, Color col)
                    => crown.Blob(c, size, Quaternion.Euler(0, D(0, 360), 0), col, 0.65f, seed++, 0.18f, false, Color.Lerp(col, Color.black, 0.5f), 5, 9);
                Clump(mid, new Vector3(s * 0.95f, s * 0.72f, s * 0.95f), green);
                int n = DI(4, 7);
                for (int i = 0; i < n; i++)
                {
                    float a = (i * 360f / n + D(-25, 25)) * Mathf.Deg2Rad, r = s * D(0.3f, 0.45f), sz = s * D(0.5f, 0.72f);
                    Clump(mid + new Vector3(Mathf.Cos(a) * r, s * D(-0.22f, 0.25f), Mathf.Sin(a) * r), new Vector3(sz, sz * D(0.7f, 0.85f), sz),
                        Vary(Color.Lerp(green, PickD(leaves), 0.3f), 0.1f));
                }
                Clump(mid + Vector3.up * s * 0.34f, new Vector3(s * 0.6f, s * 0.48f, s * 0.6f), green * 1.12f);
            }
            var mesh = crown.Bake("나무 잎");
            m_Meshes.Add(mesh);
            return new TreeShape { Crown = mesh, Size = s };
        }

        // ── 바위·차량 잔해·방호벽 ─────────────────

        /// <summary>파헤친 흙바닥 (채석장·공사장) 위인가: 이런 데의 바위에는 이끼가 끼지 않는다.</summary>
        bool OnBareSoil(Vector3 p) => Map.Plan != null && Map.Plan.Roads.Exists(q => q.Dirt && q.Contains(p.x, p.z, 0f));

        /// <summary>숲의 바위 (배치 난수는 예전과 같은 순서로 뽑는다).</summary>
        void BuildRock(Vector3 p, float s)
        {
            var scale = new Vector3(s * R(1f, 1.5f), s * 0.8f, s);
            var rot = Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10));
            var center = p + Vector3.up * s * 0.3f;
            var col = new GameObject("바위");
            col.transform.SetParent(transform, false);
            col.transform.SetPositionAndRotation(center, rot);
            col.transform.localScale = scale;
            col.AddComponent<SphereCollider>();
            m_Kit.At(p);
            var stone = Vary(new Color(0.47f, 0.47f, 0.45f), 0.1f);
            var moss = Color.Lerp(stone, new Color(0.3f, 0.38f, 0.22f), OnBareSoil(p) ? 0f : LayoutAt(p) == MapLayout.Woods || LayoutAt(p) == MapLayout.Marsh ? 0.45f : 0.15f);
            m_Kit.Blob(center, scale * 0.98f, rot, moss, Surf.Rock, 1f, DI(1, 99999), 0.24f, true, stone * 0.7f);
            for (int i = DI(1, 4); i > 0; i--)
            {
                float a = D(0, Mathf.PI * 2f), d = s * D(0.55f, 0.85f), z = D(0.25f, 0.6f);
                m_Kit.Blob(p + new Vector3(Mathf.Cos(a) * d, z * 0.25f, Mathf.Sin(a) * d), new Vector3(z * 1.3f, z * 0.7f, z), Quaternion.Euler(0, D(0, 360), 0),
                    Vary(stone, 0.1f), Surf.Rock, 1f, DI(1, 99999), 0.3f, true, stone * 0.7f);
            }
        }

        void BuildCar(Vector3 p, float yaw)
        {
            var c = Color.Lerp(new Color(0.5f, 0.15f, 0.12f), new Color(0.2f, 0.3f, 0.45f), (float)m_Rng.NextDouble());
            // 물에 빠진 차: 수면 밑으로 내려앉고 앞이 처진다
            bool sunk = Map.Plan != null && Map.Plan.InWater(p.x, p.z, 0f);
            if (sunk) p.y -= 0.58f;
            var f = new Fr(p, yaw);
            // 차종은 자리로 정한다 (길 찾기 바닥을 미리 굽기 때문에 판마다 충돌체가 달라지면 안 된다)
            // 0~3 승용차, 4 택시, 5 짐차, 6 승합차, 7 순찰차, 8 짐칸 긴 가족차, 9 불탄 차
            int type = Mathf.Abs(Mathf.RoundToInt(p.x * 5f) * 13 + Mathf.RoundToInt(p.z * 5f) * 29) % 10;
            float cabZ = -0.3f, cabLen = 2.1f, cabTop = 1.55f;
            if (type == 5) { cabZ = 0.55f; cabLen = 1.35f; cabTop = 1.62f; }
            else if (type == 6) { cabZ = -0.45f; cabLen = 3.3f; cabTop = 2.05f; }
            else if (type == 8) { cabZ = -0.65f; cabLen = 2.85f; cabTop = 1.6f; }
            m_Kit.Solid(f.W(0, 0.6f, 0), new Vector3(1.9f, 0.8f, 4.3f), f.R, Surf.Metal);
            m_Kit.Solid(f.W(0, 0.95f + (cabTop - 0.95f) * 0.5f, cabZ), new Vector3(1.7f, cabTop - 0.95f, cabLen + 0.1f), f.R, Surf.Metal);
            m_Kit.At(p);
            if (DC(0.3f)) c = new Color(0.42f, 0.27f, 0.18f); // 녹슨 차
            else c = Color.Lerp(c, new Color(0.45f, 0.45f, 0.45f), D(0.1f, 0.4f)); // 빛바랜 칠
            if (DC(0.25f)) c = PickD(new[] { new Color(0.75f, 0.74f, 0.7f), new Color(0.6f, 0.55f, 0.3f), new Color(0.28f, 0.38f, 0.3f) });
            if (type == 4) c = new Color(0.8f, 0.6f, 0.18f);
            else if (type == 7) c = new Color(0.22f, 0.26f, 0.34f);
            else if (type == 9) c = new Color(0.16f, 0.14f, 0.13f);
            else if (type == 6) c = Color.Lerp(c, PickD(new[] { new Color(0.72f, 0.72f, 0.68f), new Color(0.36f, 0.48f, 0.5f), new Color(0.6f, 0.45f, 0.3f) }), 0.7f);
            var lr = f.R * Quaternion.Euler(D(-2f, 2f), 0, D(-3.5f, 3.5f)); // 바퀴가 빠져 살짝 기운 차체
            if (sunk) lr *= Quaternion.Euler(8f, 0, 4f);
            var lf = new Fr(p, 0) { R = lr };
            var dark = new Color(0.12f, 0.12f, 0.13f);
            var glass = type == 9 ? new Color(0.05f, 0.05f, 0.05f) : new Color(0.1f, 0.13f, 0.16f);
            var trim = c * 0.85f; trim.a = 1f;
            m_Kit.Box(lf.W(0, 0.6f, 0), new Vector3(1.9f, 0.56f, 4.3f), lr, c, Surf.Metal, 0.35f);
            float nose = cabZ + cabLen * 0.5f;
            // 앞 덮개: 가끔 열려 있다
            float hood = 2.12f - nose;
            if (type != 6)
            {
                if (DC(0.16f))
                {
                    m_Kit.Box(lf.W(0, 0.9f, nose + hood * 0.5f), new Vector3(1.5f, 0.06f, hood - 0.2f), lr, dark, Surf.Metal, 0.5f);
                    m_Kit.Box(lf.W(0, 1.35f, nose + 0.45f), new Vector3(1.8f, 0.07f, hood), lr * Quaternion.Euler(-52, 0, 0), c * 1.05f, Surf.Metal, 0.35f);
                }
                else m_Kit.Box(lf.W(0, 0.9f, nose + hood * 0.5f), new Vector3(1.84f, 0.12f, hood), lr * Quaternion.Euler(4, 0, 0), c * 1.05f, Surf.Metal, 0.35f);
            }
            // 객실: 창유리와 기둥, 지붕
            float gh = type == 6 ? 0.62f : cabTop - 1.03f, gy = cabTop - 0.09f - gh * 0.5f;
            if (type == 6) m_Kit.Box(lf.W(0, 1.1f, cabZ), new Vector3(1.86f, 0.5f, cabLen + 0.1f), lr, c, Surf.Metal, 0.35f);
            m_Kit.Box(lf.W(0, gy, cabZ), new Vector3(1.66f, gh, cabLen), lr, glass, Surf.Metal, 0f);
            m_Kit.Box(lf.W(0, cabTop - 0.05f, cabZ), new Vector3(1.72f, 0.1f, cabLen - 0.1f), lr, c * 0.95f, Surf.Metal, 0.35f);
            int posts = cabLen > 2.5f ? 3 : 2;
            for (int k = 0; k < posts; k++)
                foreach (float x in new[] { -0.82f, 0.82f })
                    m_Kit.Box(lf.W(x, gy, cabZ - cabLen * 0.48f + cabLen * 0.96f * k / (posts - 1)), new Vector3(0.08f, gh + 0.04f, 0.12f), lr, trim, Surf.Metal, 0.3f);
            // 문 이음매와 손잡이
            foreach (float x in new[] { -0.955f, 0.955f })
            {
                m_Kit.Box(lf.W(x, 0.62f, cabZ), new Vector3(0.02f, 0.46f, 0.03f), lr, dark, Surf.Metal, 0f);
                m_Kit.Box(lf.W(x, 0.74f, cabZ + 0.25f), new Vector3(0.03f, 0.05f, 0.18f), lr, new Color(0.6f, 0.6f, 0.58f), Surf.Metal, 0f);
            }
            if (type == 4)
            {
                m_Kit.Box(lf.W(0, cabTop + 0.1f, cabZ), new Vector3(0.7f, 0.2f, 0.26f), lr, new Color(0.88f, 0.86f, 0.78f), Surf.Plaster, 0.2f);
                foreach (float x in new[] { -0.955f, 0.955f }) for (int k = 0; k < 8; k++) m_Kit.Box(lf.W(x, k % 2 == 0 ? 0.56f : 0.46f, -1.4f + k * 0.4f), new Vector3(0.02f, 0.1f, 0.2f), lr, dark, Surf.Metal, 0f);
            }
            else if (type == 7)
            {
                m_Kit.Box(lf.W(0, 0.62f, cabZ), new Vector3(1.93f, 0.5f, 1.5f), lr, new Color(0.78f, 0.78f, 0.74f), Surf.Metal, 0.35f);
                m_Kit.Box(lf.W(-0.32f, cabTop + 0.07f, cabZ), new Vector3(0.6f, 0.14f, 0.28f), lr, new Color(0.7f, 0.16f, 0.14f), Surf.Plaster, 0f); m_Kit.Box(lf.W(0.32f, cabTop + 0.07f, cabZ), new Vector3(0.6f, 0.14f, 0.28f), lr, new Color(0.2f, 0.34f, 0.66f), Surf.Plaster, 0f);
            }
            else if (type == 5)
            {
                // 짐칸: 턱과 실린 것
                foreach (float x in new[] { -0.88f, 0.88f }) m_Kit.Box(lf.W(x, 1.02f, -1.15f), new Vector3(0.1f, 0.32f, 2f), lr, c, Surf.Metal, 0.35f);
                m_Kit.Box(lf.W(0, 1.02f, -2.1f), new Vector3(1.86f, 0.32f, 0.1f), lr, trim, Surf.Metal, 0.35f); m_Kit.Box(lf.W(0, 0.9f, -1.15f), new Vector3(1.66f, 0.04f, 1.8f), lr, dark, Surf.Metal, 0.5f);
                if (DC(0.7f)) { m_Kit.Box(lf.W(-0.35f, 1.13f, -1.5f), new Vector3(0.7f, 0.44f, 0.6f), lr * Quaternion.Euler(0, D(-12, 12), 0), new Color(0.55f, 0.42f, 0.28f), Surf.Wood); m_Kit.Cyl(lf.W(0.42f, 1.2f, -1.1f), lr, 0.6f, 0.24f, 0.24f, 10, new Color(0.3f, 0.42f, 0.44f), Surf.Metal); }
            }
            else if (type < 4 && DC(0.22f))
            {
                // 지붕 짐: 피란 가던 차
                m_Kit.Box(lf.W(-0.2f, cabTop + 0.16f, cabZ - 0.2f), new Vector3(0.9f, 0.32f, 0.6f), lr, new Color(0.45f, 0.25f, 0.18f), Surf.Plaster); m_Kit.Box(lf.W(0.3f, cabTop + 0.12f, cabZ + 0.5f), new Vector3(0.7f, 0.24f, 0.5f), lr * Quaternion.Euler(0, 14, 0), new Color(0.3f, 0.36f, 0.32f), Surf.Plaster);
            }
            // 범퍼·전조등·후미등
            m_Kit.Box(lf.W(0, 0.38f, 2.18f), new Vector3(1.95f, 0.2f, 0.12f), lr, dark, Surf.Metal, 0.3f);
            m_Kit.Box(lf.W(0, 0.38f, -2.18f), new Vector3(1.95f, 0.2f, 0.12f), lr, dark, Surf.Metal, 0.3f);
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                m_Kit.Box(lf.W(x, 0.7f, 2.16f), new Vector3(0.36f, 0.14f, 0.04f), lr, new Color(0.82f, 0.82f, 0.75f), Surf.Metal, 0f);
                m_Kit.Box(lf.W(x, 0.72f, -2.16f), new Vector3(0.32f, 0.12f, 0.04f), lr, new Color(0.5f, 0.1f, 0.08f), Surf.Metal, 0f);
            }
            // 바퀴 (하나쯤 빠져 있다)
            int missing = DC(0.4f) ? DI(0, 4) : -1;
            for (int i = 0; i < 4; i++)
            {
                if (i == missing) continue;
                var wp = lf.W(i < 2 ? -0.88f : 0.88f, 0.33f, i % 2 == 0 ? 1.35f : -1.35f);
                m_Kit.Cyl(wp, lr * Quaternion.Euler(0, 0, 90), 0.26f, 0.34f, 0.34f, 10, Rubber, Surf.Metal, 0.2f, new Color(0.35f, 0.35f, 0.36f), true);
            }
            // 깨진 유리 조각·녹 자국
            if (DC(0.5f)) m_Kit.Box(f.W(D(-1.5f, 1.5f), 0.02f, D(-2.5f, 2.5f)), new Vector3(0.6f, 0.02f, 0.5f), Quaternion.Euler(0, D(0, 360), 0), new Color(0.32f, 0.36f, 0.38f), Surf.Concrete, 0.3f);
        }

        void BuildBarrier(Vector3 p, float yaw)
        {
            var f = new Fr(p, yaw);
            m_Kit.Solid(f.W(0, 0.525f, 0), new Vector3(2.4f, 1.05f, 0.55f), f.R);
            m_Kit.At(p);
            var con = Vary(new Color(0.62f, 0.61f, 0.58f), 0.06f);
            var r = f.R * Quaternion.Euler(0, D(-2, 2), 0);
            // 뉴저지 방호벽: 아래가 넓고 위로 좁아진다
            m_Kit.Box(f.W(0, 0.14f, 0), new Vector3(2.4f, 0.28f, 0.62f), r, con * 0.92f, Surf.Concrete);
            m_Kit.Box(f.W(0, 0.45f, 0), new Vector3(2.4f, 0.36f, 0.44f), r, con, Surf.Concrete);
            m_Kit.Box(f.W(0, 0.83f, 0), new Vector3(2.38f, 0.42f, 0.27f), r, con * 1.04f, Surf.Concrete);
            // 지게차 구멍
            m_Kit.Box(f.W(0, 0.06f, 0), new Vector3(2.42f, 0.1f, 0.3f), r, new Color(0.15f, 0.15f, 0.15f), Surf.Concrete, 0.2f);
            if (LayoutAt(p) != MapLayout.Woods && DC(0.4f))
            {
                // 붉은·흰 줄무늬
                for (int i = 0; i < 4; i++)
                {
                    var stripe = i % 2 == 0 ? new Color(0.66f, 0.18f, 0.14f) : new Color(0.82f, 0.8f, 0.76f);
                    m_Kit.Box(f.W(-0.9f + i * 0.6f, 0.83f, 0), new Vector3(0.6f, 0.36f, 0.29f), r, stripe, Surf.Concrete, 0.6f);
                }
            }
        }

        // ── 길가 시설 ─────────────────────────────

        void BuildLamp(Vector3 p, float yaw)
        {
            var f = new Fr(p, yaw);
            m_Kit.Solid(f.W(0, 1.5f, 0), new Vector3(0.3f, 3f, 0.3f), f.R, Surf.Metal);
            m_Kit.At(p);
            var pole = LayoutAt(p) == MapLayout.Port ? new Color(0.55f, 0.5f, 0.3f) : new Color(0.34f, 0.38f, 0.37f);
            m_Kit.Cyl(f.W(0, 0.25f, 0), Quaternion.identity, 0.5f, 0.2f, 0.17f, 8, m_Look.Concrete, Surf.Concrete);
            m_Kit.Cyl(f.W(0, 3.4f, 0), Quaternion.identity, 6.2f, 0.09f, 0.065f, 8, pole, Surf.Metal, 0.5f);
            var arm = f.R * Quaternion.Euler(80, 0, 0);
            m_Kit.Cyl(f.W(0, 6.55f, 0.7f), arm, 1.45f, 0.045f, 0.04f, 6, pole, Surf.Metal, 0.5f);
            m_Kit.Box(f.W(0, 6.62f, 1.45f), new Vector3(0.34f, 0.14f, 0.7f), f.R, pole * 0.8f, Surf.Metal, 0.4f);
            var glow = new Color(0.88f, 0.86f, 0.78f);
            m_Kit.Box(f.W(0, 6.54f, 1.45f), new Vector3(0.26f, 0.04f, 0.56f), f.R, glow, Surf.Metal, 0f);
            m_Props.Add(new Vector3(p.x, p.z, 0.4f));
            m_LampHeads.Add(f.W(0, 6.5f, 1.45f));
        }

        /// <summary>높은 투광등 (항구).</summary>
        void BuildMastLight(Vector3 p, float yaw)
        {
            var f = new Fr(p, yaw);
            m_Kit.Solid(f.W(0, 1.5f, 0), new Vector3(0.5f, 3f, 0.5f), f.R, Surf.Metal);
            m_Kit.At(p);
            var steel = new Color(0.55f, 0.56f, 0.55f);
            m_Kit.Box(f.W(0, 0.2f, 0), new Vector3(0.9f, 0.4f, 0.9f), f.R, m_Look.Concrete, Surf.Concrete);
            m_Kit.Cyl(f.W(0, 5.2f, 0), Quaternion.identity, 9.8f, 0.2f, 0.12f, 8, steel, Surf.Metal, 0.5f);
            m_Kit.Box(f.W(0, 10.1f, 0), new Vector3(2.2f, 0.12f, 0.6f), f.R, steel * 0.8f, Surf.Metal, 0.4f);
            for (int i = 0; i < 3; i++)
            {
                var hp = f.W(-0.75f + i * 0.75f, 10.35f, 0.1f);
                m_Kit.Box(hp, new Vector3(0.55f, 0.4f, 0.2f), f.R * Quaternion.Euler(25, 0, 0), new Color(0.3f, 0.31f, 0.32f), Surf.Metal, 0.3f);
                m_Kit.Box(hp + f.R * new Vector3(0, -0.04f, 0.11f), new Vector3(0.46f, 0.3f, 0.03f), f.R * Quaternion.Euler(25, 0, 0), new Color(0.9f, 0.88f, 0.78f), Surf.Metal, 0f);
            }
            m_Props.Add(new Vector3(p.x, p.z, 0.7f));
            // 불빛은 하나로 센다 (등마다 켜면 빛 웅덩이가 겹쳐 하얗게 뜬다)
            m_LampHeads.Add(f.W(0, 10.3f, 0.45f));
        }

        /// <summary>전봇대 하나. 전선이 걸리는 세 점(세계 좌표)을 돌려준다.</summary>
        Vector3[] BuildPole(Vector3 p, Vector3 lineDir)
        {
            float yaw = Mathf.Atan2(lineDir.x, lineDir.z) * Mathf.Rad2Deg;
            var f = new Fr(p, yaw);
            m_Kit.Solid(f.W(0, 1.5f, 0), new Vector3(0.34f, 3f, 0.34f), f.R, Surf.Metal);
            m_Kit.At(p);
            bool wooden = Map.Layout == MapLayout.Woods;
            var body = wooden ? new Color(0.36f, 0.27f, 0.2f) : new Color(0.64f, 0.63f, 0.6f);
            m_Kit.Cyl(f.W(0, 4.25f, 0), Quaternion.identity, 8.5f, 0.17f, 0.12f, 8, body, wooden ? Surf.Bark : Surf.Concrete, wooden ? 1f : 0.7f);
            var steel = new Color(0.3f, 0.31f, 0.32f);
            m_Kit.Box(f.W(0, 7.7f, 0), new Vector3(2.0f, 0.12f, 0.12f), f.R, steel, Surf.Metal, 0.4f);
            m_Kit.Box(f.W(0.35f, 7.45f, 0), new Vector3(0.05f, 0.5f, 0.05f), f.R * Quaternion.Euler(0, 0, 40), steel, Surf.Metal, 0.4f);
            m_Kit.Box(f.W(-0.35f, 7.45f, 0), new Vector3(0.05f, 0.5f, 0.05f), f.R * Quaternion.Euler(0, 0, -40), steel, Surf.Metal, 0.4f);
            var pts = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -0.85f + i * 0.85f;
                m_Kit.Cyl(f.W(x, 7.86f, 0), Quaternion.identity, 0.2f, 0.06f, 0.045f, 6, new Color(0.85f, 0.84f, 0.8f), Surf.Plaster, 0f);
                pts[i] = f.W(x, 7.95f, 0);
            }
            if (!wooden && DC(0.3f))
            {
                // 변압기
                m_Kit.Cyl(f.W(0, 6.3f, -0.42f), Quaternion.identity, 0.85f, 0.27f, 0.27f, 10, new Color(0.5f, 0.52f, 0.52f), Surf.Metal, 0.5f, new Color(0.38f, 0.4f, 0.4f));
            }
            // 발판 못
            for (int i = 0; i < 5; i++)
                m_Kit.Box(f.W(0, 2.6f + i * 0.9f, 0), new Vector3(0.04f, 0.04f, 0.5f), f.R * Quaternion.Euler(0, i % 2 == 0 ? 0 : 90, 0), steel, Surf.Metal, 0.2f);
            m_Props.Add(new Vector3(p.x, p.z, 0.4f));
            return pts;
        }

        /// <summary>처진 전선 (그림자 없음).</summary>
        void Wire(Vector3 a, Vector3 b)
        {
            m_Kit.At((a + b) * 0.5f);
            m_Kit.Shadow = false;
            const int Seg = 5;
            float sag = Vector3.Distance(a, b) * 0.035f;
            var prev = a;
            for (int i = 1; i <= Seg; i++)
            {
                float t = i / (float)Seg;
                var q = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t);
                var d = q - prev;
                m_Kit.Box((prev + q) * 0.5f, new Vector3(0.055f, 0.055f, d.magnitude + 0.02f), Quaternion.LookRotation(d), new Color(0.08f, 0.08f, 0.09f), Surf.Metal, 0f);
                prev = q;
            }
            m_Kit.Shadow = true;
        }

        // ── 작은 소품 ─────────────────────────────

        /// <summary>부서진 울타리 조각. 공장·항구는 철망, 나머지는 나무 판자.</summary>
        float BuildFence(Vector3 p, float yaw)
        {
            var f = new Fr(p, yaw);
            float L = D(3f, 4.6f);
            m_Kit.At(p);
            m_Kit.Solid(f.W(0, 0.6f, 0), new Vector3(L, 1.2f, 0.15f), f.R);
            bool wire = Map.Layout == MapLayout.Factory || Map.Layout == MapLayout.Port;
            if (wire)
            {
                var steel = new Color(0.46f, 0.48f, 0.48f);
                int posts = Mathf.RoundToInt(L / 2f) + 1;
                for (int i = 0; i < posts; i++)
                {
                    float x = -L * 0.5f + L * i / (posts - 1);
                    var tilt = i == posts - 1 && DC(0.5f) ? Quaternion.Euler(0, 0, D(-18, 18)) : Quaternion.identity;
                    m_Kit.Cyl(f.W(x, 0.9f, 0), f.R * tilt, 1.8f, 0.04f, 0.04f, 6, steel, Surf.Metal, 0.4f);
                }
                m_Kit.Box(f.W(0, 1.78f, 0), new Vector3(L, 0.05f, 0.05f), f.R, steel, Surf.Metal, 0.4f);
                float tear = D(-L * 0.3f, L * 0.3f);
                for (float x = -L * 0.5f + 0.1f; x < L * 0.5f; x += 0.16f)
                {
                    float h = Mathf.Abs(x - tear) < 0.5f ? D(0.4f, 1f) : 1.7f;
                    m_Kit.Box(f.W(x, 0.05f + h * 0.5f, 0.02f), new Vector3(0.012f, h, 0.012f), f.R, steel * 0.85f, Surf.Metal, 0f);
                }
                for (float y = 0.3f; y < 1.75f; y += 0.3f)
                    m_Kit.Box(f.W(0, y, 0.02f), new Vector3(L, 0.012f, 0.012f), f.R, steel * 0.85f, Surf.Metal, 0f);
            }
            else
            {
                var wood = Map.Layout == MapLayout.Residential && DC(0.4f) ? new Color(0.8f, 0.78f, 0.72f) : Vary(new Color(0.52f, 0.43f, 0.33f), 0.1f);
                int posts = Mathf.RoundToInt(L / 1.3f) + 1;
                for (int i = 0; i < posts; i++)
                {
                    float x = -L * 0.5f + L * i / (posts - 1);
                    var tilt = DC(0.25f) ? Quaternion.Euler(D(-8, 8), 0, D(-12, 12)) : Quaternion.identity;
                    m_Kit.Box(f.W(x, 0.6f, 0), new Vector3(0.12f, 1.25f, 0.12f), f.R * tilt, wood * 0.85f, Surf.Wood, 0.5f);
                }
                float brk = D(-L * 0.3f, L * 0.3f);
                foreach (float y in new[] { 0.35f, 0.9f })
                {
                    m_Kit.Box(f.W((-L * 0.5f + brk - 0.3f) * 0.5f, y, 0.08f), new Vector3(brk - 0.3f + L * 0.5f, 0.08f, 0.04f), f.R, wood * 0.9f, Surf.Wood, 0.4f);
                    if (y > 0.5f && DC(0.5f))
                        m_Kit.Box(f.W(brk + 0.3f + 0.4f, y - 0.25f, 0.08f), new Vector3(0.9f, 0.08f, 0.04f), f.R * Quaternion.Euler(0, 0, -30), wood * 0.9f, Surf.Wood, 0.4f);
                    else
                        m_Kit.Box(f.W((brk + 0.3f + L * 0.5f) * 0.5f, y, 0.08f), new Vector3(L * 0.5f - brk - 0.3f, 0.08f, 0.04f), f.R, wood * 0.9f, Surf.Wood, 0.4f);
                }
                for (float x = -L * 0.5f + 0.1f; x < L * 0.5f; x += 0.19f)
                {
                    if (Mathf.Abs(x - brk) < 0.35f || DC(0.18f))
                    {
                        // 떨어진 판자
                        if (DC(0.3f)) m_Kit.Box(f.W(x + D(-0.3f, 0.3f), 0.03f, D(0.3f, 0.9f)), new Vector3(0.1f, 0.03f, 1f), f.R * Quaternion.Euler(0, D(-40, 40), 0), wood, Surf.Wood, 0.4f);
                        continue;
                    }
                    float h = D(0.95f, 1.12f);
                    m_Kit.Box(f.W(x, h * 0.5f, 0.11f), new Vector3(0.11f, h, 0.025f), f.R * Quaternion.Euler(0, 0, D(-3, 3)), Vary(wood, 0.06f), Surf.Wood, 0.35f);
                }
            }
            return L * 0.5f;
        }

        void BuildTrash(Vector3 p)
        {
            m_Kit.At(p);
            Color[] bags = { new Color(0.1f, 0.1f, 0.11f), new Color(0.16f, 0.22f, 0.16f), new Color(0.2f, 0.24f, 0.3f), new Color(0.4f, 0.4f, 0.38f) };
            int n = DI(3, 7);
            for (int i = 0; i < n; i++)
            {
                float a = D(0, Mathf.PI * 2f), d = D(0f, 0.75f), s = D(0.5f, 0.78f);
                var c = PickD(bags);
                m_Kit.Blob(p + new Vector3(Mathf.Cos(a) * d, s * 0.33f, Mathf.Sin(a) * d), new Vector3(s, s * D(0.7f, 0.95f), s * D(0.8f, 1f)), Quaternion.Euler(D(-10, 10), D(0, 360), 0),
                    c, Surf.Plaster, 0.25f, DI(1, 99999), 0.15f, false, c * 0.6f);
            }
            var card = new Color(0.58f, 0.45f, 0.31f);
            for (int i = DI(1, 4); i > 0; i--)
            {
                var s = new Vector3(D(0.35f, 0.6f), D(0.25f, 0.45f), D(0.35f, 0.6f));
                if (DC(0.3f)) s.y = 0.03f;
                m_Kit.Box(p + new Vector3(D(-1f, 1f), s.y * 0.5f, D(-1f, 1f)), s, Quaternion.Euler(D(-6, 6), D(0, 360), D(-6, 6)), Vary(card, 0.1f), Surf.Plaster, 0.5f);
            }
            Color[] bits = { new Color(0.7f, 0.2f, 0.15f), new Color(0.75f, 0.75f, 0.7f), new Color(0.2f, 0.4f, 0.6f), new Color(0.75f, 0.65f, 0.2f) };
            for (int i = DI(4, 9); i > 0; i--)
                m_Kit.Box(p + new Vector3(D(-1.4f, 1.4f), 0.04f, D(-1.4f, 1.4f)), new Vector3(D(0.06f, 0.2f), 0.07f, D(0.06f, 0.25f)), Quaternion.Euler(0, D(0, 360), 0), PickD(bits), Surf.Plaster, 0.2f);
        }

        static readonly Color[] s_DrumColors =
        {
            new Color(0.18f, 0.3f, 0.5f), new Color(0.55f, 0.16f, 0.12f), new Color(0.35f, 0.38f, 0.22f), new Color(0.45f, 0.28f, 0.18f), new Color(0.7f, 0.55f, 0.15f),
        };

        void Drum(Vector3 p, Color c, bool lying, float yaw)
        {
            if (lying)
            {
                var r = Quaternion.Euler(0, yaw, 90);
                var at = p + Vector3.up * 0.29f;
                m_Kit.Cyl(at, r, 0.88f, 0.29f, 0.29f, 10, c, Surf.Metal, 0.7f, c * 0.75f, true);
                m_Kit.Solid(at, new Vector3(0.88f, 0.58f, 0.58f), Quaternion.Euler(0, yaw, 0), Surf.Metal);
                return;
            }
            m_Kit.Cyl(p + Vector3.up * 0.44f, Quaternion.identity, 0.88f, 0.29f, 0.29f, 10, c, Surf.Metal, 0.7f, c * 0.7f);
            foreach (float y in new[] { 0.3f, 0.6f, 0.87f })
                m_Kit.Cyl(p + Vector3.up * y, Quaternion.identity, 0.03f, 0.305f, 0.305f, 10, c * 0.8f, Surf.Metal, 0.5f);
            m_Kit.Box(p + new Vector3(0.12f, 0.9f, 0.08f), new Vector3(0.07f, 0.03f, 0.07f), Quaternion.identity, new Color(0.25f, 0.25f, 0.25f), Surf.Metal, 0.2f);
            m_Kit.Solid(p + Vector3.up * 0.45f, new Vector3(0.58f, 0.9f, 0.58f), Quaternion.identity, Surf.Metal);
        }

        float BuildDrums(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            var f = new Fr(p, yaw);
            int n = DI(1, 5);
            var main = PickD(s_DrumColors);
            for (int i = 0; i < n; i++)
            {
                var c = DC(0.7f) ? Vary(main, 0.08f) : PickD(s_DrumColors);
                Vector3 at = f.W((i % 2) * 0.64f - 0.32f, 0, (i / 2) * 0.64f - 0.32f) + new Vector3(D(-0.04f, 0.04f), 0, D(-0.04f, 0.04f));
                if (n == 1) at = p;
                Drum(at, c, false, 0);
            }
            if (DC(0.35f)) Drum(f.W(D(-0.3f, 0.3f), 0, 1.25f), PickD(s_DrumColors), true, yaw + D(60, 120));
            return 1.2f;
        }

        void Crate(Vector3 c, float s, Quaternion r, Color wood)
        {
            m_Kit.Box(c, new Vector3(s, s, s), r, wood, Surf.Wood, 0.8f);
            var dark = wood * 0.72f;
            // 테두리 각목
            foreach (float y in new[] { -s * 0.42f, s * 0.42f })
            {
                m_Kit.Box(c + r * new Vector3(0, y, 0), new Vector3(s + 0.03f, 0.1f, s + 0.03f), r, dark, Surf.Wood, 0.6f);
            }
            m_Kit.Box(c, new Vector3(s + 0.03f, s * 0.9f, 0.1f), r * Quaternion.Euler(0, 0, 45), dark, Surf.Wood, 0.5f);
            m_Kit.Box(c, new Vector3(0.1f, s * 0.9f, s + 0.03f), r * Quaternion.Euler(45, 0, 0), dark, Surf.Wood, 0.5f);
            m_Kit.Solid(c, new Vector3(s, s, s), r, Surf.Wood);
        }

        void Pallet(Vector3 p, Quaternion r, Color wood)
        {
            for (int i = 0; i < 3; i++) m_Kit.Box(p + r * new Vector3(-0.5f + i * 0.5f, 0.05f, 0), new Vector3(0.1f, 0.1f, 1.2f), r, wood * 0.8f, Surf.Wood, 0.5f);
            for (int i = 0; i < 5; i++) m_Kit.Box(p + r * new Vector3(0, 0.12f, -0.5f + i * 0.25f), new Vector3(1.1f, 0.03f, 0.16f), r, wood, Surf.Wood, 0.5f);
        }

        float BuildCrates(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            var f = new Fr(p, yaw);
            var wood = Vary(new Color(0.6f, 0.47f, 0.32f), 0.1f);
            if (DC(0.35f))
            {
                // 팔레트 더미
                int n = DI(3, 8);
                for (int i = 0; i < n; i++) Pallet(p + Vector3.up * i * 0.15f, f.R * Quaternion.Euler(0, D(-6, 6), 0), Vary(wood, 0.08f));
                m_Kit.Solid(p + Vector3.up * n * 0.075f, new Vector3(1.15f, n * 0.15f, 1.2f), f.R, Surf.Wood);
                if (DC(0.5f)) Pallet(f.W(1.4f, 0, 0) + Vector3.up * 0.35f, f.R * Quaternion.Euler(0, 0, 75), wood);
                return 1f;
            }
            int bottom = DI(1, 4);
            float s0 = DC(0.5f) ? 0.95f : 1.1f;
            for (int i = 0; i < bottom; i++)
            {
                var c = f.W(-((bottom - 1) * 0.55f) + i * 1.12f, s0 * 0.5f, D(-0.08f, 0.08f));
                Crate(c, s0, f.R * Quaternion.Euler(0, D(-7, 7), 0), Vary(wood, 0.08f));
                if (i < bottom - 1 && DC(0.5f) || bottom == 1 && DC(0.4f))
                {
                    float s1 = s0 * D(0.75f, 0.95f);
                    Crate(c + f.R * new Vector3(bottom == 1 ? 0 : 0.56f, s0 * 0.5f + s1 * 0.5f, 0), s1, f.R * Quaternion.Euler(0, D(-15, 15), 0), Vary(wood, 0.08f));
                }
            }
            return 0.6f + bottom * 0.56f;
        }

        float BuildTires(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            // 바깥에 오래 놓여 먼지가 앉은 고무: 새까만 색이면 밤에 땅에 뚫린 구멍처럼 보인다
            Color rubber = new Color(0.19f, 0.19f, 0.2f), tread = new Color(0.25f, 0.25f, 0.26f);
            var f = new Fr(p, yaw);
            int stacks = DI(1, 4);
            for (int s = 0; s < stacks; s++)
            {
                var b = f.W(-((stacks - 1) * 0.4f) + s * 0.8f, 0, D(-0.1f, 0.1f));
                int n = DI(1, 6);
                for (int i = 0; i < n; i++)
                {
                    var c = b + new Vector3(D(-0.04f, 0.04f), 0.125f + i * 0.24f, D(-0.04f, 0.04f));
                    m_Kit.Cyl(c, Quaternion.Euler(D(-2, 2), 0, D(-2, 2)), 0.24f, 0.37f, 0.37f, 12, rubber, Surf.Metal, 0.25f, tread);
                    m_Kit.Cyl(c + Vector3.up * 0.005f, Quaternion.identity, 0.24f, 0.2f, 0.2f, 10, new Color(0.08f, 0.08f, 0.085f), Surf.Metal, 0f);
                }
                if (n * 0.24f > 0.4f) m_Kit.Solid(b + Vector3.up * n * 0.12f, new Vector3(0.74f, n * 0.24f, 0.74f), f.R);
            }
            if (DC(0.5f))
            {
                // 기대어 선 타이어
                var lean = f.R * Quaternion.Euler(70, D(-20, 20), 90);
                m_Kit.Cyl(f.W(D(-0.5f, 0.5f), 0.36f, 0.85f), lean, 0.24f, 0.37f, 0.37f, 12, rubber, Surf.Metal, 0.25f, tread, true);
            }
            return 0.5f + stacks * 0.4f;
        }

        void BuildBush(Vector3 p, float size, float yaw, float stretch = 1f)
        {
            m_Kit.At(p);
            var leaves = LeafColors(LayoutAt(p));
            var green = Vary(PickD(leaves), 0.1f);
            var f = new Fr(p, yaw);
            int n = DI(3, 6) + Mathf.RoundToInt(stretch - 1f) * 2;
            for (int i = 0; i < n; i++)
            {
                float s = size * D(0.55f, 0.85f);
                var c = f.W(D(-0.4f, 0.4f) * size * stretch, s * 0.32f, D(-0.3f, 0.3f) * size);
                var col = Vary(Color.Lerp(green, PickD(leaves), 0.25f), 0.08f);
                m_Kit.Blob(c, new Vector3(s, s * D(0.6f, 0.8f), s), Quaternion.Euler(0, D(0, 360), 0), col, Surf.Leaf, 0.7f, DI(1, 99999), 0.25f, false, Color.Lerp(col, Color.black, 0.5f));
            }
        }

        void BuildLog(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            float len = D(2.4f, 4.2f), r = D(0.22f, 0.34f);
            var rot = Quaternion.Euler(0, yaw, 90);
            var c = p + Vector3.up * r * 0.9f;
            var bark = Vary(Bark, 0.12f);
            m_Kit.Cyl(c, rot, len, r, r * 0.85f, 8, bark, Surf.Bark, 1f, EndGrain, true);
            if (DC(0.6f)) m_Kit.Cyl(c + Quaternion.Euler(0, yaw, 0) * new Vector3(D(-0.6f, 0.6f), r * 0.6f, 0) + Vector3.up * 0.2f, Quaternion.Euler(D(-30, 30), yaw, 0), 0.6f, 0.06f, 0.03f, 5, bark, Surf.Bark);
            m_Kit.Solid(c, new Vector3(len, r * 1.8f, r * 1.8f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 0), Surf.Wood);
        }

        void BuildStump(Vector3 p)
        {
            m_Kit.At(p);
            float r = D(0.28f, 0.42f), h = D(0.3f, 0.55f);
            m_Kit.Cyl(p + Vector3.up * h * 0.5f, Quaternion.Euler(D(-4, 4), D(0, 360), D(-4, 4)), h, r * 1.15f, r, 8, Vary(Bark, 0.12f), Surf.Bark, 1f, EndGrain);
            m_Kit.Solid(p + Vector3.up * h * 0.5f, new Vector3(r * 1.8f, h, r * 1.8f), Quaternion.identity, Surf.Wood);
        }

        float BuildFirewood(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            var f = new Fr(p, yaw);
            int rows = DI(2, 5);
            float w = 1.6f;
            for (int row = 0; row < rows; row++)
                // 끝을 딱 떨어지는 값(0.7)으로 재면 소수점 끝자리에 따라 통나무 수가 달라지고, 그 뒤 난수가 밀려 소품이 모두 달라진다
                for (float x = -w * 0.5f + 0.13f + (row % 2) * 0.12f; x < w * 0.5f - 0.05f; x += 0.25f)
                    m_Kit.Cyl(f.W(x, 0.13f + row * 0.22f, D(-0.03f, 0.03f)), f.R * Quaternion.Euler(90, 0, 0), 0.6f, 0.12f, 0.12f, 6, Vary(Bark, 0.15f), Surf.Bark, 1f, EndGrain, true);
            m_Kit.Solid(f.W(0, rows * 0.11f, 0), new Vector3(w, rows * 0.22f, 0.6f), f.R, Surf.Wood);
            return 0.9f;
        }

        void BuildRubble(Vector3 p)
        {
            m_Kit.At(p);
            var con = m_Look.Concrete;
            for (int i = DI(5, 10); i > 0; i--)
            {
                float s = D(0.18f, 0.6f), a = D(0, Mathf.PI * 2f), d = D(0, 0.9f);
                m_Kit.Blob(p + new Vector3(Mathf.Cos(a) * d, s * 0.25f, Mathf.Sin(a) * d), new Vector3(s * D(1f, 1.6f), s * 0.7f, s), Quaternion.Euler(0, D(0, 360), 0),
                    Vary(con, 0.12f), Surf.Concrete, 0.8f, DI(1, 99999), 0.35f, true, con * 0.7f);
            }
            for (int i = DI(2, 6); i > 0; i--)
                m_Kit.Box(p + new Vector3(D(-1f, 1f), 0.05f, D(-1f, 1f)), new Vector3(0.22f, 0.07f, 0.1f), Quaternion.Euler(0, D(0, 360), D(-20, 20)), Vary(new Color(0.6f, 0.34f, 0.27f), 0.1f), Surf.Brick, 0.3f);
            for (int i = DI(1, 4); i > 0; i--)
                m_Kit.Box(p + new Vector3(D(-0.5f, 0.5f), 0.4f, D(-0.5f, 0.5f)), new Vector3(0.025f, 0.9f, 0.025f), Quaternion.Euler(D(-40, 40), D(0, 360), D(-40, 40)), new Color(0.38f, 0.24f, 0.16f), Surf.Metal, 0.2f);
        }

        float BuildBin(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            var f = new Fr(p, yaw);
            var c = PickD(new[] { new Color(0.25f, 0.42f, 0.28f), new Color(0.35f, 0.37f, 0.4f), new Color(0.22f, 0.32f, 0.5f) });
            int n = DI(1, 3);
            for (int i = 0; i < n; i++)
            {
                var b = f.W(-((n - 1) * 0.36f) + i * 0.72f, 0, 0);
                m_Kit.Box(b + Vector3.up * 0.45f, new Vector3(0.62f, 0.9f, 0.68f), f.R, c, Surf.Plaster, 0.3f);
                m_Kit.Box(b + Vector3.up * 0.93f + f.R * new Vector3(0, 0, DC(0.3f) ? -0.12f : 0), new Vector3(0.66f, 0.06f, 0.74f), f.R * Quaternion.Euler(DC(0.3f) ? -25 : 0, 0, 0), c * 0.8f, Surf.Plaster, 0.3f);
                m_Kit.Solid(b + Vector3.up * 0.45f, new Vector3(0.62f, 0.9f, 0.68f), f.R);
            }
            return 0.4f + n * 0.36f;
        }

        /// <summary>컨테이너 옆 화물: 비닐로 싼 짐을 얹은 팔레트, 자루.</summary>
        float BuildCargo(Vector3 p, float yaw)
        {
            m_Kit.At(p);
            var f = new Fr(p, yaw);
            int n = DI(1, 3);
            for (int i = 0; i < n; i++)
            {
                var b = f.W(-((n - 1) * 0.65f) + i * 1.3f, 0, 0);
                var r = f.R * Quaternion.Euler(0, D(-6, 6), 0);
                Pallet(b, r, new Color(0.62f, 0.5f, 0.35f));
                if (DC(0.6f))
                {
                    float h = D(0.6f, 1.1f);
                    var wrap = PickD(new[] { new Color(0.82f, 0.84f, 0.86f), new Color(0.3f, 0.45f, 0.6f), new Color(0.62f, 0.5f, 0.35f) });
                    m_Kit.Box(b + Vector3.up * (0.14f + h * 0.5f), new Vector3(1.05f, h, 1.15f), r, wrap, Surf.Plaster, 0.35f);
                    m_Kit.Box(b + Vector3.up * (0.14f + h * 0.5f), new Vector3(1.08f, h + 0.02f, 0.06f), r, new Color(0.2f, 0.2f, 0.22f), Surf.Metal, 0.2f);
                    m_Kit.Solid(b + Vector3.up * (0.07f + h * 0.5f), new Vector3(1.1f, h + 0.14f, 1.2f), r);
                }
                else
                {
                    // 자루
                    var sack = new Color(0.68f, 0.6f, 0.45f);
                    for (int k = 0; k < 4; k++)
                        m_Kit.Blob(b + r * new Vector3(k % 2 == 0 ? -0.27f : 0.27f, 0.3f + (k / 2) * 0.24f, k / 2 == 0 ? 0f : D(-0.1f, 0.1f)), new Vector3(0.5f, 0.28f, 0.9f), r, Vary(sack, 0.06f), Surf.Plaster, 0.6f, DI(1, 99999), 0.1f, false, sack * 0.7f);
                    m_Kit.Solid(b + Vector3.up * 0.4f, new Vector3(1.1f, 0.8f, 1.2f), r);
                }
            }
            return 0.7f + n * 0.65f;
        }

        /// <summary>문에서 1.6m 안의 자리인지 (디딤돌과 문틈). 문을 4m 칸에 한 번 나눠 담아 본다.</summary>
        bool OnDoorstep(Vector3 p)
        {
            if (m_StepCells == null)
            {
                m_StepCells = new Dictionary<long, List<Vector3>>();
                foreach (var d in m_Doors)
                    for (int cx = BitCell(d.x - 1.6f); cx <= BitCell(d.x + 1.6f); cx++)
                        for (int cz = BitCell(d.z - 1.6f); cz <= BitCell(d.z + 1.6f); cz++)
                        {
                            if (!m_StepCells.TryGetValue(BitKey(cx, cz), out var l)) m_StepCells[BitKey(cx, cz)] = l = new List<Vector3>();
                            l.Add(d);
                        }
            }
            if (m_StepCells.TryGetValue(BitKey(BitCell(p.x), BitCell(p.z)), out var near))
                foreach (var d in near) if ((d.x - p.x) * (d.x - p.x) + (d.z - p.z) * (d.z - p.z) < 1.6f * 1.6f) return true;
            return false;
        }

        Dictionary<long, List<Vector3>> m_StepCells;

        void BuildTuft(Vector3 p, Color baseCol, bool flowers)
        {
            // 문 앞 디딤돌 위에는 그리지 않는다. 난수는 그대로 뽑아 뒤의 것이 밀리지 않게 한다
            bool hide = OnDoorstep(p);
            m_Kit.At(p);
            m_Kit.Shadow = false;
            int n = DI(5, 9);
            var tip = Color.Lerp(baseCol * 1.35f, new Color(0.75f, 0.7f, 0.42f), D(0f, 0.45f));
            float hMax = D(0.35f, 0.75f);
            for (int i = 0; i < n; i++)
            {
                float a = D(0, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var root = p + dir * D(0f, 0.12f);
                var tp = root + dir * D(0.06f, 0.2f) + Vector3.up * hMax * D(0.6f, 1f);
                var side = new Vector3(-dir.z, 0, dir.x) * 0.05f;
                if (!hide) m_Kit.Blade(root, tp, side, baseCol * 0.7f, tip, Surf.Grass, 0.3f);
            }
            if (flowers && DC(0.35f))
            {
                var fc = PickD(new[] { new Color(0.95f, 0.93f, 0.85f), new Color(0.95f, 0.82f, 0.25f), new Color(0.85f, 0.5f, 0.6f) });
                for (int i = DI(1, 4); i > 0; i--)
                {
                    var at = p + new Vector3(D(-0.15f, 0.15f), hMax * D(0.7f, 1f), D(-0.15f, 0.15f));
                    var turn = Quaternion.Euler(0, D(0, 90), 0);
                    if (!hide) m_Kit.Box(at, new Vector3(0.07f, 0.04f, 0.07f), turn, fc, Surf.Plaster, 0f);
                }
            }
            m_Kit.Shadow = true;
        }

        // ── 배치 ─────────────────────────────

        /// <summary>Field: 빈 풀밭, Wall: 벽·컨테이너 옆, Line: 길가 기둥 (길 가장자리에 붙어도 된다).</summary>
        enum Spot { Field, Wall, Line }

        static bool InBox(Vector3 p, Vector4 box, Vector2 half, float r)
        {
            var q = Quaternion.Euler(0, -box.w, 0) * new Vector3(p.x - box.x, 0, p.z - box.z);
            return Mathf.Abs(q.x) < half.x + r && Mathf.Abs(q.z) < half.y + r;
        }

        bool OnRoad(Vector3 p, float r)
        {
            if (Map.Layout == MapLayout.Factory && Map.Plan == null)
                foreach (float c in new[] { -23f, 23f })
                    if (Mathf.Abs(p.x - c) < 4f + r || Mathf.Abs(p.z - c) < 4f + r) return true;
            if (Map.Plan != null)
            {
                if (Map.Plan.OnRoad(p.x, p.z, r)) return true;
                if (Map.Plan.InWater(p.x, p.z, r) || Map.Plan.OnIce(p.x, p.z, r)) return true;
                if (Map.Plan.OnRail(p.x, p.z, r)) return true;
                if (Map.Plan.OnPath(p.x, p.z, r - 0.15f)) return true;
                // 경기장·착륙장처럼 비워 둔 자리에는 덤불도 없다
                if (Map.Plan.OnKeep(p.x, p.z, r - 0.5f)) return true;
            }
            if (!float.IsNaN(m_PathX) && (Mathf.Abs(p.x - m_PathX) < 2.5f + r || Mathf.Abs(p.z - m_PathZ) < 2.5f + r)) return true;
            return false;
        }

        bool OnPaving(Vector3 p) => Map.Plan != null && Map.Plan.OnPaved(p.x, p.z, 0f);

        bool InBuilding(Vector3 p, float r)
        {
            if (Map.Plan != null) { if (Map.Plan.Indoors(p.x, p.z, r)) return true; }
            else foreach (var b in m_Buildings)
                if (Mathf.Abs(p.x - b.x) < b.z * 0.5f + r && Mathf.Abs(p.z - b.y) < b.w * 0.5f + r) return true;
            foreach (var c in m_Containers)
                if (InBox(p, c, new Vector2(1.25f, 3f), r)) return true;
            return false;
        }

        /// <summary>반지름 r 인 소품을 p 에 놓아도 되는지 (길·문·탈출 지점·상자·다른 소품을 막지 않는지).</summary>
        bool Clear(Vector3 p, float r, Spot spot) => m_Tape.Next(p, () => ClearNow(p, r, spot));

        /// <summary>빌드할 때 적어 둔 자리 판정. 구운 길과 같은 자리에 소품이 놓이게 한다.</summary>
        SpotTape m_Tape = new SpotTape(null);

        bool ClearNow(Vector3 p, float r, Spot spot)
        {
            float lim = HalfSize - 1f - r;
            if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.z) > lim) return false;
            // 이미 놓인 벽·차·나무·상자 등의 충돌체와 겹치지 않게
            if (Physics.CheckBox(new Vector3(p.x, 0.75f, p.z), new Vector3(r, 0.6f, r), Quaternion.identity, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return false;
            if (spot != Spot.Line && OnRoad(p, r)) return false;
            if (InBuilding(p, r + 0.2f)) return false;
            return !m_Spots.Touches(this, p, r);
        }

        /// <summary>문·비워 둘 자리·놓은 소품을 12m 칸에 나눠 담아, 가까운 것만 본다 (큰 지도에서 소품마다 전부 훑지 않게).</summary>
        sealed class SpotGrid
        {
            const float Cell = 12f;
            readonly Dictionary<long, List<Vector3>> m_Cells = new Dictionary<long, List<Vector3>>();
            int m_Doors, m_Keep, m_Props;

            static int C(float v) => Mathf.FloorToInt(v / Cell);

            void Add(float x, float z, float r)
            {
                for (int cx = C(x - r); cx <= C(x + r); cx++)
                    for (int cz = C(z - r); cz <= C(z + r); cz++)
                    {
                        long key = ((long)cx << 32) ^ (uint)cz;
                        if (!m_Cells.TryGetValue(key, out var l)) m_Cells[key] = l = new List<Vector3>();
                        l.Add(new Vector3(x, z, r));
                    }
            }

            /// <summary>반지름 r 인 소품이 닿는 자리가 있는지. 세 목록에 새로 더해진 것을 먼저 담는다.</summary>
            public bool Touches(RaidWorld w, Vector3 p, float r)
            {
                for (; m_Doors < w.m_Doors.Count; m_Doors++) Add(w.m_Doors[m_Doors].x, w.m_Doors[m_Doors].z, 2.8f);
                for (; m_Keep < w.m_Keep.Count; m_Keep++) Add(w.m_Keep[m_Keep].x, w.m_Keep[m_Keep].y, w.m_Keep[m_Keep].z);
                for (; m_Props < w.m_Props.Count; m_Props++) Add(w.m_Props[m_Props].x, w.m_Props[m_Props].y, w.m_Props[m_Props].z + 0.6f);
                for (int cx = C(p.x - r); cx <= C(p.x + r); cx++)
                    for (int cz = C(p.z - r); cz <= C(p.z + r); cz++)
                    {
                        if (!m_Cells.TryGetValue(((long)cx << 32) ^ (uint)cz, out var l)) continue;
                        foreach (var s in l)
                            if ((p.x - s.x) * (p.x - s.x) + (p.z - s.y) * (p.z - s.y) < (r + s.z) * (r + s.z)) return true;
                    }
                return false;
            }
        }

        readonly SpotGrid m_Spots = new SpotGrid();

        void Placed(Vector3 p, float r) => m_Props.Add(new Vector3(p.x, p.z, r));

        /// <summary>등이 달린 이정표인지. BuildMolded 의 갈래(v) 계산과 같아야 한다.</summary>
        static bool SignLit(PlanItem i) => Mathf.Abs(Mathf.RoundToInt(i.X * 7f) * 31 + Mathf.RoundToInt(i.Z * 7f) * 17) % 4 == 1;

        /// <summary>밤에 켜지는 돌등과 모닥불 (불 자리, w 는 빛 웅덩이의 반지름. 모닥불은 음수). 넷에 하나는 꺼져 있다.</summary>
        List<Vector4> SmallFires()
        {
            var l = new List<Vector4>();
            if (Map.Plan == null) return l;
            foreach (var i in Map.Plan.Items)
            {
                bool fire = i.Kind == PlanProp.Campfire;
                int spot = Mathf.Abs(Mathf.RoundToInt(i.X * 5f) * 7 + Mathf.RoundToInt(i.Z * 5f) * 13);
                // 이정표는 넷에 하나만 등이 달렸다 (등 모양은 Shape 가 같은 갈래로 그린다)
                if (i.Kind == PlanProp.TrailSign && SignLit(i)) { l.Add(new Vector4(i.X, 1.25f, i.Z, 2.6f)); continue; }
                // 지하철 입구의 둥근 등(앞은 -z 쪽), 곡마단 천막 안, 회전목마 지붕 밑
                if (i.Kind == PlanProp.SubwayStairs) { float r = i.Yaw * Mathf.Deg2Rad; l.Add(new Vector4(i.X - Mathf.Sin(r) * 3.4f, 2.6f, i.Z - Mathf.Cos(r) * 3.4f, 4f)); continue; }
                if (i.Kind == PlanProp.BigTop) { l.Add(new Vector4(i.X, 2.8f, i.Z, 7f)); continue; }
                if (i.Kind == PlanProp.Gazebo) { l.Add(new Vector4(i.X, 2.6f, i.Z, 4.4f)); continue; }   // 정자 지붕 밑
                if (i.Kind == PlanProp.Carousel) { l.Add(new Vector4(i.X, 3.2f, i.Z, 5f)); continue; }
                if (!fire && i.Kind != PlanProp.StoneLantern) continue;
                // 꺼진 것은 자리로 정한다: 같은 지도에서는 늘 같은 등이 켜진다
                if (spot % 4 == 0) continue;
                l.Add(new Vector4(i.X, fire ? 0.3f : 1.2f, i.Z, fire ? -4.8f : 3.2f));
            }
            return l;
        }

        /// <summary>지도 생성 끝에 소품을 깔고 그물을 굽는다. 겉모습 난수만 쓰므로 지도 배치는 바뀌지 않는다.</summary>
        IEnumerable<float> PlaceProps(Vector3 spawn)
        {
            Step("거리를 꾸미는 중");
            // 고정 지도의 상자는 판마다 나왔다 안 나왔다 하므로 자리 검사에서 뺀다. 넣으면 넓은 소품의 검사 모서리에 걸려
            // 소품 자리가 판마다 달라지고 미리 지은 길과 어긋난다 (상자 자리는 아래 '비워 둘 자리'가 지킨다)
            var crates = new List<Collider>();
            if (Map.Plan != null)
                foreach (var lc in GetComponentsInChildren<LootContainer>())
                    crates.AddRange(lc.GetComponentsInChildren<Collider>());
            foreach (var c in crates) c.enabled = false;
            Physics.SyncTransforms();
            // 비워 둘 자리
            // 고정 지도는 상자가 안 나온 자리와 다른 출발점까지 비워, 소품이 늘 같은 자리에 놓이게 한다
            if (Map.Plan != null) KeepPlanSpots(Map.Plan);
            else foreach (var lc in LootContainer.All)
                if (lc != null && lc.transform.IsChildOf(transform)) m_Keep.Add(new Vector3(lc.transform.position.x, lc.transform.position.z, 1.4f));
            foreach (var e in Extractions) m_Keep.Add(new Vector3(e.transform.position.x, e.transform.position.z, e.Radius + 1.5f));
            m_Keep.Add(new Vector3(spawn.x, spawn.z, 4f));
            foreach (var s in m_EnemySpots) m_Keep.Add(new Vector3(s.x, s.z, 1.2f));
            foreach (var s in m_EliteSpots) m_Keep.Add(new Vector3(s.x, s.z, 1.2f));

            Reseed(1);
            PlaceStreet();
            yield return 0.05f;
            PlaceAlongWalls();
            yield return 0.15f;
            PlaceCargo();
            PlaceField();
            yield return 0.25f;
            Step("풀을 심는 중");
            foreach (float k in PlaceMeadow()) yield return Mathf.Lerp(0.25f, 0.55f, k);
            foreach (float k in PlaceTufts()) yield return Mathf.Lerp(0.55f, 0.8f, k);
            foreach (var c in crates) c.enabled = true;
            Step("모양을 다듬는 중");
            foreach (float k in m_Kit.BakeSteps(m_Meshes)) yield return Mathf.Lerp(0.8f, 0.92f, k);
            foreach (float k in PlaceClutter(Map.Plan)) yield return Mathf.Lerp(0.92f, 1f, k);
            StreetLights.Create(transform, m_LampHeads, m_RoomLamps, SmallFires()).Wash(Map.Plan, HalfSize * 2f + 20f, Snowy, Darkness);
        }

        /// <summary>길가: 가로등과 전봇대·전선.</summary>
        void PlaceStreet()
        {
            if (Map.Plan != null) { PlacePlanLamps(Map.Plan); return; }
            switch (Map.Layout)
            {
                case MapLayout.Factory:
                    // 가로 도로에는 가로등, 세로 도로를 따라 전봇대
                    foreach (float c in new[] { -23f, 23f })
                    {
                        int side = 1;
                        for (float t = -66f; t <= 66f; t += 17f, side = -side)
                        {
                            if (Mathf.Abs(Mathf.Abs(t) - 23f) < 7f) continue;
                            var p = new Vector3(t, 0, c + side * 4.8f);
                            if (Clear(p, 0.4f, Spot.Line)) BuildLamp(p, side > 0 ? 180f : 0f);
                        }
                    }
                    PoleLine(new Vector3(23f + 5.3f, 0, -70f), Vector3.forward, 140f, 16f);
                    if (DC(0.6f)) PoleLine(new Vector3(-23f - 5.3f, 0, -70f), Vector3.forward, 140f, 16f);
                    break;
                case MapLayout.Residential:
                    foreach (float c in new[] { -42f, -14f, 14f, 42f })
                    {
                        int side = 1;
                        for (float t = -63f; t <= 63f; t += 14f, side = -side)
                        {
                            var p = new Vector3(c + side * 2.2f, 0, t);
                            if (Clear(p, 0.4f, Spot.Line)) BuildLamp(p, side > 0 ? -90f : 90f);
                        }
                    }
                    foreach (float c in new[] { -14f, 42f })
                        PoleLine(new Vector3(-70f, 0, c + 2.4f), Vector3.right, 140f, 14f);
                    break;
                case MapLayout.Port:
                    foreach (float x in new[] { -47.5f, -28.5f, -9.5f, 9.5f, 28.5f, 47.5f })
                        foreach (float z in new[] { -47.5f, -28.5f, -9.5f, 9.5f, 28.5f, 47.5f })
                        {
                            if (!DC(0.45f)) continue;
                            var p = new Vector3(x + D(-1f, 1f), 0, z + D(-1f, 1f));
                            if (Clear(p, 0.6f, Spot.Line)) BuildMastLight(p, D(0, 360));
                        }
                    break;
                case MapLayout.Woods:
                    PoleLine(new Vector3(m_PathX + 3.4f, 0, -70f), Vector3.forward, 140f, 18f);
                    break;
            }
        }

        void PoleLine(Vector3 start, Vector3 dir, float length, float step)
        {
            Vector3[] prev = null;
            Vector3 prevP = Vector3.zero;
            for (float t = 0; t <= length; t += step)
            {
                var p = start + dir * t;
                Vector3[] pts = null;
                for (int k = 0; k < 3 && pts == null; k++)
                {
                    var q = p + dir * (k == 0 ? 0f : k == 1 ? 2.5f : -2.5f);
                    if (Clear(q, 0.4f, Spot.Line)) { pts = BuildPole(q, dir); p = q; }
                }
                if (pts != null && prev != null && Vector3.Distance(prevP, p) < step * 2.2f)
                    for (int i = 0; i < 3; i++) Wire(prev[i], pts[i]);
                if (pts != null) { prev = pts; prevP = p; }
                else if (prev != null && Vector3.Distance(prevP, p) > step * 1.2f) prev = null;
            }
        }

        /// <summary>
        /// 고정 지도의 겉모습 난수를 소품마다 새로 시작한다. 어느 한 곳에서 난수를 쓴 횟수가 기계마다 달라도 (실수 끝자리로 갈리는 반복)
        /// 뒤따르는 소품의 자리가 밀리지 않아, 빌드할 때 미리 지은 길과 어긋나지 않는다.
        /// </summary>
        void Reseed(int k)
        {
            if (Map.Plan == null) return;
            unchecked
            {
                uint h = (uint)(Map.Plan.LookSeed * 7919 + k) * 2654435761u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                m_Deco = new System.Random((int)(h >> 1));
            }
        }

        delegate float PropMaker(Vector3 p, float yaw);

        /// <summary>건물 벽 옆: 문은 비우고 벽에 붙여 소품을 둔다.</summary>
        void PlaceAlongWalls()
        {
            int at = 0;
            foreach (var b in m_Buildings)
            {
                var c = new Vector3(b.x, 0, b.y);
                float w = b.z, d = b.w;
                for (int side = 0; side < 4; side++)
                {
                    Reseed(1000 + at++ * 8);
                    int n = DI(1, 4);
                    var nrm = side == 0 ? Vector3.back : side == 1 ? Vector3.right : side == 2 ? Vector3.forward : Vector3.left;
                    var along = new Vector3(nrm.z, 0, -nrm.x);
                    float half = side % 2 == 0 ? w * 0.5f : d * 0.5f;
                    float depth = side % 2 == 0 ? d * 0.5f : w * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        Reseed(1000 + at * 8 - 7 + i);
                        float t = D(-half + 1f, half - 1f);
                        float yaw = Mathf.Atan2(nrm.x, nrm.z) * Mathf.Rad2Deg;
                        WallProp(c + nrm * depth + along * t, nrm, yaw);
                    }
                }
            }
        }

        void WallProp(Vector3 wallPt, Vector3 nrm, float yaw)
        {
            float roll = D(0, 1);
            PropMaker make;
            float r;
            switch (LayoutAt(wallPt))
            {
                case MapLayout.Resort:
                    if (roll < 0.65f) { make = (q, y) => { BuildBush(q, D(0.8f, 1.2f), y, 2f); return 1.2f; }; r = 1.1f; }
                    else if (roll < 0.85f) { make = BuildBin; r = 0.8f; }
                    else { make = BuildCrates; r = 1f; }
                    break;
                case MapLayout.Downtown:
                    if (roll < 0.4f) { make = BuildBin; r = 0.8f; }
                    else if (roll < 0.7f) { make = (q, y) => { BuildTrash(q); return 1.2f; }; r = 1.1f; }
                    else if (roll < 0.85f) { make = BuildCrates; r = 1f; }
                    else { make = (q, y) => { BuildRubble(q); return 1f; }; r = 1f; }
                    break;
                case MapLayout.Residential:
                    if (roll < 0.4f) { make = (q, y) => { BuildBush(q, D(0.8f, 1.1f), y, 2f); return 1.2f; }; r = 1.1f; }
                    else if (roll < 0.62f) { make = BuildBin; r = 0.8f; }
                    else if (roll < 0.78f) { make = (q, y) => { BuildTrash(q); return 1.2f; }; r = 1.1f; }
                    else if (roll < 0.9f) { make = BuildTires; r = 0.9f; }
                    else { make = BuildCrates; r = 1f; }
                    break;
                case MapLayout.Port:
                    if (roll < 0.3f) { make = BuildDrums; r = 0.9f; }
                    else if (roll < 0.6f) { make = BuildCrates; r = 1f; }
                    else if (roll < 0.8f) { make = BuildCargo; r = 1f; }
                    else { make = BuildTires; r = 0.9f; }
                    break;
                case MapLayout.Woods:
                    if (roll < 0.35f) { make = BuildFirewood; r = 0.9f; }
                    else if (roll < 0.55f) { make = BuildCrates; r = 1f; }
                    else if (roll < 0.75f) { make = BuildDrums; r = 0.9f; }
                    else { make = (q, y) => { BuildBush(q, D(0.9f, 1.3f), y, 1.4f); return 1.1f; }; r = 1.1f; }
                    break;
                default:
                    if (roll < 0.25f) { make = BuildDrums; r = 0.9f; }
                    else if (roll < 0.5f) { make = BuildCrates; r = 1f; }
                    else if (roll < 0.65f) { make = (q, y) => { BuildTrash(q); return 1.2f; }; r = 1.1f; }
                    else if (roll < 0.78f) { make = BuildTires; r = 0.9f; }
                    else { make = (q, y) => { BuildRubble(q); return 1f; }; r = 1f; }
                    break;
            }
            var p = wallPt + nrm * (Mathf.Min(r, 0.8f) + 0.35f);
            if (!Clear(p, r * 0.8f, Spot.Wall)) return;
            float got = make(p, yaw);
            Placed(p, Mathf.Max(got, r) * 0.8f);
        }

        /// <summary>컨테이너 둘레의 화물·드럼통·상자.</summary>
        void PlaceCargo()
        {
            int at = 0;
            foreach (var c in m_Containers)
            {
                Reseed(20000 + at++);
                if (!DC(0.5f)) continue;
                var rot = Quaternion.Euler(0, c.w, 0);
                for (int tries = 0; tries < 3; tries++)
                {
                    bool end = DC(0.5f);
                    float sgn = DC(0.5f) ? 1f : -1f;
                    var local = end ? new Vector3(D(-0.6f, 0.6f), 0, sgn * 4.3f) : new Vector3(sgn * 2.4f, 0, D(-2f, 2f));
                    var p = new Vector3(c.x, 0, c.z) + rot * local;
                    if (!Clear(p, 0.9f, Spot.Wall)) continue;
                    float roll = D(0, 1);
                    // 짐 줄이 컨테이너 면을 따라가도록
                    float yaw = c.w + (end ? 0f : 90f);
                    float got = roll < 0.45f ? BuildCargo(p, yaw) : roll < 0.75f ? BuildDrums(p, yaw) : BuildCrates(p, yaw);
                    Placed(p, Mathf.Max(0.9f, got * 0.8f));
                    break;
                }
            }
        }

        /// <summary>빈 풀밭에 지도 종류별 소품 묶음.</summary>
        void PlaceField()
        {
            int count = Map.Layout == MapLayout.Woods ? 120 : Map.Layout == MapLayout.Port ? 110 : Map.Layout == MapLayout.Residential ? 110 : 120;
            // 넓이만큼 다 늘리면 그물이 너무 커지므로 밀도를 절반쯤으로 낮춘다
            if (HalfSize > 100f) count = (int)(count * HalfSize * HalfSize / (75f * 75f) * 0.5f);
            for (int i = count * 3; i > 0 && count > 0; i--)
            {
                Reseed(40000 + i);
                var p = new Vector3(D(-HalfSize + 3, HalfSize - 3), 0, D(-HalfSize + 3, HalfSize - 3));
                float roll = D(0, 1), yaw = D(0, 360);
                float r;
                System.Action<Vector3> make;
                switch (LayoutAt(p))
                {
                    case MapLayout.Resort:
                        if (roll < 0.62f) { r = 1f; make = q => BuildBush(q, D(0.9f, 1.6f), yaw); }
                        else if (roll < 0.74f) { r = 2.2f; make = q => BuildLog(q, yaw); }
                        else if (roll < 0.9f) { r = 1.2f; make = q => BuildRubbleRocks(q); }
                        else { r = 1.3f; make = BuildTrash; }
                        // 연구소 마당처럼 포장된 곳에는 통나무·덤불 대신 짐과 드럼통
                        if (OnPaving(p))
                        {
                            if (roll < 0.35f) { r = 1.2f; make = q => BuildCrates(q, yaw); }
                            else if (roll < 0.6f) { r = 1f; make = q => BuildDrums(q, yaw); }
                            else if (roll < 0.8f) { r = 1.4f; make = q => BuildCargo(q, yaw); }
                            else { r = 1.3f; make = BuildTrash; }
                        }
                        break;
                    case MapLayout.Downtown:
                        // 공원 잔디에는 덤불과 바위, 드물게 버려진 것
                        if (!OnPaving(p))
                        {
                            if (roll < 0.7f) { r = 1f; make = q => BuildBush(q, D(0.9f, 1.7f), yaw); }
                            else if (roll < 0.9f) { r = 1.2f; make = q => BuildRubbleRocks(q); }
                            else { r = 1.3f; make = BuildTrash; }
                            break;
                        }
                        if (roll < 0.2f) { r = 1f; make = q => BuildBush(q, D(0.9f, 1.6f), yaw); }
                        else if (roll < 0.62f) { r = 1.3f; make = BuildTrash; }
                        else if (roll < 0.78f) { r = 1.1f; make = BuildRubble; }
                        else if (roll < 0.9f) { r = 1.2f; make = q => BuildCrates(q, yaw); }
                        else { r = 1.1f; make = q => BuildTires(q, yaw); }
                        break;
                    case MapLayout.Residential:
                        if (roll < 0.36f) { r = 1f; make = q => BuildBush(q, D(0.9f, 1.6f), yaw); }
                        else if (roll < 0.58f) { r = 2.3f; make = q => BuildFence(q, yaw); }
                        else if (roll < 0.72f) { r = 1.3f; make = BuildTrash; }
                        else if (roll < 0.8f) { r = 1f; make = q => BuildDrums(q, yaw); }
                        else if (roll < 0.88f) { r = 1.1f; make = q => BuildTires(q, yaw); }
                        else { r = 1.2f; make = q => BuildCrates(q, yaw); }
                        break;
                    case MapLayout.Port:
                        if (roll < 0.28f) { r = 1f; make = q => BuildDrums(q, yaw); }
                        else if (roll < 0.52f) { r = 1.2f; make = q => BuildCrates(q, yaw); }
                        else if (roll < 0.68f) { r = 1.4f; make = q => BuildCargo(q, yaw); }
                        else if (roll < 0.8f) { r = 1.1f; make = q => BuildTires(q, yaw); }
                        else if (roll < 0.9f) { r = 1.3f; make = BuildTrash; }
                        else { r = 2.3f; make = q => BuildFence(q, yaw); }
                        break;
                    case MapLayout.Woods:
                        if (roll < 0.45f) { r = 1f; make = q => BuildBush(q, D(1f, 1.8f), yaw); }
                        else if (roll < 0.65f) { r = 2.2f; make = q => BuildLog(q, yaw); }
                        else if (roll < 0.8f) { r = 0.5f; make = BuildStump; }
                        else if (roll < 0.9f) { r = 1.2f; make = q => BuildRubbleRocks(q); }
                        else if (roll < 0.95f) { r = 2.3f; make = q => BuildFence(q, yaw); }
                        else { r = 1.2f; make = q => BuildCrates(q, yaw); }
                        break;
                    default:
                        if (roll < 0.17f) { r = 1f; make = q => BuildDrums(q, yaw); }
                        else if (roll < 0.33f) { r = 1.2f; make = q => BuildCrates(q, yaw); }
                        else if (roll < 0.45f) { r = 1.1f; make = q => BuildTires(q, yaw); }
                        else if (roll < 0.57f) { r = 1.3f; make = BuildTrash; }
                        else if (roll < 0.69f) { r = 1.1f; make = BuildRubble; }
                        else if (roll < 0.82f) { r = 2.3f; make = q => BuildFence(q, yaw); }
                        else { r = 1f; make = q => BuildBush(q, D(0.9f, 1.5f), yaw); }
                        break;
                }
                if (!Clear(p, r, Spot.Field)) continue;
                make(p);
                Placed(p, r);
                if (--count <= 0) break;
            }
        }

        /// <summary>
        /// 공장 지대의 넓은 풀밭 가운데: 흙이 드러난 자국, 키 큰 풀 무더기, 덤불, 작은 잔해를 모아 둔다.
        /// 충돌체가 없는 것만 놓아 길찾기 그물과 지도 배치는 그대로다 (겉모습 난수만 쓴다).
        /// </summary>
        IEnumerable<float> PlaceMeadow()
        {
            // 넓은 지도는 성기게 놓는다 (칸마다 풀 포기가 십여 개라 그물이 커진다)
            float gap = HalfSize > 100f ? 17f : 8f;
            int at = 0;
            for (float x = -HalfSize + 6f; x <= HalfSize - 6f; x += gap)
            {
                yield return Mathf.InverseLerp(-HalfSize, HalfSize, x);
                for (float z = -HalfSize + 6f; z <= HalfSize - 6f; z += gap)
                {
                    Reseed(80000 + at++);
                    var p = new Vector3(x + D(-3f, 3f), 0, z + D(-3f, 3f));
                    var layout = LayoutAt(p);
                    if (HalfSize > 100f && OnPaving(p)) continue;
                    if (layout == MapLayout.Port || layout == MapLayout.Woods || layout == MapLayout.Snow || (HalfSize <= 100f && layout != MapLayout.Factory)) continue;
                    // 둘레 3.5m 가 다 빈 넓은 자리만 (길·문·탈출 지점·상자·다른 소품에서 떨어진 곳)
                    if (!Clear(p, 3f, Spot.Field) || !DC(0.8f)) continue;
                    BuildMeadowPatch(p);
                    Placed(p, 2.2f);
                }
            }
        }

        void BuildMeadowPatch(Vector3 p)
        {
            m_Kit.At(p);
            float yaw = D(0, 360);
            var f = new Fr(p, yaw);
            float roll = D(0, 1);
            // 흙이 드러난 자국 (낮고 넓적한 덩어리 몇 개를 겹쳐 가장자리가 들쭉날쭉하게)
            if (roll < 0.55f)
            {
                m_Kit.Shadow = false;
                var dirt = Vary(Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.4f), 0.08f);
                for (int i = DI(2, 5); i > 0; i--)
                {
                    // 대부분 땅속에 묻고 윗면만 아주 낮게 내밀어 판처럼 두꺼운 옆면이 보이지 않게
                    float w = D(1.2f, 2.6f);
                    m_Kit.Blob(f.W(D(-1.2f, 1.2f), -0.01f, D(-1f, 1f)), new Vector3(w, 0.035f, w * D(0.5f, 0.85f)), Quaternion.Euler(0, D(0, 360), 0),
                        Vary(dirt, 0.06f), Surf.Dirt, 1f, DI(1, 99999), 0.3f, false);
                }
                m_Kit.Shadow = true;
            }
            // 키 큰 풀 무더기
            var col = Vary(m_Look.Grass, 0.1f);
            for (int i = DI(8, 16); i > 0; i--)
            {
                float a = D(0, Mathf.PI * 2f), d = D(0.4f, 3f);
                BuildTuft(p + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), col, false);
            }
            // 덤불이나 작은 잔해 하나
            float pick = D(0, 1);
            if (pick < 0.45f) BuildBush(f.W(D(-1f, 1f), 0, D(-1f, 1f)), D(0.8f, 1.4f), D(0, 360), D(1f, 1.8f));
            else if (pick < 0.65f) BuildRubble(f.W(D(-0.8f, 0.8f), 0, D(-0.8f, 0.8f)));
            else if (pick < 0.8f) BuildTrash(f.W(D(-0.8f, 0.8f), 0, D(-0.8f, 0.8f)));
        }

        /// <summary>숲의 작은 바위 무리 (충돌 없음).</summary>
        void BuildRubbleRocks(Vector3 p)
        {
            m_Kit.At(p);
            var stone = new Color(0.47f, 0.47f, 0.45f);
            for (int i = DI(2, 5); i > 0; i--)
            {
                float s = D(0.3f, 0.7f), a = D(0, Mathf.PI * 2f), d = D(0, 0.8f);
                m_Kit.Blob(p + new Vector3(Mathf.Cos(a) * d, s * 0.2f, Mathf.Sin(a) * d), new Vector3(s * 1.3f, s * 0.6f, s), Quaternion.Euler(0, D(0, 360), 0),
                    Color.Lerp(Vary(stone, 0.1f), new Color(0.3f, 0.38f, 0.22f), 0.3f), Surf.Rock, 1f, DI(1, 99999), 0.3f, true, stone * 0.7f);
            }
        }

        /// <summary>풀 포기: 충돌·그림자 없이 넓게 흩뿌린다. 일부는 벽·소품 밑동에 모은다.</summary>
        IEnumerable<float> PlaceTufts()
        {
            int count = Map.Layout == MapLayout.Port ? 160 : Map.Layout == MapLayout.Woods ? 520 : Map.Layout == MapLayout.Residential ? 480 : 440;
            if (HalfSize > 100f) count = (int)(count * HalfSize * HalfSize / (75f * 75f) * 0.4f);
            for (int i = 0; i < count; i++)
            {
                if (i % 32 == 31) yield return i / (float)count;
                Vector3 p;
                if (DC(0.3f) && m_Props.Count > 0)
                {
                    var o = m_Props[DI(0, m_Props.Count)];
                    float a = D(0, Mathf.PI * 2f), d = o.z + D(0.2f, 0.9f);
                    p = new Vector3(o.x + Mathf.Cos(a) * d, 0, o.y + Mathf.Sin(a) * d);
                }
                else if (DC(0.25f) && m_Buildings.Count > 0)
                {
                    // 벽 밑동
                    var b = m_Buildings[DI(0, m_Buildings.Count)];
                    int side = DI(0, 4);
                    float t = D(-0.5f, 0.5f);
                    p = side % 2 == 0
                        ? new Vector3(b.x + t * b.z, 0, b.y + (side == 0 ? -1 : 1) * (b.w * 0.5f + D(0.25f, 0.6f)))
                        : new Vector3(b.x + (side == 1 ? 1 : -1) * (b.z * 0.5f + D(0.25f, 0.6f)), 0, b.y + t * b.w);
                }
                else p = new Vector3(D(-HalfSize + 1, HalfSize - 1), 0, D(-HalfSize + 1, HalfSize - 1));
                if (Mathf.Abs(p.x) > HalfSize - 0.5f || Mathf.Abs(p.z) > HalfSize - 0.5f) continue;
                if (InBuilding(p, 0.15f)) continue;
                if ((Map.Layout == MapLayout.Factory || Map.Plan != null) && OnRoad(p, 0.1f)) continue;
                if (!float.IsNaN(m_PathX) && (Mathf.Abs(p.x - m_PathX) < 1.6f || Mathf.Abs(p.z - m_PathZ) < 1.6f)) continue;
                // 몇 포기씩 모여 난다
                var layout = LayoutAt(p);
                if (Map.Plan != null && layout == MapLayout.Port && !DC(0.35f)) continue;
                // 포장된 땅에는 틈새 풀만 드문드문
                if (HalfSize > 100f && layout != MapLayout.Port && OnPaving(p) && !DC(0.12f)) continue;
                if (layout == MapLayout.Snow && !DC(0.45f)) continue;   // 눈 위로 드문드문 솟은 마른 풀
                bool flowers = layout == MapLayout.Residential || layout == MapLayout.Woods || layout == MapLayout.Resort;
                var col = Vary(layout == MapLayout.Port ? new Color(0.42f, 0.44f, 0.3f) : m_Look.Grass, 0.1f);
                for (int k = DI(1, 4); k > 0; k--)
                {
                    var q = p + new Vector3(D(-0.5f, 0.5f), 0, D(-0.5f, 0.5f));
                    if (!InBuilding(q, 0.1f)) BuildTuft(q, col, flowers);
                }
            }
        }
    }
}
