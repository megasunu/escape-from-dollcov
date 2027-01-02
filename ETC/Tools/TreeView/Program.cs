using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Dollcov.Core.Nature;

// 나무와 덤불의 그물을 엔진 없이 뽑는다 (그리는 것은 view.js). 한 줄에 한 갈래, 가로로 모양이 다른 것.
static class Program
{
    const float Size = 3.1f, Gap = 6.2f;

    static void Main(string[] args)
    {
        var all = new PlantMesh();
        void Add(PlantMesh m, Vector3 at, float s)
        {
            int b = all.V.Count;
            for (int i = 0; i < m.V.Count; i++) all.Vert(at + m.V[i] * s, m.N[i], m.C[i], m.Sway[i], m.Tex[i]);
            foreach (int t in m.T) all.T.Add(b + t);
        }
        int row = 0;
        var rows = args.Skip(1).ToArray();
        foreach (var a in rows)
        {
            bool far = a.EndsWith("@far");
            var name = a.Replace("@far", "");
            bool tree = Enum.TryParse<TreeKind>(name, out var kind);
            int n = tree ? TreeShapes.Variants : BushShapes.Variants;
            var faces = new List<string>();
            for (int v = 0; v < n; v++)
            {
                var at = new Vector3((v - (n - 1) * 0.5f) * Gap, 0f, ((rows.Length - 1) * 0.5f - row) * Gap);
                if (!tree) { bool hedge = name == "Hedge"; var b = hedge ? BushShapes.Hedge(v) : BushShapes.Make(Enum.Parse<BushKind>(name), v); faces.Add(b.Faces.ToString()); Add(b, at, hedge ? 1f : 1.4f); continue; }
                var s = TreeShapes.Make(kind, v);
                var trunk = new PlantMesh();
                foreach (var l in s.Trunk) trunk.Limb(l.A, l.B, l.R0, l.R1, l.Sides, s.Bark, 0f, 0f);
                Add(trunk, at, Size); Add(far ? s.Far : s.Near, at, Size);
                faces.Add($"{s.Near.Faces}/{s.Far.Faces}");
            }
            Console.WriteLine($"{a}: 면 {string.Join(" ", faces)}");
            row++;
        }
        string L(IEnumerable<Vector3> l) => string.Join(",", l.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:0.####},{1:0.####},{2:0.####}", p.X, p.Y, p.Z)));
        File.WriteAllText(Path.Combine(args[0], "trees.json"), new StringBuilder().Append($"{{\"rows\":{rows.Length},\"v\":[{L(all.V)}],\"n\":[{L(all.N)}],\"c\":[{L(all.C)}],\"t\":[{string.Join(",", all.T)}]}}").ToString());
    }
}
