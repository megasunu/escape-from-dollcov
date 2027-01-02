using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Enemies;
using Dollcov.Core.Progress;

/// <summary>가구를 그리는 대신 세모로 펼쳐 면 수와 윗면의 높이, 차지한 자리를 잰다.</summary>
sealed class FurnitureGauge : IFurniturePen
{
    public struct Tri { public float[] P; public Tint C; public Stuff S; }
    public readonly List<Tri> Tris = new List<Tri>();
    public readonly HashSet<Stuff> Stuffs = new HashSet<Stuff>();

    /// <summary>유니티의 오일러 돌림: z, x, y 차례.</summary>
    static float[] Turn(float x, float y, float z, float rx, float ry, float rz)
    {
        const double d = Math.PI / 180.0;
        double cz = Math.Cos(rz * d), sz = Math.Sin(rz * d), cx = Math.Cos(rx * d), sx = Math.Sin(rx * d), cy = Math.Cos(ry * d), sy = Math.Sin(ry * d);
        double x1 = x * cz - y * sz, y1 = x * sz + y * cz, y2 = y1 * cx - z * sx, z2 = y1 * sx + z * cx;
        return new[] { (float)(x1 * cy + z2 * sy), (float)y2, (float)(-x1 * sy + z2 * cy) };
    }

    void Add(float[] a, float[] b, float[] c, Tint t, Stuff s) { Stuffs.Add(s); Tris.Add(new Tri { P = new[] { a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2] }, C = t, S = s }); }

    Func<float, float, float, float[]> Frame(float x, float y, float z, float rx, float ry, float rz)
        => (a, b, c) => { var p = Turn(a, b, c, rx, ry, rz); p[0] += x; p[1] += y; p[2] += z; return p; };

    public void Box(float x, float y, float z, float w, float h, float d, Tint c, Stuff s, float rx, float ry, float rz, float tex)
    {
        var f = Frame(x, y, z, rx, ry, rz);
        var q = new float[8][];
        for (int i = 0; i < 8; i++) q[i] = f(((i & 1) - 0.5f) * w, ((i >> 1 & 1) - 0.5f) * h, ((i >> 2 & 1) - 0.5f) * d);
        foreach (var (a, b, e, g) in new[] { (0, 2, 3, 1), (5, 7, 6, 4), (4, 6, 2, 0), (1, 3, 7, 5), (2, 6, 7, 3), (0, 1, 5, 4) }) { Add(q[a], q[b], q[e], c, s); Add(q[a], q[e], q[g], c, s); }
    }

    public void Cyl(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, Stuff s, float rx, float ry, float rz, Tint? top, bool bottom)
    {
        var f = Frame(x, y, z, rx, ry, rz);
        float[] P(int i, float r, float v) { double a = i * Math.PI * 2 / sides; return f((float)Math.Cos(a) * r, v, (float)Math.Sin(a) * r); }
        float[] lo = f(0, -h * 0.5f, 0), hi = f(0, h * 0.5f, 0);
        for (int i = 0; i < sides; i++)
        {
            Add(P(i, r0, -h * 0.5f), P(i, r1, h * 0.5f), P(i + 1, r0, -h * 0.5f), c, s); Add(P(i, r1, h * 0.5f), P(i + 1, r1, h * 0.5f), P(i + 1, r0, -h * 0.5f), c, s);
            if (r1 > 0.01f) Add(hi, P(i + 1, r1, h * 0.5f), P(i, r1, h * 0.5f), top ?? c, s);
            if (bottom) Add(lo, P(i, r0, -h * 0.5f), P(i + 1, r0, -h * 0.5f), c, s);
        }
    }

    public void Ball(float x, float y, float z, float w, float h, float d, Tint c, Stuff s)
    {
        const int lat = 4, lon = 7;
        float[] P(int i, int k) { double th = i * Math.PI / lat, ph = k % lon * Math.PI * 2 / lon + i % 2 * 0.4; return new[] { x + (float)(Math.Sin(th) * Math.Cos(ph)) * w * 0.5f, y + (float)Math.Cos(th) * h * 0.5f, z + (float)(Math.Sin(th) * Math.Sin(ph)) * d * 0.5f }; }
        for (int i = 0; i < lat; i++)
            for (int k = 0; k < lon; k++)
            {
                if (i > 0) Add(P(i, k), P(i, k + 1), P(i + 1, k), c, s);
                if (i < lat - 1) Add(P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), c, s);
            }
    }

    public void Soft(float x, float y, float z, float w, float h, float d, float bevel, bool puff, Tint c, Stuff s, float rx, float ry, float rz, float tex)
    {
        var f = Frame(x, y, z, rx, ry, rz);
        float[] p = new float[SoftBox.Points * 3], n = new float[SoftBox.Points * 3];
        SoftBox.Fill(w, h, d, bevel, p, n);
        float[] At(int i) => f(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
        for (int i = 0; i < SoftBox.Index.Length; i += 3) Add(At(SoftBox.Index[i]), At(SoftBox.Index[i + 1]), At(SoftBox.Index[i + 2]), c, s);
    }

    public void Sheet(float[] xyz, int nx, int nz, Tint c, Stuff s, bool both)
    {
        float[] P(int i, int k) { int a = (k * (nx + 1) + i) * 3; return new[] { xyz[a], xyz[a + 1], xyz[a + 2] }; }
        for (int k = 0; k < nz; k++)
            for (int i = 0; i < nx; i++)
            {
                Add(P(i, k), P(i, k + 1), P(i + 1, k), c, s); Add(P(i + 1, k), P(i, k + 1), P(i + 1, k + 1), c, s);
                if (both) { Add(P(i, k), P(i + 1, k), P(i, k + 1), c, s); Add(P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), c, s); }
            }
    }

    public void Blade(float x0, float y0, float z0, float x1, float y1, float z1, float sx, float sz, Tint root, Tint tip)
    {
        float[] a = { x0 - sx, y0, z0 - sz }, b = { x0 + sx, y0, z0 + sz }, c = { x1, y1, z1 };
        Add(a, b, c, root, Stuff.Leaf); Add(a, c, b, tip, Stuff.Leaf);
    }

    /// <summary>(x, z) 바로 위에서 내려다볼 때 처음 닿는 높이.</summary>
    public float TopAt(float x, float z)
    {
        float best = float.MinValue;
        foreach (var t in Tris)
        {
            var p = t.P;
            float d = (p[5] - p[8]) * (p[0] - p[6]) + (p[6] - p[3]) * (p[2] - p[8]);
            if (Math.Abs(d) < 1e-9f) continue;
            float u = ((p[5] - p[8]) * (x - p[6]) + (p[6] - p[3]) * (z - p[8])) / d, v = ((p[8] - p[2]) * (x - p[6]) + (p[0] - p[6]) * (z - p[8])) / d;
            if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
            best = Math.Max(best, u * p[1] + v * p[4] + (1f - u - v) * p[7]);
        }
        return best;
    }

    public (float x, float y, float z, float low) Reach()
    {
        float x = 0, y = 0, z = 0, low = 9;
        foreach (var t in Tris) for (int i = 0; i < 9; i += 3) { x = Math.Max(x, Math.Abs(t.P[i])); y = Math.Max(y, t.P[i + 1]); z = Math.Max(z, Math.Abs(t.P[i + 2])); low = Math.Min(low, t.P[i + 1]); }
        return (x, y, z, low);
    }
}

/// <summary>가구의 새 모양: 살림과 쪽지가 얹히고 적이 앉는 윗면의 높이, 충돌 상자 안에 드는지, 모양이 여럿인지, 지도마다의 면 수.</summary>
static class FurnitureTests
{
    /// <summary>예전 모양의 면 수 (물건마다 평균). 여기 있는 것이 새 모양을 가진 가구의 전부다.</summary>
    static readonly Dictionary<PlanProp, int> s_Before = new Dictionary<PlanProp, int>
    {
        { PlanProp.Bed, 72 }, { PlanProp.Bench, 48 }, { PlanProp.Desk, 48 }, { PlanProp.Counter, 24 }, { PlanProp.OpTable, 78 }, { PlanProp.Table, 180 }, { PlanProp.Sofa, 72 }, { PlanProp.Planter, 48 }, { PlanProp.Boxes, 48 },
        { PlanProp.Kitchen, 144 }, { PlanProp.Conveyor, 172 }, { PlanProp.Shelf, 84 }, { PlanProp.Locker, 156 }, { PlanProp.Fridge, 48 }, { PlanProp.Wardrobe, 96 }, { PlanProp.Bookshelf, 245 }, { PlanProp.Screen, 84 },
        // 인형 머리 하나가 엔진의 공 둘(면 768씩)이었다
        { PlanProp.DollRack, 10590 }, { PlanProp.Press, 84 }, { PlanProp.Capsule, 96 }, { PlanProp.Rug, 36 }, { PlanProp.Toilet, 180 }, { PlanProp.Sink, 160 }, { PlanProp.Bathtub, 82 }, { PlanProp.Washer, 190 }, { PlanProp.Television, 104 },
        { PlanProp.SchoolDesk, 138 }, { PlanProp.ServerRack, 456 }, { PlanProp.CashDesk, 60 }, { PlanProp.Workbench, 196 }, { PlanProp.BunkBed, 228 }, { PlanProp.Machine, 238 },
    };
    public static IEnumerable<PlanProp> Kinds => s_Before.Keys;

    /// <summary>
    /// 살림이 얹히는 자리 (RaidClutter 의 s_Tops 와 같은 수). 그쪽을 고치면 여기도 고친다.
    /// </summary>
    static readonly Dictionary<PlanProp, (float y, (float x, float z)[] at)> s_Tops = new Dictionary<PlanProp, (float, (float, float)[])>
    {
        { PlanProp.Table, (0.775f, new[] { (0.32f, 0.12f), (-0.3f, -0.2f), (-0.12f, 0.36f), (0.18f, -0.34f) }) },
        { PlanProp.Desk, (0.795f, new[] { (-0.58f, 0.16f), (0.58f, 0.16f), (0.6f, -0.2f), (-0.58f, -0.2f) }) },
        { PlanProp.Counter, (1.095f, new[] { (-2.6f, 0f), (-1.7f, 0.05f), (-0.8f, -0.05f), (0.3f, 0f), (1.3f, 0.05f), (2.3f, 0f) }) },
        { PlanProp.Kitchen, (0.935f, new[] { (0.02f, 0.1f), (-1.1f, 0f), (0.05f, -0.2f) }) },
        { PlanProp.CashDesk, (0.96f, new[] { (0.05f, 0.05f), (0.78f, 0.12f) }) },
        { PlanProp.Workbench, (0.91f, new[] { (-0.15f, 0.22f), (0.45f, 0.2f), (-0.95f, -0.15f) }) },
        { PlanProp.SchoolDesk, (0.745f, new[] { (-0.15f, -0.25f) }) },
        { PlanProp.Bed, (0.61f, new[] { (0.18f, -0.45f), (-0.2f, 0.25f) }) },
        { PlanProp.Sofa, (0.54f, new[] { (-0.6f, -0.02f), (0.55f, -0.02f) }) },
        { PlanProp.Bench, (0.49f, new[] { (-0.8f, 0f), (0.65f, 0f) }) },
    };

    public static void Run(Action<bool, string> check)
    {
        var kinds = s_Before.Keys.ToList();
        var bad = new List<string>[kinds.Count];
        Parallel.For(0, kinds.Count, i => bad[i] = Shapes(kinds[i]));
        for (int i = 0; i < kinds.Count; i++) check(bad[i].Count == 0, $"가구 모양 {kinds[i]}: {bad[i].Count}가지, {string.Join(" / ", bad[i].Take(4))}");
        check(!new FurnitureForms(new FurnitureGauge()).Body(PlanProp.Car, default), "가구 모양: 가구가 아닌 것은 그리지 않음");
        // 진열대의 물건은 게임 쪽에서 이 높이에 얹는다
        check(FurnitureForms.ShelfBoards.SequenceEqual(new[] { 0.12f, 0.66f, 1.2f, 1.74f }), "가구 모양: 진열대 널의 높이");

        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new string[maps.Count];
        var wrong = new string[maps.Count];
        Parallel.For(0, maps.Count, i => (said[i], wrong[i]) = Count(maps[i]));
        for (int i = 0; i < maps.Count; i++) { check(wrong[i] == null, $"{maps[i].Id} 가구: {wrong[i]}"); Console.WriteLine(said[i]); }
    }

    static List<string> Shapes(PlanProp kind)
    {
        var bad = new List<string>();
        var (w, h, d) = PlanItem.SizeOf(kind);
        var sizes = new HashSet<int>();
        void Fail(string s) { if (bad.Count < 20) bad.Add(s); }
        for (int form = 0; form < 3; form++)
            for (int worn = 0; worn < 2; worn++)
            {
                for (int seed = 0; seed < 24; seed++)
                {
                    var look = new FurnitureLook(form, seed % 4, worn == 1, seed * 7919 + 13);
                    string id = $"[{form}{(worn == 1 ? " 낡음" : "")} 씨앗 {seed}]";
                    var g = new FurnitureGauge();
                    var forms = new FurnitureForms(g);
                    if (!forms.Body(kind, look)) { Fail("모양이 없음"); return bad; }
                    int body = g.Tris.Count;
                    forms.Trim(kind, look);
                    if (seed == 0) sizes.Add((int)(g.Tris.Sum(t => t.P.Sum(q => Math.Abs(q))) * 10f));
                    if (body > (FurnitureLook.Tall(kind) ? 2800 : 1400) || g.Tris.Count > (FurnitureLook.Tall(kind) ? 2800 : 1700)) Fail($"{id} 면 {body}+{g.Tris.Count - body}");
                    var (rx, ry, rz, low) = g.Reach();
                    if (rx > w * 0.5f + 0.1f || rz > d * 0.5f + 0.1f) Fail($"{id} 밖으로 나감 {rx - w * 0.5f:0.00}, {rz - d * 0.5f:0.00}");
                    if (ry > Math.Max(h, 0.14f) + 0.32f || ry < h * 0.78f || low < -0.02f) Fail($"{id} 높이 {low:0.00}~{ry:0.00} (충돌 {h})");
                    foreach (var t in g.Tris) if (t.P.Any(q => float.IsNaN(q) || float.IsInfinity(q)) || t.C.R > 1f || t.C.G > 1f || t.C.B > 1f) { Fail($"{id} 셈할 수 없는 점이나 너무 밝은 색"); break; }

                    // 높이가 top 인 자리: 그 둘레로 솟은 것이 없고, 가운데는 2cm 넘게 꺼지지 않는다
                    void Level(string what, float x, float z, float top, float pad, float sink)
                    {
                        float mid = g.TopAt(x, z);
                        if (mid < top - sink || mid > top + 0.004f) Fail($"{id} {what} ({x}, {z}) 높이 {mid:0.000}, 있어야 할 높이 {top}");
                        foreach (var (a, b) in new[] { (pad, 0f), (-pad, 0f), (0f, pad), (0f, -pad) }) { float y = g.TopAt(x + a, z + b); if (y > top + 0.006f) Fail($"{id} {what} ({x + a:0.00}, {z + b:0.00}) 에 {y:0.000} 이 솟음 (윗면 {top})"); }
                    }
                    if (s_Tops.TryGetValue(kind, out var tops)) foreach (var (x, z) in tops.at) Level("살림", x, z, tops.y, 0.06f, 0.022f);
                    if (NoteLogic.Top(kind, out float nx, out float ny, out float nz)) Level("쪽지", nx, nz, ny, 0.08f, 0.03f);
                }
            }
        // 앉는 자리 (적의 생활): 자리를 정하는 쪽의 높이를 그대로 받아 견준다
        var plan = new MapPlan { Half = 50f };
        plan.Items.Add(new PlanItem(kind, 0f, 0f));
        foreach (var s in LifeSpots.Of(plan).Where(s => s.Act == LifeAct.Sit))
            for (int form = 0; form < 3; form++)
                for (int worn = 0; worn < 2; worn++)
                {
                    var g = new FurnitureGauge();
                    new FurnitureForms(g).Body(kind, new FurnitureLook(form, 1, worn == 1, 5));
                    float y = g.TopAt(s.AtX, s.AtZ);
                    if (Math.Abs(y - s.Height) > 0.02f) Fail($"[{form}] 앉는 자리 ({s.AtX:0.00}, {s.AtZ:0.00}) 높이 {y:0.000}, 적은 {s.Height} 에 앉음");
                }
        if (sizes.Count < 3) Fail($"모양이 {sizes.Count}가지뿐");
        return bad;
    }

    static (string, string) Count(MapDefinition map)
    {
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        long before = 0, after = 0, near = 0;
        int n = 0, worn = 0;
        var looks = new Dictionary<PlanProp, HashSet<int>>();
        var shared = new HashSet<(PlanProp, int)>();
        var sw = Stopwatch.StartNew();
        foreach (var i in plan.Items)
        {
            if (!s_Before.TryGetValue(i.Kind, out int old)) continue;
            n++;
            var home = plan.Buildings.Find(b => i.X > b.X0 && i.X < b.X1 && i.Z > b.Z0 && i.Z < b.Z1);
            var look = FurnitureLook.Of(i, home);
            bool tall = FurnitureLook.Tall(i.Kind);
            if (tall) { look = look.Shared(); shared.Add((i.Kind, look.Key)); }
            if (look.Worn) worn++;
            if (!looks.TryGetValue(i.Kind, out var l)) looks[i.Kind] = l = new HashSet<int>();
            l.Add(look.Form * 8 + look.Tone * 2 + (look.Worn ? 1 : 0));
            var g = new FurnitureGauge();
            var forms = new FurnitureForms(g);
            forms.Body(i.Kind, look);
            before += old; after += g.Tris.Count;
            int body = g.Tris.Count;
            forms.Trim(i.Kind, look);
            near += g.Tris.Count - body;
        }
        string bad = null;
        foreach (var kv in looks) { int c = plan.Items.Count(i => i.Kind == kv.Key); if (kv.Value.Count < Math.Min(c / 3, 5)) bad = $"{kv.Key} {c}개가 {kv.Value.Count}가지 모습뿐"; }
        if (after > before * 1.2) bad = $"면이 {before} 에서 {after} 로 늘어남";
        if (MapPlan.Seal(plan.Save()) != seal) bad = "지문이 바뀜";
        return ($"가구 {map.Id}: {n}개, 면 {before} → {after}, 가까이에서만 {near}, 낡은 것 {worn}, 나눠 쓰는 그물 {shared.Count}, 지문 {seal}", bad);
    }
}
