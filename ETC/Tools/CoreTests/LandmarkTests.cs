using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Progress;

/// <summary>
/// 큰 건축물(44번): 사람이 부딪칠 높이에서 제 네모를 벗어나지 않는지, 겉면이 바깥을 보는지, 먼 모습이 가볍고 윤곽이 같은지,
/// 지도마다 빛깔이 다른지, 다시 그려도 같은지, 밑으로 지나다니는 지붕이 머리에 닿지 않는지, 지도마다의 면과 그리는 물체 수, 지문.
/// </summary>
static class LandmarkTests
{
    /// <summary>예전 모양의 면 수와 그리는 물체 수 (옛 코드의 도형을 세어 적었다. 석상은 머리가 공 하나였다).</summary>
    static readonly Dictionary<PlanProp, (int faces, int draws)> s_Old = new Dictionary<PlanProp, (int, int)>
    {
        [PlanProp.Tank] = (604, 2), [PlanProp.Billboard] = (272, 2), [PlanProp.WaterTower] = (704, 1), [PlanProp.RadioTower] = (1016, 1), [PlanProp.JungleGym] = (408, 1), [PlanProp.BoardingStairs] = (572, 1), [PlanProp.ControlTower] = (488, 2),
        [PlanProp.RadarDish] = (262, 2), [PlanProp.Carousel] = (2106, 4), [PlanProp.FerrisWheel] = (1412, 11), [PlanProp.Lighthouse] = (790, 4), [PlanProp.Windmill] = (496, 6), [PlanProp.SlideTower] = (776, 3), [PlanProp.LiftPylon] = (560, 2),
        [PlanProp.Obelisk] = (152, 3), [PlanProp.CoalBunker] = (380, 2), [PlanProp.FuelCanopy] = (174, 3), [PlanProp.Gazebo] = (162, 4), [PlanProp.MovieScreen] = (372, 3),
        [PlanProp.Crane] = (180, 1), [PlanProp.WatchTower] = (252, 1), [PlanProp.Kiln] = (60, 3), [PlanProp.Chimney] = (48, 1), [PlanProp.Swing] = (132, 2), [PlanProp.Slide] = (144, 1), [PlanProp.BusStop] = (120, 3), [PlanProp.Statue] = (816, 2), [PlanProp.Fountain] = (192, 0),
    };
    static readonly PlanProp[] s_Kinds = ((PlanProp[])Enum.GetValues(typeof(PlanProp))).Where(LandmarkForms.Has).ToArray();
    static readonly MapLayout[] s_Zones = (MapLayout[])Enum.GetValues(typeof(MapLayout));

    static IEnumerable<LandMesh.Part> Parts(LandMesh m) { for (int s = 0; s < LandMesh.Surfs; s++) if (m[(LandSurf)s] != null) yield return m[(LandSurf)s]; }

    static (Vector3 lo, Vector3 hi) Reach(LandMesh m)
    {
        Vector3 lo = new Vector3(1e9f), hi = new Vector3(-1e9f);
        foreach (var p in Parts(m)) foreach (var v in p.V) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
        return (lo, hi);
    }

    static Vector3 Average(LandMesh m)
    {
        var sum = Vector3.Zero; int n = 0;
        foreach (var p in Parts(m)) foreach (var c in p.C) { sum += new Vector3(c.R, c.G, c.B); n++; }
        return sum / n;
    }

    /// <summary>법선과 세모의 감긴 쪽이 어긋나거나 수가 아닌 점이 있는 면의 수.</summary>
    static int Inside(LandMesh m)
    {
        int bad = 0;
        foreach (var p in Parts(m))
            for (int i = 0; i < p.T.Count; i += 3)
            {
                Vector3 a = p.V[p.T[i]], b = p.V[p.T[i + 1]], c = p.V[p.T[i + 2]], n = p.N[p.T[i]] + p.N[p.T[i + 1]] + p.N[p.T[i + 2]], g = Vector3.Cross(b - a, c - a);
                if (!(g.LengthSquared() >= 0f) || !(n.LengthSquared() > 0.5f) || g.LengthSquared() > 1e-12f && Vector3.Dot(Vector3.Normalize(g), n) < 0f) bad++;
            }
        return bad;
    }

    public static void Run(Action<bool, string> check)
    {
        int meshes = 0;
        foreach (var kind in s_Kinds)
        {
            var (w, h, d) = PlanItem.SizeOf(kind);
            var tones = new HashSet<string>();
            foreach (var zone in s_Zones)
                for (int v = 0; v < 4; v++)
                    for (int part = 0; part < (LandmarkForms.Spins(kind) ? 2 : 1); part++)
                    {
                        string id = $"건축물 {kind} {zone} {v}{(part == 1 ? " 도는 부분" : "")}";
                        LandMesh near = new LandMesh(), far = new LandMesh(), again = new LandMesh();
                        LandmarkForms.Draw(kind, zone, v, near, false, part == 1); LandmarkForms.Draw(kind, zone, v, far, true, part == 1);
                        meshes++;
                        check(near.Faces > 60 && near.Faces < 4600, $"{id}: 면 {near.Faces}");
                        check(far.Draws == 1 && (far.Faces < near.Faces * 0.8f || kind == PlanProp.Fountain), $"{id}: 먼 모습의 면 {near.Faces} → {far.Faces}, 겉면 {far.Draws}");
                        int whole = Enumerable.Range(0, LandMesh.Surfs).First(s => far[(LandSurf)s] != null);
                        check(near[(LandSurf)whole] != null, $"{id}: 먼 모습을 걸 겉면이 가까운 모습에도 있음");
                        check(Inside(near) == 0 && Inside(far) == 0, $"{id}: 겉면이 안을 봄 {Inside(near)}, {Inside(far)}");
                        var (lo, hi) = Reach(near); var (flo, fhi) = Reach(far);
                        check(Vector3.Distance(lo, flo) < 0.45f && Vector3.Distance(hi, fhi) < 0.45f, $"{id}: 먼 모습의 윤곽이 다름 {flo - lo} {fhi - hi}");
                        check(lo.Y > -0.02f || kind == PlanProp.CoalBunker, $"{id}: 땅속으로 (쏟아진 석탄 더미만 밑이 묻힌다) {lo.Y:0.00}");
                        // 사람 키 안쪽에서는 막는 네모를 거의 벗어나지 않는다 (밑으로 지나다니는 지붕은 머리 위)
                        float over = 0f, low = 99f;
                        foreach (var p in Parts(near)) foreach (var q in p.V) if (q.Y < 2f) { over = Math.Max(over, Math.Max(Math.Abs(q.X) - w * 0.5f, Math.Abs(q.Z) - d * 0.5f)); if (q.Y > 0.15f) low = Math.Min(low, q.Y); }
                        if (kind == PlanProp.Crane) over = CraneFeet(near);
                        if (h <= 0f && kind != PlanProp.Crane) { foreach (var p in Parts(near)) foreach (var q in p.V) if (q.Y > 0.15f) low = Math.Min(low, q.Y); check(low > 2.6f, $"{id}: 지붕이 낮음 {low:0.00}"); }
                        else check(over < 0.22f, $"{id}: 막는 네모 밖으로 {over:0.00}m 나감");
                        if (v == 0 && part == 0) { var t = Average(near); tones.Add($"{t.X:0.00} {t.Y:0.00} {t.Z:0.00}"); }
                        if (v == 1 && zone == MapLayout.Woods) { LandmarkForms.Draw(kind, zone, v, again, false, part == 1); check(Parts(near).Zip(Parts(again), (a, b) => a.V.SequenceEqual(b.V) && a.T.SequenceEqual(b.T)).All(x => x), id + ": 다시 그려도 같음"); }
                    }
            check(tones.Count >= 5, $"건축물 {kind}: 지도마다 다른 빛깔 {tones.Count}");
        }
        foreach (var zone in s_Zones)
        {
            LandMesh near = new LandMesh(), far = new LandMesh(), wall = new LandMesh(), box = new LandMesh();
            LandmarkForms.Belfry(near, zone, 1.6f, false); LandmarkForms.Belfry(far, zone, 1.6f, true); LandmarkForms.Parapet(wall, zone, 9f, 3); LandmarkForms.Cabin(box, zone, 1, false);
            check(near.Faces < 1100 && far.Faces < 520 && far.Draws == 1 && near[LandSurf.Plaster] != null, $"종루 {zone}: 면 {near.Faces} → {far.Faces}");
            check(wall.Faces < 900, $"돌다리 난간 {zone}: 면 {wall.Faces}"); check(Inside(near) + Inside(far) + Inside(wall) + Inside(box) == 0, $"종루와 난간 {zone}: 겉면이 안을 봄 {Inside(near)} {Inside(far)} {Inside(wall)} {Inside(box)}");
        }
        Console.WriteLine($"건축물: 종류 {s_Kinds.Length}, 살펴본 그물 {meshes}");
    }

    /// <summary>기중기는 다리 넷만 막는다: 2m 아래의 점이 가장 가까운 다리 받침(0.8m)을 벗어난 거리.</summary>
    static float CraneFeet(LandMesh m)
    {
        float over = 0f;
        foreach (var p in Parts(m)) foreach (var q in p.V) if (q.Y < 2f) over = Math.Max(over, Math.Max(Math.Abs(Math.Abs(q.X) - 3.5f), Math.Abs(Math.Abs(q.Z) - 2.5f)) - 0.4f);
        return over;
    }

    /// <summary>지도마다 면과 그리는 물체의 전후. 가까운 것은 둘레 36m 에서 가장 많은 자리를 찾는다.</summary>
    public static void Maps(Action<bool, string> check)
    {
        foreach (var map in MapDatabase.All)
        {
            var plan = map.Plan;
            if (plan == null) continue;
            string seal = MapPlan.Seal(plan.Save());
            var made = new Dictionary<(PlanProp, MapLayout, int), (int near, int far, int nd, int fd)>();
            var at = new List<(float x, float z, int old, int od, int near, int nd, int far, int fd, float r)>();
            var counts = new SortedDictionary<PlanProp, int>();
            foreach (var i in plan.Items)
            {
                if (!LandmarkForms.Has(i.Kind)) continue;
                counts[i.Kind] = counts.TryGetValue(i.Kind, out int n) ? n + 1 : 1;
                var zone = plan.LayoutAt(i.X, i.Z, map.Layout);
                int v = Math.Abs((int)Math.Round(i.X * 7f) * 31 + (int)Math.Round(i.Z * 7f) * 17) % 4;
                if (!made.TryGetValue((i.Kind, zone, v), out var q))
                {
                    LandMesh a = new LandMesh(), b = new LandMesh(); LandmarkForms.Draw(i.Kind, zone, v, a); LandmarkForms.Draw(i.Kind, zone, v, b, true);
                    q = (a.Faces, b.Faces, a.Draws, 1);
                    if (LandmarkForms.Spins(i.Kind)) { a = new LandMesh(); b = new LandMesh(); LandmarkForms.Draw(i.Kind, zone, v, a, false, true); LandmarkForms.Draw(i.Kind, zone, v, b, true, true); q = (q.near + a.Faces, q.far + b.Faces, q.nd + a.Draws, 2); }
                    if (i.Kind == PlanProp.FerrisWheel) { a = new LandMesh(); b = new LandMesh(); LandmarkForms.Cabin(a, zone, 0, false); LandmarkForms.Cabin(b, zone, 0, true); q = (q.near + 8 * a.Faces, q.far + 8 * b.Faces, q.nd + 8, 10); }
                    if (i.Kind == PlanProp.Fountain) q = (q.near, q.near, 0, 0);   // 소품 그물에 합친다
                    made[(i.Kind, zone, v)] = q;
                }
                var (of, od) = s_Old[i.Kind]; var (w, _, d) = PlanItem.SizeOf(i.Kind);
                at.Add((i.X, i.Z, of, od, q.near, q.nd, q.far, q.fd, FarDetail.Range + Math.Max(w, d) * 0.5f));
            }
            int old = at.Sum(t => t.old), oldDraws = at.Sum(t => t.od), worst = 0, wd = 0; float wx = 0f, wz = 0f;
            foreach (var c in at)
            {
                int f = 0, dr = 0;
                foreach (var t in at) { bool near = (t.x - c.x) * (t.x - c.x) + (t.z - c.z) * (t.z - c.z) < t.r * t.r; f += near ? t.near : t.far; dr += near ? t.nd : t.fd; }
                if (f > worst) { worst = f; wx = c.x; wz = c.z; } wd = Math.Max(wd, dr);
            }
            int farAll = at.Sum(t => t.far), farDraws = at.Sum(t => t.fd);
            check(farAll < old && worst < old * 1.35f + 12000, $"{map.Id} 건축물의 면: 예전 {old} → 멀 때 {farAll}, 가장 많을 때 {worst}");
            check(farDraws <= oldDraws && wd <= oldDraws * 1.1f, $"{map.Id} 건축물의 그리는 물체: 예전 {oldDraws} → 멀 때 {farDraws}, 가장 많을 때 {wd}");
            check(MapPlan.Seal(plan.Save()) == seal, map.Id + " 건축물이 설계도를 바꾸지 않음 (지문)");
            Console.WriteLine($"건축물 {map.Id}: {at.Count}개, 면 {old} → {farAll}~{worst} (가장 많은 자리 {wx:0}, {wz:0}), 그리는 물체 {oldDraws} → {farDraws}~{wd}, 그물 {made.Count}벌, 다리 {plan.Bridges.Count(b => b.Stone)}, 지문 {seal}");
            Console.WriteLine("  " + string.Join(" ", counts.Select(c => c.Key + " " + c.Value)));
        }
    }
}
