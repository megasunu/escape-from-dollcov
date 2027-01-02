using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 탈출 지점의 생김새(50번): 이름마다 갈래가 맞는지, 열린 모습과 닫힌 모습이 등과 그물로 구별되는지, 고리 안과 걸어 드는 길이 비었는지,
/// 덩치 큰 것이 걷는 자리에 없는지, 겉면이 바깥을 보는지, 면과 그리는 횟수, 담장의 틈, 지문.
/// </summary>
static class ExitTests
{
    static IEnumerable<LandMesh.Part> Parts(LandMesh m) { for (int s = 0; s < LandMesh.Surfs; s++) if (m[(LandSurf)s] != null) yield return m[(LandSurf)s]; }

    static string Where;
    static int Inside(LandMesh m)
    {
        int bad = 0;
        foreach (var p in Parts(m))
            for (int i = 0; i < p.T.Count; i += 3)
            {
                Vector3 a = p.V[p.T[i]], b = p.V[p.T[i + 1]], c = p.V[p.T[i + 2]], n = p.N[p.T[i]] + p.N[p.T[i + 1]] + p.N[p.T[i + 2]], g = Vector3.Cross(b - a, c - a);
                if (!(g.LengthSquared() >= 0f) || g.LengthSquared() > 1e-10f && !(Vector3.Dot(Vector3.Normalize(g), n) > -0.01f)) { bad++; Where = $"{a.X:0.0} {a.Y:0.0} {a.Z:0.0} {c.X:0.0} {c.Y:0.0} {c.Z:0.0} n {n.X:0.0} {n.Y:0.0} {n.Z:0.0}"; }
            }
        return bad;
    }

    public static void Run(Action<bool, string> check)
    {
        var kinds = new SortedDictionary<ExitKind, int>();
        foreach (var map in MapDatabase.All)
        {
            var plan = map.Plan;
            if (plan == null) continue;
            string seal = MapPlan.Seal(plan.Save());
            int most = 0, far = 0, draws = 0, count = 0;
            foreach (var e in plan.Exits)
            {
                var s = ExitRules.SpotOf(plan, e, map.Layout);
                string id = $"탈출 지점 {map.Id} {e.Id}({e.Name})";
                kinds[s.Kind] = kinds.TryGetValue(s.Kind, out int had) ? had + 1 : 1;
                count++;
                check(s.Kind != ExitKind.Trail || new[] { "산길", "길", "골짜기", "등산로", "산책로" }.Any(e.Name.Contains), id + ": 이름에 맞는 갈래 " + s.Kind);
                foreach (bool open in new[] { true, false })
                {
                    string t = id + (open ? " 열림" : " 닫힘");
                    var d = ExitForms.Draw(s, open); var f = ExitForms.Draw(s, open, true);
                    most = Math.Max(most, d.Mesh.Faces); draws = Math.Max(draws, d.Mesh.Draws); far = Math.Max(far, f.Mesh.Faces);
                    check(d.Mesh.Faces > 500 && d.Mesh.Faces < 5600, $"{t}: 면 {d.Mesh.Faces}"); check(d.Mesh.Draws <= 4, $"{t}: 겉면 {d.Mesh.Draws}");
                    check(f.Mesh.Draws == 1 && f.Mesh.Faces < 1900 && f.Mesh.Faces < d.Mesh.Faces * 0.85f, $"{t}: 먼 모습 {d.Mesh.Faces} → {f.Mesh.Faces}, 겉면 {f.Mesh.Draws}");
                    check(open == d.Lamps.Count > 2 && open | d.Lamps.Count == 0, $"{t}: 켜진 등 {d.Lamps.Count}"); check(open || d.Plumes.Count == 0, t + ": 닫힌 곳에는 불과 김이 없음");
                    check(Inside(d.Mesh) == 0 && Inside(f.Mesh) == 0, $"{t}: 겉면이 안을 봄 {Inside(d.Mesh)}, {Inside(f.Mesh)} {Where}");
                    // 고리 안과 들어오는 길은 비었다 (바닥의 칠과 막는 기둥만 빼고)
                    double a = s.Yaw * Math.PI / 180; var pole = new Vector2(3.2f * (float)Math.Cos(a), 3.2f * (float)Math.Sin(a));
                    int ring = 0, bulk = 0; var worst = Vector3.Zero;
                    foreach (var p in Parts(d.Mesh))
                        for (int i = 0; i < p.T.Count; i += 3)
                        {
                            Vector3 x = p.V[p.T[i]], y = p.V[p.T[i + 1]], z = p.V[p.T[i + 2]];
                            foreach (var q in new[] { x, y, z, (x + y + z) / 3f })
                            {
                                if (q.Y < 0.25f || q.Y > 1.9f || Vector2.Distance(new Vector2(q.X, q.Z), pole) < 0.4f) continue;
                                if (q.X * q.X + q.Z * q.Z < 3.45f * 3.45f || q.Z < 0f && Math.Abs(q.X) < 2.5f) { ring++; worst = q; }
                            }
                            // 걷는 자리에는 가는 것과 낮은 것만: 허리 높이를 덮는 큰 면이 없다 (문을 지나는 수송기의 짐칸, 광장의 지하철 지붕 밑, 예배당 벽의 나지막한 문은 뺀다)
                            if (s.Kind == ExitKind.Plane || s.Kind == ExitKind.Subway || s.Kind == ExitKind.Crypt) continue;
                            float lo = Math.Min(x.Y, Math.Min(y.Y, z.Y)), hi = Math.Max(x.Y, Math.Max(y.Y, z.Y)), wide = Math.Max((x - y).Length(), Math.Max((y - z).Length(), (z - x).Length())), area = Vector3.Cross(y - x, z - x).Length() * 0.5f;
                            if (Math.Max(x.Z, Math.Max(y.Z, z.Z)) < s.Wall - 1.7f && lo < 1.5f && hi > 0.5f && area > 0.5f) { bulk++; worst = x; }
                        }
                    check(ring == 0, $"{t}: 고리와 들어오는 길에 걸리는 점 {ring} ({worst.X:0.0}, {worst.Y:0.0}, {worst.Z:0.0})"); check(bulk == 0, $"{t}: 걷는 자리의 큰 면 {bulk} ({worst.X:0.0}, {worst.Y:0.0}, {worst.Z:0.0})");
                }
                var again = ExitForms.Draw(s, true);
                check(Parts(again.Mesh).Zip(Parts(ExitForms.Draw(s, true).Mesh), (a, b) => a.V.SequenceEqual(b.V) && a.T.SequenceEqual(b.T)).All(q => q), id + ": 다시 그려도 같음");
            }
            int gaps = 0;
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                float to = -1e9f;
                foreach (var g in ExitRules.Gaps(plan, map.Layout, yaw)) { gaps++; check(g.at - g.half > to && Math.Abs(g.at) + g.half < plan.Half, $"{map.Id} 담장의 틈 {yaw} {g.at} 이 겹치거나 모서리를 넘지 않음"); to = g.at + g.half; }
            }
            check(MapPlan.Seal(plan.Save()) == seal, map.Id + " 탈출 지점의 모습이 설계도를 바꾸지 않음 (지문)");
            Console.WriteLine($"탈출 지점 {map.Id}: {count}곳, 담장의 틈 {gaps}, 가까이 면 최대 {most} 겉면 최대 {draws}, 멀 때 면 최대 {far} 겉면 1, 지문 {seal}");
        }
        Console.WriteLine("탈출 지점의 갈래: " + string.Join(" ", kinds.Select(k => k.Key + " " + k.Value)));
        check(kinds.Count == Enum.GetValues(typeof(ExitKind)).Length, "탈출 지점의 갈래를 모두 씀 " + kinds.Count);
    }
}
