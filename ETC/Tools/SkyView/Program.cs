using System;
using System.IO;
using System.Threading.Tasks;
using Dollcov.Core.Progress;

/// <summary>하늘 셰이더(DollcovHorizon)와 조명(SceneLighting)의 셈을 옮겨 눈높이의 그림을 찍는다. 빛깔과 구름의 값은 게임의 규칙을 그대로 부른다.</summary>
static class SkyView
{
    const int W = 640, H = 360, S = 128;
    static readonly float[] s_Noise = new float[S * S];

    struct V { public float X, Y, Z; public V(float x, float y, float z) { X = x; Y = y; Z = z; } public static float Dot(V a, V b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z; }

    static float Sat(float x) => Math.Max(0f, Math.Min(1f, x));
    static float Smooth(float a, float b, float x) { x = Sat((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static float Lerp(float a, float b, float t) => a + (b - a) * t;
    static Tint T(float r, float g, float b) => new Tint(r, g, b);
    static Tint Add(Tint a, Tint b, float k) => T(Sat(a.R + b.R * k), Sat(a.G + b.G * k), Sat(a.B + b.B * k));

    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            return (h & 0xffffff) / 16777216f;
        }
    }

    static void MakeNoise()
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float sum = 0, amp = 0.5f, tot = 0; int p = 4;
                for (int o = 0; o < 4; o++, p *= 2, amp *= 0.5f)
                {
                    float u = x / (float)S * p, v = y / (float)S * p; int ix = (int)u, iy = (int)v, s = 77 + o * 31;
                    float fx = Smooth(0, 1, u - ix), fy = Smooth(0, 1, v - iy);
                    sum += amp * Lerp(Lerp(Hash(ix, iy, s), Hash((ix + 1) % p, iy, s), fx), Lerp(Hash(ix, (iy + 1) % p, s), Hash((ix + 1) % p, (iy + 1) % p, s), fx), fy);
                    tot += amp;
                }
                s_Noise[y * S + x] = Sat((sum / tot - 0.5f) * 1.8f + 0.5f);
            }
    }

    static float Tex(float u, float v)
    {
        u = (u - (float)Math.Floor(u)) * S - 0.5f; v = (v - (float)Math.Floor(v)) * S - 0.5f;
        int x = (int)Math.Floor(u), y = (int)Math.Floor(v); float fx = u - x, fy = v - y;
        float At(int a, int b) => s_Noise[(b + S) % S * S + (a + S) % S];
        return Lerp(Lerp(At(x, y), At(x + 1, y), fx), Lerp(At(x, y + 1), At(x + 1, y + 1), fx), fy);
    }

    static void Main(string[] args)
    {
        MakeNoise();
        Parallel.For(1, args.Length, i => Shot(args[0], args[i]));
    }

    static void Shot(string dir, string name)
    {
        var a = name.Split(':');
        var map = (MapLayout)Enum.Parse(typeof(MapLayout), a[0]); var w = (Weather)Enum.Parse(typeof(Weather), a[1]);
        float hour = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
        // SceneLighting.DayLook
        Tint fog = T(0.7f, 0.75f, 0.8f), sky = T(0.5f, 0.57f, 0.72f), side = T(0.46f, 0.47f, 0.46f), sun = T(1f, 0.94f, 0.84f); float from = 30f, to = 130f, noon = 58f, power = 1.15f;
        if (map == MapLayout.Marsh) { fog = T(0.66f, 0.67f, 0.54f); sky = T(0.5f, 0.54f, 0.5f); side = T(0.46f, 0.45f, 0.37f); sun = T(1f, 0.92f, 0.72f); from = 20f; to = 92f; power = 0.95f; }
        if (map == MapLayout.Snow) { fog = T(0.72f, 0.77f, 0.83f); sky = T(0.5f, 0.56f, 0.66f); side = T(0.44f, 0.48f, 0.55f); sun = T(0.96f, 0.95f, 0.98f); from = 20f; to = 95f; power = 0.72f; }
        // SetWeather
        float grey = w == Weather.Cloudy ? 0.5f : w == Weather.Rain ? 0.55f : 0f; var tone = w == Weather.Cloudy ? T(0.97f, 0.98f, 1f) : w == Weather.Rain ? T(0.92f, 0.96f, 1.02f) : T(1, 1, 1);
        Tint Dull(Tint c) { float g = c.R * 0.299f + c.G * 0.587f + c.B * 0.114f; c = Tint.Mix(c, T(g, g, g), grey); return T(c.R * tone.R, c.G * tone.G, c.B * tone.B); }
        fog = Dull(fog); sky = Dull(sky); side = Dull(side); sun = Dull(sun);
        if (w == Weather.Rain) { to *= 0.78f; from *= 0.75f; power *= 0.64f; } else if (w == Weather.Cloudy) power *= 0.88f;
        // SetHour
        float dark = DayClock.Darkness(hour), glow = DayClock.Glow(hour) * SkyRules.GlowThrough(w), path = DayClock.SkyPath(hour), blue = SkyRules.BlueHour(hour);
        bool dawn = hour < 12f, night = dark > 0.5f;
        Tint Turn(Tint day, Tint low1, Tint deep) => Tint.Mix(Tint.Mix(day, low1, glow * 0.75f), deep, dark);
        float haze = w == Weather.Clear ? 0f : 0.45f;
        sky = Add(Turn(sky, dawn ? T(0.43f, 0.5f, 0.7f) : T(0.68f, 0.47f, 0.58f), Add(T(0.2f, 0.22f, 0.32f), T(0.03f, 0.028f, 0.015f), haze)), T(0.035f, 0.065f, 0.13f), blue);
        side = Add(Turn(side, dawn ? T(0.43f, 0.45f, 0.54f) : T(0.62f, 0.42f, 0.35f), T(0.15f, 0.165f, 0.23f)), T(0.035f, 0.065f, 0.13f), blue * 0.7f);
        fog = Tint.Mix(Turn(fog, dawn ? T(0.6f, 0.64f, 0.74f) : T(0.8f, 0.52f, 0.4f), Add(T(0.05f, 0.065f, 0.1f), T(0.06f, 0.062f, 0.055f), haze)), T(0.22f, 0.3f, 0.45f), blue * 0.5f);
        float high = (float)Math.Sin(path * Math.PI), yaw = Lerp(-100f, 100f, path), height = night ? 32f + 26f * high : SkyRules.SunHeight(high, noon);
        sun = night ? T(0.6f, 0.7f, 1f) : Tint.Mix(sun, dawn ? T(1f, 0.76f, 0.62f) : T(1f, 0.52f, 0.27f), glow * 0.9f);
        power = night ? 0.42f * (dark * 2f - 1f) : power * (1f - dark * 2f) * SkyRules.LowSunGain(height);
        to = Lerp(to, Math.Min(to, 90f), dark);
        float thin = SkyPaint.Thin(w, dark, SkyPaint.Eye(0f));
        fog = SkyPaint.Fog(fog, thin, glow); SkyPaint.Push(ref from, ref to, thin);

        var p = SkyPaint.Of(w, dark, glow, fog, sky, sun);
        float show = HorizonRules.Show(w), orbShow = HorizonRules.Orb(w, dark);
        const float Rad = (float)(Math.PI / 180);
        // 등이 비추는 쪽의 반대가 해가 있는 쪽
        var orb = new V(-(float)(Math.Sin(yaw * Rad) * Math.Cos(height * Rad)), (float)Math.Sin(height * Rad), -(float)(Math.Cos(yaw * Rad) * Math.Cos(height * Rad)));
        // 해 질 녘과 새벽은 해 쪽을, 낮은 먼 공장이 보이는 북쪽을 본다
        float face = glow > 0.2f ? (float)(Math.Atan2(orb.X, orb.Z) / Rad) + 25f : 20f, up = 9f;
        var lit = T(Sat((side.R + sun.R * power * 0.5f) * Lerp(1f, 0.32f, dark)), Sat((side.G + sun.G * power * 0.5f) * Lerp(1f, 0.32f, dark)), Sat((side.B + sun.B * power * 0.5f) * Lerp(1f, 0.32f, dark)));
        var glowCol = night ? T(0.06f, 0.07f, 0.1f) : T(sun.R * p.Glow, sun.G * p.Glow, sun.B * p.Glow);

        Tint SkyAt(V d)
        {
            float t = Sat((d.Y - 0.04f) / 0.8f); t *= 2f - t;
            var c = Add(Tint.Mix(fog, p.High, t), p.Band, t * (1f - t) * 4f);
            float g = Sat(V.Dot(d, orb)); g *= g; g *= g;
            return Add(c, glowCol, g * g * Sat(d.Y * 9f) * show);
        }
        float Cover(V d, out float u, out float v)
        {
            float k = 0.16f * p.Scale / (Math.Max(d.Y, 0f) + 0.22f); u = d.X * k; v = d.Z * k;
            return Sat((Tex(u, v) - p.From) * p.Edge);
        }
        Tint Sky(V d)
        {
            var c = SkyAt(d);
            if (orbShow > 0.01f && V.Dot(d, orb) > Math.Cos(0.024f)) c = Add(c, T(0.8f, 0.8f, 0.8f), orbShow);
            float cover = Cover(d, out float u, out float v) * p.Ink * Smooth(0.03f, p.Rise, d.Y);
            float m = Tex(u + (orb.X * 0.5f - d.X) * p.Reach, v + (orb.Z * 0.5f - d.Z) * p.Reach);
            return Tint.Mix(c, Tint.Mix(p.Cloud, p.Under, Sat((m - p.From) * p.Shade)), cover);
        }

        // 구름이 덮는 몫: 하늘에 고르게
        float all = 0, hit = 0;
        for (int i = 0; i < 20000; i++)
        {
            float y = 0.09f + 0.91f * (i + 0.5f) / 20000, r = (float)Math.Sqrt(1 - y * y), az = i * 2.39996f;
            all++; if (Cover(new V(r * (float)Math.Sin(az), y, r * (float)Math.Cos(az)), out _, out _) > 0.4f) hit++;
        }

        var px = new Tint[W * H];
        float f = H * 0.5f / (float)Math.Tan(27.5f * Rad), cu = (float)Math.Cos(up * Rad), su = (float)Math.Sin(up * Rad), cf = (float)Math.Cos(face * Rad), sf = (float)Math.Sin(face * Rad);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float vx = (x + 0.5f - W * 0.5f) / f, vy = (H * 0.5f - y - 0.5f) / f, l = (float)Math.Sqrt(1 + vx * vx + vy * vy);
                float hy = (vy * cu + su) / l, hz = (cu - vy * su) / l, hx = vx / l;
                px[y * W + x] = Sky(new V(hx * cf + hz * sf, hy, hz * cf - hx * sf));
            }
        // 먼 풍경: 먼 겹부터 덮어 칠한다
        var shape = HorizonShapes.Build(map, map == MapLayout.Factory);
        for (int i = shape.Tris.Count - 3; i >= 0; i -= 3)
        {
            var q = new[] { shape.Points[shape.Tris[i]], shape.Points[shape.Tris[i + 1]], shape.Points[shape.Tris[i + 2]] };
            if (q[0].Kind != HorizonShapes.Land) continue;
            var s = new (float x, float y, Tint c)[3]; bool front = true;
            for (int k = 0; k < 3; k++)
            {
                float hx = q[k].X * cf - q[k].Z * sf, hz = q[k].X * sf + q[k].Z * cf, z = hz * cu + q[k].Y * su, y = q[k].Y * cu - hz * su;
                front &= z > 0.2f;
                s[k] = (W * 0.5f + hx / z * f, H * 0.5f - y / z * f, Tint.Mix(SkyAt(new V(q[k].X, q[k].Y, q[k].Z)), T(q[k].R * lit.R, q[k].G * lit.G, q[k].B * lit.B), q[k].Ink * show));
            }
            if (!front) continue;
            float area = (s[1].x - s[0].x) * (s[2].y - s[0].y) - (s[2].x - s[0].x) * (s[1].y - s[0].y);
            if (Math.Abs(area) < 1e-6f) continue;
            int x0 = (int)Math.Max(0, Math.Min(s[0].x, Math.Min(s[1].x, s[2].x))), x1 = (int)Math.Min(W - 1, Math.Max(s[0].x, Math.Max(s[1].x, s[2].x)));
            int y0 = (int)Math.Max(0, Math.Min(s[0].y, Math.Min(s[1].y, s[2].y))), y1 = (int)Math.Min(H - 1, Math.Max(s[0].y, Math.Max(s[1].y, s[2].y)));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float e1 = ((x + 0.5f - s[0].x) * (s[2].y - s[0].y) - (s[2].x - s[0].x) * (y + 0.5f - s[0].y)) / area, e2 = ((s[1].x - s[0].x) * (y + 0.5f - s[0].y) - (x + 0.5f - s[0].x) * (s[1].y - s[0].y)) / area;
                    if (e1 < 0 || e2 < 0 || e1 + e2 > 1) continue;
                    px[y * W + x] = Tint.Mix(Tint.Mix(s[0].c, s[1].c, e1 / Math.Max(1e-6f, 1 - e2)), s[2].c, e2);
                }
        }
        // 땅과 창고 셋 (60, 100, 140미터): 안개가 잠그는 정도를 본다
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float vx = (x + 0.5f - W * 0.5f) / f, vy = (H * 0.5f - y - 0.5f) / f, hy = vy * cu + su, hz = cu - vy * su;
                float best = hy < 0 ? 1.6f / -hy : 1e9f; var c = T(0.42f, 0.41f, 0.38f);
                for (int k = 0; k < 3; k++)
                {
                    float z = 60f + 40f * k, d = z / hz, wy = 1.6f + hy * d, wx = vx * d, at = -28f + 34f * k;
                    if (d < best && wy > 0 && wy < 9f && Math.Abs(wx - at) < 13f) { best = d; c = wy > 8f ? T(0.3f, 0.34f, 0.4f) : T(0.55f, 0.42f, 0.34f); }
                }
                if (best > 400f) continue;
                float lum = Sat((side.G + sun.G * power * 0.6f) * 0.95f);
                px[y * W + x] = Tint.Mix(c * lum, fog, Sat((best - from) / (to - from)));
            }
        using var o = File.Create(Path.Combine(dir, name.Replace(':', '-') + ".ppm"));
        var head = System.Text.Encoding.ASCII.GetBytes($"P6\n{W} {H}\n255\n"); o.Write(head, 0, head.Length);
        var b = new byte[W * H * 3];
        for (int i = 0; i < px.Length; i++) { b[i * 3] = (byte)(px[i].R * 255); b[i * 3 + 1] = (byte)(px[i].G * 255); b[i * 3 + 2] = (byte)(px[i].B * 255); }
        o.Write(b, 0, b.Length);
        Console.WriteLine($"{name}  구름 {100 * hit / all:0}%  안개 {from:0}~{to:0}m");
    }
}
