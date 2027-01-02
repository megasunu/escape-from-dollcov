using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 캐릭터용 곡면 모델을 코드로 만든다 (기본 도형 대신 매끈한 몸과 머리카락 가닥).
    ///   Loft    단면(타원)을 줄줄이 이어 만든 관 — 팔다리, 몸통, 신발
    ///   Strand  끝이 뾰족해지는 납작한 곡선 가닥 — 머리카락, 리본
    ///   Head    아래쪽이 턱으로 좁아지는 애니메이션 두상
    ///   Skirt   주름이 잡힌 치마
    /// 같은 모양은 한 번만 만들어 재사용한다.
    /// </summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> s_Cache = new Dictionary<string, Mesh>();

        static string K(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string K(Vector3 v) => K(v.x) + "," + K(v.y) + "," + K(v.z);
        static string K(Color c) => ((Color32)c).r + "." + ((Color32)c).g + "." + ((Color32)c).b;

        static Dictionary<string, Mesh> s_Scratch;

        /// <summary>
        /// 이제부터 새로 만드는 그물은 오래 두지 않고 into 에 모은다 (null 이면 되돌린다). 키에 맞춘 옷처럼 한 인형만 쓰는 모양이
        /// 출격마다 쌓이지 않게, 몸 그물에 합친 뒤 부른 쪽이 지운다.
        /// </summary>
        public static void CollectInto(Dictionary<string, Mesh> into) => s_Scratch = into;

        static bool TryCache(string key, out Mesh m)
            => (s_Cache.TryGetValue(key, out m) && m != null) || (s_Scratch != null && s_Scratch.TryGetValue(key, out m) && m != null);

        static Mesh Store(string key, Mesh m)
        {
            m.name = key.Length > 60 ? key.Substring(0, 60) : key;
            (s_Scratch ?? s_Cache)[key] = m;
            return m;
        }

        /// <summary>같은 자리의 정점들은 법선을 평균내어 이음새가 보이지 않게 한다.</summary>
        static void SmoothSeams(Mesh m)
        {
            var v = m.vertices;
            var n = m.normals;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 20000f), Mathf.RoundToInt(v[i].y * 20000f), Mathf.RoundToInt(v[i].z * 20000f));
                if (!groups.TryGetValue(k, out var l)) groups[k] = l = new List<int>();
                l.Add(i);
            }
            foreach (var g in groups.Values)
            {
                if (g.Count < 2) continue;
                var sum = Vector3.zero;
                foreach (int i in g) sum += n[i];
                sum.Normalize();
                foreach (int i in g) n[i] = sum;
            }
            m.normals = n;
        }

        // ── 관 ─────────────────────────────

        /// <summary>
        /// 중심선 c 를 따라 타원 단면(반지름 r.x 는 옆, r.y 는 앞뒤)을 이어 관을 만든다. 양 끝은 둥글게 닫는다.
        /// colors 를 주면 단면마다 정점 색을 칠한다 (머리카락 끝색 등).
        /// </summary>
        public static Mesh Loft(IList<Vector3> c, IList<Vector2> r, int sides = 14, IList<Color> colors = null, Vector3? side = null, bool roundStart = true, bool roundEnd = true)
        {
            var sb = new System.Text.StringBuilder("L");
            for (int i = 0; i < c.Count; i++) sb.Append(K(c[i])).Append(':').Append(K(r[i].x)).Append(',').Append(K(r[i].y)).Append(colors != null ? "#" + K(colors[i]) : "").Append(';');
            sb.Append(sides).Append(side.HasValue ? K(side.Value) : "").Append(roundStart).Append(roundEnd);
            string key = sb.ToString();
            if (TryCache(key, out var cached)) return cached;

            // 둥근 끝을 위해 단면을 앞뒤로 더한다
            var pts = new List<Vector3>(c);
            var rad = new List<Vector2>(r);
            var col = colors != null ? new List<Color>(colors) : null;
            int n0 = pts.Count;
            if (roundEnd)
            {
                var t = (pts[n0 - 1] - pts[n0 - 2]).normalized;
                var rr = rad[n0 - 1];
                float d = Mathf.Max(rr.x, rr.y) * 0.9f;
                foreach (float a in new[] { 35f, 65f, 88f })
                {
                    float s = Mathf.Sin(a * Mathf.Deg2Rad), co = Mathf.Cos(a * Mathf.Deg2Rad);
                    pts.Add(pts[n0 - 1] + t * d * s);
                    rad.Add(rr * Mathf.Max(0.02f, co));
                    col?.Add(col[n0 - 1]);
                }
            }
            if (roundStart)
            {
                var t = (pts[1] - pts[0]).normalized;
                var rr = rad[0];
                float d = Mathf.Max(rr.x, rr.y) * 0.9f;
                var p0 = pts[0];
                foreach (float a in new[] { 35f, 65f, 88f })
                {
                    float s = Mathf.Sin(a * Mathf.Deg2Rad), co = Mathf.Cos(a * Mathf.Deg2Rad);
                    pts.Insert(0, p0 - t * d * s);
                    rad.Insert(0, rr * Mathf.Max(0.02f, co));
                    col?.Insert(0, col[0]);
                }
            }

            int rings = pts.Count;
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            Vector3 prevU = Vector3.zero;
            for (int i = 0; i < rings; i++)
            {
                var t = (pts[Mathf.Min(rings - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                Vector3 u;
                if (side.HasValue) u = Vector3.ProjectOnPlane(side.Value, t).normalized;
                else
                {
                    var refv = Mathf.Abs(Vector3.Dot(t, Vector3.forward)) > 0.9f ? Vector3.right : Vector3.forward;
                    u = Vector3.Cross(refv, t).normalized;
                    if (i > 0 && Vector3.Dot(u, prevU) < 0) u = -u;
                    // 옆(x) 방향을 우선 잡아 단면 타원이 몸에 맞게 눕도록
                    if (Mathf.Abs(Vector3.Dot(t, Vector3.up)) > 0.7f) u = Vector3.ProjectOnPlane(Vector3.right, t).normalized;
                }
                if (u.sqrMagnitude < 0.5f) u = prevU;
                prevU = u;
                var w = Vector3.Cross(t, u).normalized;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2f;
                    verts.Add(pts[i] + u * Mathf.Cos(a) * rad[i].x + w * Mathf.Sin(a) * rad[i].y);
                    cols.Add(col != null ? col[i] : Color.white);
                }
            }
            for (int i = 0; i < rings - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * (sides + 1) + k, b = a + sides + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            // 감는 방향이 반대면 뒤집는다 (법선이 바깥을 보도록)
            var nn = m.normals;
            int mid = (rings / 2) * (sides + 1);
            if (Vector3.Dot(nn[mid], verts[mid] - pts[rings / 2]) < 0)
            {
                for (int i = 0; i < tris.Count; i += 3) { int x = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = x; }
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
            }
            SmoothSeams(m);
            m.RecalculateBounds();
            return Store(key, m);
        }

        // ── 머리카락 가닥 ─────────────────────────────

        public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1 - t;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
        }

        /// <summary>
        /// 3차 곡선을 따라가는 납작한 가닥. 뿌리 폭 width, 두께 thick, 끝으로 갈수록 가늘어진다.
        /// side 는 가닥이 넓게 퍼지는 방향. root·tip 색을 다르게 주면 끝색이 생긴다.
        /// </summary>
        public static Mesh Strand(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float width, float thick, Vector3 side, Color root, Color tip, int segs = 9, float tipTaper = 0.04f, Color? mid = null)
        {
            var md = mid ?? root;
            string key = "S" + K(p0) + K(p1) + K(p2) + K(p3) + K(width) + K(thick) + K(side) + K(root) + K(md) + K(tip) + segs + K(tipTaper);
            if (TryCache(key, out var cached)) return cached;
            var c = new List<Vector3>();
            var r = new List<Vector2>();
            var col = new List<Color>();
            foreach (var ring in Core.Appearance.StrandShape.Rings(width, thick, segs, tipTaper))
            {
                float t = ring.T;
                c.Add(Bezier(p0, p1, p2, p3, t) + (ring.Beyond > 0f ? (c[c.Count - 1] - c[c.Count - 2]).normalized * ring.Beyond : Vector3.zero));
                r.Add(new Vector2(ring.HalfWide, ring.HalfThick));
                // 뿌리(짙음) → 가운데(본색) → 끝(끝색)
                var cc = Color.Lerp(root, md, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.4f, t)));
                var tc = Color.Lerp(cc, tip, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t)));
                tc.a = Mathf.Lerp(1f, 0.1f, Mathf.Pow(t, 1.6f)); // 외곽선 굵기 (끝으로 갈수록 가늘게)
                col.Add(tc);
            }
            var m = Loft(c, r, 10, col, side, true, false);
            return Store(key, m);
        }

        // ── 두상 ─────────────────────────────

        /// <summary>두상 표면의 한 점(반지름 1 구의 방향 d)을 애니메이션 얼굴형으로 바꾼다.</summary>
        // 두상 조각 다듬기: (방향, 폭, 밀어내는 양). 볼살, 턱끝, 눈썹뼈, 관자놀이, 뒤통수
        static readonly (Vector3 c, float w, float k)[] s_Sculpt =
        {
            (new Vector3(0.55f, -0.32f, 0.77f).normalized, 0.38f, 0.035f),   // 오른 볼살
            (new Vector3(-0.55f, -0.32f, 0.77f).normalized, 0.38f, 0.035f),  // 왼 볼살
            (new Vector3(0f, -0.86f, 0.5f).normalized, 0.3f, 0.03f),          // 턱끝
            (new Vector3(0.33f, 0.16f, 0.93f).normalized, 0.25f, 0.012f),    // 오른 눈썹뼈
            (new Vector3(-0.33f, 0.16f, 0.93f).normalized, 0.25f, 0.012f),   // 왼 눈썹뼈
            (new Vector3(0.92f, 0.3f, 0.25f).normalized, 0.3f, -0.022f),     // 오른 관자놀이
            (new Vector3(-0.92f, 0.3f, 0.25f).normalized, 0.3f, -0.022f),    // 왼 관자놀이
            (new Vector3(0f, 0.15f, -0.99f).normalized, 0.55f, 0.03f),       // 뒤통수
        };

        /// <summary>두상의 세부 구역 이름 (부분 모델 순서). 꾸미기로 고르지 않는 내부 조각.</summary>
        public static readonly string[] HeadRegions = { "정수리", "이마", "관자놀이", "눈가·콧등", "볼", "턱선", "턱끝", "뒤통수", "턱 밑" };

        static int HeadRegion(Vector3 d)
        {
            float ax = Mathf.Abs(d.x);
            if (d.y < -0.72f && d.z < 0.35f) return 8;
            if (d.z < -0.25f && d.y < 0.6f) return 7;
            if (d.y > 0.58f) return 0;
            if (d.y <= -0.58f && ax <= 0.32f && d.z > 0f) return 6;
            if (d.y <= -0.3f) return 5;
            if (ax > 0.62f && d.y > -0.15f) return 2;
            if (d.y > 0.12f) return 1;
            if (ax <= 0.38f) return 3;
            return 4;
        }

        public static Vector3 HeadShape(Vector3 d, float radius, float taper, float jaw, float cheek, float back, bool sculpt = true)
        {
            if (sculpt)
            {
                float push = 0f;
                foreach (var f in s_Sculpt)
                {
                    float dist = (d - f.c).sqrMagnitude;
                    push += f.k * Mathf.Exp(-dist / (f.w * f.w));
                }
                radius *= 1f + push;
            }
            var p = d * radius;
            if (d.y < 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, -d.y);
                float front = Mathf.Clamp01(d.z * 1.4f + 0.4f);
                p.x *= Mathf.Lerp(1f, taper * cheek, k * (0.55f + 0.45f * front));
                p.y *= Mathf.Lerp(1f, jaw, k);
                p.z *= Mathf.Lerp(1f, 0.93f, k);
            }
            if (d.z < 0f) p.z *= back;
            return p;
        }

        /// <summary>얼굴 앞면에서 (x, y) 자리의 앞쪽 높이 z. 얼굴 그림을 붙일 때 쓴다.</summary>
        public static float HeadFrontZ(float x, float y, float radius, float taper, float jaw, float cheek, float back, bool sculpt = true)
        {
            // 구 위 방향을 몇 번 고쳐 가며 찾는다
            float dx = x / radius, dy = y / radius;
            Vector3 p = Vector3.zero;
            for (int it = 0; it < 6; it++)
            {
                float dz = Mathf.Sqrt(Mathf.Max(0.0001f, 1f - dx * dx - dy * dy));
                p = HeadShape(new Vector3(dx, dy, dz), radius, taper, jaw, cheek, back, sculpt);
                dx *= Mathf.Abs(p.x) > 1e-5f ? x / p.x : 1f;
                dy *= Mathf.Abs(p.y) > 1e-5f ? y / p.y : 1f;
                dx = Mathf.Clamp(dx, -0.99f, 0.99f);
                dy = Mathf.Clamp(dy, -0.99f, 0.99f);
            }
            return p.z;
        }

        /// <summary>두상. faceShade 면 앞머리 그늘(이마 위쪽)과 볼 아래 그늘을 정점 색으로 넣는다.</summary>
        public static Mesh Head(float radius, float taper, float jaw, float cheek, float back, bool faceShade = false)
        {
            string key = "H" + K(radius) + K(taper) + K(jaw) + K(cheek) + K(back) + faceShade;
            if (TryCache(key, out var cached)) return cached;
            const int lon = 32, lat = 22;
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var dirs = new List<Vector3>();
            var tris = new List<int>();
            var shade = new Color(0.86f, 0.74f, 0.78f);
            for (int i = 0; i <= lat; i++)
            {
                float th = i / (float)lat * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = j / (float)lon * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph));
                    verts.Add(HeadShape(d, radius, taper, jaw, cheek, back, faceShade));
                    dirs.Add(d);
                    float k = 0f;
                    if (faceShade)
                    {
                        // 이마: 앞머리가 드리우는 그늘 / 턱 밑: 목으로 이어지는 그늘
                        k = Mathf.SmoothStep(0.12f, 0.34f, d.y) * 0.9f;
                        k = Mathf.Max(k, Mathf.SmoothStep(-0.62f, -0.85f, d.y) * 0.7f);
                    }
                    cols.Add(Color.Lerp(Color.white, shade, k));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b = a + lon + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            var n = m.normals;
            int test = (lat / 2) * (lon + 1);
            if (Vector3.Dot(n[test], verts[test]) < 0)
            {
                for (int i = 0; i < tris.Count; i += 3) { int x = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = x; }
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
            }
            if (faceShade)
            {
                // 피부 두상은 세부 구역마다 부분 모델로 나눈다 (법선은 공유해 이음새 없음)
                var parts = new List<int>[HeadRegions.Length];
                for (int r = 0; r < parts.Length; r++) parts[r] = new List<int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    var c = (dirs[tris[i]] + dirs[tris[i + 1]] + dirs[tris[i + 2]]).normalized;
                    var list = parts[HeadRegion(c)];
                    list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                }
                m.subMeshCount = parts.Length;
                for (int r = 0; r < parts.Length; r++) m.SetTriangles(parts[r], r);
            }
            SmoothSeams(m);
            m.RecalculateBounds();
            return Store(key, m);
        }

        /// <summary>모델 조각 하나를 만든다 (부분 모델이 여럿이면 같은 재질을 모두에 쓴다).</summary>
        public static GameObject MakeMulti(Mesh mesh, Transform parent, Vector3 pos, Quaternion rot, Material mat, string name, string[] subNames)
        {
            var go = Make(mesh, parent, pos, rot, mat, name);
            if (mesh.subMeshCount > 1)
            {
                var mats = new Material[mesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                go.GetComponent<MeshRenderer>().sharedMaterials = mats;
                go.AddComponent<AnatomyTag>().SubParts = subNames;
            }
            return go;
        }

        // ── 치마 ─────────────────────────────

        /// <summary>허리(위)에서 단(아래)으로 퍼지는 주름치마. 단면은 앞뒤로 조금 납작하다.</summary>
        public static Mesh Skirt(float topR, float bottomR, float height, int pleats, float depth, float flatZ)
        {
            string key = "K" + K(topR) + K(bottomR) + K(height) + pleats + K(depth) + K(flatZ);
            if (TryCache(key, out var cached)) return cached;
            int sides = pleats * 4;
            const int rows = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                float rr = Mathf.Lerp(topR, bottomR, Mathf.Pow(t, 0.8f));
                float amp = depth * t;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2f;
                    float wave = Mathf.Abs(Mathf.Sin(a * pleats)) * 2f - 1f; // 각진 주름
                    float rad = rr + amp * wave;
                    verts.Add(new Vector3(Mathf.Sin(a) * rad, -t * height, Mathf.Cos(a) * rad * flatZ));
                }
            }
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * (sides + 1) + k, b = a + sides + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            var n = m.normals;
            int test = (rows / 2) * (sides + 1) + 1;
            var outward = new Vector3(verts[test].x, 0, verts[test].z);
            if (Vector3.Dot(n[test], outward) < 0)
            {
                for (int i = 0; i < tris.Count; i += 3) { int x = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = x; }
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
            }
            SmoothSeams(m);
            m.RecalculateBounds();
            return Store(key, m);
        }

        /// <summary>모델 조각 하나를 만든다.</summary>
        public static GameObject Make(Mesh mesh, Transform parent, Vector3 pos, Quaternion rot, Material mat, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
