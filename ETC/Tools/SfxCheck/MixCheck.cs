using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Game;

/// <summary>
/// 바탕 소리가 적의 발소리와 먼 총소리를 가리지 않는지 재어 본다. 모든 지도·낮밤·날씨·지붕 아래와 은신처의 묶음을 그대로 섞어
/// 발소리가 잘 들리는 높이(700~9000Hz)의 크기를 견준다. 짧게 끊어지는 소리는 바탕과 크기가 같기만 해도(0dB) 알아듣는다.
/// </summary>
static class MixCheck
{
    const float StepAt = 10f, GunAt = 120f;
    // 기본 설정의 환경음 크기 (GameSettings)
    const float Bus = 0.8f;

    public static int Run(Dictionary<string, Wave> by)
    {
        int bad = 0;
        void Fail(string s) { Console.WriteLine("섞은 소리 검사 실패: " + s); bad++; }
        // 가장 작게 들리는 바닥의 발소리와 가장 작은 총소리를 잣대로 삼는다
        double step = double.MaxValue, gun = double.MaxValue, loudest = 0;
        string stepName = "";
        foreach (var n in SfxSynth.StepNames)
        {
            double e = 0;
            for (int v = 0; v < SfxSynth.StepVariants; v++) e += Burst(by[$"step.{n}.{v}"], 0.03f) / SfxSynth.StepVariants;
            Console.WriteLine($"발소리 {n,-9} 들리는 크기 {Db(e):0.0}dB");
            loudest = Math.Max(loudest, e);
            if (e < step) { step = e; stepName = n; }
        }
        if (Db(loudest) - Db(step) > 9) Fail($"바닥에 따라 발소리 크기가 {Db(loudest) - Db(step):0.0}dB 나 다름");
        step *= 0.84 * Atten(StepAt, 2f, 32f);   // 걷는 적의 걸음 세기
        foreach (var n in SfxSynth.GunNames) gun = Math.Min(gun, Burst(by["gun." + n + ".far"], 0.05f, 80, 2500));
        gun *= 1.25 * Atten(GunAt, 12f, 260f);

        var cache = new Dictionary<string, (double high, double wide, float peak)>();
        (double high, double wide, float peak) Of(string n)
        {
            if (!cache.TryGetValue(n, out var v)) { var w = by["amb." + n]; cache[n] = v = (Steady(w, 700, 9000), Steady(w, 80, 2500), PeakOf(w)); }
            return v;
        }
        var near = new[] { ("waves", AmbienceRules.WaterNear), ("lap", AmbienceRules.WaterNear), ("fire", AmbienceRules.FireNear) };
        var used = new HashSet<string>();
        foreach (var (n, _) in near) used.Add("amb." + n);
        // 가까이 가면 들리는 작은 소리: 바로 곁, 가장 셀 때에도 적의 발소리와 먼 총소리보다 분명히 작아야 한다
        double smallMb = 0; var small = new List<double>();
        for (int k = 0; k < SmallSounds.Names.Length; k++)
        {
            double hi = 0, lo = 0;
            for (int v = 0; v < Math.Max(1, SmallSounds.Variants[k]); v++)
            {
                string n = "amb." + SmallSounds.Names[k] + (SmallSounds.Variants[k] == 0 ? "" : "." + v);
                if (!by.TryGetValue(n, out var w)) { Fail("없는 작은 소리 " + n); continue; }
                used.Add(n);
                smallMb += w.Data.Length;
                if (w.Seconds >= 3f) Fail($"{n}: 너무 김 {w.Seconds:0.0}초");
                hi = Math.Max(hi, Burst(w, 0.03f)); lo = Math.Max(lo, Burst(w, 0.05f, 80, 2500));
            }
            // 한 번 내는 소리는 크기를 20% 까지 흔든다 (SmallSoundView)
            float loud = SmallSounds.Loud[k] * Bus * (SmallSounds.Variants[k] == 0 ? 1f : 1.2f);
            hi *= loud; lo *= loud;
            small.Add(hi);
            double a = Db(step) - Db(hi), g = Db(gun) - Db(lo);
            Console.WriteLine($"섞은 소리: 작은 소리 {SmallSounds.Names[k],-7} 발소리와의 차이 {a,5:0.0}dB, 먼 총소리와의 차이 {g,5:0.0}dB");
            if (a < 6) Fail($"작은 소리 {SmallSounds.Names[k]}: 발소리보다 6dB 넘게 작지 않음 ({a:0.0}dB)");
            if (g < 6) Fail($"작은 소리 {SmallSounds.Names[k]}: 먼 총소리보다 6dB 넘게 작지 않음 ({g:0.0}dB)");
            if (a > 24) Fail($"작은 소리 {SmallSounds.Names[k]}: 너무 작아 들리지 않음 ({a:0.0}dB)");
        }
        small.Sort();
        // 가장 큰 것이 셋 겹칠 때
        double three = small[small.Count - 1] * Math.Sqrt(SmallSounds.Most);
        if (Db(step) - Db(three) < 1) Fail($"작은 소리 셋이 겹치면 발소리가 묻힘 ({Db(step) - Db(three):0.0}dB)");
        double most = 0; string mostName = "";
        double worst = double.MaxValue, worstGun = double.MaxValue;
        void Mix(string name, AmbienceMix m, bool covered, bool raid, double least)
        {
            double mb = raid ? near.Max(n => by["amb." + n.Item1].Data.Length) + by["amb.fire"].Data.Length + smallMb : 0;
            foreach (var b in m.Beds) if (by.TryGetValue("amb." + b.Name, out var bw)) mb += bw.Data.Length;
            foreach (var e in m.Events) for (int v = 0; v < e.Variants; v++) if (by.TryGetValue($"amb.{e.Name}.{v}", out var ew)) mb += ew.Data.Length;
            mb *= 4 / 1048576.0;
            if (mb > most) { most = mb; mostName = name; }
            double high = 0, wide = 0; float peak = 0f; double nearHigh = 0;
            foreach (var b in m.Beds)
            {
                used.Add("amb." + b.Name);
                if (!by.ContainsKey("amb." + b.Name)) { Fail(name + ": 없는 바탕 " + b.Name); continue; }
                float k = (covered ? b.Covered : b.Open) * Bus;
                var o = Of(b.Name);
                high += o.high * o.high * k * k; wide += o.wide * o.wide * k * k; peak += o.peak * k;
            }
            foreach (var e in m.Events)
                for (int v = 0; v < e.Variants; v++)
                {
                    used.Add($"amb.{e.Name}.{v}");
                    if (!by.ContainsKey($"amb.{e.Name}.{v}")) Fail(name + ": 없는 소리 " + e.Name + "." + v);
                }
            if (m.Beds.Count == 0) Fail(name + ": 바탕이 없음");
            if (peak > 0.85f) Fail($"{name}: 바탕만으로 너무 큼 {peak:0.00}");
            if (high <= 0 && wide <= 0) Fail(name + ": 아무 소리도 안 남");
            if (!raid) return;
            // 물가와 모닥불 바로 곁에 섰을 때
            foreach (var (n, v) in near) nearHigh = Math.Max(nearHigh, Of(n).high * v * Bus * (covered ? AmbienceRules.Covered : 1f));
            double snr = Db(step) - Db(Math.Sqrt(high)), close = Db(step) - Db(Math.Sqrt(high + nearHigh * nearHigh)), busy = Db(step) - Db(Math.Sqrt(high + three * three)), g = Db(gun) - Db(Math.Sqrt(wide));
            worst = Math.Min(worst, snr); worstGun = Math.Min(worstGun, g);
            Console.WriteLine($"{name,-30} 바탕 {Db(Math.Sqrt(wide)),6:0.0}dB  발소리와의 차이 {snr,5:0.0}dB (물가·불 곁 {close,5:0.0})  먼 총소리와의 차이 {g,5:0.0}dB  최대 {peak:0.00}");
            if (snr < least) Fail($"{name}: 발소리가 묻힘 ({snr:0.0}dB, 적어도 {least:0})");
            if (close < least - 3.5) Fail($"{name}: 물가나 불 곁에서 발소리가 묻힘 ({close:0.0}dB)");
            if (busy < least - 3.5) Fail($"{name}: 작은 소리 셋 곁에서 발소리가 묻힘 ({busy:0.0}dB)");
            if (g < (least < 0 ? -3 : 0)) Fail($"{name}: 먼 총소리가 묻힘 ({g:0.0}dB)");
        }
        foreach (MapLayout l in Enum.GetValues(typeof(MapLayout)))
            foreach (bool night in new[] { false, true })
                foreach (Weather w in Enum.GetValues(typeof(Weather)))
                {
                    if (l == MapLayout.Snow ? w != Weather.Clear && w != Weather.Blizzard : w == Weather.Blizzard) continue;
                    var m = AmbienceRules.Raid(l, night, w);
                    string name = $"{l} {(night ? "밤" : "낮")} {WeatherRules.Name(w, l == MapLayout.Snow)}";
                    // 비와 눈보라는 적의 귀도 어둡게 하므로 사람에게도 조금 더 덮는다
                    Mix(name, m, false, true, w == Weather.Rain || w == Weather.Blizzard ? -4 : 0);
                    Mix(name + " 실내", m, true, true, 4);
                }
        foreach (Floor f in Enum.GetValues(typeof(Floor)))
            foreach (bool night in new[] { false, true }) Mix($"은신처 {f} {(night ? "밤" : "낮")}", AmbienceRules.Hideout(f, night), false, false, 0);
        foreach (var n in by.Keys)
            if (n.StartsWith("amb.") && !used.Contains(n) && !n.StartsWith("amb.thunder")) Fail("아무 데서도 안 쓰는 소리 " + n);
        Console.WriteLine($"섞은 소리: {StepAt:0}m 밖 걷는 적의 발소리({stepName})가 바탕보다 적어도 {worst:0.0}dB, {GunAt:0}m 밖 총소리가 적어도 {worstGun:0.0}dB 큼");
        Console.WriteLine($"섞은 소리: 한 자리에서 쓰는 환경음 자료는 많아야 {most:0.0} MB ({mostName})");
        if (most > 8) Fail("한 자리의 환경음 자료가 모아 두는 한도(Sfx.AmbienceSamples, 8 MB)를 넘음");
        return bad;
    }

    public static double Db(double x) => 20 * Math.Log10(Math.Max(1e-9, x));

    // Sfx.Atten 과 같은 셈
    static double Atten(double d, double near, double max)
    {
        double g = d <= near ? 1 : Math.Pow(near / d, 0.85), k = Math.Max(0, Math.Min(1, (d - max * 0.7) / (max * 0.3)));
        return g * (1 - k * k * (3 - 2 * k));
    }

    public static float PeakOf(Wave w) { float p = 0f; foreach (var x in w.Data) p = Math.Max(p, Math.Abs(x)); return p; }

    /// <summary>2차 거르개 (높은 소리만 또는 낮은 소리만 통과).</summary>
    sealed class Cut
    {
        readonly double b0, b1, b2, a1, a2;
        double x1, x2, y1, y2;
        public Cut(bool high, double f, double q, int rate)
        {
            double w = 2 * Math.PI * Math.Min(f, rate * 0.45) / rate, cs = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al, k = high ? 1 + cs : 1 - cs;
            b0 = b2 = k / 2 / a0; b1 = (high ? -k : k) / a0; a1 = -2 * cs / a0; a2 = (1 - al) / a0;
        }
        public double Run(double x) { double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
    }

    /// <summary>lo~hi Hz 만 남긴 소리의 win 초 토막마다의 평균 크기.</summary>
    static List<double> Frames(Wave w, float win, double lo, double hi)
    {
        // 바람의 낮은 소리가 새어 들어와 재는 값을 흐리지 않게 가파르게 거른다 (옥타브에 24dB)
        var cut = new[] { new Cut(true, lo, 0.54, w.Rate), new Cut(true, lo, 1.31, w.Rate), new Cut(false, hi, 0.54, w.Rate), new Cut(false, hi, 1.31, w.Rate) };
        double e = 0;
        int n = Math.Max(1, (int)(win * w.Rate)), k = 0;
        var o = new List<double>();
        foreach (var x in w.Data)
        {
            double y = x;
            foreach (var c in cut) y = c.Run(y);
            e += y * y;
            if (++k == n) { o.Add(Math.Sqrt(e / n)); k = 0; e = 0; }
        }
        if (k > n / 2 || o.Count == 0) o.Add(Math.Sqrt(e / Math.Max(1, k)));
        return o;
    }

    /// <summary>짧은 소리에서 가장 크게 들리는 토막.</summary>
    static double Burst(Wave w, float win, double lo = 700, double hi = 9000) { double m = 0; foreach (var f in Frames(w, win, lo, hi)) m = Math.Max(m, f); return m; }

    /// <summary>바탕 소리에서 열에 아홉은 이보다 작은 크기 (돌풍이 잠깐 덮는 것은 괜찮다).</summary>
    static double Steady(Wave w, double lo, double hi)
    {
        var f = Frames(w, 0.1f, lo, hi);
        f.Sort();
        return f[(int)(f.Count * 0.9)];
    }
}
