using System;
using Dollcov.Core.Progress;

/// <summary>시각과 날씨의 분위기 규칙 검사: 튀지 않고, 밤을 더 어둡게 하지 않으며, 놀이 규칙을 건드리지 않는다.</summary>
static class SkyTests
{
    public static void Run(Action<bool, string> check)
    {
        float lastBlue = SkyRules.BlueHour(0f), lastSun = -1f;
        bool smooth = true, range = true, rises = true, gain = true;
        for (float h = 0f; h < 24f; h += 0.02f)
        {
            float blue = SkyRules.BlueHour(h);
            smooth &= Math.Abs(blue - lastBlue) < 0.05f;
            range &= blue >= 0f && blue <= 1f;
            lastBlue = blue;
        }
        check(smooth && range && Math.Abs(SkyRules.BlueHour(23.99f) - SkyRules.BlueHour(0f)) < 0.01f, "하늘: 푸른 어스름이 하루 내내 튀지 않음");
        check(SkyRules.BlueHour(5.2f) > 0.9f && SkyRules.BlueHour(13f) == 0f && SkyRules.BlueHour(0f) == 0f && SkyRules.BlueHour(18.5f) == 0f, "하늘: 새벽은 푸르고 한낮·한밤·해 질 녘에는 푸른빛이 없음");
        for (float k = 0f; k <= 1f; k += 0.02f)
        {
            float a = SkyRules.SunHeight(k, 58f), g = SkyRules.LowSunGain(a);
            rises &= a > lastSun;
            lastSun = a;
            gain &= g >= 1f && g <= 1.45f;
        }
        check(rises && gain && Math.Abs(SkyRules.SunHeight(1f, 58f) - 58f) < 0.01f && SkyRules.LowSunGain(58f) == 1f, "하늘: 해의 높이는 한낮에 그대로이고 낮아질수록 이어서 낮아짐");
        float dusk = SkyRules.SunHeight((float)Math.Sin(DayClock.SkyPath(18.3f) * Math.PI), 58f);
        check(1.0 / Math.Tan(dusk * Math.PI / 180.0) > 2.2, "하늘: 해 질 녘의 그림자는 물건 키의 두 배가 넘음");
        foreach (Weather w in Enum.GetValues(typeof(Weather)))
        {
            check(SkyRules.CloudShade(w, 1f) == 0f && SkyRules.CloudShade(w, 0.5f) == 0f, $"하늘: {w} 밤에는 구름 그림자가 없음");
            bool still = true;
            for (float t = 0f; t < 400f; t += 0.5f) { float b = SkyRules.Breath(w, t); still &= b >= 0.97f && b <= 1.17f; }
            check(still, $"하늘: {w} 안개의 숨결이 평소보다 답답해지지 않음");
            foreach (MapLayout l in Enum.GetValues(typeof(MapLayout)))
            {
                float k = SkyRules.Leaves(l, w);
                check(k >= 0f && k <= 1f && (k == 0f) == (l == MapLayout.Snow || w == Weather.Rain || w == Weather.Blizzard), $"하늘: {l} {w} 의 날리는 잎");
            }
        }
        check(SkyRules.CloudShade(Weather.Cloudy, 0f) > 0f && SkyRules.Mist(Weather.Fog) > 0f && SkyRules.Mist(Weather.Blizzard) > 0f
            && SkyRules.Mist(Weather.Clear) == 0f && SkyRules.Mist(Weather.Rain) == 0f && SkyRules.CloudShade(Weather.Clear, 0f) == 0f, "하늘: 구름 그림자와 흐르는 안개는 그 날씨에만");
        check(Math.Abs(SkyRules.WindX * SkyRules.WindX + SkyRules.WindZ * SkyRules.WindZ - 1f) < 0.01f, "하늘: 바람 쪽의 길이는 1");
    }
}
