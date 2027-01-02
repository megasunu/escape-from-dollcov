using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 마당 담과 허물어진 벽(60번): 막는 네모와 보이는 모양이 맞는지(빈틈과 높이), 겉면이 바깥을 보는지, 면 수와 겉면의 수,
/// 구역마다 다른 담인지, 이어진 담이 한 모습인지, 기댄 물건이 통로와 상자와 싸움의 자리를 비키는지, 지문.
/// </summary>
static class YardWallTests
{
    const int OldFaces = 172, OldRuin = 216;

    static IEnumerable<(LandSurf s, Vector3 a, Vector3 b, Vector3 c, Vector3 n)> Tris(LandMesh m)
    {
        for (int s = 0; s < LandMesh.Surfs; s++)
        {
            var p = m[(LandSurf)s];
            if (p != null) for (int i = 0; i < p.T.Count; i += 3) yield return ((LandSurf)s, p.V[p.T[i]], p.V[p.T[i + 1]], p.V[p.T[i + 2]], p.N[p.T[i]]);
        }
    }

    static int Inside(LandMesh m) => Tris(m).Count(t => { var g = Vector3.Cross(t.b - t.a, t.c - t.a); return !(g.LengthSquared() >= 0f) || g.LengthSquared() > 1e-12f && Vector3.Dot(Vector3.Normalize(g), t.n) < 0f; });

    /// <summary>앞에서 (side 쪽에서) 볼 때 높이 y0~y1, 길이 ±half 안에서 비쳐 보이는 몫.</summary>
    static float Holes(LandMesh m, int side, float half, float y0, float y1)
    {
        var l = Tris(m).Where(t => Vector3.Cross(t.b - t.a, t.c - t.a).Z * side > 1e-7f).ToArray();
        int open = 0, all = 0;
        for (float x = -half; x <= half; x += 0.0437f)
            for (float y = y0; y <= y1; y += 0.0391f)
            {
                all++;
                if (!l.Any(t => Hit(t.a, t.b, t.c, x, y))) open++;
            }
        return open / (float)all;
    }

    static bool Hit(Vector3 a, Vector3 b, Vector3 c, float x, float y)
    {
        float E(Vector3 p, Vector3 q) => (q.X - p.X) * (y - p.Y) - (q.Y - p.Y) * (x - p.X);
        float u = E(a, b), v = E(b, c), w = E(c, a);
        return u >= 0f && v >= 0f && w >= 0f || u <= 0f && v <= 0f && w <= 0f;
    }

    public static void Run(Action<bool, string> check)
    {
        var zones = (MapLayout[])Enum.GetValues(typeof(MapLayout));
        foreach (var zone in zones)
            foreach (var look in YardWalls.LooksOf(zone).Distinct())
            {
                int most = 0, body = 0, draws = 0;
                for (int k = 0; k < 24; k++)
                {
                    var w = new YardWall { Zone = zone, Look = look, Seed = k * 7919 + 3, Left = (YardEnd)(k % 4), Right = (YardEnd)(k / 4 % 4), Hit = k % 5 - 1 > 1 ? 0 : k % 5 - 1, Lean = k % 3 - 1 };
                    LandMesh b = new LandMesh(), t = new LandMesh(), again = new LandMesh();
                    YardWallForms.Body(w, b); YardWallForms.Trim(w, t); YardWallForms.Body(w, again);
                    string id = $"담 {zone} {look} {k}";
                    most = Math.Max(most, b.Faces + t.Faces); body = Math.Max(body, b.Faces); draws = Math.Max(draws, b.Draws);
                    check(Inside(b) == 0 && Inside(t) == 0, $"{id}: 겉면이 안을 봄 {Inside(b)}, {Inside(t)}");
                    check(t.Draws == 1, $"{id}: 잔손질은 겉면 하나에 모임 {t.Draws}");
                    check(b.Faces == again.Faces && Tris(b).Zip(Tris(again), (p, q) => p.a == q.a).All(v => v), $"{id}: 다시 그리면 달라짐");
                    // 막는 높이 1.4m 가운데 윗면 8cm 밑까지는 비치지 않는다
                    if (k % 4 == k / 4 % 4 || k > 15) foreach (int side in new[] { -1, 1 }) { float h = Holes(b, side, 1.96f, 0.06f, 1.32f); check(h < 0.03f, $"{id}: 막힌 자리가 비쳐 보임 {h:P1}"); }
                    float top = Tris(b).Where(q => (look != YardLook.Wired || q.a.Y < 1.44f && q.b.Y < 1.44f && q.c.Y < 1.44f) && Math.Abs(Vector3.Cross(q.b - q.a, q.c - q.a).Y) > 0.0015f).Max(q => Math.Max(q.a.Y, Math.Max(q.b.Y, q.c.Y)));
                    float tip = Tris(b).Max(q => Math.Max(q.a.Y, Math.Max(q.b.Y, q.c.Y))), far = Tris(b).Max(q => Math.Max(Math.Abs(q.a.Z), Math.Max(Math.Abs(q.b.Z), Math.Abs(q.c.Z)))), wide = Tris(b).Max(q => Math.Max(Math.Abs(q.a.X), Math.Max(Math.Abs(q.b.X), Math.Abs(q.c.X))));
                    check(top >= 1.33f && top <= 1.44f && tip <= 1.56f, $"{id}: 윗면 {top:0.00}, 가장 높은 끝 {tip:0.00}");
                    check(far <= 0.22f && wide <= 2.05f, $"{id}: 몸이 막는 네모를 벗어남 {far:0.00}, {wide:0.00}");
                    check(Tris(t).All(q => Math.Abs(q.a.Z) < 0.66f && q.a.Y < 1.45f && Math.Abs(q.a.X) < 2.4f), $"{id}: 잔손질이 담에서 너무 멂");
                }
                check(body <= 225 && most <= YardWallForms.Most + 10, $"담 {zone} {look}: 몸의 면 {body}, 잔손질까지 {most}");
                check(draws <= 3, $"담 {zone} {look}: 겉면 {draws}");
            }
        int ruin = 0, ruinFar = 0;
        foreach (var zone in zones)
            for (int v = 0; v < 8; v++)
            {
                LandMesh near = new LandMesh(), far = new LandMesh();
                YardWallForms.Ruin(zone, v, near, false); YardWallForms.Ruin(zone, v, far, true);
                string id = $"허물어진 벽 {zone} {v}";
                ruin = Math.Max(ruin, near.Faces); ruinFar = Math.Max(ruinFar, far.Faces);
                check(Inside(near) == 0 && Inside(far) == 0, $"{id}: 겉면이 안을 봄");
                check(near.Draws == 2 && far.Draws == 1 && near.Faces <= 250 && far.Faces < near.Faces * 0.85f, $"{id}: 면 {near.Faces} → {far.Faces}, 겉면 {near.Draws}");
                foreach (int side in new[] { -1, 1 }) { float h = Holes(near, side, 2.45f, 0.06f, 2.2f); check(h < 0.03f, $"{id}: 막힌 자리가 비쳐 보임 {h:P1}"); h = Holes(far, side, 2.45f, 0.06f, 2.15f); check(h < 0.03f, $"{id}: 먼 모습이 비쳐 보임 {h:P1}"); }
                check(Tris(near).Max(q => Math.Max(q.a.Y, q.b.Y)) <= 2.46f, $"{id}: 막는 높이보다 높음");
            }
        Console.WriteLine($"허물어진 벽: 면 {OldRuin} → 가장 많게 {ruin} (멀면 {ruinFar}), 겉면 2 → 2 (멀면 1)");

        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new string[maps.Count];
        Parallel.For(0, maps.Count, n => said[n] = Walk(maps[n], check));
        foreach (var s in said) Console.WriteLine(s);
    }

    static string Walk(MapDefinition map, Action<bool, string> check)
    {
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var scars = new ScarRules(plan, map.Layout, map.Id);
        var clock = Stopwatch.StartNew();
        var rules = new YardWalls(plan, map.Layout, scars);
        double ms = clock.Elapsed.TotalMilliseconds;
        var items = plan.Items.Where(i => i.Kind == PlanProp.GardenWall).ToList();
        int faces = 0, trims = 0, hit = 0, lean = 0;
        var looks = new Dictionary<YardLook, int>();
        // 칸마다 더해지는 그물: 예전 담은 벽돌·콘크리트·바위·회벽, 지금은 담마다의 겉면
        var cells = new HashSet<(int, int, LandSurf)>(); var places = new HashSet<(int, int)>(); var before = new HashSet<(int, int, LandSurf)>();
        bool Yard(MapLayout z) => z == MapLayout.Factory || z == MapLayout.Port || z == MapLayout.Snow;
        bool Wild(MapLayout z) => z == MapLayout.Woods || z == MapLayout.Marsh || z == MapLayout.Resort;
        clock.Restart();
        foreach (var i in items)
        {
            var w = rules[i];
            check(YardWalls.LooksOf(w.Zone).Contains(w.Look), $"{map.Id} 담({i.X:0.0},{i.Z:0.0}): 구역에 맞지 않는 {w.Look}");
            looks[w.Look] = looks.TryGetValue(w.Look, out int c) ? c + 1 : 1;
            LandMesh b = new LandMesh(), t = new LandMesh();
            YardWallForms.Body(w, b); YardWallForms.Trim(w, t);
            faces += b.Faces; trims += t.Faces;
            var cell = ((int)Math.Floor(i.X / 50f + 0.5f), (int)Math.Floor(i.Z / 50f + 0.5f));
            places.Add(cell);
            foreach (var s in Wild(w.Zone) ? new[] { LandSurf.Rock, LandSurf.Concrete } : Yard(w.Zone) ? new[] { LandSurf.Concrete } : new[] { LandSurf.Brick, LandSurf.Concrete, LandSurf.Rock }) before.Add((cell.Item1, cell.Item2, s));
            for (int s = 0; s < LandMesh.Surfs; s++) if (b[(LandSurf)s] != null) cells.Add((cell.Item1, cell.Item2, (LandSurf)s));
            if (w.Hit != 0) { hit++; check(w.Lean == 0, $"{map.Id} 담({i.X:0.0},{i.Z:0.0}): 맞은 담에 물건을 기댐"); }
            if (w.Lean != 0)
            {
                lean++;
                double a = i.Yaw * Math.PI / 180.0; float x = i.X + (float)Math.Sin(a) * w.Lean * 0.6f, z = i.Z + (float)Math.Cos(a) * w.Lean * 0.6f;
                check(!plan.Hits(x, z, 0.3f) && !plan.Crates.Any(k => Math.Abs(k.X - x) < 0.6f && Math.Abs(k.Z - z) < 0.6f), $"{map.Id} 담({i.X:0.0},{i.Z:0.0}): 기댈 자리가 막힘");
            }
        }
        double draw = clock.Elapsed.TotalMilliseconds;
        // 곧게 이어진 토막은 같은 모습
        for (int i = 0; i < items.Count; i++)
            for (int k = i + 1; k < items.Count; k++)
            {
                PlanItem p = items[i], q = items[k];
                if (Math.Abs(p.Yaw - q.Yaw) > 1f || Math.Abs(p.X - q.X) + Math.Abs(p.Z - q.Z) > 4.3f) continue;
                double a = p.Yaw * Math.PI / 180.0; float along = Math.Abs((q.X - p.X) * (float)Math.Cos(a) - (q.Z - p.Z) * (float)Math.Sin(a));
                if (along > 3.9f) check(rules[p].Look == rules[q].Look, $"{map.Id} 담({p.X:0.0},{p.Z:0.0}): 이어진 담의 모습이 다름");
            }
        var seen = plan.Items.Where(i => i.Kind == PlanProp.GardenWall || i.Kind == PlanProp.BrokenWall).ToList();
        if (items.Count >= 40) check(looks.Count >= 2, $"{map.Id}: 담이 한 가지뿐");
        if (map.Layout == MapLayout.Downtown) check(looks.Count == 4 && looks[YardLook.Brick] < items.Count / 3, $"도심지의 붉은 벽돌담 {looks.GetValueOrDefault(YardLook.Brick)}/{items.Count}");
        check(cells.Count <= before.Count * 1.1f + 4, $"{map.Id}: 담이 쓰는 겉면 그물 {before.Count} → {cells.Count}");
        check(seal == MapPlan.Seal(plan.Save()), $"{map.Id}: 담을 고르며 설계도가 바뀜");
        check(items.Count == 0 || faces / items.Count <= 200, $"{map.Id}: 담 몸의 면 평균 {faces / Math.Max(1, items.Count)}");
        return $"마당 담 {map.Id}: {items.Count}개 ({string.Join(" ", looks.OrderByDescending(l => l.Value).Select(l => l.Key + ":" + l.Value))}), 늘 그리는 면 {items.Count * OldFaces} → {faces}, 둘레에서만 {trims}, 담이 쓰는 겉면 그물 {before.Count} → {cells.Count} (칸 {places.Count}), 맞은 담 {hit}, 기댈 자리 {lean}, 허물어진 벽 {seen.Count - items.Count}, 고르기 {ms:0}ms, 그리기 {draw:0}ms";
    }
}
