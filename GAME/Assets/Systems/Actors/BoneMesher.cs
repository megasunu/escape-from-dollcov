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
            BoneMesher.plan = plan;
            var fr = MakeFrame(b, plan.Frame);
            var byTone = new Dictionary<PieceTone, List<CombineInstance>>();
            foreach (var p in plan.Pieces)
            {
                var m = PieceMesh(b, p, fr);
                if (m == null) continue;
                if (!byTone.TryGetValue(p.Tone, out var l)) byTone[p.Tone] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }
            // 색마다 부분 모델을 직접 이어 붙인다 (순서를 확실히 하기 위해)
            tones.Clear();
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var subs = new List<List<int>>();
            foreach (var kv in byTone)
            {
                var tris = new List<int>();
                foreach (var ci in kv.Value)
                {
                    int baseV = verts.Count;
                    verts.AddRange(ci.mesh.vertices);
                    var n = ci.mesh.normals;
                    if (n == null || n.Length != ci.mesh.vertexCount) { ci.mesh.RecalculateNormals(); n = ci.mesh.normals; }
                    norms.AddRange(n);
                    for (int sm = 0; sm < ci.mesh.subMeshCount; sm++)
                        foreach (int i in ci.mesh.GetTriangles(sm)) tris.Add(baseV + i);
                }
                subs.Add(tris);
                tones.Add(kv.Key);
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = b.Name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        static BonePlan plan;

        static Mesh PieceMesh(BoneDef b, Piece p, Frame fr)
        {
            int res = Resolution;
            switch (p.Kind)
            {
                case PieceKind.Ellipsoid:
                    {
                        // 매끈한 계란 모양을 피한다: 뼈 종류에 따라 각지게, 겉면은 울퉁불퉁하게, 짧은뼈는 관절면을 평평하게
                        float box = p.Box, rough = p.Rough;
                        bool shortBone = b.Shape == BoneShape.Short || b.Shape == BoneShape.Sesamoid || ((b.Group == "손" || b.Group == "발") && plan.Frame == PieceFrame.World);
                        if (p.Tone == PieceTone.Dark) { box = 0f; rough = 0f; }
                        if (box < 0f) box = shortBone ? 0.55f : p.Tone == PieceTone.Tooth ? 0.35f : b.Group == "머리뼈" ? 0.15f : 0.25f;
                        if (rough < 0f) rough = p.Tone == PieceTone.Cartilage ? 0.1f : shortBone ? 0.7f : 0.4f;
                        int seed = (p.Landmarks ?? "").GetHashCode() ^ (int)(p.A.X * 9973f) ^ (int)(p.A.Y * 7919f) ^ (int)(p.A.Z * 6007f);
                        return Lump(fr.P(p.A), fr.D(p.R.X, 0, 0), fr.D(0, p.R.Y, 0), fr.D(0, 0, p.R.Z), res, res * 2 / 3, box, rough, seed, shortBone);
                    }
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
                    return SkullRegion(b.Id);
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

        static float SPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

        /// <summary>
        /// 뼈 덩어리: 초타원체(각진 정도 box) + 겉면 울퉁불퉁함(rough) + 짧은뼈는 관절면(±y, ±z 방향)을 평평하게 깎음.
        /// </summary>
        static Mesh Lump(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, int lon, int lat, float box, float rough, int seed, bool facets)
        {
            float e = Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(box));
            var rng = new System.Random(seed);
            // 울퉁불퉁함: 방향에 대한 몇 개의 사인 물결 합
            var waves = new Vector4[5];
            for (int i = 0; i < waves.Length; i++)
            {
                var k = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f).normalized;
                waves[i] = new Vector4(k.x, k.y, k.z, (float)rng.NextDouble() * 6.28f);
            }
            // 관절면: 위·아래와 앞쪽 한 면을 평평하게
            var faces = new List<(Vector3 dir, float cut)>();
            if (facets)
            {
                faces.Add((Vector3.up, 0.72f + (float)rng.NextDouble() * 0.1f));
                faces.Add((Vector3.down, 0.72f + (float)rng.NextDouble() * 0.1f));
                faces.Add((new Vector3((float)rng.NextDouble() - 0.5f, 0, 1f).normalized, 0.8f));
            }
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float th = i / (float)lat * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = j / (float)lon * Mathf.PI * 2f;
                    float st = Mathf.Sin(th), ct = Mathf.Cos(th);
                    var d = new Vector3(SPow(st, e) * SPow(Mathf.Cos(ph), e), SPow(ct, e), SPow(st, e) * SPow(Mathf.Sin(ph), e));
                    var dn = new Vector3(st * Mathf.Cos(ph), ct, st * Mathf.Sin(ph));
                    float scale = 1f;
                    if (rough > 0f)
                    {
                        float nz = 0f;
                        for (int w = 0; w < waves.Length; w++)
                            nz += Mathf.Sin(Vector3.Dot(dn, new Vector3(waves[w].x, waves[w].y, waves[w].z)) * (3f + w * 2.3f) + waves[w].w) / (1f + w * 0.6f);
                        scale += rough * 0.045f * nz;
                    }
                    foreach (var f in faces)
                    {
                        float s = Vector3.Dot(dn, f.dir);
                        if (s > f.cut) scale *= Mathf.Lerp(1f, f.cut / s, 0.85f);
                    }
                    d *= scale;
                    v.Add(c + ax * d.x + ay * d.y + az * d.z);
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
            m.SetVertices(v); m.SetTriangles(t, 0);
            FixWinding(m, c);
            m.RecalculateNormals();
            SmoothDuplicates(m);
            return m;
        }

        /// <summary>같은 자리 정점(극점·이음새)의 법선을 평균낸다.</summary>
        static void SmoothDuplicates(Mesh m)
        {
            var v = m.vertices;
            var n = m.normals;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 200000f), Mathf.RoundToInt(v[i].y * 200000f), Mathf.RoundToInt(v[i].z * 200000f));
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
            if (FixWinding(m, cen)) m.RecalculateNormals();
            return m;
        }

        // ── 조각된 머리뼈 ─────────────────────────────
        // 머리뼈 22개 중 겉으로 보이는 뼈들은 하나의 조각된 곡면(눈확, 앞코구멍, 광대, 관자오목, 눈썹활, 꼭지돌기 …)을
        // 뼈 영역마다 잘라 쓴다. 이음새에서 법선을 공유하므로 봉합선만 외곽선으로 보인다.

        static Dictionary<string, Mesh> s_SkullParts;

        static float G(Vector3 d, Vector3 c, float w)
        {
            float x = (d - c.normalized).sqrMagnitude;
            return Mathf.Exp(-x / (w * w));
        }

        /// <summary>머리뼈 겉면의 한 점 (방향 d, 단위 벡터).</summary>
        public static Vector3 SkullPoint(Vector3 d)
        {
            float r = HumanSkeleton.CraniumRadius;
            var c = U(HumanSkeleton.CraniumCenter);
            var q = new Vector3(d.x * 0.9f, d.y, d.z * 1.1f);
            float front = Mathf.SmoothStep(0.25f, 0.65f, d.z);
            // 바닥: 뒤·옆은 평평하게, 얼굴(앞)은 아래로 이어짐
            if (q.y < -0.3f) q.y = Mathf.Lerp(-0.3f + (q.y + 0.3f) * 0.35f, q.y, front);
            // 얼굴 아래(위턱)는 좁아지고 앞으로 나옴
            float low = Mathf.SmoothStep(-0.05f, -0.75f, d.y) * front;
            q.x *= Mathf.Lerp(1f, 0.66f, low);
            q.z += 0.25f * Mathf.SmoothStep(-0.35f, -0.75f, d.y) * Mathf.SmoothStep(0.3f, 0.8f, d.z);
            float k = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                var o = new Vector3(s * 0.36f, -0.06f, 0.93f).normalized;
                float a = Vector3.Angle(d, o) * Mathf.Deg2Rad;
                k -= 0.36f * Mathf.SmoothStep(0.3f, 0.12f, a);                              // 눈확 (깊은 오목)
                k += 0.035f * Mathf.Exp(-Mathf.Pow((a - 0.31f) / 0.045f, 2f));             // 눈확 테두리
                k += 0.07f * G(d, new Vector3(s * 0.64f, -0.24f, 0.74f), 0.22f);           // 광대
                k -= 0.07f * G(d, new Vector3(s * 0.95f, 0.02f, 0.25f), 0.3f);             // 관자오목
                k += 0.03f * G(d, new Vector3(s * 0.26f, 0.12f, 0.96f), 0.17f);            // 눈썹활
                k += 0.07f * G(d, new Vector3(s * 0.8f, -0.55f, -0.15f), 0.16f);           // 꼭지돌기
                k += 0.02f * G(d, new Vector3(s * 0.6f, 0.65f, -0.2f), 0.3f);              // 마루융기
            }
            if (d.z > 0.6f)
            {
                // 앞코구멍 (배 모양: 아래가 넓음)
                float ex = d.x / 0.085f, ey = (d.y + 0.33f) / (d.y < -0.33f ? 0.1f : 0.14f);
                float e = Mathf.Sqrt(ex * ex + ey * ey);
                k -= 0.22f * Mathf.SmoothStep(1f, 0.55f, e);
            }
            k += 0.04f * G(d, new Vector3(0, -0.12f, 1f), 0.1f);   // 콧등
            k += 0.03f * G(d, new Vector3(0, 0.05f, -1f), 0.25f);  // 뒤통수융기
            return c + q * (r * k);
        }

        /// <summary>머리뼈 곡면의 한 방향이 어느 뼈인가.</summary>
        static string SkullRegionOf(Vector3 d)
        {
            float ax = Mathf.Abs(d.x);
            float s = d.x >= 0f ? 1f : -1f;
            string sfx = d.x >= 0f ? "_r" : "_l";
            var o = new Vector3(s * 0.36f, -0.06f, 0.93f).normalized;
            float a = Vector3.Angle(d, o) * Mathf.Deg2Rad;
            if (a < 0.27f)
            {
                // 눈확 벽: 지붕 이마뼈, 안쪽 벌집뼈·눈물뼈, 바깥 나비뼈·광대뼈, 바닥 위턱뼈
                float dx = s * (d.x - o.x), dy = d.y - o.y;
                if (dy > 0.06f) return "frontal";
                if (dx < -0.07f) return dy > -0.03f ? "ethmoid" : "lacrimal" + sfx;
                if (dx > 0.07f) return dy > 0f ? "sphenoid" : "zygomatic" + sfx;
                return "maxilla" + sfx;
            }
            if (ax < 0.075f && d.y > -0.24f && d.y < 0.0f && d.z > 0.85f) return "nasal" + sfx;
            if (d.y < -0.62f && d.z < 0.45f && d.z > -0.2f && ax < 0.5f) return d.z > 0.2f ? "palatine" + sfx : "sphenoid";
            if (d.z > 0.4f && d.y < -0.08f)
            {
                if (ax > 0.45f && d.y > -0.48f) return "zygomatic" + sfx;
                return "maxilla" + sfx;
            }
            if (ax > 0.72f && d.z > 0.2f && d.z < 0.55f && d.y > -0.35f && d.y < 0.2f) return "sphenoid";
            if (d.z > 0.35f && d.y > -0.08f) return "frontal";
            if (d.y > 0.82f && d.z > 0.12f) return "frontal";
            if (d.z < -0.62f || (d.y < -0.25f && d.z < 0.0f)) return "occipital";
            if (d.y > 0.22f) return "parietal" + sfx;
            return "temporal" + sfx;
        }

        /// <summary>그 뼈의 머리뼈 곡면 조각 (없으면 null).</summary>
        static Mesh SkullRegion(string boneId)
        {
            if (s_SkullParts == null) BuildSkull();
            return s_SkullParts.TryGetValue(boneId, out var m) ? m : null;
        }

        static void BuildSkull()
        {
            s_SkullParts = new Dictionary<string, Mesh>();
            int lon = Mathf.Max(48, Resolution * 4), lat = lon * 2 / 3;
            var v = new List<Vector3>();
            var dirs = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float th = i / (float)lat * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = j / (float)lon * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph));
                    dirs.Add(d);
                    v.Add(SkullPoint(d));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b2 = a + lon + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b2);
                    t.Add(a + 1); t.Add(b2 + 1); t.Add(b2);
                }
            var full = new Mesh { indexFormat = IndexFormat.UInt32 };
            full.SetVertices(v);
            full.SetTriangles(t, 0);
            full.RecalculateNormals();
            int test = (lat / 2) * (lon + 1) + lon / 2;
            if (Vector3.Dot(full.normals[test], v[test] - U(HumanSkeleton.CraniumCenter)) < 0)
            {
                for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
                full.SetTriangles(t, 0);
                full.RecalculateNormals();
            }
            // 이음새 법선 평균
            var n = full.normals;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < v.Count; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 50000f), Mathf.RoundToInt(v[i].y * 50000f), Mathf.RoundToInt(v[i].z * 50000f));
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
            // 뼈마다 삼각형을 나눠 담는다
            var parts = new Dictionary<string, List<int>>();
            for (int i = 0; i < t.Count; i += 3)
            {
                var cd = (dirs[t[i]] + dirs[t[i + 1]] + dirs[t[i + 2]]).normalized;
                string id = SkullRegionOf(cd);
                if (!parts.TryGetValue(id, out var l)) parts[id] = l = new List<int>();
                l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
            }
            foreach (var kv in parts)
            {
                var map = new Dictionary<int, int>();
                var pv = new List<Vector3>();
                var pn = new List<Vector3>();
                var pt = new List<int>();
                foreach (int i in kv.Value)
                {
                    if (!map.TryGetValue(i, out int ni)) { ni = pv.Count; map[i] = ni; pv.Add(v[i]); pn.Add(n[i]); }
                    pt.Add(ni);
                }
                var m = new Mesh { indexFormat = IndexFormat.UInt32, name = "머리뼈 " + kv.Key };
                m.SetVertices(pv);
                m.SetNormals(pn);
                m.SetTriangles(pt, 0);
                m.RecalculateBounds();
                s_SkullParts[kv.Key] = m;
            }
        }

        /// <summary>감는 방향이 안쪽이면 뒤집고 true 를 돌려준다 (법선은 부르는 쪽이 다시 계산).</summary>
        static bool FixWinding(Mesh m, Vector3 center)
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
            if (Vector3.Dot(fn, outward) < 0) { Flip(m); return true; }
            return false;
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
