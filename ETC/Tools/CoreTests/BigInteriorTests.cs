using System;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>큰 건물의 속: 휑하게 비어 있지 않고, 바깥문에서 들어서는 길이 트여 있는지.</summary>
static class BigInteriorTests
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var map in MapDatabase.All.ToList())
        {
            var m = map.Plan;
            if (m == null) continue;
            var solid = m.Items.Where(i => PlanItem.SizeOf(i.Kind).h > 0f).ToList();
            foreach (var b in m.Buildings)
            {
                float area = (b.X1 - b.X0) * (b.Z1 - b.Z0);
                if (area <= 130f) continue;
                int n = solid.Count(i => i.X > b.X0 && i.X < b.X1 && i.Z > b.Z0 && i.Z < b.Z1);
                check(n >= area * 0.05f, $"{map.Id} {b.Name} 안이 휑함 ({(b.X0 + b.X1) * 0.5f}, {(b.Z0 + b.Z1) * 0.5f}): 가구 {n}, 넓이 {area}");
                foreach (var w in b.Walls)
                    foreach (var d in w.Doors)
                    {
                        if (!w.Outer) continue;
                        float into = w.Line < (w.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f ? 1f : -1f;
                        float x = w.AlongX ? d.At : w.Line + into, z = w.AlongX ? w.Line + into : d.At;
                        check(!m.HitsItem(x, z, 0.45f), $"{map.Id} {b.Name} 문 안쪽이 막힘 ({x}, {z})");
                    }
            }
        }
    }
}
