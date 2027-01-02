using System;
using Dollcov.Core.Progress;

/// <summary>눈높이의 하늘: 맑음과 흐림이 뚜렷이 다른지, 지평선과 안개가 이어지는지, 나머지 날씨와 밤과 내려다보는 화면이 그대로인지.</summary>
static class SkyPaintTests
{
    static float Gap(Tint a, Tint b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

    public static void Run(Action<bool, string> check)
    {
        Tint fog = new Tint(0.7f, 0.75f, 0.8f), sky = new Tint(0.5f, 0.57f, 0.72f), sun = new Tint(1f, 0.94f, 0.84f), marshSky = new Tint(0.5f, 0.54f, 0.5f);
        var clear = SkyPaint.Of(Weather.Clear, 0f, 0f, SkyPaint.Fog(fog, 1f, 0f), sky, sun);
        var grey = SkyPaint.Of(Weather.Cloudy, 0f, 0f, fog, sky, sun);
        check(Gap(clear.High, grey.High) > 0.5f && clear.High.B - clear.High.R > 0.4f && Math.Abs(grey.High.B - grey.High.R) < 0.15f, "하늘: 맑은 천정은 짙푸르고 흐린 천정은 잿빛이다");
        check(clear.From > grey.From + 0.2f && clear.Edge > grey.Edge * 2f, "하늘: 맑은 날은 윤곽이 선 구름이 드문드문, 흐린 날은 온통 덮는다");
        check(clear.Cloud.R > 0.95f && clear.Under.R < clear.Cloud.R - 0.1f && grey.Under.R < grey.Cloud.R - 0.1f, "하늘: 구름의 밑이 어둡다");
        var marsh = SkyPaint.Of(Weather.Clear, 0f, 0f, fog, marshSky, sun);
        check(marsh.High.B < clear.High.B - 0.15f, "하늘: 지도의 하늘빛이 남는다 (늪은 덜 푸르다)");
        var dusk = SkyPaint.Of(Weather.Clear, 0f, 1f, fog, sky, new Tint(1f, 0.55f, 0.3f));
        check(dusk.Band.R > 0.1f && dusk.Band.R > dusk.Band.B && clear.Band.R == 0f && dusk.Cloud.R > dusk.Cloud.B + 0.2f && dusk.High.B > dusk.High.R, "하늘: 해 질 녘은 아래가 따뜻하고 위가 식으며 구름 가장자리가 달아오른다");

        // 예전 셈 그대로: 비, 안개, 눈보라의 온 하루와 맑음과 흐림의 밤
        bool same = true, fogSame = true, steady = true;
        foreach (Weather w in new[] { Weather.Clear, Weather.Cloudy, Weather.Rain, Weather.Fog, Weather.Blizzard })
            for (float h = 0f; h < 24f; h += 0.25f)
            {
                float dark = DayClock.Darkness(h), glow = DayClock.Glow(h) * SkyRules.GlowThrough(w);
                var p = SkyPaint.Of(w, dark, glow, fog, sky, sun);
                var n = SkyPaint.Of(w, DayClock.Darkness(h + 0.02f), DayClock.Glow(h + 0.02f) * SkyRules.GlowThrough(w), fog, sky, sun);
                steady &= Gap(p.High, n.High) < 0.08f && Gap(p.Cloud, n.Cloud) < 0.08f && Math.Abs(p.From - n.From) < 0.03f;
                bool kept = (w != Weather.Clear && w != Weather.Cloudy) || dark >= 0.5f;
                if (w != Weather.Clear || dark >= 0.5f) fogSame &= SkyPaint.Thin(w, dark, 1f) == 0f;
                if (!kept) continue;
                var white = new Tint(1f, 1f, 1f);
                var high = Tint.Mix(fog, sky * HorizonRules.ZenithGain(dark), 0.35f + 0.65f * HorizonRules.Show(w));
                var cloud = Tint.Mix(Tint.Mix(Tint.Mix(fog, white, w == Weather.Clear ? 0.55f : 0.15f), sun, glow * 0.45f), fog * 1.5f, dark);
                same &= Gap(p.High, high) < 1e-4f && Gap(p.Cloud, cloud) < 1e-4f && Gap(p.Under, cloud) < 1e-4f && Gap(p.Band, new Tint(0f, 0f, 0f)) == 0f && p.Shade == 0f && p.Scale == 1f
                    && p.Edge == 2.8f && p.Rise == 0.22f && p.Ink == HorizonRules.CloudInk(w) && p.From == HorizonRules.CloudFrom(w) && Math.Abs(p.Glow - 0.1f - 0.2f * glow) < 1e-5f;
            }
        check(same, "하늘: 비와 안개와 눈보라와 밤은 그대로다");
        check(fogSame, "맑은 날의 안개: 다른 날씨와 밤에는 물러나지 않는다");
        check(steady, "하늘: 시각이 흘러도 빛깔이 튀지 않는다");

        check(SkyPaint.Eye(8f) == 1f && SkyPaint.Eye(0f) == 1f && SkyPaint.Eye(48f) == 0f && SkyPaint.Eye(58f) == 0f, "맑은 날의 안개: 내려다보는 화면은 그대로다");
        bool inside = true, thinner = true;
        foreach (float end in new[] { 66f, 92f, 110f, 130f })
            foreach (float scope in new[] { 1f, 2f, 3f })
            {
                float from = end * 0.23f * scope, to = end * scope, a = from, b = to;
                SkyPaint.Push(ref a, ref b, 1f);
                inside &= b < to + SkyPaint.FarMargin && b > to && a > from && a < b * 0.7f && b < 450f;   // 바깥 땅은 450m 까지 깔린다 (RaidHorizon.Reach)
                float mid = to * 0.77f;
                thinner &= (mid - a) / (b - a) < (mid - from) / (to - from) - 0.2f;
            }
        check(inside, "맑은 날의 안개: 그리는 끝과 바깥 땅의 끝 안에서 다 덮인다");
        check(thinner, "맑은 날의 안개: 백 미터 앞이 전보다 또렷하다");
        // 지평선은 안개의 빛깔을 그대로 쓴다: 맑은 낮에도 낮의 안개와 같은 갈래의 빛이고, 노을에는 노을빛 그대로다
        check(Gap(SkyPaint.Fog(fog, 1f, 0f), fog) < 0.3f && Gap(SkyPaint.Fog(fog, 1f, 1f), fog) < 1e-5f && Gap(SkyPaint.Fog(fog, 0f, 0f), fog) < 1e-5f, "맑은 날의 안개: 지평선의 빛깔이 안개와 이어진다");
        string file = null;
        for (var d = new System.IO.DirectoryInfo(Environment.CurrentDirectory); d != null && file == null; d = d.Parent)
        {
            string f = System.IO.Path.Combine(d.FullName, "GAME/Assets/Art/Shaders/Resources/DollcovHorizon.shader");
            if (System.IO.File.Exists(f)) file = System.IO.File.ReadAllText(f);
        }
        if (file != null) check(file.Split(new[] { "tex2D(" }, StringSplitOptions.None).Length - 1 == 2 && file.Contains("lerp(_Low.rgb, _High.rgb, t) + _Band.rgb * (t * (1.0 - t) * 4.0)"), "하늘: 무늬는 두 번만 읽고 지평선에서는 안개 빛깔만 남는다");
    }
}
