using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;

/// <summary>설계도의 칸별 찾기(길·철로·포장·얼음·비워 둔 자리)가 목록을 모두 훑은 답과 같은지. 어긋나면 소품 자리가 밀려 미리 지은 길을 못 쓴다.</summary>
static class PlanLookup
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var m in MapDatabase.All)
        {
            var p = m.Plan;
            if (p == null) continue;
            var rng = new Random(5);
            int bad = 0;
            void Same(bool got, List<PlanRoad> all, float x, float z, float r) { if (got != all.Exists(q => q.Contains(x, z, r))) bad++; }
            for (int i = 0; i < 6000; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * (p.Half * 2f + 40f), z = ((float)rng.NextDouble() - 0.5f) * (p.Half * 2f + 40f);
                // 넷에 하나는 여유(4m)보다 큰 반지름, 길 가장자리에 딱 붙은 자리도 섞는다
                float r = i % 4 == 0 ? (float)rng.NextDouble() * 9f : (float)rng.NextDouble() * 4.5f - 0.5f;
                if (i % 5 == 0 && p.Roads.Count > 0) { var q = p.Roads[rng.Next(p.Roads.Count)]; x = q.X1 + r; z = q.Z0 + (float)rng.NextDouble() * (q.Z1 - q.Z0); }
                Same(p.OnRoad(x, z, r), p.Roads, x, z, r); Same(p.OnRail(x, z, r), p.Rails, x, z, r); Same(p.OnPaved(x, z, r), p.Paved, x, z, r);
                Same(p.OnIce(x, z, r), p.Ice, x, z, r); Same(p.OnKeep(x, z, r), p.Keep, x, z, r);
            }
            check(bad == 0, m.Id + " 설계도의 칸별 찾기가 모두 훑은 답과 같음 (다름 " + bad + ")");
        }
    }
}
