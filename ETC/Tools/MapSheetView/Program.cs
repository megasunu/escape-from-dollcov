using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>출격 지도 화면(M)의 밑그림과 기호, 이름 자리를 파일로 적는다. map_sheet.py 가 모아 그림으로 만든다.</summary>
static class MapSheetView
{
    static void Main(string[] a)
    {
        BaseContent.Register();
        string dir = a[0];
        float side = float.Parse(a[1]), zoom = float.Parse(a[2]), font = float.Parse(a[3]);
        File.WriteAllBytes(Path.Combine(dir, "icons.rgba"), MapIcons.PaintIcons());
        File.WriteAllBytes(Path.Combine(dir, "arrows.rgba"), MapIcons.PaintArrows());
        foreach (var m in MapDatabase.All)
        {
            m.Plan.Trees();
            var watch = Stopwatch.StartNew();
            var s = new MapSheet(m.Plan, 1400, m.Layout);
            double longest = 0, last = 0; int steps = 0;
            while (!s.Step()) { steps++; double now = watch.Elapsed.TotalMilliseconds; longest = Math.Max(longest, now - last); last = now; }
            Console.WriteLine($"{m.Id}: 밑그림 {watch.ElapsedMilliseconds}ms, {steps}걸음, 가장 긴 걸음 {longest:0.0}ms");
            File.WriteAllBytes(Path.Combine(dir, m.Id + ".rgba"), s.Pixels.Take(1400 * 1400 * 4).ToArray());
            var names = new List<MapName>();
            foreach (var e in m.Plan.Exits)
            {
                int i = names.Count;
                bool shut = i % 3 == 1 && !e.Conditional;
                names.Add(new MapName { Text = e.Name + (shut ? " (폐쇄)" : e.Conditional ? " (" + (e.Toll ? "통행료 12,500" : "배낭 불가") + ")" : ""), X = e.At.X, Z = e.At.Z, Icon = 14, Rank = shut ? 2 : 1, Must = true, H = font * 1.5f });
            }
            foreach (var l in m.Plan.Labels) if (l.Major || zoom >= MapNames.MinorZoom) names.Add(new MapName { Text = l.Text, X = l.At.X, Z = l.At.Z, Rank = l.Major ? 4 : 6, H = font * (l.Major ? 1.5f : 1.35f) });
            foreach (var n in names) n.W = n.Text.Sum(c => c > 255 ? 0.95f : 0.55f) * font * (n.Rank == 6 ? 0.9f : 1f) + 10f;
            MapNames.Place(names, side * zoom, m.Plan.Half);
            var look = MapPaper.Of(m.Layout);
            using var w = new StreamWriter(Path.Combine(dir, m.Id + ".names"));
            w.WriteLine($"{side}\t{zoom}\t{look.Paper}\t{look.Ink}\t{font}");
            for (int i = 0; i < names.Count; i++)
            {
                var n = names[i];
                int icon = n.Icon <= 0f ? -1 : n.Text.Contains("폐쇄") ? 2 : n.Text.Contains("(") ? 1 : 0;
                w.WriteLine($"{n.Text}\t{n.X}\t{n.Z}\t{n.Left}\t{n.Top}\t{n.W}\t{n.H}\t{icon}\t{n.Rank}\t{(n.Shown ? 1 : 0)}");
            }
        }
    }
}
