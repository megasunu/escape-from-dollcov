using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Dollcov.Core.Progress;
using Dollcov.Data;

// 탈출 지점의 그물을 설계도대로 엔진 없이 뽑는다 (그리는 것은 view.js).
// 적는 법: 지도:지점[@closed][@far]   예: factory:east  marsh:north@closed  airfield:*  (all 이면 모든 지점의 면과 그리기 횟수만)
static class Program
{
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        BaseContent.Register();
        var list = new List<string>();
        foreach (var a in args.Skip(1))
        {
            bool closed = a.Contains("@closed"), far = a.Contains("@far"), only = a == "all";
            var q = a.Replace("@closed", "").Replace("@far", "").Split(':');
            foreach (var map in MapDatabase.All)
            {
                if (map.Plan == null || !only && map.Id != q[0]) continue;
                foreach (var e in map.Plan.Exits)
                {
                    if (!only && q[1] != "*" && !q[1].Split('+').Contains(e.Id)) continue;
                    var s = ExitRules.SpotOf(map.Plan, e, map.Layout);
                    var d = ExitForms.Draw(s, !closed, far);
                    Console.WriteLine($"{map.Id}:{e.Id} {e.Name} {s.Kind} 면 {d.Mesh.Faces} 겉면 {d.Mesh.Draws} 등 {d.Lamps.Count} 벽 {s.Wall:0.0} 틈 {s.Gap:0.0} 길 {s.Path}/{s.Half:0.0} 방위 {s.Yaw}");
                    if (only) continue;
                    StringBuilder V = new StringBuilder(), N = new StringBuilder(), C = new StringBuilder(), T = new StringBuilder(); int at = 0;
                    string F(float f) => f.ToString("0.###");
                    for (int k = 0; k < LandMesh.Surfs; k++)
                    {
                        var p = d.Mesh[(LandSurf)k]; if (p == null) continue;
                        foreach (var w in p.V) V.Append(F(w.X)).Append(',').Append(F(w.Y)).Append(',').Append(F(w.Z)).Append(',');
                        foreach (var w in p.N) N.Append(F(w.X)).Append(',').Append(F(w.Y)).Append(',').Append(F(w.Z)).Append(',');
                        foreach (var w in p.C) C.Append(F(w.R)).Append(',').Append(F(w.G)).Append(',').Append(F(w.B)).Append(',');
                        foreach (var i in p.T) T.Append(i + at).Append(',');
                        at += p.V.Count;
                    }
                    string L = string.Join(",", d.Lamps.Select(l => $"[{F(l.At.X)},{F(l.At.Y)},{F(l.At.Z)},{F(l.Radius)},{F(l.Color.R)},{F(l.Color.G)},{F(l.Color.B)}]"));
                    string E(StringBuilder b) => b.ToString().TrimEnd(',');
                    list.Add($"{{\"name\":\"{a}\",\"wall\":{F(s.Wall)},\"gap\":{F(s.Gap)},\"ground\":[{F(s.Ground.R)},{F(s.Ground.G)},{F(s.Ground.B)}],\"lamps\":[{L}],\"v\":[{E(V)}],\"n\":[{E(N)}],\"c\":[{E(C)}],\"t\":[{E(T)}]}}");
                }
            }
        }
        File.WriteAllText(Path.Combine(args[0], "exits.json"), "[" + string.Join(",\n", list) + "]");
    }
}
