using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>평지붕의 갈래와 무늬, 옥상 살림, 채광창의 자리 (66번).</summary>
static class RoofTopTests
{
    static float Light(Tint c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;

    public static void Run(Action<bool, string> check)
    {
        var all = new HashSet<RoofCover>(); int saws = 0, flats = 0;
        foreach (var map in MapDatabase.All)
        {
            var plan = map.Plan; if (plan == null) continue;
            string seal = MapPlan.Seal(plan.Save());
            bool snow = map.Layout == MapLayout.Snow;
            var bad = new List<string>(); var covers = new HashSet<RoofCover>(); int n = 0, pads = 0, worst = 0, skies = 0; long faces = 0;
            foreach (var b in plan.Buildings)
            {
                if (FacadeRules.Homely(b.Look) || b.Look == PlanLook.Brick || b.Look == PlanLook.Chapel) continue;
                var zone = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
                var t = new RoofTop(b, zone, snow); t.Lay();
                var again = new RoofTop(b, zone, snow); again.Lay();
                n++; flats++; covers.Add(t.Cover); all.Add(t.Cover); faces += t.Faces; worst = Math.Max(worst, t.Faces); skies += t.Lights.Count;
                if (t.Lights.Any(l => l.Saw)) saws++;
                void Bad(string why) { if (bad.Count < 6) bad.Add($"{b.Name}({(b.X0 + b.X1) * 0.5f:0},{(b.Z0 + b.Z1) * 0.5f:0}) {why}"); }
                if (!t.Pieces.SequenceEqual(again.Pieces)) Bad("지을 때마다 다름");
                // 무늬가 지붕 넓이에 견줘 너무 많지 않은지 (면의 전후는 roof_view.sh 로 잰다)
                if (t.Faces > 260 + t.W * t.D * 2.6f) Bad($"면 {t.Faces}");
                if (t.Cover != RoofCover.Glass && t.Pieces.Count == 0) Bad("무늬가 없음");
                foreach (var l in t.Lights)
                    if (Math.Abs(l.X) + RoofLight.Half + 0.1f > t.W * 0.5f - 0.3f || l.Len > t.D * 0.61f || t.Pad > 0f && Math.Abs(l.X - t.PadX) < t.Pad + 0.8f) Bad("채광창이 난간이나 내려앉는 자리에 걸림");
                foreach (var p in t.Pieces)
                {
                    double a = p.Yaw * Math.PI / 180; float c = (float)Math.Abs(Math.Cos(a)), s = (float)Math.Abs(Math.Sin(a));
                    bool round = p.Shape == RoofShape.Blot || p.Shape == RoofShape.Swept, tube = p.Shape == RoofShape.Tube;
                    float w = tube ? Math.Max(p.W, p.D) : round ? p.W : p.W * 0.5f, d = tube ? w : p.Shape == RoofShape.Pipe ? p.D : round ? p.D : p.D * 0.5f;
                    float ex = w * c + d * s, ez = w * s + d * c;
                    // 난간 밖으로 나가면 공중에 뜬다
                    if (Math.Abs(p.X) + ex > t.W * 0.5f + 0.01f || Math.Abs(p.Z) + ez > t.D * 0.5f + 0.01f) Bad($"{p.Shape} 가 지붕 밖 ({p.X:0.0},{p.Z:0.0})");
                    if (p.Flat && (p.Y < 0.013f || p.Y > 0.07f) && p.Tone.R != 0.52f) Bad($"무늬의 높이 {p.Y}");
                    // 바탕과 너무 다르면 상자나 표시로 잘못 본다. 구멍과 장선처럼 작은 것은 어두워도 된다
                    if (p.Flat && w > 0.75f && d > 0.45f && Math.Abs(Light(p.Tone) - Light(t.Tone)) > 0.17f) Bad($"눈에 띄는 무늬 {Light(p.Tone) - Light(t.Tone):0.00}");
                    if (p.Shape == RoofShape.Box || tube)
                        foreach (var l in t.Lights)
                            if (Math.Abs(p.X - l.X) < ex + RoofLight.Half && Math.Abs(p.Z) < ez + l.Len * 0.5f) Bad("살림이 채광창에 걸림");
                }
                if (t.Pad > 0f)
                {
                    pads++;
                    if (t.Cover != RoofCover.White || Math.Abs(t.PadX) + t.Pad > t.W * 0.5f - 0.3f || t.Pad > t.D * 0.5f - 0.3f) Bad("내려앉는 자리가 지붕을 벗어남");
                    // 탈출 지점은 둥근 점선: 내려앉는 자리는 곧은 네모 금만 쓴다
                    if (!snow && t.Pieces.Count(p => p.Shape == RoofShape.Sheet && p.Y == 0.028f && p.Yaw == 0f) != 11) Bad("내려앉는 자리의 금");
                }
            }
            check(bad.Count == 0, $"{map.Id} 지붕: {string.Join(" / ", bad)}");
            check(covers.Count >= 4, $"{map.Id} 지붕의 갈래 {covers.Count}");
            check(MapPlan.Seal(plan.Save()) == seal, $"{map.Id} 지붕이 설계도를 바꿈");
            Console.WriteLine($"지붕 {map.Id}: 평지붕 {n}, 갈래 {covers.Count}, 채광창 {skies}줄, 내려앉는 자리 {pads}, 더한 면 평균 {faces / n} 최대 {worst}");
        }
        check(all.Count == 6 && saws > 10 && saws < flats / 3, $"지붕: 갈래 {all.Count}, 톱니 채광창 {saws}/{flats}");
    }
}
