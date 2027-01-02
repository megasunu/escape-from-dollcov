using System.Collections.Generic;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;
using NVec = System.Numerics.Vector3;

namespace Dollcov.Game
{
    /// <summary>
    /// 잎 그물 모으기: <see cref="PlantMesh"/> 를 옮기고 돌려 담는다. 첫째 무늬 좌표의 x 에 흔들리는 정도를 적는다 (겉면 셰이더의 _Sway 가 읽는다).
    /// </summary>
    sealed class LeafBatch
    {
        readonly List<Vector3> m_V = new List<Vector3>(), m_N = new List<Vector3>();
        readonly List<Color> m_C = new List<Color>();
        readonly List<Vector2> m_Sway = new List<Vector2>();
        readonly List<int> m_T = new List<int>();

        public static Vector3 V(NVec v) => new Vector3(v.X, v.Y, v.Z);

        public void Add(PlantMesh m, Vector3 at, Quaternion r, Vector3 size, float tone = 1f)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int b = m_V.Count;
            var inv = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            for (int i = 0; i < m.V.Count; i++)
            {
                m_V.Add(at + r * Vector3.Scale(V(m.V[i]), size));
                m_N.Add((r * Vector3.Scale(V(m.N[i]), inv)).normalized);
                var c = m.C[i] * tone;
                var col = new Color(c.X, c.Y, c.Z);
                // 정점 색은 저절로 바뀌지 않으므로 선형 색 공간이면 직접 바꾼다
                if (linear) col = col.linear;
                col.a = m.Tex[i];
                m_C.Add(col);
                m_Sway.Add(new Vector2(m.Sway[i], 0f));
            }
            foreach (int t in m.T) m_T.Add(b + t);
        }

        public Mesh Bake(string name)
        {
            var mesh = new Mesh { name = name };
            if (m_V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(m_V); mesh.SetNormals(m_N); mesh.SetColors(m_C); mesh.SetUVs(0, m_Sway);
            mesh.SetTriangles(m_T, 0);
            mesh.RecalculateBounds();
            // 바람에 밀린 잎이 화면 가장자리에서 사라지지 않게 조금 넓힌다
            var box = mesh.bounds; box.Expand(0.1f); mesh.bounds = box;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    /// <summary>
    /// 나무·덤불·바위의 새 모습 (모양은 Rules/Nature). 겉모습뿐이다: 자리와 충돌체는 <see cref="BuildTree"/>·<see cref="BuildRock"/> 이 예전 그대로 놓고,
    /// 모습은 자리로 정해 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        sealed class TreeLook
        {
            public TreeShape Shape;
            public Mesh Near, Far;
        }

        readonly Dictionary<int, TreeLook> m_TreeLooks = new Dictionary<int, TreeLook>();
        /// <summary>덤불은 칸마다 그물 하나로 합친다.</summary>
        readonly SortedDictionary<int, LeafBatch> m_Bushes = new SortedDictionary<int, LeafBatch>();
        readonly Dictionary<int, PlantMesh> m_BushShapes = new Dictionary<int, PlantMesh>(), m_Stones = new Dictionary<int, PlantMesh>();
        GroveView m_Groves;

        /// <summary>나무마다 조금씩 다른 빛깔: 같은 그물에 재질만 바꿔 건다.</summary>
        static readonly Color[] s_LeafTints = { Color.white, new Color(0.88f, 0.92f, 0.9f), new Color(1.1f, 1.06f, 0.95f), new Color(0.95f, 1f, 0.84f), new Color(1.05f, 0.95f, 0.88f) };
        static readonly Material[] s_LeafMats = new Material[5];

        static Material LeafMat(int tint)
        {
            if (s_LeafMats[tint] != null) return s_LeafMats[tint];
            var m = new Material(Surfaces.Painted(Surf.Leaf)) { name = "흔들리는 잎 " + tint };
            m.SetColor("_Color", s_LeafTints[tint]);
            m.SetFloat("_Sway", 1f);
            return s_LeafMats[tint] = m;
        }

        static MeshRenderer LeafRenderer(GameObject go, int tint)
        {
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = LeafMat(tint);
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        TreeLook LookOf(TreeKind kind, int variant)
        {
            int key = (int)kind * 16 + variant;
            if (m_TreeLooks.TryGetValue(key, out var look)) return look;
            m_TreeLooks[key] = look = new TreeLook { Shape = TreeShapes.Make(kind, variant) };
            look.Near = Leaves(look.Shape.Near, "나무 잎 " + kind);
            look.Far = Leaves(look.Shape.Far, "먼 나무 잎 " + kind);
            return look;
        }

        Mesh Leaves(PlantMesh m, string name)
        {
            var b = new LeafBatch();
            b.Add(m, Vector3.zero, Quaternion.identity, Vector3.one);
            var mesh = b.Bake(name);
            m_Meshes.Add(mesh);
            return mesh;
        }

        /// <summary>나무 하나의 모습. 줄기는 소품 그물에 합쳐 늘 보이고, 잎과 가지는 사람을 가리면 숨는다 (root 의 <see cref="Occluder"/>).</summary>
        void DressTree(Transform root, Vector3 p, float s)
        {
            var sown = new TreeShapes.Sown(p.x, p.z, LayoutAt(p), OnPaving(p));
            var look = LookOf(sown.Kind, sown.Variant);
            var size = new Vector3(s * sown.Wide, s * sown.Tall, s * sown.Wide);
            var turn = Quaternion.AngleAxis(sown.Lean, Quaternion.Euler(0, sown.LeanTo, 0) * Vector3.right) * Quaternion.Euler(0, sown.Yaw, 0);

            m_Kit.At(p);
            var bark = LeafBatch.V(look.Shape.Bark) * (0.9f + 0.2f * sown.Tint);
            var col = new Color(bark.x, bark.y, bark.z);
            foreach (var l in look.Shape.Trunk)
            {
                Vector3 a = p + turn * Vector3.Scale(LeafBatch.V(l.A), size), b = p + turn * Vector3.Scale(LeafBatch.V(l.B), size);
                m_Kit.Cyl((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a), (b - a).magnitude, l.R0 * size.x, l.R1 * size.x, l.Sides, col, Surf.Bark);
            }

            var crown = new GameObject("잎");
            crown.transform.SetParent(root, false);
            crown.transform.localRotation = turn;
            crown.transform.localScale = size;
            var mf = crown.AddComponent<MeshFilter>();
            mf.sharedMesh = look.Far;
            LeafRenderer(crown, Mathf.Min(s_LeafTints.Length - 1, (int)(sown.Tint * s_LeafTints.Length)));
            if (m_Groves == null) { m_Groves = gameObject.AddComponent<GroveView>(); m_Groves.World = this; }
            m_Groves.Add(mf, p, look.Near, look.Far);
        }

        /// <summary>덤불 하나 (질감 셰이더가 있을 때만). stretch 가 길면 옆으로 나란히 심는다.</summary>
        bool GrowBush(Vector3 p, float size, float yaw, float stretch)
        {
            if (!m_Kit.Textured) return false;
            int seed = Mathf.RoundToInt(p.x * 20f) * 7919 + Mathf.RoundToInt(p.z * 20f) * 104729;
            float H(int i) => PlantMesh.Hash(i * 31 + 7, seed);
            int cell = PropKit.CellAt(p), n = Mathf.Max(1, Mathf.RoundToInt(stretch)), v = Mathf.Min(BushShapes.Variants - 1, (int)(H(2) * BushShapes.Variants));
            var kind = BushShapes.Pick(LayoutAt(p), H(1));
            if (!m_Bushes.TryGetValue(cell, out var batch)) m_Bushes[cell] = batch = new LeafBatch();
            var along = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            for (int i = 0; i < n; i++)
            {
                int key = (int)kind * 16 + (v + i) % BushShapes.Variants;
                if (!m_BushShapes.TryGetValue(key, out var shape)) m_BushShapes[key] = shape = BushShapes.Make(kind, (v + i) % BushShapes.Variants);
                float s = size * (0.9f + 0.2f * H(5 + i));
                var spot = p + along * ((i - (n - 1) * 0.5f) * size * 0.85f);
                BushSpots.Add(new Vector4(spot.x, spot.z, s * 0.5f, (int)kind));
                batch.Add(shape, spot, Quaternion.Euler(0, yaw + H(9 + i) * 360f, 0), new Vector3(s, s * (0.85f + 0.3f * H(13 + i)), s), 0.88f + 0.24f * H(17 + i));
            }
            return true;
        }

        /// <summary>생울타리 한 토막: 다른 소품의 잎과 한 그물에 담는다 (그리기 횟수가 늘지 않는다).</summary>
        void GrowHedge(Fr f, Vector3 size)
        {
            // 토막마다 다른 모양: 나란히 이어도 같은 것이 되풀이되지 않는다
            int v = Mathf.Abs(Mathf.RoundToInt(f.P.x * 7f) * 31 + Mathf.RoundToInt(f.P.z * 7f) * 17) % BushShapes.Variants, key = 4096 + v;
            if (!m_BushShapes.TryGetValue(key, out var shape)) m_BushShapes[key] = shape = BushShapes.Hedge(v);
            var scale = new Vector3(size.x / BushShapes.HedgeLong, size.y / BushShapes.HedgeTall, size.z / BushShapes.HedgeThick);
            EachFace(shape, f.P, f.R, scale, (a, b, c, n, ca, cb, cc) => m_Kit.Shade(a, b, c, n, Leafy(ca), Leafy(cb), Leafy(cc), Surf.Leaf));
        }

        static Color Leafy(NVec c) => new Color(c.X, c.Y, c.Z, 0.6f);

        /// <summary>모은 덤불을 칸마다 굽는다.</summary>
        IEnumerable<float> BakeBushes()
        {
            int done = 0;
            foreach (var kv in m_Bushes)
            {
                var go = new GameObject("덤불");
                go.transform.SetParent(m_Kit.Root, false);
                var mesh = kv.Value.Bake("덤불");
                m_Meshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                LeafRenderer(go, 0);
                yield return ++done / (float)m_Bushes.Count;
            }
            m_Bushes.Clear();
        }

        // ── 바위 ──

        /// <summary>깎인 바위 하나. size 는 온 너비이고 moss 는 이끼의 정도(0~1). 큰 바위는 더러 금이 갔다.</summary>
        void Stone(Vector3 c, Vector3 size, Quaternion r, Color col, int seed, float moss, bool big)
        {
            if (!m_Kit.Textured) { m_Kit.Blob(c, size, r, col, Surf.Rock, 1f, seed, 0.25f, true, col * 0.7f); return; }
            var shape = StoneOf(seed % (big ? 12 : 8), moss, big);
            var tone = new NVec(col.r, col.g, col.b) * 2f;
            EachFace(shape, c, r, size, (p0, p1, p2, n, c0, c1, c2) => m_Kit.Shade(p0, p1, p2, n, Tone(c0, tone), Tone(c1, tone), Tone(c2, tone), Surf.Rock));
        }

        PlantMesh StoneOf(int variant, float moss, bool big)
        {
            int level = Mathf.RoundToInt(Mathf.Clamp01(moss) * 4f), key = variant * 16 + level * 2 + (big ? 1 : 0);
            if (!m_Stones.TryGetValue(key, out var shape))
                // 바탕은 잿빛 0.5 로 굽고, 놓을 때 돌 빛깔을 곱한다
                m_Stones[key] = shape = RockShapes.Boulder(variant * 3 + 1 + (big ? 0 : 200), new NVec(0.5f, 0.5f, 0.5f), new NVec(0.33f, 0.42f, 0.23f), level / 4f, big && variant % 5 < 2, big ? 22 : 11);
            return shape;
        }

        static Color Tone(NVec c, NVec by) { c *= by; return new Color(c.X, c.Y, c.Z, 1f); }

        delegate void FaceMaker(Vector3 a, Vector3 b, Vector3 c, Vector3 n, NVec ca, NVec cb, NVec cc);

        static void EachFace(PlantMesh m, Vector3 at, Quaternion r, Vector3 size, FaceMaker make)
        {
            var inv = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            Vector3 P(int i) => at + r * Vector3.Scale(LeafBatch.V(m.V[i]), size);
            for (int t = 0; t < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2];
                make(P(a), P(b), P(c), (r * Vector3.Scale(LeafBatch.V(m.N[a] + m.N[b] + m.N[c]), inv)).normalized, m.C[a], m.C[b], m.C[c]);
            }
        }

        // ── 거푸집으로 찍는 것 (마른 나무·바위 언덕) ──

        static void Cast(Mold m, PlantMesh g, Surf surf, Vector3 at, Quaternion r, Vector3 size, float tex)
        {
            if (!m.Parts.TryGetValue(surf, out var part)) m.Parts[surf] = part = new SurfMesh();
            Color K(NVec c) => new Color(c.X, c.Y, c.Z, tex);
            EachFace(g, at, r, size, (a, b, c, n, ca, cb, cc) => part.Shade(a, b, c, n, K(ca), K(cb), K(cc)));
        }

        /// <summary>물에 잠겨 말라 죽은 나무: 갈라진 가지만 남고 이끼가 늘어진다.</summary>
        static void Withered(Mold m)
        {
            var bark = Rgb(0.45f, 0.41f, 0.36f);
            // 질감 셰이더가 없을 때는 줄기만 세운다
            if (m.Kit != null) { m.C(0, 2f, 0, 4f, 0.24f, 0.08f, bark, Surf.Bark, 0, 0, 8); return; }
            const float S = 2.9f;
            var tree = TreeShapes.Make(TreeKind.Bare, m.V % TreeShapes.Variants);
            var wood = new PlantMesh();
            var tone = new NVec(bark.r, bark.g, bark.b) * (0.92f + m.V * 0.05f);
            foreach (var l in tree.Trunk) wood.Limb(l.A, l.B, l.R0 * 1.15f, l.R1 * 1.15f, l.Sides, tone, 0f, 0f);
            Cast(m, wood, Surf.Bark, Vector3.zero, Quaternion.identity, Vector3.one * S, 0.8f);
            Cast(m, tree.Near, Surf.Bark, Vector3.zero, Quaternion.identity, Vector3.one * S, 0.5f);
            var moss = new PlantMesh();
            for (int k = 0; k < 9; k++)
            {
                // 가지의 꼭짓점을 골라 그 밑에 매단다
                var at = tree.Near.V[(k * 2 + 3) * tree.Near.V.Count / 24];
                float len = 0.14f + 0.16f * PlantMesh.Hash(k, m.V + 3);
                var green = new NVec(0.42f, 0.47f, 0.33f) * (0.85f + 0.3f * PlantMesh.Hash(k, m.V + 9));
                moss.Strand(at, at - NVec.UnitY * len * 0.5f, at - NVec.UnitY * len, PlantMesh.Turn(k * 50f) * 0.026f, NVec.Normalize(PlantMesh.Turn(k * 50f + 90f) + NVec.UnitY), green, green * 1.1f, 0f);
            }
            Cast(m, moss, Surf.Leaf, Vector3.zero, Quaternion.identity, Vector3.one * S, 0.5f);
        }

        /// <summary>바위 언덕: 깎인 바위 여섯이 기대 있고 꼭대기에 이끼가 앉았다 (자리와 크기는 예전 덩어리 그대로).</summary>
        static void Crag(Mold m)
        {
            var stone = m.V % 2 == 0 ? Rgb(0.5f, 0.48f, 0.43f) : Rgb(0.45f, 0.45f, 0.42f);
            int n = m.V * 17 + 3;
            void Block(float x, float y, float z, float w, float h, float d, float tone, float moss, bool split)
            {
                if (m.Kit != null) { m.S(x, y, z, w, h, d, stone * tone, Surf.Rock, 0.14f, true, n++); return; }
                var g = RockShapes.Boulder(n++, new NVec(stone.r, stone.g, stone.b) * tone, new NVec(0.3f, 0.39f, 0.21f), moss, split, 26);
                Cast(m, g, Surf.Rock, new Vector3(x, y, z), Quaternion.Euler(0, n * 23f, 0), new Vector3(w, h, d), 1f);
            }
            Block(-1.2f, 1.2f, 0.2f, 5.8f, 6f, 5.4f, 1f, 0.45f, true); Block(2.3f, 0.7f, -0.2f, 4.3f, 4.4f, 4.5f, 0.93f, 0.4f, false); Block(-3f, 0.4f, -0.7f, 3f, 2.8f, 3.2f, 1.06f, 0.3f, false);
            Block(0.6f, 0.2f, -2f, 3f, 1.7f, 2.1f, 0.88f, 0.6f, false); Block(3.7f, 0.1f, 1.2f, 1.7f, 1.4f, 1.7f, 1f, 0.2f, false); Block(-1.8f, 0.1f, 2.4f, 2.1f, 1.3f, 1.4f, 0.9f, 0.5f, false);
        }

        /// <summary>쓰러진 통나무의 꾸밈: 뽑힌 뿌리, 등에 앉은 이끼, 옆구리의 버섯.</summary>
        void FallenTrim(Fr f, Color bark)
        {
            if (!m_Kit.Textured) return;
            int seed = Mathf.RoundToInt(f.P.x * 10f) * 31 + Mathf.RoundToInt(f.P.z * 10f) * 17;
            float H(int i) => PlantMesh.Hash(i, seed);
            for (int k = 0; k < 9; k++)
            {
                float a = (k * 40f + H(k) * 24f) * Mathf.Deg2Rad, l = 0.42f + 0.34f * H(k + 20);
                var from = f.W(-2.95f, 0.42f, 0);
                var to = f.W(-3.05f - 0.28f * H(k + 40), Mathf.Max(0.03f, 0.42f + Mathf.Sin(a) * l), Mathf.Cos(a) * l);
                m_Kit.Cyl((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, to - from), (to - from).magnitude, 0.13f, 0.03f, 5, bark * (0.82f + 0.2f * H(k + 60)), Surf.Bark);
            }
            var moss = new Color(0.3f, 0.4f, 0.2f);
            for (int k = 0; k < 5; k++)
            {
                float x = -2.3f + k * 1.05f + H(k + 80) * 0.5f, w = 0.5f + 0.6f * H(k + 90), r = Mathf.Lerp(0.44f, 0.34f, (x + 3f) / 6f);
                m_Kit.Blob(f.W(x, 0.4f + r * 0.8f, (H(k + 100) - 0.5f) * 0.3f), new Vector3(w, 0.2f, 0.5f), f.R, moss * (0.85f + 0.3f * H(k + 110)), Surf.Leaf, 0.8f, seed + k, 0.22f, false, moss * 0.6f);
            }
            for (int k = 0; k < 4; k++)
            {
                float x = H(k + 130) * 4.4f - 2f, side = k % 2 == 0 ? 1f : -1f;
                m_Kit.Cyl(f.W(x, 0.42f + 0.16f * H(k + 140), side * 0.42f), f.R, 0.035f, 0.07f, 0.11f, 7, new Color(0.72f, 0.56f, 0.38f), Surf.Plaster, 0.3f);
            }
        }
    }

    /// <summary>카메라에 가까운 나무만 잎 조각까지 그리고 먼 나무는 간단한 모양으로 바꾼다. 바람의 세기도 셰이더에 건다.</summary>
    public sealed class GroveView : MonoBehaviour
    {
        struct Tree { public MeshFilter Leaf; public Vector3 At; public Mesh Near, Far; public bool Close; }

        static readonly int s_Wind = Shader.PropertyToID("_TreeWind");
        static GroveView s_Owner;

        public RaidWorld World;
        readonly List<Tree> m_Trees = new List<Tree>();
        float m_Next;

        public void Add(MeshFilter leaf, Vector3 at, Mesh near, Mesh far) => m_Trees.Add(new Tree { Leaf = leaf, At = at, Near = near, Far = far });

        void LateUpdate()
        {
            var cam = TopDownCamera.Active;
            if (World == null || !World.Ready || cam == null || Time.unscaledTime < m_Next) return;
            m_Next = Time.unscaledTime + 0.15f;
            s_Owner = this;
            // xz: 바람이 부는 쪽으로 밀리는 거리(m)
            float w = 0.045f * Mathf.Min(SkyRules.Wind(World.Weather), 3f);
            Shader.SetGlobalVector(s_Wind, new Vector4(SkyRules.WindX * w, 0f, SkyRules.WindZ * w, 0f));

            // 조준경으로 당겨 보면 먼 나무도 크게 보이므로 그만큼 멀리까지 자세히 그린다
            float near = TreeShapes.NearRange * Mathf.Clamp(50f / Mathf.Max(5f, cam.Camera.fieldOfView), 1f, 2.5f), keep = near + 4f;
            var at = cam.transform.position;
            for (int i = 0; i < m_Trees.Count; i++)
            {
                var t = m_Trees[i];
                float d = (t.At - at).sqrMagnitude;
                bool close = d < (t.Close ? keep * keep : near * near);
                if (close == t.Close || t.Leaf == null) continue;
                t.Close = close;
                t.Leaf.sharedMesh = close ? t.Near : t.Far;
                m_Trees[i] = t;
            }
        }

        void OnDestroy()
        {
            if (s_Owner != this) return;
            s_Owner = null;
            Shader.SetGlobalVector(s_Wind, Vector4.zero);
        }
    }
}
