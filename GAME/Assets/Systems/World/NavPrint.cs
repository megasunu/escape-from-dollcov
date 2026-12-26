using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    /// <summary>
    /// 지형표: 충돌체를 구역(약 25m)으로 나눠 구역마다 개수와 자리·크기·방향의 합을 적은 글.
    /// 미리 지은 길찾기 바닥이 지금 지은 지형과 맞는지 대조한다. 빌드한 기계와 실행하는 기계는 소수점 끝자리가
    /// 다를 수 있으므로 합은 조금 달라도 같은 것으로 본다.
    /// </summary>
    public static class NavPrint
    {
        const float Cell = 25f;
        /// <summary>구역 경계가 설계도의 딱 떨어지는 좌표와 겹치면 끝자리 차이로 구역이 갈리므로 비켜 놓는다.</summary>
        const float Shift = 0.3717f;
        const double Slack = 0.05;

        static SortedDictionary<int, (int n, double sum)> Cells(List<NavMeshBuildSource> sources)
        {
            var cells = new SortedDictionary<int, (int n, double sum)>();
            foreach (var s in sources)
            {
                var m = s.transform;
                int x = Mathf.FloorToInt((m.m03 + Shift) / Cell) + 500, z = Mathf.FloorToInt((m.m23 + Shift) / Cell) + 500;
                cells.TryGetValue(x * 1000 + z, out var c);
                c.n++;
                c.sum += m.m03 + m.m23 * 1.3 + m.m13 * 3.0 + s.size.x * 2.0 + s.size.y * 5.0 + s.size.z * 7.0 + m.m00 * 1.7 + m.m02 * 2.3 + (int)s.shape * 11 + s.area * 13;
                cells[x * 1000 + z] = c;
            }
            return cells;
        }

        public static string Of(List<NavMeshBuildSource> sources)
        {
            var b = new StringBuilder();
            foreach (var kv in Cells(sources))
                b.Append(kv.Key).Append(' ').Append(kv.Value.n).Append(' ').Append(kv.Value.sum.ToString("0.0000", CultureInfo.InvariantCulture)).Append('\n');
            return b.ToString();
        }

        /// <summary>지형표와 다르면 무엇이 다른지, 같으면 null.</summary>
        public static string Differ(string print, List<NavMeshBuildSource> sources)
        {
            var now = Cells(sources);
            int seen = 0, bad = 0;
            string first = null;
            foreach (var line in print.Split('\n'))
            {
                var p = line.Trim().Split(' ');
                if (p.Length < 3) continue;
                seen++;
                int key = int.Parse(p[0], CultureInfo.InvariantCulture), n = int.Parse(p[1], CultureInfo.InvariantCulture);
                double sum = double.Parse(p[2], CultureInfo.InvariantCulture);
                if (now.TryGetValue(key, out var c) && c.n == n && Math.Abs(c.sum - sum) < Slack) continue;
                bad++;
                if (bad <= 4) first += $" [{(key / 1000 - 500) * Cell:0},{(key % 1000 - 500) * Cell:0}] {n}개 {sum:0.000} → {c.n}개 {c.sum:0.000}";
            }
            if (bad == 0 && seen == now.Count) return null;
            return $"구역 {seen}/{now.Count} 가운데 {bad} 다름, {first}";
        }
    }
}
