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
        var sw = Stopwatch.StartNew();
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
            if (why.Count > 0) bad++;
            Console.WriteLine($"{w.Name,-26} {w.Seconds,6:0.00} {w.Rate,7} {peak,6:0.000} {rmsDb,7:0.0} {clip,4} {dc,7:0.0000} {centroid,7:0} {(w.Loop ? seam.ToString("0.0") : "-"),6} {string.Join(",", why)}");
            if (outDir != null) WriteWav(Path.Combine(outDir, w.Name + ".wav"), w);
        }
        long coreSamples = 0;
        foreach (var w in all) if (!w.Name.StartsWith("amb.")) coreSamples += w.Data.Length;
        double mb = samples * 4 / 1048576.0, coreMb = coreSamples * 4 / 1048576.0;
        Console.WriteLine($"\n소리 {all.Count}개, 시작 때 합성 {coreMs:0} ms, 환경음 전부 {ambMs:0} ms, 메모리 효과음 {coreMb:0.0} MB · 환경음 포함 {mb:0.0} MB (32비트 실수)");
        if (coreMs > 1500) { Console.WriteLine("시작 합성이 너무 오래 걸림"); bad++; }
        Console.WriteLine(bad == 0 ? "효과음 검사 통과" : $"효과음 검사 실패 {bad}개");
        return bad == 0 ? 0 : 1;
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
