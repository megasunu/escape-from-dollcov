using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>고정 지도 설계도를 글자 줄로 뽑는다 (map_view.py 가 그림으로 그린다).</summary>
static class MapDump
{
    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        BaseContent.Register();
        // 지도마다 따로 지으므로 나란히 뽑고, 알림은 지도 차례대로 보인다
        var maps = MapDatabase.All.ToArray(); var said = new string[maps.Length];
        Parallel.For(0, maps.Length, n =>
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var map = maps[n]; var m = map.Plan;
            if (m == null) return;
            using (var o = new StreamWriter(Path.Combine(a[0], map.Id + ".txt")))
            {
                o.WriteLine($"half {m.Half}");
                foreach (var z in m.Zones) o.WriteLine($"zone {z.X0} {z.Z0} {z.X1} {z.Z1} {z.Layout}");
                foreach (var r in m.NoTrees) o.WriteLine($"lawn {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var r in m.Paved) o.WriteLine($"paved {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var r in m.Ice) o.WriteLine($"ice {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var r in m.Roads) o.WriteLine($"{(r.Dirt ? "dirt" : r.Asphalt ? "road" : "path")} {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var l in m.Paths) foreach (var p in l) o.WriteLine($"step {p.X} {p.Z}");
                foreach (var r in m.Rails) o.WriteLine($"rail {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var r in m.Waters) o.WriteLine($"water {r.X0} {r.Z0} {r.X1} {r.Z1}");
                foreach (var b in m.Buildings)
                {
                    o.WriteLine($"building {b.X0} {b.Z0} {b.X1} {b.Z1} {b.Look} {b.Name}");
                    foreach (var w in b.Walls)
                        foreach (var (f, t) in w.Solids()) o.WriteLine(w.AlongX ? $"wall {f} {w.Line} {t} {w.Line} {(w.Outer ? 1 : 0)}" : $"wall {w.Line} {f} {w.Line} {t} {(w.Outer ? 1 : 0)}");
                }
                foreach (var i in m.Items) { var (w, h, d) = PlanItem.SizeOf(i.Kind); o.WriteLine($"item {i.X} {i.Z} {i.Yaw} {w} {d} {h} {i.Kind}"); }
                foreach (var t in m.Trees()) o.WriteLine($"tree {t.X} {t.Z}");
                foreach (var c in m.Crates) o.WriteLine($"crate {c.X} {c.Z} {c.Kind}");
                foreach (var p in m.Lamps) o.WriteLine($"lamp {p.X} {p.Z}");
                foreach (var p in m.EnemySpots) o.WriteLine($"enemy {p.X} {p.Z}");
                foreach (var p in m.EliteSpots) o.WriteLine($"elite {p.X} {p.Z}");
                foreach (var p in m.Exits) o.WriteLine($"exit {p.At.X} {p.At.Z} {p.Name}");
                foreach (var p in m.Spawns) o.WriteLine($"spawn {p.At.X} {p.At.Z}");
                foreach (var l in m.Labels) o.WriteLine($"label {l.At.X} {l.At.Z} {(l.Major ? 1 : 0)} {l.Text}");
            }
            said[n] = ($"{map.Id}: 건물 {m.Buildings.Count}, 물건 {m.Items.Count}, 나무 {m.Trees().Count}, 상자 {m.Crates.Count} (판마다 약 {m.Crates.Sum(c => c.Chance):0}), 적 자리 {m.EnemySpots.Count}, 정예 {m.EliteSpots.Count}, 물건 종류 {m.Items.Select(i => i.Kind).Distinct().Count()}, 지문 {MapPlan.Seal(m.Save())}");
        });
        foreach (var l in said) if (l != null) Console.WriteLine(l);
    }
}
