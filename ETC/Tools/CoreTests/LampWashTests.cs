using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>등불의 빛 지도: 등 앞의 벽은 밝고, 건물 뒤와 실내는 어두운지.</summary>
static class LampWashTests
{
    public static void Run(Action<bool, string> check)
    {
        // 큰 지도와 같은 칸 크기 (720m 를 1024 칸). 칸에 걸치는 자리를 바꿔 가며 본다
        for (int k = 0; k < 8; k++)
        {
            float o = k * 0.09f;
            var b = new PlanBuilding("집", PlanLook.CreamHouse, o, o, 10f + o, 8f + o, 3.2f);
            var w = new LampWash(1024, 720f, new List<PlanBuilding> { b });
            float cx = 5f + o, s = o - 0.15f;
            check(w.Side(cx, s, 0, -1) == 0f, "등이 없으면 어둡다");
            w.Add(cx, o - 3f, 6.5f, 11f, 1f);
            float front = w.Side(cx, s, 0, -1);
            check(front > 0.3f, $"등 앞의 벽이 밝다 ({front})");
            check(w.Side(cx + 3f, s, 0, -1) > 0.2f, "비낀 벽도 밝다");
            check(w.Side(cx, o + 0.15f, 0, 1) < 0.01f, $"벽의 안쪽 면은 어둡다 ({w.Side(cx, o + 0.15f, 0, 1)})");
            check(w.Side(cx, 7.85f + o, 0, -1) < 0.01f, "맞은편 안벽은 어둡다");
            check(w.Side(cx, o + 2f, 0, -1) < 0.01f, "방 가운데 가구도 어둡다");
            check(w.Side(cx, 8.15f + o, 0, 1) < 0.01f, "건물 뒷벽은 어둡다");
            check(w.Side(cx, 9f + o, 0, -1) < 0.01f, "건물 뒤의 담에는 빛이 닿지 않는다");
            check(w.Side(cx, o - 5f, 0, 1) > 0.2f && w.Side(cx, o - 5f, 0, -1) < 0.01f, "담은 등 쪽만 밝다");
            check(w.Side(cx - 13f, s, 0, -1) < 0.01f, "먼 곳은 어둡다");
            w.Add(cx, o - 3f, 6.5f, 11f, 1f);
            w.Add(cx, o - 3f, 6.5f, 11f, 1f);
            check(w.Side(cx, s, 0, -1) <= 1.21f, "등이 겹쳐도 넘치지 않는다");
        }
        // 진짜 지도: 실내로 새지 않는지, 그리는 시간은 얼마인지
        foreach (var map in MapDatabase.All.ToList())
        {
            var m = map.Plan;
            if (m == null) continue;
            var t = Stopwatch.StartNew();
            var w = new LampWash(1024, m.Half * 2f + 20f, m.Buildings);
            foreach (var l in m.Lamps) w.Add(l.X, l.Z, 6.5f, 11f, 1f);
            int fires = 0;
            foreach (var i in m.Items) if (i.Kind == PlanProp.StoneLantern) { w.Add(i.X, i.Z, 1.2f, 4.8f, 0.8f); fires++; }
            t.Stop();
            int leaks = 0;
            foreach (var b in m.Buildings)
            {
                // 등이 실내에 있는 집은 밝은 것이 맞다
                if (m.Items.Exists(i => i.Kind == PlanProp.StoneLantern && i.X > b.X0 && i.X < b.X1 && i.Z > b.Z0 && i.Z < b.Z1)) continue;
                if (m.Lamps.Exists(i => i.X > b.X0 && i.X < b.X1 && i.Z > b.Z0 && i.Z < b.Z1)) continue;
                float x = (b.X0 + b.X1) * 0.5f, z = (b.Z0 + b.Z1) * 0.5f;
                if (w.Side(x, b.Z0 + 0.15f, 0, 1) + w.Side(x, b.Z1 - 0.15f, 0, -1) + w.Side(b.X0 + 0.15f, z, 1, 0) + w.Side(b.X1 - 0.15f, z, -1, 0) > 0.05f) leaks++;
            }
            check(leaks == 0, $"{map.Id} 등불이 실내 벽으로 샘: {leaks}채");
            Console.WriteLine($"빛 지도 {map.Id}: 가로등 {m.Lamps.Count}, 돌등 {fires}, {t.ElapsedMilliseconds}ms");
        }
    }
}
