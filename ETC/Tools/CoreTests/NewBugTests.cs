using System;
using System.Linq;
using Dollcov.Core.Appearance;
using Dollcov.Core.Progress;

/// <summary>새로 들어온 기능에서 찾아 고친 버그가 되살아나지 않는지 보는 검사 (32번).</summary>
static class NewBugTests
{
    public static void Run(Action<bool, string> check)
    {
        // 머리카락 가닥: 끝이 한 점으로 막혀 있다 (열려 있으면 안쪽의 짙은 윤곽이 검은 점으로 비친다)
        foreach (int segs in new[] { 6, 8, 10 })
            foreach (float taper in new[] { 0.04f, 0.3f, 0.85f })
            {
                var l = StrandShape.Rings(0.044f, 0.014f, segs, taper);
                var end = l[l.Count - 1];
                string what = $"가닥 ({segs}마디, 끝 {taper})";
                check(l.Count == segs + 2 && end.HalfWide == 0f && end.HalfThick == 0f, what + ": 끝이 한 점으로 모임");
                check(end.Beyond > 0f && end.Beyond < 0.01f, what + ": 막은 끝이 조금만 더 나감 " + end.Beyond);
                check(l.Take(segs + 1).All(r => r.HalfWide > 0f && r.HalfThick > 0f && r.Beyond == 0f), what + ": 나머지 단면은 그대로");
                check(Math.Abs(l[0].HalfWide - 0.022f) < 1e-5f && Math.Abs(l[0].HalfThick - 0.007f) < 1e-5f && Math.Abs(l[segs].HalfThick - 0.0035f) < 1e-5f, what + ": 뿌리와 끝의 굵기");
            }

        // 불 켜진 창: 밤에 시작한 판에서는 처음 맞춘 뒤로 밝기가 바뀌지 않는다. 그 뒤에 더하는 창은 On 을 보고 켜야 한다
        var night = new WindowDimmer();
        check(!night.On, "불 켜진 창: 정하기 전에는 꺼져 있음");
        check(night.Follow(1f) && night.On && night.Level == 1f, "불 켜진 창: 밤이면 곧바로 켜짐");
        check(!night.Follow(1f) && night.On, "불 켜진 창: 밤새 그대로여도 켜진 것으로 앎");
        var day = new WindowDimmer();
        check(day.Follow(0f) && !day.On && !day.Follow(0.2f), "불 켜진 창: 낮에는 꺼져 있음");
        int turned = 0;
        bool was = day.On;
        for (float d = 0f; d <= 1f; d += 0.002f) { day.Follow(d); if (day.On != was) { was = day.On; turned++; } }
        check(turned == 1 && day.On && day.Level > 0.98f, "불 켜진 창: 해 질 녘에 한 번 켜짐");
        for (float d = 1f; d >= 0f; d -= 0.002f) day.Follow(d);
        check(!day.On && day.Level == 0f, "불 켜진 창: 날이 밝으면 아주 꺼짐");

        // 앉은 채 쓰러짐: 첫 장면은 앉은 그대로, 땅에 닿기 전에 다 풀린다
        check(Poses.SitLeft(1f, 0.016f) > 0.98f, "앉은 채 쓰러짐: 첫 장면에 벌떡 서지 않음");
        check(Poses.SitLeft(1f, 0.62f) == 0f && Poses.SitLeft(1f, 5f) == 0f, "앉은 채 쓰러짐: 땅에 닿기 전에 풀림 (장면이 아주 드물어도)");
        check(Poses.SitLeft(0f, 0f) == 0f && Math.Abs(Poses.SitLeft(0.5f, 0f) - 0.5f) < 1e-6f, "앉은 채 쓰러짐: 앉던 만큼에서 시작");
        float last = 2f;
        bool falls = true;
        for (float t = 0f; t < 1f; t += 0.01f) { float v = Poses.SitLeft(1f, t); falls &= v <= last && last - v < 0.05f || last == 2f; last = v; }
        check(falls, "앉은 채 쓰러짐: 튀지 않고 줄어듦");
    }
}
