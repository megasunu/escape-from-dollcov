using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Dollcov.Core.Progress;

// 큰 건축물의 그물을 엔진 없이 뽑는다 (그리는 것은 view.js).
// 적는 법: 물건[:구역[:갈래]][@far]   예: Crane:Port:1  FerrisWheel:Downtown:0  Belfry:Marsh  Parapet:Resort:2  Wall:Downtown:1:5  Ruin:Marsh:3
static class Program
{
    static void Main(string[] args)
    {
        var sb = new StringBuilder("[");
        foreach (var a in args.Skip(1))
        {
            bool far = a.EndsWith("@far");
            var q = a.Replace("@far", "").Split(':');
            var zone = q.Length > 1 ? Enum.Parse<MapLayout>(q[1]) : MapLayout.Factory; int v = q.Length > 2 ? int.Parse(q[2]) : 0;
            var l = new List<(LandMesh m, float x, float y)>();
            var m = new LandMesh(); l.Add((m, 0, 0));
            if (q[0] == "Belfry") LandmarkForms.Belfry(m, zone, 1.2f, far);
            else if (q[0] == "Ruin") YardWallForms.Ruin(zone, v, m, far);
            else if (q[0] == "Wall")
            {
                // 담은 구역에 어울리는 생김새의 차례(갈래), 씨앗은 네 번째 칸
                var looks = YardWalls.LooksOf(zone); int seed = q.Length > 3 ? int.Parse(q[3]) : 5;
                var wall = new YardWall { Zone = zone, Look = looks[v % looks.Length], Seed = seed, Left = seed % 2 == 0 ? YardEnd.Free : YardEnd.Joined, Right = seed % 3 == 0 ? YardEnd.Fallen : YardEnd.Corner, Hit = seed % 5 == 0 ? -1 : 0, Lean = -1 };
                YardWallForms.Body(wall, m); var t = new LandMesh(); YardWallForms.Trim(wall, t); l.Add((t, 0, 0));
                Console.WriteLine($"{wall.Look}: 몸 {m.Faces}, 잔손질 {t.Faces}");
            }
            else if (q[0] == "Parapet") LandmarkForms.Parapet(m, zone, 9f, v);
            else
            {
                var kind = Enum.Parse<PlanProp>(q[0]);
                LandmarkForms.Draw(kind, zone, v, m, far);
                if (LandmarkForms.Spins(kind)) LandmarkForms.Draw(kind, zone, v, m, far, true);
                if (kind == PlanProp.FerrisWheel) for (int k = 0; k < 8; k++) { var c = new LandMesh(); LandmarkForms.Cabin(c, zone, k, far); double t = (k * 45 + 22.5) * Math.PI / 180; l.Add((c, (float)Math.Cos(t) * 6.2f, 8.2f + (float)Math.Sin(t) * 6.2f)); }
            }
            Console.WriteLine($"{a}: 면 {l.Sum(t => t.m.Faces)}, 겉면 {m.Draws}");
            string F(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);
            StringBuilder V = new StringBuilder(), N = new StringBuilder(), C = new StringBuilder(), T = new StringBuilder(); int at = 0;
            foreach (var (mesh, ox, oy) in l)
                for (int s = 0; s < LandMesh.Surfs; s++)
                {
                    var p = mesh[(LandSurf)s]; if (p == null) continue;
                    foreach (var w in p.V) V.Append(F(w.X + ox)).Append(',').Append(F(w.Y + oy)).Append(',').Append(F(w.Z)).Append(',');
                    foreach (var w in p.N) N.Append(F(w.X)).Append(',').Append(F(w.Y)).Append(',').Append(F(w.Z)).Append(',');
                    foreach (var w in p.C) C.Append(F(w.R)).Append(',').Append(F(w.G)).Append(',').Append(F(w.B)).Append(',');
                    foreach (var i in p.T) T.Append(i + at).Append(',');
                    at += p.V.Count;
                }
            if (sb.Length > 1) sb.Append(",\n");
            string E(StringBuilder b) => b.ToString().TrimEnd(',');
            sb.Append($"{{\"name\":\"{a}\",\"v\":[{E(V)}],\"n\":[{E(N)}],\"c\":[{E(C)}],\"t\":[{E(T)}]}}");
        }
        File.WriteAllText(Path.Combine(args[0], "landmarks.json"), sb.Append(']').ToString());
    }
}
