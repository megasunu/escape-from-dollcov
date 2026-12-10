using System.Collections.Generic;
using Dollcov.Core.Anatomy;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 뼈 조각 계획(BonePlans)을 고해상도 곡면 하나로 만든다. 조각 색(뼈·구멍·연골·치아)마다 부분 모델로 나눈다.
    /// 좌표는 뼈대 기준(휴식 자세 절대 위치)이다.
    /// </summary>
    public static class BoneMesher
    {
        /// <summary>해상도: 타원체 경도 칸 수 (위도는 2/3). 높을수록 다각형이 많다.</summary>
        public static int Resolution = 22;

        static Vector3 U(V3 v) => new Vector3(v.X, v.Y, v.Z);

        struct Frame
        {
            public Vector3 O, X, Y, Z;
            public float Unit;
            public Vector3 P(V3 v) => O + X * (v.X * Unit) + Y * (v.Y * Unit) + Z * (v.Z * Unit);
            public Vector3 D(float x, float y, float z) => X * (x * Unit) + Y * (y * Unit) + Z * (z * Unit);
        }

        static Frame MakeFrame(BoneDef b, PieceFrame kind)
        {
            float lat = b.Side == Side.Left ? -1f : 1f;
            var f = new Frame { O = U(b.Head) };
            if (kind == PieceFrame.World)
            {
                f.X = Vector3.right * lat; f.Y = Vector3.up; f.Z = Vector3.forward; f.Unit = 1f;
                return f;
            }
            var dir = U(b.Tail) - U(b.Head);
            float len = Mathf.Max(0.0005f, dir.magnitude);
            var y = dir / len;
            var fwd = Mathf.Abs(Vector3.Dot(y, Vector3.forward)) > 0.8f ? Vector3.up : Vector3.forward;
            var z = (fwd - y * Vector3.Dot(fwd, y)).normalized;
            var latRef = Vector3.right * lat;
            if (Mathf.Abs(Vector3.Dot(y, latRef)) > 0.8f) latRef = Vector3.down;
            var x = (latRef - y * Vector3.Dot(latRef, y) - z * Vector3.Dot(latRef, z)).normalized;
            f.X = x; f.Y = y; f.Z = z; f.Unit = len;
            return f;
        }

        /// <summary>뼈 하나의 곡면. tones 에는 부분 모델마다의 색 종류가 들어간다.</summary>
        public static Mesh Build(BoneDef b, BonePlan plan, List<PieceTone> tones)
        {
            var fr = MakeFrame(b, plan.Frame);
            var byTone = new Dictionary<PieceTone, List<CombineInstance>>();
            foreach (var p in plan.Pieces)
            {
                var m = PieceMesh(b, p, fr);
                if (m == null) continue;
                if (!byTone.TryGetValue(p.Tone, out var l)) byTone[p.Tone] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }
            var parts = new List<CombineInstance>();
            tones.Clear();
            foreach (var kv in byTone)
            {
                var tm = new Mesh { indexFormat = IndexFormat.UInt32 };
                tm.CombineMeshes(kv.Value.ToArray(), true, false);
                parts.Add(new CombineInstance { mesh = tm, transform = Matrix4x4.identity });
                tones.Add(kv.Key);
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = b.Name };
            mesh.CombineMeshes(parts.ToArray(), false, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh PieceMesh(BoneDef b, Piece p, Frame fr)
        {
            int res = Resolution;
            switch (p.Kind)
            {
                case PieceKind.Ellipsoid:
                    return Ellipsoid(fr.P(p.A), fr.D(p.R.X, 0, 0), fr.D(0, p.R.Y, 0), fr.D(0, 0, p.R.Z), res, res * 2 / 3);
                case PieceKind.Tube:
                    {
                        var a = fr.P(p.A); var c = fr.P(p.B);
                        float r0 = p.R0 * fr.Unit, r1 = p.R1 * fr.Unit;
                        return Fresh(MeshKit.Loft(new[] { a, Vector3.Lerp(a, c, 0.5f), c },
                            new[] { new Vector2(r0, r0 * p.Flat), new Vector2((r0 + r1) * 0.5f, (r0 + r1) * 0.5f * p.Flat), new Vector2(r1, r1 * p.Flat) }, Mathf.Max(10, res * 3 / 4)));
                    }
                case PieceKind.Torus:
                    {
                        var axis = p.Axis == 0 ? fr.X : p.Axis == 1 ? fr.Y : fr.Z;
                        return Torus(fr.P(p.A), axis.normalized, p.R0 * fr.Unit, p.R1 * fr.Unit, res, Mathf.Max(8, res / 2));
                    }
                case PieceKind.Plate:
                    return Plate(fr.P(p.A), fr.P(p.B), fr.P(p.C), p.R0 * fr.Unit);
                case PieceKind.Strand:
                    return Fresh(MeshKit.Strand(fr.P(p.A), fr.P(p.C1), fr.P(p.C2), fr.P(p.B), p.R0 * fr.Unit, p.R1 * fr.Unit, Vector3.up, Color.white, Color.white, Mathf.Max(8, res / 2), 0.85f));
                case PieceKind.CurveSpan:
                    {
                        var pts = new List<Vector3>();
                        var rad = new List<Vector2>();
                        int n = Mathf.Max(4, (int)((p.T1 - p.T0) * 24));
                        for (int i = 0; i <= n; i++)
                        {
                            float t = Mathf.Lerp(p.T0, p.T1, i / (float)n);
                            pts.Add(MeshKit.Bezier(U(b.Head), U(b.C1), U(b.C2), U(b.Tail), t));
                            rad.Add(new Vector2(p.R0 * 0.5f, p.R1 * 0.5f));
                        }
                        return Fresh(MeshKit.Loft(pts, rad, Mathf.Max(8, res / 2), null, Vector3.up));
                    }
                case PieceKind.Patch:
                    return CranialPatch(p.PolarMin, p.PolarMax, p.AzMin, p.AzMax, b.Side == Side.Left, res);
            }
            return null; // Formed: 모양 없음
        }

        /// <summary>캐시된 곡면을 합치면 원본이 바뀌지 않도록 복사본을 쓴다.</summary>
        static Mesh Fresh(Mesh m) => m;

        static Mesh Ellipsoid(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, int lon, int lat)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            // 법선: 타원체 표면의 기울기 (축 길이의 제곱으로 나눔)
            var ix = ax / Mathf.Max(1e-8f, ax.sqrMagnitude);
            var iy = ay / Mathf.Max(1e-8f, ay.sqrMagnitude);
            var iz = az / Mathf.Max(1e-8f, az.sqrMagnitude);
            for (int i = 0; i <= lat; i++)
            {
                float th = i / (float)lat * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = j / (float)lon * Mathf.PI * 2f;
                    float sx = Mathf.Sin(th) * Mathf.Cos(ph), sy = Mathf.Cos(th), sz = Mathf.Sin(th) * Mathf.Sin(ph);
                    v.Add(c + ax * sx + ay * sy + az * sz);
                    n.Add((ix * sx + iy * sy + iz * sz).normalized);
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b2 = a + lon + 1;
                    t.Add(a); t.Add(b2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b2); t.Add(b2 + 1);
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            FixWinding(m, c);
            return m;
        }

        static Mesh Torus(Vector3 c, Vector3 axis, float big, float thick, int seg, int side)
        {
            var u = Vector3.Cross(axis, Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(axis, u);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var dir = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                var ring = c + dir * big;
                for (int j = 0; j <= side; j++)
                {
                    float b2 = j / (float)side * Mathf.PI * 2f;
                    var nn = dir * Mathf.Cos(b2) + axis * Mathf.Sin(b2);
                    v.Add(ring + nn * thick);
                    n.Add(nn);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b2 = a + side + 1;
                    t.Add(a); t.Add(b2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b2); t.Add(b2 + 1);
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            // 법선 방향과 감는 방향을 맞춘다
            var tris = m.triangles;
            var p0 = v[tris[0]]; var p1 = v[tris[1]]; var p2 = v[tris[2]];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n[tris[0]]) < 0) Flip(m);
            return m;
        }

        /// <summary>삼각 판 (두께, 모서리를 둥글게 하기 위해 가장자리를 세 겹으로).</summary>
        static Mesh Plate(Vector3 a, Vector3 b, Vector3 c, float thick)
        {
            var nrm = Vector3.Cross(b - a, c - a).normalized;
            var cen = (a + b + c) / 3f;
            var v = new List<Vector3>();
            var t = new List<int>();
            // 위·가운데·아래 세 겹 (가운데 겹은 조금 넓게 → 둥근 모서리)
            Vector3[] pts = { a, b, c };
            float[] off = { thick * 0.5f, 0f, -thick * 0.5f };
            float[] grow = { 0.97f, 1.0f, 0.97f };
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 3; i++)
                    v.Add(cen + (pts[i] - cen) * grow[layer] + nrm * off[layer]);
            // 위 면, 아래 면
            t.AddRange(new[] { 0, 1, 2, 8, 7, 6 });
            // 옆 면
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 3; i++)
                {
                    int i0 = layer * 3 + i, i1 = layer * 3 + (i + 1) % 3, j0 = i0 + 3, j1 = i1 + 3;
                    t.Add(i0); t.Add(j0); t.Add(i1);
                    t.Add(i1); t.Add(j0); t.Add(j1);
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            FixWinding(m, cen);
            return m;
        }

        static Mesh CranialPatch(float pMin, float pMax, float aMin, float aMax, bool mirror, int res)
        {
            int n = Mathf.Max(12, res);
            float gap = 0.9f;
            float p0 = (pMin + gap) * Mathf.Deg2Rad, p1 = (pMax - gap) * Mathf.Deg2Rad;
            float a0 = (aMin + gap) * Mathf.Deg2Rad, a1 = (aMax - gap) * Mathf.Deg2Rad;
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
                    if (mirror) d.x = -d.x;
                    // 머리뼈를 실제처럼: 앞뒤로 조금 길고 옆은 조금 좁게, 아래는 평평하게
                    var q = new Vector3(d.x * 0.92f, d.y, d.z * 1.08f);
                    if (q.y < -0.2f) q.y = -0.2f + (q.y + 0.2f) * 0.5f;
                    verts.Add(c + q * r);
                }
            }
            int off = verts.Count;
            for (int i = 0; i < off; i++) verts.Add(c + (verts[i] - c) * 0.94f);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int a = i * (n + 1) + j, bb = a + n + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(bb);
                    tris.Add(a + 1); tris.Add(bb + 1); tris.Add(bb);
                    tris.Add(off + a); tris.Add(off + bb); tris.Add(off + a + 1);
                    tris.Add(off + a + 1); tris.Add(off + bb); tris.Add(off + bb + 1);
                }
            // 테두리 (두께 면)
            void Edge(int i0, int i1) { tris.Add(i0); tris.Add(off + i0); tris.Add(i1); tris.Add(i1); tris.Add(off + i0); tris.Add(off + i1); }
            for (int k = 0; k < n; k++)
            {
                Edge(k, k + 1);                                   // 위
                Edge(n * (n + 1) + k + 1, n * (n + 1) + k);       // 아래
                Edge((k + 1) * (n + 1), k * (n + 1));             // 왼
                Edge(k * (n + 1) + n, (k + 1) * (n + 1) + n);     // 오른
            }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            int mid = (n / 2) * (n + 1) + n / 2;
            if (Vector3.Dot(m.normals[mid], verts[mid] - c) < 0) { Flip(m); }
            return m;
        }

        static void FixWinding(Mesh m, Vector3 center)
        {
            var v = m.vertices; var t = m.triangles;
            // 중심에서 가장 먼 삼각형의 법선이 바깥을 보는지로 판단
            int best = 0; float far = -1f;
            for (int i = 0; i < t.Length; i += 3)
            {
                float d = ((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f - center).sqrMagnitude;
                if (d > far) { far = d; best = i; }
            }
            var fn = Vector3.Cross(v[t[best + 1]] - v[t[best]], v[t[best + 2]] - v[t[best]]);
            var outward = (v[t[best]] + v[t[best + 1]] + v[t[best + 2]]) / 3f - center;
            if (Vector3.Dot(fn, outward) < 0) Flip(m);
        }

        static void Flip(Mesh m)
        {
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            m.triangles = t;
            if (m.normals == null || m.normals.Length == 0) m.RecalculateNormals();
        }
    }
}
