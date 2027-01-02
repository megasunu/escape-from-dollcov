using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;

/// <summary>걷는 은신처의 벽과 바깥: 충돌 상자가 예전 그대로인지, 걷는 자리와 시야를 가리지 않는지, 늘 같은 모습인지, 면과 그리기 수.</summary>
static class HideoutDecorTests
{
    sealed class Tally : IHidePen
    {
        public int Faces, Glows;
        public ulong Sum = 14695981039346656037UL;
        public readonly HashSet<(HideLayer, int)> Parts = new HashSet<(HideLayer, int)>();
        public readonly List<(HideLayer l, HidePoint lo, HidePoint hi)> Bits = new List<(HideLayer, HidePoint, HidePoint)>();
        public bool Bad;
        public void Quad(HideLayer l, int g, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
        {
            Faces += c.X == d.X && c.Y == d.Y && c.Z == d.Z ? 1 : 2;
            bool wall = l == HideLayer.Shell || l == HideLayer.Lining;
            if (wall != g >= 0 || float.IsNaN(a.X + b.Y + c.Z + d.X + f.Y + ca.R)) Bad = true;
            Parts.Add((l, g));
            HidePoint[] p = { a, b, c, d };
            Bits.Add((l, new HidePoint(p.Min(q => q.X), p.Min(q => q.Y), p.Min(q => q.Z)), new HidePoint(p.Max(q => q.X), p.Max(q => q.Y), p.Max(q => q.Z))));
            unchecked { Sum = (Sum ^ (uint)BitConverter.SingleToInt32Bits(a.X + a.Y * 3f + c.Z * 7f + c.X * 11f + ca.R + cc.G)) * 1099511628211UL; }
        }
        public void Glow(HidePoint at, HidePoint a, HidePoint b, Tint c, float power, float fault) => Glows++;
        /// <summary>그리기 횟수: 그물마다 한 번, 그림자를 드리우는 것은 한 번 더, 빛은 두 번.</summary>
        public int Draws => Parts.Count + Parts.Count(k => k.Item1 == HideLayer.Shell || k.Item1 == HideLayer.Things) + (Glows > 0 ? 2 : 0);
    }

    public static void Run(Action<bool, string> check)
    {
        var stations = Enum.GetValues(typeof(StationType)).Cast<StationType>().ToList();
        foreach (Floor floor in Enum.GetValues(typeof(Floor)))
            foreach (int kind in new[] { 0, 1, 2 })   // 모두 무너짐, 모두 되찾음, 반씩
                for (int grade = 1; grade <= 5; grade += 2)
                {
                    var plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, stations);
                    bool Ok(RoomDefinition r) => kind == 1 || kind == 2 && plan.Rooms.FindIndex(q => q.Room == r) % 2 == 0;
                    HideoutDecor Make() => new HideoutDecor(plan, grade, Ok, f => DwellingLogic.FloorGrade(f) <= grade);
                    string n = $"은신처 {floor} {grade}등급 {new[] { "무너짐", "되찾음", "반씩" }[kind]}";
                    var decor = Make(); var pen = new Tally();
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    decor.Draw(pen);
                    double ms = watch.Elapsed.TotalMilliseconds;
                    var two = new Tally(); var other = Make(); watch.Restart(); other.Draw(two);
                    ms = Math.Min(ms, watch.Elapsed.TotalMilliseconds);
                    // 처음에는 코드를 옮기는 시간이 들고 다른 검사와 함께 돌아 늦을 수 있어, 늦으면 다시 잰다
                    for (int t = 0; t < 4 && ms >= 60; t++) { var again = new Tally(); watch.Restart(); Make().Draw(again); ms = Math.Min(ms, watch.Elapsed.TotalMilliseconds); }
                    check(two.Sum == pen.Sum && !pen.Bad, n + " 꾸밈이 늘 같고 바른 수");

                    // 충돌 상자: 예전 셈과 같은 자리와 크기
                    var now = decor.Walls.SelectMany(g => g.Solids).Select(s => Key(s.At.X, s.At.Y, s.At.Z, s.Size.X, s.Size.Y, s.Size.Z)).OrderBy(s => s).ToList();
                    check(now.SequenceEqual(Old(plan, Ok).OrderBy(s => s)), n + " 벽의 충돌 상자가 예전과 같음");

                    // 걷는 자리: 되찾은 방과 복도와 마당의 한가운데에는 사람 키 아래에 아무것도 없다
                    var open = plan.Rooms.Where(r => Ok(r.Room)).Select(r => (r.X + 0.45f, r.Z + 0.45f, r.X + r.W - 0.45f, r.Z + r.D - 0.45f)).ToList();
                    open.Add((plan.CorridorX0 + 0.35f, -0.95f, plan.CorridorX1 - 0.35f, 0.95f));
                    if (plan.HasHall) open.Add((plan.HallX0 + 0.4f, -3.65f, plan.HallX1 - 0.4f, 3.65f));
                    int block = 0;
                    foreach (var (l, lo, hi) in pen.Bits)
                        if (hi.Y > 0.05f && lo.Y < 1.72f) foreach (var (x0, z0, x1, z1) in open) if (hi.X > x0 && lo.X < x1 && hi.Z > z0 && lo.Z < z1) block++;
                    check(block == 0, $"{n} 걷는 자리를 막는 꾸밈 {block}");

                    // 바깥 풍경은 내려다보는 카메라를 가리지 않는다
                    var foot = decor.Footprint();
                    float worst = 0f;
                    foreach (var (l, lo, hi) in pen.Bits)
                    {
                        if (l != HideLayer.Scenery && l != HideLayer.Yard || hi.Y <= 0.3f) continue;
                        float d = foot.Min(q => { float dx = Math.Max(0f, Math.Max(q.U0 - hi.X, lo.X - q.U1)), dz = Math.Max(0f, Math.Max(q.Y0 - hi.Z, lo.Z - q.Y1)); return (float)Math.Sqrt(dx * dx + dz * dz); });
                        worst = Math.Max(worst, (hi.Y - 0.3f) / Math.Max(0.01f, d));
                    }
                    check(worst < 0.62f, $"{n} 바깥 풍경이 시야를 가림 {worst:0.00}");
                    check(pen.Faces < 38000,   // 61번: 잎 모양의 나무와 마당의 살림만큼 (그리기 횟수는 그대로)
                        $"{n} 면 {pen.Faces}");
                    check(ms < 60, $"{n} 짓는 시간 {ms:0}ms");
                    var (draws, faces) = Before(plan, Ok);
                    check(pen.Draws <= Math.Max(36, draws), $"{n} 그리기 {pen.Draws} (예전 {draws})");
                    if (grade == 1 && kind < 2 || grade == 5 && kind == 1) Console.WriteLine($"{n}: 그리기 {draws} → {pen.Draws}, 면 {faces} → {pen.Faces}, {ms:0.0}ms");
                }
    }

    static string Key(params float[] v) => string.Join(" ", v.Select(f => (Math.Round(f * 500f) + 0.0).ToString("0")));

    /// <summary>예전 HideoutWalk 가 벽마다 두던 충돌 상자 (식을 그대로 옮겨 적음).</summary>
    static IEnumerable<string> Old(FloorPlan p, Func<RoomDefinition, bool> ok)
    {
        const float SL = HideoutLayout.StairLength, H = HideoutLayout.FloorHeight, half = HideoutLayout.CorridorWidth * 0.5f, T = 0.15f;
        float wh = p.Floor == Floor.Roof ? 1.1f : 2.4f, bottom = p.Down != null ? -H - 0.2f : 0f, top = p.Up != null ? H + 1f : wh, hh = top - bottom, cy = bottom + hh * 0.5f;
        yield return Key(SL * 0.5f, cy, half + T * 0.5f, SL, hh, T); yield return Key(SL * 0.5f, cy, -half - T * 0.5f, SL, hh, T); yield return Key(-T * 0.5f, cy, 0, T, hh, 2.6f + 2 * T);
        float dh = (p.Up != null ? H + 1f : 1f) - bottom;
        yield return Key((SL - 0.6f) * 0.5f, bottom + dh * 0.5f, 0, SL - 0.6f, dh, 0.1f);
        if (bottom < 0) yield return Key(SL - 0.3f, bottom * 0.5f, 0, 0.6f, -bottom, 0.1f);
        foreach (bool north in new[] { true, false })
        {
            float z = north ? half + T * 0.5f : -half - T * 0.5f, x = p.CorridorX0;
            foreach (float d in p.Rooms.Where(r => r.North == north).Select(r => r.DoorX).OrderBy(v => v))
            {
                if (d - 0.7f > x) yield return Key((x + d - 0.7f) * 0.5f, wh * 0.5f, z, d - 0.7f - x, wh, T);
                if (wh > 2.1f) yield return Key(d, (2.1f + wh) * 0.5f, z, 1.4f, wh - 2.1f, T);
                x = d + 0.7f;
            }
            if (p.CorridorX1 > x) yield return Key((x + p.CorridorX1) * 0.5f, wh * 0.5f, z, p.CorridorX1 - x, wh, T);
        }
        if (p.HasHall)
        {
            float x0 = p.HallX0, x1 = p.HallX1, hz = 4f, seg = hz - half;
            yield return Key((x0 + x1) * 0.5f, wh * 0.5f, hz + T * 0.5f, x1 - x0, wh, T); yield return Key((x0 + x1) * 0.5f, wh * 0.5f, -hz - T * 0.5f, x1 - x0, wh, T); yield return Key(x1 + T * 0.5f, wh * 0.5f, 0, T, wh, 8f + 2 * T);
            yield return Key(x0 - T * 0.5f, wh * 0.5f, half + seg * 0.5f, T, wh, seg); yield return Key(x0 - T * 0.5f, wh * 0.5f, -half - seg * 0.5f, T, wh, seg);
        }
        else yield return Key(p.CorridorX1 + T * 0.5f, wh * 0.5f, 0, T, wh, 2.6f + 2 * T);
        foreach (var r in p.Rooms)
        {
            var rng = new Random(HideoutDecor.StableHash(r.Room.Id)); bool whole = ok(r.Room);
            float bz = (r.North ? r.Z + r.D : r.Z) - r.Inward * T * 0.5f;
            if (whole) yield return Key(r.X + r.W * 0.5f, wh * 0.5f, bz, r.W, wh, T);
            else
            {
                int n = Math.Max(2, (int)Math.Round(r.W / 1.2f)); float seg = r.W / n;
                for (int i = 0; i < n; i++) { float h = wh * (0.35f + 0.65f * (float)rng.NextDouble()); yield return Key(r.X + seg * (i + 0.5f), h * 0.5f, bz, seg + 0.01f, h, T); }
            }
            foreach (float sx in new[] { r.X + T * 0.5f, r.X + r.W - T * 0.5f }) { float h = whole ? wh : wh * (0.55f + 0.45f * (float)rng.NextDouble()); yield return Key(sx, h * 0.5f, r.Z + r.D * 0.5f, T, h, r.D); }
        }
    }

    /// <summary>예전의 그리기 횟수와 면: 색마다 그물 하나, 모두 그림자를 드리웠다 (가구와 시설은 뺀다).</summary>
    static (int draws, int faces) Before(FloorPlan p, Func<RoomDefinition, bool> ok)
    {
        bool basement = p.Floor == Floor.Basement, roof = p.Floor == Floor.Roof;
        // 바닥: 복도, 깔개, 방바닥의 빛깔들, 마당 둘. 계단은 단마다 상자 둘
        var floors = new HashSet<string>(p.Rooms.Select(r => !ok(r.Room) ? "무너짐" : "" + r.Room.Kind));
        int parts = 2 + floors.Count + (p.HasHall ? 2 : 0) + (p.Up != null ? 4 : 1) + (p.Down != null ? 4 : 0), boxes = 2 + p.Rooms.Count + (p.HasHall ? 2 : 0) + (p.Up != null ? 26 : 3) + (p.Down != null ? 25 : 1);
        parts += 2; boxes += 5;                                     // 계단 벽 (두 빛깔)
        parts += roof ? 4 : 6; boxes += 2 + p.Rooms.Count * 4;       // 복도 벽 둘 (벽, 상인방, 문틀)
        parts += 1; boxes += p.HasHall ? 5 : 1;
        int broken = 0;
        foreach (var r in p.Rooms)
        {
            if (ok(r.Room)) { int wins = basement || roof ? 0 : r.W > 6.5f ? 2 : 1; parts += 3 + (wins > 0 ? 3 : basement ? 2 : 0); boxes += 4 + wins * 4 + (basement ? 4 : 0); continue; }
            parts += 3; boxes += Math.Max(2, (int)Math.Round(r.W / 1.2f)) + 2;
            // 잔해는 조각마다 빛깔이 달라 대개 따로 그렸다
            int n = 6 + (int)(r.W * r.D / 6f); boxes += n + 3; broken++;
            for (int i = 0; i < n; i++) if (i % 5 != 0 && i % 3 != 0) parts++;
        }
        if (broken > 0) parts += 4;
        return (parts * 2, boxes * 12);
    }
}
