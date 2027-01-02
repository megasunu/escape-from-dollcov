using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 넓은 공공 건물의 바닥: 벽을 따라 도는 어두운 돌, 가는 띠, 가운데의 무늬, 입구에서 이어지는 닳은 길, 물 얼룩, 떨어진 천장 조각.
    /// 여느 바닥재와 같은 그물, 같은 높이(<see cref="BoardY"/>)에 깔므로 그리기가 늘지 않고 빛 자국(0.12)은 늘 이 위에 온다.
    /// </summary>
    public sealed partial class GroundPaint
    {
        HallFloor m_HallNow;

        /// <summary>한 방의 바닥을 칠하는 데 드는 것.</summary>
        sealed class HallFloor
        {
            public PlanBuilding Of; public Room Main; public HallTheme Theme; public HallShow.Palette C;
            public float X, Z, Step; public HallMarks Marks;
            public readonly List<(float ax, float az, float bx, float bz)> Ways = new List<(float, float, float, float)>();
            public readonly List<(float x, float z, float r)> Wet = new List<(float, float, float)>();
            public readonly List<PlanRoad> Others = new List<PlanRoad>(), Mats = new List<PlanRoad>();
        }

        /// <summary>손보는 건물의 넓은 방은 돌판 바닥으로 친다. 벽 아래의 때와 문턱이 둘레 돌의 빛깔을 따른다.</summary>
        static void HallKind(PlanBuilding b, List<Room> rooms)
        {
            var theme = HallShow.Of(b);
            if (theme == HallTheme.None || HallShow.Keeps(theme)) return;
            var r = HallShow.Main(rooms);
            if (theme != HallTheme.Hangar) r.Kind = FloorKind.Marble;
            r.A = r.B = HallShow.Colors(theme).Rim;
        }

        /// <summary>손보는 건물의 넓은 방이면 마련해 돌려준다.</summary>
        HallFloor HallOf(PlanBuilding b, Room r)
        {
            var theme = HallShow.Of(b);
            if (theme == HallTheme.None) return null;
            if (m_HallNow != null && m_HallNow.Of == b) return m_HallNow.Main == r ? m_HallNow : null;
            var main = HallShow.Main(RoomsOf(b));
            var h = m_HallNow = new HallFloor { Of = b, Main = main, Theme = theme, C = HallShow.Floor(theme), X = (b.X0 + b.X1) * 0.5f, Z = (b.Z0 + b.Z1) * 0.5f, Step = theme == HallTheme.Hangar ? 1.5f : 1f };
            foreach (var o in RoomsOf(b)) if (o != main) h.Others.AddRange(o.Parts);
            // 닳은 길: 바깥문마다 가운데로, 그리고 방을 한 바퀴 도는 길
            foreach (var w in b.Walls) if (w.Outer) foreach (var d in w.Doors) h.Ways.Add(w.AlongX ? (d.At, w.Line, h.X, h.Z) : (w.Line, d.At, h.X, h.Z));
            float rx = (b.X1 - b.X0) * 0.27f, rz = (b.Z1 - b.Z0) * 0.27f;
            h.Ways.Add((h.X - rx, h.Z - rz, h.X + rx, h.Z - rz)); h.Ways.Add((h.X + rx, h.Z - rz, h.X + rx, h.Z + rz)); h.Ways.Add((h.X + rx, h.Z + rz, h.X - rx, h.Z + rz)); h.Ways.Add((h.X - rx, h.Z + rz, h.X - rx, h.Z - rz));
            int key = Floor(b.X0 * 3f) * 31 + Floor(b.Z0 * 3f), n = Math.Max(4, (int)(main.Area / 190f));
            for (int i = 0; i < n * 2 && h.Wet.Count < n; i++)
            {
                float x = b.X0 + (b.X1 - b.X0) * (0.06f + 0.88f * Hash01(key, i, 601)), z = b.Z0 + (b.Z1 - b.Z0) * (0.06f + 0.88f * Hash01(key, i, 602));
                if (main.Holds(x, z, 1f)) h.Wet.Add((x, z, 1.5f + 1.7f * Hash01(key, i, 603)));
            }
            // 전시품마다 그 밑에 다른 돌을 깐다
            foreach (var i in ItemsIn(b))
            {
                bool big = HallShow.Shows(theme) ? i.Kind == PlanProp.Statue || i.Kind == PlanProp.Capsule || i.Kind == PlanProp.Aquarium : theme == HallTheme.Ballroom ? i.Kind == PlanProp.Piano || i.Kind == PlanProp.Billiard : theme == HallTheme.Terminal && i.Kind == PlanProp.CashDesk;
                if (!big || Math.Abs(i.Yaw / 90f - (float)Math.Round(i.Yaw / 90f)) > 0.06f) continue;
                var (w, _, d) = PlanItem.SizeOf(i.Kind);
                if ((int)Math.Round(i.Yaw / 90f) % 2 != 0) (w, d) = (d, w);
                h.Mats.Add(new PlanRoad(i.X - w * 0.5f - 0.42f, i.Z - d * 0.5f - 0.42f, i.X + w * 0.5f + 0.42f, i.Z + d * 0.5f + 0.42f));
            }
            if (HallShow.Keeps(theme)) PlanLines(h);
            return main == r ? h : null;
        }

        static float Edge(HallFloor h, float x, float z)
        {
            var b = h.Of;
            float d = Math.Min(Math.Min(x - b.X0, b.X1 - x), Math.Min(z - b.Z0, b.Z1 - z));
            foreach (var q in h.Others)
            {
                float ox = Math.Max(0f, Math.Max(q.X0 - x, x - q.X1)), oz = Math.Max(0f, Math.Max(q.Z0 - z, z - q.Z1));
                d = Math.Min(d, (float)Math.Sqrt(ox * ox + oz * oz));
            }
            return d;
        }

        /// <summary>자리마다의 밝기: 사람이 다닌 길은 닳아 허옇고, 물이 샌 자리는 어둡다. 이어지는 값이라 돌판의 경계를 넘어 스며든다.</summary>
        static float Worn(HallFloor h, float x, float z)
        {
            float near = 9f;
            foreach (var w in h.Ways)
            {
                float dx = w.bx - w.ax, dz = w.bz - w.az, l = dx * dx + dz * dz, t = l < 1e-4f ? 0f : Math.Max(0f, Math.Min(1f, ((x - w.ax) * dx + (z - w.az) * dz) / l));
                float px = x - w.ax - dx * t, pz = z - w.az - dz * t;
                near = Math.Min(near, (float)Math.Sqrt(px * px + pz * pz));
            }
            float k = 1f + 0.15f * Math.Max(0f, Math.Min(1f, (2.3f - near) / 1.5f));
            foreach (var s in h.Wet)
            {
                float d = (float)Math.Sqrt((x - s.x) * (x - s.x) + (z - s.z) * (z - s.z)) / s.r;
                if (d < 1f) k *= 1f - 0.34f * (1f - d * d);
            }
            return k;
        }

        /// <summary>돌판 하나의 빛깔. ix, iz 는 건물 가운데에서 센 번호라 무늬가 가운데를 두고 마주 본다.</summary>
        static Tint Stone(HallFloor h, int ix, int iz, float x, float z)
        {
            var c = h.C;
            float d = Edge(h, x, z), s = h.Step;
            if (d < 1.05f * s) return c.Rim;
            if (d < 2.05f * s) return h.Theme == HallTheme.Hangar ? c.Line : ((ix + iz) & 1) == 0 ? c.Line : c.Rim;
            float dx = x - h.X, dz = z - h.Z, r = (float)Math.Sqrt(dx * dx + dz * dz);
            int px = ix < 0 ? -1 - ix : ix, pz = iz < 0 ? -1 - iz : iz;   // 가운데에서의 차례
            switch (h.Theme)
            {
                case HallTheme.Nature:
                    // 가운데의 해시계 무늬와 바둑판
                    if (r < 8.5f) { int ray = (int)Math.Floor((Math.Atan2(dz, dx) + Math.PI) / (Math.PI / 8.0)); return r > 7.4f || r < 2f ? c.Line : r > 6.2f ? c.Rim : (ray & 1) == 0 ? c.Rim : c.A; }
                    return ((px + pz) & 1) == 0 ? c.A : c.B;
                case HallTheme.Gallery:
                    // 큰 마름모
                    { int k = (px + pz) % 6; int q = Math.Abs(px - pz) % 6; return k == 0 || q == 0 ? c.Line : k < 3 == q < 3 ? c.A : c.B; }
                case HallTheme.Expo:
                    // 넓은 네모 마당마다 띠
                    { int k = Math.Max(px, pz) % 5; return k == 4 ? c.Line : px / 5 % 2 == pz / 5 % 2 ? c.A : c.B; }
                case HallTheme.Store:
                    {
                        // 네 구역마다 파는 것이 달라 바닥도 다르다
                        int zone = (ix < 0 ? 0 : 1) + (iz < 0 ? 0 : 2);
                        var t = zone == 0 ? c.B : zone == 1 ? new Tint(0.43f, 0.54f, 0.56f) : zone == 2 ? new Tint(0.52f, 0.34f, 0.34f) : new Tint(0.62f, 0.53f, 0.33f);
                        return zone == 2 ? (pz % 3 == 0 ? t : Tint.Mix(t, c.A, 0.35f)) : zone == 1 ? (px % 2 == 0 || pz % 2 == 0 ? c.A : t) : ((px + pz) & 1) == 0 ? c.A : t;
                    }
                case HallTheme.Terminal:
                    // 걷는 쪽을 알려 주는 긴 줄과 기다리는 자리의 바둑판
                    { bool wide = h.Of.X1 - h.Of.X0 > h.Of.Z1 - h.Of.Z0; int a = wide ? pz : px, e = wide ? px : pz; if (a < 3) return e % 4 == 0 ? c.Line : c.Rim; return a % 7 == 6 ? c.Line : (wide ? iz : ix) < 0 ? (e % 6 < 3 ? c.A : c.B) : ((px + pz) & 1) == 0 ? c.A : c.B; }
                case HallTheme.Hangar:
                    // 시멘트 판에 그린 커다란 과녁 (비행기를 돌려 세우던 자리)
                    return r < 2f || r > 6f && r < 7.5f ? c.Line : ((px / 2 + pz / 2) & 1) == 0 ? c.A : c.B;
                case HallTheme.Chapel:
                    {
                        // 가운데 통로의 긴 깔개와 가로지르는 길, 만나는 자리의 둥근 꽃, 나머지는 비스듬한 바둑판
                        bool wide = h.Of.X1 - h.Of.X0 > h.Of.Z1 - h.Of.Z0; int a = wide ? pz : px, e = wide ? px : pz;
                        if (r < 3.4f) return r > 2.5f ? c.Line : r < 1f ? c.Line : ((int)Math.Floor((Math.Atan2(dz, dx) + Math.PI) / (Math.PI / 4.0)) & 1) == 0 ? c.Flag * 0.9f : c.Rim;
                        if (a < 2) return a == 1 ? c.Rim : Tint.Mix(c.Flag, c.Rim, 0.3f);
                        if (a == 2 || e == 1) return c.Line;
                        if (e < 1) return c.Rim;
                        return ((px + pz) & 1) == 0 ? c.A : e % 4 == 3 ? c.Rim : c.B;
                    }
                default:
                    // 춤추던 자리: 겹겹의 둥근 띠
                    if (r < 9.5f) { int k = (int)(r / 1.35f); return k % 3 == 0 ? c.Line : k % 3 == 1 ? c.Rim : c.A; }
                    return (px + pz) % 3 == 0 ? c.B : c.A;
            }
        }

        IEnumerable<int> HallStones(HallFloor h, float x0, float z0, float x1, float z1, float tex)
        {
            const float Gap = 0.008f;
            float s = h.Step;
            int done = 0;
            void Lay(float ax, float az, float bx, float bz, float y, Tint c)
            {
                ax = Math.Max(ax, x0); az = Math.Max(az, z0); bx = Math.Min(bx, x1); bz = Math.Min(bz, z1);
                if (bx - ax < 0.01f || bz - az < 0.01f) return;
                Quad(ax, az, ax, bz, bx, bz, bx, az, y, c * Worn(h, ax, az), c * Worn(h, ax, bz), c * Worn(h, bx, bz), c * Worn(h, bx, az), tex);
            }
            for (int ix = Floor((x0 - h.X) / s); h.X + ix * s < x1; ix++)
                for (int iz = Floor((z0 - h.Z) / s); h.Z + iz * s < z1; iz++)
                {
                    if (++done % 48 == 0) yield return 5;
                    float ax = h.X + ix * s, az = h.Z + iz * s, k = Hash01(ix + Floor(h.X), iz + Floor(h.Z), 611);
                    // 드문드문 빠져나간 판: 밑의 시멘트가 보인다
                    var c = k > 0.985f ? new Tint(0.36f, 0.35f, 0.33f) : Stone(h, ix, iz, ax + s * 0.5f, az + s * 0.5f) * (0.93f + k * 0.13f);
                    Lay(ax + Gap, az + Gap, ax + s - Gap, az + s - Gap, BoardY, c);
                }
            yield return 5;
            var (edge, mid) = h.Theme == HallTheme.Nature || h.Theme == HallTheme.Expo ? (h.C.Line, h.C.Rim) : (h.C.Rim, h.C.B);
            foreach (var q in h.Mats)
            {
                Lay(q.X0, q.Z0, q.X1, q.Z1, SeamY, edge);
                Lay(q.X0 + 0.09f, q.Z0 + 0.09f, q.X1 - 0.09f, q.Z1 - 0.09f, SeamY + 0.0005f, mid);
            }
        }

        /// <summary>젖은 자리마다 그 위에서 떨어진 천장 조각과 회 가루, 그리고 돌판의 금.</summary>
        IEnumerable<int> HallWear(HallFloor h, float x0, float z0, float x1, float z1)
        {
            bool Here(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1;
            for (int i = 0; i < h.Wet.Count; i++)
            {
                var w = h.Wet[i];
                if (!Here(w.x, w.z) || !h.Main.Holds(w.x, w.z, 0.9f)) continue;
                Seed(Floor(w.x * 7f), Floor(w.z * 7f), 621);
                bool keep = HallShow.Keeps(h.Theme);
                float dust = keep ? LineY + 6 * Ply : DustY;
                if (keep && Even(h.Main.Kind) && h.Main.Holds(w.x, w.z, w.r)) Blot(w.x, w.z, w.r * 0.8f, w.r * 0.65f, F(0f, 3.14f), 13, LineY + 5 * Ply, h.Main.A * 0.78f, h.Main.A, 0.6f);
                var chalk = h.Theme == HallTheme.Hangar ? new Tint(0.42f, 0.36f, 0.3f) : new Tint(0.72f, 0.7f, 0.65f);
                for (int k = 0; k < 4; k++) { float a = F(0f, 6.28f), d = F(0.1f, 0.75f); Spot(w.x + Cos(a) * d, w.z + Sin(a) * d, F(0.12f, 0.34f), F(0.08f, 0.22f), F(0f, 3.14f), 5, 0.3f, dust + k * 0.0002f, chalk * F(0.82f, 1.05f), 0.6f); }
                Grit(w.x, w.z, dust, N(7, 13), 0.8f, 0.09f, chalk);
                Inside(h.Main, w.x, w.z, N(5, 10), h.C.Rim * 0.5f);
                yield return 5;
            }
            const float Step = 5.3f;
            for (int ix = Floor(x0 / Step); ix * Step < x1; ix++)
                for (int iz = Floor(z0 / Step); iz * Step < z1; iz++)
                {
                    Seed(ix, iz, 622);
                    float x = (ix + F(0.2f, 0.8f)) * Step, z = (iz + F(0.2f, 0.8f)) * Step, roll = Next();
                    if (!Here(x, z) || !h.Main.Holds(x, z, 0.9f)) continue;
                    if (roll < 0.3f) Inside(h.Main, x, z, N(3, 8), h.C.Rim * 0.6f);
                    else if (roll < 0.45f) Grit(x, z, DustY, N(3, 7), 0.5f, 0.06f, h.C.A * 0.9f);
                }
            yield return 5;
        }
    }
}
