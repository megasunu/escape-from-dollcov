using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Dollcov.Core.Gear;
using Dollcov.Core.Items;
using Dollcov.Data;

// 총과 손에 드는 물건의 그물을 엔진 없이 뽑는다 (그리는 것은 view.js).
// 적는 법: wpn_ar_t2+att_dot+att_suppressor@shot=0.03   (@shot=쏜 뒤 초, @empty, @reload=진행도, @held=인형이 든 모습, @far=적이 든 간단한 모양, @rounds=넣을 발 수)
//          mel_katana, thr_0 thr_1 thr_2 (@live), scissors
static class Program
{
    static void Main(string[] args)
    {
        BaseContent.Register();
        var sb = new StringBuilder("[");
        foreach (var a in args.Skip(1))
        {
            var at = a.Split('@');
            var opt = at.Skip(1).Select(o => o.Split('=')).ToDictionary(o => o[0], o => o.Length > 1 ? float.Parse(o[1], CultureInfo.InvariantCulture) : 1f);
            bool fine = !opt.ContainsKey("far");
            var ids = at[0].Split('+');
            GearMesh m; GunShape g = null; Vector3[] v, n;
            if (ids[0] == "scissors") m = HandShape.Scissors(fine);
            else if (ids[0].StartsWith("thr_")) m = HandShape.Throwable(ids[0][4] - '0', opt.ContainsKey("live"), fine);
            else if (ItemDatabase.Get(ids[0]).Melee != null) m = HandShape.Melee(ItemDatabase.Get(ids[0]), fine);
            else
            {
                var it = ItemDatabase.Create(ids[0]);
                foreach (var id in ids.Skip(1)) { var x = ItemDatabase.Create(id); if (it.CanAttach(x)) it.Attach(x); else Console.WriteLine("달 수 없음: " + ids[0] + " " + id); }
                g = GunShape.Build(it.Def, it, fine); m = g.Mesh;
                v = (Vector3[])m.V.Clone(); n = (Vector3[])m.N.Clone();
                var p = new PartPose[GearMesh.Parts];
                g.Motion.Pose(opt.TryGetValue("shot", out var s) ? s : 99f, it.Weapon.FireInterval, opt.ContainsKey("empty"), opt.TryGetValue("reload", out var r) ? r : -1f, opt.TryGetValue("rounds", out var k) ? (int)k : 5, !opt.ContainsKey("held"), p);
                for (int i = 0; i < p.Length; i++) GunMotion.Apply(m, i, p[i], v, n);
                Console.WriteLine($"{a}: 면 {m.Faces}, 꼭짓점 {m.V.Length}");
                Write(sb, a, m, v, n, g); continue;
            }
            Console.WriteLine($"{a}: 면 {m.Faces}, 꼭짓점 {m.V.Length}");
            Write(sb, a, m, m.V, m.N, null);
        }
        sb.Append(']');
        File.WriteAllText(Path.Combine(args[0], "guns.json"), sb.ToString());
    }

    static void Write(StringBuilder sb, string name, GearMesh m, Vector3[] v, Vector3[] n, GunShape g)
    {
        if (sb.Length > 1) sb.Append(",\n");
        string F(float f) => f.ToString("0.#####", CultureInfo.InvariantCulture);
        string V3(IEnumerable<Vector3> a) => "[" + string.Join(",", a.Select(p => F(p.X) + "," + F(p.Y) + "," + F(p.Z))) + "]";
        string V4(IEnumerable<Vector4> a) => "[" + string.Join(",", a.Select(p => F(p.X) + "," + F(p.Y) + "," + F(p.Z) + "," + F(p.W))) + "]";
        sb.Append($"{{\"name\":\"{name}\",\"gun\":{(g != null ? "true" : "false")},\"long\":{(g != null && g.Long ? "true" : "false")},\"sy\":{F(g?.SightY ?? 0)},\"sz\":{F(g?.Place.OpticZ ?? 0)},\"v\":{V3(v)},\"n\":{V3(n)},\"c\":{V4(m.C)},\"s\":{V4(m.S)},\"t\":[{string.Join(",", m.T)}]}}");
    }
}
