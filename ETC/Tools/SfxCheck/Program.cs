using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Dollcov.Game;

/// <summary>
/// 코드로 만든 효과음 검사: 전부 합성해 걸린 시간을 재고, 소리마다 길이·최대 크기·평균 크기·잘림·직류·
/// 무게 중심 주파수·(반복 소리) 이음매를 점검한다. 출력 폴더를 주면 WAV(16비트)로 저장한다.
/// 사용법: SfxCheck [출력 폴더]
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : null;
        if (outDir != null) Directory.CreateDirectory(outDir);
        var sw = CpuWatch.StartNew();
        var all = new List<Wave>();
        foreach (var rc in SfxSynth.Recipes())
        {
            var w = rc.Make();
            if (w.Name != rc.Name) { Console.WriteLine($"이름이 다름: {rc.Name} → {w.Name}"); return 1; }
            all.Add(w);
        }
        double coreMs = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        var amb = new List<Wave>();
        foreach (var n in SfxSynth.BedNames) amb.Add(SfxSynth.Bed(n));
        for (int i = 0; i < SfxSynth.EventNames.Length; i++)
            for (int v = 0; v < SfxSynth.EventVariants[i]; v++) amb.Add(SfxSynth.Event(SfxSynth.EventNames[i], v));
        double ambMs = sw.Elapsed.TotalMilliseconds;
        all.AddRange(amb);

        int bad = 0;
        long samples = 0;
        var byName = new Dictionary<string, Wave>();
        foreach (var w in all) byName[w.Name] = w;
        var names = new HashSet<string>();
        Console.WriteLine($"{"이름",-26} {"초",6} {"표본빈도",7} {"최대",6} {"평균dB",7} {"잘림",4} {"직류",7} {"중심Hz",7} {"이음매",6}");
        foreach (var w in all)
        {
            var d = w.Data;
            samples += d.Length;
            float peak = 0f; double sum = 0, sq = 0; int clip = 0; bool nan = false;
            foreach (var x in d)
            {
                if (float.IsNaN(x) || float.IsInfinity(x)) { nan = true; continue; }
                float a = Math.Abs(x);
                if (a > peak) peak = a;
                if (a >= 0.999f) clip++;
                sum += x; sq += x * x;
            }
            double rms = Math.Sqrt(sq / d.Length), dc = sum / d.Length;
            double rmsDb = 20 * Math.Log10(Math.Max(1e-9, rms));
            double centroid = Centroid(d, w.Rate);
            // 반복 소리: 끝→처음 건너뛰는 크기를 평소 표본 사이 변화와 견준다
            double seam = 0;
            if (w.Loop)
            {
                double avg = 0;
                for (int i = 1; i < d.Length; i++) avg += Math.Abs(d[i] - d[i - 1]);
                avg /= d.Length - 1;
                seam = Math.Abs(d[0] - d[d.Length - 1]) / Math.Max(1e-9, avg);
            }
            var why = new List<string>();
            if (nan) why.Add("NaN");
            if (!names.Add(w.Name)) why.Add("이름 겹침");
            if (peak > 0.99f) why.Add("너무 큼");
            if (clip > 0) why.Add("잘림");
            if (peak < 0.05f) why.Add("소리 없음");
            if (Math.Abs(dc) > 0.01) why.Add("직류");
            if (!w.Loop && w.Seconds > 4.5f) why.Add("너무 김");
            if (w.Loop && seam > 6) why.Add("이음매 튐");
            if (!w.Loop && Math.Abs(d[d.Length - 1]) > 0.01f) why.Add("끝이 끊김");
            CheckEdges(w, why);
            CheckSpace(w, byName, centroid, why);
            if (why.Count > 0) { bad++; Console.WriteLine($"검사 실패: {w.Name} {string.Join(", ", why)}"); }
            Console.WriteLine($"{w.Name,-26} {w.Seconds,6:0.00} {w.Rate,7} {peak,6:0.000} {rmsDb,7:0.0} {clip,4} {dc,7:0.0000} {centroid,7:0} {(w.Loop ? seam.ToString("0.0") : "-"),6} {string.Join(",", why)}");
            if (outDir != null) WriteWav(Path.Combine(outDir, w.Name + ".wav"), w);
        }
        long coreSamples = 0;
        foreach (var w in all) if (!w.Name.StartsWith("amb.")) coreSamples += w.Data.Length;
        long backSamples = 0, roomSamples = 0;
        foreach (var w in all) { if (w.Name.EndsWith(".back")) backSamples += w.Data.Length; else if (w.Name.EndsWith(".room")) roomSamples += w.Data.Length; }
        double mb = samples * 4 / 1048576.0, coreMb = coreSamples * 4 / 1048576.0;
        Console.WriteLine($"\n소리 {all.Count}개, 시작 때 합성 {coreMs:0} ms, 환경음 전부 {ambMs:0} ms, 메모리 효과음 {coreMb:0.0} MB · 환경음 포함 {mb:0.0} MB (32비트 실수)");
        Console.WriteLine($"그 가운데 뒤 소리 {backSamples * 4 / 1048576.0:0.0} MB, 실내 울림 {roomSamples * 4 / 1048576.0:0.0} MB");
        if (coreMb > MaxCoreMb) { Console.WriteLine($"효과음 메모리가 {MaxCoreMb} MB 를 넘음: 검사 실패"); bad++; }
        bad += MixCheck.Run(byName);
        // 처음 켤 때는 소리를 나눠 만들므로, 한 번에 이어 만드는 조각이 길면 화면이 멈칫한다
        double slice = 0; string slow = "";
        foreach (var n in SfxSynth.BedNames)
        {
            // 청소기가 끼어든 한 번의 튐은 빼려고 세 번 가운데 가장 짧은 값을 쓴다
            double best = double.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                double most = 0;
                sw.Restart();
                foreach (var _ in SfxSynth.BedSteps(n)) { most = Math.Max(most, sw.Elapsed.TotalMilliseconds); sw.Restart(); }
                best = Math.Min(best, most);
            }
            if (best > slice) { slice = best; slow = n; }
        }
        Console.WriteLine($"바탕 소리를 나눠 만드는 가장 긴 조각 {slice:0.0} ms ({slow})");
        if (slice > 40) { Console.WriteLine("바탕 소리 한 조각이 너무 김: 검사 실패"); bad++; }
        if (coreMs > 1500) { Console.WriteLine("시작 합성이 너무 오래 걸림"); bad++; }
        Console.WriteLine(bad == 0 ? "효과음 검사 통과" : $"효과음 검사 실패 {bad}개");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>
    /// 시작과 끝의 튐. 발소리와 환경음은 0 가까이에서 시작해야 하고(총소리의 첫 충격파는 본디 날카롭다), 모든 짧은 소리는 잦아들며 끝나야 한다.
    /// 반복 소리는 이어 붙인 자리 앞뒤의 크기가 비슷하고, 그 자리의 꺾임이 다른 자리보다 두드러지지 않아야 한다.
    /// </summary>
    static void CheckEdges(Wave w, List<string> why)
    {
        var d = w.Data;
        int n = d.Length;
        if (!w.Loop)
        {
            if ((w.Name.StartsWith("amb.") || w.Name.StartsWith("step.")) && Math.Abs(d[0]) > 0.06f) why.Add($"시작이 튐 {Math.Abs(d[0]):0.000}");
            float tail = 0f;
            for (int i = Math.Max(0, n - w.Rate / 500); i < n; i++) tail = Math.Max(tail, Math.Abs(d[i]));
            if (tail > 0.02f) why.Add($"끝이 튐 {tail:0.000}");
            return;
        }
        // 이은 자리의 꺾임 (두 번 뺀 값) 을 소리 전체에서 천에 하나꼴로 나오는 값과 견준다
        var bend = new float[n];
        for (int i = 0; i < n; i++) bend[i] = Math.Abs(d[(i + 1) % n] - 2 * d[i] + d[(i + n - 1) % n]);
        float seam = Math.Max(bend[0], bend[n - 1]);
        Array.Sort(bend);
        if (seam > bend[(int)(n * 0.999)] * 1.5f) why.Add("이은 자리가 꺾임");
        double Level(int from, int len) { double e = 0; for (int i = 0; i < len; i++) e += d[(from + i + n) % n] * d[(from + i + n) % n]; return Math.Sqrt(e / len); }
        int win = w.Rate / 10;
        double before = Level(-win, win), after = Level(0, win), jump = Math.Abs(20 * Math.Log10(Math.Max(1e-6, after) / Math.Max(1e-6, before)));
        // 본디 출렁이는 소리이므로 이웃한 토막끼리 흔히 나는 차이까지는 봐준다
        var steps = new List<double>();
        for (int i = win; i + win <= n; i += win) steps.Add(Math.Abs(20 * Math.Log10(Math.Max(1e-6, Level(i, win)) / Math.Max(1e-6, Level(i - win, win)))));
        steps.Sort();
        if (jump > Math.Max(3, steps[(int)(steps.Count * 0.95)])) why.Add($"이은 자리에서 크기가 {jump:0.0}dB 바뀜");
    }

    /// <summary>효과음(환경음 제외)이 쓸 수 있는 메모리.</summary>
    const double MaxCoreMb = 13;

    /// <summary>
    /// 공간감용 다른 판을 원래 소리와 견준다. 뒤 소리(.back)는 더 어둡되 크기는 비슷해야 하고,
    /// 울림(.room)은 원래 소리보다 늦게 시작하고 훨씬 작아야 방향을 흐리거나 소리를 키우지 않는다.
    /// </summary>
    static void CheckSpace(Wave w, Dictionary<string, Wave> byName, double centroid, List<string> why)
    {
        bool back = w.Name.EndsWith(".back"), room = w.Name.EndsWith(".room");
        if (!back && !room) return;
        if (!byName.TryGetValue(w.Name.Substring(0, w.Name.Length - 5), out var src)) { why.Add("원래 소리 없음"); return; }
        double db = 10 * Math.Log10(SfxSynth.Energy(w) / SfxSynth.Energy(src));
        if (back)
        {
            if (db < -3 || db > 0) why.Add($"뒤 소리 크기 {db:0.0}dB");
            double dark = centroid / Centroid(src.Data, src.Rate);
            if (dark > 0.8) why.Add($"뒤 소리가 덜 어두움 {dark:0.00}");
            double late = Math.Abs(Lag(w, src));
            if (late > 0.001) why.Add($"뒤 소리가 {late * 1000:0.0}ms 어긋남");
        }
        else
        {
            if (db > -6 || db < -14) why.Add($"울림 크기 {db:0.0}dB");
            double late = Onset(w) - Onset(src);
            if (late < 0.004) why.Add($"울림이 원래 소리와 겹쳐 시작 {late * 1000:0.0}ms");
            if (w.Seconds > 1.6f) why.Add("울림이 너무 김");
        }
    }

    /// <summary>표본 빈도를 반으로 낮춘 소리가 원래 소리보다 몇 초 늦은지 (둘이 가장 잘 겹치는 자리).</summary>
    static double Lag(Wave w, Wave src)
    {
        int best = 0, max = w.Rate / 100;
        double bestE = double.MinValue;
        for (int lag = -max; lag <= max; lag++)
        {
            double e = 0;
            for (int i = Math.Max(0, lag); i < w.Data.Length && (i - lag) * 2 < src.Data.Length; i++) e += w.Data[i] * src.Data[(i - lag) * 2];
            if (e > bestE) { bestE = e; best = lag; }
        }
        return best / (double)w.Rate;
    }

    /// <summary>소리가 처음으로 가장 큰 값의 5분의 1을 넘는 때 (초).</summary>
    static double Onset(Wave w)
    {
        float peak = 0f;
        foreach (var x in w.Data) peak = Math.Max(peak, Math.Abs(x));
        for (int i = 0; i < w.Data.Length; i++) if (Math.Abs(w.Data[i]) >= peak * 0.2f) return i / (double)w.Rate;
        return 0;
    }

    /// <summary>스펙트럼 무게 중심 (소리가 가장 큰 부분 4096 표본을 푸리에 변환).</summary>
    static double Centroid(float[] d, int rate)
    {
        const int N = 4096;
        int best = 0; double bestE = -1;
        for (int s = 0; s + N <= d.Length || s == 0; s += N / 2)
        {
            double e = 0;
            for (int i = 0; i < N && s + i < d.Length; i++) e += d[s + i] * d[s + i];
            if (e > bestE) { bestE = e; best = s; }
            if (s + N > d.Length) break;
        }
        var re = new double[N]; var im = new double[N];
        for (int i = 0; i < N && best + i < d.Length; i++) re[i] = d[best + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1)));
        Fft(re, im);
        double num = 0, den = 0;
        for (int k = 1; k < N / 2; k++)
        {
            double m = Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
            num += m * k * rate / (double)N; den += m;
        }
        return den > 0 ? num / den : 0;
    }

    static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            for (int i = 0; i < n; i += len)
                for (int k = 0; k < len / 2; k++)
                {
                    double wr = Math.Cos(ang * k), wi = Math.Sin(ang * k);
                    double ur = re[i + k], ui = im[i + k];
                    double vr = re[i + k + len / 2] * wr - im[i + k + len / 2] * wi;
                    double vi = re[i + k + len / 2] * wi + im[i + k + len / 2] * wr;
                    re[i + k] = ur + vr; im[i + k] = ui + vi;
                    re[i + k + len / 2] = ur - vr; im[i + k + len / 2] = ui - vi;
                }
        }
    }

    static void WriteWav(string path, Wave w)
    {
        using var f = new BinaryWriter(File.Create(path));
        int n = w.Data.Length;
        f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 2); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        f.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(w.Rate); f.Write(w.Rate * 2); f.Write((short)2); f.Write((short)16);
        f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(n * 2);
        foreach (var x in w.Data) f.Write((short)Math.Clamp((int)Math.Round(x * 32767), -32768, 32767));
    }
}

/// <summary>이 프로그램이 실제로 쓴 계산 시간. 다른 일(화면 찍기)이 함께 돌아 벽시계가 늘어도 검사가 흔들리지 않는다.</summary>
sealed class CpuWatch
{
    System.TimeSpan m_From;
    static System.TimeSpan Now { get { using var p = System.Diagnostics.Process.GetCurrentProcess(); return p.TotalProcessorTime; } }
    public static CpuWatch StartNew() { var w = new CpuWatch(); w.Restart(); return w; }
    public void Restart() => m_From = Now;
    public System.TimeSpan Elapsed => Now - m_From;
    public long ElapsedMilliseconds => (long)Elapsed.TotalMilliseconds;
}
