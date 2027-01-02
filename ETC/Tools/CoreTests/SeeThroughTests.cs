using System;
using System.Numerics;
using Dollcov.Core.Progress;

/// <summary>주인공을 가리는 것에 뚫는 점무늬 구멍: 가리는 곳만 비치는지, 밑동과 먼 부분이 남는지, 정조준과 눈높이 시점에서는 꺼지는지.</summary>
static class SeeThroughTests
{
    public static void Run(Action<bool, string> check)
    {
        // 카메라는 남쪽 위 (멀리서 볼 때와 중간 거리), 주인공은 원점
        foreach (var (pitch, far) in new[] { (58f, 26f), (48f, 16f), (36f, 8f) })
        {
            float a = pitch * MathF.PI / 180f;
            var chest = new Vector3(0f, SeeThrough.Chest, 0f);
            var cam = chest + new Vector3(0f, MathF.Sin(a), -MathF.Cos(a)) * far;
            float Cut(Vector3 p, float open = 1f) => SeeThrough.Cut(cam, chest, open, p);
            string at = $" (각도 {pitch})";
            bool line = true;
            for (float k = 0.1f; k < 0.9f; k += 0.1f) line &= Math.Abs(Cut(Vector3.Lerp(chest, cam, k)) - SeeThrough.Most) < 0.01f;
            check(line, "비침: 카메라와 주인공을 잇는 줄은 다 비친다" + at);
            check(Cut(new Vector3(0f, 2f, 0.6f)) == 0f && Cut(new Vector3(0f, 4f, 3f)) == 0f, "비침: 등 뒤의 벽은 비치지 않는다" + at);
            check(Cut(new Vector3(0f, 0.3f, -0.8f)) == 0f && Cut(new Vector3(1f, 0.1f, -2f)) == 0f, "비침: 밑동은 남는다" + at);
            check(Cut(new Vector3(4f, 2f, -1f)) == 0f && Cut(new Vector3(-9f, 8f, -3f)) == 0f, "비침: 둘레 밖은 그대로 선다" + at);
            check(Cut(new Vector3(0f, 1.8f, -0.55f)) > 0.7f, "비침: 바짝 붙어 선 벽도 비친다" + at);
            check(Cut(Vector3.Lerp(chest, cam, 1.1f)) == 0f && Cut(Vector3.Lerp(chest, cam, 0.5f), 0f) == 0f, "비침: 카메라 뒤와 닫힌 구멍은 비치지 않는다" + at);
            // 가장자리는 서서히 옅어진다
            float last = 2f; bool falls = true;
            for (float x = 0f; x < 4f; x += 0.1f) { float c = Cut(new Vector3(x, 1.6f, -0.6f)); falls &= c <= last + 1e-4f && (last > 1f || last - c < 0.15f); last = c; }
            check(falls && last == 0f, "비침: 가장자리로 갈수록 고르게 옅어진다" + at);
        }

        int Dots(float cut) { int n = 0; for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) if (!SeeThrough.Gone(cut, x, y)) n++; return n; }
        bool even = true;
        for (int k = 0; k <= 16; k++) even &= Dots(k / 16f) == 16 - k;
        check(even, "비침: 점이 하나씩 사라진다 (0 이면 온전하고 1 이면 다 없다)");
        check(Dots(SeeThrough.Most) == 3, "비침: 구멍 한가운데에도 열여섯 점 가운데 셋이 남는다");

        float s = 0f, t = 0f;
        while (s < 1f && t < 2f) { s = SeeThrough.Step(s, true, 1f / 60f); t += 1f / 60f; }
        float shut = 0f;
        while (s > 0f && shut < 2f) { s = SeeThrough.Step(s, false, 1f / 60f); shut += 1f / 60f; }
        check(t > 0.1f && t < 0.25f && shut > t && shut < 0.4f, "비침: 짧게 서서히 열리고 조금 더 느리게 닫힌다");

        check(!SeeThrough.Allowed(1f, true) && !SeeThrough.Allowed(0.1f, false) && SeeThrough.Allowed(0.64f, false), "비침: 정조준과 눈높이 시점에서는 꺼진다");
        check(SeeThrough.Lift(true, 0.64f, false, 15f, 3f) && !SeeThrough.Lift(true, 0.64f, true, 15f, 3f) && !SeeThrough.Lift(false, 0.64f, false, 15f, 3f), "비침: 안에 들어서야 지붕이 걷히고 정조준하면 덮인다");
        check(!SeeThrough.Lift(true, 0.1f, false, 1.8f, 3f) && SeeThrough.Lift(true, 0.25f, false, 4.5f, 3f), "비침: 눈높이에서는 카메라가 천장 위로 나갔을 때만 걷는다");
        check(SeeThrough.Juts(0.6f, 2.4f) && !SeeThrough.Juts(0.1f, 2.4f) && !SeeThrough.Juts(0.6f, 1f), "비침: 현관 지붕은 지붕과 함께 걷히고 벽과 계단은 남는다");
    }
}
