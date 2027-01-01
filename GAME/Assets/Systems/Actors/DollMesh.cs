using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 인형 몸의 조각들(기본 도형, 곡면, 머리카락 가닥)을 관절을 따라 움직이는 그물 하나로 합친다.
    /// 조각마다 네 번(색, 외곽선, 그림자, 깊이) 그리던 것을 인형마다 네 번으로 줄인다.
    /// 재질 값(색, 외곽선, 광택, 피부·머리카락 구분)은 정점에 적어 Dollcov/Doll 재질 하나를 모든 인형이 나눠 쓴다.
    /// 정점은 붙어 있는 관절을 기준으로 적으므로 인형이 선 자리나 자세와 상관없고, 차림이 같으면 같은 그물을 나눠 쓴다.
    /// 쓰는 인형이 없는 그물은 몇 개만 남기고(옷을 갈아입었다 되돌릴 때 다시 쓰려고) 지운다.
    /// </summary>
    public sealed class DollMesh
    {
        /// <summary>합칠 조각: 그물, Dollcov/Toon 재질, 관절 번호, 관절 기준 자리.</summary>
        public struct Piece
        {
            public Mesh Mesh;
            public Material Material;
            public int Bone;
            public Matrix4x4 At;
        }

        /// <summary>쓰는 인형이 없어도 남겨 두는 그물 수.</summary>
        const int Spare = 4;

        public Mesh Mesh { get; private set; }
        int[] m_Key;
        int m_Users, m_LastUsed;

        static readonly Dictionary<int[], DollMesh> s_All = new Dictionary<int[], DollMesh>(new KeyComparer());
        static int s_Clock;

        sealed class KeyComparer : IEqualityComparer<int[]>
        {
            public bool Equals(int[] a, int[] b)
            {
                if (a.Length != b.Length) return false;
                for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
                return true;
            }
            public int GetHashCode(int[] k)
            {
                int h = k.Length;
                unchecked { for (int i = 0; i < k.Length; i++) h = h * 486187739 + k[i]; }
                return h;
            }
        }

        static Material s_Material;
        static bool s_Tried;

        /// <summary>모든 인형 몸이 나눠 쓰는 재질 (셰이더가 빌드에 없으면 null: 조각을 따로 그린다).</summary>
        public static Material Material
        {
            get
            {
                if (s_Material != null) return s_Material;
                if (s_Tried) return null;
                s_Tried = true;
                var sh = Shader.Find("Dollcov/Doll");
                if (sh == null || !Mats.HasToon) return null;
                s_Material = new Material(sh);
                s_Material.SetColor("_ShadeCloth", Mats.ShadeCloth);
                s_Material.SetColor("_ShadeSkin", Mats.ShadeSkin);
                s_Material.SetColor("_ShadeHair", Mats.ShadeHair);
                return s_Material;
            }
        }

        /// <summary>조각들을 합친 그물. 같은 조각들로 만든 것이 있으면 그것을 나눠 준다. 다 쓰면 Release.</summary>
        public static DollMesh Get(List<Piece> pieces, int bones)
        {
            var key = KeyOf(pieces, bones);
            if (!s_All.TryGetValue(key, out var d) || d.Mesh == null)
            {
                s_All[key] = d = new DollMesh { m_Key = key, Mesh = Combine(pieces, bones) };
            }
            d.m_Users++;
            return d;
        }

        public void Release()
        {
            m_LastUsed = ++s_Clock;
            if (--m_Users > 0) return;
            int idle = 0;
            DollMesh oldest = null;
            foreach (var d in s_All.Values)
            {
                if (d.m_Users > 0) continue;
                idle++;
                if (oldest == null || d.m_LastUsed < oldest.m_LastUsed) oldest = d;
            }
            if (idle <= Spare) return;
            s_All.Remove(oldest.m_Key);
            Object.Destroy(oldest.Mesh);
        }

        static int[] KeyOf(List<Piece> pieces, int bones)
        {
            var k = new int[1 + pieces.Count * 15];
            int n = 0;
            k[n++] = bones;
            foreach (var p in pieces)
            {
                // 그물과 재질은 같은 모양·같은 색이면 같은 것을 돌려 쓰므로 (MeshKit, Prim, Mats) 번호만 견주면 된다
                k[n++] = p.Mesh.GetHashCode();
                k[n++] = p.Material.GetHashCode();
                k[n++] = p.Bone;
                for (int c = 0; c < 4; c++)
                    for (int r = 0; r < 3; r++) k[n++] = Mathf.RoundToInt(p.At[r, c] * 100000f);
            }
            return k;
        }

        // ── 합치기 ─────────────────────────────

        static readonly List<Vector3> s_V = new List<Vector3>(), s_N = new List<Vector3>();
        static readonly List<Color> s_C = new List<Color>();
        static readonly List<int> s_T = new List<int>();

        static Mesh Combine(List<Piece> pieces, int bones)
        {
            var v = new List<Vector3>(16384);
            var n = new List<Vector3>(16384);
            var uv0 = new List<Vector4>(16384);
            var uv1 = new List<Vector4>(16384);
            var uv2 = new List<Vector2>(16384);
            var w = new List<BoneWeight>(16384);
            var t = new List<int>(65536);
            foreach (var p in pieces)
            {
                var look = Look.Of(p.Material);
                var at = p.At;
                DollShapes.Shape shape = DollShapes.For(p.Mesh, at);
                IList<Vector3> sv = shape?.V, sn = shape?.N;
                IList<int> st = shape?.T;
                s_C.Clear();
                if (shape == null)
                {
                    p.Mesh.GetVertices(s_V);
                    p.Mesh.GetNormals(s_N);
                    if (look.VertexColor) p.Mesh.GetColors(s_C);
                    sv = s_V; sn = s_N;
                }
                // 찌그러진 도형도 법선이 면에 곧게 서도록 (뒤집힌 전치 행렬)
                var nm = at.inverse.transpose;
                int b = v.Count;
                bool colored = s_C.Count == sv.Count;
                var weight = new BoneWeight { boneIndex0 = p.Bone, weight0 = 1f };
                var line = new Vector4(look.Line.r, look.Line.g, look.Line.b, look.Kind * 4f + look.Gloss);
                var plain = new Vector4(look.Base.r, look.Base.g, look.Base.b, look.Outline);
                var light = new Vector2(look.Rim, look.Band);
                for (int i = 0; i < sv.Count; i++)
                {
                    v.Add(at.MultiplyPoint3x4(sv[i]));
                    n.Add(nm.MultiplyVector(sn[i]).normalized);
                    if (colored)
                    {
                        var c = s_C[i];
                        uv0.Add(new Vector4(plain.x * c.r, plain.y * c.g, plain.z * c.b, plain.w * c.a));
                    }
                    else uv0.Add(plain);
                    uv1.Add(line);
                    uv2.Add(light);
                    w.Add(weight);
                }
                bool flip = at.determinant < 0f;
                int subs = shape != null ? 1 : p.Mesh.subMeshCount;
                for (int s = 0; s < subs; s++)
                {
                    if (shape == null) { p.Mesh.GetTriangles(s_T, s); st = s_T; }
                    for (int i = 0; i < st.Count; i += 3)
                    {
                        t.Add(b + st[i]);
                        t.Add(b + st[flip ? i + 2 : i + 1]);
                        t.Add(b + st[flip ? i + 1 : i + 2]);
                    }
                }
            }
            var m = new Mesh { name = "인형 몸" };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv0);
            m.SetUVs(1, uv1);
            m.SetUVs(2, uv2);
            m.boneWeights = w.ToArray();
            var bind = new Matrix4x4[bones];
            for (int i = 0; i < bones; i++) bind[i] = Matrix4x4.identity; // 정점이 이미 관절 기준이다
            m.bindposes = bind;
            m.SetTriangles(t, 0);
            return m;
        }

        /// <summary>Dollcov/Toon 재질에서 읽은 값.</summary>
        struct Look
        {
            public Color Base, Line;
            public float Outline, Gloss, Rim, Band;
            public int Kind;
            public bool VertexColor;

            static readonly int s_Color = Shader.PropertyToID("_Color"), s_Line = Shader.PropertyToID("_OutlineColor"), s_Outline = Shader.PropertyToID("_Outline"),
                s_Gloss = Shader.PropertyToID("_Gloss"), s_Rim = Shader.PropertyToID("_Rim"), s_Band = Shader.PropertyToID("_HairBand"),
                s_VColor = Shader.PropertyToID("_UseVColor"), s_Term = Shader.PropertyToID("_Terminator");

            public static Look Of(Material m)
            {
                float band = m.GetFloat(s_Band);
                return new Look
                {
                    Base = Drawn(m.GetColor(s_Color)),
                    Line = Drawn(m.GetColor(s_Line)),
                    Outline = m.GetFloat(s_Outline),
                    Gloss = m.GetFloat(s_Gloss),
                    Rim = m.GetFloat(s_Rim),
                    Band = band,
                    Kind = m.GetFloat(s_Term) > 0f ? 1 : band > 0f ? 2 : 0,
                    VertexColor = m.GetFloat(s_VColor) > 0.5f,
                };
            }

            /// <summary>재질의 색은 엔진이 그리기 색 공간으로 바꿔 넘기지만 정점 값은 그대로 가므로 미리 바꿔 둔다.</summary>
            static Color Drawn(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }
    }
}
